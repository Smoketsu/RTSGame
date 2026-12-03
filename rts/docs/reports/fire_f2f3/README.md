<!-- rts/docs/reports/fire_f2f3/README.md -->
<!-- Short report for Fire packages F2 (Scorching) and F3 (Burnout). Part of rts/docs/reports/fire_f2f3; the test log is suite_chunks.md. -->
# Fire F2 and F3

Branch `review/fire-f2f3` (from `review/fire-f1`, `origin/main` merged without conflict; merged again after F1 landed on main). Spec: `rts/docs/specs/fire_faction.md` revision 2, sections 2, 2b, F2, F3.

- F2: `ScorchingMechanic` is the shot hook, speed modifier and (F3) damage modifier; `ScorchedTile`, `ScorchRequest`, `ScorchingEvents`. Tests `ScorchingTests` (S-1 to S-15).
- F3: `BurnoutState`, `BurnoutCommand`, `BurnoutCodec`, `BurnoutScriptParser`, `BurnoutEvents`; 8.5 bookkeeping, queries, hash. Tests `BurnoutTests` (B-1 to B-14), `BurnoutReplayTests`.
- Only `fire_smoke` moved: F2 `51ee17d9f1a4384a` to `1a7152f1dd9d293f` (hook and speed modifier registered, mechanic hash holds tiles); F3 to `a74f57dcf9e98b72` (damage modifier Id in the hash, `burnout` line for unit 12 on tick 1300). smoke, economy_smoke, earth_smoke, `aggressive_s5`, `aggressive_s3` and every other pin unchanged (their tests pass untouched).
- Burn with damage 0 emits nothing and returns early (the spec says nothing; shipped value is 1).
- B-10 cannot be hosted: no hand-over policy moves a unit to another owner and `Unit.Owner` is read-only. Covered by a surrender with a burning unit and by a burning entry on a Water unit.

S-12 flow-field rebuilds (measured by the reviewer, `S12_FlowFieldRebuildsInformation`): 469 builds with Scorching on, 469 with `scorch_units` empty, 0 extra.
