// Hardcore runs chained and ranked, in Node: `node --import ./test/cf-stub.mjs test/hardcore.test.mjs`. A mission joins its run
// only as its next -- its place the count cleared, its mission the campaign's there, the same player, difficulty and rules, and
// started on the kit the last one ended on, and begun exactly once; the board ranks the furthest first, then the fastest; a player's row is their best
// run, followed as it goes further; and the mission boards never take a hardcore run.
import assert from "node:assert/strict";
import { Hardcore, chainRefusal, hardcoreRanked, isHardcore } from "../src/hardcore.js";
import { RULESET_PATTERN, isPreset } from "../src/runs.js";

function fakeStorage() {
  const store = new Map();
  return {
    store,
    async get(key) {
      return structuredClone(store.get(key));
    },
    async put(key, value) {
      if (typeof key === "object") for (const [k, v] of Object.entries(key)) store.set(k, structuredClone(v));
      else store.set(key, structuredClone(value));
    },
    async delete(key) {
      for (const k of Array.isArray(key) ? key : [key]) store.delete(k);
    },
    async list({ prefix }) {
      return new Map([...store].filter(([k]) => k.startsWith(prefix)).map(([k, v]) => [k, structuredClone(v)]));
    },
  };
}

let now = 1000;
const storage = fakeStorage();
const hardcore = new Hardcore(storage, () => now);
const RUN = "0123456789abcdef";
const run = (mission, extra = {}) => ({ account: "a1", key: "k1", name: "Ada", title: "igi1", difficulty: 1, ruleset: "hardcore-modern", mission, ...extra });
const verdict = (index, startKit, endKit, ticks = 600, id = RUN) => ({ hardcore: { run: id, index, startKit, endKit }, score: { ticks } });
// A mission begun (as the game records it before it is played) and then cleared.
const begin = (r, v) => hardcore.start(r.account, { title: r.title, run: v.hardcore.run, index: v.hardcore.index, mission: r.mission, difficulty: r.difficulty, ruleset: r.ruleset });
const clear = async (r, v) => (await begin(r, v)) ?? hardcore.take(r, v);
const board = async (query = "") => hardcore.board(new URL(`https://master/v1/runs/hardcore?title=igi1&difficulty=1&preset=modern${query}`), ["igi1", "igi2"]);

// The rules: hardcore ids are ranked, never a preset's, and nothing else is one.
assert.ok(RULESET_PATTERN.test("hardcore-classic") && RULESET_PATTERN.test("hardcore-modern"));
assert.ok(!RULESET_PATTERN.test("hardcore-custom") && !isPreset("hardcore-modern"));
assert.ok(isHardcore("hardcore-classic") && !isHardcore("classic"));

// A run's first mission: the campaign's first, on the level's own kit.
assert.equal(chainRefusal(run(2), null, verdict(0, "", "k1")), "it is not the run's mission at that place");
assert.equal(chainRefusal(run(1), null, verdict(0, "1.rs..x", "k1")), "a run's first mission starts on its level's own kit");
assert.equal(chainRefusal(run(2), null, verdict(1, "k1", "k2")), "its run has no missions before it here");
assert.equal(chainRefusal(run(1), null, verdict(0, "", "")), "the checker found no kit at its end");
assert.equal(chainRefusal(run(1), null, verdict(0, "", "k1")), "its mission's start was never recorded");
assert.equal(chainRefusal(run(1), null, verdict(0, "", "k1"), { account: "a1", starts: { 0: 1 } }), null);
assert.equal(chainRefusal(run(1), null, { score: { ticks: 1 } }), "it names no hardcore run");
// A clear whose mission was never begun is refused, and so is one begun twice.
assert.equal(await hardcore.take(run(1), verdict(0, "", "kitA", 900)), "its mission's start was never recorded");
assert.equal(await clear(run(1), verdict(0, "", "kitA", 900)), null);

// The next: only on the kit the last ended on, at the run's next place, by the same player, difficulty and rules.
assert.equal(await hardcore.take(run(2), verdict(1, "kitX", "kitB")), "it did not start on the kit its run's last mission ended on");
assert.equal(await hardcore.take(run(3), verdict(2, "kitA", "kitB")), "it is not the run's next mission");
assert.equal(await hardcore.take(run(2, { account: "a2" }), verdict(1, "kitA", "kitB")), "the run is another player's");
assert.equal(await hardcore.take(run(2, { difficulty: 2 }), verdict(1, "kitA", "kitB")), "the run is played at another difficulty or by other rules");
assert.equal(await hardcore.take(run(2, { ruleset: "hardcore-classic" }), verdict(1, "kitA", "kitB")), "the run is played at another difficulty or by other rules");
now = 2000;
assert.equal(await begin(run(2), verdict(1, "kitA", "kitB")), null);
assert.equal(await begin(run(2), verdict(1, "kitA", "kitB")), null);
assert.equal(await hardcore.take(run(2), verdict(1, "kitA", "kitB", 300)), "its mission was begun 2 times");
// Starts: only the run's next mission, by its own player.
// Starts: a mission once the one before it was begun, checked or not; never one further on.
assert.equal(await begin(run(4), verdict(3, "kitC", "kitD")), "it is not the run's next mission");
const UNCHECKED = "1234123412341234";
assert.equal(await begin(run(1), verdict(0, "", "", 600, UNCHECKED)), null);
assert.equal(await begin(run(2), verdict(1, "k", "", 600, UNCHECKED)), null);
assert.equal(await begin(run(2, { account: "zz" }), verdict(1, "kitA", "kitB")), "the run is another player's, or played otherwise");
assert.equal(await begin(run(5), verdict(1, "kitA", "kitB")), "that is no mission of a hardcore run");
// Begun twice stays refused; the account's next try is a new run. Here the count is put back to stand in for one begun once.
storage.store.get(`hcstart:${RUN}`).starts["1"] = 1;
assert.equal(await hardcore.take(run(2), verdict(1, "kitA", "kitB", 300)), null);
// The same mission again is no longer the run's next.
assert.equal(await hardcore.take(run(2), verdict(1, "kitA", "kitB")), "it is not the run's next mission");

let shown = await board("&you=a1");
assert.equal(shown.players, 1);
assert.equal(shown.missions, 14);
assert.deepEqual([shown.you.cleared, shown.you.ticks, shown.you.place], [2, 1200, 1]);

// A second run of the same player, not yet as far: the row keeps the better run.
const SECOND = "fedcba9876543210";
assert.equal(await clear(run(1), verdict(0, "", "kitC", 100, SECOND)), null);
shown = await board("&you=a1");
assert.deepEqual([shown.you.run, shown.you.cleared], [RUN, 2]);

// Others: one further but slower ranks first; one as far and faster ranks above the slower.
await clear(run(1, { account: "b", key: "kb", name: "Bo" }), verdict(0, "", "b1", 5000, "1111111111111111"));
await clear(run(2, { account: "b", key: "kb", name: "Bo" }), verdict(1, "b1", "b2", 5000, "1111111111111111"));
await clear(run(3, { account: "b", key: "kb", name: "Bo" }), verdict(2, "b2", "b3", 5000, "1111111111111111"));
await clear(run(1, { account: "c", key: "kc", name: "Cy" }), verdict(0, "", "c1", 500, "2222222222222222"));
await clear(run(2, { account: "c", key: "kc", name: "Cy" }), verdict(1, "c1", "c2", 500, "2222222222222222"));
shown = await board();
assert.deepEqual(shown.rows.map((r) => r.name), ["Bo", "Cy", "Ada"]);
assert.deepEqual(hardcoreRanked([{ cleared: 2, ticks: 9, at: 2 }, { cleared: 2, ticks: 9, at: 1 }]).map((r) => r.at), [1, 2]);

// Other boards are apart: Classic is empty, and a board no game keeps is refused.
assert.equal((await hardcore.board(new URL("https://master/v1/runs/hardcore?title=igi1&difficulty=1&preset=classic"), ["igi1"])).players, 0);
await assert.rejects(() => hardcore.board(new URL("https://master/v1/runs/hardcore?title=igi2&difficulty=1&preset=modern"), ["igi1", "igi2"]), RangeError);

// An account deleted takes its runs and rows with it.
await hardcore.forget(new Set(["b"]));
shown = await board();
assert.deepEqual(shown.rows.map((r) => r.name), ["Cy", "Ada"]);
assert.equal(storage.store.has("hcrun:1111111111111111"), false);
assert.equal(storage.store.has("hcstart:1111111111111111"), false);

console.log("hardcore: ok");
