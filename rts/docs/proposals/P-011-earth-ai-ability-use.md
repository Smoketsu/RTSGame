<!-- rts/docs/proposals/P-011-earth-ai-ability-use.md: proposal (4 Dec 2026) on why the Earth AI got worse after it learned its abilities (specs/ai_earth_abilities.md): the diagnosis per ability from a paired ablation (reports/earth_ai_ablation), options with exact rule text or values, a recommendation and acceptance bars for the re-measure. Awaiting the developer. -->
# P-011: How the Earth AI should use its abilities

**Status: awaiting decision (4 Dec 2026).** Evidence: `reports/earth_ai_ablation/README.md` (variants, commands, tables). No code, data, test, bar or threshold was changed.

**Why this proposal exists.** After the Earth AI learned its abilities (rules AB, SU, RG, RC, Spire grounding, three openings 40 / 30 / 30), Earth against Water fell from 66 of 72 wins (E-M) to 38 of 72 (A-M) and Earth army supply at 450 s from 62 to 50.5; against Skai it is 0 of 72 both times (supply 24 to 17). The developer's reading: the AI focuses too much on the abilities, uses them wrongly, or the abilities are too weak. This proposal decides which, per ability, and offers fixes.

## 1. What the evidence is

- **Not a seed effect.** The harness seed is `base XOR cell hash XOR game index`, and 20261207 differs from 20261205 only in bit 1, so A-M replayed exactly E-M's 72 games (game g = E-M game g XOR 2; 72 of 72 seeds equal, in both cross cells). Paired: 30 games won-to-lost, 2 lost-to-won. The variant without abilities and openings (D) reproduces E-M play byte for byte, so nothing else merged since E-M moved these games.
- **Ablation**, `earth_vs_water`, seed 20261207, same 72 games in every arm (wins of 72; army supply at 450 s, median; Forge Rings at 300 s, mean):

| Arm | Earth plan | Wins | Army 450 s | Forge Rings 300 s | Guardians / game |
| --- | --- | --- | --- | --- | --- |
| D | no abilities, `earth_standard` only (= E-M) | 66 | 62 | 5.28 | 0.24 |
| B | no abilities, three openings | 47 | 55.5 | 4.53 | 0.51 |
| C | abilities, `earth_standard` only | 49 | 56 | 4.49 | 4.68 |
| A | shipped (= A-M) | 38 | 50.5 | 4.14 | 4.86 |
| H | shipped, Guardian caster per 32 army supply, max 1 | H72_ROW |

On 24-game cuts: F (Guardians trained, never cast) 11 against A 11 (1 flip each way); G (F with `earth_standard` only) 18 against C 20 (3 and 1).

## 2. Diagnosis per ability

| Ability | Verdict | The number behind it |
| --- | --- | --- |
| Guardian casters (rule SU and the tech it pulls) | **Over-investment, mainly bad timing** | C against D: 49 against 66 (18 won-to-lost, 1 lost-to-won), army 56 against 62. A Guardian is wanted from 16 own army supply (about 210 s); rule RQ-1 then builds the Resonance Vault (150 c, 50 r) and buys Guardian Plans (25 c, 125 r) at 240 to 272 s, in place of the next Forge Ring: 4.49 Forge Rings at 300 s against 5.28. Then 4.7 Guardians per game for a cap of 2 alive (they die: Guardian against `water_ai_mix` -0.92, `earth_faction.md` 4.2), about 700 c and 190 r more. H (first Guardian at 32 supply, max 1) wins 7 more of the same 24 games than A and loses none. |
| Openings `earth_guardian_line`, `earth_siege` | **Over-investment (and a poor plan against Water)** | B by opening: standard 29 of 31 (as E-M), Guardian line **7 of 22** (E-M 21 of 22), siege 11 of 19 (E-M 16 of 19). Both build the Vault and research before 300 s (Forge Rings 3.86 and 3.95 at 300 s) and hold the handover to 420 and 480 s. |
| Raise Ground (rule RG) | **Too weak to measure; not used wrongly** | Removing every raise and keeping the Guardians changes nothing measurable: A to F 1 and 1, C to G 3 and 1 (4 to 2 over 48 paired games; at most a small plus). A raise cannot block the AI's own army or workers: the slow applies only to another team's units (`TailoringMechanic.SpeedMultiplier`), and enemies do not path around it. 3 x 3 tiles at 0.6 speed for 30 s, once per 45 s per Guardian, is little next to a 3-supply unit that costs 150 c and 40 r. |
| Recasting (rule RC) | **Not the cause in either cell** | Never fires against Water or in the mirror (by design). Against Skai it fires in 13 of 24 games and the station is built in all 24, but Earth loses all 24 in every arm (A, B, C, D), so recast cannot be shown to cost or win games; army at 300 s (A 12, C 12, B 13, D 17) follows the tech timing, not the recast. |
| Spire grounding | **Not the cause** | Never fires against Water. Against Skai it casts in 67 of 72 games; Earth still loses all 24 Skai games in every arm; nothing points at grounding as a cost (D, without it, also builds 3.2 Spires per game). |
| "A wanted Guardian stalls the army queue" | **Not found** | In the two traced games the bank holds 85 to 1900 common and 145 to 330 rare whenever a Guardian is wanted, so `TrainSupport` pays and does not end `Produce`; Earth is short of Forge Rings, not money (game 44: common bank 680 to 1930 between 330 and 480 s with 5 Forge Rings against D's 7). |

In the developer's words: the AI **focuses too much on the abilities, too early** (the Guardian tech at about 4 minutes and two tech openings), the raise is **too weak to pay for its caster** at today's numbers, and the AI does not use any ability in a harmful way.

## 3. Options

Each option says what it should do to `earth_vs_water` (72 games, seed 20261207, paired with A at 38 and D at 66) and what moves. Every Earth-plan data change moves every game with an Earth AI player, the A5-4 pins (`AiEarthAbilityTests`, traced `earth_vs_skai` and `earth_vs_water`, seed 20261026) and the test lines that read the shipped values (`AiEarthAbilityTests` 306 to 308 casters, 1061 weights, 1090 the A5-1 "each opening drawn" check; `AiOpeningTests` 189). Never moved: the Skai-versus-Water pin `47bac1d5b3cba903`, the `aggressive_s3` self trace, smoke, economy_smoke, earth_smoke, `tutorial_01`, every `--fights` and `--hq-floor` record. The seven profiles that carry the Earth plan (`aggressive_s5`, `_e`, `_fp2`, `_kite`, `_mid`, `_rr`, `_s`) change together, as package A5 did.

**O-1 (data) Later, smaller Guardian casters.** `abilities.casters.earth.guardian`: `per_army_supply` 16 to **32**, `max` 2 to **1**. Measured as H: 18 of 24 against A's 11 on the same games (7 lost-to-won, 0 won-to-lost); at 72: H72_TEXT. Raises fall to about 2 per game (U-1 still counts games with one raise).

**O-2 (data) Opening weights.** `earth_standard` 40 to **70**, `earth_guardian_line` 30 to **0**, `earth_siege` 30 to **30**. Keeps two openings for variety (Q-2) and drops the one that loses most against Water. Expected from the per-opening rates of the arm it is combined with; alone (on A) about 0.7 x 21/31 + 0.3 x 8/19, about 43 of 72. A weight of 0 fails test A5-1 (each opening drawn at least once over 48 seeds): that test then checks the openings with weight above 0. Alternative O-2b: delete the `earth_guardian_line` entry.

**O-3 (AI rule, `rts/src/Ai`, no Sim change) Caster tech waits for production.** New key `abilities.casters.<id>.min_producers` (unit: own complete producers, range 0 to 20, placeholder **6**). Rule text: "Rule SU and rule RQ-1 treat a caster entry as not wanted while the player owns fewer complete structures that train a non-worker unit than `min_producers`; 0 keeps today's behaviour." Targets the measured mechanism (the Vault replacing a Forge Ring) directly instead of through army size. Not measured; expected between H and D.

**O-4 (AI rule) Replacement pause.** New key `abilities.casters.<id>.replace_after_seconds` (seconds, 0 to 600, placeholder **90**): "after an own unit of the entry dies, rule SU does not train the entry again for `replace_after_seconds`". Cuts the 4.7 Guardians per game for 2 alive. Not measured.

**O-5 (AI rule, insurance) A caster never ends `Produce`.** In `TrainSupport`, a caster entry the bank cannot pay is skipped (no reservation, no `BqWant`, no `return true`), as rule RR already does for rare. No measurable effect expected (no stall found); it removes the suspected failure for good.

**O-6 (AI rule) Raise only when the fight is close.** Gate rule RG on the fight predictor. **Not recommended**: the raise has no measurable effect either way, so gating it cannot recover the lost wins.

**O-7 (game design change) Stronger raise.** `tuning/earth.json`: `raised_enemy_speed_multiplier` 0.6 to 0.4 and `raise_radius_tiles` 1 to 2 (5 x 5). **This changes the game, not the AI**, and needs the developer and a fight-tool measure of a raise first; not measured here. Moves `earth_smoke` and every game with a raise.

**O-8 (data) Guardians only against Skai.** `needs` `["ground", "water"]` cannot tell Water from Skai's ground units; dropping `casters` entirely gives D's Water result (66) but the AI then never raises (fails U-1 by construction). Listed for completeness; not recommended.

## 4. Recommendation

Apply **O-1 and O-2 together** (data only), plus **O-5** as cheap insurance, then re-measure. O-1 is the only option measured to recover games (+7 of 24, none lost); O-2 removes the opening measured at 7 of 22 without abilities. O-3 and O-4 wait for the re-measure: if Forge Rings at 300 s stay below 5.0 after O-1, build O-3. O-7 is for the developer at the playtest, not now.

What it should do: `earth_vs_water` back to about 55 to 62 of 72 (between H and D), army at 450 s 57 or more; `earth_vs_skai` stays 0 (Skai's lead is not the abilities: 0 of 24 in each of A, B, C and D).

## 5. Acceptance bars for the re-measure (fixed before the run)

Fresh seed that is not within XOR 127 of a spent seed (see Q-3), all seven profiles changed, `--balance` as A-M, 72 games per cross cell, 24 in the mirror:

- R-1 `earth_vs_water` Earth wins at least **54 of 72** (A-M 38; the D control 66).
- R-2 Earth army supply at 450 s against Water, median, at least **56** (A-M 50.5, D 62).
- R-3 Forge Rings at 300 s against Water, mean, at least **4.8** (A-M 4.14, D 5.28).
- R-4 `raise_ground` at least once in at least **48 of 72** Water-cell games (the AI still uses the ability; H had raises in WITHRAISE_H of 24).
- R-5 `earth_vs_skai` Earth army supply at 450 s, median, at least **17** (A-M 17; no new loss there).
- R-6 Mirror slot 0 wins 7 to 17 of 24 (no seat effect).
- R-7 U-3 and U-4 of the abilities spec still pass (recast and grounding unchanged against Skai).

## 6. Questions for the developer

| # | Question | Recommended answer |
| --- | --- | --- |
| Q-1 | May the AI use the Guardian later and less (one, from 32 army supply), at the cost of fewer raises per game (about 2 instead of 5)? | Yes. |
| Q-2 | Drop `earth_guardian_line` from the Earth draw (weight 0) and keep two openings, standard 70 and siege 30? | Yes; the variety rule (Q-2 of the abilities spec) is kept with two openings. |
| Q-3 | Should the seed rule say "not within XOR 127 of a spent seed" (or the harness mix the base seed through SplitMix before the game index), since seeds that differ only in low bits replay the same games? | Yes to the rule now; the harness change separately (it moves no game but changes every derived seed, so it is a pin decision). |
| Q-4 | Is Raise Ground meant to win fights on its own (then O-7 and a fight-tool measure), or to be a situational tool whose AI use is mainly for show? | Situational for now; decide O-7 at the playtest. |

## 7. Not checked

- O-2, O-3, O-4, O-5 and the O-1 plus O-2 combination were not run; only H (O-1 alone) was, at 72 games, and F and G at 24.
- The value of a single raise in a fight (the fight tool has no raises); where raises land (not in records or traces).
- Short army-queue stalls below the 30 s trace resolution.
- Recast and grounding effects on Skai beyond the 24-game arms; the mirror cell; maps other than `prototype_1v1`.
- Whether Guardians die in fights or to raids (the records have no per-type loss cause).
