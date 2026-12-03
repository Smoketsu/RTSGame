<!-- rts/docs/reports/ai_abilities_a3a5/README.md -->
<!-- Report of building packages A3 to A5 of rts/docs/specs/ai_earth_abilities.md (Raise Ground; Recasting and the Shaping Structure; the three Earth openings and the Earth regression pins). Part of rts/docs/reports. -->
# AI Earth abilities, packages A3 to A5

Branch `review/ai-abilities-a3a5` (from `origin/review/ai-abilities-a1a2`, then `origin/main` merged twice, the second time with Fire F1). No file under `rts/src/Sim` or `rts/src/Game` changed. Full suite: `suite_chunks.md` (1566 tests, 0 failed).

- **A3** `AiAbilities.ChooseRaise` and `IsRaiseCounted` (pure), rule RG in `AiBrainAbilities.cs`, data `abilities.raise_ground`. Tests A3-1 to A3-9.
- **A4** `AiAbilities.RecastPrice`, rule RC (hysteresis, station step, walks, new walk) in `AiBrainAbilities.cs`, data `abilities.recast`. Tests A4-1 to A4-10.
- **A5** three Earth openings (40/30/30) in the seven profiles, tests A5-1 to A5-4.
- Review fixes from the coordinator for A1/A2 (ordinal-sorted view id lists, comments, `extra` instead of `burnout`, caster-error key assertions) are in the first commit.

Earth game pins (A5-4, seed 20261026, `prototype_1v1`, `aggressive_s5` both sides, 2400 s, after F1): earth_vs_skai `c7730373cc2139f8` end 10834 signature `509253faa4c144e6`; earth_vs_water `8116f98ef958746e` end 12934 signature `f295310adc06d55e`.
