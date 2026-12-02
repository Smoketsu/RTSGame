<!-- rts/docs/reports/earth_e1/README.md -->
<!-- Report of build package E1 of rts/docs/specs/earth_faction.md (revision 2.1): what was built, every re-pin old to new with the reason, the Skai and Water unchanged checks, deviations from the spec, and what was not checked. Part of rts/docs/reports/earth_e1; the test log is suite_chunks.md. -->
# Earth E1 report

Branch `review/earth-e1-build`, started from `origin/main` at `f176235` (spec revision 2.1). Scope: core changes C1, C2, C3, all Earth data, the `TailoringMechanic` shell, the loader cross-checks, `earth_smoke.json`, the pinned fight settings and every E1 acceptance test. Not built: Attunement (E2), Recasting (E3), raised ground (E5).

## Why every hash moved, and why Skai and Water play unchanged

Three changes each move every state hash and content digest once, and nothing else:

1. **Content digest**: the Earth unit, research and faction files, the new `tuning/earth.json` keys and comments (the tuning digest hashes the file text), and `WeaponDefinition.AirDamageMultiplier` written after `CanTargetAirOnWater` (so every weapon's digest changes even where the key is absent).
2. **C2 hash layout**: `Simulation.ComputeStateHash` writes the incoming-hit hook count and Ids after the speed modifiers (the count is written in every match, so the layout changes even with no hooks).
3. **C1 hash layout**: `Unit.WriteHash` writes ticks, paid common, paid rare, health fraction and origin after each queued ID, and `PendingHitQueue.WriteHash` writes `PendingHit.DamageType`. These add bytes only when a queue entry or a pending hit exists.

Nothing in combat, economy or movement changed for a weapon without the key and a queue without a mechanic entry. The evidence: every trace and game below ends on the **same tick with the same winner** as before (only the hash differs), and the `--fights` records of Skai and Water are identical to `main` apart from `seed` and `state_hash` (see the last section).

## Pin table (old to new)

| Pin | Where | Old | New | Moved by |
| --- | --- | --- | --- | --- |
| smoke | `HarnessUnitTests.SingleRunMode_IsUnchanged`, `HANDOFF_UNITY.md` | `6032cbb453322ec8` | `b1ce6a7bd9467f9d` | 1, 2 (outcome unchanged: undecided, tick 599) |
| economy_smoke | `HarnessUnitTests`, `WorkerConstructionTests` (Wc22), `HANDOFF_UNITY.md` | `3c51166b41f970cb` | `fcc1c3c1ff6b32fe` | 1, 2 (undecided, tick 1499) |
| earth_smoke (new) | `EarthDataTests.E18_EarthSmokeRunsTwiceToOnePinnedHash`, `HANDOFF_UNITY.md` | none | `cf7aeb5ef06276a0` | first pin (undecided, tick 2399, 2400 ticks, seed 4322) |
| `aggressive_s5` trace (skai_vs_water, seed 20261026) | `FightSimTests.OldProfiles_FixedSeedGamesKeepTheirHash` | end 10557, `a8fdbab6b1d410a1` | end **10557**, `47bac1d5b3cba903` | 1, 2 (winner slot 0 unchanged) |
| `aggressive_s3` trace | same | end 7660, `118156933cdff0b5` | end **7660**, `fd8f610685909076` | 1, 2 (slot 0) |
| `V2ReferenceHash` (`ai_vs_ai.json`) | `SkirmishAiTests` | `0x94a98279b5b8d5c6` (winner 1, tick 5850) | `0x293ee3d4fbaaab81` (winner 1, tick **5850**) | 1, 2 |
| blind trace (water_vs_water, `abl_s2_blind`) | `SkirmishAiTests` | end 20401, `f2176c63a13a133e` (slot 1) | end **20401**, `a4faa226994138a9` (slot 1) | 1, 2 |
| `S3SelfTraceHash` | `AiVarietyTests` | `d878ce3acddac59a` (end 14986, signature `4c225c548f969261`) | `c57fe2624e9285c9` (end **14986**, signature unchanged) | 1, 2 |
| ablation skai_vs_water 2 | `AiHarassTests` H5, `AiPlacementTests` P6 | `0x65408b2a603bf005` (10475) | `0x3381f5044d3b1b38` (**10475**) | 1, 2 |
| ablation skai_vs_skai 3 | same | `0x48c9ed39b11e71a3` (9559) | `0x6705403522d85c40` (**9559**) | 1, 2 |
| ablation water_vs_water 2 | same | `0xd0e16f06d017b2e7` (12303, slot 1) | `0x3b161e2ecd2442a3` (**12303**, slot 1) | 1, 2 |
| `GoldenFinalHash` | `DeterminismTests` | `0x54d46ea1712e12de` | `0x0e789609dffd3c65` | 1 (earth.json text in the tuning digest, weapon digest field), 2 |
| no-splash fight | `NoSplashFightTests` | `13985676956117752642` | `4514408334221372326` | 1, 2 |
| `tutorial_01` (MissionRunner, `STATE_HASH`; not pinned in a test, quoted in notes) | run by hand: `MissionRunner --mission tutorial_01` | `72b270805ee1ce96` (won tick 726) | `ad03cb82848b2fe5` (won tick **726**) | 1, 2 |
| predictor accuracy (`OldProfiles_PredictJsonlByteIdentical`) | `FightSimTests` | 0.681 | unchanged | the test passes untouched |

`V2ReferenceHash` and the traces are not pinned to a tick by luck: each test still asserts the end tick and winner, and they pass. The ablation and trace values were produced with the shipped `--trace` path; the same commands run on the unchanged `main` binary reproduce the old values, so the method is the one the tests use. No other hash pin changed (`HashCoverageTests` pins nothing).

## Data and count updates that are not hash pins (deviation from "tests unchanged")

The spec says every existing combat, statuses, splash and AI test passes unchanged except the digest-driven pins. Shipping an Earth faction cannot satisfy that for tests that enumerate the shipped content; each of these was edited by extending the expected inventory with Earth, never by loosening a bound:

| Test | What it enumerated | Edit |
| --- | --- | --- |
| `DataLoaderTests.Factions_Load_WithMechanics` | 3 factions | 4, plus Earth's mechanic is `tailoring` |
| `DataLoaderTests.Units_Load_WithLayersAndValues` | 30 units; health 40 to 220 and speed 1.8 to 5 for every plain unit | 45 units; `earth.siege_beast` (400 health, speed 1.4) is asserted exactly and skipped, as the Leviathan already was |
| `WallTests.W15`, `GateTests.G15` | the two shipped walls and gates | three, `earth.stone_wall` and `earth.stone_gate` first |
| `PrerequisiteTests.T10` | the four gated units | six, `earth.guardian` and `earth.siege_beast` first |
| `ResearchTests.R15` | four research items, two equal trees | six items, three equal trees (Earth 50 / 300 / 75 s) |
| `SplashTests.A12` | every shipped weapon except four has no blast | `earth.siege_beast` added with radius 0.75 |
| `StructureMultiplierTests.B6` | every shipped weapon 1 except the Leviathan 1.5 | Bruiser 0.5, Lancer 0.3, Siege Beast 0.5 through one helper |
| `GroundingAbilityTests.D9` | only the Stormcaller has a grounding ability | the Gravity Spire too |
| `FightTests.Sweep_IsDeterministic` | floor trials of Skai and Water | floor trials of every faction with an HQ (the coordinator already plans them that way, spec E1-8) |
| `ReefDefenceHarnessTests.PairedFaction_Errors` | used `earth` as a faction that does not exist | uses `no_such_faction`; the test still asserts the rejection |

## Deviations from the spec and things that did not match the code

1. The spec text for E1-3 and C1 lists the new `ProductionEntry` fields; `Unit.EnqueueProduction` additionally validates its arguments (length at least 1, paid 0 to 100000, fraction in (0, 1], origin not null) and throws `ArgumentOutOfRangeException` or `ArgumentNullException`; the ranges are the spec's.
2. `UnitTrainedEvent` and `ProductionCancelledEvent` take `origin` as an optional last parameter (default `""`), so existing test constructors compile unchanged; both production sites pass the entry's origin.
3. `PendingHit` and `PendingHitQueue.Enqueue` take `damageType` as an optional last parameter (default `""`); `Rewrite` keeps the old value. A hit with an empty damage type skips the incoming-hit hooks (only a test-built hit has one).
4. A hook answer of exactly 1 skips the multiplication (an `!= One` guard, the one the spec asks for C3), and with no hook registered the hit code adds no arithmetic.
5. The loader's Earth cross-check lives in `EarthTuning.CheckReferences` (called by `DataLoader` after `CheckReferences`), because the core loader should not name a mechanic; `EarthTuning` already holds the faction tuning ("faction-tuning-in-core debt") and refers to `TailoringMechanic.MechanicId`.
6. Building radius, sight and supply columns the spec leaves out are taken from the Water equivalents: every Earth building has `radius_tiles` 0.5 (spec 3.2 gives none). The Gravity Spire has `supply` 1 as the table says and `is_static_defence` (so it also costs the static-defence supply, as `water.coral_turret` does).
7. The Earth research and unit comment lines say `Source: earth_faction.md <section>; placeholder`. The Lancer's `air_damage_multiplier` comment is the spec's exact line.
8. `earth_smoke.json` runs 2400 ticks (the first draft, 1800, ended before the Bruiser finished). It uses seed 4322.
9. `Rts.Sim.Tests/Earth/EarthDataTests.cs` also holds E1-8's earth_smoke test; the Skai and Water half of E1-8 is the existing `FightSimTests` trace test plus the offline `--fights` comparison below, not a new NUnit test (the comparison takes minutes per settings file).
10. The fight settings comment lines say "empty means every combat unit" and now also state that each file pins the 11 Skai and Water units.
11. `CHECK rule1_no_immunity` prints `38 targets checked` instead of `13` in every settings run: that check walks every unit of the data set, not the settings' units. Its verdict (PASS) is unchanged. No other `FIGHTS` or `CHECK` line changed.
12. Unity `.meta` files were created (random GUIDs) for the three new `rts/src/Sim` files so the PC session does not generate them; the new `rts/src/Sim/Factions/Earth/TailoringMechanic.cs.meta` and siblings should be reviewed by the PC session.

## E1-8: Skai and Water unchanged (`--fights`, offline)

Run with the Release harness, `--fights --fight-settings <file> --jobs 2`, on unchanged `main` (a copy made before any edit) and on this branch, for each of the four settings files. Compared with a throwaway script, ignoring `seed` and `state_hash`:

| Settings file | `fights.jsonl` records | identical | `state_hash` differs | `hq_floor.jsonl` old / new lines | lines naming `earth.` | rest identical |
| --- | ---: | --- | ---: | --- | ---: | --- |
| `fights.json` | 780 | yes | 780 | 60 / 126 | 66 | yes |
| `heldout.json` | 1904 | yes | 1904 | 76 / 150 | 74 | yes |
| `heldout2.json` | 1904 | yes | 1904 | 76 / 150 | 74 | yes |
| `roster_numbers_1.json` | 1092 | yes | 1092 | 64 / 132 | 68 | yes |

`seed` differs in 0 records (it derives from the fight ID and the base seed). The `FIGHTS` lines (decided, stalemates, dome absorbed, checks passed) are identical to `main` for all four files.

## Verification

- Full suite in chunks on the final code: `suite_chunks.md` (the totals are quoted in the report to the coordinator).
- Build: `dotnet build rts/RtsGame.sln` with warnings as errors, 0 warnings, 0 errors.
- Not checked: Unity (not touched; the PC session repeats the hash check per `HANDOFF_UNITY.md`); the Windows line-ending path; a mutation check of every new test; E2 to E5 behaviour (not built).
