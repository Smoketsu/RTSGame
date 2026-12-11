<!-- rts/docs/proposals/P-013-water-strength.md: proposal (11 Dec 2026) on the developer's hypothesis "Water may just be too weak; they also lose to Skai consistently": the diagnosis across four suspects (units, economy, the flooding mechanic, the AI's Water plan) from the committed records, a fight sweep with the real game mixes, a flood observer and paired roster and AI probes on base seed 9317408256421 (reports/water_strength), options with measured effects, a recommendation, acceptance bars for a fresh-seed re-measure and the questions only the developer can answer. No code, data, test or bar is changed by this file. Index: rts/docs/proposals/README.md. -->
# P-013: Is Water too weak?

Written 11 Dec 2026 against `main` at `8be860f`. **Status: awaiting the developer.** Evidence, commands and every table: `reports/water_strength/README.md`. Every value below is a placeholder; nothing is built until the developer or the coordinator decides.

## Decision asked (three lines)

1. **Water is not weak in economy or in a stand-up fight, and the AI's Water roster is not the main cause.** Against Fire and Earth, Water loses to what the opponent's AI buys once it has seen Water: ranged armies that out-range Water's short-ranged units on dry ground, where Water fights 94 to 99 percent of its damage. Against Skai nothing on Water's side moves the result.
2. **Recommended now: option A**, an anti-air-leaning Water plan in the AI profile (data only, no state hash moves): measured Water 21 of 72 against Fire (control 6; p 0.0026; 13 against 4 on the 48 games not used to pick it), 3 of 24 against Skai (2) and 9 of 24 against Earth (6).
3. **For you to decide**: whether Water is meant to be weak off its flood on a map with no water of its own (question 1). If not, the faction-level lever is option C; if yes, Water against Fire and Earth is about where the design puts it, and Skai is a Skai question (P-009).

## 1. Diagnosis

Measured unless marked. Base seed 9317408256421 (the P-012 re-measure's), `aggressive_s5`, `prototype_1v1`, `--balance` form; records of the P-009 and P-011 re-measure (seed 7701042219) for economy.

| Suspect | Finding | Confidence |
| --- | --- | --- |
| (b) Economy and tempo | Water's income, workers, producers and spending match every opponent's up to 300 s (income 1715 to 1740 per 60 s at 300 s; it spends the most of any faction by 300 s). Its first army unit is about 20 s later than Skai's and Earth's. The games turn between 300 and 450 s, when Water loses its army. | **High: not the cause** |
| (d) The AI's Water roster | Five roster plans and a Water-only counter-mix switch change Water's wins by -2 to +5 of 24 per cell, none significant at 24 games, except the anti-air plan against Fire (+6, p 0.07). The plan's weights barely change what is trained: the counter-mix (`use_counter_mix`) sets 70 percent of the mix once 8 enemy supply is seen, so a Spoutling-50 plan still trains Reef Runners 35 per game against 43. Taking Water alone off the counter-mix (`wcm`) gives 11 of 72 against Fire (control 6; p 0.30) and 11 of 24 against Earth (control 6; p 0.18). The anti-air plan (option A) is the strongest roster: 8 of 24 against Fire, 21 of 72 on extension (control 6, p 0.0026). | **High that the roster is not the main cause; it is worth a few games** |
| (a) The units, under game conditions | With the real game mixes at equal value Water's army beats Skai's (+0.19) and Fire's (+0.09) and loses to Earth's (-0.49) (fight tool, kiting on). In games the opponent's counter-mix decides it: **with only the opponent's counter-mix off, Water wins 21 of 24 against Fire and 24 of 24 against Earth** (control 2 and 6; 19 and 18 flips, none back). Those counter-mixes buy Skyburners and Ember Slingers (range 7 and 5) and Lancers (range 7) instead of Slagfists and Bruisers. Water's main units reach 1 to 5 tiles, move at 0.85 speed on dry ground, and its long-range units (Brinecaster 7, Leviathan 9) need research and rare and are trained 0 to 4 times per game. A human opponent can make the same choice. | **Medium: a faction weakness against massed range off the flood**; the fight tool at 1500 does not show it against Fire (Burnout and army size are not in it) |
| (c) The flooding mechanic | Water's army stands on its own flood a third to a half of the time, but before 450 s only 1 percent (Earth), 6 percent (Fire) and 26 percent (Skai) of its damage is dealt from there. `prototype_1v1` has no water of its own. The wave is never cast (no Tidecaller trained). With every flood source off: 0 of 24 against Skai (control 2); not run against Fire or Earth. | **High that the mechanic rarely reaches the fights** |
| Skai | 0 to 3 of 24 in every variant and every AI setting, including both counter-mixes off. Skai trains 80 to 90 Windrunners and 23 to 28 Roc Riders per game against Water whatever Water does. | **High that no Water-side AI or roster change fixes it**; the cause is P-009's (kiting, Momentum) |

So, separating "the faction" from "the AI": the AI's choice of Water roster costs a few games at most. The large effect is the opponent's AI choosing range, which is a faction-level matchup property a human opponent shares. The economy is fine; the flood rarely reaches the fights on this map.

## 2. Options

Every option is batchable with the others. **Hash cost**: an AI-profile edit does not change the content digest (measured: the profile variants keep `c659d87052519dd5`), so no scripted state hash moves; it changes the play of every AI game in which Water plays `aggressive_s5`, so AI pins and traces of such games move. A unit or tuning edit changes the content digest, so every state hash moves once (smoke, economy_smoke, earth_smoke, fire_smoke, every AI trace pin; older replays are refused; the PC session repeats the Unity hash check).

| | What changes | Data or code | Cells it can affect | Measured or estimated effect (Water wins) | Hash and test cost |
| --- | --- | --- | --- | --- | --- |
| **A** | Water plan in `ai/aggressive_s5.json`: composition Spoutling 40, Leviathan 20, Shellback 20, Pummeler 10, Reef Runner 10 in the plan and all four openings; `min_anti_air_share` 0.4 (rule AI-1); Reef Workshop at 16 supply as the last step of every Water build order | data (AI profile only) | only cells where Water plays (`*_vs_water`, the Water mirror); no other cell can change | measured, 24 paired games: Skai **3** (control 2), Fire **8** (2; 7 / 1 flips, p 0.07), Earth **9** (6; p 0.55). Fire on 72: **21 of 72** (6; 19 / 4 flips, p 0.0026; games 24 to 71, not used to choose it: 13 against 4) | no content digest change; every AI test, trace or pin that plays a Water seat with `aggressive_s5` moves (the builder finds them with `dotnet test`; many files under `tests/Sim.Tests/Ai` load the profile); the comment lines of the edited compositions |
| **B** | Water plays its plan weights instead of the counter-mix: a new optional per-plan key `use_counter_mix` (absent = the profile's switch), set false in the Water plan | AI code (`AiProfile` per-plan key and its dependency checks; `AiBrain` line 1279 reads the plan's value) plus data | only Water cells | measured with a scratch per-seat profile (`wcm`): Fire **11 of 72** (6; 10 / 5, p 0.30), Earth **11 of 24** (6; p 0.18), Skai **1 of 24** (2) | no content digest change; new `AiProfile` tests (absent key, false, dependency errors); Water AI pins; no simulation code |
| **C** | Water units are not slowed on dry ground: `water_unit_dry_speed_multiplier` 0.85 to 1.0 in `tuning/terrain.json` | data (tuning) | every cell with Water units (only Water has water-layer units) | measured, 24 paired games: Skai **2** (2; 2 / 2), Fire **11** (2; 10 / 1, **p 0.012**), Earth **10** (6; 7 / 3, p 0.34). Earth would then win 14 of 24, under the 47-of-72 pace of R-1 (question 3) | content digest moves, every state hash once; `FightSimTests.cs` line 533 asserts the shipped 0.85; the fight sweep and predictor bars move for Water units |
| **D** | No Water change now; Water against Skai is handled with Skai (P-009 revision 4: Momentum damage 0 gave Water 9 of 72) | none | none | control on this seed: Skai 2, Fire 2, Earth 6 of 24 (on 72 games: Fire 6 of 72 on this seed; Skai 4 and Earth 24 of 72 on the re-measure seed 7701042219) | none |

Considered and not offered: the other roster plans (Spoutling-heavy, best-of-fight-tool, even with Tidecaller, no Reef Runner): each within -2 to +2 of the control in every cell (report section 4). Counter-mix off for every faction (`cmoff`): Water wins 19 of 24 against Fire and 24 of 24 against Earth, which overshoots (Earth would fall below its own floor) and changes every AI cell. A new Water unit (for example a ranged dry-ground unit or the water flyer): needs its own proposal; the water flyer is not approved.

## 3. Recommendation

**A now, measured as in section 4 before it ships; C only if you answer question 1 with "no"; D for Skai.**

- **A** is the only option whose gain holds on 72 games and on the 48 games it was not chosen on (13 against 4; B's did not), and it is data only in the AI profile: no content digest change, no simulation or AI code, and no cell without Water can move. It is an AI fix, so it says nothing about a human Water player; it lifts Water against Fire into the band (21 of 72 against FB-9's floor of 12), likely through more Spoutlings dousing Burnout. Against Earth (+3 of 24) it may push Earth under R-1's floor of 47 of 72; the re-measure decides.
- **C** is the faction lever: it is the evidence that Water's problem against Fire and Earth is closing on ranged units on dry ground (+9 of 24 against Fire, p 0.012), and it would help a human Water player too. But it removes a design intent ("Water faction (weak on dry land)", a placeholder number) and moves every state hash, so it is your call (question 1). A and C were not measured together; together they may overshoot against Earth.
- **B** is not recommended: its 24-game gain did not hold on the 48 further games (5 against 4) and it needs AI code.
- **Skai**: nothing Water-side moves it (0 to 3 of 24 in every variant, including C and the flood off); keep it with P-009 (D).

Edits for A (data only; a Haiku or Sonnet chore, then the AI pins): in `rts/data/ai/aggressive_s5.json`, Water plan only: the composition of the plan and of its four openings to Spoutling 40, Leviathan 20, Shellback 20, Pummeler 10, Reef Runner 10; `"min_anti_air_share": 0.4` before `predictor_kite_factor` (comment line: what it controls, unit fraction, range 0 to 0.9, source P-013 option A, placeholder); `{ "structure": "water.reef_workshop", "count": 1, "at_supply_used": 16 }` as the last step of the four build orders that lack it (`water_standard`, `water_grasper_pressure`, `water_fast_expand` and the plan's own). The exact text is what `reports/water_strength/make_variants.py aa` writes. Then `dotnet test` and re-pin what moves; no hash re-pin of scripted runs is needed.

Edits for C, if chosen: `water_unit_dry_speed_multiplier` 0.85 to 1.0 in `rts/data/tuning/terrain.json` (comment: source P-013 option C), `FightSimTests.cs` line 533, and every pin through the content digest.

## 4. Acceptance bars for the re-measure (fixed before any run)

On an unspent base seed checked as in `reports/remeasure_p009_p011` (`git grep` over every remote branch, derived-seed overlap check against every spent seed, including 9317408256421), `aggressive_s5` in both slots, `prototype_1v1`, `--balance`, each cell once, after the chosen options are built:

1. **Fire against Water**: Water wins at least 12 of 72 in `fire_vs_water` (FB-9's Water half, Fire at most 60).
2. **Earth against Water**: Earth wins 47 to 60 of 72 in `earth_vs_water` (P-011 R-1's floor 47, and the guard's 60 cap). If A, B or C drops Earth below 47, report it as a conflict for the developer (question 3), not as a pass.
3. **Skai against Water**: reported, with no pass mark (aim: at least the control's count on the same seed).
4. **Water mirror**: slot 0 wins 6 to 18 of 24 in `water_vs_water`.
5. **No collateral** (A and B): on the same seed, `fire_vs_skai`, `earth_vs_skai`, `earth_vs_fire` (24 each) and the Fire, Earth and Skai mirrors (24 each) give the same result, end tick, play signature and state hash in every game with and without the change. For C, report those cells only (no Water unit plays in them, so they can differ only through the digest).
6. **The mechanism** (A): median Spoutlings trained per Water slot-game in `fire_vs_water` at least 1.2 times the control's on the same seed; `burnout_doused` per Fire slot-game reported.
7. Information: Water army supply at 300 and 450 s, Water wins by opening, Leviathans trained per game.

The probe numbers above were chosen and measured on the same games; expect fresh games to show a smaller effect.

## 5. Questions for the developer

1. **Is Water meant to be weak off its flood?** `terrain.json` slows Water units on dry ground ("Water faction (weak on dry land)", placeholder 0.85), and `prototype_1v1`, the only map the balance cells use, has no water of its own. Default until you answer: yes, keep 0.85, and do not judge Water's strength on this map alone.
2. **Should the balance cells keep the counter-mix?** It is what finds Water's weakness (the opponent's counter-mix alone turns Fire's and Earth's results), and a good human may play the same way, so I read it as real. Default: keep it.
3. **Earth's R-1 floor (Earth wins at least 47 of 72 against Water) and FB-9's Water half (Water wins at least 12 against Fire)** pull in opposite directions for any general Water buff. Which comes first if both cannot hold? Default: FB-9; report R-1.
4. **Skai against Water**: treat it with Skai (P-009) rather than with Water? Default: yes.

## 6. Not checked

- Fresh seeds (every probe used 9317408256421 and was chosen on it).
- B as real code (measured with a scratch per-seat profile runner), A and C on 72 games against Earth and Skai, C on 72 games against Fire, A combined with C, the mechanic-off probe against Fire and Earth, the Grasper-heavy and Shellback-heavy plans in games.
- The wave and the Tidecaller: never trained, because rule SU is off for every faction in `aggressive_s5`.
- Why the opponent's ranged counter-mix wins in games while the fight tool gives Water the edge against Fire's real mix at 1500 (Burnout, army size, reinforcement waves and fight location are candidates).
- Maps other than `prototype_1v1`, and maps with natural water.
- `dotnet test`, the fight sweep's design-rule checks, the response suite.
