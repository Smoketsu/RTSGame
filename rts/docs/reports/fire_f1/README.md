<!-- rts/docs/reports/fire_f1/README.md -->
<!-- Report of build package F1 of rts/docs/specs/fire_faction.md (revision 2): what was built, every re-pin old to new with the reason, the Skai, Water and Earth unchanged checks, the existing tests edited, deviations from the spec, and what was not checked. Part of rts/docs/reports/fire_f1; the test log is suite_chunks.md. -->
# Fire F1 report

Branch `review/fire-f1`, cut from `origin/main` at `4695740` (spec revision 2 and P-008 adopted). Scope: all Fire data (14 units, 2 research items, the faction file, every `tuning/fire.json` key including Burnout's), `FireTuning` and its loader checks, the terrain comment, `"scorching"` in the faction comment ranges, the `ScorchingMechanic` shell registered in `BuiltInMechanics`, `fire_smoke.json`, the F1 acceptance tests and the inventory edits. Not built: Scorching (F2), Burnout (F3), the AI plan (F4), the shot hook (F0, built on another branch; nothing here depends on it).

## Why every hash moved once, and why Skai, Water and Earth play unchanged

One change moves every state hash and content digest, once: the **content digest** gains the Fire unit, research and faction files, the `fire.json` text (the tuning digest hashes file text), the edited comment text of `terrain.json`, and the faction comment ranges. F1 changes no hash layout: `ScorchingMechanic` exists only in matches with a Fire player, so a Skai, Water or Earth match writes no new bytes except through the digest. Nothing in combat, economy or movement changed.

Evidence that play is unchanged: every trace and game below ends on the **same tick with the same winner** (and where the test pins one, the same play signature) as before; only the hash differs. The `--fights` records of all five pinned settings files are identical to `main` apart from `state_hash` (the `seed` is unchanged; see the last section).

## Pin table (old to new)

All old values were reproduced first on an unchanged copy of `main` (`git archive` of `origin/main` at the cut) with the same commands, so the method is the one the tests use.

| Pin | Where | Old | New | Outcome |
| --- | --- | --- | --- | --- |
| smoke | `HarnessUnitTests.SingleRunMode_IsUnchanged`, `HANDOFF_UNITY.md` | `b1ce6a7bd9467f9d` | `e91629021ebc2502` | undecided, tick 599 (unchanged) |
| economy_smoke | `HarnessUnitTests`, `WorkerConstructionTests` Wc22, `HANDOFF_UNITY.md` | `fcc1c3c1ff6b32fe` | `40b4d352b3931f29` | undecided, tick 1499 (unchanged) |
| earth_smoke | `EarthDataTests.E18_EarthSmokeRunsTwiceToOnePinnedHash`, `HANDOFF_UNITY.md` | `1616e3515b950326` | `c61e64bdfb128da5` | undecided, tick 2399 (unchanged) |
| fire_smoke (new) | `FireDataTests.F16_FireSmokeRunsTwiceToOnePinnedHash`, `HANDOFF_UNITY.md` | none | `51ee17d9f1a4384a` | undecided, tick 2399; Fire against Water, seed 6150241 (first pin) |
| `aggressive_s5` trace (skai_vs_water, seed 20261026) | `FightSimTests.OldProfiles_FixedSeedGamesKeepTheirHash`, `AiEarthPlanTests.Ai1_SkaiVersusWaterIsUnchanged` | `47bac1d5b3cba903` | `c51cc32a7055cace` | end **10557**, slot 0 (unchanged) |
| `aggressive_s3` trace | `FightSimTests` (same test) | `fd8f610685909076` | `955cb44ecb1fed81` | end **7660**, slot 0 (unchanged) |
| `V2ReferenceHash` (`ai_vs_ai.json`) | `SkirmishAiTests` | `0x293ee3d4fbaaab81` | `0x7f0c433e3f8fd4d2` | winner 1, tick **5850** (unchanged) |
| blind trace (water_vs_water, `abl_s2_blind`) | `SkirmishAiTests` | `a4faa226994138a9` | `4577ba9fe10a8674` | end **20401**, slot 1; play signature `f22e5d60d0327a5e` unchanged |
| `S3SelfTraceHash` | `AiVarietyTests` | `c57fe2624e9285c9` | `11fd147024eb8106` | end **14986**; play signature `4c225c548f969261` unchanged |
| ablation skai_vs_water 2 | `AiHarassTests` H5, `AiPlacementTests` P6 | `0x3381f5044d3b1b38` | `0x99d44c5bbf5d32af` | end **10475**, slot 0 (signature `76653797a4758cdc` unchanged) |
| ablation skai_vs_skai 3 | same | `0x6705403522d85c40` | `0xe0737f0183219ba1` | end **9559**, slot 0 (signature `71a6a2dbb1840f90` unchanged) |
| ablation water_vs_water 2 | same | `0x3b161e2ecd2442a3` | `0x37ccb69bfe8ee2ce` | end **12303**, slot 1 (signature `87df6c390f4a6b0f` unchanged) |
| `GoldenFinalHash` | `DeterminismTests` | `0x0e789609dffd3c65` | `0xb2f9b35a5f476794` | hash only |
| no-splash fight | `NoSplashFightTests` | `4514408334221372326` | `5671758511433450875` | hash only |
| `tutorial_01` (MissionRunner, run by hand; not pinned in a test) | `MissionRunner --mission tutorial_01` | `ad03cb82848b2fe5` | `499ea8ab3bb6ade9` | won tick **726** (unchanged) |

Every value in the old column matched what the unchanged-`main` copy printed for smoke, economy_smoke, earth_smoke, `ai_vs_ai`, both traces, the blind trace, `S3SelfTraceHash`, the three ablations and `tutorial_01` (the Golden, no-splash and test-only values are the old pins in the tests, which passed on `main`). `AiEarthPlanTests.Ai1` pins the same `aggressive_s5` trace as `FightSimTests`; it was not in E1's table because it was added later. No other hash pin changed (`HashCoverageTests` pins nothing). The predictor accuracy test passes untouched.

## Existing tests edited (inventories extended, never loosened)

| Test | What it enumerated | Edit |
| --- | --- | --- |
| `DataLoaderTests.Factions_Load_WithMechanics` | 4 factions | 5; Fire's mechanic is `scorching` |
| `DataLoaderTests.Units_Load_WithLayersAndValues` | 45 units; plain-unit health 40 to 220 | 59 units; `fire.pyroclast` (330 health, 1.8 t/s) asserted exactly and skipped from the band, as the Siege Beast and Leviathan |
| `WallTests.W15`, `GateTests.G15` | three walls, three gates | four, `fire.obsidian_wall` and `fire.obsidian_gate` in ordinal place |
| `PrerequisiteTests.T10` | six gated units | eight, `fire.magma_mortar` and `fire.pyroclast` |
| `ResearchTests.R15` | six items, three equal trees | eight items, four equal trees (Fire 50 / 300 / 75 s) |
| `SplashTests.A12` | seven weapons with a blast | Slagfist 0.75, Magma Mortar 1, Pyroclast 1 added |
| `StructureMultiplierTests.B6` | Leviathan 1.5, Bruiser 0.5, Lancer 0.3, Siege Beast 0.5 | Slagfist 0.5, Skyburner 0.4, Magma Mortar 0.5, Pyroclast 0.5 |
| `AirDamageMultiplierTests.E19_ShippedWeaponsLoadWithOne` | only the Lancer sets 0.75 | the Skyburner sets 1.1 (the spec's C3 inventory line) |
| `FightTests.Sweep_IsDeterministic` | floor trials of six matchups | ten matchups (Fire pairs added); the test passes |
| `AiProductionTests` (one constructor call) | `new Tuning(...)` with the shipped parts | passes `shipped.Fire`, because `Tuning` gained a `FireTuning` parameter |
| hash pins | the table above | values and a comment line each |

`GroundingAbilityTests.D9` is unchanged (Fire has no grounding) and passes. No other existing test failed.

## Deviations from the spec and things that did not match

1. **`EarthTuning.ReadIdList` and `ReadText` went from `private` to `internal static`** so `FireTuning` reuses them instead of copying them (`rts/src/Sim/Data/Tuning/EarthTuning.cs`, two words).
2. **`Tuning` constructor gained a `FireTuning fire` parameter** (after `earth`), `Tuning.Fire` property, `DataLoader.BuildTuning` and the known-file list; the one test constructor call was edited (above).
3. **`FireTuning.CheckReferences` takes the terrain tuning** (`CheckReferences(content, terrain, filePath)`) for the deep-water threshold; the spec names no signature. The boil depth is checked there (below the threshold, a whole multiple of 1/256 by the `value x 256` fraction-bits test), the constructor holds the ranges. The raw lower bound of `scorch_boil_deep_remaining_depth` in the constructor is 1/256 (0.00390625), the smallest depth that can be a whole multiple of 1/256 above 0.
4. **`fire_smoke.json`**: "player 1 fire, player 2 water" is read as slots 0 and 1 (the other scripts' numbering). Fire is the north-west player (Caldera at (7, 7), Rooted), Water is at the far corner as in `economy_smoke.json`. Seed 6150241: found on 0 of the `origin` branches (`git grep -q -w` over every `git branch -r`; positive control: 4322 is found on 40). The script spawns one `water.reef_runner` midfield at tick 1000 (unit 11) and attack-moves the first Slagfist (**unit 12**, appears at tick 1009) onto it at tick 1010: the first draft's Spoutling killed the Slagfist, the Reef Runner does not. The Slagfist lands 9 blows from tick 1276 and kills it at tick 1468. The second Slagfist is ordered at tick 1300 (the stock covers it only then; the orders at 600, 700 and 1000 were rejected for resources). No command is rejected. **F3's `burnout` line should name unit 12, in the window of ticks 1276 to 1468.**
5. **`--fights` tool output:** the five settings files give `fights.jsonl` identical to `main` apart from `state_hash`, and `hq_floor.jsonl` identical except the added Fire lines (below). Two verdict lines change text, not verdict: `CHECK rule1_no_immunity PASS` prints `75 targets checked` instead of `38` (it walks every unit of the data set, as E1 noted), and `CHECK rule6_hq_floor FAIL` names the first failing trial, which is now `skai.stormcaller x10 vs fire.caldera: 12.5 s` (spec 4.3 lists it) instead of `... vs skai.great_aerie: 11.0 s`; both stay FAIL, and `FIGHTS fights=... checks_passed=2 of=8` is identical. This is why my comparison of "FIGHTS and CHECK lines identical" says NO in the raw table below, for exactly those two lines.
6. **F1-2** tests each numeric key at a value just outside each bound (below the minimum, above the maximum), not at plus and minus one exact step of its own resolution; the boil depth also has its own cases (0.5 equal to the threshold, 0.3 not whole). Only `scorch_units` has a list-length test (the two lists share one reader).
7. **F1-3** checks the mechanic's hash by feeding its `WriteHash` to a `StateHasher` and comparing it with a hasher fed three zero ints (same hash, same byte count), not through `Simulation.ComputeStateHash`.
8. **F1-4** uses real shipped data in a `fire` against `skai` match. The Roc Rider is spawned first and grounded (Grounded status and layer override, as the statuses tests do) before the shooter spawns, because the air multiplier is read at fire time.
9. **Unity `.meta` files** (random GUIDs) were created for `FireTuning.cs` and `ScorchingMechanic.cs`; the PC session should review them. `Fire/README.md.meta` already existed.
10. **Suite chunking:** my Ai chunk set includes `AiEarth` (`AiEarthPlanTests`, 4 tests), which E5's five Ai filters did not name; see `suite_chunks.md`.
11. **`main` moved while this branch was built**: `origin/main` now holds F0 (`331b321`) and the AI abilities merge (`cd811df`). This branch is based on `4695740`. The coordinator should expect to re-check the pins above after merging (F0 is a zero-pin change; the AI abilities work is outside this report).

## E1-8 equivalent: Skai, Water and Earth unchanged (`--fights`, offline)

Run with the Release harness, `--fights --fight-settings <file> --jobs 2`, on unchanged `main` (a copy made before any edit, `git archive` of the cut) and on this branch, for each of the five pinned settings files. Compared with a script, ignoring `seed` and `state_hash`:

| Settings file | `fights.jsonl` records | identical | `seed` differs | `state_hash` differs | `hq_floor.jsonl` old / new lines | new lines naming Fire | rest of `hq_floor` identical |
| --- | ---: | --- | ---: | ---: | --- | ---: | --- |
| `fights.json` | 780 | yes | 0 | 780 | 126 / 216 | 90 | yes |
| `heldout.json` | 1904 | yes | 0 | 1904 | 150 / 248 | 98 | yes |
| `heldout2.json` | 1904 | yes | 0 | 1904 | 150 / 248 | 98 | yes |
| `roster_numbers_1.json` | 1092 | yes | 0 | 1092 | 132 / 224 | 92 | yes |
| `earth_faction.json` | 1026 | yes | 0 | 1026 | 132 / 224 | 92 | yes |

No Fire unit enters any fight (the settings pin explicit unit lists; checked by the identical record counts and contents). The only lines of the run output that differ are the two verdict-line texts in deviation 5.

## Verification

- Full suite in chunks on the final code: `suite_chunks.md` (totals quoted in the report to the coordinator).
- Build: `dotnet build rts/RtsGame.sln -c Release`, 0 warnings, 0 errors.
- Harness `fire_smoke.json` twice: `STATE_HASH=51ee17d9f1a4384a` both times, 0 rejected commands.
- Not checked: Unity (not touched; the PC session repeats the hash check per `HANDOFF_UNITY.md`); the Windows line-ending path; a mutation check of the new tests; F2 to F4 behaviour (not built); the sim-reviewer pass (to be requested by the coordinator for the `rts/src/Sim` files listed in the builder's report).
