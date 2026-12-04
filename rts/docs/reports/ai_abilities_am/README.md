<!-- rts/docs/reports/ai_abilities_am/README.md -->
<!-- Report of package A-M (measurement only) of rts/docs/specs/ai_earth_abilities.md: the 72-game Earth AI rerun with the A1 to A5 ability path, use checks U-1 to U-5, and the comparison with reports/earth_first (E-M). Part of rts/docs/reports/ai_abilities_am. -->
# Earth AI abilities measurement (A-M)

Branch `review/am-fm`, started from `origin/main` at `d0483fc` (A1 to A5 and Fire F0 to F4 merged). Release build. No code, test, data, threshold, bar, weight or profile changed. The container restarted once during the run; the batch results were complete, and only the rejected-command re-play of `earth_vs_water` was re-run (same seed, same command).

## Seed

Base seed **20261207**, one seed for all three cells. Check: `git fetch -q origin`, then `git grep -l 20261207 $(git for-each-ref --format='%(refname)' refs/remotes/origin)` printed nothing. Positive control: the same command with the spent seed 20261205 matched 113 refs. It is none of 20261128, 20261219, 20261223. Each cell ran once.

## Commands

From the repository root, Release build, `RTS_CHUNK_GAMES=1`, `RTS_WORKER_CACHE=<scratch>`:

- `dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data rts/data --balance --profile aggressive_s5 --maps prototype_1v1 --matchups <cell> --games <n> --seed 20261207 --jobs 4 --out rts/docs/reports/ai_abilities_am/<cell>`, for `earth_vs_earth` (24 games, 356 s), `earth_vs_skai` (72, 540 s), `earth_vs_water` (72, 2278 s). Logs `log_<cell>.txt`.
- Rejected commands: the batch records do not hold them, so `python3 rej.py rts/docs/reports/ai_abilities_am 20261207 <scratch> earth_vs_earth:24 earth_vs_skai:72 earth_vs_water:72` re-plays every game with `--trace --seed 20261207 --game <g> --profile-a aggressive_s5 --profile-b aggressive_s5 --max-game-seconds 2400` (the same seed derivation as `--balance`) and reads the trace's "commands rejected, whole game" line. The winner of every re-played game equals the batch record (0 mismatches in 168 games). Output `rejected_<cell>.jsonl`.
- Analysis: `python3 am.py > am_out.txt` (run in this folder).

## Use checks (fixed in the spec before the run)

| ID | Pass when | Measured | Result |
| --- | --- | --- | --- |
| U-1 | `raise_ground` at least once in at least 60 of 72 games, in `earth_vs_skai` and in `earth_vs_water` | Skai cell **50 of 72**; Water cell 72 of 72 | **FAIL** (Skai cell) |
| U-2 | at least one Guardian in at least 60 of 72 games in each cross cell | Skai cell **50 of 72**; Water cell 72 of 72 | **FAIL** (Skai cell) |
| U-3 | recast in at least 36 of 72 `earth_vs_skai` games, and never in `earth_vs_water` or `earth_vs_earth` | 47 of 72; 0 recasts in the Water cell and in the mirror | **PASS** |
| U-4 | grounding cast in at least 75 percent of the `earth_vs_skai` games in which a Gravity Spire completed | Spire completed in 72 of 72, grounding in 67 (**0.931**) | **PASS** |
| U-5 | at least one Siege Beast in at least half of the games with `earth_siege` drawn | all cells 34 of 56 (0.61); by cell: Skai 9 of 22 (0.41), Water 15 of 19, mirror 10 of 15 (Earth slots) | **PASS** on all draws; the spec does not say per cell, and the Skai cell alone is under half |

Diagnosis of the U-1 and U-2 failures (information; no fix made): the same 22 Skai-cell games have neither a raise nor a Guardian (no game has one without the other). Those games are the short ones: median end tick 8915 (min 7996, max 10359) against 11073 for the 50 games with a raise. In the 50 games the first Guardian is trained at tick 6008 to 9238 (median 6878, about 344 s). So Earth is beaten by Skai before its first Guardian comes out in 22 of 72 games. Raising needs the Guardian, so the use path works when Earth lives long enough; the checks fail because the Skai games end too early, not because the rule does not fire.

## Per cell (Earth slots; per game means)

| Quantity | earth_vs_skai (72) | earth_vs_water (72) | earth_vs_earth (24 games, 48 slots) |
| --- | --- | --- | --- |
| Earth wins (Wilson 95 %) | **0 of 72** (0.0 to 5.1) | **38 of 72** (41.4 to 63.9) | slot 0 wins 12 of 24 (31.4 to 68.6) |
| E-M result | Skai 72 of 72 | Earth 66 of 72 | slot 0 7 of 24 |
| `raise_ground` casts | 2.40 (50 games with at least one) | 5.19 (72) | 4.52 (48) |
| `recast` | 2.33 (47) | 0 | 0 |
| grounding casts (`downdraft`, Spire) | 3.50 (67) | 0 | 0 |
| Guardians trained | 2.35 (50) | 4.86 (72) | 4.98 (48) |
| Siege Beasts trained | 0.12 (9) | 0.22 (15) | 0.23 (10) |
| Shaping Structures completed | 0.97 (70) | 0 | 0 |
| Resonance Vaults completed | 0.99 (70) | 1.00 (72) | 1.00 (48) |
| Gravity Spires completed | 2.60 (72) | 4.62 (72) | 5.79 (48) |
| Opening drawn: standard / guardian line / siege | 29 / 21 / 22 | 31 / 22 / 19 | 23 / 10 / 15 (slots) |
| Lancer, Sentinel, Guardian share of combat units trained | 0.283, 0.138, 0.040 | 0.412, 0.047, 0.054 | 0.468, 0.103, 0.053 |
| Workers lost per game (mean, median) | 27.25, 26.5 (E-M median 32.5) | 16.31, 14.5 (E-M 9.5) | 17.33, 16.0 |
| Workers lost before the overrun (median) | 6.0 (E-M 6.0) | 5.0 (E-M 5.0) | 5.0 |
| Army supply at 180 / 300 / 450 s (medians) | 10 / 12 / 17 (E-M 12 / 16 / 24) | 12 / 28 / 50.5 (E-M 12 / 34 / 62) | 12 / 32 / 56.5 |
| Median end tick | 10296 (E-M 11239) | 11843 (E-M 11520) | 12216.5 (E-M 11651.5) |
| Harness `checks_passed` | 1 of 4 | 1 of 4 | 1 of 4 |

Notes: the `recast` detector counts casts, and the records carry no from-unit and into-unit, so those are not reported (see "Not checked"). Mirror columns count both Earth slots. Results by opening (wins of Earth slots): Skai cell 0, 0, 0; Water cell standard 21 of 31, guardian line 9 of 22, siege 8 of 19; mirror per slot standard 8 of 23, guardian line 9 of 10, siege 7 of 15 (small numbers; see `am_out.txt`).

## Rejected commands by reason (traced re-play, Earth slots)

| Cell | Games with an Earth rejection | By reason | Per Earth slot-game |
| --- | --- | --- | --- |
| earth_vs_skai | 0 of 72 | none | 0 |
| earth_vs_water | 7 of 72 | `field_depleted` 156 (2 games: 132 in game 34 and 24 in game 45), `tile_occupied` 4, `tile_blocked` 3 | 2.26 (0.10 without the two `field_depleted` games) |
| earth_vs_earth | 5 of 24 | `tile_occupied` 7, `tile_blocked` 2 | 0.19 (both slots) |

No ability command (`raise_ground`, `recast_unit`, `cast_grounding`) was rejected in any game. The rejections are placements and one gather order on a depleted field. The Water slot also has rejections (for example `field_depleted:794` in game 60); those are not Earth's and are not counted above.

## Reading (information only)

- Skai still beats Earth 72 of 72, as in E-M. Earth's army is smaller than in E-M (supply 17 against 24 at 450 s) even though it now builds the abilities' structures, so the abilities' structures and units cost army early. Earth loses fewer workers (median 26.5 against 32.5).
- Earth against Water fell from 66 of 72 to 38 of 72 (E-M Wilson 83.0 to 96.1; now 41.4 to 63.9). Earth supply at 450 s is 50.5 against 62 and Earth loses more workers (14.5 against 9.5). The abilities path is paid for in army, and in the Water cell it does not pay back (no Skai flyers; recast and grounding never fire there, by design). This is a design finding, not a use-check failure.
- In the Water cell the Guardian is trained in every game (4.9 per game) against 8 of 72 games in E-M, so the Guardian-line weight and Rule AB changed the Earth composition a lot.
- The mirror has no seat effect now (12 of 24 against 7 of 24).

## Not checked

- Recast from-unit and into-unit per game (not in the records; only the count is).
- Per-unit-type breakdown of grounding casts, and the Spire's grounding targets.
- Kite and per-weapon damage counters (not in the records).
- Whether the 22 short Skai games would have raised had they lasted (inferred from end ticks only).
- Fix or re-run of the failed use checks (the spec allows one revision round on a fresh seed; not done here by instruction).
- The per-cell reading of U-5 is shown, but the spec's intent (all draws or per cell) is not settled.

## Files

`earth_vs_skai/`, `earth_vs_water/`, `earth_vs_earth/` (each `balance.jsonl`, `balance.md`, `fights/`), `log_*.txt`, `rejected_*.jsonl`, `am.py`, `am_out.txt`, `rej.py`, this README.
