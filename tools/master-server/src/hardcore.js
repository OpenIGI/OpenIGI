// Hardcore runs and their boards. A hardcore run is the whole campaign on one life, the kit and health each mission ends on
// carried into the next. Every mission of it is a run of its own (runs.js) -- submitted, played again by a checker and
// verified -- under the ruleset hardcore-<preset>; this file only chains them: a mission joins its run only where it is the run's
// next (its index is the count cleared, its mission the campaign's at that index), by the same account at the same difficulty
// and rules, and it started on exactly the kit the run's last verified mission ended on. One that does not fit is refused, and
// the run stays where it was.
//
//   POST /v1/runs/hardcore/start?title=&run=&index=&mission=&difficulty=&ruleset=   a mission of a run begun, signed by the
//                                         player's key, before it is played: the game waits for it. A clear is taken only when its
//                                         mission was begun exactly once, so a mission lost and played again from a copied run file
//                                         -- or the game killed as the player died -- is caught
//   GET /v1/runs/hardcore?title=&difficulty=&preset=&you=   the board: each player's best run, the most missions cleared first,
//                                         then the fewest ticks; with how many are ranked and, with you, that player's row
//
// In key-value storage, in the runs' Durable Object:
//   hcrun:<runId>                           { account, key, name, title, difficulty, preset, cleared, ticks, endKit, at }
//   hcstart:<runId>                         { account, starts: { <index>: count } }
//   hcboard:<title>:<difficulty>:<preset>   [{ account, name, run, cleared, ticks, at }] -- one row an account, its best run
//

import { Refusal, json, signedBy } from "./signed.js";

export const HARDCORE_PATTERN = /^hardcore-(classic|modern)$/;
export const isHardcore = (ruleset) => typeof ruleset === "string" && HARDCORE_PATTERN.test(ruleset);

// The campaigns a hardcore run plays, mission by mission in order; a game with none keeps no hardcore board.
export const CAMPAIGNS = { igi1: Array.from({ length: 14 }, (_, i) => i + 1) };

// How many of an account's hardcore missions may wait to be checked at once: a whole campaign's.
export const HARDCORE_QUEUE = 14;

const RUN_ID = /^[0-9a-f]{16}$/;
const BOARD_SIZE = 50;
const boardKey = (title, difficulty, preset) => `hcboard:${title}:${difficulty}:${preset}`;

// A board's rows, best first: the most missions cleared, then the fewest ticks, then the earlier.
export function hardcoreRanked(rows) {
  return [...rows].sort((a, b) => b.cleared - a.cleared || a.ticks - b.ticks || a.at - b.at);
}

// Why a verified mission cannot join its run, or null where it does: the run as it stands (null before its first mission).
export function chainRefusal(run, held, verdict, starts = null) {
  const hardcore = verdict.hardcore;
  const campaign = CAMPAIGNS[run.title];
  if (!campaign) return "this game keeps no hardcore runs";
  if (!hardcore || !RUN_ID.test(String(hardcore.run ?? ""))) return "it names no hardcore run";
  if (!Number.isInteger(hardcore.index) || hardcore.index < 0) return "it names no place in its run";
  if (typeof hardcore.endKit !== "string" || hardcore.endKit.length === 0) return "the checker found no kit at its end";
  if (campaign[hardcore.index] !== run.mission) return "it is not the run's mission at that place";
  const startKit = String(hardcore.startKit ?? "");
  const chained = !held
    ? hardcore.index !== 0 ? "its run has no missions before it here"
      : startKit.length > 0 ? "a run's first mission starts on its level's own kit"
      : null
    : held.account !== run.account ? "the run is another player's"
    : held.title !== run.title || held.difficulty !== run.difficulty || held.preset !== run.ruleset ? "the run is played at another difficulty or by other rules"
    : held.cleared !== hardcore.index ? "it is not the run's next mission"
    : held.endKit !== startKit ? "it did not start on the kit its run's last mission ended on"
    : null;
  if (chained) return chained;

  // Begun exactly once, as the game recorded it before it was played: not lost and played again.
  const begun = starts?.account === run.account ? (starts.starts?.[String(hardcore.index)] ?? 0) : 0;
  return begun === 0 ? "its mission's start was never recorded"
    : begun > 1 ? `its mission was begun ${begun} times`
    : null;
}

export class Hardcore {
  constructor(storage, now) {
    this.storage = storage;
    this.now = now;
  }

  // A verified mission of a hardcore run, joined to its run and its board; why not, where it cannot be.
  async take(run, verdict) {
    const id = String(verdict.hardcore?.run ?? "");
    const held = RUN_ID.test(id) ? ((await this.storage.get(`hcrun:${id}`)) ?? null) : null;
    const starts = RUN_ID.test(id) ? ((await this.storage.get(`hcstart:${id}`)) ?? null) : null;
    const refused = chainRefusal(run, held, verdict, starts);
    if (refused) return refused;

    const next = {
      account: run.account,
      key: run.key,
      name: run.name,
      title: run.title,
      difficulty: run.difficulty,
      preset: run.ruleset,
      cleared: (held?.cleared ?? 0) + 1,
      ticks: (held?.ticks ?? 0) + verdict.score.ticks,
      endKit: verdict.hardcore.endKit,
      at: this.now(),
    };
    await this.storage.put(`hcrun:${id}`, next);

    // The account's row: this run where it is better than the one the row holds, or is that run gone further.
    const key = boardKey(run.title, run.difficulty, run.ruleset);
    const rows = (await this.storage.get(key)) ?? [];
    const mine = rows.find((r) => r.account === run.account);
    const row = { account: run.account, name: run.name, run: id, cleared: next.cleared, ticks: next.ticks, at: next.at };
    if (!mine) rows.push(row);
    else if (mine.run === id || hardcoreRanked([mine, row])[0] === row) Object.assign(mine, row);
    else mine.name = run.name;
    await this.storage.put(key, rows);
    return null;
  }

  // A mission of a run begun by an account: counted, for its clear to be taken only if it was begun once. Why not, where it
  // cannot be: another's run, or a mission whose run never began the one before it. The one before need not be checked
  // yet: a run goes on while its missions wait for the checker, which takes them in order.
  async start(account, { title, run, index, mission, difficulty, ruleset }) {
    const campaign = CAMPAIGNS[title];
    if (!campaign || !RUN_ID.test(String(run)) || !isHardcore(ruleset) || !Number.isInteger(index) || index < 0 || campaign[index] !== mission) {
      return "that is no mission of a hardcore run";
    }

    const held = await this.storage.get(`hcrun:${run}`);
    if (held && (held.account !== account || held.difficulty !== difficulty || held.preset !== ruleset)) return "the run is another player's, or played otherwise";
    const starts = (await this.storage.get(`hcstart:${run}`)) ?? { account, starts: {} };
    if (starts.account !== account) return "the run is another player's";
    if (index < (held?.cleared ?? 0) || (index > 0 && !starts.starts[String(index - 1)])) return "it is not the run's next mission";
    starts.starts[String(index)] = (starts.starts[String(index)] ?? 0) + 1;
    await this.storage.put(`hcstart:${run}`, starts);
    return null;
  }

  // The board, as GET /v1/runs/hardcore asks for it.
  async board(url, titles) {
    const title = url.searchParams.get("title") ?? titles[0];
    const difficulty = Number(url.searchParams.get("difficulty") ?? 1);
    const preset = url.searchParams.get("preset") ?? "modern";
    const you = url.searchParams.get("you");
    if (!titles.includes(title) || !CAMPAIGNS[title] || ![0, 1, 2].includes(difficulty) || !["classic", "modern"].includes(preset)) {
      throw new RangeError("Name a title, a difficulty and a preset the hardcore boards have.");
    }

    const ruleset = `hardcore-${preset}`;
    const numbered = hardcoreRanked((await this.storage.get(boardKey(title, difficulty, ruleset))) ?? []).map((row, i) => ({ place: i + 1, ...row }));
    return {
      title,
      difficulty,
      preset,
      missions: CAMPAIGNS[title].length,
      players: numbered.length,
      rows: numbered.slice(0, BOARD_SIZE),
      you: you ? (numbered.find((row) => row.account === you) ?? null) : null,
    };
  }

  // An account deleted: its runs and its rows gone.
  async forget(accounts) {
    for (const prefix of ["hcrun:", "hcstart:"]) {
      for (const [key, held] of await this.storage.list({ prefix })) {
        if (accounts.has(held.account)) await this.storage.delete(key);
      }
    }

    for (const [key, rows] of await this.storage.list({ prefix: "hcboard:" })) {
      const kept = rows.filter((r) => !accounts.has(r.account));
      if (kept.length !== rows.length) await this.storage.put(key, kept);
    }
  }
}

// The hardcore routes, for the runs' object (runs.js): a mission begun, signed by a linked account's key; and the board.
export async function routeHardcore(runs, request, url, parts, titles) {
  if (parts[3] === "start" && request.method === "POST") {
    const key = await signedBy(request, url, new Uint8Array(await request.arrayBuffer()), runs.now());
    const account = (await runs.accountsOf([key.id]))[key.id];
    if (!account) throw new Refusal(403, "Sign in with Discord to put hardcore runs on the boards.");
    if ((await runs.storage.get(`acct:${account.id}`))?.barred) throw new Refusal(403, "This account's runs are not taken.");
    const number = (name) => Number(url.searchParams.get(name));
    const started = {
      title: url.searchParams.get("title"),
      run: url.searchParams.get("run"),
      index: number("index"),
      mission: number("mission"),
      difficulty: number("difficulty"),
      ruleset: url.searchParams.get("ruleset"),
    };
    const refused = await runs.hardcore.start(account.id, started);
    if (refused) throw new Refusal(409, refused);
    return json({ run: started.run, index: started.index });
  }

  try {
    return json(await runs.hardcore.board(url, titles));
  } catch (error) {
    if (error instanceof RangeError) throw new Refusal(400, error.message);
    throw error;
  }
}

// How many of an account's hardcore missions wait to be checked.
export async function hardcoreWaiting(storage, account) {
  let waiting = 0;
  for (const id of (await storage.get("pending")) ?? []) {
    const run = await storage.get(`run:${id}`);
    if (run?.status === "pending" && run.account === account && isHardcore(run.ruleset)) waiting++;
  }

  return waiting;
}
