<!-- fights.md: written by the balance harness --fights (rts/tools/BalanceHarness/FightCoordinator.cs); not a source file. -->
# Equal-value fights

- Data digest: tuning 34941bbd46bcb9b1, content 694e83dd774fb103.
- Base seed 20261118; fight seed = SeedDerivation.GameSeed(base seed, "fights", fight ID, 0).
- Value: cost_common + cost_rare per unit; an army is the recipe repeated k = max(1, (2V + rv) / (2 rv)) times.
- Control: plain attack-move at the enemy front rank, idle units re-target every 2 s; no strategic AI, no HQ.
- Fights: 1026 (19 sides); determinism spot check: 2 fights re-run in-process, 0 mismatches.

**FIGHTS fights=1026 decided=1012 draws=0 stalemates=13 unresolved=1 mismatched=136 checks_passed=2 of=8 dome_absorbed=13**

## Design-rule checks

| Check | Rule | Threshold | Result | Detail |
| --- | --- | --- | --- | --- |
| rule1_no_immunity | P-005 1.6 rule 1 | >= 2 mobile and >= 1 static answers per enemy unit or HQ; every armed unit hits Ground | PASS | 38 targets checked |
| rule2_multiplier_band | P-005 1.6 rule 2 | multipliers in [0.5, 1.5]; ratio within a damage type <= 2 | FAIL | drench/structure 0.25 below 0.5<br>drench ratio 4.00 above 2 |
| rule3_counter_margin | P-005 1.6 rule 3 | counter keeps >= 0.2 value, exchange ratio <= 3 | FAIL | skai.roc_rider loses to water.leviathan on flat: water.leviathan in seat 0 exchange ratio 11.2 above 3<br>skai.roc_rider loses to water.leviathan on flat: water.leviathan in seat 1 exchange ratio 11.2 above 3<br>skai.stormcaller loses to water.shellback on flat: water.shellback in seat 0 exchange ratio inf above 3<br>skai.stormcaller loses to water.shellback on flat: water.shellback in seat 1 exchange ratio inf above 3<br>skai.talon_archer loses to water.leviathan on flat: water.leviathan in seat 0 exchange ratio 49.3 above 3<br>skai.talon_archer loses to water.leviathan on flat: water.leviathan in seat 1 exchange ratio 24.1 above 3<br>skai.thunderhead loses to skai.roc_rider on flat: skai.roc_rider in seat 0 exchange ratio inf above 3<br>skai.thunderhead loses to skai.roc_rider on flat: skai.roc_rider in seat 1 exchange ratio inf above 3<br>skai.windrunner loses to water.leviathan on flat: water.leviathan in seat 0 exchange ratio inf above 3<br>skai.windrunner loses to water.leviathan on flat: water.leviathan in seat 1 exchange ratio inf above 3<br>water.grasper loses to skai.roc_rider on flat: skai.roc_rider in seat 0 exchange ratio inf above 3<br>water.grasper loses to skai.roc_rider on flat: skai.roc_rider in seat 1 exchange ratio inf above 3<br>water.ink_lobber loses to skai.roc_rider on flat: skai.roc_rider in seat 0 exchange ratio inf above 3<br>water.ink_lobber loses to skai.roc_rider on flat: skai.roc_rider in seat 1 exchange ratio inf above 3<br>water.leviathan loses to water.shellback on flat: water.shellback in seat 1 exchange ratio 3.0 above 3<br>water.reef_runner loses to skai.roc_rider on flat: skai.roc_rider in seat 0 exchange ratio inf above 3<br>water.reef_runner loses to skai.roc_rider on flat: skai.roc_rider in seat 1 exchange ratio inf above 3<br>water.shellback loses to skai.thunderhead on flat: skai.thunderhead in seat 0 exchange ratio inf above 3<br>water.shellback loses to skai.thunderhead on flat: skai.thunderhead in seat 1 exchange ratio inf above 3<br>water.spoutling loses to water.leviathan on flat: water.leviathan in seat 0 exchange ratio 61.7 above 3<br>water.spoutling loses to water.leviathan on flat: water.leviathan in seat 1 exchange ratio 61.7 above 3 |
| rule4_no_dominant_unit | P-005 1.6 rule 4 | no unit beats all its faction mates on flat | PASS | no dominant unit |
| rule4_every_unit_wins | P-005 1.6 rule 4 | every unit beats >= 1 unit of another faction on flat | FAIL | skai.stormcaller beats no unit of another faction on flat |
| rule5_two_answers | P-005 1.6 rule 5 | >= 1 unit and >= 1 terrain answers per threat and faction | FAIL | air (skai.roc_rider) against earth: 1 unit answers (earth.lancer), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>air (skai.roc_rider) against skai: 1 unit answers (skai.windrunner), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>air (skai.roc_rider) against water: 1 unit answers (water.leviathan), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_armour (water.grasper) against earth: 3 unit answers (earth.bruiser, earth.lancer, earth.siege_beast), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_armour (water.grasper) against skai: 2 unit answers (skai.roc_rider, skai.thunderhead), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_armour (water.grasper) against water: 2 unit answers (water.ink_lobber, water.leviathan), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_light (skai.windrunner) against earth: 5 unit answers (earth.bruiser, earth.guardian, earth.lancer, earth.sentinel, earth.siege_beast), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_light (skai.windrunner) against skai: 1 unit answers (skai.thunderhead), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_light (skai.windrunner) against water: 5 unit answers (water.grasper, water.ink_lobber, water.leviathan, water.reef_runner, water.shellback), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only) |
| rule6_hq_floor | P-005 1.6 rule 6 | Rooted HQ lives >= 15.0 s against 30 supply | FAIL | skai skai.stormcaller x10 vs skai.great_aerie: 11.0 s, needs >= 15.0 s<br>skai skai.stormcaller x10 vs water.grand_shell: 13.5 s, needs >= 15.0 s<br>skai skai.thunderhead x7 vs earth.titan: 12.6 s, needs >= 15.0 s<br>skai skai.thunderhead x7 vs skai.great_aerie: 8.4 s, needs >= 15.0 s<br>skai skai.thunderhead x7 vs water.grand_shell: 10.4 s, needs >= 15.0 s<br>skai skai.windrunner x30 vs skai.great_aerie: 13.9 s, needs >= 15.0 s<br>water water.ink_lobber x15 vs earth.titan: 9.0 s, needs >= 15.0 s<br>water water.ink_lobber x15 vs skai.great_aerie: 6.6 s, needs >= 15.0 s<br>water water.ink_lobber x15 vs water.grand_shell: 7.6 s, needs >= 15.0 s<br>water water.leviathan x7 vs earth.titan: 3.0 s, needs >= 15.0 s<br>water water.leviathan x7 vs skai.great_aerie: 3.0 s, needs >= 15.0 s<br>water water.leviathan x7 vs water.grand_shell: 3.0 s, needs >= 15.0 s<br>water water.reef_runner x30 vs skai.great_aerie: 14.2 s, needs >= 15.0 s |
| matchups_agree | P-005 developer decision 1 (rule 7) | every unit has an entry; wins and loses match the fights | FAIL | earth.bruiser: no entry in matchups.json<br>earth.guardian: no entry in matchups.json<br>earth.lancer: no entry in matchups.json<br>earth.sentinel: no entry in matchups.json<br>earth.siege_beast: no entry in matchups.json<br>skai.stormcaller: claims it beats water.spoutling on flat; measured seat 0 loss (left 0.00), seat 1 win (left 0.33)<br>water.spoutling: wins is null, but every armed unit must claim a fight it wins |

## Value exchange: flat, 750

| | earth.bruiser | earth.guardian | earth.lancer | earth.sentinel | earth.siege_beast | skai.roc_rider | skai.stormcaller | skai.talon_archer | skai.thunderhead | skai.windrunner | water.grasper | water.ink_lobber | water.leviathan | water.reef_runner | water.shellback | water.spoutling | water_ai_mix | skai_ai_mix | earth_ai_mix |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth.bruiser | · | +0.86 | -0.65 | +0.27 | -0.09 | -1.00 | +0.14 | +0.39 | -1.00 | +0.50 | +0.22 | -0.25 | -0.78 | +0.41 | +0.69 | +0.32 | +0.15 | -0.25 | – |
| earth.guardian | -0.86 | · | -0.76 | -0.35 | -0.57 | -1.00 | +0.51 | +0.12 | -1.00 | +0.38 | -0.84 | +0.00* | -0.79 | +0.23 | -0.86 | +0.02 | -0.89 | -0.25 | – |
| earth.lancer | +0.61 | +0.76 | · | -0.15 | +0.36 | +0.25 | +0.32 | +0.04 | -0.36 | +0.26 | +0.29 | +0.32 | -0.64 | -0.03 | -0.29 | +0.61 | +0.10 | +0.25 | – |
| earth.sentinel | -0.34 | +0.38 | +0.07 | · | -0.28 | +0.06* | +0.36 | +0.18 | -0.59 | +0.40 | -0.54 | +0.20 | -0.85 | +0.41 | -0.97 | +0.55 | -0.71 | +0.16 | – |
| earth.siege_beast | +0.01 | +0.53 | -0.31 | +0.27 | · | -1.00 | +0.66 | +0.36 | -1.00 | +0.57 | +0.41 | +0.50 | -0.51 | +0.60 | -1.00 | +0.35 | -0.58 | -0.25 | – |
| skai.roc_rider | +1.00 | +1.00 | -0.31 | +0.07* | +1.00 | · | +1.00 | +0.09 | +1.00 | -0.25 | +1.00 | +1.00 | -0.79 | +1.00 | S | +0.20 | -0.42 | +0.24 | – |
| skai.stormcaller | -0.12 | -0.51 | -0.38 | -0.38 | -0.57 | -1.00 | · | -0.38 | -1.00 | -0.30 | -0.18 | -0.17 | -0.83 | -0.24 | -0.94 | -0.29 | -0.78 | -0.60 | – |
| skai.talon_archer | -0.40 | +0.00 | -0.19 | -0.18 | -0.36 | -0.11 | +0.39 | · | -0.61 | +0.11 | -0.57 | +0.24 | -0.85 | +0.14 | -0.95 | +0.47 | -0.71 | +0.05 | – |
| skai.thunderhead | +1.00 | +1.00 | +0.45 | +0.59 | +1.00 | -1.00 | +1.00 | +0.65 | · | +0.72 | +1.00 | +1.00 | -0.55 | +1.00 | +1.00 | +0.70 | +0.18 | -0.25 | – |
| skai.windrunner | -0.47 | -0.32 | -0.10 | -0.32 | -0.46 | +0.23 | +0.25 | -0.26 | -0.55 | · | -0.66 | +0.05 | -0.99 | -0.24 | -0.85 | +0.35 | -0.75 | -0.40 | – |
| water.grasper | -0.12 | +0.83 | -0.10 | +0.56 | -0.29 | -1.00 | +0.37 | +0.59 | -1.00 | +0.65 | · | -0.22 | -0.99 | +0.59 | +0.65 | +0.57 | +0.22 | -0.25 | – |
| water.ink_lobber | +0.48 | +0.21* | -0.21 | -0.23 | -0.53 | -1.00 | +0.30 | -0.31 | -1.00 | -0.10 | +0.23 | · | -0.78 | -0.09* | -0.82 | -0.09* | -0.59 | -0.47 | – |
| water.leviathan | +0.85 | +0.78 | +0.64 | +0.88 | +0.51 | +0.79 | +0.83 | +0.86 | +0.55 | +0.99 | +0.99 | +0.78 | · | +0.83 | -0.59 | +0.88 | +0.67 | +0.87 | – |
| water.reef_runner | -0.42 | -0.28 | +0.16 | -0.33 | -0.57 | -1.00 | +0.04 | -0.04 | -1.00 | +0.29 | -0.61 | -0.04* | -0.84 | · | -0.85 | +0.51 | -0.75 | -0.25 | – |
| water.shellback | -0.68 | +1.00 | +0.38 | +0.97 | +1.00 | S | +1.00 | +0.91 | -1.00 | +0.95 | -0.64 | +1.00 | +0.59 | +0.93 | · | +0.85 | +0.16 | S | – |
| water.spoutling | -0.33 | -0.09 | -0.65 | -0.54 | -0.28 | -0.23 | +0.22 | -0.51 | -0.72 | -0.27 | -0.55 | -0.30* | -0.88 | -0.43 | -0.77 | · | -0.72 | -0.38 | – |
| water_ai_mix | -0.08 | +0.90 | -0.25 | +0.70 | +0.60 | +0.49 | +0.81 | +0.72 | -0.07 | +0.71 | -0.22 | +0.67 | -0.62 | +0.70 | -0.41 | +0.68 | · | +0.70 | – |
| skai_ai_mix | +0.25 | +0.25 | -0.29 | -0.16 | +0.25 | -0.29 | +0.60 | -0.02 | +0.25 | +0.35 | +0.25 | +0.39 | -0.88 | +0.25 | S | +0.42 | -0.70 | · | – |
| earth_ai_mix | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | · |

Cell (row, column) is the row's value left minus the column's, from the fight with the row in seat 0 and the column in seat 1. S stalemate, U unresolved, - mismatch, `*` the two seats of the pair disagree on the winner, · the diagonal.

## Value exchange: flat, 1200

| | earth.bruiser | earth.guardian | earth.lancer | earth.sentinel | earth.siege_beast | skai.roc_rider | skai.stormcaller | skai.talon_archer | skai.thunderhead | skai.windrunner | water.grasper | water.ink_lobber | water.leviathan | water.reef_runner | water.shellback | water.spoutling | water_ai_mix | skai_ai_mix | earth_ai_mix |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth.bruiser | · | +0.90 | -0.66 | +0.49 | +0.20* | -1.00 | +0.27 | +0.52 | -1.00 | +0.53 | +0.39 | -0.17 | -0.89 | +0.47 | +0.69 | +0.34 | – | – | – |
| earth.guardian | -0.89 | · | -0.81 | -0.33 | -0.47 | -1.00 | +0.57 | +0.17 | -1.00 | -0.19* | -0.84 | +0.21* | -0.83 | -0.22 | -1.00 | -0.45 | – | – | – |
| earth.lancer | +0.63 | +0.83 | · | +0.16 | +0.40 | +0.50 | +0.46 | +0.36 | -0.47 | +0.36 | +0.37 | +0.27 | -0.67 | -0.07* | -0.65 | +0.39 | – | – | – |
| earth.sentinel | -0.46 | +0.22 | -0.20 | · | -0.40 | +0.31 | +0.36 | +0.14 | -0.66 | +0.20 | -0.57 | +0.22 | -0.91 | +0.11 | -0.93 | +0.39 | – | – | – |
| earth.siege_beast | +0.16* | +0.51 | -0.39 | +0.41 | · | -1.00 | +0.67 | +0.44 | -1.00 | +0.35 | +0.49 | +0.49 | -0.67 | +0.45 | -1.00 | +0.16 | – | – | – |
| skai.roc_rider | +1.00 | +1.00 | -0.46 | -0.31 | +1.00 | · | +1.00 | -0.40 | +1.00 | -0.35 | +1.00 | +1.00 | -0.89 | +1.00 | S | -0.32 | – | – | –* |
| skai.stormcaller | -0.19 | -0.60 | -0.48 | -0.47 | -0.67 | -1.00 | · | -0.33 | -1.00 | -0.27 | -0.21 | -0.25 | -0.97 | -0.26 | -1.00 | -0.19 | – | – | – |
| skai.talon_archer | -0.54 | -0.28 | -0.29 | -0.17 | -0.35 | +0.29 | +0.36 | · | -0.63 | -0.21 | -0.58 | +0.12 | -0.96 | -0.34 | -0.95 | +0.37 | – | – | – |
| skai.thunderhead | +1.00 | +1.00 | +0.47 | +0.67 | +1.00 | -1.00 | +1.00 | +0.70 | · | +0.74 | +1.00 | +1.00 | -0.34 | +1.00 | +1.00 | +0.68 | – | – | – |
| skai.windrunner | -0.55 | -0.25* | -0.41 | -0.16 | -0.46 | +0.30 | +0.32 | +0.29 | -0.80 | · | -0.62 | +0.06 | -0.98 | -0.26 | -0.92 | +0.33 | – | – | – |
| water.grasper | -0.37 | +0.84 | -0.10 | +0.60 | -0.42 | -1.00 | +0.28 | +0.55 | -1.00 | +0.58 | · | +0.00* | -1.00 | +0.54 | +0.56 | +0.42 | – | – | – |
| water.ink_lobber | +0.41 | +0.28* | -0.21 | -0.27 | -0.61 | -1.00 | +0.32 | -0.15 | -1.00 | -0.02 | +0.32* | · | -0.81 | -0.03* | -0.98 | +0.03 | – | – | – |
| water.leviathan | +0.91 | +0.82 | +0.62 | +0.90 | +0.67 | +0.89 | +0.94 | +0.96 | +0.34 | +0.98 | +1.00 | +0.81 | · | +0.95 | -0.48 | +0.97 | – | – | – |
| water.reef_runner | -0.47 | +0.31 | -0.10* | -0.14 | -0.47 | -1.00 | +0.28 | +0.29 | -1.00 | +0.25 | -0.55 | -0.08* | -0.96 | · | -0.87 | +0.41 | – | – | – |
| water.shellback | -0.66 | +1.00 | +0.63 | +1.00 | +1.00 | S | +1.00 | +0.98 | -1.00 | +0.99 | -0.57 | +1.00 | +0.84 | +0.98 | · | +0.95 | – | – | – |
| water.spoutling | -0.35 | +0.47 | -0.49 | -0.40 | -0.36 | +0.44 | +0.22 | -0.33 | -0.60 | -0.34 | -0.45 | -0.23 | -0.99 | -0.43 | -0.88 | · | – | – | – |
| water_ai_mix | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | · | – | +0.14 |
| skai_ai_mix | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | · | – |
| earth_ai_mix | – | – | – | – | – | –* | – | – | – | – | – | – | – | – | – | – | -0.26 | – | · |

Cell (row, column) is the row's value left minus the column's, from the fight with the row in seat 0 and the column in seat 1. S stalemate, U unresolved, - mismatch, `*` the two seats of the pair disagree on the winner, · the diagonal.

## Value exchange: flat, 1500

| | earth.bruiser | earth.guardian | earth.lancer | earth.sentinel | earth.siege_beast | skai.roc_rider | skai.stormcaller | skai.talon_archer | skai.thunderhead | skai.windrunner | water.grasper | water.ink_lobber | water.leviathan | water.reef_runner | water.shellback | water.spoutling | water_ai_mix | skai_ai_mix | earth_ai_mix |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth.bruiser | · | +0.86 | -0.65 | +0.38 | -0.30 | -1.00 | +0.08 | +0.49 | -1.00 | +0.49 | +0.33 | -0.52 | -0.93 | +0.44 | +0.63 | +0.34 | +0.06 | -0.25 | -0.38 |
| earth.guardian | -0.86 | · | -0.77 | +0.10 | -0.43 | -1.00 | +0.54 | +0.50 | -1.00 | +0.41 | -0.83 | +0.03* | -0.81 | +0.23 | -0.99 | -0.09 | -0.90 | -0.25 | -0.86 |
| earth.lancer | +0.67 | +0.77 | · | +0.21* | +0.45 | +0.32 | +0.27 | +0.26 | -0.54 | +0.15 | +0.12 | +0.10 | -0.75 | -0.24 | -0.63 | +0.52 | +0.10 | +0.24 | +0.47 |
| earth.sentinel | -0.41 | -0.11 | +0.05* | · | -0.46 | -0.10 | +0.24 | +0.08 | -0.63 | +0.17 | -0.55 | -0.27 | -0.94 | +0.17* | -0.95 | +0.45 | -0.78 | -0.33 | -0.55 |
| earth.siege_beast | +0.20 | +0.44 | -0.38 | +0.49 | · | -1.00 | +0.63 | +0.56 | -1.00 | +0.52 | +0.57 | +0.52 | -0.72 | +0.54 | -0.99 | +0.49 | -0.62 | -0.25 | -0.23 |
| skai.roc_rider | +1.00 | +1.00 | -0.36 | +0.14 | +1.00 | · | +1.00 | +0.23 | +1.00 | -0.16 | +1.00 | +1.00 | -0.91 | +1.00 | S | -0.16* | -0.69 | +0.41 | +0.63 |
| skai.stormcaller | -0.04 | -0.41 | -0.27 | -0.24 | -0.61 | -1.00 | · | -0.25 | -1.00 | -0.16 | -0.19* | -0.18 | -0.92 | -0.09 | -1.00 | -0.12* | -0.74 | -0.67 | -0.31 |
| skai.talon_archer | -0.47 | -0.49 | -0.25 | -0.07 | -0.54 | -0.23 | +0.19 | · | -0.69 | -0.23 | -0.57 | -0.03 | -0.96 | -0.33 | -0.92 | +0.43 | -0.82 | -0.33 | -0.58 |
| skai.thunderhead | +1.00 | +1.00 | +0.45 | +0.70 | +1.00 | -1.00 | +1.00 | +0.72 | · | +0.81 | +1.00 | +1.00 | -0.79 | +1.00 | +1.00 | +0.69 | +0.53 | -0.25 | +0.90 |
| skai.windrunner | -0.50 | -0.40 | -0.25 | -0.19 | -0.53 | +0.33 | +0.30 | +0.23 | -0.81 | · | -0.61 | -0.36 | -1.00 | -0.27 | -0.91 | +0.42 | -0.80 | -0.42 | -0.59 |
| water.grasper | -0.30 | +0.82 | -0.18 | +0.57 | -0.50 | -1.00 | -0.15* | +0.57 | -1.00 | +0.60 | · | -0.35 | -1.00 | +0.54 | +0.52 | +0.45 | -0.41 | -0.25 | -0.45 |
| water.ink_lobber | +0.50 | +0.32* | -0.07 | +0.11 | -0.55 | -1.00 | +0.37 | +0.35 | -1.00 | +0.36 | +0.29 | · | -0.80 | +0.39 | -0.90 | +0.58 | -0.59 | -0.49 | -0.18* |
| water.leviathan | +0.93 | +0.83 | +0.75 | +0.95 | +0.72 | +0.91 | +0.96 | +0.98 | +0.79 | +1.00 | +1.00 | +0.80 | · | +0.96 | -0.68 | +0.98 | +0.75 | +0.91 | +0.86 |
| water.reef_runner | -0.44 | -0.23 | +0.23 | +0.06* | -0.56 | -1.00 | +0.09 | +0.29 | -1.00 | +0.22 | -0.55 | -0.44 | -0.95 | · | -0.94 | +0.43 | -0.79 | -0.25 | -0.55 |
| water.shellback | -0.64 | +1.00 | +0.73 | +1.00 | +1.00 | U | +1.00 | +0.99 | -1.00 | +1.00 | -0.51 | +1.00 | +0.61 | +0.98 | · | +0.97 | +0.60 | S | -0.62 |
| water.spoutling | -0.39 | +0.26 | -0.55 | -0.46 | -0.46 | -0.13* | -0.33* | -0.44 | -0.75 | -0.39 | -0.49 | -0.65 | -0.98 | -0.47 | -0.88 | · | -0.72 | -0.46 | -0.53 |
| water_ai_mix | -0.02 | +0.91 | -0.07 | +0.76 | +0.67 | +0.63 | +0.64 | +0.75 | -0.41 | +0.80 | +0.30 | +0.59 | -0.79 | +0.77 | -0.66 | +0.72 | · | +0.69 | +0.14 |
| skai_ai_mix | +0.25 | +0.25 | -0.24 | +0.32 | +0.25 | -0.41 | +0.50 | +0.34 | +0.25 | +0.42 | +0.25 | +0.25 | -0.91 | +0.25 | S | +0.57 | -0.68 | · | -0.30 |
| earth_ai_mix | +0.38 | +0.86 | -0.44 | +0.56 | +0.09 | -0.64 | +0.21 | +0.56 | -0.82 | +0.60 | +0.48 | -0.23* | -0.86 | +0.59 | +0.61 | +0.50 | -0.26 | +0.32 | · |

Cell (row, column) is the row's value left minus the column's, from the fight with the row in seat 0 and the column in seat 1. S stalemate, U unresolved, - mismatch, `*` the two seats of the pair disagree on the winner, · the diagonal.

## HQ floor (Rooted >= 15.0 s against 30 supply)

| Attacker | Army | Count | Defender HQ | State | Time to kill | Result |
| --- | --- | ---: | --- | --- | ---: | --- |
| earth | earth.bruiser | 15 | earth.titan | uprooted | 19.5 s | reported |
| earth | earth.bruiser | 15 | earth.titan | rooted | 22.1 s | PASS |
| earth | earth.bruiser | 15 | skai.great_aerie | uprooted | 10.8 s | reported |
| earth | earth.bruiser | 15 | skai.great_aerie | rooted | 16.8 s | PASS |
| earth | earth.bruiser | 15 | water.grand_shell | uprooted | 12.9 s | reported |
| earth | earth.bruiser | 15 | water.grand_shell | rooted | 20.6 s | PASS |
| earth | earth.guardian | 10 | earth.titan | uprooted | 63.4 s | reported |
| earth | earth.guardian | 10 | earth.titan | rooted | 67.2 s | PASS |
| earth | earth.guardian | 10 | skai.great_aerie | uprooted | 34.2 s | reported |
| earth | earth.guardian | 10 | skai.great_aerie | rooted | 50.6 s | PASS |
| earth | earth.guardian | 10 | water.grand_shell | uprooted | 40.7 s | reported |
| earth | earth.guardian | 10 | water.grand_shell | rooted | 65.1 s | PASS |
| earth | earth.lancer | 15 | earth.titan | uprooted | 12.9 s | reported |
| earth | earth.lancer | 15 | earth.titan | rooted | 25.5 s | PASS |
| earth | earth.lancer | 15 | skai.great_aerie | uprooted | 7.3 s | reported |
| earth | earth.lancer | 15 | skai.great_aerie | rooted | 19.5 s | PASS |
| earth | earth.lancer | 15 | water.grand_shell | uprooted | 8.7 s | reported |
| earth | earth.lancer | 15 | water.grand_shell | rooted | 24.0 s | PASS |
| earth | earth.quarrier | 30 | earth.titan | uprooted | 44.5 s | reported |
| earth | earth.quarrier | 30 | earth.titan | rooted | 54.9 s | PASS |
| earth | earth.quarrier | 30 | skai.great_aerie | uprooted | 24.2 s | reported |
| earth | earth.quarrier | 30 | skai.great_aerie | rooted | 39.0 s | PASS |
| earth | earth.quarrier | 30 | water.grand_shell | uprooted | 28.0 s | reported |
| earth | earth.quarrier | 30 | water.grand_shell | rooted | 48.8 s | PASS |
| earth | earth.sentinel | 15 | earth.titan | uprooted | 31.8 s | reported |
| earth | earth.sentinel | 15 | earth.titan | rooted | 37.0 s | PASS |
| earth | earth.sentinel | 15 | skai.great_aerie | uprooted | 17.1 s | reported |
| earth | earth.sentinel | 15 | skai.great_aerie | rooted | 26.4 s | PASS |
| earth | earth.sentinel | 15 | water.grand_shell | uprooted | 20.4 s | reported |
| earth | earth.sentinel | 15 | water.grand_shell | rooted | 33.0 s | PASS |
| earth | earth.siege_beast | 7 | earth.titan | uprooted | 24.5 s | reported |
| earth | earth.siege_beast | 7 | earth.titan | rooted | 35.0 s | PASS |
| earth | earth.siege_beast | 7 | skai.great_aerie | uprooted | 14.0 s | reported |
| earth | earth.siege_beast | 7 | skai.great_aerie | rooted | 24.5 s | PASS |
| earth | earth.siege_beast | 7 | water.grand_shell | uprooted | 17.5 s | reported |
| earth | earth.siege_beast | 7 | water.grand_shell | rooted | 31.5 s | PASS |
| earth | earth_ai_mix | 13 | earth.titan | uprooted | 22.1 s | reported |
| earth | earth_ai_mix | 13 | earth.titan | rooted | 27.0 s | PASS |
| earth | earth_ai_mix | 13 | skai.great_aerie | uprooted | 12.6 s | reported |
| earth | earth_ai_mix | 13 | skai.great_aerie | rooted | 20.3 s | PASS |
| earth | earth_ai_mix | 13 | water.grand_shell | uprooted | 14.8 s | reported |
| earth | earth_ai_mix | 13 | water.grand_shell | rooted | 25.0 s | PASS |
| skai | skai.fledgling | 30 | earth.titan | uprooted | 39.2 s | reported |
| skai | skai.fledgling | 30 | earth.titan | rooted | 55.3 s | PASS |
| skai | skai.fledgling | 30 | skai.great_aerie | uprooted | 20.6 s | reported |
| skai | skai.fledgling | 30 | skai.great_aerie | rooted | 35.2 s | PASS |
| skai | skai.fledgling | 30 | water.grand_shell | uprooted | 26.3 s | reported |
| skai | skai.fledgling | 30 | water.grand_shell | rooted | 48.3 s | PASS |
| skai | skai.roc_rider | 10 | earth.titan | uprooted | 31.3 s | reported |
| skai | skai.roc_rider | 10 | earth.titan | rooted | 35.3 s | PASS |
| skai | skai.roc_rider | 10 | skai.great_aerie | uprooted | 16.9 s | reported |
| skai | skai.roc_rider | 10 | skai.great_aerie | rooted | 25.3 s | PASS |
| skai | skai.roc_rider | 10 | water.grand_shell | uprooted | 20.4 s | reported |
| skai | skai.roc_rider | 10 | water.grand_shell | rooted | 32.6 s | PASS |
| skai | skai.stormcaller | 10 | earth.titan | uprooted | 25.9 s | reported |
| skai | skai.stormcaller | 10 | earth.titan | rooted | 15.2 s | PASS |
| skai | skai.stormcaller | 10 | skai.great_aerie | uprooted | 14.6 s | reported |
| skai | skai.stormcaller | 10 | skai.great_aerie | rooted | 11.0 s | FAIL |
| skai | skai.stormcaller | 10 | water.grand_shell | uprooted | 17.7 s | reported |
| skai | skai.stormcaller | 10 | water.grand_shell | rooted | 13.5 s | FAIL |
| skai | skai.talon_archer | 15 | earth.titan | uprooted | 31.4 s | reported |
| skai | skai.talon_archer | 15 | earth.titan | rooted | 37.4 s | PASS |
| skai | skai.talon_archer | 15 | skai.great_aerie | uprooted | 16.8 s | reported |
| skai | skai.talon_archer | 15 | skai.great_aerie | rooted | 26.3 s | PASS |
| skai | skai.talon_archer | 15 | water.grand_shell | uprooted | 20.2 s | reported |
| skai | skai.talon_archer | 15 | water.grand_shell | rooted | 33.3 s | PASS |
| skai | skai.thunderhead | 7 | earth.titan | uprooted | 20.2 s | reported |
| skai | skai.thunderhead | 7 | earth.titan | rooted | 12.6 s | FAIL |
| skai | skai.thunderhead | 7 | skai.great_aerie | uprooted | 10.7 s | reported |
| skai | skai.thunderhead | 7 | skai.great_aerie | rooted | 8.4 s | FAIL |
| skai | skai.thunderhead | 7 | water.grand_shell | uprooted | 13.2 s | reported |
| skai | skai.thunderhead | 7 | water.grand_shell | rooted | 10.4 s | FAIL |
| skai | skai.windrunner | 30 | earth.titan | uprooted | 17.1 s | reported |
| skai | skai.windrunner | 30 | earth.titan | rooted | 18.9 s | PASS |
| skai | skai.windrunner | 30 | skai.great_aerie | uprooted | 9.2 s | reported |
| skai | skai.windrunner | 30 | skai.great_aerie | rooted | 13.9 s | FAIL |
| skai | skai.windrunner | 30 | water.grand_shell | uprooted | 11.0 s | reported |
| skai | skai.windrunner | 30 | water.grand_shell | rooted | 16.8 s | PASS |
| skai | skai_ai_mix | 14 | earth.titan | uprooted | 27.9 s | reported |
| skai | skai_ai_mix | 14 | earth.titan | rooted | 27.3 s | PASS |
| skai | skai_ai_mix | 14 | skai.great_aerie | uprooted | 15.5 s | reported |
| skai | skai_ai_mix | 14 | skai.great_aerie | rooted | 20.0 s | PASS |
| skai | skai_ai_mix | 14 | water.grand_shell | uprooted | 18.9 s | reported |
| skai | skai_ai_mix | 14 | water.grand_shell | rooted | 25.0 s | PASS |
| water | water.grasper | 15 | earth.titan | uprooted | 21.3 s | reported |
| water | water.grasper | 15 | earth.titan | rooted | 23.6 s | PASS |
| water | water.grasper | 15 | skai.great_aerie | uprooted | 11.9 s | reported |
| water | water.grasper | 15 | skai.great_aerie | rooted | 17.4 s | PASS |
| water | water.grasper | 15 | water.grand_shell | uprooted | 14.0 s | reported |
| water | water.grasper | 15 | water.grand_shell | rooted | 21.5 s | PASS |
| water | water.ink_lobber | 15 | earth.titan | uprooted | 13.9 s | reported |
| water | water.ink_lobber | 15 | earth.titan | rooted | 9.0 s | FAIL |
| water | water.ink_lobber | 15 | skai.great_aerie | uprooted | 7.8 s | reported |
| water | water.ink_lobber | 15 | skai.great_aerie | rooted | 6.6 s | FAIL |
| water | water.ink_lobber | 15 | water.grand_shell | uprooted | 9.7 s | reported |
| water | water.ink_lobber | 15 | water.grand_shell | rooted | 7.6 s | FAIL |
| water | water.leviathan | 7 | earth.titan | uprooted | 9.0 s | reported |
| water | water.leviathan | 7 | earth.titan | rooted | 3.0 s | FAIL |
| water | water.leviathan | 7 | skai.great_aerie | uprooted | 6.0 s | reported |
| water | water.leviathan | 7 | skai.great_aerie | rooted | 3.0 s | FAIL |
| water | water.leviathan | 7 | water.grand_shell | uprooted | 9.0 s | reported |
| water | water.leviathan | 7 | water.grand_shell | rooted | 3.0 s | FAIL |
| water | water.reef_runner | 30 | earth.titan | uprooted | 17.4 s | reported |
| water | water.reef_runner | 30 | earth.titan | rooted | 19.1 s | PASS |
| water | water.reef_runner | 30 | skai.great_aerie | uprooted | 9.6 s | reported |
| water | water.reef_runner | 30 | skai.great_aerie | rooted | 14.2 s | FAIL |
| water | water.reef_runner | 30 | water.grand_shell | uprooted | 11.4 s | reported |
| water | water.reef_runner | 30 | water.grand_shell | rooted | 17.3 s | PASS |
| water | water.shellback | 10 | earth.titan | uprooted | 38.9 s | reported |
| water | water.shellback | 10 | earth.titan | rooted | 41.1 s | PASS |
| water | water.shellback | 10 | skai.great_aerie | uprooted | 21.3 s | reported |
| water | water.shellback | 10 | skai.great_aerie | rooted | 31.3 s | PASS |
| water | water.shellback | 10 | water.grand_shell | uprooted | 25.3 s | reported |
| water | water.shellback | 10 | water.grand_shell | rooted | 38.7 s | PASS |
| water | water.spoutling | 15 | earth.titan | uprooted | 19.0 s | reported |
| water | water.spoutling | 15 | earth.titan | rooted | 69.7 s | PASS |
| water | water.spoutling | 15 | skai.great_aerie | uprooted | 10.4 s | reported |
| water | water.spoutling | 15 | skai.great_aerie | rooted | 44.8 s | PASS |
| water | water.spoutling | 15 | water.grand_shell | uprooted | 12.4 s | reported |
| water | water.spoutling | 15 | water.grand_shell | rooted | 58.9 s | PASS |
| water | water.tender | 30 | earth.titan | uprooted | 44.5 s | reported |
| water | water.tender | 30 | earth.titan | rooted | 57.8 s | PASS |
| water | water.tender | 30 | skai.great_aerie | uprooted | 24.2 s | reported |
| water | water.tender | 30 | skai.great_aerie | rooted | 39.0 s | PASS |
| water | water.tender | 30 | water.grand_shell | uprooted | 28.0 s | reported |
| water | water.tender | 30 | water.grand_shell | rooted | 48.8 s | PASS |
| water | water_ai_mix | 12 | earth.titan | uprooted | 24.0 s | reported |
| water | water_ai_mix | 12 | earth.titan | rooted | 25.9 s | PASS |
| water | water_ai_mix | 12 | skai.great_aerie | uprooted | 15.0 s | reported |
| water | water_ai_mix | 12 | skai.great_aerie | rooted | 19.9 s | PASS |
| water | water_ai_mix | 12 | water.grand_shell | uprooted | 17.8 s | reported |
| water | water_ai_mix | 12 | water.grand_shell | rooted | 24.0 s | PASS |

## Matchups file

| Unit | Claim | Measured | Agrees |
| --- | --- | --- | --- |
| earth.bruiser | (no entry) | - | missing |
| earth.guardian | (no entry) | - | missing |
| earth.lancer | (no entry) | - | missing |
| earth.sentinel | (no entry) | - | missing |
| earth.siege_beast | (no entry) | - | missing |
| skai.roc_rider | beats water.grasper on flat | measured seat 0 win (left 1.00), seat 1 win (left 1.00) | yes |
| skai.roc_rider | loses to water.leviathan on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| skai.stormcaller | beats water.spoutling on flat | measured seat 0 loss (left 0.00), seat 1 win (left 0.33) | no |
| skai.stormcaller | loses to water.shellback on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| skai.talon_archer | beats water.spoutling on flat | measured seat 0 win (left 0.43), seat 1 win (left 0.44) | yes |
| skai.talon_archer | loses to water.leviathan on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| skai.thunderhead | beats water.grasper on flat | measured seat 0 win (left 1.00), seat 1 win (left 1.00) | yes |
| skai.thunderhead | loses to skai.roc_rider on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| skai.windrunner | beats water.spoutling on flat | measured seat 0 win (left 0.42), seat 1 win (left 0.39) | yes |
| skai.windrunner | loses to water.leviathan on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| water.grasper | beats water.spoutling on flat | measured seat 0 win (left 0.45), seat 1 win (left 0.49) | yes |
| water.grasper | loses to skai.roc_rider on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| water.ink_lobber | beats water.spoutling on flat | measured seat 0 win (left 0.58), seat 1 win (left 0.65) | yes |
| water.ink_lobber | loses to skai.roc_rider on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| water.leviathan | beats skai.windrunner on flat | measured seat 0 win (left 1.00), seat 1 win (left 1.00) | yes |
| water.leviathan | loses to water.shellback on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| water.reef_runner | beats water.spoutling on flat | measured seat 0 win (left 0.43), seat 1 win (left 0.47) | yes |
| water.reef_runner | loses to skai.roc_rider on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| water.shellback | beats skai.stormcaller on flat | measured seat 0 win (left 1.00), seat 1 win (left 1.00) | yes |
| water.shellback | loses to skai.thunderhead on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |
| water.spoutling | wins: null | - | no |
| water.spoutling | loses to water.leviathan on flat | measured seat 0 loss (left 0.00), seat 1 loss (left 0.00) | yes |

## Suggested matchups entries

| Unit | Wins against | Loses to |
| --- | --- | --- |
| earth.bruiser | earth.guardian (left 0.86) | skai.roc_rider (their left 1.00) |
| earth.guardian | skai.talon_archer (left 0.50) | skai.roc_rider (their left 1.00) |
| earth.lancer | earth.guardian (left 0.77) | water.leviathan (their left 0.75) |
| earth.sentinel | water.spoutling (left 0.45) | water.shellback (their left 0.97) |
| earth.siege_beast | skai.stormcaller (left 0.62) | skai.roc_rider (their left 1.00) |
| skai.roc_rider | earth.bruiser (left 1.00) | water.leviathan (their left 0.91) |
| skai.stormcaller | null | water.shellback (their left 1.00) |
| skai.talon_archer | water.spoutling (left 0.44) | water.leviathan (their left 0.97) |
| skai.thunderhead | earth.bruiser (left 1.00) | skai.roc_rider (their left 1.00) |
| skai.windrunner | water.spoutling (left 0.40) | water.leviathan (their left 1.00) |
| water.grasper | earth.guardian (left 0.83) | skai.roc_rider (their left 1.00) |
| water.ink_lobber | water.spoutling (left 0.61) | skai.roc_rider (their left 1.00) |
| water.leviathan | skai.windrunner (left 1.00) | water.shellback (their left 0.64) |
| water.reef_runner | water.spoutling (left 0.45) | skai.roc_rider (their left 1.00) |
| water.shellback | skai.stormcaller (left 1.00) | skai.thunderhead (their left 1.00) |
| water.spoutling | earth.guardian (left 0.18) | water.leviathan (their left 0.98) |

## Stalemates, unresolved fights and seat splits

A seat split means the two seat orders of a pair have different winners. On high_ground and flooded the seats are not symmetric by design, so splits there show terrain at work, not seat bias. A `no_damage` stalemate counts only damage events; when shots absorbed by a shield dome fell inside the idle window the stalemate is `dome_absorbed` instead.

| Fight | Finding | Reason |
| --- | --- | --- |
| flat/750/earth.guardian/water.ink_lobber | seat split (earth.guardian wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/750/earth.sentinel/skai.roc_rider | seat split (earth.sentinel wins this order, skai.roc_rider wins the swapped order) | eliminated |
| flat/750/skai.roc_rider/water.shellback | stalemate | dome_absorbed |
| flat/750/water.shellback/skai.roc_rider | stalemate | dome_absorbed |
| flat/750/water.ink_lobber/water.reef_runner | seat split (water.reef_runner wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/750/water.ink_lobber/water.spoutling | seat split (water.spoutling wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/750/water.shellback/skai_ai_mix | stalemate | dome_absorbed |
| flat/750/skai_ai_mix/water.shellback | stalemate | dome_absorbed |
| flat/1200/earth.bruiser/earth.siege_beast | seat split (earth.bruiser wins this order, earth.siege_beast wins the swapped order) | eliminated |
| flat/1200/earth.guardian/skai.windrunner | seat split (skai.windrunner wins this order, earth.guardian wins the swapped order) | eliminated |
| flat/1200/earth.guardian/water.ink_lobber | seat split (earth.guardian wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/1200/earth.guardian/skai_ai_mix | stalemate | dome_absorbed |
| flat/1200/skai_ai_mix/earth.guardian | stalemate | dome_absorbed |
| flat/1200/earth.lancer/water.reef_runner | seat split (water.reef_runner wins this order, earth.lancer wins the swapped order) | eliminated |
| flat/1200/skai.roc_rider/water.shellback | stalemate | dome_absorbed |
| flat/1200/water.shellback/skai.roc_rider | stalemate | dome_absorbed |
| flat/1200/water.grasper/water.ink_lobber | seat split (water.grasper wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/1200/water.ink_lobber/water.reef_runner | seat split (water.reef_runner wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/1200/water.shellback/skai_ai_mix | stalemate | dome_absorbed |
| flat/1200/skai_ai_mix/water.shellback | stalemate | dome_absorbed |
| flat/1500/earth.guardian/water.ink_lobber | seat split (earth.guardian wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/1500/earth.lancer/earth.sentinel | seat split (earth.lancer wins this order, earth.sentinel wins the swapped order) | eliminated |
| flat/1500/earth.sentinel/water.reef_runner | seat split (earth.sentinel wins this order, water.reef_runner wins the swapped order) | eliminated |
| flat/1500/skai.roc_rider/water.shellback | stalemate | dome_absorbed |
| flat/1500/water.shellback/skai.roc_rider | unresolved | time_cap |
| flat/1500/skai.roc_rider/water.spoutling | seat split (water.spoutling wins this order, skai.roc_rider wins the swapped order) | eliminated |
| flat/1500/skai.stormcaller/water.grasper | seat split (water.grasper wins this order, skai.stormcaller wins the swapped order) | eliminated |
| flat/1500/skai.stormcaller/water.spoutling | seat split (water.spoutling wins this order, skai.stormcaller wins the swapped order) | eliminated |
| flat/1500/earth_ai_mix/water.ink_lobber | seat split (water.ink_lobber wins this order, earth_ai_mix wins the swapped order) | eliminated |
| flat/1500/water.shellback/skai_ai_mix | stalemate | dome_absorbed |
| flat/1500/skai_ai_mix/water.shellback | stalemate | dome_absorbed |

## All fights

| Fight | Result | Reason | Seconds | Left 0 | Left 1 | Values |
| --- | --- | --- | ---: | ---: | ---: | --- |
| flat/750/earth.bruiser/earth.guardian | seat0 | eliminated | 15.6 | 0.856 | 0.000 | 750/760 |
| flat/750/earth.guardian/earth.bruiser | seat1 | eliminated | 15.8 | 0.000 | 0.859 | 760/750 |
| flat/750/earth.bruiser/earth.lancer | seat1 | eliminated | 15.5 | 0.000 | 0.649 | 750/750 |
| flat/750/earth.lancer/earth.bruiser | seat0 | eliminated | 15.7 | 0.607 | 0.000 | 750/750 |
| flat/750/earth.bruiser/earth.sentinel | seat0 | eliminated | 34.1 | 0.272 | 0.000 | 750/800 |
| flat/750/earth.sentinel/earth.bruiser | seat1 | eliminated | 29.6 | 0.000 | 0.341 | 800/750 |
| flat/750/earth.bruiser/earth.siege_beast | seat1 | eliminated | 33.4 | 0.000 | 0.093 | 750/760 |
| flat/750/earth.siege_beast/earth.bruiser | seat0 | eliminated | 37.0 | 0.010 | 0.000 | 760/750 |
| flat/750/earth.bruiser/skai.roc_rider | seat1 | eliminated | 35.2 | 0.000 | 1.000 | 750/800 |
| flat/750/skai.roc_rider/earth.bruiser | seat0 | eliminated | 35.3 | 1.000 | 0.000 | 800/750 |
| flat/750/earth.bruiser/skai.stormcaller | seat0 | eliminated | 18.3 | 0.143 | 0.000 | 750/760 |
| flat/750/skai.stormcaller/earth.bruiser | seat1 | eliminated | 18.4 | 0.000 | 0.120 | 760/750 |
| flat/750/earth.bruiser/skai.talon_archer | seat0 | eliminated | 27.8 | 0.388 | 0.000 | 750/800 |
| flat/750/skai.talon_archer/earth.bruiser | seat1 | eliminated | 24.8 | 0.000 | 0.401 | 800/750 |
| flat/750/earth.bruiser/skai.thunderhead | seat1 | eliminated | 13.9 | 0.000 | 1.000 | 750/795 |
| flat/750/skai.thunderhead/earth.bruiser | seat0 | eliminated | 11.7 | 1.000 | 0.000 | 795/750 |
| flat/750/earth.bruiser/skai.windrunner | seat0 | eliminated | 21.0 | 0.500 | 0.000 | 750/750 |
| flat/750/skai.windrunner/earth.bruiser | seat1 | eliminated | 21.5 | 0.000 | 0.468 | 750/750 |
| flat/750/earth.bruiser/water.grasper | seat0 | eliminated | 24.0 | 0.224 | 0.000 | 750/800 |
| flat/750/water.grasper/earth.bruiser | seat1 | eliminated | 30.1 | 0.000 | 0.121 | 800/750 |
| flat/750/earth.bruiser/water.ink_lobber | seat1 | eliminated | 20.0 | 0.000 | 0.252 | 750/760 |
| flat/750/water.ink_lobber/earth.bruiser | seat0 | eliminated | 14.4 | 0.477 | 0.000 | 760/750 |
| flat/750/earth.bruiser/water.leviathan | seat1 | eliminated | 10.3 | 0.000 | 0.775 | 750/760 |
| flat/750/water.leviathan/earth.bruiser | seat0 | eliminated | 8.0 | 0.850 | 0.000 | 760/750 |
| flat/750/earth.bruiser/water.reef_runner | seat0 | eliminated | 26.1 | 0.407 | 0.000 | 750/750 |
| flat/750/water.reef_runner/earth.bruiser | seat1 | eliminated | 24.2 | 0.000 | 0.420 | 750/750 |
| flat/750/earth.bruiser/water.shellback | seat0 | eliminated | 20.5 | 0.694 | 0.000 | 750/700 |
| flat/750/water.shellback/earth.bruiser | seat1 | eliminated | 20.6 | 0.000 | 0.681 | 700/750 |
| flat/750/earth.bruiser/water.spoutling | seat0 | eliminated | 22.9 | 0.320 | 0.000 | 750/750 |
| flat/750/water.spoutling/earth.bruiser | seat1 | eliminated | 21.7 | 0.000 | 0.329 | 750/750 |
| flat/750/earth.bruiser/water_ai_mix | seat0 | eliminated | 25.2 | 0.151 | 0.000 | 750/790 |
| flat/750/water_ai_mix/earth.bruiser | seat1 | eliminated | 28.4 | 0.000 | 0.079 | 790/750 |
| flat/750/earth.bruiser/skai_ai_mix | seat1 | eliminated | 70.0 | 0.000 | 0.245 | 750/815 |
| flat/750/skai_ai_mix/earth.bruiser | seat0 | eliminated | 64.1 | 0.245 | 0.000 | 815/750 |
| flat/750/earth.bruiser/earth_ai_mix | seat1 | eliminated | 12.3 | 0.000 | 0.836 | 750/1600 |
| flat/750/earth_ai_mix/earth.bruiser | seat0 | eliminated | 12.5 | 0.838 | 0.000 | 1600/750 |
| flat/750/earth.guardian/earth.lancer | seat1 | eliminated | 14.2 | 0.000 | 0.755 | 760/750 |
| flat/750/earth.lancer/earth.guardian | seat0 | eliminated | 14.2 | 0.763 | 0.000 | 750/760 |
| flat/750/earth.guardian/earth.sentinel | seat1 | eliminated | 41.7 | 0.000 | 0.351 | 760/800 |
| flat/750/earth.sentinel/earth.guardian | seat0 | eliminated | 39.7 | 0.375 | 0.000 | 800/760 |
| flat/750/earth.guardian/earth.siege_beast | seat1 | eliminated | 37.1 | 0.000 | 0.572 | 760/760 |
| flat/750/earth.siege_beast/earth.guardian | seat0 | eliminated | 40.6 | 0.529 | 0.000 | 760/760 |
| flat/750/earth.guardian/skai.roc_rider | seat1 | eliminated | 38.9 | 0.000 | 1.000 | 760/800 |
| flat/750/skai.roc_rider/earth.guardian | seat0 | eliminated | 40.1 | 1.000 | 0.000 | 800/760 |
| flat/750/earth.guardian/skai.stormcaller | seat0 | eliminated | 19.1 | 0.507 | 0.000 | 760/760 |
| flat/750/skai.stormcaller/earth.guardian | seat1 | eliminated | 19.2 | 0.000 | 0.507 | 760/760 |
| flat/750/earth.guardian/skai.talon_archer | seat0 | eliminated | 49.4 | 0.119 | 0.000 | 760/800 |
| flat/750/skai.talon_archer/earth.guardian | seat1 | eliminated | 65.0 | 0.000 | 0.004 | 800/760 |
| flat/750/earth.guardian/skai.thunderhead | seat1 | eliminated | 16.7 | 0.000 | 1.000 | 760/795 |
| flat/750/skai.thunderhead/earth.guardian | seat0 | eliminated | 16.7 | 1.000 | 0.000 | 795/760 |
| flat/750/earth.guardian/skai.windrunner | seat0 | eliminated | 32.1 | 0.380 | 0.000 | 760/750 |
| flat/750/skai.windrunner/earth.guardian | seat1 | eliminated | 36.8 | 0.000 | 0.316 | 750/760 |
| flat/750/earth.guardian/water.grasper | seat1 | eliminated | 13.8 | 0.000 | 0.839 | 760/800 |
| flat/750/water.grasper/earth.guardian | seat0 | eliminated | 13.7 | 0.829 | 0.000 | 800/760 |
| flat/750/earth.guardian/water.ink_lobber | seat0 | eliminated | 35.6 | 0.000 | 0.000 | 760/760 |
| flat/750/water.ink_lobber/earth.guardian | seat0 | eliminated | 23.4 | 0.205 | 0.000 | 760/760 |
| flat/750/earth.guardian/water.leviathan | seat1 | eliminated | 13.4 | 0.000 | 0.789 | 760/760 |
| flat/750/water.leviathan/earth.guardian | seat0 | eliminated | 13.4 | 0.782 | 0.000 | 760/760 |
| flat/750/earth.guardian/water.reef_runner | seat0 | eliminated | 42.9 | 0.229 | 0.000 | 760/750 |
| flat/750/water.reef_runner/earth.guardian | seat1 | eliminated | 41.5 | 0.000 | 0.278 | 750/760 |
| flat/750/earth.guardian/water.shellback | seat1 | eliminated | 47.6 | 0.000 | 0.864 | 760/700 |
| flat/750/water.shellback/earth.guardian | seat0 | eliminated | 45.6 | 0.998 | 0.000 | 700/760 |
| flat/750/earth.guardian/water.spoutling | seat0 | eliminated | 42.2 | 0.019 | 0.000 | 760/750 |
| flat/750/water.spoutling/earth.guardian | seat1 | eliminated | 39.2 | 0.000 | 0.087 | 750/760 |
| flat/750/earth.guardian/water_ai_mix | seat1 | eliminated | 20.4 | 0.000 | 0.888 | 760/790 |
| flat/750/water_ai_mix/earth.guardian | seat0 | eliminated | 20.3 | 0.898 | 0.000 | 790/760 |
| flat/750/earth.guardian/skai_ai_mix | seat1 | eliminated | 70.1 | 0.000 | 0.245 | 760/815 |
| flat/750/skai_ai_mix/earth.guardian | seat0 | eliminated | 59.3 | 0.245 | 0.000 | 815/760 |
| flat/750/earth.guardian/earth_ai_mix | seat1 | eliminated | 11.3 | 0.000 | 0.953 | 760/1600 |
| flat/750/earth_ai_mix/earth.guardian | seat0 | eliminated | 11.2 | 0.951 | 0.000 | 1600/760 |
| flat/750/earth.lancer/earth.sentinel | seat1 | eliminated | 24.5 | 0.000 | 0.154 | 750/800 |
| flat/750/earth.sentinel/earth.lancer | seat0 | eliminated | 28.2 | 0.067 | 0.000 | 800/750 |
| flat/750/earth.lancer/earth.siege_beast | seat0 | eliminated | 14.1 | 0.355 | 0.000 | 750/760 |
| flat/750/earth.siege_beast/earth.lancer | seat1 | eliminated | 14.7 | 0.000 | 0.314 | 760/750 |
| flat/750/earth.lancer/skai.roc_rider | seat0 | eliminated | 18.0 | 0.252 | 0.000 | 750/800 |
| flat/750/skai.roc_rider/earth.lancer | seat1 | eliminated | 18.0 | 0.000 | 0.313 | 800/750 |
| flat/750/earth.lancer/skai.stormcaller | seat0 | eliminated | 8.3 | 0.318 | 0.000 | 750/760 |
| flat/750/skai.stormcaller/earth.lancer | seat1 | eliminated | 7.9 | 0.000 | 0.381 | 760/750 |
| flat/750/earth.lancer/skai.talon_archer | seat0 | eliminated | 27.6 | 0.040 | 0.000 | 750/800 |
| flat/750/skai.talon_archer/earth.lancer | seat1 | eliminated | 21.4 | 0.000 | 0.188 | 800/750 |
| flat/750/earth.lancer/skai.thunderhead | seat1 | eliminated | 11.9 | 0.000 | 0.363 | 750/795 |
| flat/750/skai.thunderhead/earth.lancer | seat0 | eliminated | 9.4 | 0.446 | 0.000 | 795/750 |
| flat/750/earth.lancer/skai.windrunner | seat0 | eliminated | 16.6 | 0.259 | 0.000 | 750/750 |
| flat/750/skai.windrunner/earth.lancer | seat1 | eliminated | 19.7 | 0.000 | 0.095 | 750/750 |
| flat/750/earth.lancer/water.grasper | seat0 | eliminated | 17.0 | 0.287 | 0.000 | 750/800 |
| flat/750/water.grasper/earth.lancer | seat1 | eliminated | 19.9 | 0.000 | 0.095 | 800/750 |
| flat/750/earth.lancer/water.ink_lobber | seat0 | eliminated | 10.4 | 0.318 | 0.000 | 750/760 |
| flat/750/water.ink_lobber/earth.lancer | seat1 | eliminated | 8.9 | 0.000 | 0.208 | 760/750 |
| flat/750/earth.lancer/water.leviathan | seat1 | eliminated | 5.2 | 0.000 | 0.639 | 750/760 |
| flat/750/water.leviathan/earth.lancer | seat0 | eliminated | 5.3 | 0.639 | 0.000 | 760/750 |
| flat/750/earth.lancer/water.reef_runner | seat1 | eliminated | 25.2 | 0.000 | 0.028 | 750/750 |
| flat/750/water.reef_runner/earth.lancer | seat0 | eliminated | 22.2 | 0.157 | 0.000 | 750/750 |
| flat/750/earth.lancer/water.shellback | seat1 | eliminated | 32.2 | 0.000 | 0.285 | 750/700 |
| flat/750/water.shellback/earth.lancer | seat0 | eliminated | 30.3 | 0.381 | 0.000 | 700/750 |
| flat/750/earth.lancer/water.spoutling | seat0 | eliminated | 12.3 | 0.607 | 0.000 | 750/750 |
| flat/750/water.spoutling/earth.lancer | seat1 | eliminated | 11.0 | 0.000 | 0.652 | 750/750 |
| flat/750/earth.lancer/water_ai_mix | seat0 | eliminated | 23.1 | 0.102 | 0.000 | 750/790 |
| flat/750/water_ai_mix/earth.lancer | seat1 | eliminated | 18.4 | 0.000 | 0.248 | 790/750 |
| flat/750/earth.lancer/skai_ai_mix | seat0 | eliminated | 16.6 | 0.247 | 0.000 | 750/815 |
| flat/750/skai_ai_mix/earth.lancer | seat1 | eliminated | 16.6 | 0.000 | 0.288 | 815/750 |
| flat/750/earth.lancer/earth_ai_mix | seat1 | eliminated | 13.2 | 0.000 | 0.699 | 750/1600 |
| flat/750/earth_ai_mix/earth.lancer | seat0 | eliminated | 12.8 | 0.675 | 0.000 | 1600/750 |
| flat/750/earth.sentinel/earth.siege_beast | seat1 | eliminated | 33.6 | 0.000 | 0.281 | 800/760 |
| flat/750/earth.siege_beast/earth.sentinel | seat0 | eliminated | 33.6 | 0.271 | 0.000 | 760/800 |
| flat/750/earth.sentinel/skai.roc_rider | seat0 | eliminated | 27.6 | 0.062 | 0.000 | 800/800 |
| flat/750/skai.roc_rider/earth.sentinel | seat0 | eliminated | 25.7 | 0.069 | 0.000 | 800/800 |
| flat/750/earth.sentinel/skai.stormcaller | seat0 | eliminated | 9.9 | 0.364 | 0.000 | 800/760 |
| flat/750/skai.stormcaller/earth.sentinel | seat1 | eliminated | 9.9 | 0.000 | 0.383 | 760/800 |
| flat/750/earth.sentinel/skai.talon_archer | seat0 | eliminated | 25.0 | 0.182 | 0.000 | 800/800 |
| flat/750/skai.talon_archer/earth.sentinel | seat1 | eliminated | 23.1 | 0.000 | 0.184 | 800/800 |
| flat/750/earth.sentinel/skai.thunderhead | seat1 | eliminated | 14.2 | 0.000 | 0.593 | 800/795 |
| flat/750/skai.thunderhead/earth.sentinel | seat0 | eliminated | 14.2 | 0.593 | 0.000 | 795/800 |
| flat/750/earth.sentinel/skai.windrunner | seat0 | eliminated | 15.4 | 0.396 | 0.000 | 800/750 |
| flat/750/skai.windrunner/earth.sentinel | seat1 | eliminated | 17.0 | 0.000 | 0.318 | 750/800 |
| flat/750/earth.sentinel/water.grasper | seat1 | eliminated | 15.7 | 0.000 | 0.543 | 800/800 |
| flat/750/water.grasper/earth.sentinel | seat0 | eliminated | 15.0 | 0.557 | 0.000 | 800/800 |
| flat/750/earth.sentinel/water.ink_lobber | seat0 | eliminated | 13.7 | 0.201 | 0.000 | 800/760 |
| flat/750/water.ink_lobber/earth.sentinel | seat1 | eliminated | 12.9 | 0.000 | 0.234 | 760/800 |
| flat/750/earth.sentinel/water.leviathan | seat1 | eliminated | 7.4 | 0.000 | 0.850 | 800/760 |
| flat/750/water.leviathan/earth.sentinel | seat0 | eliminated | 5.1 | 0.878 | 0.000 | 760/800 |
| flat/750/earth.sentinel/water.reef_runner | seat0 | eliminated | 17.0 | 0.408 | 0.000 | 800/750 |
| flat/750/water.reef_runner/earth.sentinel | seat1 | eliminated | 19.0 | 0.000 | 0.325 | 750/800 |
| flat/750/earth.sentinel/water.shellback | seat1 | eliminated | 26.8 | 0.000 | 0.966 | 800/700 |
| flat/750/water.shellback/earth.sentinel | seat0 | eliminated | 27.3 | 0.966 | 0.000 | 700/800 |
| flat/750/earth.sentinel/water.spoutling | seat0 | eliminated | 13.0 | 0.551 | 0.000 | 800/750 |
| flat/750/water.spoutling/earth.sentinel | seat1 | eliminated | 13.2 | 0.000 | 0.540 | 750/800 |
| flat/750/earth.sentinel/water_ai_mix | seat1 | eliminated | 15.6 | 0.000 | 0.708 | 800/790 |
| flat/750/water_ai_mix/earth.sentinel | seat0 | eliminated | 17.3 | 0.699 | 0.000 | 790/800 |
| flat/750/earth.sentinel/skai_ai_mix | seat0 | eliminated | 19.1 | 0.164 | 0.000 | 800/815 |
| flat/750/skai_ai_mix/earth.sentinel | seat1 | eliminated | 21.7 | 0.000 | 0.158 | 815/800 |
| flat/750/earth.sentinel/earth_ai_mix | seat1 | eliminated | 13.3 | 0.000 | 0.845 | 800/1600 |
| flat/750/earth_ai_mix/earth.sentinel | seat0 | eliminated | 13.4 | 0.848 | 0.000 | 1600/800 |
| flat/750/earth.siege_beast/skai.roc_rider | seat1 | eliminated | 33.5 | 0.000 | 1.000 | 760/800 |
| flat/750/skai.roc_rider/earth.siege_beast | seat0 | eliminated | 33.5 | 1.000 | 0.000 | 800/760 |
| flat/750/earth.siege_beast/skai.stormcaller | seat0 | eliminated | 12.0 | 0.655 | 0.000 | 760/760 |
| flat/750/skai.stormcaller/earth.siege_beast | seat1 | eliminated | 12.8 | 0.000 | 0.572 | 760/760 |
| flat/750/earth.siege_beast/skai.talon_archer | seat0 | eliminated | 26.4 | 0.357 | 0.000 | 760/800 |
| flat/750/skai.talon_archer/earth.siege_beast | seat1 | eliminated | 26.4 | 0.000 | 0.357 | 800/760 |
| flat/750/earth.siege_beast/skai.thunderhead | seat1 | eliminated | 18.3 | 0.000 | 1.000 | 760/795 |
| flat/750/skai.thunderhead/earth.siege_beast | seat0 | eliminated | 18.3 | 1.000 | 0.000 | 795/760 |
| flat/750/earth.siege_beast/skai.windrunner | seat0 | eliminated | 18.6 | 0.570 | 0.000 | 760/750 |
| flat/750/skai.windrunner/earth.siege_beast | seat1 | eliminated | 22.5 | 0.000 | 0.457 | 750/760 |
| flat/750/earth.siege_beast/water.grasper | seat0 | eliminated | 22.8 | 0.413 | 0.000 | 760/800 |
| flat/750/water.grasper/earth.siege_beast | seat1 | eliminated | 26.3 | 0.000 | 0.287 | 800/760 |
| flat/750/earth.siege_beast/water.ink_lobber | seat0 | eliminated | 16.7 | 0.500 | 0.000 | 760/760 |
| flat/750/water.ink_lobber/earth.siege_beast | seat1 | eliminated | 13.1 | 0.000 | 0.530 | 760/760 |
| flat/750/earth.siege_beast/water.leviathan | seat1 | eliminated | 13.5 | 0.000 | 0.508 | 760/760 |
| flat/750/water.leviathan/earth.siege_beast | seat0 | eliminated | 13.5 | 0.508 | 0.000 | 760/760 |
| flat/750/earth.siege_beast/water.reef_runner | seat0 | eliminated | 18.6 | 0.596 | 0.000 | 760/750 |
| flat/750/water.reef_runner/earth.siege_beast | seat1 | eliminated | 18.6 | 0.000 | 0.572 | 750/760 |
| flat/750/earth.siege_beast/water.shellback | seat1 | eliminated | 41.6 | 0.000 | 1.000 | 760/700 |
| flat/750/water.shellback/earth.siege_beast | seat0 | eliminated | 42.0 | 1.000 | 0.000 | 700/760 |
| flat/750/earth.siege_beast/water.spoutling | seat0 | eliminated | 22.9 | 0.347 | 0.000 | 760/750 |
| flat/750/water.spoutling/earth.siege_beast | seat1 | eliminated | 22.9 | 0.000 | 0.284 | 750/760 |
| flat/750/earth.siege_beast/water_ai_mix | seat1 | eliminated | 23.8 | 0.000 | 0.575 | 760/790 |
| flat/750/water_ai_mix/earth.siege_beast | seat0 | eliminated | 22.3 | 0.598 | 0.000 | 790/760 |
| flat/750/earth.siege_beast/skai_ai_mix | seat1 | eliminated | 67.5 | 0.000 | 0.245 | 760/815 |
| flat/750/skai_ai_mix/earth.siege_beast | seat0 | eliminated | 68.7 | 0.245 | 0.000 | 815/760 |
| flat/750/earth.siege_beast/earth_ai_mix | seat1 | eliminated | 13.3 | 0.000 | 0.741 | 760/1600 |
| flat/750/earth_ai_mix/earth.siege_beast | seat0 | eliminated | 13.0 | 0.686 | 0.000 | 1600/760 |
| flat/750/skai.roc_rider/skai.stormcaller | seat0 | eliminated | 13.9 | 1.000 | 0.000 | 800/760 |
| flat/750/skai.stormcaller/skai.roc_rider | seat1 | eliminated | 10.1 | 0.000 | 1.000 | 760/800 |
| flat/750/skai.roc_rider/skai.talon_archer | seat0 | eliminated | 24.5 | 0.093 | 0.000 | 800/800 |
| flat/750/skai.talon_archer/skai.roc_rider | seat1 | eliminated | 22.4 | 0.000 | 0.113 | 800/800 |
| flat/750/skai.roc_rider/skai.thunderhead | seat0 | eliminated | 18.1 | 1.000 | 0.000 | 800/795 |
| flat/750/skai.thunderhead/skai.roc_rider | seat1 | eliminated | 18.1 | 0.000 | 1.000 | 795/800 |
| flat/750/skai.roc_rider/skai.windrunner | seat1 | eliminated | 20.9 | 0.000 | 0.253 | 800/750 |
| flat/750/skai.windrunner/skai.roc_rider | seat0 | eliminated | 20.7 | 0.230 | 0.000 | 750/800 |
| flat/750/skai.roc_rider/water.grasper | seat0 | eliminated | 28.0 | 1.000 | 0.000 | 800/800 |
| flat/750/water.grasper/skai.roc_rider | seat1 | eliminated | 29.2 | 0.000 | 1.000 | 800/800 |
| flat/750/skai.roc_rider/water.ink_lobber | seat0 | eliminated | 12.7 | 1.000 | 0.000 | 800/760 |
| flat/750/water.ink_lobber/skai.roc_rider | seat1 | eliminated | 11.4 | 0.000 | 1.000 | 760/800 |
| flat/750/skai.roc_rider/water.leviathan | seat1 | eliminated | 7.0 | 0.000 | 0.793 | 800/760 |
| flat/750/water.leviathan/skai.roc_rider | seat0 | eliminated | 7.0 | 0.793 | 0.000 | 760/800 |
| flat/750/skai.roc_rider/water.reef_runner | seat0 | eliminated | 19.4 | 1.000 | 0.000 | 800/750 |
| flat/750/water.reef_runner/skai.roc_rider | seat1 | eliminated | 19.4 | 0.000 | 1.000 | 750/800 |
| flat/750/skai.roc_rider/water.shellback | stalemate | dome_absorbed | 36.6 | 1.000 | 0.928 | 800/700 |
| flat/750/water.shellback/skai.roc_rider | stalemate | dome_absorbed | 36.6 | 0.928 | 1.000 | 700/800 |
| flat/750/skai.roc_rider/water.spoutling | seat0 | eliminated | 19.7 | 0.203 | 0.000 | 800/750 |
| flat/750/water.spoutling/skai.roc_rider | seat1 | eliminated | 15.2 | 0.000 | 0.234 | 750/800 |
| flat/750/skai.roc_rider/water_ai_mix | seat1 | eliminated | 27.7 | 0.000 | 0.422 | 800/790 |
| flat/750/water_ai_mix/skai.roc_rider | seat0 | eliminated | 25.1 | 0.485 | 0.000 | 790/800 |
| flat/750/skai.roc_rider/skai_ai_mix | seat0 | eliminated | 25.4 | 0.242 | 0.000 | 800/815 |
| flat/750/skai_ai_mix/skai.roc_rider | seat1 | eliminated | 24.2 | 0.000 | 0.291 | 815/800 |
| flat/750/skai.roc_rider/earth_ai_mix | seat1 | eliminated | 40.9 | 0.000 | 0.618 | 800/1600 |
| flat/750/earth_ai_mix/skai.roc_rider | seat0 | eliminated | 57.9 | 0.486 | 0.000 | 1600/800 |
| flat/750/skai.stormcaller/skai.talon_archer | seat1 | eliminated | 8.1 | 0.000 | 0.384 | 760/800 |
| flat/750/skai.talon_archer/skai.stormcaller | seat0 | eliminated | 8.3 | 0.393 | 0.000 | 800/760 |
| flat/750/skai.stormcaller/skai.thunderhead | seat1 | eliminated | 6.7 | 0.000 | 1.000 | 760/795 |
| flat/750/skai.thunderhead/skai.stormcaller | seat0 | eliminated | 4.3 | 1.000 | 0.000 | 795/760 |
| flat/750/skai.stormcaller/skai.windrunner | seat1 | eliminated | 7.9 | 0.000 | 0.297 | 760/750 |
| flat/750/skai.windrunner/skai.stormcaller | seat0 | eliminated | 8.0 | 0.253 | 0.000 | 750/760 |
| flat/750/skai.stormcaller/water.grasper | seat1 | eliminated | 11.0 | 0.000 | 0.176 | 760/800 |
| flat/750/water.grasper/skai.stormcaller | seat0 | eliminated | 10.0 | 0.371 | 0.000 | 800/760 |
| flat/750/skai.stormcaller/water.ink_lobber | seat1 | eliminated | 8.4 | 0.000 | 0.174 | 760/760 |
| flat/750/water.ink_lobber/skai.stormcaller | seat0 | eliminated | 6.0 | 0.298 | 0.000 | 760/760 |
| flat/750/skai.stormcaller/water.leviathan | seat1 | eliminated | 4.4 | 0.000 | 0.831 | 760/760 |
| flat/750/water.leviathan/skai.stormcaller | seat0 | eliminated | 4.5 | 0.831 | 0.000 | 760/760 |
| flat/750/skai.stormcaller/water.reef_runner | seat1 | eliminated | 9.3 | 0.000 | 0.239 | 760/750 |
| flat/750/water.reef_runner/skai.stormcaller | seat0 | eliminated | 13.2 | 0.041 | 0.000 | 750/760 |
| flat/750/skai.stormcaller/water.shellback | seat1 | eliminated | 15.5 | 0.000 | 0.943 | 760/700 |
| flat/750/water.shellback/skai.stormcaller | seat0 | eliminated | 14.6 | 1.000 | 0.000 | 700/760 |
| flat/750/skai.stormcaller/water.spoutling | seat1 | eliminated | 10.0 | 0.000 | 0.294 | 760/750 |
| flat/750/water.spoutling/skai.stormcaller | seat0 | eliminated | 9.7 | 0.222 | 0.000 | 750/760 |
| flat/750/skai.stormcaller/water_ai_mix | seat1 | eliminated | 9.5 | 0.000 | 0.777 | 760/790 |
| flat/750/water_ai_mix/skai.stormcaller | seat0 | eliminated | 9.4 | 0.814 | 0.000 | 790/760 |
| flat/750/skai.stormcaller/skai_ai_mix | seat1 | eliminated | 10.1 | 0.000 | 0.599 | 760/815 |
| flat/750/skai_ai_mix/skai.stormcaller | seat0 | eliminated | 10.2 | 0.599 | 0.000 | 815/760 |
| flat/750/skai.stormcaller/earth_ai_mix | seat1 | eliminated | 8.9 | 0.000 | 0.752 | 760/1600 |
| flat/750/earth_ai_mix/skai.stormcaller | seat0 | eliminated | 8.9 | 0.713 | 0.000 | 1600/760 |
| flat/750/skai.talon_archer/skai.thunderhead | seat1 | eliminated | 11.7 | 0.000 | 0.614 | 800/795 |
| flat/750/skai.thunderhead/skai.talon_archer | seat0 | eliminated | 9.5 | 0.646 | 0.000 | 795/800 |
| flat/750/skai.talon_archer/skai.windrunner | seat0 | eliminated | 18.8 | 0.108 | 0.000 | 800/750 |
| flat/750/skai.windrunner/skai.talon_archer | seat1 | eliminated | 17.8 | 0.000 | 0.258 | 750/800 |
| flat/750/skai.talon_archer/water.grasper | seat1 | eliminated | 13.5 | 0.000 | 0.572 | 800/800 |
| flat/750/water.grasper/skai.talon_archer | seat0 | eliminated | 13.4 | 0.586 | 0.000 | 800/800 |
| flat/750/skai.talon_archer/water.ink_lobber | seat0 | eliminated | 11.4 | 0.237 | 0.000 | 800/760 |
| flat/750/water.ink_lobber/skai.talon_archer | seat1 | eliminated | 9.7 | 0.000 | 0.306 | 760/800 |
| flat/750/skai.talon_archer/water.leviathan | seat1 | eliminated | 4.9 | 0.000 | 0.847 | 800/760 |
| flat/750/water.leviathan/skai.talon_archer | seat0 | eliminated | 4.3 | 0.857 | 0.000 | 760/800 |
| flat/750/skai.talon_archer/water.reef_runner | seat0 | eliminated | 20.8 | 0.142 | 0.000 | 800/750 |
| flat/750/water.reef_runner/skai.talon_archer | seat1 | eliminated | 25.8 | 0.000 | 0.042 | 750/800 |
| flat/750/skai.talon_archer/water.shellback | seat1 | eliminated | 23.1 | 0.000 | 0.945 | 800/700 |
| flat/750/water.shellback/skai.talon_archer | seat0 | eliminated | 23.1 | 0.905 | 0.000 | 700/800 |
| flat/750/skai.talon_archer/water.spoutling | seat0 | eliminated | 13.4 | 0.472 | 0.000 | 800/750 |
| flat/750/water.spoutling/skai.talon_archer | seat1 | eliminated | 12.3 | 0.000 | 0.514 | 750/800 |
| flat/750/skai.talon_archer/water_ai_mix | seat1 | eliminated | 15.4 | 0.000 | 0.712 | 800/790 |
| flat/750/water_ai_mix/skai.talon_archer | seat0 | eliminated | 14.5 | 0.719 | 0.000 | 790/800 |
| flat/750/skai.talon_archer/skai_ai_mix | seat0 | eliminated | 23.9 | 0.047 | 0.000 | 800/815 |
| flat/750/skai_ai_mix/skai.talon_archer | seat1 | eliminated | 23.7 | 0.000 | 0.021 | 815/800 |
| flat/750/skai.talon_archer/earth_ai_mix | seat1 | eliminated | 12.2 | 0.000 | 0.850 | 800/1600 |
| flat/750/earth_ai_mix/skai.talon_archer | seat0 | eliminated | 11.9 | 0.857 | 0.000 | 1600/800 |
| flat/750/skai.thunderhead/skai.windrunner | seat0 | eliminated | 6.5 | 0.718 | 0.000 | 795/750 |
| flat/750/skai.windrunner/skai.thunderhead | seat1 | eliminated | 11.5 | 0.000 | 0.548 | 750/795 |
| flat/750/skai.thunderhead/water.grasper | seat0 | eliminated | 9.2 | 1.000 | 0.000 | 795/800 |
| flat/750/water.grasper/skai.thunderhead | seat1 | eliminated | 9.1 | 0.000 | 1.000 | 800/795 |
| flat/750/skai.thunderhead/water.ink_lobber | seat0 | eliminated | 6.9 | 1.000 | 0.000 | 795/760 |
| flat/750/water.ink_lobber/skai.thunderhead | seat1 | eliminated | 6.8 | 0.000 | 1.000 | 760/795 |
| flat/750/skai.thunderhead/water.leviathan | seat1 | eliminated | 7.0 | 0.000 | 0.554 | 795/760 |
| flat/750/water.leviathan/skai.thunderhead | seat0 | eliminated | 7.0 | 0.554 | 0.000 | 760/795 |
| flat/750/skai.thunderhead/water.reef_runner | seat0 | eliminated | 9.0 | 1.000 | 0.000 | 795/750 |
| flat/750/water.reef_runner/skai.thunderhead | seat1 | eliminated | 9.0 | 0.000 | 1.000 | 750/795 |
| flat/750/skai.thunderhead/water.shellback | seat0 | eliminated | 67.5 | 1.000 | 0.000 | 795/700 |
| flat/750/water.shellback/skai.thunderhead | seat1 | eliminated | 54.3 | 0.000 | 1.000 | 700/795 |
| flat/750/skai.thunderhead/water.spoutling | seat0 | eliminated | 6.6 | 0.702 | 0.000 | 795/750 |
| flat/750/water.spoutling/skai.thunderhead | seat1 | eliminated | 4.3 | 0.000 | 0.719 | 750/795 |
| flat/750/skai.thunderhead/water_ai_mix | seat0 | eliminated | 26.8 | 0.180 | 0.000 | 795/790 |
| flat/750/water_ai_mix/skai.thunderhead | seat1 | eliminated | 30.4 | 0.000 | 0.067 | 790/795 |
| flat/750/skai.thunderhead/skai_ai_mix | seat1 | eliminated | 51.7 | 0.000 | 0.245 | 795/815 |
| flat/750/skai_ai_mix/skai.thunderhead | seat0 | eliminated | 50.6 | 0.245 | 0.000 | 815/795 |
| flat/750/skai.thunderhead/earth_ai_mix | seat0 | eliminated | 26.7 | 0.388 | 0.000 | 795/1600 |
| flat/750/earth_ai_mix/skai.thunderhead | seat1 | eliminated | 34.4 | 0.000 | 0.289 | 1600/795 |
| flat/750/skai.windrunner/water.grasper | seat1 | eliminated | 10.0 | 0.000 | 0.662 | 750/800 |
| flat/750/water.grasper/skai.windrunner | seat0 | eliminated | 10.1 | 0.651 | 0.000 | 800/750 |
| flat/750/skai.windrunner/water.ink_lobber | seat0 | eliminated | 11.3 | 0.052 | 0.000 | 750/760 |
| flat/750/water.ink_lobber/skai.windrunner | seat1 | eliminated | 12.5 | 0.000 | 0.097 | 760/750 |
| flat/750/skai.windrunner/water.leviathan | seat1 | eliminated | 4.1 | 0.000 | 0.985 | 750/760 |
| flat/750/water.leviathan/skai.windrunner | seat0 | eliminated | 4.1 | 0.985 | 0.000 | 760/750 |
| flat/750/skai.windrunner/water.reef_runner | seat1 | eliminated | 14.2 | 0.000 | 0.244 | 750/750 |
| flat/750/water.reef_runner/skai.windrunner | seat0 | eliminated | 14.1 | 0.289 | 0.000 | 750/750 |
| flat/750/skai.windrunner/water.shellback | seat1 | eliminated | 18.7 | 0.000 | 0.846 | 750/700 |
| flat/750/water.shellback/skai.windrunner | seat0 | eliminated | 18.3 | 0.954 | 0.000 | 700/750 |
| flat/750/skai.windrunner/water.spoutling | seat0 | eliminated | 13.3 | 0.350 | 0.000 | 750/750 |
| flat/750/water.spoutling/skai.windrunner | seat1 | eliminated | 14.7 | 0.000 | 0.267 | 750/750 |
| flat/750/skai.windrunner/water_ai_mix | seat1 | eliminated | 12.7 | 0.000 | 0.754 | 750/790 |
| flat/750/water_ai_mix/skai.windrunner | seat0 | eliminated | 13.7 | 0.705 | 0.000 | 790/750 |
| flat/750/skai.windrunner/skai_ai_mix | seat1 | eliminated | 14.2 | 0.000 | 0.400 | 750/815 |
| flat/750/skai_ai_mix/skai.windrunner | seat0 | eliminated | 15.8 | 0.348 | 0.000 | 815/750 |
| flat/750/skai.windrunner/earth_ai_mix | seat1 | eliminated | 10.0 | 0.000 | 0.877 | 750/1600 |
| flat/750/earth_ai_mix/skai.windrunner | seat0 | eliminated | 10.4 | 0.867 | 0.000 | 1600/750 |
| flat/750/water.grasper/water.ink_lobber | seat1 | eliminated | 14.0 | 0.000 | 0.220 | 800/760 |
| flat/750/water.ink_lobber/water.grasper | seat0 | eliminated | 14.0 | 0.230 | 0.000 | 760/800 |
| flat/750/water.grasper/water.leviathan | seat1 | eliminated | 4.9 | 0.000 | 0.986 | 800/760 |
| flat/750/water.leviathan/water.grasper | seat0 | eliminated | 4.8 | 0.986 | 0.000 | 760/800 |
| flat/750/water.grasper/water.reef_runner | seat0 | eliminated | 11.9 | 0.591 | 0.000 | 800/750 |
| flat/750/water.reef_runner/water.grasper | seat1 | eliminated | 11.6 | 0.000 | 0.612 | 750/800 |
| flat/750/water.grasper/water.shellback | seat0 | eliminated | 17.3 | 0.653 | 0.000 | 800/700 |
| flat/750/water.shellback/water.grasper | seat1 | eliminated | 17.7 | 0.000 | 0.639 | 700/800 |
| flat/750/water.grasper/water.spoutling | seat0 | eliminated | 11.3 | 0.568 | 0.000 | 800/750 |
| flat/750/water.spoutling/water.grasper | seat1 | eliminated | 11.9 | 0.000 | 0.545 | 750/800 |
| flat/750/water.grasper/water_ai_mix | seat0 | eliminated | 18.9 | 0.220 | 0.000 | 800/790 |
| flat/750/water_ai_mix/water.grasper | seat1 | eliminated | 17.7 | 0.000 | 0.223 | 790/800 |
| flat/750/water.grasper/skai_ai_mix | seat1 | eliminated | 59.1 | 0.000 | 0.245 | 800/815 |
| flat/750/skai_ai_mix/water.grasper | seat0 | eliminated | 63.5 | 0.245 | 0.000 | 815/800 |
| flat/750/water.grasper/earth_ai_mix | seat1 | eliminated | 10.9 | 0.000 | 0.847 | 800/1600 |
| flat/750/earth_ai_mix/water.grasper | seat0 | eliminated | 10.5 | 0.849 | 0.000 | 1600/800 |
| flat/750/water.ink_lobber/water.leviathan | seat1 | eliminated | 5.6 | 0.000 | 0.775 | 760/760 |
| flat/750/water.leviathan/water.ink_lobber | seat0 | eliminated | 5.7 | 0.775 | 0.000 | 760/760 |
| flat/750/water.ink_lobber/water.reef_runner | seat1 | eliminated | 12.6 | 0.000 | 0.093 | 760/750 |
| flat/750/water.reef_runner/water.ink_lobber | seat1 | eliminated | 13.7 | 0.000 | 0.040 | 750/760 |
| flat/750/water.ink_lobber/water.shellback | seat1 | eliminated | 15.8 | 0.000 | 0.816 | 760/700 |
| flat/750/water.shellback/water.ink_lobber | seat0 | eliminated | 15.9 | 1.000 | 0.000 | 700/760 |
| flat/750/water.ink_lobber/water.spoutling | seat1 | eliminated | 17.0 | 0.000 | 0.092 | 760/750 |
| flat/750/water.spoutling/water.ink_lobber | seat1 | eliminated | 11.2 | 0.000 | 0.300 | 750/760 |
| flat/750/water.ink_lobber/water_ai_mix | seat1 | eliminated | 11.2 | 0.000 | 0.586 | 760/790 |
| flat/750/water_ai_mix/water.ink_lobber | seat0 | eliminated | 10.7 | 0.666 | 0.000 | 790/760 |
| flat/750/water.ink_lobber/skai_ai_mix | seat1 | eliminated | 12.6 | 0.000 | 0.474 | 760/815 |
| flat/750/skai_ai_mix/water.ink_lobber | seat0 | eliminated | 11.5 | 0.388 | 0.000 | 815/760 |
| flat/750/water.ink_lobber/earth_ai_mix | seat1 | eliminated | 9.6 | 0.000 | 0.666 | 760/1600 |
| flat/750/earth_ai_mix/water.ink_lobber | seat0 | eliminated | 9.6 | 0.649 | 0.000 | 1600/760 |
| flat/750/water.leviathan/water.reef_runner | seat0 | eliminated | 7.1 | 0.831 | 0.000 | 760/750 |
| flat/750/water.reef_runner/water.leviathan | seat1 | eliminated | 7.1 | 0.000 | 0.838 | 750/760 |
| flat/750/water.leviathan/water.shellback | seat1 | eliminated | 28.6 | 0.000 | 0.591 | 760/700 |
| flat/750/water.shellback/water.leviathan | seat0 | eliminated | 28.6 | 0.591 | 0.000 | 700/760 |
| flat/750/water.leviathan/water.spoutling | seat0 | eliminated | 4.3 | 0.875 | 0.000 | 760/750 |
| flat/750/water.spoutling/water.leviathan | seat1 | eliminated | 4.3 | 0.000 | 0.875 | 750/760 |
| flat/750/water.leviathan/water_ai_mix | seat0 | eliminated | 13.4 | 0.667 | 0.000 | 760/790 |
| flat/750/water_ai_mix/water.leviathan | seat1 | eliminated | 13.9 | 0.000 | 0.622 | 790/760 |
| flat/750/water.leviathan/skai_ai_mix | seat0 | eliminated | 7.0 | 0.872 | 0.000 | 760/815 |
| flat/750/skai_ai_mix/water.leviathan | seat1 | eliminated | 7.0 | 0.000 | 0.875 | 815/760 |
| flat/750/water.leviathan/earth_ai_mix | seat1 | eliminated | 13.0 | 0.000 | 0.158 | 760/1600 |
| flat/750/earth_ai_mix/water.leviathan | seat0 | eliminated | 12.0 | 0.198 | 0.000 | 1600/760 |
| flat/750/water.reef_runner/water.shellback | seat1 | eliminated | 21.3 | 0.000 | 0.847 | 750/700 |
| flat/750/water.shellback/water.reef_runner | seat0 | eliminated | 21.0 | 0.934 | 0.000 | 700/750 |
| flat/750/water.reef_runner/water.spoutling | seat0 | eliminated | 11.6 | 0.509 | 0.000 | 750/750 |
| flat/750/water.spoutling/water.reef_runner | seat1 | eliminated | 12.2 | 0.000 | 0.433 | 750/750 |
| flat/750/water.reef_runner/water_ai_mix | seat1 | eliminated | 13.4 | 0.000 | 0.754 | 750/790 |
| flat/750/water_ai_mix/water.reef_runner | seat0 | eliminated | 14.4 | 0.700 | 0.000 | 790/750 |
| flat/750/water.reef_runner/skai_ai_mix | seat1 | eliminated | 32.6 | 0.000 | 0.245 | 750/815 |
| flat/750/skai_ai_mix/water.reef_runner | seat0 | eliminated | 29.0 | 0.245 | 0.000 | 815/750 |
| flat/750/water.reef_runner/earth_ai_mix | seat1 | eliminated | 10.9 | 0.000 | 0.869 | 750/1600 |
| flat/750/earth_ai_mix/water.reef_runner | seat0 | eliminated | 11.0 | 0.865 | 0.000 | 1600/750 |
| flat/750/water.shellback/water.spoutling | seat0 | eliminated | 18.1 | 0.852 | 0.000 | 700/750 |
| flat/750/water.spoutling/water.shellback | seat1 | eliminated | 18.0 | 0.000 | 0.773 | 750/700 |
| flat/750/water.shellback/water_ai_mix | seat0 | eliminated | 60.4 | 0.156 | 0.000 | 700/790 |
| flat/750/water_ai_mix/water.shellback | seat1 | eliminated | 55.3 | 0.000 | 0.408 | 790/700 |
| flat/750/water.shellback/skai_ai_mix | stalemate | dome_absorbed | 47.4 | 0.867 | 0.245 | 700/815 |
| flat/750/skai_ai_mix/water.shellback | stalemate | dome_absorbed | 47.4 | 0.245 | 0.850 | 815/700 |
| flat/750/water.shellback/earth_ai_mix | seat1 | eliminated | 12.9 | 0.000 | 0.905 | 700/1600 |
| flat/750/earth_ai_mix/water.shellback | seat0 | eliminated | 12.5 | 0.918 | 0.000 | 1600/700 |
| flat/750/water.spoutling/water_ai_mix | seat1 | eliminated | 11.7 | 0.000 | 0.724 | 750/790 |
| flat/750/water_ai_mix/water.spoutling | seat0 | eliminated | 13.2 | 0.678 | 0.000 | 790/750 |
| flat/750/water.spoutling/skai_ai_mix | seat1 | eliminated | 14.0 | 0.000 | 0.383 | 750/815 |
| flat/750/skai_ai_mix/water.spoutling | seat0 | eliminated | 12.3 | 0.424 | 0.000 | 815/750 |
| flat/750/water.spoutling/earth_ai_mix | seat1 | eliminated | 9.8 | 0.000 | 0.849 | 750/1600 |
| flat/750/earth_ai_mix/water.spoutling | seat0 | eliminated | 10.1 | 0.850 | 0.000 | 1600/750 |
| flat/750/water_ai_mix/skai_ai_mix | seat0 | eliminated | 13.8 | 0.703 | 0.000 | 790/815 |
| flat/750/skai_ai_mix/water_ai_mix | seat1 | eliminated | 13.2 | 0.000 | 0.701 | 815/790 |
| flat/750/water_ai_mix/earth_ai_mix | seat1 | eliminated | 11.6 | 0.000 | 0.738 | 790/1600 |
| flat/750/earth_ai_mix/water_ai_mix | seat0 | eliminated | 11.9 | 0.748 | 0.000 | 1600/790 |
| flat/750/skai_ai_mix/earth_ai_mix | seat1 | eliminated | 10.9 | 0.000 | 0.763 | 815/1600 |
| flat/750/earth_ai_mix/skai_ai_mix | seat0 | eliminated | 11.4 | 0.793 | 0.000 | 1600/815 |
| flat/1200/earth.bruiser/earth.guardian | seat0 | eliminated | 15.1 | 0.895 | 0.000 | 1250/1140 |
| flat/1200/earth.guardian/earth.bruiser | seat1 | eliminated | 14.9 | 0.000 | 0.889 | 1140/1250 |
| flat/1200/earth.bruiser/earth.lancer | seat1 | eliminated | 17.1 | 0.000 | 0.656 | 1250/1250 |
| flat/1200/earth.lancer/earth.bruiser | seat0 | eliminated | 18.6 | 0.628 | 0.000 | 1250/1250 |
| flat/1200/earth.bruiser/earth.sentinel | seat0 | eliminated | 27.2 | 0.488 | 0.000 | 1250/1200 |
| flat/1200/earth.sentinel/earth.bruiser | seat1 | eliminated | 27.4 | 0.000 | 0.457 | 1200/1250 |
| flat/1200/earth.bruiser/earth.siege_beast | seat0 | eliminated | 26.7 | 0.202 | 0.000 | 1250/1140 |
| flat/1200/earth.siege_beast/earth.bruiser | seat0 | eliminated | 29.9 | 0.155 | 0.000 | 1140/1250 |
| flat/1200/earth.bruiser/skai.roc_rider | seat1 | eliminated | 37.6 | 0.000 | 1.000 | 1250/1200 |
| flat/1200/skai.roc_rider/earth.bruiser | seat0 | eliminated | 38.0 | 1.000 | 0.000 | 1200/1250 |
| flat/1200/earth.bruiser/skai.stormcaller | seat0 | eliminated | 15.8 | 0.265 | 0.000 | 1250/1140 |
| flat/1200/skai.stormcaller/earth.bruiser | seat1 | eliminated | 16.4 | 0.000 | 0.194 | 1140/1250 |
| flat/1200/earth.bruiser/skai.talon_archer | seat0 | eliminated | 23.6 | 0.517 | 0.000 | 1250/1200 |
| flat/1200/skai.talon_archer/earth.bruiser | seat1 | eliminated | 22.9 | 0.000 | 0.535 | 1200/1250 |
| flat/1200/earth.bruiser/skai.thunderhead | seat1 | eliminated | 11.7 | 0.000 | 1.000 | 1250/1325 |
| flat/1200/skai.thunderhead/earth.bruiser | seat0 | eliminated | 9.3 | 1.000 | 0.000 | 1325/1250 |
| flat/1200/earth.bruiser/skai.windrunner | seat0 | eliminated | 20.1 | 0.527 | 0.000 | 1250/1200 |
| flat/1200/skai.windrunner/earth.bruiser | seat1 | eliminated | 19.9 | 0.000 | 0.545 | 1200/1250 |
| flat/1200/earth.bruiser/water.grasper | seat0 | eliminated | 23.2 | 0.392 | 0.000 | 1250/1200 |
| flat/1200/water.grasper/earth.bruiser | seat1 | eliminated | 22.7 | 0.000 | 0.369 | 1200/1250 |
| flat/1200/earth.bruiser/water.ink_lobber | seat1 | eliminated | 20.3 | 0.000 | 0.168 | 1250/1140 |
| flat/1200/water.ink_lobber/earth.bruiser | seat0 | eliminated | 17.2 | 0.410 | 0.000 | 1140/1250 |
| flat/1200/earth.bruiser/water.leviathan | seat1 | eliminated | 7.9 | 0.000 | 0.887 | 1250/1140 |
| flat/1200/water.leviathan/earth.bruiser | seat0 | eliminated | 7.6 | 0.912 | 0.000 | 1140/1250 |
| flat/1200/earth.bruiser/water.reef_runner | seat0 | eliminated | 23.9 | 0.466 | 0.000 | 1250/1200 |
| flat/1200/water.reef_runner/earth.bruiser | seat1 | eliminated | 24.4 | 0.000 | 0.471 | 1200/1250 |
| flat/1200/earth.bruiser/water.shellback | seat0 | eliminated | 21.7 | 0.690 | 0.000 | 1250/1225 |
| flat/1200/water.shellback/earth.bruiser | seat1 | eliminated | 22.2 | 0.000 | 0.663 | 1225/1250 |
| flat/1200/earth.bruiser/water.spoutling | seat0 | eliminated | 23.1 | 0.343 | 0.000 | 1250/1250 |
| flat/1200/water.spoutling/earth.bruiser | seat1 | eliminated | 22.5 | 0.000 | 0.347 | 1250/1250 |
| flat/1200/earth.bruiser/water_ai_mix | seat1 | eliminated | 23.2 | 0.000 | 0.475 | 1250/1580 |
| flat/1200/water_ai_mix/earth.bruiser | seat0 | eliminated | 20.4 | 0.505 | 0.000 | 1580/1250 |
| flat/1200/earth.bruiser/skai_ai_mix | seat1 | eliminated | 154.0 | 0.000 | 0.245 | 1250/815 |
| flat/1200/skai_ai_mix/earth.bruiser | seat0 | eliminated | 165.7 | 0.245 | 0.000 | 815/1250 |
| flat/1200/earth.bruiser/earth_ai_mix | seat1 | eliminated | 20.7 | 0.000 | 0.578 | 1250/1600 |
| flat/1200/earth_ai_mix/earth.bruiser | seat0 | eliminated | 20.5 | 0.581 | 0.000 | 1600/1250 |
| flat/1200/earth.guardian/earth.lancer | seat1 | eliminated | 12.7 | 0.000 | 0.806 | 1140/1250 |
| flat/1200/earth.lancer/earth.guardian | seat0 | eliminated | 12.7 | 0.827 | 0.000 | 1250/1140 |
| flat/1200/earth.guardian/earth.sentinel | seat1 | eliminated | 41.6 | 0.000 | 0.331 | 1140/1200 |
| flat/1200/earth.sentinel/earth.guardian | seat0 | eliminated | 47.7 | 0.221 | 0.000 | 1200/1140 |
| flat/1200/earth.guardian/earth.siege_beast | seat1 | eliminated | 47.5 | 0.000 | 0.468 | 1140/1140 |
| flat/1200/earth.siege_beast/earth.guardian | seat0 | eliminated | 50.6 | 0.505 | 0.000 | 1140/1140 |
| flat/1200/earth.guardian/skai.roc_rider | seat1 | eliminated | 38.9 | 0.000 | 1.000 | 1140/1200 |
| flat/1200/skai.roc_rider/earth.guardian | seat0 | eliminated | 36.5 | 1.000 | 0.000 | 1200/1140 |
| flat/1200/earth.guardian/skai.stormcaller | seat0 | eliminated | 19.9 | 0.566 | 0.000 | 1140/1140 |
| flat/1200/skai.stormcaller/earth.guardian | seat1 | eliminated | 19.8 | 0.000 | 0.599 | 1140/1140 |
| flat/1200/earth.guardian/skai.talon_archer | seat0 | eliminated | 56.7 | 0.169 | 0.000 | 1140/1200 |
| flat/1200/skai.talon_archer/earth.guardian | seat1 | eliminated | 43.0 | 0.000 | 0.276 | 1200/1140 |
| flat/1200/earth.guardian/skai.thunderhead | seat1 | eliminated | 14.0 | 0.000 | 1.000 | 1140/1325 |
| flat/1200/skai.thunderhead/earth.guardian | seat0 | eliminated | 14.2 | 1.000 | 0.000 | 1325/1140 |
| flat/1200/earth.guardian/skai.windrunner | seat1 | eliminated | 41.1 | 0.000 | 0.194 | 1140/1200 |
| flat/1200/skai.windrunner/earth.guardian | seat1 | eliminated | 37.9 | 0.000 | 0.245 | 1200/1140 |
| flat/1200/earth.guardian/water.grasper | seat1 | eliminated | 14.3 | 0.000 | 0.835 | 1140/1200 |
| flat/1200/water.grasper/earth.guardian | seat0 | eliminated | 14.3 | 0.835 | 0.000 | 1200/1140 |
| flat/1200/earth.guardian/water.ink_lobber | seat0 | eliminated | 25.9 | 0.207 | 0.000 | 1140/1140 |
| flat/1200/water.ink_lobber/earth.guardian | seat0 | eliminated | 23.2 | 0.283 | 0.000 | 1140/1140 |
| flat/1200/earth.guardian/water.leviathan | seat1 | eliminated | 13.2 | 0.000 | 0.827 | 1140/1140 |
| flat/1200/water.leviathan/earth.guardian | seat0 | eliminated | 13.2 | 0.822 | 0.000 | 1140/1140 |
| flat/1200/earth.guardian/water.reef_runner | seat1 | eliminated | 39.9 | 0.000 | 0.216 | 1140/1200 |
| flat/1200/water.reef_runner/earth.guardian | seat0 | eliminated | 35.0 | 0.312 | 0.000 | 1200/1140 |
| flat/1200/earth.guardian/water.shellback | seat1 | eliminated | 40.3 | 0.000 | 1.000 | 1140/1225 |
| flat/1200/water.shellback/earth.guardian | seat0 | eliminated | 39.8 | 1.000 | 0.000 | 1225/1140 |
| flat/1200/earth.guardian/water.spoutling | seat1 | eliminated | 23.5 | 0.000 | 0.453 | 1140/1250 |
| flat/1200/water.spoutling/earth.guardian | seat0 | eliminated | 23.3 | 0.467 | 0.000 | 1250/1140 |
| flat/1200/earth.guardian/water_ai_mix | seat1 | eliminated | 17.1 | 0.000 | 0.943 | 1140/1580 |
| flat/1200/water_ai_mix/earth.guardian | seat0 | eliminated | 15.4 | 0.961 | 0.000 | 1580/1140 |
| flat/1200/earth.guardian/skai_ai_mix | stalemate | dome_absorbed | 47.2 | 0.916 | 0.245 | 1140/815 |
| flat/1200/skai_ai_mix/earth.guardian | stalemate | dome_absorbed | 47.3 | 0.245 | 0.918 | 815/1140 |
| flat/1200/earth.guardian/earth_ai_mix | seat1 | eliminated | 14.0 | 0.000 | 0.920 | 1140/1600 |
| flat/1200/earth_ai_mix/earth.guardian | seat0 | eliminated | 13.9 | 0.918 | 0.000 | 1600/1140 |
| flat/1200/earth.lancer/earth.sentinel | seat0 | eliminated | 29.1 | 0.161 | 0.000 | 1250/1200 |
| flat/1200/earth.sentinel/earth.lancer | seat1 | eliminated | 24.6 | 0.000 | 0.198 | 1200/1250 |
| flat/1200/earth.lancer/earth.siege_beast | seat0 | eliminated | 14.8 | 0.403 | 0.000 | 1250/1140 |
| flat/1200/earth.siege_beast/earth.lancer | seat1 | eliminated | 15.4 | 0.000 | 0.393 | 1140/1250 |
| flat/1200/earth.lancer/skai.roc_rider | seat0 | eliminated | 13.5 | 0.502 | 0.000 | 1250/1200 |
| flat/1200/skai.roc_rider/earth.lancer | seat1 | eliminated | 13.6 | 0.000 | 0.462 | 1200/1250 |
| flat/1200/earth.lancer/skai.stormcaller | seat0 | eliminated | 8.4 | 0.460 | 0.000 | 1250/1140 |
| flat/1200/skai.stormcaller/earth.lancer | seat1 | eliminated | 7.4 | 0.000 | 0.483 | 1140/1250 |
| flat/1200/earth.lancer/skai.talon_archer | seat0 | eliminated | 18.6 | 0.361 | 0.000 | 1250/1200 |
| flat/1200/skai.talon_archer/earth.lancer | seat1 | eliminated | 20.0 | 0.000 | 0.291 | 1200/1250 |
| flat/1200/earth.lancer/skai.thunderhead | seat1 | eliminated | 10.0 | 0.000 | 0.468 | 1250/1325 |
| flat/1200/skai.thunderhead/earth.lancer | seat0 | eliminated | 9.7 | 0.468 | 0.000 | 1325/1250 |
| flat/1200/earth.lancer/skai.windrunner | seat0 | eliminated | 15.1 | 0.364 | 0.000 | 1250/1200 |
| flat/1200/skai.windrunner/earth.lancer | seat1 | eliminated | 15.2 | 0.000 | 0.407 | 1200/1250 |
| flat/1200/earth.lancer/water.grasper | seat0 | eliminated | 17.0 | 0.368 | 0.000 | 1250/1200 |
| flat/1200/water.grasper/earth.lancer | seat1 | eliminated | 24.3 | 0.000 | 0.104 | 1200/1250 |
| flat/1200/earth.lancer/water.ink_lobber | seat0 | eliminated | 10.3 | 0.270 | 0.000 | 1250/1140 |
| flat/1200/water.ink_lobber/earth.lancer | seat1 | eliminated | 11.0 | 0.000 | 0.212 | 1140/1250 |
| flat/1200/earth.lancer/water.leviathan | seat1 | eliminated | 5.8 | 0.000 | 0.667 | 1250/1140 |
| flat/1200/water.leviathan/earth.lancer | seat0 | eliminated | 7.7 | 0.623 | 0.000 | 1140/1250 |
| flat/1200/earth.lancer/water.reef_runner | seat1 | eliminated | 26.9 | 0.000 | 0.068 | 1250/1200 |
| flat/1200/water.reef_runner/earth.lancer | seat1 | eliminated | 27.1 | 0.000 | 0.097 | 1200/1250 |
| flat/1200/earth.lancer/water.shellback | seat1 | eliminated | 26.0 | 0.000 | 0.646 | 1250/1225 |
| flat/1200/water.shellback/earth.lancer | seat0 | eliminated | 24.8 | 0.631 | 0.000 | 1225/1250 |
| flat/1200/earth.lancer/water.spoutling | seat0 | eliminated | 17.0 | 0.394 | 0.000 | 1250/1250 |
| flat/1200/water.spoutling/earth.lancer | seat1 | eliminated | 15.5 | 0.000 | 0.485 | 1250/1250 |
| flat/1200/earth.lancer/water_ai_mix | seat1 | eliminated | 16.6 | 0.000 | 0.546 | 1250/1580 |
| flat/1200/water_ai_mix/earth.lancer | seat0 | eliminated | 15.8 | 0.567 | 0.000 | 1580/1250 |
| flat/1200/earth.lancer/skai_ai_mix | seat0 | eliminated | 9.1 | 0.714 | 0.000 | 1250/815 |
| flat/1200/skai_ai_mix/earth.lancer | seat1 | eliminated | 9.1 | 0.000 | 0.717 | 815/1250 |
| flat/1200/earth.lancer/earth_ai_mix | seat1 | eliminated | 32.7 | 0.000 | 0.102 | 1250/1600 |
| flat/1200/earth_ai_mix/earth.lancer | seat0 | eliminated | 30.5 | 0.121 | 0.000 | 1600/1250 |
| flat/1200/earth.sentinel/earth.siege_beast | seat1 | eliminated | 33.0 | 0.000 | 0.402 | 1200/1140 |
| flat/1200/earth.siege_beast/earth.sentinel | seat0 | eliminated | 29.9 | 0.412 | 0.000 | 1140/1200 |
| flat/1200/earth.sentinel/skai.roc_rider | seat0 | eliminated | 22.4 | 0.314 | 0.000 | 1200/1200 |
| flat/1200/skai.roc_rider/earth.sentinel | seat1 | eliminated | 22.5 | 0.000 | 0.313 | 1200/1200 |
| flat/1200/earth.sentinel/skai.stormcaller | seat0 | eliminated | 11.4 | 0.360 | 0.000 | 1200/1140 |
| flat/1200/skai.stormcaller/earth.sentinel | seat1 | eliminated | 10.0 | 0.000 | 0.468 | 1140/1200 |
| flat/1200/earth.sentinel/skai.talon_archer | seat0 | eliminated | 25.8 | 0.141 | 0.000 | 1200/1200 |
| flat/1200/skai.talon_archer/earth.sentinel | seat1 | eliminated | 25.0 | 0.000 | 0.172 | 1200/1200 |
| flat/1200/earth.sentinel/skai.thunderhead | seat1 | eliminated | 9.6 | 0.000 | 0.655 | 1200/1325 |
| flat/1200/skai.thunderhead/earth.sentinel | seat0 | eliminated | 9.8 | 0.674 | 0.000 | 1325/1200 |
| flat/1200/earth.sentinel/skai.windrunner | seat0 | eliminated | 20.0 | 0.203 | 0.000 | 1200/1200 |
| flat/1200/skai.windrunner/earth.sentinel | seat1 | eliminated | 21.3 | 0.000 | 0.162 | 1200/1200 |
| flat/1200/earth.sentinel/water.grasper | seat1 | eliminated | 15.3 | 0.000 | 0.571 | 1200/1200 |
| flat/1200/water.grasper/earth.sentinel | seat0 | eliminated | 15.0 | 0.595 | 0.000 | 1200/1200 |
| flat/1200/earth.sentinel/water.ink_lobber | seat0 | eliminated | 13.6 | 0.217 | 0.000 | 1200/1140 |
| flat/1200/water.ink_lobber/earth.sentinel | seat1 | eliminated | 13.7 | 0.000 | 0.268 | 1140/1200 |
| flat/1200/earth.sentinel/water.leviathan | seat1 | eliminated | 7.2 | 0.000 | 0.912 | 1200/1140 |
| flat/1200/water.leviathan/earth.sentinel | seat0 | eliminated | 7.3 | 0.900 | 0.000 | 1140/1200 |
| flat/1200/earth.sentinel/water.reef_runner | seat0 | eliminated | 26.4 | 0.108 | 0.000 | 1200/1200 |
| flat/1200/water.reef_runner/earth.sentinel | seat1 | eliminated | 23.1 | 0.000 | 0.138 | 1200/1200 |
| flat/1200/earth.sentinel/water.shellback | seat1 | eliminated | 24.6 | 0.000 | 0.930 | 1200/1225 |
| flat/1200/water.shellback/earth.sentinel | seat0 | eliminated | 24.1 | 1.000 | 0.000 | 1225/1200 |
| flat/1200/earth.sentinel/water.spoutling | seat0 | eliminated | 17.6 | 0.392 | 0.000 | 1200/1250 |
| flat/1200/water.spoutling/earth.sentinel | seat1 | eliminated | 16.7 | 0.000 | 0.396 | 1250/1200 |
| flat/1200/earth.sentinel/water_ai_mix | seat1 | eliminated | 12.6 | 0.000 | 0.909 | 1200/1580 |
| flat/1200/water_ai_mix/earth.sentinel | seat0 | eliminated | 13.1 | 0.839 | 0.000 | 1580/1200 |
| flat/1200/earth.sentinel/skai_ai_mix | seat0 | eliminated | 10.8 | 0.607 | 0.000 | 1200/815 |
| flat/1200/skai_ai_mix/earth.sentinel | seat1 | eliminated | 11.3 | 0.000 | 0.611 | 815/1200 |
| flat/1200/earth.sentinel/earth_ai_mix | seat1 | eliminated | 18.8 | 0.000 | 0.709 | 1200/1600 |
| flat/1200/earth_ai_mix/earth.sentinel | seat0 | eliminated | 19.2 | 0.703 | 0.000 | 1600/1200 |
| flat/1200/earth.siege_beast/skai.roc_rider | seat1 | eliminated | 34.0 | 0.000 | 1.000 | 1140/1200 |
| flat/1200/skai.roc_rider/earth.siege_beast | seat0 | eliminated | 34.0 | 1.000 | 0.000 | 1200/1140 |
| flat/1200/earth.siege_beast/skai.stormcaller | seat0 | eliminated | 12.6 | 0.667 | 0.000 | 1140/1140 |
| flat/1200/skai.stormcaller/earth.siege_beast | seat1 | eliminated | 12.1 | 0.000 | 0.673 | 1140/1140 |
| flat/1200/earth.siege_beast/skai.talon_archer | seat0 | eliminated | 26.3 | 0.440 | 0.000 | 1140/1200 |
| flat/1200/skai.talon_archer/earth.siege_beast | seat1 | eliminated | 29.8 | 0.000 | 0.346 | 1200/1140 |
| flat/1200/earth.siege_beast/skai.thunderhead | seat1 | eliminated | 11.7 | 0.000 | 1.000 | 1140/1325 |
| flat/1200/skai.thunderhead/earth.siege_beast | seat0 | eliminated | 11.7 | 1.000 | 0.000 | 1325/1140 |
| flat/1200/earth.siege_beast/skai.windrunner | seat0 | eliminated | 25.7 | 0.347 | 0.000 | 1140/1200 |
| flat/1200/skai.windrunner/earth.siege_beast | seat1 | eliminated | 22.6 | 0.000 | 0.457 | 1200/1140 |
| flat/1200/earth.siege_beast/water.grasper | seat0 | eliminated | 22.5 | 0.485 | 0.000 | 1140/1200 |
| flat/1200/water.grasper/earth.siege_beast | seat1 | eliminated | 22.7 | 0.000 | 0.415 | 1200/1140 |
| flat/1200/earth.siege_beast/water.ink_lobber | seat0 | eliminated | 16.0 | 0.491 | 0.000 | 1140/1140 |
| flat/1200/water.ink_lobber/earth.siege_beast | seat1 | eliminated | 12.9 | 0.000 | 0.607 | 1140/1140 |
| flat/1200/earth.siege_beast/water.leviathan | seat1 | eliminated | 10.8 | 0.000 | 0.672 | 1140/1140 |
| flat/1200/water.leviathan/earth.siege_beast | seat0 | eliminated | 10.8 | 0.672 | 0.000 | 1140/1140 |
| flat/1200/earth.siege_beast/water.reef_runner | seat0 | eliminated | 25.7 | 0.449 | 0.000 | 1140/1200 |
| flat/1200/water.reef_runner/earth.siege_beast | seat1 | eliminated | 22.6 | 0.000 | 0.470 | 1200/1140 |
| flat/1200/earth.siege_beast/water.shellback | seat1 | eliminated | 37.5 | 0.000 | 1.000 | 1140/1225 |
| flat/1200/water.shellback/earth.siege_beast | seat0 | eliminated | 37.5 | 1.000 | 0.000 | 1225/1140 |
| flat/1200/earth.siege_beast/water.spoutling | seat0 | eliminated | 29.8 | 0.156 | 0.000 | 1140/1250 |
| flat/1200/water.spoutling/earth.siege_beast | seat1 | eliminated | 22.5 | 0.000 | 0.359 | 1250/1140 |
| flat/1200/earth.siege_beast/water_ai_mix | seat1 | eliminated | 16.9 | 0.000 | 0.823 | 1140/1580 |
| flat/1200/water_ai_mix/earth.siege_beast | seat0 | eliminated | 16.9 | 0.837 | 0.000 | 1580/1140 |
| flat/1200/earth.siege_beast/skai_ai_mix | seat1 | eliminated | 145.9 | 0.000 | 0.245 | 1140/815 |
| flat/1200/skai_ai_mix/earth.siege_beast | seat0 | eliminated | 142.9 | 0.245 | 0.000 | 815/1140 |
| flat/1200/earth.siege_beast/earth_ai_mix | seat1 | eliminated | 18.1 | 0.000 | 0.520 | 1140/1600 |
| flat/1200/earth_ai_mix/earth.siege_beast | seat0 | eliminated | 18.1 | 0.582 | 0.000 | 1600/1140 |
| flat/1200/skai.roc_rider/skai.stormcaller | seat0 | eliminated | 11.3 | 1.000 | 0.000 | 1200/1140 |
| flat/1200/skai.stormcaller/skai.roc_rider | seat1 | eliminated | 11.3 | 0.000 | 1.000 | 1140/1200 |
| flat/1200/skai.roc_rider/skai.talon_archer | seat1 | eliminated | 20.8 | 0.000 | 0.404 | 1200/1200 |
| flat/1200/skai.talon_archer/skai.roc_rider | seat0 | eliminated | 20.7 | 0.292 | 0.000 | 1200/1200 |
| flat/1200/skai.roc_rider/skai.thunderhead | seat0 | eliminated | 19.3 | 1.000 | 0.000 | 1200/1325 |
| flat/1200/skai.thunderhead/skai.roc_rider | seat1 | eliminated | 19.3 | 0.000 | 1.000 | 1325/1200 |
| flat/1200/skai.roc_rider/skai.windrunner | seat1 | eliminated | 18.5 | 0.000 | 0.350 | 1200/1200 |
| flat/1200/skai.windrunner/skai.roc_rider | seat0 | eliminated | 18.9 | 0.298 | 0.000 | 1200/1200 |
| flat/1200/skai.roc_rider/water.grasper | seat0 | eliminated | 29.2 | 1.000 | 0.000 | 1200/1200 |
| flat/1200/water.grasper/skai.roc_rider | seat1 | eliminated | 29.1 | 0.000 | 1.000 | 1200/1200 |
| flat/1200/skai.roc_rider/water.ink_lobber | seat0 | eliminated | 15.0 | 1.000 | 0.000 | 1200/1140 |
| flat/1200/water.ink_lobber/skai.roc_rider | seat1 | eliminated | 17.2 | 0.000 | 1.000 | 1140/1200 |
| flat/1200/skai.roc_rider/water.leviathan | seat1 | eliminated | 4.4 | 0.000 | 0.886 | 1200/1140 |
| flat/1200/water.leviathan/skai.roc_rider | seat0 | eliminated | 4.4 | 0.886 | 0.000 | 1140/1200 |
| flat/1200/skai.roc_rider/water.reef_runner | seat0 | eliminated | 19.4 | 1.000 | 0.000 | 1200/1200 |
| flat/1200/water.reef_runner/skai.roc_rider | seat1 | eliminated | 18.2 | 0.000 | 1.000 | 1200/1200 |
| flat/1200/skai.roc_rider/water.shellback | stalemate | dome_absorbed | 36.6 | 1.000 | 0.959 | 1200/1225 |
| flat/1200/water.shellback/skai.roc_rider | stalemate | dome_absorbed | 36.6 | 0.952 | 1.000 | 1225/1200 |
| flat/1200/skai.roc_rider/water.spoutling | seat1 | eliminated | 15.4 | 0.000 | 0.322 | 1200/1250 |
| flat/1200/water.spoutling/skai.roc_rider | seat0 | eliminated | 14.1 | 0.438 | 0.000 | 1250/1200 |
| flat/1200/skai.roc_rider/water_ai_mix | seat1 | eliminated | 18.2 | 0.000 | 0.878 | 1200/1580 |
| flat/1200/water_ai_mix/skai.roc_rider | seat0 | eliminated | 17.0 | 0.736 | 0.000 | 1580/1200 |
| flat/1200/skai.roc_rider/skai_ai_mix | seat0 | eliminated | 13.4 | 0.714 | 0.000 | 1200/815 |
| flat/1200/skai_ai_mix/skai.roc_rider | seat1 | eliminated | 12.2 | 0.000 | 0.736 | 815/1200 |
| flat/1200/skai.roc_rider/earth_ai_mix | seat1 | eliminated | 76.8 | 0.000 | 0.058 | 1200/1600 |
| flat/1200/earth_ai_mix/skai.roc_rider | seat1 | eliminated | 65.1 | 0.000 | 0.369 | 1600/1200 |
| flat/1200/skai.stormcaller/skai.talon_archer | seat1 | eliminated | 9.5 | 0.000 | 0.333 | 1140/1200 |
| flat/1200/skai.talon_archer/skai.stormcaller | seat0 | eliminated | 9.5 | 0.360 | 0.000 | 1200/1140 |
| flat/1200/skai.stormcaller/skai.thunderhead | seat1 | eliminated | 4.5 | 0.000 | 1.000 | 1140/1325 |
| flat/1200/skai.thunderhead/skai.stormcaller | seat0 | eliminated | 6.7 | 1.000 | 0.000 | 1325/1140 |
| flat/1200/skai.stormcaller/skai.windrunner | seat1 | eliminated | 8.5 | 0.000 | 0.273 | 1140/1200 |
| flat/1200/skai.windrunner/skai.stormcaller | seat0 | eliminated | 8.5 | 0.320 | 0.000 | 1200/1140 |
| flat/1200/skai.stormcaller/water.grasper | seat1 | eliminated | 11.1 | 0.000 | 0.212 | 1140/1200 |
| flat/1200/water.grasper/skai.stormcaller | seat0 | eliminated | 10.8 | 0.281 | 0.000 | 1200/1140 |
| flat/1200/skai.stormcaller/water.ink_lobber | seat1 | eliminated | 9.4 | 0.000 | 0.247 | 1140/1140 |
| flat/1200/water.ink_lobber/skai.stormcaller | seat0 | eliminated | 9.3 | 0.316 | 0.000 | 1140/1140 |
| flat/1200/skai.stormcaller/water.leviathan | seat1 | eliminated | 2.3 | 0.000 | 0.972 | 1140/1140 |
| flat/1200/water.leviathan/skai.stormcaller | seat0 | eliminated | 4.3 | 0.944 | 0.000 | 1140/1140 |
| flat/1200/skai.stormcaller/water.reef_runner | seat1 | eliminated | 8.7 | 0.000 | 0.263 | 1140/1200 |
| flat/1200/water.reef_runner/skai.stormcaller | seat0 | eliminated | 9.3 | 0.284 | 0.000 | 1200/1140 |
| flat/1200/skai.stormcaller/water.shellback | seat1 | eliminated | 13.8 | 0.000 | 1.000 | 1140/1225 |
| flat/1200/water.shellback/skai.stormcaller | seat0 | eliminated | 14.1 | 1.000 | 0.000 | 1225/1140 |
| flat/1200/skai.stormcaller/water.spoutling | seat1 | eliminated | 10.6 | 0.000 | 0.190 | 1140/1250 |
| flat/1200/water.spoutling/skai.stormcaller | seat0 | eliminated | 10.3 | 0.224 | 0.000 | 1250/1140 |
| flat/1200/skai.stormcaller/water_ai_mix | seat1 | eliminated | 8.5 | 0.000 | 0.795 | 1140/1580 |
| flat/1200/water_ai_mix/skai.stormcaller | seat0 | eliminated | 8.7 | 0.736 | 0.000 | 1580/1140 |
| flat/1200/skai.stormcaller/skai_ai_mix | seat1 | eliminated | 29.4 | 0.000 | 0.245 | 1140/815 |
| flat/1200/skai_ai_mix/skai.stormcaller | seat0 | eliminated | 34.7 | 0.245 | 0.000 | 815/1140 |
| flat/1200/skai.stormcaller/earth_ai_mix | seat1 | eliminated | 11.1 | 0.000 | 0.514 | 1140/1600 |
| flat/1200/earth_ai_mix/skai.stormcaller | seat0 | eliminated | 11.6 | 0.558 | 0.000 | 1600/1140 |
| flat/1200/skai.talon_archer/skai.thunderhead | seat1 | eliminated | 9.6 | 0.000 | 0.629 | 1200/1325 |
| flat/1200/skai.thunderhead/skai.talon_archer | seat0 | eliminated | 7.4 | 0.698 | 0.000 | 1325/1200 |
| flat/1200/skai.talon_archer/skai.windrunner | seat1 | eliminated | 19.4 | 0.000 | 0.208 | 1200/1200 |
| flat/1200/skai.windrunner/skai.talon_archer | seat0 | eliminated | 17.0 | 0.292 | 0.000 | 1200/1200 |
| flat/1200/skai.talon_archer/water.grasper | seat1 | eliminated | 14.4 | 0.000 | 0.576 | 1200/1200 |
| flat/1200/water.grasper/skai.talon_archer | seat0 | eliminated | 14.9 | 0.553 | 0.000 | 1200/1200 |
| flat/1200/skai.talon_archer/water.ink_lobber | seat0 | eliminated | 12.2 | 0.121 | 0.000 | 1200/1140 |
| flat/1200/water.ink_lobber/skai.talon_archer | seat1 | eliminated | 13.2 | 0.000 | 0.146 | 1140/1200 |
| flat/1200/skai.talon_archer/water.leviathan | seat1 | eliminated | 4.3 | 0.000 | 0.959 | 1200/1140 |
| flat/1200/water.leviathan/skai.talon_archer | seat0 | eliminated | 4.3 | 0.959 | 0.000 | 1140/1200 |
| flat/1200/skai.talon_archer/water.reef_runner | seat1 | eliminated | 18.1 | 0.000 | 0.337 | 1200/1200 |
| flat/1200/water.reef_runner/skai.talon_archer | seat0 | eliminated | 18.7 | 0.292 | 0.000 | 1200/1200 |
| flat/1200/skai.talon_archer/water.shellback | seat1 | eliminated | 21.8 | 0.000 | 0.945 | 1200/1225 |
| flat/1200/water.shellback/skai.talon_archer | seat0 | eliminated | 21.0 | 0.984 | 0.000 | 1225/1200 |
| flat/1200/skai.talon_archer/water.spoutling | seat0 | eliminated | 16.1 | 0.370 | 0.000 | 1200/1250 |
| flat/1200/water.spoutling/skai.talon_archer | seat1 | eliminated | 17.2 | 0.000 | 0.333 | 1250/1200 |
| flat/1200/skai.talon_archer/water_ai_mix | seat1 | eliminated | 11.4 | 0.000 | 0.888 | 1200/1580 |
| flat/1200/water_ai_mix/skai.talon_archer | seat0 | eliminated | 12.7 | 0.821 | 0.000 | 1580/1200 |
| flat/1200/skai.talon_archer/skai_ai_mix | seat0 | eliminated | 10.0 | 0.609 | 0.000 | 1200/815 |
| flat/1200/skai_ai_mix/skai.talon_archer | seat1 | eliminated | 10.0 | 0.000 | 0.557 | 815/1200 |
| flat/1200/skai.talon_archer/earth_ai_mix | seat1 | eliminated | 16.5 | 0.000 | 0.728 | 1200/1600 |
| flat/1200/earth_ai_mix/skai.talon_archer | seat0 | eliminated | 16.8 | 0.719 | 0.000 | 1600/1200 |
| flat/1200/skai.thunderhead/skai.windrunner | seat0 | eliminated | 8.9 | 0.737 | 0.000 | 1325/1200 |
| flat/1200/skai.windrunner/skai.thunderhead | seat1 | eliminated | 6.4 | 0.000 | 0.799 | 1200/1325 |
| flat/1200/skai.thunderhead/water.grasper | seat0 | eliminated | 6.7 | 1.000 | 0.000 | 1325/1200 |
| flat/1200/water.grasper/skai.thunderhead | seat1 | eliminated | 6.6 | 0.000 | 1.000 | 1200/1325 |
| flat/1200/skai.thunderhead/water.ink_lobber | seat0 | eliminated | 4.3 | 1.000 | 0.000 | 1325/1140 |
| flat/1200/water.ink_lobber/skai.thunderhead | seat1 | eliminated | 6.7 | 0.000 | 1.000 | 1140/1325 |
| flat/1200/skai.thunderhead/water.leviathan | seat1 | eliminated | 7.1 | 0.000 | 0.336 | 1325/1140 |
| flat/1200/water.leviathan/skai.thunderhead | seat0 | eliminated | 7.1 | 0.336 | 0.000 | 1140/1325 |
| flat/1200/skai.thunderhead/water.reef_runner | seat0 | eliminated | 6.4 | 1.000 | 0.000 | 1325/1200 |
| flat/1200/water.reef_runner/skai.thunderhead | seat1 | eliminated | 6.4 | 0.000 | 1.000 | 1200/1325 |
| flat/1200/skai.thunderhead/water.shellback | seat0 | eliminated | 39.2 | 1.000 | 0.000 | 1325/1225 |
| flat/1200/water.shellback/skai.thunderhead | seat1 | eliminated | 34.3 | 0.000 | 1.000 | 1225/1325 |
| flat/1200/skai.thunderhead/water.spoutling | seat0 | eliminated | 6.9 | 0.684 | 0.000 | 1325/1250 |
| flat/1200/water.spoutling/skai.thunderhead | seat1 | eliminated | 9.1 | 0.000 | 0.600 | 1250/1325 |
| flat/1200/skai.thunderhead/water_ai_mix | seat1 | eliminated | 23.4 | 0.000 | 0.227 | 1325/1580 |
| flat/1200/water_ai_mix/skai.thunderhead | seat0 | eliminated | 26.6 | 0.036 | 0.000 | 1580/1325 |
| flat/1200/skai.thunderhead/skai_ai_mix | seat1 | eliminated | 105.7 | 0.000 | 0.245 | 1325/815 |
| flat/1200/skai_ai_mix/skai.thunderhead | seat0 | eliminated | 105.7 | 0.245 | 0.000 | 815/1325 |
| flat/1200/skai.thunderhead/earth_ai_mix | seat0 | eliminated | 14.2 | 0.800 | 0.000 | 1325/1600 |
| flat/1200/earth_ai_mix/skai.thunderhead | seat1 | eliminated | 14.4 | 0.000 | 0.800 | 1600/1325 |
| flat/1200/skai.windrunner/water.grasper | seat1 | eliminated | 11.7 | 0.000 | 0.616 | 1200/1200 |
| flat/1200/water.grasper/skai.windrunner | seat0 | eliminated | 12.0 | 0.575 | 0.000 | 1200/1200 |
| flat/1200/skai.windrunner/water.ink_lobber | seat0 | eliminated | 13.9 | 0.061 | 0.000 | 1200/1140 |
| flat/1200/water.ink_lobber/skai.windrunner | seat1 | eliminated | 14.0 | 0.000 | 0.019 | 1140/1200 |
| flat/1200/skai.windrunner/water.leviathan | seat1 | eliminated | 4.0 | 0.000 | 0.979 | 1200/1140 |
| flat/1200/water.leviathan/skai.windrunner | seat0 | eliminated | 4.0 | 0.980 | 0.000 | 1140/1200 |
| flat/1200/skai.windrunner/water.reef_runner | seat1 | eliminated | 16.4 | 0.000 | 0.255 | 1200/1200 |
| flat/1200/water.reef_runner/skai.windrunner | seat0 | eliminated | 15.7 | 0.250 | 0.000 | 1200/1200 |
| flat/1200/skai.windrunner/water.shellback | seat1 | eliminated | 18.6 | 0.000 | 0.921 | 1200/1225 |
| flat/1200/water.shellback/skai.windrunner | seat0 | eliminated | 18.2 | 0.994 | 0.000 | 1225/1200 |
| flat/1200/skai.windrunner/water.spoutling | seat0 | eliminated | 14.2 | 0.333 | 0.000 | 1200/1250 |
| flat/1200/water.spoutling/skai.windrunner | seat1 | eliminated | 14.4 | 0.000 | 0.344 | 1250/1200 |
| flat/1200/skai.windrunner/water_ai_mix | seat1 | eliminated | 10.3 | 0.000 | 0.918 | 1200/1580 |
| flat/1200/water_ai_mix/skai.windrunner | seat0 | eliminated | 9.9 | 0.871 | 0.000 | 1580/1200 |
| flat/1200/skai.windrunner/skai_ai_mix | seat0 | eliminated | 8.7 | 0.642 | 0.000 | 1200/815 |
| flat/1200/skai_ai_mix/skai.windrunner | seat1 | eliminated | 9.3 | 0.000 | 0.523 | 815/1200 |
| flat/1200/skai.windrunner/earth_ai_mix | seat1 | eliminated | 14.4 | 0.000 | 0.737 | 1200/1600 |
| flat/1200/earth_ai_mix/skai.windrunner | seat0 | eliminated | 14.7 | 0.730 | 0.000 | 1600/1200 |
| flat/1200/water.grasper/water.ink_lobber | seat0 | eliminated | 19.6 | 0.002 | 0.000 | 1200/1140 |
| flat/1200/water.ink_lobber/water.grasper | seat0 | eliminated | 14.2 | 0.320 | 0.000 | 1140/1200 |
| flat/1200/water.grasper/water.leviathan | seat1 | eliminated | 4.4 | 0.000 | 1.000 | 1200/1140 |
| flat/1200/water.leviathan/water.grasper | seat0 | eliminated | 4.6 | 1.000 | 0.000 | 1140/1200 |
| flat/1200/water.grasper/water.reef_runner | seat0 | eliminated | 13.4 | 0.544 | 0.000 | 1200/1200 |
| flat/1200/water.reef_runner/water.grasper | seat1 | eliminated | 13.4 | 0.000 | 0.546 | 1200/1200 |
| flat/1200/water.grasper/water.shellback | seat0 | eliminated | 21.7 | 0.564 | 0.000 | 1200/1225 |
| flat/1200/water.shellback/water.grasper | seat1 | eliminated | 21.5 | 0.000 | 0.568 | 1225/1200 |
| flat/1200/water.grasper/water.spoutling | seat0 | eliminated | 13.3 | 0.424 | 0.000 | 1200/1250 |
| flat/1200/water.spoutling/water.grasper | seat1 | eliminated | 13.8 | 0.000 | 0.447 | 1250/1200 |
| flat/1200/water.grasper/water_ai_mix | seat1 | eliminated | 14.6 | 0.000 | 0.622 | 1200/1580 |
| flat/1200/water_ai_mix/water.grasper | seat0 | eliminated | 14.3 | 0.627 | 0.000 | 1580/1200 |
| flat/1200/water.grasper/skai_ai_mix | seat1 | eliminated | 128.1 | 0.000 | 0.245 | 1200/815 |
| flat/1200/skai_ai_mix/water.grasper | seat0 | eliminated | 126.1 | 0.245 | 0.000 | 815/1200 |
| flat/1200/water.grasper/earth_ai_mix | seat1 | eliminated | 15.3 | 0.000 | 0.682 | 1200/1600 |
| flat/1200/earth_ai_mix/water.grasper | seat0 | eliminated | 15.5 | 0.670 | 0.000 | 1600/1200 |
| flat/1200/water.ink_lobber/water.leviathan | seat1 | eliminated | 4.4 | 0.000 | 0.813 | 1140/1140 |
| flat/1200/water.leviathan/water.ink_lobber | seat0 | eliminated | 4.6 | 0.813 | 0.000 | 1140/1140 |
| flat/1200/water.ink_lobber/water.reef_runner | seat1 | eliminated | 16.1 | 0.000 | 0.034 | 1140/1200 |
| flat/1200/water.reef_runner/water.ink_lobber | seat1 | eliminated | 16.9 | 0.000 | 0.083 | 1200/1140 |
| flat/1200/water.ink_lobber/water.shellback | seat1 | eliminated | 15.1 | 0.000 | 0.977 | 1140/1225 |
| flat/1200/water.shellback/water.ink_lobber | seat0 | eliminated | 15.3 | 1.000 | 0.000 | 1225/1140 |
| flat/1200/water.ink_lobber/water.spoutling | seat0 | eliminated | 14.3 | 0.033 | 0.000 | 1140/1250 |
| flat/1200/water.spoutling/water.ink_lobber | seat1 | eliminated | 14.1 | 0.000 | 0.233 | 1250/1140 |
| flat/1200/water.ink_lobber/water_ai_mix | seat1 | eliminated | 8.9 | 0.000 | 0.749 | 1140/1580 |
| flat/1200/water_ai_mix/water.ink_lobber | seat0 | eliminated | 10.2 | 0.663 | 0.000 | 1580/1140 |
| flat/1200/water.ink_lobber/skai_ai_mix | seat1 | eliminated | 41.9 | 0.000 | 0.245 | 1140/815 |
| flat/1200/skai_ai_mix/water.ink_lobber | seat0 | eliminated | 39.5 | 0.245 | 0.000 | 815/1140 |
| flat/1200/water.ink_lobber/earth_ai_mix | seat1 | eliminated | 13.5 | 0.000 | 0.408 | 1140/1600 |
| flat/1200/earth_ai_mix/water.ink_lobber | seat0 | eliminated | 14.3 | 0.360 | 0.000 | 1600/1140 |
| flat/1200/water.leviathan/water.reef_runner | seat0 | eliminated | 4.6 | 0.953 | 0.000 | 1140/1200 |
| flat/1200/water.reef_runner/water.leviathan | seat1 | eliminated | 4.6 | 0.000 | 0.962 | 1200/1140 |
| flat/1200/water.leviathan/water.shellback | seat1 | eliminated | 26.9 | 0.000 | 0.481 | 1140/1225 |
| flat/1200/water.shellback/water.leviathan | seat0 | eliminated | 25.7 | 0.844 | 0.000 | 1225/1140 |
| flat/1200/water.leviathan/water.spoutling | seat0 | eliminated | 4.2 | 0.969 | 0.000 | 1140/1250 |
| flat/1200/water.spoutling/water.leviathan | seat1 | eliminated | 4.2 | 0.000 | 0.990 | 1250/1140 |
| flat/1200/water.leviathan/water_ai_mix | seat0 | eliminated | 22.9 | 0.221 | 0.000 | 1140/1580 |
| flat/1200/water_ai_mix/water.leviathan | seat1 | eliminated | 19.4 | 0.000 | 0.387 | 1580/1140 |
| flat/1200/water.leviathan/skai_ai_mix | seat0 | eliminated | 4.2 | 0.958 | 0.000 | 1140/815 |
| flat/1200/skai_ai_mix/water.leviathan | seat1 | eliminated | 4.2 | 0.000 | 0.958 | 815/1140 |
| flat/1200/water.leviathan/earth_ai_mix | seat0 | eliminated | 10.9 | 0.669 | 0.000 | 1140/1600 |
| flat/1200/earth_ai_mix/water.leviathan | seat1 | eliminated | 13.8 | 0.000 | 0.585 | 1600/1140 |
| flat/1200/water.reef_runner/water.shellback | seat1 | eliminated | 20.8 | 0.000 | 0.869 | 1200/1225 |
| flat/1200/water.shellback/water.reef_runner | seat0 | eliminated | 20.7 | 0.977 | 0.000 | 1225/1200 |
| flat/1200/water.reef_runner/water.spoutling | seat0 | eliminated | 13.6 | 0.409 | 0.000 | 1200/1250 |
| flat/1200/water.spoutling/water.reef_runner | seat1 | eliminated | 13.8 | 0.000 | 0.428 | 1250/1200 |
| flat/1200/water.reef_runner/water_ai_mix | seat1 | eliminated | 10.1 | 0.000 | 0.916 | 1200/1580 |
| flat/1200/water_ai_mix/water.reef_runner | seat0 | eliminated | 10.7 | 0.845 | 0.000 | 1580/1200 |
| flat/1200/water.reef_runner/skai_ai_mix | seat1 | eliminated | 79.1 | 0.000 | 0.245 | 1200/815 |
| flat/1200/skai_ai_mix/water.reef_runner | seat0 | eliminated | 84.2 | 0.245 | 0.000 | 815/1200 |
| flat/1200/water.reef_runner/earth_ai_mix | seat1 | eliminated | 16.2 | 0.000 | 0.706 | 1200/1600 |
| flat/1200/earth_ai_mix/water.reef_runner | seat0 | eliminated | 16.0 | 0.711 | 0.000 | 1600/1200 |
| flat/1200/water.shellback/water.spoutling | seat0 | eliminated | 18.0 | 0.948 | 0.000 | 1225/1250 |
| flat/1200/water.spoutling/water.shellback | seat1 | eliminated | 18.6 | 0.000 | 0.883 | 1250/1225 |
| flat/1200/water.shellback/water_ai_mix | seat1 | eliminated | 29.8 | 0.000 | 0.783 | 1225/1580 |
| flat/1200/water_ai_mix/water.shellback | seat0 | eliminated | 33.2 | 0.718 | 0.000 | 1580/1225 |
| flat/1200/water.shellback/skai_ai_mix | stalemate | dome_absorbed | 42.5 | 0.962 | 0.245 | 1225/815 |
| flat/1200/skai_ai_mix/water.shellback | stalemate | dome_absorbed | 42.5 | 0.245 | 0.960 | 815/1225 |
| flat/1200/water.shellback/earth_ai_mix | seat1 | eliminated | 19.7 | 0.000 | 0.772 | 1225/1600 |
| flat/1200/earth_ai_mix/water.shellback | seat0 | eliminated | 20.3 | 0.759 | 0.000 | 1600/1225 |
| flat/1200/water.spoutling/water_ai_mix | seat1 | eliminated | 9.9 | 0.000 | 0.833 | 1250/1580 |
| flat/1200/water_ai_mix/water.spoutling | seat0 | eliminated | 11.3 | 0.758 | 0.000 | 1580/1250 |
| flat/1200/water.spoutling/skai_ai_mix | seat0 | eliminated | 9.8 | 0.518 | 0.000 | 1250/815 |
| flat/1200/skai_ai_mix/water.spoutling | seat1 | eliminated | 9.7 | 0.000 | 0.572 | 815/1250 |
| flat/1200/water.spoutling/earth_ai_mix | seat1 | eliminated | 15.2 | 0.000 | 0.647 | 1250/1600 |
| flat/1200/earth_ai_mix/water.spoutling | seat0 | eliminated | 15.5 | 0.638 | 0.000 | 1600/1250 |
| flat/1200/water_ai_mix/skai_ai_mix | seat0 | eliminated | 8.7 | 0.882 | 0.000 | 1580/815 |
| flat/1200/skai_ai_mix/water_ai_mix | seat1 | eliminated | 7.9 | 0.000 | 0.930 | 815/1580 |
| flat/1200/water_ai_mix/earth_ai_mix | seat0 | eliminated | 36.1 | 0.136 | 0.000 | 1580/1600 |
| flat/1200/earth_ai_mix/water_ai_mix | seat1 | eliminated | 32.1 | 0.000 | 0.256 | 1600/1580 |
| flat/1200/skai_ai_mix/earth_ai_mix | seat1 | eliminated | 10.9 | 0.000 | 0.763 | 815/1600 |
| flat/1200/earth_ai_mix/skai_ai_mix | seat0 | eliminated | 11.4 | 0.793 | 0.000 | 1600/815 |
| flat/1500/earth.bruiser/earth.guardian | seat0 | eliminated | 16.7 | 0.855 | 0.000 | 1500/1520 |
| flat/1500/earth.guardian/earth.bruiser | seat1 | eliminated | 16.9 | 0.000 | 0.861 | 1520/1500 |
| flat/1500/earth.bruiser/earth.lancer | seat1 | eliminated | 17.3 | 0.000 | 0.646 | 1500/1500 |
| flat/1500/earth.lancer/earth.bruiser | seat0 | eliminated | 16.9 | 0.670 | 0.000 | 1500/1500 |
| flat/1500/earth.bruiser/earth.sentinel | seat0 | eliminated | 31.4 | 0.380 | 0.000 | 1500/1500 |
| flat/1500/earth.sentinel/earth.bruiser | seat1 | eliminated | 30.2 | 0.000 | 0.406 | 1500/1500 |
| flat/1500/earth.bruiser/earth.siege_beast | seat1 | eliminated | 26.7 | 0.000 | 0.299 | 1500/1520 |
| flat/1500/earth.siege_beast/earth.bruiser | seat0 | eliminated | 30.2 | 0.198 | 0.000 | 1520/1500 |
| flat/1500/earth.bruiser/skai.roc_rider | seat1 | eliminated | 36.4 | 0.000 | 1.000 | 1500/1600 |
| flat/1500/skai.roc_rider/earth.bruiser | seat0 | eliminated | 34.0 | 1.000 | 0.000 | 1600/1500 |
| flat/1500/earth.bruiser/skai.stormcaller | seat0 | eliminated | 22.1 | 0.078 | 0.000 | 1500/1520 |
| flat/1500/skai.stormcaller/earth.bruiser | seat1 | eliminated | 20.4 | 0.000 | 0.040 | 1520/1500 |
| flat/1500/earth.bruiser/skai.talon_archer | seat0 | eliminated | 24.0 | 0.490 | 0.000 | 1500/1500 |
| flat/1500/skai.talon_archer/earth.bruiser | seat1 | eliminated | 24.8 | 0.000 | 0.468 | 1500/1500 |
| flat/1500/earth.bruiser/skai.thunderhead | seat1 | eliminated | 9.2 | 0.000 | 1.000 | 1500/1590 |
| flat/1500/skai.thunderhead/earth.bruiser | seat0 | eliminated | 11.7 | 1.000 | 0.000 | 1590/1500 |
| flat/1500/earth.bruiser/skai.windrunner | seat0 | eliminated | 21.8 | 0.494 | 0.000 | 1500/1500 |
| flat/1500/skai.windrunner/earth.bruiser | seat1 | eliminated | 21.9 | 0.000 | 0.495 | 1500/1500 |
| flat/1500/earth.bruiser/water.grasper | seat0 | eliminated | 25.1 | 0.328 | 0.000 | 1500/1500 |
| flat/1500/water.grasper/earth.bruiser | seat1 | eliminated | 26.3 | 0.000 | 0.303 | 1500/1500 |
| flat/1500/earth.bruiser/water.ink_lobber | seat1 | eliminated | 17.0 | 0.000 | 0.524 | 1500/1520 |
| flat/1500/water.ink_lobber/earth.bruiser | seat0 | eliminated | 16.9 | 0.501 | 0.000 | 1520/1500 |
| flat/1500/earth.bruiser/water.leviathan | seat1 | eliminated | 7.3 | 0.000 | 0.934 | 1500/1520 |
| flat/1500/water.leviathan/earth.bruiser | seat0 | eliminated | 7.6 | 0.925 | 0.000 | 1520/1500 |
| flat/1500/earth.bruiser/water.reef_runner | seat0 | eliminated | 26.1 | 0.443 | 0.000 | 1500/1500 |
| flat/1500/water.reef_runner/earth.bruiser | seat1 | eliminated | 25.9 | 0.000 | 0.441 | 1500/1500 |
| flat/1500/earth.bruiser/water.shellback | seat0 | eliminated | 24.5 | 0.632 | 0.000 | 1500/1575 |
| flat/1500/water.shellback/earth.bruiser | seat1 | eliminated | 24.3 | 0.000 | 0.641 | 1575/1500 |
| flat/1500/earth.bruiser/water.spoutling | seat0 | eliminated | 23.9 | 0.337 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/earth.bruiser | seat1 | eliminated | 21.5 | 0.000 | 0.390 | 1500/1500 |
| flat/1500/earth.bruiser/water_ai_mix | seat0 | eliminated | 33.8 | 0.058 | 0.000 | 1500/1580 |
| flat/1500/water_ai_mix/earth.bruiser | seat1 | eliminated | 29.3 | 0.000 | 0.023 | 1580/1500 |
| flat/1500/earth.bruiser/skai_ai_mix | seat1 | eliminated | 55.3 | 0.000 | 0.245 | 1500/1630 |
| flat/1500/skai_ai_mix/earth.bruiser | seat0 | eliminated | 62.7 | 0.245 | 0.000 | 1630/1500 |
| flat/1500/earth.bruiser/earth_ai_mix | seat1 | eliminated | 27.1 | 0.000 | 0.377 | 1500/1600 |
| flat/1500/earth_ai_mix/earth.bruiser | seat0 | eliminated | 27.7 | 0.375 | 0.000 | 1600/1500 |
| flat/1500/earth.guardian/earth.lancer | seat1 | eliminated | 14.4 | 0.000 | 0.768 | 1520/1500 |
| flat/1500/earth.lancer/earth.guardian | seat0 | eliminated | 15.5 | 0.771 | 0.000 | 1500/1520 |
| flat/1500/earth.guardian/earth.sentinel | seat0 | eliminated | 71.7 | 0.102 | 0.000 | 1520/1500 |
| flat/1500/earth.sentinel/earth.guardian | seat1 | eliminated | 65.0 | 0.000 | 0.111 | 1500/1520 |
| flat/1500/earth.guardian/earth.siege_beast | seat1 | eliminated | 50.4 | 0.000 | 0.434 | 1520/1520 |
| flat/1500/earth.siege_beast/earth.guardian | seat0 | eliminated | 53.9 | 0.436 | 0.000 | 1520/1520 |
| flat/1500/earth.guardian/skai.roc_rider | seat1 | eliminated | 38.8 | 0.000 | 1.000 | 1520/1600 |
| flat/1500/skai.roc_rider/earth.guardian | seat0 | eliminated | 35.7 | 1.000 | 0.000 | 1600/1520 |
| flat/1500/earth.guardian/skai.stormcaller | seat0 | eliminated | 20.6 | 0.541 | 0.000 | 1520/1520 |
| flat/1500/skai.stormcaller/earth.guardian | seat1 | eliminated | 20.5 | 0.000 | 0.408 | 1520/1520 |
| flat/1500/earth.guardian/skai.talon_archer | seat0 | eliminated | 41.4 | 0.501 | 0.000 | 1520/1500 |
| flat/1500/skai.talon_archer/earth.guardian | seat1 | eliminated | 41.4 | 0.000 | 0.491 | 1500/1520 |
| flat/1500/earth.guardian/skai.thunderhead | seat1 | eliminated | 14.0 | 0.000 | 1.000 | 1520/1590 |
| flat/1500/skai.thunderhead/earth.guardian | seat0 | eliminated | 16.6 | 1.000 | 0.000 | 1590/1520 |
| flat/1500/earth.guardian/skai.windrunner | seat0 | eliminated | 38.9 | 0.405 | 0.000 | 1520/1500 |
| flat/1500/skai.windrunner/earth.guardian | seat1 | eliminated | 38.0 | 0.000 | 0.400 | 1500/1520 |
| flat/1500/earth.guardian/water.grasper | seat1 | eliminated | 15.0 | 0.000 | 0.828 | 1520/1500 |
| flat/1500/water.grasper/earth.guardian | seat0 | eliminated | 15.0 | 0.824 | 0.000 | 1500/1520 |
| flat/1500/earth.guardian/water.ink_lobber | seat0 | eliminated | 39.7 | 0.029 | 0.000 | 1520/1520 |
| flat/1500/water.ink_lobber/earth.guardian | seat0 | eliminated | 23.3 | 0.322 | 0.000 | 1520/1520 |
| flat/1500/earth.guardian/water.leviathan | seat1 | eliminated | 13.1 | 0.000 | 0.814 | 1520/1520 |
| flat/1500/water.leviathan/earth.guardian | seat0 | eliminated | 11.4 | 0.831 | 0.000 | 1520/1520 |
| flat/1500/earth.guardian/water.reef_runner | seat0 | eliminated | 45.1 | 0.225 | 0.000 | 1520/1500 |
| flat/1500/water.reef_runner/earth.guardian | seat1 | eliminated | 44.1 | 0.000 | 0.225 | 1500/1520 |
| flat/1500/earth.guardian/water.shellback | seat1 | eliminated | 41.0 | 0.000 | 0.986 | 1520/1575 |
| flat/1500/water.shellback/earth.guardian | seat0 | eliminated | 43.3 | 1.000 | 0.000 | 1575/1520 |
| flat/1500/earth.guardian/water.spoutling | seat1 | eliminated | 43.8 | 0.000 | 0.094 | 1520/1500 |
| flat/1500/water.spoutling/earth.guardian | seat0 | eliminated | 33.5 | 0.256 | 0.000 | 1500/1520 |
| flat/1500/earth.guardian/water_ai_mix | seat1 | eliminated | 21.3 | 0.000 | 0.904 | 1520/1580 |
| flat/1500/water_ai_mix/earth.guardian | seat0 | eliminated | 20.5 | 0.913 | 0.000 | 1580/1520 |
| flat/1500/earth.guardian/skai_ai_mix | seat1 | eliminated | 81.3 | 0.000 | 0.245 | 1520/1630 |
| flat/1500/skai_ai_mix/earth.guardian | seat0 | eliminated | 76.1 | 0.245 | 0.000 | 1630/1520 |
| flat/1500/earth.guardian/earth_ai_mix | seat1 | eliminated | 17.7 | 0.000 | 0.860 | 1520/1600 |
| flat/1500/earth_ai_mix/earth.guardian | seat0 | eliminated | 17.5 | 0.861 | 0.000 | 1600/1520 |
| flat/1500/earth.lancer/earth.sentinel | seat0 | eliminated | 24.7 | 0.213 | 0.000 | 1500/1500 |
| flat/1500/earth.sentinel/earth.lancer | seat0 | eliminated | 31.7 | 0.050 | 0.000 | 1500/1500 |
| flat/1500/earth.lancer/earth.siege_beast | seat0 | eliminated | 14.5 | 0.447 | 0.000 | 1500/1520 |
| flat/1500/earth.siege_beast/earth.lancer | seat1 | eliminated | 16.4 | 0.000 | 0.381 | 1520/1500 |
| flat/1500/earth.lancer/skai.roc_rider | seat0 | eliminated | 18.1 | 0.322 | 0.000 | 1500/1600 |
| flat/1500/skai.roc_rider/earth.lancer | seat1 | eliminated | 16.6 | 0.000 | 0.355 | 1600/1500 |
| flat/1500/earth.lancer/skai.stormcaller | seat0 | eliminated | 11.3 | 0.270 | 0.000 | 1500/1520 |
| flat/1500/skai.stormcaller/earth.lancer | seat1 | eliminated | 10.1 | 0.000 | 0.267 | 1520/1500 |
| flat/1500/earth.lancer/skai.talon_archer | seat0 | eliminated | 21.5 | 0.257 | 0.000 | 1500/1500 |
| flat/1500/skai.talon_archer/earth.lancer | seat1 | eliminated | 20.5 | 0.000 | 0.249 | 1500/1500 |
| flat/1500/earth.lancer/skai.thunderhead | seat1 | eliminated | 9.8 | 0.000 | 0.542 | 1500/1590 |
| flat/1500/skai.thunderhead/earth.lancer | seat0 | eliminated | 12.0 | 0.446 | 0.000 | 1590/1500 |
| flat/1500/earth.lancer/skai.windrunner | seat0 | eliminated | 21.4 | 0.145 | 0.000 | 1500/1500 |
| flat/1500/skai.windrunner/earth.lancer | seat1 | eliminated | 18.3 | 0.000 | 0.251 | 1500/1500 |
| flat/1500/earth.lancer/water.grasper | seat0 | eliminated | 22.9 | 0.122 | 0.000 | 1500/1500 |
| flat/1500/water.grasper/earth.lancer | seat1 | eliminated | 22.7 | 0.000 | 0.176 | 1500/1500 |
| flat/1500/earth.lancer/water.ink_lobber | seat0 | eliminated | 14.2 | 0.100 | 0.000 | 1500/1520 |
| flat/1500/water.ink_lobber/earth.lancer | seat1 | eliminated | 14.8 | 0.000 | 0.070 | 1520/1500 |
| flat/1500/earth.lancer/water.leviathan | seat1 | eliminated | 4.9 | 0.000 | 0.750 | 1500/1520 |
| flat/1500/water.leviathan/earth.lancer | seat0 | eliminated | 4.5 | 0.750 | 0.000 | 1520/1500 |
| flat/1500/earth.lancer/water.reef_runner | seat1 | eliminated | 21.5 | 0.000 | 0.240 | 1500/1500 |
| flat/1500/water.reef_runner/earth.lancer | seat0 | eliminated | 21.3 | 0.228 | 0.000 | 1500/1500 |
| flat/1500/earth.lancer/water.shellback | seat1 | eliminated | 25.6 | 0.000 | 0.629 | 1500/1575 |
| flat/1500/water.shellback/earth.lancer | seat0 | eliminated | 24.6 | 0.725 | 0.000 | 1575/1500 |
| flat/1500/earth.lancer/water.spoutling | seat0 | eliminated | 15.5 | 0.517 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/earth.lancer | seat1 | eliminated | 14.0 | 0.000 | 0.553 | 1500/1500 |
| flat/1500/earth.lancer/water_ai_mix | seat0 | eliminated | 24.6 | 0.101 | 0.000 | 1500/1580 |
| flat/1500/water_ai_mix/earth.lancer | seat1 | eliminated | 25.9 | 0.000 | 0.070 | 1580/1500 |
| flat/1500/earth.lancer/skai_ai_mix | seat0 | eliminated | 19.6 | 0.236 | 0.000 | 1500/1630 |
| flat/1500/skai_ai_mix/earth.lancer | seat1 | eliminated | 16.7 | 0.000 | 0.238 | 1630/1500 |
| flat/1500/earth.lancer/earth_ai_mix | seat0 | eliminated | 21.4 | 0.468 | 0.000 | 1500/1600 |
| flat/1500/earth_ai_mix/earth.lancer | seat1 | eliminated | 22.3 | 0.000 | 0.441 | 1600/1500 |
| flat/1500/earth.sentinel/earth.siege_beast | seat1 | eliminated | 26.9 | 0.000 | 0.458 | 1500/1520 |
| flat/1500/earth.siege_beast/earth.sentinel | seat0 | eliminated | 26.2 | 0.487 | 0.000 | 1520/1500 |
| flat/1500/earth.sentinel/skai.roc_rider | seat1 | eliminated | 30.5 | 0.000 | 0.098 | 1500/1600 |
| flat/1500/skai.roc_rider/earth.sentinel | seat0 | eliminated | 29.6 | 0.137 | 0.000 | 1600/1500 |
| flat/1500/earth.sentinel/skai.stormcaller | seat0 | eliminated | 13.5 | 0.238 | 0.000 | 1500/1520 |
| flat/1500/skai.stormcaller/earth.sentinel | seat1 | eliminated | 13.0 | 0.000 | 0.244 | 1520/1500 |
| flat/1500/earth.sentinel/skai.talon_archer | seat0 | eliminated | 31.4 | 0.077 | 0.000 | 1500/1500 |
| flat/1500/skai.talon_archer/earth.sentinel | seat1 | eliminated | 32.0 | 0.000 | 0.071 | 1500/1500 |
| flat/1500/earth.sentinel/skai.thunderhead | seat1 | eliminated | 11.7 | 0.000 | 0.625 | 1500/1590 |
| flat/1500/skai.thunderhead/earth.sentinel | seat0 | eliminated | 9.2 | 0.702 | 0.000 | 1590/1500 |
| flat/1500/earth.sentinel/skai.windrunner | seat0 | eliminated | 22.5 | 0.166 | 0.000 | 1500/1500 |
| flat/1500/skai.windrunner/earth.sentinel | seat1 | eliminated | 22.1 | 0.000 | 0.192 | 1500/1500 |
| flat/1500/earth.sentinel/water.grasper | seat1 | eliminated | 15.9 | 0.000 | 0.547 | 1500/1500 |
| flat/1500/water.grasper/earth.sentinel | seat0 | eliminated | 15.8 | 0.565 | 0.000 | 1500/1500 |
| flat/1500/earth.sentinel/water.ink_lobber | seat1 | eliminated | 17.4 | 0.000 | 0.265 | 1500/1520 |
| flat/1500/water.ink_lobber/earth.sentinel | seat0 | eliminated | 20.4 | 0.110 | 0.000 | 1520/1500 |
| flat/1500/earth.sentinel/water.leviathan | seat1 | eliminated | 5.5 | 0.000 | 0.939 | 1500/1520 |
| flat/1500/water.leviathan/earth.sentinel | seat0 | eliminated | 5.5 | 0.948 | 0.000 | 1520/1500 |
| flat/1500/earth.sentinel/water.reef_runner | seat0 | eliminated | 24.4 | 0.170 | 0.000 | 1500/1500 |
| flat/1500/water.reef_runner/earth.sentinel | seat0 | eliminated | 28.3 | 0.061 | 0.000 | 1500/1500 |
| flat/1500/earth.sentinel/water.shellback | seat1 | eliminated | 23.7 | 0.000 | 0.948 | 1500/1575 |
| flat/1500/water.shellback/earth.sentinel | seat0 | eliminated | 23.8 | 0.997 | 0.000 | 1575/1500 |
| flat/1500/earth.sentinel/water.spoutling | seat0 | eliminated | 16.5 | 0.447 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/earth.sentinel | seat1 | eliminated | 15.0 | 0.000 | 0.462 | 1500/1500 |
| flat/1500/earth.sentinel/water_ai_mix | seat1 | eliminated | 15.7 | 0.000 | 0.776 | 1500/1580 |
| flat/1500/water_ai_mix/earth.sentinel | seat0 | eliminated | 16.6 | 0.755 | 0.000 | 1580/1500 |
| flat/1500/earth.sentinel/skai_ai_mix | seat1 | eliminated | 21.2 | 0.000 | 0.330 | 1500/1630 |
| flat/1500/skai_ai_mix/earth.sentinel | seat0 | eliminated | 20.4 | 0.323 | 0.000 | 1630/1500 |
| flat/1500/earth.sentinel/earth_ai_mix | seat1 | eliminated | 23.7 | 0.000 | 0.546 | 1500/1600 |
| flat/1500/earth_ai_mix/earth.sentinel | seat0 | eliminated | 24.2 | 0.555 | 0.000 | 1600/1500 |
| flat/1500/earth.siege_beast/skai.roc_rider | seat1 | eliminated | 32.8 | 0.000 | 1.000 | 1520/1600 |
| flat/1500/skai.roc_rider/earth.siege_beast | seat0 | eliminated | 32.8 | 1.000 | 0.000 | 1600/1520 |
| flat/1500/earth.siege_beast/skai.stormcaller | seat0 | eliminated | 15.5 | 0.629 | 0.000 | 1520/1520 |
| flat/1500/skai.stormcaller/earth.siege_beast | seat1 | eliminated | 14.4 | 0.000 | 0.613 | 1520/1520 |
| flat/1500/earth.siege_beast/skai.talon_archer | seat0 | eliminated | 22.4 | 0.559 | 0.000 | 1520/1500 |
| flat/1500/skai.talon_archer/earth.siege_beast | seat1 | eliminated | 22.6 | 0.000 | 0.539 | 1500/1520 |
| flat/1500/earth.siege_beast/skai.thunderhead | seat1 | eliminated | 14.1 | 0.000 | 1.000 | 1520/1590 |
| flat/1500/skai.thunderhead/earth.siege_beast | seat0 | eliminated | 14.1 | 1.000 | 0.000 | 1590/1520 |
| flat/1500/earth.siege_beast/skai.windrunner | seat0 | eliminated | 19.3 | 0.516 | 0.000 | 1520/1500 |
| flat/1500/skai.windrunner/earth.siege_beast | seat1 | eliminated | 19.3 | 0.000 | 0.532 | 1500/1520 |
| flat/1500/earth.siege_beast/water.grasper | seat0 | eliminated | 19.0 | 0.572 | 0.000 | 1520/1500 |
| flat/1500/water.grasper/earth.siege_beast | seat1 | eliminated | 19.0 | 0.000 | 0.502 | 1500/1520 |
| flat/1500/earth.siege_beast/water.ink_lobber | seat0 | eliminated | 15.6 | 0.515 | 0.000 | 1520/1520 |
| flat/1500/water.ink_lobber/earth.siege_beast | seat1 | eliminated | 14.7 | 0.000 | 0.551 | 1520/1520 |
| flat/1500/earth.siege_beast/water.leviathan | seat1 | eliminated | 14.0 | 0.000 | 0.715 | 1520/1520 |
| flat/1500/water.leviathan/earth.siege_beast | seat0 | eliminated | 14.0 | 0.715 | 0.000 | 1520/1520 |
| flat/1500/earth.siege_beast/water.reef_runner | seat0 | eliminated | 22.3 | 0.536 | 0.000 | 1520/1500 |
| flat/1500/water.reef_runner/earth.siege_beast | seat1 | eliminated | 22.1 | 0.000 | 0.556 | 1500/1520 |
| flat/1500/earth.siege_beast/water.shellback | seat1 | eliminated | 39.6 | 0.000 | 0.992 | 1520/1575 |
| flat/1500/water.shellback/earth.siege_beast | seat0 | eliminated | 39.6 | 1.000 | 0.000 | 1575/1520 |
| flat/1500/earth.siege_beast/water.spoutling | seat0 | eliminated | 19.1 | 0.488 | 0.000 | 1520/1500 |
| flat/1500/water.spoutling/earth.siege_beast | seat1 | eliminated | 19.7 | 0.000 | 0.458 | 1500/1520 |
| flat/1500/earth.siege_beast/water_ai_mix | seat1 | eliminated | 25.6 | 0.000 | 0.622 | 1520/1580 |
| flat/1500/water_ai_mix/earth.siege_beast | seat0 | eliminated | 23.7 | 0.669 | 0.000 | 1580/1520 |
| flat/1500/earth.siege_beast/skai_ai_mix | seat1 | eliminated | 81.4 | 0.000 | 0.245 | 1520/1630 |
| flat/1500/skai_ai_mix/earth.siege_beast | seat0 | eliminated | 78.6 | 0.245 | 0.000 | 1630/1520 |
| flat/1500/earth.siege_beast/earth_ai_mix | seat1 | eliminated | 26.3 | 0.000 | 0.227 | 1520/1600 |
| flat/1500/earth_ai_mix/earth.siege_beast | seat0 | eliminated | 37.3 | 0.088 | 0.000 | 1600/1520 |
| flat/1500/skai.roc_rider/skai.stormcaller | seat0 | eliminated | 10.2 | 1.000 | 0.000 | 1600/1520 |
| flat/1500/skai.stormcaller/skai.roc_rider | seat1 | eliminated | 10.4 | 0.000 | 1.000 | 1520/1600 |
| flat/1500/skai.roc_rider/skai.talon_archer | seat0 | eliminated | 22.1 | 0.227 | 0.000 | 1600/1500 |
| flat/1500/skai.talon_archer/skai.roc_rider | seat1 | eliminated | 22.3 | 0.000 | 0.225 | 1500/1600 |
| flat/1500/skai.roc_rider/skai.thunderhead | seat0 | eliminated | 18.2 | 1.000 | 0.000 | 1600/1590 |
| flat/1500/skai.thunderhead/skai.roc_rider | seat1 | eliminated | 18.2 | 0.000 | 1.000 | 1590/1600 |
| flat/1500/skai.roc_rider/skai.windrunner | seat1 | eliminated | 23.6 | 0.000 | 0.157 | 1600/1500 |
| flat/1500/skai.windrunner/skai.roc_rider | seat0 | eliminated | 19.9 | 0.330 | 0.000 | 1500/1600 |
| flat/1500/skai.roc_rider/water.grasper | seat0 | eliminated | 29.1 | 1.000 | 0.000 | 1600/1500 |
| flat/1500/water.grasper/skai.roc_rider | seat1 | eliminated | 30.3 | 0.000 | 1.000 | 1500/1600 |
| flat/1500/skai.roc_rider/water.ink_lobber | seat0 | eliminated | 11.5 | 1.000 | 0.000 | 1600/1520 |
| flat/1500/water.ink_lobber/skai.roc_rider | seat1 | eliminated | 10.8 | 0.000 | 1.000 | 1520/1600 |
| flat/1500/skai.roc_rider/water.leviathan | seat1 | eliminated | 4.5 | 0.000 | 0.906 | 1600/1520 |
| flat/1500/water.leviathan/skai.roc_rider | seat0 | eliminated | 4.5 | 0.906 | 0.000 | 1520/1600 |
| flat/1500/skai.roc_rider/water.reef_runner | seat0 | eliminated | 20.6 | 1.000 | 0.000 | 1600/1500 |
| flat/1500/water.reef_runner/skai.roc_rider | seat1 | eliminated | 20.6 | 0.000 | 1.000 | 1500/1600 |
| flat/1500/skai.roc_rider/water.shellback | stalemate | dome_absorbed | 58.2 | 1.000 | 0.939 | 1600/1575 |
| flat/1500/water.shellback/skai.roc_rider | unresolved | time_cap | 180.0 | 0.693 | 1.000 | 1575/1600 |
| flat/1500/skai.roc_rider/water.spoutling | seat1 | eliminated | 20.8 | 0.000 | 0.159 | 1600/1500 |
| flat/1500/water.spoutling/skai.roc_rider | seat1 | eliminated | 19.6 | 0.000 | 0.125 | 1500/1600 |
| flat/1500/skai.roc_rider/water_ai_mix | seat1 | eliminated | 23.0 | 0.000 | 0.685 | 1600/1580 |
| flat/1500/water_ai_mix/skai.roc_rider | seat0 | eliminated | 25.0 | 0.626 | 0.000 | 1580/1600 |
| flat/1500/skai.roc_rider/skai_ai_mix | seat0 | eliminated | 18.2 | 0.412 | 0.000 | 1600/1630 |
| flat/1500/skai_ai_mix/skai.roc_rider | seat1 | eliminated | 19.6 | 0.000 | 0.413 | 1630/1600 |
| flat/1500/skai.roc_rider/earth_ai_mix | seat0 | eliminated | 40.1 | 0.627 | 0.000 | 1600/1600 |
| flat/1500/earth_ai_mix/skai.roc_rider | seat1 | eliminated | 41.2 | 0.000 | 0.635 | 1600/1600 |
| flat/1500/skai.stormcaller/skai.talon_archer | seat1 | eliminated | 11.3 | 0.000 | 0.252 | 1520/1500 |
| flat/1500/skai.talon_archer/skai.stormcaller | seat0 | eliminated | 11.6 | 0.194 | 0.000 | 1500/1520 |
| flat/1500/skai.stormcaller/skai.thunderhead | seat1 | eliminated | 4.5 | 0.000 | 1.000 | 1520/1590 |
| flat/1500/skai.thunderhead/skai.stormcaller | seat0 | eliminated | 6.6 | 1.000 | 0.000 | 1590/1520 |
| flat/1500/skai.stormcaller/skai.windrunner | seat1 | eliminated | 10.2 | 0.000 | 0.164 | 1520/1500 |
| flat/1500/skai.windrunner/skai.stormcaller | seat0 | eliminated | 9.3 | 0.303 | 0.000 | 1500/1520 |
| flat/1500/skai.stormcaller/water.grasper | seat1 | eliminated | 12.7 | 0.000 | 0.194 | 1520/1500 |
| flat/1500/water.grasper/skai.stormcaller | seat1 | eliminated | 14.3 | 0.000 | 0.150 | 1500/1520 |
| flat/1500/skai.stormcaller/water.ink_lobber | seat1 | eliminated | 9.1 | 0.000 | 0.181 | 1520/1520 |
| flat/1500/water.ink_lobber/skai.stormcaller | seat0 | eliminated | 8.8 | 0.372 | 0.000 | 1520/1520 |
| flat/1500/skai.stormcaller/water.leviathan | seat1 | eliminated | 4.4 | 0.000 | 0.917 | 1520/1520 |
| flat/1500/water.leviathan/skai.stormcaller | seat0 | eliminated | 4.3 | 0.959 | 0.000 | 1520/1520 |
| flat/1500/skai.stormcaller/water.reef_runner | seat1 | eliminated | 12.1 | 0.000 | 0.091 | 1520/1500 |
| flat/1500/water.reef_runner/skai.stormcaller | seat0 | eliminated | 13.6 | 0.086 | 0.000 | 1500/1520 |
| flat/1500/skai.stormcaller/water.shellback | seat1 | eliminated | 14.8 | 0.000 | 1.000 | 1520/1575 |
| flat/1500/water.shellback/skai.stormcaller | seat0 | eliminated | 15.6 | 1.000 | 0.000 | 1575/1520 |
| flat/1500/skai.stormcaller/water.spoutling | seat1 | eliminated | 14.2 | 0.000 | 0.118 | 1520/1500 |
| flat/1500/water.spoutling/skai.stormcaller | seat1 | eliminated | 12.3 | 0.000 | 0.333 | 1500/1520 |
| flat/1500/skai.stormcaller/water_ai_mix | seat1 | eliminated | 10.4 | 0.000 | 0.742 | 1520/1580 |
| flat/1500/water_ai_mix/skai.stormcaller | seat0 | eliminated | 12.6 | 0.640 | 0.000 | 1580/1520 |
| flat/1500/skai.stormcaller/skai_ai_mix | seat1 | eliminated | 10.2 | 0.000 | 0.667 | 1520/1630 |
| flat/1500/skai_ai_mix/skai.stormcaller | seat0 | eliminated | 11.3 | 0.499 | 0.000 | 1630/1520 |
| flat/1500/skai.stormcaller/earth_ai_mix | seat1 | eliminated | 16.2 | 0.000 | 0.306 | 1520/1600 |
| flat/1500/earth_ai_mix/skai.stormcaller | seat0 | eliminated | 16.1 | 0.208 | 0.000 | 1600/1520 |
| flat/1500/skai.talon_archer/skai.thunderhead | seat1 | eliminated | 7.4 | 0.000 | 0.691 | 1500/1590 |
| flat/1500/skai.thunderhead/skai.talon_archer | seat0 | eliminated | 9.1 | 0.719 | 0.000 | 1590/1500 |
| flat/1500/skai.talon_archer/skai.windrunner | seat1 | eliminated | 20.2 | 0.000 | 0.230 | 1500/1500 |
| flat/1500/skai.windrunner/skai.talon_archer | seat0 | eliminated | 19.0 | 0.230 | 0.000 | 1500/1500 |
| flat/1500/skai.talon_archer/water.grasper | seat1 | eliminated | 14.9 | 0.000 | 0.565 | 1500/1500 |
| flat/1500/water.grasper/skai.talon_archer | seat0 | eliminated | 14.6 | 0.565 | 0.000 | 1500/1500 |
| flat/1500/skai.talon_archer/water.ink_lobber | seat1 | eliminated | 20.7 | 0.000 | 0.033 | 1500/1520 |
| flat/1500/water.ink_lobber/skai.talon_archer | seat0 | eliminated | 14.3 | 0.349 | 0.000 | 1520/1500 |
| flat/1500/skai.talon_archer/water.leviathan | seat1 | eliminated | 4.1 | 0.000 | 0.959 | 1500/1520 |
| flat/1500/water.leviathan/skai.talon_archer | seat0 | eliminated | 4.2 | 0.980 | 0.000 | 1520/1500 |
| flat/1500/skai.talon_archer/water.reef_runner | seat1 | eliminated | 18.0 | 0.000 | 0.326 | 1500/1500 |
| flat/1500/water.reef_runner/skai.talon_archer | seat0 | eliminated | 18.6 | 0.289 | 0.000 | 1500/1500 |
| flat/1500/skai.talon_archer/water.shellback | seat1 | eliminated | 20.9 | 0.000 | 0.921 | 1500/1575 |
| flat/1500/water.shellback/skai.talon_archer | seat0 | eliminated | 21.0 | 0.994 | 0.000 | 1575/1500 |
| flat/1500/skai.talon_archer/water.spoutling | seat0 | eliminated | 15.3 | 0.430 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/skai.talon_archer | seat1 | eliminated | 15.0 | 0.000 | 0.444 | 1500/1500 |
| flat/1500/skai.talon_archer/water_ai_mix | seat1 | eliminated | 12.7 | 0.000 | 0.818 | 1500/1580 |
| flat/1500/water_ai_mix/skai.talon_archer | seat0 | eliminated | 15.1 | 0.746 | 0.000 | 1580/1500 |
| flat/1500/skai.talon_archer/skai_ai_mix | seat1 | eliminated | 18.3 | 0.000 | 0.331 | 1500/1630 |
| flat/1500/skai_ai_mix/skai.talon_archer | seat0 | eliminated | 19.3 | 0.335 | 0.000 | 1630/1500 |
| flat/1500/skai.talon_archer/earth_ai_mix | seat1 | eliminated | 21.3 | 0.000 | 0.578 | 1500/1600 |
| flat/1500/earth_ai_mix/skai.talon_archer | seat0 | eliminated | 21.6 | 0.563 | 0.000 | 1600/1500 |
| flat/1500/skai.thunderhead/skai.windrunner | seat0 | eliminated | 6.5 | 0.805 | 0.000 | 1590/1500 |
| flat/1500/skai.windrunner/skai.thunderhead | seat1 | eliminated | 6.4 | 0.000 | 0.809 | 1500/1590 |
| flat/1500/skai.thunderhead/water.grasper | seat0 | eliminated | 8.9 | 1.000 | 0.000 | 1590/1500 |
| flat/1500/water.grasper/skai.thunderhead | seat1 | eliminated | 6.7 | 0.000 | 1.000 | 1500/1590 |
| flat/1500/skai.thunderhead/water.ink_lobber | seat0 | eliminated | 4.5 | 1.000 | 0.000 | 1590/1520 |
| flat/1500/water.ink_lobber/skai.thunderhead | seat1 | eliminated | 4.5 | 0.000 | 1.000 | 1520/1590 |
| flat/1500/skai.thunderhead/water.leviathan | seat1 | eliminated | 4.3 | 0.000 | 0.785 | 1590/1520 |
| flat/1500/water.leviathan/skai.thunderhead | seat0 | eliminated | 4.3 | 0.785 | 0.000 | 1520/1590 |
| flat/1500/skai.thunderhead/water.reef_runner | seat0 | eliminated | 6.6 | 1.000 | 0.000 | 1590/1500 |
| flat/1500/water.reef_runner/skai.thunderhead | seat1 | eliminated | 6.6 | 0.000 | 1.000 | 1500/1590 |
| flat/1500/skai.thunderhead/water.shellback | seat0 | eliminated | 39.4 | 1.000 | 0.000 | 1590/1575 |
| flat/1500/water.shellback/skai.thunderhead | seat1 | eliminated | 41.7 | 0.000 | 1.000 | 1575/1590 |
| flat/1500/skai.thunderhead/water.spoutling | seat0 | eliminated | 6.8 | 0.693 | 0.000 | 1590/1500 |
| flat/1500/water.spoutling/skai.thunderhead | seat1 | eliminated | 6.5 | 0.000 | 0.754 | 1500/1590 |
| flat/1500/skai.thunderhead/water_ai_mix | seat0 | eliminated | 16.7 | 0.530 | 0.000 | 1590/1580 |
| flat/1500/water_ai_mix/skai.thunderhead | seat1 | eliminated | 19.2 | 0.000 | 0.412 | 1580/1590 |
| flat/1500/skai.thunderhead/skai_ai_mix | seat1 | eliminated | 60.1 | 0.000 | 0.245 | 1590/1630 |
| flat/1500/skai_ai_mix/skai.thunderhead | seat0 | eliminated | 57.6 | 0.245 | 0.000 | 1630/1590 |
| flat/1500/skai.thunderhead/earth_ai_mix | seat0 | eliminated | 11.7 | 0.898 | 0.000 | 1590/1600 |
| flat/1500/earth_ai_mix/skai.thunderhead | seat1 | eliminated | 14.1 | 0.000 | 0.823 | 1600/1590 |
| flat/1500/skai.windrunner/water.grasper | seat1 | eliminated | 11.9 | 0.000 | 0.609 | 1500/1500 |
| flat/1500/water.grasper/skai.windrunner | seat0 | eliminated | 11.8 | 0.598 | 0.000 | 1500/1500 |
| flat/1500/skai.windrunner/water.ink_lobber | seat1 | eliminated | 13.7 | 0.000 | 0.363 | 1500/1520 |
| flat/1500/water.ink_lobber/skai.windrunner | seat0 | eliminated | 11.0 | 0.359 | 0.000 | 1520/1500 |
| flat/1500/skai.windrunner/water.leviathan | seat1 | eliminated | 2.2 | 0.000 | 1.000 | 1500/1520 |
| flat/1500/water.leviathan/skai.windrunner | seat0 | eliminated | 2.3 | 1.000 | 0.000 | 1520/1500 |
| flat/1500/skai.windrunner/water.reef_runner | seat1 | eliminated | 16.0 | 0.000 | 0.268 | 1500/1500 |
| flat/1500/water.reef_runner/skai.windrunner | seat0 | eliminated | 16.5 | 0.218 | 0.000 | 1500/1500 |
| flat/1500/skai.windrunner/water.shellback | seat1 | eliminated | 17.8 | 0.000 | 0.907 | 1500/1575 |
| flat/1500/water.shellback/skai.windrunner | seat0 | eliminated | 17.8 | 0.998 | 0.000 | 1575/1500 |
| flat/1500/skai.windrunner/water.spoutling | seat0 | eliminated | 13.1 | 0.417 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/skai.windrunner | seat1 | eliminated | 13.3 | 0.000 | 0.392 | 1500/1500 |
| flat/1500/skai.windrunner/water_ai_mix | seat1 | eliminated | 11.7 | 0.000 | 0.795 | 1500/1580 |
| flat/1500/water_ai_mix/skai.windrunner | seat0 | eliminated | 12.1 | 0.798 | 0.000 | 1580/1500 |
| flat/1500/skai.windrunner/skai_ai_mix | seat1 | eliminated | 14.2 | 0.000 | 0.420 | 1500/1630 |
| flat/1500/skai_ai_mix/skai.windrunner | seat0 | eliminated | 13.9 | 0.424 | 0.000 | 1630/1500 |
| flat/1500/skai.windrunner/earth_ai_mix | seat1 | eliminated | 18.5 | 0.000 | 0.590 | 1500/1600 |
| flat/1500/earth_ai_mix/skai.windrunner | seat0 | eliminated | 19.0 | 0.595 | 0.000 | 1600/1500 |
| flat/1500/water.grasper/water.ink_lobber | seat1 | eliminated | 13.9 | 0.000 | 0.350 | 1500/1520 |
| flat/1500/water.ink_lobber/water.grasper | seat0 | eliminated | 14.1 | 0.285 | 0.000 | 1520/1500 |
| flat/1500/water.grasper/water.leviathan | seat1 | eliminated | 4.3 | 0.000 | 1.000 | 1500/1520 |
| flat/1500/water.leviathan/water.grasper | seat0 | eliminated | 4.3 | 1.000 | 0.000 | 1520/1500 |
| flat/1500/water.grasper/water.reef_runner | seat0 | eliminated | 13.7 | 0.541 | 0.000 | 1500/1500 |
| flat/1500/water.reef_runner/water.grasper | seat1 | eliminated | 13.7 | 0.000 | 0.552 | 1500/1500 |
| flat/1500/water.grasper/water.shellback | seat0 | eliminated | 23.5 | 0.524 | 0.000 | 1500/1575 |
| flat/1500/water.shellback/water.grasper | seat1 | eliminated | 23.8 | 0.000 | 0.511 | 1575/1500 |
| flat/1500/water.grasper/water.spoutling | seat0 | eliminated | 13.7 | 0.448 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/water.grasper | seat1 | eliminated | 12.9 | 0.000 | 0.485 | 1500/1500 |
| flat/1500/water.grasper/water_ai_mix | seat1 | eliminated | 20.0 | 0.000 | 0.408 | 1500/1580 |
| flat/1500/water_ai_mix/water.grasper | seat0 | eliminated | 22.4 | 0.297 | 0.000 | 1580/1500 |
| flat/1500/water.grasper/skai_ai_mix | seat1 | eliminated | 57.3 | 0.000 | 0.245 | 1500/1630 |
| flat/1500/skai_ai_mix/water.grasper | seat0 | eliminated | 53.6 | 0.245 | 0.000 | 1630/1500 |
| flat/1500/water.grasper/earth_ai_mix | seat1 | eliminated | 20.5 | 0.000 | 0.454 | 1500/1600 |
| flat/1500/earth_ai_mix/water.grasper | seat0 | eliminated | 19.9 | 0.477 | 0.000 | 1600/1500 |
| flat/1500/water.ink_lobber/water.leviathan | seat1 | eliminated | 4.6 | 0.000 | 0.803 | 1520/1520 |
| flat/1500/water.leviathan/water.ink_lobber | seat0 | eliminated | 4.7 | 0.803 | 0.000 | 1520/1520 |
| flat/1500/water.ink_lobber/water.reef_runner | seat0 | eliminated | 11.1 | 0.385 | 0.000 | 1520/1500 |
| flat/1500/water.reef_runner/water.ink_lobber | seat1 | eliminated | 10.8 | 0.000 | 0.440 | 1500/1520 |
| flat/1500/water.ink_lobber/water.shellback | seat1 | eliminated | 15.8 | 0.000 | 0.903 | 1520/1575 |
| flat/1500/water.shellback/water.ink_lobber | seat0 | eliminated | 15.6 | 1.000 | 0.000 | 1575/1520 |
| flat/1500/water.ink_lobber/water.spoutling | seat0 | eliminated | 10.9 | 0.575 | 0.000 | 1520/1500 |
| flat/1500/water.spoutling/water.ink_lobber | seat1 | eliminated | 8.3 | 0.000 | 0.650 | 1500/1520 |
| flat/1500/water.ink_lobber/water_ai_mix | seat1 | eliminated | 13.6 | 0.000 | 0.593 | 1520/1580 |
| flat/1500/water_ai_mix/water.ink_lobber | seat0 | eliminated | 13.7 | 0.593 | 0.000 | 1580/1520 |
| flat/1500/water.ink_lobber/skai_ai_mix | seat1 | eliminated | 11.6 | 0.000 | 0.485 | 1520/1630 |
| flat/1500/skai_ai_mix/water.ink_lobber | seat0 | eliminated | 17.5 | 0.245 | 0.000 | 1630/1520 |
| flat/1500/water.ink_lobber/earth_ai_mix | seat1 | eliminated | 20.4 | 0.000 | 0.175 | 1520/1600 |
| flat/1500/earth_ai_mix/water.ink_lobber | seat1 | eliminated | 23.1 | 0.000 | 0.234 | 1600/1520 |
| flat/1500/water.leviathan/water.reef_runner | seat0 | eliminated | 4.2 | 0.961 | 0.000 | 1520/1500 |
| flat/1500/water.reef_runner/water.leviathan | seat1 | eliminated | 4.1 | 0.000 | 0.954 | 1500/1520 |
| flat/1500/water.leviathan/water.shellback | seat1 | eliminated | 27.1 | 0.000 | 0.682 | 1520/1575 |
| flat/1500/water.shellback/water.leviathan | seat0 | eliminated | 27.9 | 0.606 | 0.000 | 1575/1520 |
| flat/1500/water.leviathan/water.spoutling | seat0 | eliminated | 4.1 | 0.984 | 0.000 | 1520/1500 |
| flat/1500/water.spoutling/water.leviathan | seat1 | eliminated | 4.2 | 0.000 | 0.984 | 1500/1520 |
| flat/1500/water.leviathan/water_ai_mix | seat0 | eliminated | 11.3 | 0.750 | 0.000 | 1520/1580 |
| flat/1500/water_ai_mix/water.leviathan | seat1 | eliminated | 10.3 | 0.000 | 0.787 | 1580/1520 |
| flat/1500/water.leviathan/skai_ai_mix | seat0 | eliminated | 5.2 | 0.909 | 0.000 | 1520/1630 |
| flat/1500/skai_ai_mix/water.leviathan | seat1 | eliminated | 5.1 | 0.000 | 0.908 | 1630/1520 |
| flat/1500/water.leviathan/earth_ai_mix | seat0 | eliminated | 10.1 | 0.862 | 0.000 | 1520/1600 |
| flat/1500/earth_ai_mix/water.leviathan | seat1 | eliminated | 10.3 | 0.000 | 0.862 | 1600/1520 |
| flat/1500/water.reef_runner/water.shellback | seat1 | eliminated | 20.8 | 0.000 | 0.936 | 1500/1575 |
| flat/1500/water.shellback/water.reef_runner | seat0 | eliminated | 20.3 | 0.984 | 0.000 | 1575/1500 |
| flat/1500/water.reef_runner/water.spoutling | seat0 | eliminated | 13.6 | 0.427 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/water.reef_runner | seat1 | eliminated | 12.3 | 0.000 | 0.474 | 1500/1500 |
| flat/1500/water.reef_runner/water_ai_mix | seat1 | eliminated | 12.9 | 0.000 | 0.788 | 1500/1580 |
| flat/1500/water_ai_mix/water.reef_runner | seat0 | eliminated | 13.1 | 0.772 | 0.000 | 1580/1500 |
| flat/1500/water.reef_runner/skai_ai_mix | seat1 | eliminated | 31.4 | 0.000 | 0.245 | 1500/1630 |
| flat/1500/skai_ai_mix/water.reef_runner | seat0 | eliminated | 24.2 | 0.245 | 0.000 | 1630/1500 |
| flat/1500/water.reef_runner/earth_ai_mix | seat1 | eliminated | 21.9 | 0.000 | 0.547 | 1500/1600 |
| flat/1500/earth_ai_mix/water.reef_runner | seat0 | eliminated | 20.0 | 0.587 | 0.000 | 1600/1500 |
| flat/1500/water.shellback/water.spoutling | seat0 | eliminated | 17.5 | 0.970 | 0.000 | 1575/1500 |
| flat/1500/water.spoutling/water.shellback | seat1 | eliminated | 18.2 | 0.000 | 0.884 | 1500/1575 |
| flat/1500/water.shellback/water_ai_mix | seat0 | eliminated | 44.0 | 0.596 | 0.000 | 1575/1580 |
| flat/1500/water_ai_mix/water.shellback | seat1 | eliminated | 44.0 | 0.000 | 0.664 | 1580/1575 |
| flat/1500/water.shellback/skai_ai_mix | stalemate | dome_absorbed | 46.1 | 0.941 | 0.245 | 1575/1630 |
| flat/1500/skai_ai_mix/water.shellback | stalemate | dome_absorbed | 46.2 | 0.245 | 0.917 | 1630/1575 |
| flat/1500/water.shellback/earth_ai_mix | seat1 | eliminated | 26.8 | 0.000 | 0.615 | 1575/1600 |
| flat/1500/earth_ai_mix/water.shellback | seat0 | eliminated | 27.1 | 0.605 | 0.000 | 1600/1575 |
| flat/1500/water.spoutling/water_ai_mix | seat1 | eliminated | 12.7 | 0.000 | 0.724 | 1500/1580 |
| flat/1500/water_ai_mix/water.spoutling | seat0 | eliminated | 12.6 | 0.718 | 0.000 | 1580/1500 |
| flat/1500/water.spoutling/skai_ai_mix | seat1 | eliminated | 13.4 | 0.000 | 0.458 | 1500/1630 |
| flat/1500/skai_ai_mix/water.spoutling | seat0 | eliminated | 12.4 | 0.571 | 0.000 | 1630/1500 |
| flat/1500/water.spoutling/earth_ai_mix | seat1 | eliminated | 18.6 | 0.000 | 0.527 | 1500/1600 |
| flat/1500/earth_ai_mix/water.spoutling | seat0 | eliminated | 19.0 | 0.497 | 0.000 | 1600/1500 |
| flat/1500/water_ai_mix/skai_ai_mix | seat0 | eliminated | 13.6 | 0.687 | 0.000 | 1580/1630 |
| flat/1500/skai_ai_mix/water_ai_mix | seat1 | eliminated | 12.9 | 0.000 | 0.681 | 1630/1580 |
| flat/1500/water_ai_mix/earth_ai_mix | seat0 | eliminated | 36.1 | 0.136 | 0.000 | 1580/1600 |
| flat/1500/earth_ai_mix/water_ai_mix | seat1 | eliminated | 32.1 | 0.000 | 0.256 | 1600/1580 |
| flat/1500/skai_ai_mix/earth_ai_mix | seat1 | eliminated | 22.2 | 0.000 | 0.298 | 1630/1600 |
| flat/1500/earth_ai_mix/skai_ai_mix | seat0 | eliminated | 22.0 | 0.318 | 0.000 | 1600/1630 |
