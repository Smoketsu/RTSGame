<!-- rts/docs/reports/ai_abilities_a1a2/README.md -->
<!-- Report of building packages A1 and A2 of rts/docs/specs/ai_earth_abilities.md (the abilities plan object and plumbing; Guardian casters and Gravity Spire grounding). Part of rts/docs/reports. -->
# AI Earth abilities, packages A1 and A2

Branch `review/ai-abilities-a1a2` (from `origin/main` `8323f5f`). No file under `rts/src/Sim` or `rts/src/Game` changed; no core change was needed. Full suite: `suite_chunks.md` (1518 tests, 0 failed).

**A1 (no behaviour).** `AiAbilityPlan` and its sub-objects parse from the optional `abilities` object of a faction plan (`AiProfile.cs`), carried by `WithOrders` and the forced-opening copy. The view reads the raise ready tick (`TailoringMechanic`) and the Earth tuning (`AiWorldView.cs`). `RaiseGround` (12) and `RecastUnit` (13) intents become the Sim commands (`AiIntent.cs`). `AiMemory` holds the rule RG and RC fields. Rule SU reads one ordered support-entry list (plan `support_units` with `use_support_units`, then `abilities.casters`); `CastGrounding` takes its two numbers as parameters; `AiBrainAbilities.cs` (+ `.meta`) runs rule AB. Two detectors, `raise_ground` and `recast`, are appended to `MechanicDetectors.All`. Tests A1-1 to A1-6 and A1-9 in `AiAbilityPlanTests.cs` (A1-7 and A1-8 are the existing P2/P2b and pin tests).

**A2.** `abilities.casters` (Guardian: 1 per 16 army supply, max 2, needs ground or water) and `abilities.grounding` (3, 4) go byte-identically into the seven profiles `aggressive_s5` and `_e`, `_kite`, `_mid`, `_s`, `_fp2`, `_rr`; rule `grounding` calls `CastGrounding` with the plan's numbers only when `use_casts` is false. Tests A2-1 to A2-8 in `AiEarthAbilityTests.cs`.

**Pins unchanged** (suite chunks passed): smoke `b1ce6a7bd9467f9d`, economy_smoke `fcc1c3c1ff6b32fe`, earth_smoke `1616e3515b950326`, `aggressive_s5` Skai-versus-Water `47bac1d5b3cba903` end 10557 (`AiEarthPlanTests.Ai1`), `aggressive_s3` `fd8f610685909076` end 7660.

**Games (information only; seed 20261026, `prototype_1v1`, `aggressive_s5` both sides, 2400 s, traced):**

| Game | Result | End tick | Hash | Earth trained | Earth `cast_grounding` issued | Rejected by Earth |
| --- | --- | --- | --- | --- | --- | --- |
| earth_vs_skai | slot1 (Skai) wins | 12283 | `de8a8308690239d1` | Guardian 5, Bruiser 36, Lancer 40, Sentinel 6 | 4 | 0 |
| earth_vs_water | slot0 (Earth) wins | 13637 | `cadcdf2b6c87a30e` | Guardian 4, Bruiser 62, Lancer 47, Sentinel 5 | 0 (no flyers) | 0 |

Existing tests touched: none changed except that no test was edited; inventory-style assertions live in the new tests (A1-1 allows `abilities` on the earth plan of `aggressive_s5*`, A2-7 is the strict inventory). Not checked: the A-M measurement and use checks U-1 to U-5 (later packages), Unity.
