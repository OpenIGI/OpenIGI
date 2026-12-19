# Single-player missions

Write the objective and its completion condition first. For a radar raid, the player might enter the perimeter, disable the transmitter and reach extraction. Verify that each trigger advances the intended objective only once.

Walk from the start to each objective before adding guards. Provide a visible landmark at each turn and a quieter route with a clear tradeoff, such as a longer approach through cover.

Place patrols where their paths explain what they protect. Observe a full patrol cycle from the player's approach. Leave an opening for stealth, then test the same route with the alarm active.

Run `mission_validate`. Test early arrival at extraction, repeated use of switches and the loss of any required actor. Check briefing text against what the player actually sees.
