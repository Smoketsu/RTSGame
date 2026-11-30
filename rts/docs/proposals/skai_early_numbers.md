<!-- rts/docs/proposals/skai_early_numbers.md -->
<!-- Proposal (30 Nov 2026) for the developer: is Skai's early game, and its early air in particular, too strong on prototype_1v1? Evidence from committed AI-vs-AI records, fight sweeps and a scratch damage-attribution trace; up to three Skai number variants with paper maths and 36-game trials on a spent seed; a recommendation; a measurement plan fixed before any run; open questions with defaults. No code or committed data is changed by this file. Index: rts/docs/proposals/README.md. -->
# Proposal: Skai's early numbers

Written 30 Nov 2026 against `main` at `db641e2`. Every number is a **placeholder**. Nothing here is built until the developer decides.

## 1. Evidence: what wins Skai the 210 to 300 s window

Sources: the three committed baseline runs on current data (`aggressive_s5` both sides, content digest `c6fae931039c8e32`): `reports/roster_numbers_2/main_after` (seed 20261203), `reports/ai_midgame/self_s5` (20261209), `reports/ai_water_fixes/self_s5` (20261213), 216 games, Water won 0. The fight sweep `reports/roster_numbers_2/sweep` (reproduced exactly, 0 of 780 records differ). A scratch damage trace (below). Medians unless stated.

### 1.1 Timelines (216 games)

| Item | Skai | Water |
| --- | --- | --- |
| First unit of each early type, s | Windrunner 69, Talon 139, **Roc Rider 274**, Thunderhead 384 | Reef Runner 90, Pummeler 131, Shellback 150, Spoutling 244 |
| Trained per game | Windrunner 52, Roc 13, Talon 12 | Pummeler 27, Reef Runner 24, Shellback 10, Spoutling 11 |
| Army supply at 180 / 300 / 450 s | 13 / 33 / 68 | 12 / 28 / 12 |
| Common income to 150 / 210 / 270 / 300 s | 2,035 / 3,645 / 5,355 / 6,420 | 2,020 / 3,505 / 5,075 / 5,955 |
| Rare income to 300 s | 668 | 430 |
| Bank at 300 s, common (mean bank over the game) | **695** (941) | 105 (160) |
| Non-worker spend to 300 s, common | 4,450 | 4,575 |
| Worker losses before the overrun | 2 | 5 |
| Water overrun | | 325 s |

Reading: Skai earns about 8 percent more common by 300 s but **spends no more** on its army and structures than Water; it floats about 700 common. Skai wins the window by trading better, not by out-spending.

### 1.2 Who does the damage, 210 to 300 s (scratch trace, 36 games)

Scratch instrumentation (a read-only tally of `UnitDamagedEvent` and `UnitKilledEvent` by attacker and target type, in a copy of the harness outside the repository, deleted after) on games 0 to 35 of seed 20261209 (spent). All 36 `state_hash` values equal the committed `ai_midgame/self_s5` records, so the tally changed no game. Per game, damage to enemy **army** units:

| Skai attacker | Damage, 120 to 210 s | Damage, 210 to 300 s (share) | Army kills, 210 to 300 s |
| --- | --- | --- | --- |
| Windrunner | 186 | **866 (0.63)** | 7.5 |
| Talon Marksman | 30 | 408 (0.30) | 2.8 |
| **Roc Rider** | 0 | **95 (0.07)** | 0.9 |
| Total Skai / total Water | 218 / 176 | 1,380 / 588 | 11.3 / 4.9 |

Roc Riders alive (mean): 0 at 210 s, 0.9 at 270 s, 2.4 at 300 s. Windrunners alive (median) 10 at 210 s, 13 at 300 s; Talons 4 and 6.

### 1.3 Skai openings: a natural experiment on Roc timing (216 games)

| Skai opening | Games | First Roc, s | Water army over Skai's at 300 s | Overrun, s |
| --- | --- | --- | --- | --- |
| `skai_air` (Roc 30 of 50) | 63 | 261 | **0.87** | 336 |
| `skai_standard` | 66 | 278 | 0.91 | 324 |
| `skai_fast_expand` | 50 | 237 | 0.79 | 296 |
| `skai_windrunner_pressure` (no Roc in the plan) | 37 | 283 | **0.66** | 309 |

Games whose first Roc came after 300 s (12) had Water's worst ratio (0.58, overrun 292 s). The Roc-heaviest opening is Water's best one.

### 1.4 Fight arithmetic: Skai's early units at equal value (flat sweep, 750 and 1500, both seats, Skai's view)

| Skai unit | Pummeler | Reef Runner | Shellback | Spoutling | Brinecaster | `water_ai_mix` |
| --- | --- | --- | --- | --- | --- | --- |
| Windrunner (75, range 4, 3.5 t/s) | -0.63 | -0.25 | -0.93 | +0.36 | -0.14 | -0.76 |
| Talon (100, range 6, 2.5 t/s) | -0.57 | -0.11 | -0.94 | +0.46 | +0.04 | -0.75 |
| Roc Rider (200, air, range 5, 4.0 t/s) | +1.00 | +1.00 | +0.13 | +0.10 | +1.00 | -0.55 |
| `skai_ai_mix` | +0.24 | +0.24 | -0.65 | +0.46 | +0.40 | -0.69 |

Under plain attack-move the Windrunner and Talon lose to every Water unit but the Spoutling; Water's mix beats Skai's by 0.69. The game is different because the AI kites (`AiBrainFight.TryKite`: range gap at least 2, base speed at least 0.8 of the enemy's): the Windrunner and the Talon kite the Pummeler and the Shellback, and under that rule the Pummeler loses by 0.61 to 0.71 of value (`specs/roster_numbers_1.md` 1.2, measured). Momentum adds up to 20 percent speed and damage to a unit that keeps moving, which a kiting unit does. Range and speed: Windrunner 4 / 3.5, Talon 6 / 2.5 against Pummeler 1 / 2.55 on dry ground, Shellback 2 / 1.53, Reef Runner 4 / 3.49 (not kited), Spoutling 5 / 2.55 (not kited).

The Roc's +1.00 against the Pummeler, Reef Runner and Brinecaster is a layer fact (they cannot hit air off the flood), not a cost fact: no Roc cost makes a unit that cannot shoot it win.

### 1.5 Other matchups

Only the Skai mirror exists (two factions). Skai mirror games on current data: 24 of 24 decided, slot 0 won 16 (`roster_numbers_2/mirrors_after`; `balance_first`, older data, 35 / 37). A Skai change cannot shift the mirror's balance, only its pace and unit mix, so the mirror is a sanity check, not a balance check. No AI-vs-AI data on `long_lowland` or `twin_chokes` exists for current data or the current AI.

### 1.6 Answer

**Skai's early air is not out of line in the 210 to 300 s window: the Roc Rider does 7 percent of Skai's damage there and is barely on the field.** The window is won by massed Windrunners (63 percent) and Talons (30 percent) kiting a Pummeler-heavy Water army, with equal spending. At equal value without kiting those units lose to Water, so their numbers are not out of line in a straight fight; what is out of line is the outcome of the AI's kited fight, and the cause is shared between Skai's range and speed, the Pummeler's melee range, and Water's AI (it builds the kited unit most and attacks into the kite). The trials in section 3 test whether any small Skai number changes that.
