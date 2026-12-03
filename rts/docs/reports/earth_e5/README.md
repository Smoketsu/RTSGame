<!-- rts/docs/reports/earth_e5/README.md -->
<!-- Report for Earth package E5 (raised ground): the one pin that moved, the measured flow-field rebuild cost (G-6), and gaps filled. Part of rts/docs/reports/earth_e5; suite log in suite_chunks.md. -->
# Earth E5: raised ground

## Pin table

| Pin | Before | After | Cause |
| --- | --- | --- | --- |
| `earth_smoke` (`--script rts/data/scripts/earth_smoke.json`, Skai against Earth, 2400 ticks, outcome undecided tick=2399) | `1b85193f94a7d805` | `1616e3515b950326` | `TailoringMechanic.Initialize` now calls `RegisterSpeedModifier(this)` (spec 2.1 requires the `tailoring` speed modifier), and speed-modifier IDs are hashed. Confirmed by removing only that call: the old pin then held again. The raised-tile and cooldown counts are written as 0, as before. |
| `smoke` | `b1ce6a7bd9467f9d` | unchanged | W1 touches only a Raised tile, none exist there. |
| `economy_smoke` | `fcc1c3c1ff6b32fe` | unchanged | as above |
| `aggressive_s5` end 10557 | `47bac1d5b3cba903` | unchanged | held by `FightSimTests` (passing) |
| `aggressive_s3` end 7660 | `fd8f610685909076` | unchanged | held by `FightSimTests` (passing) |

End ticks and winners of every pinned run are unchanged (the pin tests assert them). `rts/docs/HANDOFF_UNITY.md` carries the new earth_smoke value.

## G-6: flow-field rebuilds

`G6_FlowFieldRebuilds` (flat 32 x 32, four cached ground goals requested every tick, 1200 ticks = 60 s, the Guardian raising on ticks 1 and 901): builds without raises 4, with two raises 16, so 12 extra. `TerrainGrid.Version` bumps once per tile changed, not once per raise (the rebuild count is unaffected: a raise and a lowering are one invalidation each however many tiles change), so each costs one rebuild of every requested goal. Two raises in 60 s = three invalidations (raise, lowering, raise) = 3 x 4 goals. The count is per requested goal, so a real skirmish pays it on the goals units are using at the time. This is a synthetic measure on a flat map, not a 60 s skirmish.

## Gaps filled on top of the first two commits

- `rts/docs/specs/README.md` hash-order paragraph now lists the raised-tile and cooldown hash fields.
- earth_smoke re-pin (above), with the comment in `EarthDataTests.cs`.
- `HashCoverageTests` has no Tailoring entries, so nothing to update there; the hash coverage of the new fields is `G6_EachRaisedFieldChangesTheHash` (flips each field alone).
