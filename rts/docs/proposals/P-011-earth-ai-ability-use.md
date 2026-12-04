<!-- rts/docs/proposals/P-011-earth-ai-ability-use.md: proposal (4 Dec 2026) on why the Earth AI got worse after it learned its abilities (specs/ai_earth_abilities.md): the diagnosis per ability from a paired ablation (reports/earth_ai_ablation), options with exact rule text or values, a recommendation and acceptance bars for the re-measure. Awaiting the developer. -->
# P-011: How the Earth AI should use its abilities

**Status: approved 4 Dec 2026 (the two data changes O-1 with `per_army_supply` 32 and `max` 1, and O-2 with openings 70 / 0 / 30; built with P-009, `reports/p009_p011/README.md`).** **Not built:** O-3, O-4 and O-5 (AI code), O-6, O-7 (stronger raise, game design) and O-8; the re-measure of section 5 is still to run. Original status: awaiting decision (4 Dec 2026). Evidence: `reports/earth_ai_ablation/README.md` (variants, commands, tables). No code, data, test, bar or threshold was changed.

**Why this proposal exists.** After the Earth AI learned its abilities (rules AB, SU, RG, RC, Spire grounding, three openings 40 / 30 / 30), Earth against Water fell from 66 of 72 wins (E-M) to 38 of 72 (A-M) and Earth army supply at 450 s from 62 to 50.5; against Skai it is 0 of 72 both times (supply 24 to 17). The developer's reading: the AI focuses too much on the abilities, uses them wrongly, or the abilities are too weak. This proposal decides which, per ability, and offers fixes.

## 1. Evidence

- **Not a seed effect.** The harness seed is `base XOR cell hash XOR game index`; 20261207 differs from 20261205 only in bit 1, so A-M replayed exactly E-M's 72 games (game g = E-M game g XOR 2; 72 of 72 seeds equal in both cross cells). Paired: 30 games won-to-lost, 2 lost-to-won. The arm without abilities and openings (D) reproduces E-M play exactly, so nothing else merged since E-M moved these games.
- **Ablation**, `earth_vs_water`, seed 20261207, the same games in every arm (army supply at 450 s median; Forge Rings at 300 s mean):

| Arm | Earth plan | Games | Wins | Army 450 s | Forge Rings 300 s | Guardians / game | Games with a raise |
| --- | --- | --- | --- | --- | --- | --- | --- |
| D | no abilities, `earth_standard` only (= E-M) | 72 | 66 | 62 | 5.28 | 0.24 | 0 |
| B | no abilities, three openings | 72 | 47 | 55.5 | 4.53 | 0.51 | 0 |
| C | abilities, `earth_standard` only | 72 | 49 | 56 | 4.49 | 4.68 | 72 |
| A | shipped (= A-M) | 72 | 38 | 50.5 | 4.14 | 4.86 | 72 |
| H | A with Guardian caster per 32 army supply, max 1 | 72 | 43 | 53 | 4.53 | 1.96 | 67 |
| I | H with openings 70 / 0 / 30 (O-1 and O-2) | 72 | **52** | 55 | 5.00 | 1.88 | 64 |
| J | C with Guardian caster per 60 army supply, max 1 | 24 | 21 (D 22, C 20 on these games) | 65 | 5.38 | 0.88 | 5 of 24 |

On 24-game cuts: F (Guardians trained, never cast) 11 against A's 11 (1 flip each way); G (F, `earth_standard` only) 18 against C's 20 (3 and 1). 24-game cuts are only a direction: H was 18 of 24 on games 0 to 23 and 25 of 48 on the rest.

## 2. Diagnosis per ability

| Ability | Verdict | The number behind it |
| --- | --- | --- |
| Guardian casters (rule SU and the tech it pulls) | **Over-investment: the tech comes before the army** | C against D: 49 against 66 (18 won-to-lost, 1 lost-to-won), army 56 against 62. A Guardian is wanted from 16 own army supply (about 210 s); rule RQ-1 then builds the Resonance Vault (150 c, 50 r) and buys Guardian Plans (25 c, 125 r) at 240 to 272 s, in place of the next Forge Ring: 4.49 Forge Rings at 300 s against 5.28. Timing, not count, is the cost: H halves the Guardians but still researches at 346 s and gains only 5 (13 and 8); J researches at about 470 s and plays like D (21 against 22 of 24, army 65 against 65). After the army is up a Guardian costs nothing measurable. |
| Openings `earth_guardian_line`, `earth_siege` | **Over-investment (tech before the army again)** | B by opening: standard 29 of 31 (as E-M), Guardian line **7 of 22** (E-M 21 of 22), siege 11 of 19 (E-M 16 of 19). Both build the Vault and research before 300 s (Forge Rings 3.86 and 3.95) and hold the handover to 420 and 480 s. |
| Raise Ground (rule RG) | **Too weak to measure; not used wrongly** | Removing every raise but keeping the Guardians: A to F 1 and 1, C to G 3 and 1 (over 48 paired games, at most a small plus). A raise cannot block the AI's own army or workers: the slow applies only to another team's units (`TailoringMechanic.SpeedMultiplier`) and enemies do not path around it. 3 x 3 tiles at 0.6 speed for 30 s, once per 45 s per Guardian, is little for a 3-supply unit at 150 c and 40 r that dies often (Guardian against `water_ai_mix` -0.92, `earth_faction.md` 4.2; in traced game 13 all 7 Guardians died). |
| Recasting (rule RC) | **Not the cause** | Never fires against Water or in the mirror (by design). Against Skai it fires in 13 of 24 games and the station is built in all 24, but Earth loses all 24 in every arm (A, B, C, D); army at 300 s (A 12, C 12, B 13, D 17) follows the tech timing. |
| Spire grounding | **Not the cause** | Never fires against Water. Against Skai 3.3 casts per game; Earth loses all 24 in every arm, and D (no grounding) builds Spires too (3.2 per game). |
| "A wanted Guardian stalls the army queue" | **Not found** | In the two traced games the bank holds 85 to 1900 common and 145 to 330 rare whenever a Guardian is wanted, so `TrainSupport` pays and does not end `Produce`. Earth is short of Forge Rings, not money (game 44: common bank 680 to 1930 between 330 and 480 s with 5 to 6 Forge Rings, D has 7). |

In the developer's words: the AI **focuses on the abilities too early** (Guardian tech at about 4.5 minutes, and two tech openings), the raise is **too weak to pay for its caster**, and no ability is used in a harmful way. Against Skai the abilities neither cause nor fix the loss.

## 3. Options

Effects are for `earth_vs_water`, 72 games, paired with A (38) and D (66). **Pins:** every Earth-plan data change moves every game with an Earth AI player, the A5-4 pins (`AiEarthAbilityTests`, traced `earth_vs_skai` and `earth_vs_water`, seed 20261026) and the test lines that read shipped values (`AiEarthAbilityTests` 306 to 308 casters, 1061 weights, 1090 the A5-1 "each opening drawn" check; `AiOpeningTests` 189). Never moved: the Skai-versus-Water pin `47bac1d5b3cba903`, the `aggressive_s3` self trace, smoke, economy_smoke, earth_smoke, `tutorial_01`, `--fights` and `--hq-floor` records. The seven profiles that carry the Earth plan (`aggressive_s5`, `_e`, `_fp2`, `_kite`, `_mid`, `_rr`, `_s`) change together, as package A5 did. O-3 to O-6 are AI code in `rts/src/Ai` (no Sim change).

**O-1 (data) Guardian casters later and fewer.** `abilities.casters.earth.guardian`: `max` 2 to **1** and `per_army_supply` 16 to **32** (measured, H: 43, 13 lost-to-won and 8 won-to-lost against A, raise in 67 of 72 games) or to **60** (measured on 24 games, J: like D, raise in 5 of 24 games). The trade is strength against how often the AI raises (Q-1).

**O-2 (data) Opening weights.** `earth_standard` 40 to **70**, `earth_guardian_line` 30 to **0**, `earth_siege` 30 unchanged. Keeps two openings (the abilities spec's Q-2 variety) and drops the one that loses most. Measured together with O-1 (32) as I: **52 of 72** (21 lost-to-won, 7 won-to-lost against A; 9 and 0 against H), army 55, 5.00 Forge Rings, raise in 64 of 72 games. Siege still wins only 9 of 19 there (standard 43 of 53); O-2c, `earth_standard` 85 and `earth_siege` 15, would trade variety for about 3 more wins (estimated from those rates, not run). A weight of 0 fails test A5-1 as written; the test then checks openings with weight above 0. Variant O-2b deletes the entry.

**O-3 (AI rule) Caster tech waits for production.** New key `abilities.casters.<id>.min_producers` (own complete structures that train a non-worker unit; range 0 to 20; placeholder **7**, D's mean at 450 s is 7.5). Rule text: "Rule SU and rule RQ-1 treat a caster entry as not wanted while the player owns fewer than `min_producers` complete structures that train a non-worker unit; 0 keeps today's behaviour." Targets the measured mechanism directly and keeps `per_army_supply` for the count. Not measured; expected near J in strength with more raises than J.

**O-4 (AI rule) Replacement pause.** New key `abilities.casters.<id>.replace_after_seconds` (seconds, 0 to 600, placeholder **90**): "after an own unit of the entry dies, rule SU does not want the entry again for `replace_after_seconds`." Cuts replacements (A trains 4.9 Guardians for 2 alive). Not measured; small expected effect once O-1 or O-3 moves the tech.

**O-5 (AI rule, insurance) A caster never ends `Produce`.** In `TrainSupport` a caster entry the bank cannot pay is skipped (no reservation, no `BqWant`, no `return true`), as rule RR already does for rare. No measurable effect expected (no stall found).

**O-6 (AI rule) Raise only when the fight is close** (gate rule RG on the fight predictor). **Not recommended**: the raise has no measurable effect either way, so gating it recovers nothing.

**O-7 (game design change) Stronger raise.** `tuning/earth.json`: `raised_enemy_speed_multiplier` 0.6 to 0.4, `raise_radius_tiles` 1 to 2 (5 x 5). **This changes the game, not the AI**; it needs the developer and a fight measure of a raise first (the fight tool has none). Moves `earth_smoke` and every game with a raise. Not measured.

**O-8 (data) No casters.** Removing `abilities.casters` gives D's Water result (66) but the AI never raises (fails U-1 by construction). Not recommended.

## 4. Recommendation

Apply **O-1 with `per_army_supply` 32 and `max` 1, and O-2 (70 / 0 / 30)**, in all seven profiles, plus **O-5** as insurance. It is the best arm measured at 72 games that keeps the AI raising: 52 of 72 against A-M's 38 (Wilson 61 to 81 percent), raise in 64 of 72 games, Forge Rings at 300 s back to 5.00. Data only for O-1 and O-2; O-5 is a few lines in `AiBrain.TrainSupport` with one test.

Then, if the developer wants Earth against Water back at the E-M level (66) with raises kept, build **O-3** (`min_producers` 7) as the next AI package: J shows that a Guardian tech that waits for the army costs nothing (21 against D's 22 on 24 games), and O-3 says "wait for the army" directly instead of through army supply. O-4 waits for the re-measure; O-7 is for the playtest.

Pins: the A5-4 pins and the four test lines in section 3 move; nothing else.

## 5. Acceptance bars for the re-measure (fixed before the run)

A fresh seed not within XOR 127 of a spent seed (Q-3), all seven profiles changed, `--balance` as A-M, 72 games per cross cell, 24 in the mirror:

- R-1 `earth_vs_water` Earth wins at least **47 of 72** (A-M 38; arm I 52; D control 66).
- R-2 Earth army supply at 450 s against Water, median, at least **53** (A-M 50.5; arm I 55; D 62).
- R-3 Forge Rings at 300 s against Water, mean, at least **4.8** (A-M 4.14; arm I 5.00; D 5.28).
- R-4 `raise_ground` at least once in at least **56 of 72** Water-cell games (the AI still uses the ability; arm I 64).
- R-5 `earth_vs_skai` Earth army supply at 300 s, median, at least **12** (A-M 12; no new loss there).
- R-6 Mirror slot 0 wins 7 to 17 of 24 (no seat effect).
- R-7 U-3 and U-4 of the abilities spec still pass (recast and grounding unchanged against Skai).

## 6. Questions for the developer

| # | Question | Recommended answer |
| --- | --- | --- |
| Q-1 | How much raising is worth how much strength? One Guardian from 32 army supply keeps raises in about 9 of 10 games; from 60 supply Earth plays at full strength but raises in about 1 game in 5. | 32 now (O-1 with O-2 keeps raises in 64 of 72 games at 52 wins); O-3 next to recover the rest. |
| Q-2 | Drop `earth_guardian_line` from the Earth draw (weight 0) and keep two openings, standard 70 and siege 30? | Yes; two openings keep the variety rule. |
| Q-3 | Seeds that differ only in their low bits replay the same games (this is how A-M replayed E-M). Should the seed rule say "not within XOR 127 of a spent seed", or should the harness mix the base seed through SplitMix before the game index? | The rule now; the harness change separately (it changes every derived seed, so it is a pin decision). |
| Q-4 | Is Raise Ground meant to win fights on its own (then O-7 and a fight measure of a raise), or to be a situational tool? | Situational for now; decide O-7 at the playtest. |

## 7. Not checked

- O-2c, O-3, O-4, O-5 and O-7 were not run; J (per 60) only at 24 games; F and G at 24; arm I only on the A-M seed (the re-measure needs a fresh one).
- The value of a single raise in a fight (the fight tool has no raises) and where raises land (not in records or traces).
- Army-queue stalls shorter than the 30 s trace resolution.
- Skai arms only at 24 games; the mirror cell; maps other than `prototype_1v1`.
- Whether Guardians die in fights or to raids (no per-type loss cause in the records).
