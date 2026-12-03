<!-- rts/docs/reports/fire_f4/README.md -->
<!-- Report of building Fire package F4 of rts/docs/specs/fire_faction.md (the Fire AI plan and openings, rule AI-1, rule BU, harness detectors and cells). Part of rts/docs/reports. -->
# Fire F4: AI plan, anti-air floor, Burnout rule, harness

Branch `review/fire-f4`. No file under `rts/src/Sim` or `rts/src/Game` changed. Full suite: `suite_chunks.md` (1626 tests, 0 failed).

- `rts/src/Ai`: `AiAirFloor.cs` (rule AI-1), `AiAbilities.ChooseBurnout` and `AiBrainAbilities.BurnoutRule` (rule BU, runs first inside rule AB), plan keys `min_anti_air_share` and `anti_air_trigger_supply`, `abilities.burnout` (`AiBurnoutUse`), view fields `BurnoutHealthCost` and `BurnoutReadyTick`, intent `AiIntentKind.Burnout`.
- Data: the `fire` plan (block, three openings, `abilities.burnout`) byte-identical in `aggressive_s5` and the six candidates; `harness_batch.json` matchups gain the four Fire cells.
- Harness: detectors `scorching` and `burnout`.
- Also in this branch (coordinator review fixes for A3 to A5): A4-7 queue-full test, `TryStartWalk` parameter docs and variable comments, openings comment source, raise reach clamp with test `A3_3b`.

## AI games (seed 20261026 through the harness command line, `prototype_1v1`, `aggressive_s5` both sides, 2400 s)

| Game | Winner | End tick | Fire Burnout casts | Fire units trained, anti-air share | Rejected | State hash |
| --- | --- | --- | --- | --- | --- | --- |
| earth_vs_fire | Fire (slot 1) | 16759 | 112 | 149 (Ember Slinger 33, Slagfist 35, Skyburner 81), 0.77 | 1 `build_structure` tile_blocked | d21003a31881c726 |
| fire_vs_fire | slot 0 | 11944 | 81 and 93 | 115 and 96, 0.75 and 0.83 | 0 | 5b17d071c816fbfd |
| fire_vs_skai | Skai (slot 1) | 10582 | 42 | 64 (Ember Slinger 37, Slagfist 17, Skyburner 10), 0.73 | 1 `build_structure` tile_occupied | f128adf3b12f5b64 |
| fire_vs_water | Fire (slot 0) | 9876 | 61 | 82, 0.71 | 0 | ecc0ad808363c9c2 |

Anti-air share counts Skyburner and Ember Slinger over all Fire combat units trained (workers excluded), from the trace's `trained=` columns.

## Deviations and findings

1. **Rejected commands (acceptance condition, not met).** `earth_vs_fire` and `fire_vs_skai` each have one rejected `build_structure` (tile_blocked, tile_occupied). It is a structure placement, not a Burnout command: no game has any Burnout rejection reason (the test asserts that none of no_ability, on_cooldown, insufficient_health, under_construction, unknown_unit, not_owner occurs). The Fire AI builds Braziers (rule 3c); the rejected build is probably a unit standing on the tile when the order applies. I did not change placement code (it would move the pinned Skai and Water games). Test AI-2 therefore hard-asserts the Burnout reasons and raises an NUnit warning (shown as "skipped") for any other rejection. The coordinator decides whether the spec's "0 rejected" stands.
2. **View and intent names.** The spec's generic `AiUnitView.Abilities` list and `AiIntentKind.UseAbility` were not built: A1 built per-faction fields, so by the "A1 names win" rule Burnout adds `BurnoutHealthCost` (0 = cannot cast), `BurnoutReadyTick` and `AiIntentKind.Burnout = 14` / `AiIntent.Burnout(unit)`. BU-11 reads those fields.
3. **Rule order in rule AB.** `burnout` runs before `grounding`, `raise_ground`, `recast` (ordinal rule ID, as A1 documented).
4. **"Pummeler"** in the BU scenes is the two-supply `water.grasper`.
5. **AI-1 and AI-2 seeds.** The Earth pins (`c7730373cc2139f8` end 10834, `8116f98ef958746e` end 12934) are the raw-seed `GameRunner` games of A5-4; the harness command line derives its own game seed from 20261026 and gives other games (earth_vs_skai 10838). AI-1 uses `GameRunner` for them; the Fire games use the command line, as the spec's P-2.
6. AI-3 "counter-mix off" is tested on `AiAirFloor.Apply` with the plan composition as the mix, not through the brain.
7. Optional extra from the coordinator (a health-1.5 case in `ScorchingTests` S-9) not added.

## Seeds

No new seed. 20261026 is the spec's seed and already in use; none of 20261128, 20261219, 20261223 appears in my files.

## Inventory tests touched

`AiAbilityPlanTests` (anchor and strip helpers stop before the fire plan; A1-1 allows fire abilities; detector order `raise_ground, recast, scorching, burnout`), `AiEarthAbilityTests` (A2-7 widened to fire, `RecastProfile` openings search before the fire plan, A4-7, new A3-3b), `SkirmishAiTests` (plan count 4 for the seven Earth and Fire profiles), `AiOpeningTests` (fire opening string), `BurnoutTests` B-10(b) (no-scorch assertion, per the coordinator).

## Changelog bullets

- Fire AI: the `fire` plan with three openings (fire_standard, fire_pressure, fire_artillery_tech) in `aggressive_s5` and six candidate profiles; rule AI-1 anti-air floor (`min_anti_air_share`, `anti_air_trigger_supply`); rule BU, the AI casts Burnout, through rule AB (`abilities.burnout`).
- Harness: `scorching` and `burnout` mechanic detectors; `earth_vs_fire`, `fire_vs_fire`, `fire_vs_skai`, `fire_vs_water` matchups.
- AI review fixes for A3 to A5: raise reach clamped at 0, parameter docs, queue-full test made effective.
