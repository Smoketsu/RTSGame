<!-- rts/docs/reports/earth_e3/README.md -->
<!-- Report of Earth package E3 (Recasting at the Shaping Structure) per rts/docs/specs/earth_faction.md revision 2.1: what was built, the pin table, deviations and gaps, the existing assertions that were edited, and what was not checked. Part of rts/docs/reports/earth_e3. -->
# Earth E3: Recasting (report)

Branch `review/earth-e3-build`, from `origin/main` (E1 and E2 merged). Suite log: `suite_chunks.md` (1466 tests, 0 failed, on commit `8f9356c`).

## Built
- `Factions/Earth`: `RecastUnitCommand` (kind `recast_unit`), `RecastUnitCodec`, `RecastUnitScriptParser`, `UnitRecastEvent` (`TailoringEvents.cs`); registered in `BuiltInMechanics` (codec and script parser, `ScriptParsers` still sorted by type). `TailoringMechanic.IsTailoringUnit` is the only change to the mechanic; no mechanic state, no hash change.
- Rejections in the spec's order; price, length, range and stations from `earth.json` (nothing in code). The unit is removed with reason `recast`, and the station queues the entry (stored length, price, health fraction, origin `tailoring`) through the C1 queue; cancel and station loss use the existing core behaviour.
- Harness: `SummaryObserver` and `GameTrace` charge `UnitRecastEvent` as army spend, ignore `UnitTrainedEvent` with an origin and `UnitRemovedEvent` reason `recast`.
- AI intel: `SkirmishAiController` reads `UnitRemovedEvent` (see deviation 3). Campaign: `ConditionEvaluator` counts only `UnitTrainedEvent` with an empty `Origin`.
- Tests: `Sim.Tests/Earth/RecastTests.cs` (R-1 to R-6, R-10), `Sim.Tests/Earth/RecastIntegrationTests.cs` (R-7 codec and script, R-8, R-9), `Replay.Tests/RecastReplayTests.cs` (R-7 replay: `REPLAY OK`).

## Pin table
No pin moved, so nothing was re-pinned and `HANDOFF_UNITY.md` is unchanged.

| Pin | Value | Result |
| --- | --- | --- |
| smoke | `b1ce6a7bd9467f9d` | unchanged (harness run) |
| economy_smoke | `fcc1c3c1ff6b32fe` | unchanged (harness run) |
| earth_smoke | `1b85193f94a7d805` | unchanged (harness run) |
| `aggressive_s5` trace | end tick 10557, hash `47bac1d5b3cba903`, winner slot0 | unchanged (`FightSimTests`, passes with the existing pin) |
| `aggressive_s3` trace | end tick 7660, hash `fd8f610685909076`, winner slot0 | unchanged (same test) |
| `V2ReferenceHash`, `S3SelfTraceHash`, ablation hashes, `tutorial_01` | existing | unchanged (their tests pass with no edit) |

The AI-intel change did not move any Skai or Water trace hash.

## Existing test assertions edited (approved by the coordinator, command inventory only)
- `Sim.Tests/Commands/CommandCodecTests.cs`: `builtIn.Count` 21 to 22 (line 144) and `registry.Count` 21 to 22 (line 371); a `RecastUnitCommand` sample in `Samples()`; `using Rts.Sim.Factions.Earth`.
- `Net.Tests/CodecTests.cs` and `Replay.Tests/CodecTests.cs`: a `RecastUnitCommand` sample in each `Samples()`; the `using`.
No other existing assertion changed.

## Deviations and gaps
1. **Wire version (coordinator decision).** `MessageCodec.ProtocolVersion` stays 3 and `ReplayFormat.CurrentVersion` stays 2. The command set grows by one kind but no existing layout or field meaning changed, and the `cast_wave` kind was added the same way. A peer or build without the codec gets a clean "unknown command kind" error; replays without recasts read unchanged.
2. **Attunement on recast:** none carried over (new ID), as spec 2.2 rule 7 says. Not a gap.
3. **AI intel.** The spec says "drop an enemy on any `UnitRemovedEvent`". That event has no owner, so the controller records the removal only when the unit is in `Memory.LastVisibleEnemyTypes` (enemies seen at the last think), the only IDs `AiIntel.UpdateModel` reads. Own units, and enemies not seen at the last think, are no longer queued in `PendingEnemyKills`; `UpdateModel` ignored them before as well. No trace moved.
4. **Harness cancel refund.** The harness never refunded cancelled train entries. It now refunds only entries with a non-empty `Origin` (recasts), so a recast's spend nets to zero and train behaviour is untouched. The `GameTrace` refund is totals-only, as the build-order refund there already was.
5. **R-4 station loss** is tested with a one-health station shot by an enemy Windrunner (no despawn command exists); R-5 and R-6 use a test-local `base_supply` of 60 or fill units to the cap.
6. **Test positions.** Scenes that need vision or free spawn tiles use (30.5, 30.5) rather than (10.5, 10.5): the shipped `greybox_1v1` map did not let the Windrunner see, or the station spawn, around (40, 40); the R-1 to R-6 scene uses the spec's (10.5, 10.5).

## Hash coverage
E3 adds no hashed field: the recast lives in the C1 queue entry, whose five fields already have flip tests (E1-6). R-10 checks that two runs agree and that recasting one tick later changes the hash.

## Changelog bullets
- Earth E3: `recast_unit` command (codec, script kind, `unit_recast` event): a Tailoring unit near a Shaping Structure is removed (reason `recast`) and re-queued as another Earth unit keeping its health fraction; price, length, range and stations come from `earth.json`.
- Harness charges recasts as spend and ignores them as trained units and losses; the AI enemy model drops an enemy that leaves the world by any removal; campaign "trained" counts skip recast units. No pin moved; protocol version 3 and replay format 2 kept.

## Not checked
- NUnit 4.2.2 (CI) was not run; the tests use plain `[Test]`, `Assert.That` and `Expect` and were run on the local NUnit only.
- The campaign test (R-9) and the AI-intel test were not mutation-checked against the old code.
- The sim-reviewer pass is still due for the `rts/src/Sim` files and `SkirmishAiController.cs`.
- Unity was not touched.
