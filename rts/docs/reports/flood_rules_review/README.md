<!-- rts/docs/reports/flood_rules_review/README.md: determinism and architecture review of the candidate flood-rules commit b4bbce1 (branch review/art-v18), by the sim-reviewer on 15 Dec 2026. The commit is not on main. -->
# Review of b4bbce1: flood routing, spills, Fire boil on sources

**Verdict: not ready to merge.** It can merge after the fixes below, once the developer has settled design questions 1 and 2 (they change spec text, not only code). Four blockers. It builds cleanly, breaks one behavioural test and moves two pinned hashes. The "shoreline evaporation" and "ownership tracking" in the commit message and the V18 plan are not in the diff.

Reviewed: `f99c2cb` plus `b4bbce1` only (without the timing commit `5155639`), in a scratch clone. Line numbers are in the post-commit files. No expected value was edited.

## Build and tests

- Build: `dotnet build rts/RtsGame.sln -c Release -v q`, 0 warnings, 0 errors.
- Narrow fixtures (FloodingTests with WavePreview, ScorchingTests, BurnoutTests, RaiseGroundTests, TerrainAndPathingTests, DeterminismTests, WaterAntiAirTests): 136 run, 1 failed.
  - `RaiseGroundTests.G4_WaterLeavesRaisedTilesAtTheNextUpdateAndStaysOut` is a behavioural break, not a pin movement. Before, the centre tile of a raised patch had no neighbour that would take its water, so its 64 drops were reported as `displaced_off`. Now `RouteRaised` moves the water through the patch to its outer edge and the event never fires. That matches the V18 plan and contradicts the shipped spec (`specs/earth_faction.md` 2.4 and G-4: lowest neighbour, ties N, E, S, W, loss reported).
- Pinned hashes: `AiHarassTests.H5_AblationPlaysThePreAiHGame` and `AiPlacementTests.P6_AblationPlaysThePreAiPGame` fail on "water_vs_water game 2" (expected 7451201867775150725, got 17050967032411533027). Consistent with a legitimate movement (a Water mirror with no Fire; the flow band order and release tile changed). Both stop at the first mismatch, so later games may move too. `SkirmishAiTests.AiVsAi_FinalHash_MatchesTheV2Reference` and `HarnessUnitTests` pass.

## Blockers

1. `ScorchingMechanic.cs:327`: `Math.Min(before, FloodMath.DropsPerDepthUnit / 4)` hard-codes the 64-drop cap on boiling around a source (the "proposed shoreline cap"). Tuning numbers live in data: add a key to `rts/data/tuning/fire.json` with its comment line, `FireTuning` and loader validation.
2. `ScorchingMechanic.cs:20, 326-330, 363, 373`: Fire has `using Rts.Sim.Factions.Water` and calls `FloodMath`. A faction mechanic may not reference another faction (architecture rule 4; `specs/fire_faction.md` says boiling "names no other mechanic"). Move the drop and depth conversion into the core, or expose it through a shared interface.
3. `ScorchingMechanic.cs:222-224`: Fire keeps its own copy of "is this an active flood source", and it differs from `FloodingMechanic.IsActiveSource` (no flooding-faction check; a source needs a footprint, so a Tidecaller never counts). One core query for both.
4. `RaiseGroundTests` G4 fails because the behaviour contradicts the spec, with no spec or test change. Developer decision first, then spec and test together.

## Major

5. `FloodRules.cs:256-267`: `RouteRaised` fills one outlet up to its room (up to 1024 drops) before the next. Ties go to breadth-first discovery order, north first. Deterministic, but north and west outlets fill first and one edge tile can become a deep column. Break ties explicitly by (level, tile index) and decide whether to split across outlets.
6. `FloodRules.cs:239`: a raised tile inside its own team's no-flood mask now loses all its water as `displaced_off`; before, `Displace` moved it to a neighbour. Keep the old order or document the change.
7. `ScorchingMechanic.cs:318`: the source rule runs only when the scorch radius is 0. With a tuned radius of 1 or more a source hit falls back to the standard rule. One rule for every radius.
8. `TerrainGrid.cs:19-40`: spills are a public buffer on the core grid, not events in `EventLog`. Not cleared each tick, not in replays; wave casts call `Redistribute` without the observer so wave spills are never recorded; every move to a lower `LayerHeight` is recorded, which may include ramps. Correctly left out of the hash. Report spills as a `SimEvent`.
9. Commit message against diff: "shoreline evaporation" and ownership tracking are not implemented.

## Minor (documentation standard)

10. `ScorchingEvents.cs`: the constructor summary says "positive change in volume" but the event reports water removed; `Tile`, `Drops`, `Delay` have no ranges; `Delay` should say it is presentation only and not hashed.
11. `FloodRules.cs`: new `Redistribute` overload (63) and `RouteRaised` (234) lack parameter and return documentation; locals without unit and range: `band`, `drop` (91, 102), `drops`, `team`, `queue`, `seen`, `rim`, `cell`, `dir`, `j`, `best`, `outlet`, `moved` (236-266), `fallback` (380); the file header still describes the old neighbour rule.
12. `ScorchingMechanic.cs`: undocumented locals (222-225, 313-331, 363, 373); `_requests` summary does not describe the new tuple fields; the header's "Every number comes from fire.json" is now false.
13. `TerrainGrid.cs`: `_spills`, `BeginSpills`, `RecordSpill`, the `Spill` constructor and field ranges are undocumented; header does not mention spills.
14. No CHANGELOG entry; `earth_faction.md`, `flooding.md` sections 4 and 6 and `fire_faction.md` 2.2 not updated.

## Checked, no defect

- Determinism: no float, double or decimal; the `HashSet` in `RouteRaised` is membership only, never iterated; `Queue` is first-in first-out with fixed neighbour order; no LINQ, `System.Random`, clock or cross-match statics. Band order in `Redistribute` and the fallback in `Origin` are deterministic (the fallback picks the lowest index in the ring, which can be uphill).
- Conservation: no water is created; it leaves only through the existing sinks and through boiling, which `WaterBoiledEvent` reports. No overflow or negative depth.

| New or changed state | Affects future ticks | Hashed |
|---|---|---|
| Water depth and team changed by `RouteRaised`, `Redistribute`, `Origin`, boil rules | Yes | Yes, through `SetWater` and the per-tile terrain hash |
| `TerrainGrid._spills`, `SpillTick` | No | No (correct) |
| `_requests` tuple fields `Source`, `Delay` | No (cleared in step 8.4) | Count only, always 0 at hash time (correct) |
| `WaterBoiledEvent` | No | Event, not state |
| Ownership and evaporation trackers | Do not exist | Not applicable |

## NUnit cases required before merge (exact drops and hash in each)

1. A lip blocked by raised ground. 2. Both outlets of a patch get water in a fixed order. 3. The patch lowers and water flows back at the next update. 4. A wall next to the patch. 5. Ramp against cliff: spill and band classification. 6. Full basins: remainder reported as `displaced_off`. 7. Enemy water on the edge of the patch and inside it. 8. No-flood tiles at the edge and under the patch. 9. Tie ordering for `RouteRaised`, `Origin` and the flow bands. 10. A team with zero surviving sources. 11. Conservation counted separately for input, evaporation, recession and displaced loss. 12. A shallow direct Fire hit dries the tile. 13. A deep hit leaves 64 drops. 14. A source hit removes at most the tuned cap per wet, unblocked cardinal neighbour at the same height (against a neighbour at another height, a raised one, one with a resource field, and a second source hit in the same tick). 15. The source rule with scorch radius 1 or more. 16. `WaterBoiledEvent.Drops` equals the actual depth change.

Then re-pin H5 and P6 (and any other pin that moves) with the usual "Old value" notes, after showing the movement comes only from the flood change.

## Questions for the developer

1. Routing around raised ground: to the edge of the patch (new code) or only to direct neighbours with the remainder lost (current spec)? Fill one outlet at a time or split?
2. The source-hit cap: key name and value; does it apply when the scorch radius is 1 or more; does "matching elevation" mean the same `Height` only?
3. Should Fire know about flood sources at all, and through which shared query or data flag?
4. Should spills be events, and include ramp steps or only cliffs?
5. Are evaporation and ownership tracking still wanted? They are claimed but not built.
6. Should the release tile prefer the same height, and may its fallback be uphill?

## Decisions (developer, 15 Dec 2026; questions 3 to 6 by the coordinator's recommendation)

1. Raised ground: route the water through the raised patch to its rim (the new behaviour), but split it evenly across the rim outlets, lowest ground level first, ordered by tile index; no compass bias. Loss only when nothing can take it. `earth_faction.md` 2.4 and G-4 change with it.
2. Fire hit on a flood source: keep the rule, with a low amount so it is mostly steam and not a direct counter. New key `scorch_source_boil_depth_per_hit` in `rts/data/tuning/fire.json`, value 0.0625 depth units (16 drops; Astra's candidate used 64), placeholder. It applies at every scorch radius.
3. Fire reaches flood sources through one shared core query that both mechanics use; no reference from Fire to Water.
4. Spills are events in `EventLog`, cliffs only, Wave casts included.
5. Shoreline evaporation and ownership tracking are not part of this change.
6. The release tile prefers the same height, then the lowest tile index.

The fixes and the 16 tests are being built on `review/flood-rules-fix` (main plus `b4bbce1`, without the timing commit), followed by a second review. Not yet measured for balance; Fire already beats Water heavily, so the Fire rule is measured before it is promoted.

## Not checked

`f99c2cb` alone on H5 and P6; Net and Replay codec tests; the BalanceHarness; the full suite (other pins will probably move); whether gate tiles set `field.Wall`; how ramp tiles store `Height`. No balance measurement of the new flood rules has been made.

## Second review (15 Dec 2026, branch `review/flood-rules-fix`)

The fixes were built on `review/flood-rules-fix` (main plus the candidate commit plus the fixes; full suite green at `7e98a37`: Sim 1663, Net 33, Replay 33) and reviewed again by the determinism reviewer. Verdict: **ready for `main` from a determinism and architecture view, with minors; no blockers.** All four blockers and majors 5 to 8 are fixed; major 9 (evaporation and ownership tracking) is not built, by decision D5. The reviewer broke the code on purpose four ways (search-order routing, remainder to the highest index, no re-division, ramp steps reported as spills) and the tests caught each one.

- **One major, fixed in `f822f3c`.** Run before the standard boil, the source rule could push a deep tile (128 to 143 drops) under the deep threshold, and the standard rule then dried it completely. This needs a scorch radius of 1 or more, so it cannot happen with the shipped radius 0. The source rule now runs after the standard loop of the same request: a hit on a source costs each neighbour at most 16 drops more than an ordinary hit. Coordinator's call under decision D2 ("mostly steam, not a direct counter"); no state change at radius 0. Test `SourceHit_AppliesAtEveryRadiusAfterTheStandardLoop` covers a 130-drop tile. 150 Fire, flooding, raise-ground and determinism tests pass on `f822f3c`; the full suite was not repeated after this commit.
- **Minors fixed in the same commit:** four missing or wrong comments, and the `IFloodSourceQuery` wording ("an HQ only while Rooted").
- **Minors left:** `IFloodSourceQuery` is a single slot (a second water-releasing mechanic would need a list); the spill test does not prove one event per edge per update; review cases 3 and 11 are only partly hand-derived; the candidate commit's message still mentions evaporation, which the code does not do (the merge message will say so).
- **Done before `main`:** the balance measurement (`reports/flood_rules_balance/`, 15 Dec: no Water pairing moved, non-Water games identical). The developer had already told the coordinator to implement these rules with a low boil value, so the change was merged to `main` on 15 Dec after the full suite passed on the merged tree.

