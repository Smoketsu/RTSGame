<!-- rts/docs/reports/fire_f0/README.md -->
<!-- Short report for Fire package F0 (core change FC-1, IShotFiredHook). Part of rts/docs/reports/fire_f0. -->
# Fire F0: the shot-fired hook (FC-1)

Built as `rts/docs/specs/fire_faction.md` section 5 (FC-1) and the F0 package specify, following the `IIncomingHitHook` pattern.

- `Combat/IShotFiredHook.cs` (new): `Id`, `OnShotFired(sim, attacker, target, weapon)`.
- `Simulation.RegisterShotFiredHook` (match start only, sorted by Id ordinal, empty or duplicate Id throws) and `ShotFiredHooks`.
- `CombatSystem.Fire` calls each hook once per shot, after the dome block (a shell absorbed in full returns first, so calls nothing) and before the hit lands or is queued.
- `ComputeStateHash` writes the hook count and Ids after the incoming-hit hook Ids and before the hand-over policy, only when at least one shot hook exists.
- Headers updated: `CombatSystem.cs`, `Simulation.cs` (step 6c, hash order), `docs/specs/README.md` (hash-order paragraph).
- Tests: `Sim.Tests/Combat/ShotFiredHookTests.cs`, 7 tests (SF-2 three, SF-3, SF-4 two, SF-5). SF-1 is the unchanged suite. `CombatRig` gained an optional `shotHooks` constructor argument (existing callers unchanged).

Pins, all unchanged: smoke `b1ce6a7bd9467f9d`, economy_smoke `fcc1c3c1ff6b32fe`, earth_smoke `1616e3515b950326`, `aggressive_s5` `47bac1d5b3cba903` end 10557, `aggressive_s3` `fd8f610685909076` end 7660. Full suite: see `suite_chunks.md` (1497 passed, 0 failed).

Not covered by a test: the spec's "shot at an ownerless target" and "0-damage shot" cases (the call sits outside both conditions in code, by construction).
