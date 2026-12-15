<!-- rts/docs/reports/flood_rules_balance/README.md -->
<!-- Result of the flood-rules A/B balance measurement (origin/main c7b91b8 against origin/review/flood-rules-fix f822f3c), headless, prototype_1v1, aggressive_s5_rxdd both seats. Branch review/flood-balance. Docs only. -->
# Flood-rules balance A/B (15 Dec 2026)

Measurement only: no code, data or tuning changed. Everything was fixed in `PREDECLARED.md` (pushed as `ae3182c` before the first game); one naming correction is listed under "Deviations". There is no pass or fail; the developer decides.

## Result in one paragraph

On 72 games per Water pairing and arm, **no Water pairing moved** (all sign-test p are 1.0; "moved" is p below 0.05). Water wins 22 of 72 against Fire in both arms (the same 22 games, 0 discordant pairs), 29 against 28 against Earth (1 discordant pair, control only), 7 against 6 against Skai (1 discordant pair, control only). No game ended undecided in any cell or arm. The three non-Water cells give identical winners, end ticks and play signatures in both arms (24 games), so the change did not reach games without Water. The candidate does change play in Water games (36 to 42 of 72 play signatures differ in the Fire and Earth cells) but not who wins, except two games out of 216 and three of the 24 mirror games.

## Setup

| Item | Control (`ctl`) | Candidate (`new`) |
| --- | --- | --- |
| Ref and commit | `origin/main` `c7b91b8410b0873ec5c3cd891675cae8e1ea0063` | `origin/review/flood-rules-fix` `f822f3c5320e61d2d8b351f3689021529551c390` |
| Build | own clone, `dotnet build rts/RtsGame.sln -c Release -v q`, 0 errors | same |
| `content_digest` | `c659d87052519dd5` | `4dacae6075f5858d` (differs: `fire.json` gained `scorch_source_boil_depth_per_hit`) |
| Binary and data | each arm's own BalanceHarness build and its own `rts/data`, copied to a fixed folder before the first game | same |
| Map, profile | `prototype_1v1`, `aggressive_s5_rxdd` in both seats | same |
| Base seed | 5738206419273, one seed for every cell (derived seeds in `PREDECLARED.md`; the records of both arms carry equal seeds in every game) | same |
| Command | `--balance --profile aggressive_s5_rxdd --maps prototype_1v1 --matchups <cell> --games <n> --seed 5738206419273 --jobs 2`, `RTS_CHUNK_GAMES=1` | same |

Seats alternate by game index (even g: first-named faction in slot 0), so 72 games are 36 per seat order. Raw outputs (`balance.jsonl`, `balance.md`, logs, the harness binaries) are in the scratch folder `/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/flood_balance/{out,fixed}` and are not in the repository. `games.csv` has one row per game and arm (528 rows). `analysis_out.txt` is the full output of `analyze_flood.py`.

## Water pairings (Water wins of 72; Wilson 95 percent interval in percent)

| Pairing | Control | Candidate | Both | Control only | Candidate only | Neither | Sign-test p | Moved |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Water against Fire | 22 (21.1 to 42.0) | 22 (21.1 to 42.0) | 22 | 0 | 0 | 50 | 1.000 | no |
| Water against Earth | 29 (29.7 to 51.8) | 28 (28.5 to 50.4) | 28 | 1 | 0 | 43 | 1.000 | no |
| Water against Skai | 7 (4.8 to 18.7) | 6 (3.9 to 17.0) | 6 | 1 | 0 | 65 | 1.000 | no |

Context only, not applied: Water should win at least 12 of 72 against Fire (22 and 22 here); Earth should win 47 to 60 of 72 against Water (Earth wins 43 control and 44 candidate here, no undecided games).

By seat (Water wins of 36): Fire cell control 11 / 11 (Water in slot 0 / slot 1), candidate 11 / 11; Earth cell control 13 / 16, candidate 12 / 16; Skai cell control 5 / 2, candidate 5 / 1.

| Cell | Median end tick control / candidate | Undecided control / candidate | Distinct final hashes control / candidate | Games with a different winner / end tick / play signature |
| --- | --- | --- | --- | --- |
| `fire_vs_water` (72) | 12101.5 / 12101.5 | 0 / 0 | 72 / 72 | 0 / 34 / 36 |
| `earth_vs_water` (72) | 12467 / 12584 | 0 / 0 | 72 / 72 | 1 / 37 / 42 |
| `skai_vs_water` (72) | 12664 / 12674.5 | 0 / 0 | 72 / 72 | 1 / 10 / 10 |
| `water_vs_water` (24) | 11283.5 / 12724.5 | 0 / 0 | 24 / 24 | 3 / 15 / 16 |

Water mirror (24 games, no test): slot 0 wins 12 and slot 1 wins 12 in the control; slot 0 wins 9 and slot 1 wins 15 in the candidate; 3 of 24 games have a different winner. The median game is 1441 ticks longer in the candidate (11283.5 against 12724.5); at 24 games and an unpaired comparison this is not a tested difference.

All 72 state hashes of every 72-game cell are distinct in both arms (no duplicate games). Every game differs in state hash between arms (the content digest differs), so the hash difference alone says nothing; the winner, end tick and play signature columns do.

## Non-Water identity check

| Cell (games) | Different winner | Different end tick | Different play signature | Different state hash | Median end tick (both arms) |
| --- | --- | --- | --- | --- | --- |
| `earth_vs_fire` (8) | 0 | 0 | 0 | 8 | 12895.5 |
| `fire_vs_skai` (8) | 0 | 0 | 0 | 8 | 12262.5 |
| `earth_vs_skai` (8) | 0 | 0 | 0 | 8 | 10902.5 |

As expected: no difference in winners, end ticks or play signatures; state hashes differ in all 24 games because the digest differs. No cell had an undecided game.

## Water telemetry the harness already records

The records carry per-slot mechanic counters (`summary0.mechanics`, `summary1.mechanics`). None counts flooded tiles, water totals, boil events or spill events, and nothing was added. The nearest counters, summed over all games and both slots of the cell (control against candidate):

| Cell | `flood_source` | `drench` | `raise_ground` | `scorching` | `burnout_doused` |
| --- | --- | --- | --- | --- | --- |
| `fire_vs_water` | 735 / 733 | | | 20640 / 20432 | 1799 / 1802 |
| `earth_vs_water` | 842 / 841 | | 140 / 140 | | |
| `skai_vs_water` | 562 / 562 | 2303 / 2295 | | | |
| `water_vs_water` | 520 / 532 | | | | |
| `earth_vs_fire` | | | 8 / 8 | 2649 / 2649 | |

`flood_source` counts uses of the Water ability that creates a flood source, not flooded tiles. The counts are near equal, so the data do not show a changed amount of flooding; the candidate's changes (routing, release tile, flow order, scorch boil) are not visible in any counter.

## Reproduction

`water_vs_water` (24 games) was re-run once per arm with the same command into `out/ctl_rerun` and `out/new_rerun`: all 24 state hashes and all 24 play signatures are identical to the first run in both arms. The other cells were run once.

## Deviations and notes

- **Matchup name.** `PREDECLARED.md` names the Fire against Earth identity cell `fire_vs_earth`; the harness refuses that name ("must list its factions in ordinal order; use `earth_vs_fire`"), so both arms ran `earth_vs_fire` (8 games) afterwards, with the same command and the same base seed. Its derived seeds differ from the ones listed for `fire_vs_earth` (the matchup name is part of the derivation) and were not listed beforehand; the seed checker had covered `earth_vs_fire` (games 0 to 71) among its 36 cells, 0 collisions with spent seeds. Equal seeds in both arms were checked from the records. Nothing else was changed and no game was discarded.
- **Parallelism.** The control and candidate cells ran one cell at a time at `--jobs 2`. The two reproduction re-runs ran at the same time (4 workers together) for part of the time, against the instruction of 2.
- **No container restart or failed cell** happened; no output was discarded.
- **`origin/review/timing-ab` did not exist** on origin when the seed was chosen (`git ls-remote --heads origin`), so its seed was not avoided.
- A 72-game cell took 30 to 45 minutes under load; the whole run about 4.6 hours.

## Not run or not checked

- Other maps, other profiles or difficulties, other seeds: one seed, `prototype_1v1`, `aggressive_s5_rxdd` only.
- Whether the flood-rules change has an effect that these AI games do not exercise (the AI may rarely place flood sources where routing off raised ground matters); no tile-level flood measurement was made because the harness records none.
- The mirror cell has no paired test and 24 games; the non-Water cells have 8 games each.
- The candidate's test suite and any review of its code: not part of this measurement.
- A smaller effect than a handful of discordant games is not detectable at 72 games per cell: the sign test needs at least 6 discordant pairs all in one direction to reach p below 0.05.
