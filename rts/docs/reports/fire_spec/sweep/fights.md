<!-- fights.md: written by the balance harness --fights (rts/tools/BalanceHarness/FightCoordinator.cs); not a source file. -->
# Equal-value fights

- Data digest: tuning 34941bbd46bcb9b1, content 95297b3663f30f16.
- Base seed 20261118; fight seed = SeedDerivation.GameSeed(base seed, "fights", fight ID, 0).
- Value: cost_common + cost_rare per unit; an army is the recipe repeated k = max(1, (2V + rv) / (2 rv)) times.
- Control: plain attack-move at the enemy front rank, idle units re-target every 2 s; no strategic AI, no HQ.
- Fights: 1200 (25 sides); determinism spot check: 2 fights re-run in-process, 0 mismatches.

**FIGHTS fights=1200 decided=1192 draws=0 stalemates=7 unresolved=1 mismatched=92 checks_passed=2 of=8 dome_absorbed=7**

## Design-rule checks

| Check | Rule | Threshold | Result | Detail |
| --- | --- | --- | --- | --- |
| rule1_no_immunity | P-005 1.6 rule 1 | >= 2 mobile and >= 1 static answers per enemy unit or HQ; every armed unit hits Ground | FAIL | fire: earth.bruiser attacked by 0 static defences (), needs 1<br>fire: earth.guardian attacked by 0 static defences (), needs 1<br>fire: earth.lancer attacked by 0 static defences (), needs 1<br>fire: earth.sentinel attacked by 0 static defences (), needs 1<br>fire: earth.siege_beast attacked by 0 static defences (), needs 1<br>fire: earth.titan attacked by 0 static defences (), needs 1<br>fire: skai.great_aerie attacked by 0 static defences (), needs 1<br>fire: skai.roc_rider attacked by 0 static defences (), needs 1<br>fire: skai.stormcaller attacked by 0 static defences (), needs 1<br>fire: skai.talon_archer attacked by 0 static defences (), needs 1<br>fire: skai.thunderhead attacked by 0 static defences (), needs 1<br>fire: skai.windrunner attacked by 0 static defences (), needs 1<br>fire: water.grand_shell attacked by 0 static defences (), needs 1<br>fire: water.grasper attacked by 0 static defences (), needs 1<br>fire: water.ink_lobber attacked by 0 static defences (), needs 1<br>fire: water.leviathan attacked by 0 static defences (), needs 1<br>fire: water.reef_runner attacked by 0 static defences (), needs 1<br>fire: water.shellback attacked by 0 static defences (), needs 1<br>fire: water.spoutling attacked by 0 static defences (), needs 1 |
| rule2_multiplier_band | P-005 1.6 rule 2 | multipliers in [0.5, 1.5]; ratio within a damage type <= 2 | FAIL | drench/structure 0.25 below 0.5<br>drench ratio 4.00 above 2 |
| rule3_counter_margin | P-005 1.6 rule 3 | counter keeps >= 0.2 value, exchange ratio <= 3 | FAIL | skai.roc_rider loses to water.leviathan on flat: water.leviathan in seat 0 exchange ratio 11.2 above 3<br>skai.roc_rider loses to water.leviathan on flat: water.leviathan in seat 1 exchange ratio 11.2 above 3<br>skai.stormcaller loses to water.shellback on flat: water.shellback in seat 0 exchange ratio inf above 3<br>skai.stormcaller loses to water.shellback on flat: water.shellback in seat 1 exchange ratio inf above 3<br>skai.talon_archer loses to water.leviathan on flat: water.leviathan in seat 0 exchange ratio 49.3 above 3<br>skai.talon_archer loses to water.leviathan on flat: water.leviathan in seat 1 exchange ratio 24.1 above 3<br>skai.thunderhead loses to skai.roc_rider on flat: skai.roc_rider in seat 0 exchange ratio inf above 3<br>skai.thunderhead loses to skai.roc_rider on flat: skai.roc_rider in seat 1 exchange ratio inf above 3<br>skai.windrunner loses to water.leviathan on flat: water.leviathan in seat 0 exchange ratio inf above 3<br>skai.windrunner loses to water.leviathan on flat: water.leviathan in seat 1 exchange ratio inf above 3<br>water.grasper loses to skai.roc_rider on flat: skai.roc_rider in seat 0 exchange ratio inf above 3<br>water.grasper loses to skai.roc_rider on flat: skai.roc_rider in seat 1 exchange ratio inf above 3<br>water.ink_lobber loses to skai.roc_rider on flat: skai.roc_rider in seat 0 exchange ratio inf above 3<br>water.ink_lobber loses to skai.roc_rider on flat: skai.roc_rider in seat 1 exchange ratio inf above 3<br>water.leviathan loses to water.shellback on flat: water.shellback in seat 1 exchange ratio 3.0 above 3<br>water.reef_runner loses to skai.roc_rider on flat: skai.roc_rider in seat 0 exchange ratio inf above 3<br>water.reef_runner loses to skai.roc_rider on flat: skai.roc_rider in seat 1 exchange ratio inf above 3<br>water.shellback loses to skai.thunderhead on flat: skai.thunderhead in seat 0 exchange ratio inf above 3<br>water.shellback loses to skai.thunderhead on flat: skai.thunderhead in seat 1 exchange ratio inf above 3<br>water.spoutling loses to water.leviathan on flat: water.leviathan in seat 0 exchange ratio 61.7 above 3<br>water.spoutling loses to water.leviathan on flat: water.leviathan in seat 1 exchange ratio 61.7 above 3 |
| rule4_no_dominant_unit | P-005 1.6 rule 4 | no unit beats all its faction mates on flat | PASS | no dominant unit |
| rule4_every_unit_wins | P-005 1.6 rule 4 | every unit beats >= 1 unit of another faction on flat | PASS | every unit wins somewhere |
| rule5_two_answers | P-005 1.6 rule 5 | >= 1 unit and >= 1 terrain answers per threat and faction | FAIL | air (skai.roc_rider) against earth: 1 unit answers (earth.lancer), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>air (skai.roc_rider) against fire: 2 unit answers (fire.f_core, fire.f_flak), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>air (skai.roc_rider) against skai: 1 unit answers (skai.windrunner), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>air (skai.roc_rider) against water: 1 unit answers (water.leviathan), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_armour (water.grasper) against earth: 3 unit answers (earth.bruiser, earth.lancer, earth.siege_beast), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_armour (water.grasper) against fire: 3 unit answers (fire.f_artillery, fire.f_brawler, fire.f_capstone), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_armour (water.grasper) against skai: 2 unit answers (skai.roc_rider, skai.thunderhead), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_armour (water.grasper) against water: 2 unit answers (water.ink_lobber, water.leviathan), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_light (skai.windrunner) against earth: 5 unit answers (earth.bruiser, earth.guardian, earth.lancer, earth.sentinel, earth.siege_beast), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_light (skai.windrunner) against fire: 4 unit answers (fire.f_artillery, fire.f_brawler, fire.f_capstone, fire.f_core), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_light (skai.windrunner) against skai: 1 unit answers (skai.thunderhead), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only)<br>massed_light (skai.windrunner) against water: 5 unit answers (water.grasper, water.ink_lobber, water.leviathan, water.reef_runner, water.shellback), needs 1; 0 terrain answers (), needs 1 (non-purchase answers measured: terrain only) |
| rule6_hq_floor | P-005 1.6 rule 6 | Rooted HQ lives >= 15.0 s against 30 supply | FAIL | skai skai.stormcaller x10 vs fire.f_hq: 12.5 s, needs >= 15.0 s<br>skai skai.stormcaller x10 vs skai.great_aerie: 11.0 s, needs >= 15.0 s<br>skai skai.stormcaller x10 vs water.grand_shell: 13.5 s, needs >= 15.0 s<br>skai skai.thunderhead x7 vs earth.titan: 12.6 s, needs >= 15.0 s<br>skai skai.thunderhead x7 vs fire.f_hq: 10.0 s, needs >= 15.0 s<br>skai skai.thunderhead x7 vs skai.great_aerie: 8.4 s, needs >= 15.0 s<br>skai skai.thunderhead x7 vs water.grand_shell: 10.4 s, needs >= 15.0 s<br>skai skai.windrunner x30 vs skai.great_aerie: 13.9 s, needs >= 15.0 s<br>water water.ink_lobber x15 vs earth.titan: 9.0 s, needs >= 15.0 s<br>water water.ink_lobber x15 vs fire.f_hq: 6.6 s, needs >= 15.0 s<br>water water.ink_lobber x15 vs skai.great_aerie: 6.6 s, needs >= 15.0 s<br>water water.ink_lobber x15 vs water.grand_shell: 7.6 s, needs >= 15.0 s<br>water water.leviathan x7 vs earth.titan: 3.0 s, needs >= 15.0 s<br>water water.leviathan x7 vs fire.f_hq: 3.0 s, needs >= 15.0 s<br>water water.leviathan x7 vs skai.great_aerie: 3.0 s, needs >= 15.0 s<br>water water.leviathan x7 vs water.grand_shell: 3.0 s, needs >= 15.0 s<br>water water.reef_runner x30 vs skai.great_aerie: 14.2 s, needs >= 15.0 s |
| matchups_agree | P-005 developer decision 1 (rule 7) | every unit has an entry; wins and loses match the fights | FAIL | earth.bruiser: no entry in matchups.json<br>earth.guardian: no entry in matchups.json<br>earth.lancer: no entry in matchups.json<br>earth.sentinel: no entry in matchups.json<br>earth.siege_beast: no entry in matchups.json<br>fire.f_artillery: no entry in matchups.json<br>fire.f_brawler: no entry in matchups.json<br>fire.f_capstone: no entry in matchups.json<br>fire.f_core: no entry in matchups.json<br>fire.f_flak: no entry in matchups.json<br>skai.stormcaller: claims it beats water.spoutling on flat; measured seat 0 loss (left 0.00), seat 1 win (left 0.33)<br>water.spoutling: wins is null, but every armed unit must claim a fight it wins |

## Value exchange: flat, 750

| | earth.bruiser | earth.guardian | earth.lancer | earth.sentinel | earth.siege_beast | fire.f_artillery | fire.f_brawler | fire.f_capstone | fire.f_core | fire.f_flak | skai.roc_rider | skai.stormcaller | skai.talon_archer | skai.thunderhead | skai.windrunner | water.grasper | water.ink_lobber | water.leviathan | water.reef_runner | water.shellback | water.spoutling | water_ai_mix | skai_ai_mix | earth_ai_mix | fire_ai_mix |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth.bruiser | · | +0.86 | -0.65 | +0.27 | -0.09 | +0.06* | +0.20 | +0.20 | +0.06 | -0.25 | -1.00 | +0.14 | +0.39 | -1.00 | +0.50 | +0.22 | -0.25 | -0.78 | +0.41 | +0.69 | +0.32 | +0.15 | -0.25 | – | – |
| earth.guardian | -0.86 | · | -0.76 | -0.35 | -0.57 | +0.10 | -0.82 | +0.06* | -0.43 | -0.55 | -1.00 | +0.51 | +0.12 | -1.00 | +0.38 | -0.84 | +0.00* | -0.79 | +0.23 | -0.86 | +0.02 | -0.89 | -0.25 | – | – |
| earth.lancer | +0.61 | +0.76 | · | -0.15 | +0.36 | +0.31 | +0.53 | +0.47 | -0.30 | +0.41 | +0.25 | +0.32 | +0.04 | -0.36 | +0.26 | +0.29 | +0.32 | -0.64 | -0.03 | -0.29 | +0.61 | +0.10 | +0.25 | – | – |
| earth.sentinel | -0.34 | +0.38 | +0.07 | · | -0.28 | +0.28 | -0.19 | +0.14 | -0.22 | +0.48 | +0.06* | +0.36 | +0.18 | -0.59 | +0.40 | -0.54 | +0.20 | -0.85 | +0.41 | -0.97 | +0.55 | -0.71 | +0.16 | – | – |
| earth.siege_beast | +0.01 | +0.53 | -0.31 | +0.27 | · | +0.58 | +0.57 | +0.28 | +0.30 | +0.17 | -1.00 | +0.66 | +0.36 | -1.00 | +0.57 | +0.41 | +0.50 | -0.51 | +0.60 | -1.00 | +0.35 | -0.58 | -0.25 | – | – |
| fire.f_artillery | +0.08* | -0.28 | -0.26 | -0.32 | -0.51 | · | +0.26 | -0.04* | -0.43 | +0.26 | -1.00 | +0.12 | -0.31 | -1.00 | -0.10 | +0.03 | -0.14 | -0.70 | -0.08 | -0.86 | +0.26 | -0.58 | -0.50 | – | – |
| fire.f_brawler | -0.09 | +0.83 | -0.52 | +0.01 | -0.57 | -0.07 | · | -0.32 | +0.19 | -0.14 | -1.00 | +0.16 | +0.38 | -1.00 | +0.44 | +0.11 | -0.38 | -0.95 | +0.41 | +0.62 | +0.38 | +0.03 | -0.25 | – | – |
| fire.f_capstone | -0.30 | +0.02* | -0.55 | -0.17 | -0.28 | -0.06* | +0.42 | · | -0.11 | -0.24 | -1.00 | +0.21 | +0.12 | -1.00 | +0.22 | -0.02 | -0.13* | -0.72 | +0.24 | -1.00 | +0.29 | -0.64 | -0.25 | – | – |
| fire.f_core | -0.19 | +0.45 | +0.36 | +0.15 | -0.31 | +0.38 | -0.06 | +0.09 | · | +0.54 | +0.29 | +0.49 | +0.33 | -0.61 | +0.48 | -0.46 | +0.16 | -0.78 | +0.38 | -0.99 | +0.59 | -0.64 | +0.27 | – | – |
| fire.f_flak | +0.26 | +0.58 | -0.46 | -0.50 | -0.13 | -0.04 | +0.10 | +0.28 | -0.55 | · | +0.40 | +0.24 | -0.46 | -0.44 | -0.50 | -0.38 | -0.23 | -0.70 | -0.49 | -0.77 | +0.26 | -0.48 | -0.26* | – | – |
| skai.roc_rider | +1.00 | +1.00 | -0.31 | +0.07* | +1.00 | +1.00 | +1.00 | +1.00 | -0.26 | -0.42 | · | +1.00 | +0.09 | +1.00 | -0.25 | +1.00 | +1.00 | -0.79 | +1.00 | S | +0.20 | -0.42 | +0.24 | – | – |
| skai.stormcaller | -0.12 | -0.51 | -0.38 | -0.38 | -0.57 | -0.36 | -0.14 | -0.29 | -0.51 | -0.21 | -1.00 | · | -0.38 | -1.00 | -0.30 | -0.18 | -0.17 | -0.83 | -0.24 | -0.94 | -0.29 | -0.78 | -0.60 | – | – |
| skai.talon_archer | -0.40 | +0.00 | -0.19 | -0.18 | -0.36 | +0.27 | -0.40 | -0.22 | -0.34 | +0.46 | -0.11 | +0.39 | · | -0.61 | +0.11 | -0.57 | +0.24 | -0.85 | +0.14 | -0.95 | +0.47 | -0.71 | +0.05 | – | – |
| skai.thunderhead | +1.00 | +1.00 | +0.45 | +0.59 | +1.00 | +1.00 | +1.00 | +1.00 | +0.64 | +0.44 | -1.00 | +1.00 | +0.65 | · | +0.72 | +1.00 | +1.00 | -0.55 | +1.00 | +1.00 | +0.70 | +0.18 | -0.25 | – | – |
| skai.windrunner | -0.47 | -0.32 | -0.10 | -0.32 | -0.46 | +0.02 | -0.46 | -0.21 | -0.43 | +0.41 | +0.23 | +0.25 | -0.26 | -0.55 | · | -0.66 | +0.05 | -0.99 | -0.24 | -0.85 | +0.35 | -0.75 | -0.40 | – | – |
| water.grasper | -0.12 | +0.83 | -0.10 | +0.56 | -0.29 | -0.22 | -0.16 | +0.03 | +0.51 | +0.38 | -1.00 | +0.37 | +0.59 | -1.00 | +0.65 | · | -0.22 | -0.99 | +0.59 | +0.65 | +0.57 | +0.22 | -0.25 | – | – |
| water.ink_lobber | +0.48 | +0.21* | -0.21 | -0.23 | -0.53 | +0.14 | +0.51 | -0.12* | -0.21 | +0.10 | -1.00 | +0.30 | -0.31 | -1.00 | -0.10 | +0.23 | · | -0.78 | -0.09* | -0.82 | -0.09* | -0.59 | -0.47 | – | – |
| water.leviathan | +0.85 | +0.78 | +0.64 | +0.88 | +0.51 | +0.70 | +0.94 | +0.72 | +0.78 | +0.70 | +0.79 | +0.83 | +0.86 | +0.55 | +0.99 | +0.99 | +0.78 | · | +0.83 | -0.59 | +0.88 | +0.67 | +0.87 | – | – |
| water.reef_runner | -0.42 | -0.28 | +0.16 | -0.33 | -0.57 | +0.24 | -0.35 | -0.28 | -0.38 | +0.45 | -1.00 | +0.04 | -0.04 | -1.00 | +0.29 | -0.61 | -0.04* | -0.84 | · | -0.85 | +0.51 | -0.75 | -0.25 | – | – |
| water.shellback | -0.68 | +1.00 | +0.38 | +0.97 | +1.00 | +0.81 | -0.62 | +1.00 | +0.91 | +0.61 | S | +1.00 | +0.91 | -1.00 | +0.95 | -0.64 | +1.00 | +0.59 | +0.93 | · | +0.85 | +0.16 | S | – | – |
| water.spoutling | -0.33 | -0.09 | -0.65 | -0.54 | -0.28 | -0.40 | -0.36 | -0.23 | -0.60 | -0.27 | -0.23 | +0.22 | -0.51 | -0.72 | -0.27 | -0.55 | -0.30* | -0.88 | -0.43 | -0.77 | · | -0.72 | -0.38 | – | – |
| water_ai_mix | -0.08 | +0.90 | -0.25 | +0.70 | +0.60 | +0.73 | -0.09 | +0.63 | +0.59 | +0.40 | +0.49 | +0.81 | +0.72 | -0.07 | +0.71 | -0.22 | +0.67 | -0.62 | +0.70 | -0.41 | +0.68 | · | +0.70 | – | – |
| skai_ai_mix | +0.25 | +0.25 | -0.29 | -0.16 | +0.25 | +0.41 | +0.25 | +0.28 | -0.26 | -0.08* | -0.29 | +0.60 | -0.02 | +0.25 | +0.35 | +0.25 | +0.39 | -0.88 | +0.25 | S | +0.42 | -0.70 | · | – | – |
| earth_ai_mix | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | · | +0.27 |
| fire_ai_mix | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | – | -0.25 | · |

Cell (row, column) is the row's value left minus the column's, from the fight with the row in seat 0 and the column in seat 1. S stalemate, U unresolved, - mismatch, `*` the two seats of the pair disagree on the winner, · the diagonal.

## Value exchange: flat, 1500

| | earth.bruiser | earth.guardian | earth.lancer | earth.sentinel | earth.siege_beast | fire.f_artillery | fire.f_brawler | fire.f_capstone | fire.f_core | fire.f_flak | skai.roc_rider | skai.stormcaller | skai.talon_archer | skai.thunderhead | skai.windrunner | water.grasper | water.ink_lobber | water.leviathan | water.reef_runner | water.shellback | water.spoutling | water_ai_mix | skai_ai_mix | earth_ai_mix | fire_ai_mix |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth.bruiser | · | +0.86 | -0.65 | +0.38 | -0.30 | -0.27 | -0.28 | +0.07* | +0.22 | -0.35 | -1.00 | +0.08 | +0.49 | -1.00 | +0.49 | +0.33 | -0.52 | -0.93 | +0.44 | +0.63 | +0.34 | +0.06 | -0.25 | -0.38 | -0.19 |
| earth.guardian | -0.86 | · | -0.77 | +0.10 | -0.43 | +0.23 | -0.82 | +0.30* | -0.22 | -0.59 | -1.00 | +0.54 | +0.50 | -1.00 | +0.41 | -0.83 | +0.03* | -0.81 | +0.23 | -0.99 | -0.09 | -0.90 | -0.25 | -0.86 | -0.79 |
| earth.lancer | +0.67 | +0.77 | · | +0.21* | +0.45 | +0.25 | +0.30 | +0.53 | -0.12 | +0.43 | +0.32 | +0.27 | +0.26 | -0.54 | +0.15 | +0.12 | +0.10 | -0.75 | -0.24 | -0.63 | +0.52 | +0.10 | +0.24 | +0.47 | +0.38 |
| earth.sentinel | -0.41 | -0.11 | +0.05* | · | -0.46 | +0.08 | -0.41 | +0.11 | -0.24 | +0.42 | -0.10 | +0.24 | +0.08 | -0.63 | +0.17 | -0.55 | -0.27 | -0.94 | +0.17* | -0.95 | +0.45 | -0.78 | -0.33 | -0.55 | -0.50 |
| earth.siege_beast | +0.20 | +0.44 | -0.38 | +0.49 | · | +0.54 | +0.66 | +0.34 | +0.51 | +0.06 | -1.00 | +0.63 | +0.56 | -1.00 | +0.52 | +0.57 | +0.52 | -0.72 | +0.54 | -0.99 | +0.49 | -0.62 | -0.25 | -0.23 | +0.36 |
| fire.f_artillery | +0.26 | -0.06 | -0.16 | -0.31 | -0.52 | · | +0.44 | +0.14* | -0.29 | +0.49 | -1.00 | +0.30 | -0.09 | -1.00 | +0.38 | +0.33 | +0.04 | -0.80 | -0.01* | -0.96 | +0.56 | -0.58 | -0.41 | -0.16 | -0.32* |
| fire.f_brawler | +0.22 | +0.82 | -0.37 | +0.38 | -0.64 | -0.42 | · | -0.49 | +0.33 | -0.19 | -1.00 | -0.19 | +0.50 | -1.00 | +0.51 | +0.43 | -0.55 | -0.99 | +0.48 | +0.52 | +0.42 | -0.13* | -0.25 | -0.23 | -0.28 |
| fire.f_capstone | +0.08* | +0.29* | -0.50 | -0.08 | -0.38 | +0.03* | +0.52 | · | -0.12 | -0.24 | -1.00 | +0.23 | +0.34 | -1.00 | +0.39 | +0.35 | +0.19* | -0.81 | +0.44 | -0.97 | +0.33 | -0.62 | -0.25 | -0.25 | -0.16 |
| fire.f_core | -0.33 | +0.28 | +0.31 | +0.20 | -0.45 | +0.28 | -0.32 | +0.06 | · | +0.47 | +0.26 | +0.34 | +0.34 | -0.64 | +0.24 | -0.49 | -0.15* | -0.94 | +0.22 | -0.96 | +0.55 | -0.76 | -0.20* | -0.47 | -0.42 |
| fire.f_flak | +0.41 | +0.59 | -0.42 | -0.44 | -0.02 | -0.39 | +0.12 | +0.16 | -0.47 | · | +0.29 | -0.10* | -0.41 | -0.40 | -0.42 | -0.34 | -0.37 | -0.77 | -0.48 | -0.76 | +0.26 | -0.58 | -0.31 | -0.25 | -0.26 |
| skai.roc_rider | +1.00 | +1.00 | -0.36 | +0.14 | +1.00 | +1.00 | +1.00 | +1.00 | -0.32 | -0.32 | · | +1.00 | +0.23 | +1.00 | -0.16 | +1.00 | +1.00 | -0.91 | +1.00 | S | -0.16* | -0.69 | +0.41 | +0.63 | -0.34 |
| skai.stormcaller | -0.04 | -0.41 | -0.27 | -0.24 | -0.61 | -0.26 | +0.27 | -0.16 | -0.44 | -0.15* | -1.00 | · | -0.25 | -1.00 | -0.16 | -0.19* | -0.18 | -0.92 | -0.09 | -1.00 | -0.12* | -0.74 | -0.67 | -0.31 | -0.43 |
| skai.talon_archer | -0.47 | -0.49 | -0.25 | -0.07 | -0.54 | +0.12 | -0.49 | -0.37 | -0.31 | +0.39 | -0.23 | +0.19 | · | -0.69 | -0.23 | -0.57 | -0.03 | -0.96 | -0.33 | -0.92 | +0.43 | -0.82 | -0.33 | -0.58 | -0.53 |
| skai.thunderhead | +1.00 | +1.00 | +0.45 | +0.70 | +1.00 | +1.00 | +1.00 | +1.00 | +0.71 | +0.51 | -1.00 | +1.00 | +0.72 | · | +0.81 | +1.00 | +1.00 | -0.79 | +1.00 | +1.00 | +0.69 | +0.53 | -0.25 | +0.90 | +0.68 |
| skai.windrunner | -0.50 | -0.40 | -0.25 | -0.19 | -0.53 | -0.45 | -0.54 | -0.36 | -0.22 | +0.46 | +0.33 | +0.30 | +0.23 | -0.81 | · | -0.61 | -0.36 | -1.00 | -0.27 | -0.91 | +0.42 | -0.80 | -0.42 | -0.59 | -0.59 |
| water.grasper | -0.30 | +0.82 | -0.18 | +0.57 | -0.50 | -0.44 | -0.48 | -0.23 | +0.50 | +0.28 | -1.00 | -0.15* | +0.57 | -1.00 | +0.60 | · | -0.35 | -1.00 | +0.54 | +0.52 | +0.45 | -0.41 | -0.25 | -0.45 | -0.50 |
| water.ink_lobber | +0.50 | +0.32* | -0.07 | +0.11 | -0.55 | +0.00 | +0.70 | +0.15* | -0.08* | +0.31 | -1.00 | +0.37 | +0.35 | -1.00 | +0.36 | +0.29 | · | -0.80 | +0.39 | -0.90 | +0.58 | -0.59 | -0.49 | -0.18* | -0.16* |
| water.leviathan | +0.93 | +0.83 | +0.75 | +0.95 | +0.72 | +0.78 | +0.99 | +0.81 | +0.93 | +0.81 | +0.91 | +0.96 | +0.98 | +0.79 | +1.00 | +1.00 | +0.80 | · | +0.96 | -0.68 | +0.98 | +0.75 | +0.91 | +0.86 | +0.91 |
| water.reef_runner | -0.44 | -0.23 | +0.23 | +0.06* | -0.56 | -0.23* | -0.53 | -0.42 | -0.07 | +0.53 | -1.00 | +0.09 | +0.29 | -1.00 | +0.22 | -0.55 | -0.44 | -0.95 | · | -0.94 | +0.43 | -0.79 | -0.25 | -0.55 | -0.54 |
| water.shellback | -0.64 | +1.00 | +0.73 | +1.00 | +1.00 | +0.97 | -0.56 | +1.00 | +0.99 | +0.80 | U | +1.00 | +0.99 | -1.00 | +1.00 | -0.51 | +1.00 | +0.61 | +0.98 | · | +0.97 | +0.60 | S | -0.62 | +0.26 |
| water.spoutling | -0.39 | +0.26 | -0.55 | -0.46 | -0.46 | -0.59 | -0.47 | -0.36 | -0.49 | -0.25 | -0.13* | -0.33* | -0.44 | -0.75 | -0.39 | -0.49 | -0.65 | -0.98 | -0.47 | -0.88 | · | -0.72 | -0.46 | -0.53 | -0.50 |
| water_ai_mix | -0.02 | +0.91 | -0.07 | +0.76 | +0.67 | +0.62 | -0.03* | +0.59 | +0.71 | +0.51 | +0.63 | +0.64 | +0.75 | -0.41 | +0.80 | +0.30 | +0.59 | -0.79 | +0.77 | -0.66 | +0.72 | · | +0.69 | +0.14 | -0.09* |
| skai_ai_mix | +0.25 | +0.25 | -0.24 | +0.32 | +0.25 | +0.25 | +0.25 | +0.25 | -0.09* | +0.25 | -0.41 | +0.50 | +0.34 | +0.25 | +0.42 | +0.25 | +0.25 | -0.91 | +0.25 | S | +0.57 | -0.68 | · | -0.30 | -0.37 |
| earth_ai_mix | +0.38 | +0.86 | -0.44 | +0.56 | +0.09 | +0.18 | +0.15 | +0.24 | +0.46 | +0.15 | -0.64 | +0.21 | +0.56 | -0.82 | +0.60 | +0.48 | -0.23* | -0.86 | +0.59 | +0.61 | +0.50 | -0.26 | +0.32 | · | +0.27 |
| fire_ai_mix | +0.34 | +0.78 | -0.13 | +0.49 | -0.33 | -0.03* | +0.22 | +0.18 | +0.47 | +0.17 | +0.38 | +0.37 | +0.55 | -0.62 | +0.56 | +0.42 | -0.31* | -0.86 | +0.53 | -0.10 | +0.51 | -0.40* | +0.32 | -0.25 | · |

Cell (row, column) is the row's value left minus the column's, from the fight with the row in seat 0 and the column in seat 1. S stalemate, U unresolved, - mismatch, `*` the two seats of the pair disagree on the winner, · the diagonal.

## HQ floor (Rooted >= 15.0 s against 30 supply)

| Attacker | Army | Count | Defender HQ | State | Time to kill | Result |
| --- | --- | ---: | --- | --- | ---: | --- |
| earth | earth.bruiser | 15 | earth.titan | uprooted | 19.5 s | reported |
| earth | earth.bruiser | 15 | earth.titan | rooted | 22.1 s | PASS |
| earth | earth.bruiser | 15 | fire.f_hq | uprooted | 11.4 s | reported |
| earth | earth.bruiser | 15 | fire.f_hq | rooted | 17.9 s | PASS |
| earth | earth.bruiser | 15 | skai.great_aerie | uprooted | 10.8 s | reported |
| earth | earth.bruiser | 15 | skai.great_aerie | rooted | 16.8 s | PASS |
| earth | earth.bruiser | 15 | water.grand_shell | uprooted | 12.9 s | reported |
| earth | earth.bruiser | 15 | water.grand_shell | rooted | 20.6 s | PASS |
| earth | earth.guardian | 10 | earth.titan | uprooted | 63.4 s | reported |
| earth | earth.guardian | 10 | earth.titan | rooted | 67.2 s | PASS |
| earth | earth.guardian | 10 | fire.f_hq | uprooted | 36.2 s | reported |
| earth | earth.guardian | 10 | fire.f_hq | rooted | 54.0 s | PASS |
| earth | earth.guardian | 10 | skai.great_aerie | uprooted | 34.2 s | reported |
| earth | earth.guardian | 10 | skai.great_aerie | rooted | 50.6 s | PASS |
| earth | earth.guardian | 10 | water.grand_shell | uprooted | 40.7 s | reported |
| earth | earth.guardian | 10 | water.grand_shell | rooted | 65.1 s | PASS |
| earth | earth.lancer | 15 | earth.titan | uprooted | 12.9 s | reported |
| earth | earth.lancer | 15 | earth.titan | rooted | 25.5 s | PASS |
| earth | earth.lancer | 15 | fire.f_hq | uprooted | 7.6 s | reported |
| earth | earth.lancer | 15 | fire.f_hq | rooted | 20.7 s | PASS |
| earth | earth.lancer | 15 | skai.great_aerie | uprooted | 7.3 s | reported |
| earth | earth.lancer | 15 | skai.great_aerie | rooted | 19.5 s | PASS |
| earth | earth.lancer | 15 | water.grand_shell | uprooted | 8.7 s | reported |
| earth | earth.lancer | 15 | water.grand_shell | rooted | 24.0 s | PASS |
| earth | earth.quarrier | 30 | earth.titan | uprooted | 44.5 s | reported |
| earth | earth.quarrier | 30 | earth.titan | rooted | 54.9 s | PASS |
| earth | earth.quarrier | 30 | fire.f_hq | uprooted | 25.8 s | reported |
| earth | earth.quarrier | 30 | fire.f_hq | rooted | 44.2 s | PASS |
| earth | earth.quarrier | 30 | skai.great_aerie | uprooted | 24.2 s | reported |
| earth | earth.quarrier | 30 | skai.great_aerie | rooted | 39.0 s | PASS |
| earth | earth.quarrier | 30 | water.grand_shell | uprooted | 28.0 s | reported |
| earth | earth.quarrier | 30 | water.grand_shell | rooted | 48.8 s | PASS |
| earth | earth.sentinel | 15 | earth.titan | uprooted | 31.8 s | reported |
| earth | earth.sentinel | 15 | earth.titan | rooted | 37.0 s | PASS |
| earth | earth.sentinel | 15 | fire.f_hq | uprooted | 18.4 s | reported |
| earth | earth.sentinel | 15 | fire.f_hq | rooted | 29.5 s | PASS |
| earth | earth.sentinel | 15 | skai.great_aerie | uprooted | 17.1 s | reported |
| earth | earth.sentinel | 15 | skai.great_aerie | rooted | 26.4 s | PASS |
| earth | earth.sentinel | 15 | water.grand_shell | uprooted | 20.4 s | reported |
| earth | earth.sentinel | 15 | water.grand_shell | rooted | 33.0 s | PASS |
| earth | earth.siege_beast | 7 | earth.titan | uprooted | 24.5 s | reported |
| earth | earth.siege_beast | 7 | earth.titan | rooted | 35.0 s | PASS |
| earth | earth.siege_beast | 7 | fire.f_hq | uprooted | 17.5 s | reported |
| earth | earth.siege_beast | 7 | fire.f_hq | rooted | 28.0 s | PASS |
| earth | earth.siege_beast | 7 | skai.great_aerie | uprooted | 14.0 s | reported |
| earth | earth.siege_beast | 7 | skai.great_aerie | rooted | 24.5 s | PASS |
| earth | earth.siege_beast | 7 | water.grand_shell | uprooted | 17.5 s | reported |
| earth | earth.siege_beast | 7 | water.grand_shell | rooted | 31.5 s | PASS |
| earth | earth_ai_mix | 13 | earth.titan | uprooted | 22.1 s | reported |
| earth | earth_ai_mix | 13 | earth.titan | rooted | 27.0 s | PASS |
| earth | earth_ai_mix | 13 | fire.f_hq | uprooted | 13.2 s | reported |
| earth | earth_ai_mix | 13 | fire.f_hq | rooted | 21.7 s | PASS |
| earth | earth_ai_mix | 13 | skai.great_aerie | uprooted | 12.6 s | reported |
| earth | earth_ai_mix | 13 | skai.great_aerie | rooted | 20.3 s | PASS |
| earth | earth_ai_mix | 13 | water.grand_shell | uprooted | 14.8 s | reported |
| earth | earth_ai_mix | 13 | water.grand_shell | rooted | 25.0 s | PASS |
| fire | fire.f_artillery | 10 | earth.titan | uprooted | 24.0 s | reported |
| fire | fire.f_artillery | 10 | earth.titan | rooted | 27.3 s | PASS |
| fire | fire.f_artillery | 10 | fire.f_hq | uprooted | 13.7 s | reported |
| fire | fire.f_artillery | 10 | fire.f_hq | rooted | 22.7 s | PASS |
| fire | fire.f_artillery | 10 | skai.great_aerie | uprooted | 12.7 s | reported |
| fire | fire.f_artillery | 10 | skai.great_aerie | rooted | 21.5 s | PASS |
| fire | fire.f_artillery | 10 | water.grand_shell | uprooted | 15.8 s | reported |
| fire | fire.f_artillery | 10 | water.grand_shell | rooted | 27.1 s | PASS |
| fire | fire.f_brawler | 15 | earth.titan | uprooted | 22.9 s | reported |
| fire | fire.f_brawler | 15 | earth.titan | rooted | 26.9 s | PASS |
| fire | fire.f_brawler | 15 | fire.f_hq | uprooted | 13.3 s | reported |
| fire | fire.f_brawler | 15 | fire.f_hq | rooted | 21.6 s | PASS |
| fire | fire.f_brawler | 15 | skai.great_aerie | uprooted | 12.6 s | reported |
| fire | fire.f_brawler | 15 | skai.great_aerie | rooted | 19.8 s | PASS |
| fire | fire.f_brawler | 15 | water.grand_shell | uprooted | 15.0 s | reported |
| fire | fire.f_brawler | 15 | water.grand_shell | rooted | 24.8 s | PASS |
| fire | fire.f_capstone | 7 | earth.titan | uprooted | 25.6 s | reported |
| fire | fire.f_capstone | 7 | earth.titan | rooted | 30.5 s | PASS |
| fire | fire.f_capstone | 7 | fire.f_hq | uprooted | 16.0 s | reported |
| fire | fire.f_capstone | 7 | fire.f_hq | rooted | 24.4 s | PASS |
| fire | fire.f_capstone | 7 | skai.great_aerie | uprooted | 14.3 s | reported |
| fire | fire.f_capstone | 7 | skai.great_aerie | rooted | 22.8 s | PASS |
| fire | fire.f_capstone | 7 | water.grand_shell | uprooted | 17.7 s | reported |
| fire | fire.f_capstone | 7 | water.grand_shell | rooted | 28.3 s | PASS |
| fire | fire.f_core | 15 | earth.titan | uprooted | 28.2 s | reported |
| fire | fire.f_core | 15 | earth.titan | rooted | 32.7 s | PASS |
| fire | fire.f_core | 15 | fire.f_hq | uprooted | 16.2 s | reported |
| fire | fire.f_core | 15 | fire.f_hq | rooted | 25.7 s | PASS |
| fire | fire.f_core | 15 | skai.great_aerie | uprooted | 15.3 s | reported |
| fire | fire.f_core | 15 | skai.great_aerie | rooted | 23.4 s | PASS |
| fire | fire.f_core | 15 | water.grand_shell | uprooted | 18.1 s | reported |
| fire | fire.f_core | 15 | water.grand_shell | rooted | 28.9 s | PASS |
| fire | fire.f_flak | 15 | earth.titan | uprooted | 15.7 s | reported |
| fire | fire.f_flak | 15 | earth.titan | rooted | 22.4 s | PASS |
| fire | fire.f_flak | 15 | fire.f_hq | uprooted | 9.1 s | reported |
| fire | fire.f_flak | 15 | fire.f_hq | rooted | 18.1 s | PASS |
| fire | fire.f_flak | 15 | skai.great_aerie | uprooted | 8.6 s | reported |
| fire | fire.f_flak | 15 | skai.great_aerie | rooted | 17.4 s | PASS |
| fire | fire.f_flak | 15 | water.grand_shell | uprooted | 10.2 s | reported |
| fire | fire.f_flak | 15 | water.grand_shell | rooted | 21.3 s | PASS |
| fire | fire.f_worker | 30 | earth.titan | uprooted | 44.1 s | reported |
| fire | fire.f_worker | 30 | earth.titan | rooted | 57.2 s | PASS |
| fire | fire.f_worker | 30 | fire.f_hq | uprooted | 25.5 s | reported |
| fire | fire.f_worker | 30 | fire.f_hq | rooted | 43.6 s | PASS |
| fire | fire.f_worker | 30 | skai.great_aerie | uprooted | 23.8 s | reported |
| fire | fire.f_worker | 30 | skai.great_aerie | rooted | 38.4 s | PASS |
| fire | fire.f_worker | 30 | water.grand_shell | uprooted | 27.8 s | reported |
| fire | fire.f_worker | 30 | water.grand_shell | rooted | 48.3 s | PASS |
| fire | fire_ai_mix | 13 | earth.titan | uprooted | 24.3 s | reported |
| fire | fire_ai_mix | 13 | earth.titan | rooted | 30.9 s | PASS |
| fire | fire_ai_mix | 13 | fire.f_hq | uprooted | 14.4 s | reported |
| fire | fire_ai_mix | 13 | fire.f_hq | rooted | 24.9 s | PASS |
| fire | fire_ai_mix | 13 | skai.great_aerie | uprooted | 13.4 s | reported |
| fire | fire_ai_mix | 13 | skai.great_aerie | rooted | 22.5 s | PASS |
| fire | fire_ai_mix | 13 | water.grand_shell | uprooted | 16.1 s | reported |
| fire | fire_ai_mix | 13 | water.grand_shell | rooted | 28.6 s | PASS |
| skai | skai.fledgling | 30 | earth.titan | uprooted | 39.2 s | reported |
| skai | skai.fledgling | 30 | earth.titan | rooted | 55.3 s | PASS |
| skai | skai.fledgling | 30 | fire.f_hq | uprooted | 22.3 s | reported |
| skai | skai.fledgling | 30 | fire.f_hq | rooted | 39.7 s | PASS |
| skai | skai.fledgling | 30 | skai.great_aerie | uprooted | 20.6 s | reported |
| skai | skai.fledgling | 30 | skai.great_aerie | rooted | 35.2 s | PASS |
| skai | skai.fledgling | 30 | water.grand_shell | uprooted | 26.3 s | reported |
| skai | skai.fledgling | 30 | water.grand_shell | rooted | 48.3 s | PASS |
| skai | skai.roc_rider | 10 | earth.titan | uprooted | 31.3 s | reported |
| skai | skai.roc_rider | 10 | earth.titan | rooted | 35.3 s | PASS |
| skai | skai.roc_rider | 10 | fire.f_hq | uprooted | 18.1 s | reported |
| skai | skai.roc_rider | 10 | fire.f_hq | rooted | 28.1 s | PASS |
| skai | skai.roc_rider | 10 | skai.great_aerie | uprooted | 16.9 s | reported |
| skai | skai.roc_rider | 10 | skai.great_aerie | rooted | 25.3 s | PASS |
| skai | skai.roc_rider | 10 | water.grand_shell | uprooted | 20.4 s | reported |
| skai | skai.roc_rider | 10 | water.grand_shell | rooted | 32.6 s | PASS |
| skai | skai.stormcaller | 10 | earth.titan | uprooted | 25.9 s | reported |
| skai | skai.stormcaller | 10 | earth.titan | rooted | 15.2 s | PASS |
| skai | skai.stormcaller | 10 | fire.f_hq | uprooted | 15.2 s | reported |
| skai | skai.stormcaller | 10 | fire.f_hq | rooted | 12.5 s | FAIL |
| skai | skai.stormcaller | 10 | skai.great_aerie | uprooted | 14.6 s | reported |
| skai | skai.stormcaller | 10 | skai.great_aerie | rooted | 11.0 s | FAIL |
| skai | skai.stormcaller | 10 | water.grand_shell | uprooted | 17.7 s | reported |
| skai | skai.stormcaller | 10 | water.grand_shell | rooted | 13.5 s | FAIL |
| skai | skai.talon_archer | 15 | earth.titan | uprooted | 31.4 s | reported |
| skai | skai.talon_archer | 15 | earth.titan | rooted | 37.4 s | PASS |
| skai | skai.talon_archer | 15 | fire.f_hq | uprooted | 17.9 s | reported |
| skai | skai.talon_archer | 15 | fire.f_hq | rooted | 29.5 s | PASS |
| skai | skai.talon_archer | 15 | skai.great_aerie | uprooted | 16.8 s | reported |
| skai | skai.talon_archer | 15 | skai.great_aerie | rooted | 26.3 s | PASS |
| skai | skai.talon_archer | 15 | water.grand_shell | uprooted | 20.2 s | reported |
| skai | skai.talon_archer | 15 | water.grand_shell | rooted | 33.3 s | PASS |
| skai | skai.thunderhead | 7 | earth.titan | uprooted | 20.2 s | reported |
| skai | skai.thunderhead | 7 | earth.titan | rooted | 12.6 s | FAIL |
| skai | skai.thunderhead | 7 | fire.f_hq | uprooted | 12.7 s | reported |
| skai | skai.thunderhead | 7 | fire.f_hq | rooted | 10.0 s | FAIL |
| skai | skai.thunderhead | 7 | skai.great_aerie | uprooted | 10.7 s | reported |
| skai | skai.thunderhead | 7 | skai.great_aerie | rooted | 8.4 s | FAIL |
| skai | skai.thunderhead | 7 | water.grand_shell | uprooted | 13.2 s | reported |
| skai | skai.thunderhead | 7 | water.grand_shell | rooted | 10.4 s | FAIL |
| skai | skai.windrunner | 30 | earth.titan | uprooted | 17.1 s | reported |
| skai | skai.windrunner | 30 | earth.titan | rooted | 18.9 s | PASS |
| skai | skai.windrunner | 30 | fire.f_hq | uprooted | 9.8 s | reported |
| skai | skai.windrunner | 30 | fire.f_hq | rooted | 15.2 s | PASS |
| skai | skai.windrunner | 30 | skai.great_aerie | uprooted | 9.2 s | reported |
| skai | skai.windrunner | 30 | skai.great_aerie | rooted | 13.9 s | FAIL |
| skai | skai.windrunner | 30 | water.grand_shell | uprooted | 11.0 s | reported |
| skai | skai.windrunner | 30 | water.grand_shell | rooted | 16.8 s | PASS |
| skai | skai_ai_mix | 14 | earth.titan | uprooted | 27.9 s | reported |
| skai | skai_ai_mix | 14 | earth.titan | rooted | 27.3 s | PASS |
| skai | skai_ai_mix | 14 | fire.f_hq | uprooted | 17.2 s | reported |
| skai | skai_ai_mix | 14 | fire.f_hq | rooted | 21.5 s | PASS |
| skai | skai_ai_mix | 14 | skai.great_aerie | uprooted | 15.5 s | reported |
| skai | skai_ai_mix | 14 | skai.great_aerie | rooted | 20.0 s | PASS |
| skai | skai_ai_mix | 14 | water.grand_shell | uprooted | 18.9 s | reported |
| skai | skai_ai_mix | 14 | water.grand_shell | rooted | 25.0 s | PASS |
| water | water.grasper | 15 | earth.titan | uprooted | 21.3 s | reported |
| water | water.grasper | 15 | earth.titan | rooted | 23.6 s | PASS |
| water | water.grasper | 15 | fire.f_hq | uprooted | 12.5 s | reported |
| water | water.grasper | 15 | fire.f_hq | rooted | 18.9 s | PASS |
| water | water.grasper | 15 | skai.great_aerie | uprooted | 11.9 s | reported |
| water | water.grasper | 15 | skai.great_aerie | rooted | 17.4 s | PASS |
| water | water.grasper | 15 | water.grand_shell | uprooted | 14.0 s | reported |
| water | water.grasper | 15 | water.grand_shell | rooted | 21.5 s | PASS |
| water | water.ink_lobber | 15 | earth.titan | uprooted | 13.9 s | reported |
| water | water.ink_lobber | 15 | earth.titan | rooted | 9.0 s | FAIL |
| water | water.ink_lobber | 15 | fire.f_hq | uprooted | 9.0 s | reported |
| water | water.ink_lobber | 15 | fire.f_hq | rooted | 6.6 s | FAIL |
| water | water.ink_lobber | 15 | skai.great_aerie | uprooted | 7.8 s | reported |
| water | water.ink_lobber | 15 | skai.great_aerie | rooted | 6.6 s | FAIL |
| water | water.ink_lobber | 15 | water.grand_shell | uprooted | 9.7 s | reported |
| water | water.ink_lobber | 15 | water.grand_shell | rooted | 7.6 s | FAIL |
| water | water.leviathan | 7 | earth.titan | uprooted | 9.0 s | reported |
| water | water.leviathan | 7 | earth.titan | rooted | 3.0 s | FAIL |
| water | water.leviathan | 7 | fire.f_hq | uprooted | 6.0 s | reported |
| water | water.leviathan | 7 | fire.f_hq | rooted | 3.0 s | FAIL |
| water | water.leviathan | 7 | skai.great_aerie | uprooted | 6.0 s | reported |
| water | water.leviathan | 7 | skai.great_aerie | rooted | 3.0 s | FAIL |
| water | water.leviathan | 7 | water.grand_shell | uprooted | 9.0 s | reported |
| water | water.leviathan | 7 | water.grand_shell | rooted | 3.0 s | FAIL |
| water | water.reef_runner | 30 | earth.titan | uprooted | 17.4 s | reported |
| water | water.reef_runner | 30 | earth.titan | rooted | 19.1 s | PASS |
| water | water.reef_runner | 30 | fire.f_hq | uprooted | 10.2 s | reported |
| water | water.reef_runner | 30 | fire.f_hq | rooted | 15.5 s | PASS |
| water | water.reef_runner | 30 | skai.great_aerie | uprooted | 9.6 s | reported |
| water | water.reef_runner | 30 | skai.great_aerie | rooted | 14.2 s | FAIL |
| water | water.reef_runner | 30 | water.grand_shell | uprooted | 11.4 s | reported |
| water | water.reef_runner | 30 | water.grand_shell | rooted | 17.3 s | PASS |
| water | water.shellback | 10 | earth.titan | uprooted | 38.9 s | reported |
| water | water.shellback | 10 | earth.titan | rooted | 41.1 s | PASS |
| water | water.shellback | 10 | fire.f_hq | uprooted | 22.7 s | reported |
| water | water.shellback | 10 | fire.f_hq | rooted | 33.1 s | PASS |
| water | water.shellback | 10 | skai.great_aerie | uprooted | 21.3 s | reported |
| water | water.shellback | 10 | skai.great_aerie | rooted | 31.3 s | PASS |
| water | water.shellback | 10 | water.grand_shell | uprooted | 25.3 s | reported |
| water | water.shellback | 10 | water.grand_shell | rooted | 38.7 s | PASS |
| water | water.spoutling | 15 | earth.titan | uprooted | 19.0 s | reported |
| water | water.spoutling | 15 | earth.titan | rooted | 69.7 s | PASS |
| water | water.spoutling | 15 | fire.f_hq | uprooted | 11.0 s | reported |
| water | water.spoutling | 15 | fire.f_hq | rooted | 53.6 s | PASS |
| water | water.spoutling | 15 | skai.great_aerie | uprooted | 10.4 s | reported |
| water | water.spoutling | 15 | skai.great_aerie | rooted | 44.8 s | PASS |
| water | water.spoutling | 15 | water.grand_shell | uprooted | 12.4 s | reported |
| water | water.spoutling | 15 | water.grand_shell | rooted | 58.9 s | PASS |
| water | water.tender | 30 | earth.titan | uprooted | 44.5 s | reported |
| water | water.tender | 30 | earth.titan | rooted | 57.8 s | PASS |
| water | water.tender | 30 | fire.f_hq | uprooted | 25.8 s | reported |
| water | water.tender | 30 | fire.f_hq | rooted | 44.2 s | PASS |
| water | water.tender | 30 | skai.great_aerie | uprooted | 24.2 s | reported |
| water | water.tender | 30 | skai.great_aerie | rooted | 39.0 s | PASS |
| water | water.tender | 30 | water.grand_shell | uprooted | 28.0 s | reported |
| water | water.tender | 30 | water.grand_shell | rooted | 48.8 s | PASS |
| water | water_ai_mix | 12 | earth.titan | uprooted | 24.0 s | reported |
| water | water_ai_mix | 12 | earth.titan | rooted | 25.9 s | PASS |
| water | water_ai_mix | 12 | fire.f_hq | uprooted | 15.9 s | reported |
| water | water_ai_mix | 12 | fire.f_hq | rooted | 21.0 s | PASS |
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
| fire.f_artillery | (no entry) | - | missing |
| fire.f_brawler | (no entry) | - | missing |
| fire.f_capstone | (no entry) | - | missing |
| fire.f_core | (no entry) | - | missing |
| fire.f_flak | (no entry) | - | missing |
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
| earth.siege_beast | fire.f_brawler (left 0.65) | skai.roc_rider (their left 1.00) |
| fire.f_artillery | water.spoutling (left 0.57) | skai.roc_rider (their left 1.00) |
| fire.f_brawler | earth.guardian (left 0.82) | skai.roc_rider (their left 1.00) |
| fire.f_capstone | fire.f_brawler (left 0.50) | skai.roc_rider (their left 1.00) |
| fire.f_core | water.spoutling (left 0.52) | water.shellback (their left 0.98) |
| fire.f_flak | earth.guardian (left 0.59) | water.leviathan (their left 0.79) |
| skai.roc_rider | earth.bruiser (left 1.00) | water.leviathan (their left 0.91) |
| skai.stormcaller | fire.f_brawler (left 0.23) | water.shellback (their left 1.00) |
| skai.talon_archer | water.spoutling (left 0.44) | water.leviathan (their left 0.97) |
| skai.thunderhead | earth.bruiser (left 1.00) | skai.roc_rider (their left 1.00) |
| skai.windrunner | fire.f_flak (left 0.44) | water.leviathan (their left 1.00) |
| water.grasper | earth.guardian (left 0.83) | skai.roc_rider (their left 1.00) |
| water.ink_lobber | fire.f_brawler (left 0.62) | skai.roc_rider (their left 1.00) |
| water.leviathan | skai.windrunner (left 1.00) | water.shellback (their left 0.64) |
| water.reef_runner | fire.f_flak (left 0.51) | skai.roc_rider (their left 1.00) |
| water.shellback | skai.stormcaller (left 1.00) | skai.thunderhead (their left 1.00) |
| water.spoutling | earth.guardian (left 0.18) | water.leviathan (their left 0.98) |

## Stalemates, unresolved fights and seat splits

A seat split means the two seat orders of a pair have different winners. On high_ground and flooded the seats are not symmetric by design, so splits there show terrain at work, not seat bias. A `no_damage` stalemate counts only damage events; when shots absorbed by a shield dome fell inside the idle window the stalemate is `dome_absorbed` instead.

| Fight | Finding | Reason |
| --- | --- | --- |
| flat/750/earth.bruiser/fire.f_artillery | seat split (earth.bruiser wins this order, fire.f_artillery wins the swapped order) | eliminated |
| flat/750/earth.guardian/fire.f_capstone | seat split (earth.guardian wins this order, fire.f_capstone wins the swapped order) | eliminated |
| flat/750/earth.guardian/water.ink_lobber | seat split (earth.guardian wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/750/earth.sentinel/skai.roc_rider | seat split (earth.sentinel wins this order, skai.roc_rider wins the swapped order) | eliminated |
| flat/750/fire.f_artillery/fire.f_capstone | seat split (fire.f_capstone wins this order, fire.f_artillery wins the swapped order) | eliminated |
| flat/750/fire.f_capstone/water.ink_lobber | seat split (water.ink_lobber wins this order, fire.f_capstone wins the swapped order) | eliminated |
| flat/750/fire.f_flak/skai_ai_mix | seat split (skai_ai_mix wins this order, fire.f_flak wins the swapped order) | eliminated |
| flat/750/skai.roc_rider/water.shellback | stalemate | dome_absorbed |
| flat/750/water.shellback/skai.roc_rider | stalemate | dome_absorbed |
| flat/750/water.ink_lobber/water.reef_runner | seat split (water.reef_runner wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/750/water.ink_lobber/water.spoutling | seat split (water.spoutling wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/750/water.shellback/skai_ai_mix | stalemate | dome_absorbed |
| flat/750/skai_ai_mix/water.shellback | stalemate | dome_absorbed |
| flat/1500/earth.bruiser/fire.f_capstone | seat split (earth.bruiser wins this order, fire.f_capstone wins the swapped order) | eliminated |
| flat/1500/earth.guardian/fire.f_capstone | seat split (earth.guardian wins this order, fire.f_capstone wins the swapped order) | eliminated |
| flat/1500/earth.guardian/water.ink_lobber | seat split (earth.guardian wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/1500/earth.lancer/earth.sentinel | seat split (earth.lancer wins this order, earth.sentinel wins the swapped order) | eliminated |
| flat/1500/earth.sentinel/water.reef_runner | seat split (earth.sentinel wins this order, water.reef_runner wins the swapped order) | eliminated |
| flat/1500/fire.f_artillery/fire.f_capstone | seat split (fire.f_artillery wins this order, fire.f_capstone wins the swapped order) | eliminated |
| flat/1500/fire.f_artillery/water.reef_runner | seat split (water.reef_runner wins this order, fire.f_artillery wins the swapped order) | eliminated |
| flat/1500/fire.f_artillery/fire_ai_mix | seat split (fire_ai_mix wins this order, fire.f_artillery wins the swapped order) | eliminated |
| flat/1500/fire.f_brawler/water_ai_mix | seat split (water_ai_mix wins this order, fire.f_brawler wins the swapped order) | eliminated |
| flat/1500/fire.f_capstone/water.ink_lobber | seat split (fire.f_capstone wins this order, water.ink_lobber wins the swapped order) | eliminated |
| flat/1500/fire.f_core/water.ink_lobber | seat split (water.ink_lobber wins this order, fire.f_core wins the swapped order) | eliminated |
| flat/1500/fire.f_core/skai_ai_mix | seat split (skai_ai_mix wins this order, fire.f_core wins the swapped order) | eliminated |
| flat/1500/fire.f_flak/skai.stormcaller | seat split (skai.stormcaller wins this order, fire.f_flak wins the swapped order) | eliminated |
| flat/1500/skai.roc_rider/water.shellback | stalemate | dome_absorbed |
| flat/1500/water.shellback/skai.roc_rider | unresolved | time_cap |
| flat/1500/skai.roc_rider/water.spoutling | seat split (water.spoutling wins this order, skai.roc_rider wins the swapped order) | eliminated |
| flat/1500/skai.stormcaller/water.grasper | seat split (water.grasper wins this order, skai.stormcaller wins the swapped order) | eliminated |
| flat/1500/skai.stormcaller/water.spoutling | seat split (water.spoutling wins this order, skai.stormcaller wins the swapped order) | eliminated |
| flat/1500/earth_ai_mix/water.ink_lobber | seat split (water.ink_lobber wins this order, earth_ai_mix wins the swapped order) | eliminated |
| flat/1500/fire_ai_mix/water.ink_lobber | seat split (water.ink_lobber wins this order, fire_ai_mix wins the swapped order) | eliminated |
| flat/1500/water.shellback/skai_ai_mix | stalemate | dome_absorbed |
| flat/1500/skai_ai_mix/water.shellback | stalemate | dome_absorbed |
| flat/1500/fire_ai_mix/water_ai_mix | seat split (water_ai_mix wins this order, fire_ai_mix wins the swapped order) | eliminated |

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
| flat/750/earth.bruiser/fire.f_artillery | seat0 | eliminated | 20.5 | 0.062 | 0.000 | 750/760 |
| flat/750/fire.f_artillery/earth.bruiser | seat0 | eliminated | 19.9 | 0.084 | 0.000 | 760/750 |
| flat/750/earth.bruiser/fire.f_brawler | seat0 | eliminated | 21.1 | 0.202 | 0.000 | 750/750 |
| flat/750/fire.f_brawler/earth.bruiser | seat1 | eliminated | 23.8 | 0.000 | 0.092 | 750/750 |
| flat/750/earth.bruiser/fire.f_capstone | seat0 | eliminated | 18.5 | 0.197 | 0.000 | 750/760 |
| flat/750/fire.f_capstone/earth.bruiser | seat1 | eliminated | 18.6 | 0.000 | 0.299 | 760/750 |
| flat/750/earth.bruiser/fire.f_core | seat0 | eliminated | 43.5 | 0.058 | 0.000 | 750/800 |
| flat/750/fire.f_core/earth.bruiser | seat1 | eliminated | 33.0 | 0.000 | 0.191 | 800/750 |
| flat/750/earth.bruiser/fire.f_flak | seat1 | eliminated | 23.9 | 0.000 | 0.247 | 750/750 |
| flat/750/fire.f_flak/earth.bruiser | seat0 | eliminated | 23.1 | 0.263 | 0.000 | 750/750 |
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
| flat/750/earth.bruiser/fire_ai_mix | seat1 | eliminated | 11.0 | 0.000 | 0.815 | 750/1575 |
| flat/750/fire_ai_mix/earth.bruiser | seat0 | eliminated | 10.2 | 0.822 | 0.000 | 1575/750 |
| flat/750/earth.guardian/earth.lancer | seat1 | eliminated | 14.2 | 0.000 | 0.755 | 760/750 |
| flat/750/earth.lancer/earth.guardian | seat0 | eliminated | 14.2 | 0.763 | 0.000 | 750/760 |
| flat/750/earth.guardian/earth.sentinel | seat1 | eliminated | 41.7 | 0.000 | 0.351 | 760/800 |
| flat/750/earth.sentinel/earth.guardian | seat0 | eliminated | 39.7 | 0.375 | 0.000 | 800/760 |
| flat/750/earth.guardian/earth.siege_beast | seat1 | eliminated | 37.1 | 0.000 | 0.572 | 760/760 |
| flat/750/earth.siege_beast/earth.guardian | seat0 | eliminated | 40.6 | 0.529 | 0.000 | 760/760 |
| flat/750/earth.guardian/fire.f_artillery | seat0 | eliminated | 24.4 | 0.104 | 0.000 | 760/760 |
| flat/750/fire.f_artillery/earth.guardian | seat1 | eliminated | 24.2 | 0.000 | 0.284 | 760/760 |
| flat/750/earth.guardian/fire.f_brawler | seat1 | eliminated | 13.3 | 0.000 | 0.822 | 760/750 |
| flat/750/fire.f_brawler/earth.guardian | seat0 | eliminated | 13.2 | 0.828 | 0.000 | 750/760 |
| flat/750/earth.guardian/fire.f_capstone | seat0 | eliminated | 56.2 | 0.064 | 0.000 | 760/760 |
| flat/750/fire.f_capstone/earth.guardian | seat0 | eliminated | 52.7 | 0.023 | 0.000 | 760/760 |
| flat/750/earth.guardian/fire.f_core | seat1 | eliminated | 33.3 | 0.000 | 0.430 | 760/800 |
| flat/750/fire.f_core/earth.guardian | seat0 | eliminated | 30.4 | 0.452 | 0.000 | 800/760 |
| flat/750/earth.guardian/fire.f_flak | seat1 | eliminated | 19.1 | 0.000 | 0.551 | 760/750 |
| flat/750/fire.f_flak/earth.guardian | seat0 | eliminated | 19.1 | 0.582 | 0.000 | 750/760 |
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
| flat/750/earth.guardian/fire_ai_mix | seat1 | eliminated | 10.5 | 0.000 | 0.931 | 760/1575 |
| flat/750/fire_ai_mix/earth.guardian | seat0 | eliminated | 9.3 | 0.939 | 0.000 | 1575/760 |
| flat/750/earth.lancer/earth.sentinel | seat1 | eliminated | 24.5 | 0.000 | 0.154 | 750/800 |
| flat/750/earth.sentinel/earth.lancer | seat0 | eliminated | 28.2 | 0.067 | 0.000 | 800/750 |
| flat/750/earth.lancer/earth.siege_beast | seat0 | eliminated | 14.1 | 0.355 | 0.000 | 750/760 |
| flat/750/earth.siege_beast/earth.lancer | seat1 | eliminated | 14.7 | 0.000 | 0.314 | 760/750 |
| flat/750/earth.lancer/fire.f_artillery | seat0 | eliminated | 10.4 | 0.310 | 0.000 | 750/760 |
| flat/750/fire.f_artillery/earth.lancer | seat1 | eliminated | 9.8 | 0.000 | 0.260 | 760/750 |
| flat/750/earth.lancer/fire.f_brawler | seat0 | eliminated | 12.5 | 0.534 | 0.000 | 750/750 |
| flat/750/fire.f_brawler/earth.lancer | seat1 | eliminated | 12.4 | 0.000 | 0.518 | 750/750 |
| flat/750/earth.lancer/fire.f_capstone | seat0 | eliminated | 9.6 | 0.466 | 0.000 | 750/760 |
| flat/750/fire.f_capstone/earth.lancer | seat1 | eliminated | 9.5 | 0.000 | 0.548 | 760/750 |
| flat/750/earth.lancer/fire.f_core | seat1 | eliminated | 17.9 | 0.000 | 0.303 | 750/800 |
| flat/750/fire.f_core/earth.lancer | seat0 | eliminated | 17.5 | 0.355 | 0.000 | 800/750 |
| flat/750/earth.lancer/fire.f_flak | seat0 | eliminated | 15.6 | 0.406 | 0.000 | 750/750 |
| flat/750/fire.f_flak/earth.lancer | seat1 | eliminated | 15.8 | 0.000 | 0.459 | 750/750 |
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
| flat/750/earth.lancer/fire_ai_mix | seat1 | eliminated | 10.0 | 0.000 | 0.700 | 750/1575 |
| flat/750/fire_ai_mix/earth.lancer | seat0 | eliminated | 10.0 | 0.713 | 0.000 | 1575/750 |
| flat/750/earth.sentinel/earth.siege_beast | seat1 | eliminated | 33.6 | 0.000 | 0.281 | 800/760 |
| flat/750/earth.siege_beast/earth.sentinel | seat0 | eliminated | 33.6 | 0.271 | 0.000 | 760/800 |
| flat/750/earth.sentinel/fire.f_artillery | seat0 | eliminated | 10.5 | 0.280 | 0.000 | 800/760 |
| flat/750/fire.f_artillery/earth.sentinel | seat1 | eliminated | 10.3 | 0.000 | 0.324 | 760/800 |
| flat/750/earth.sentinel/fire.f_brawler | seat1 | eliminated | 24.6 | 0.000 | 0.185 | 800/750 |
| flat/750/fire.f_brawler/earth.sentinel | seat0 | eliminated | 33.8 | 0.011 | 0.000 | 750/800 |
| flat/750/earth.sentinel/fire.f_capstone | seat0 | eliminated | 22.3 | 0.142 | 0.000 | 800/760 |
| flat/750/fire.f_capstone/earth.sentinel | seat1 | eliminated | 21.8 | 0.000 | 0.167 | 760/800 |
| flat/750/earth.sentinel/fire.f_core | seat1 | eliminated | 22.1 | 0.000 | 0.215 | 800/800 |
| flat/750/fire.f_core/earth.sentinel | seat0 | eliminated | 22.7 | 0.150 | 0.000 | 800/800 |
| flat/750/earth.sentinel/fire.f_flak | seat0 | eliminated | 14.1 | 0.484 | 0.000 | 800/750 |
| flat/750/fire.f_flak/earth.sentinel | seat1 | eliminated | 13.8 | 0.000 | 0.501 | 750/800 |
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
| flat/750/earth.sentinel/fire_ai_mix | seat1 | eliminated | 10.0 | 0.000 | 0.840 | 800/1575 |
| flat/750/fire_ai_mix/earth.sentinel | seat0 | eliminated | 10.4 | 0.836 | 0.000 | 1575/800 |
| flat/750/earth.siege_beast/fire.f_artillery | seat0 | eliminated | 12.0 | 0.582 | 0.000 | 760/760 |
| flat/750/fire.f_artillery/earth.siege_beast | seat1 | eliminated | 13.3 | 0.000 | 0.511 | 760/760 |
| flat/750/earth.siege_beast/fire.f_brawler | seat0 | eliminated | 18.8 | 0.565 | 0.000 | 760/750 |
| flat/750/fire.f_brawler/earth.siege_beast | seat1 | eliminated | 19.3 | 0.000 | 0.574 | 750/760 |
| flat/750/earth.siege_beast/fire.f_capstone | seat0 | eliminated | 33.7 | 0.281 | 0.000 | 760/760 |
| flat/750/fire.f_capstone/earth.siege_beast | seat1 | eliminated | 33.7 | 0.000 | 0.281 | 760/760 |
| flat/750/earth.siege_beast/fire.f_core | seat0 | eliminated | 29.9 | 0.296 | 0.000 | 760/800 |
| flat/750/fire.f_core/earth.siege_beast | seat1 | eliminated | 29.9 | 0.000 | 0.308 | 800/760 |
| flat/750/earth.siege_beast/fire.f_flak | seat0 | eliminated | 23.0 | 0.170 | 0.000 | 760/750 |
| flat/750/fire.f_flak/earth.siege_beast | seat1 | eliminated | 23.1 | 0.000 | 0.125 | 750/760 |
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
| flat/750/earth.siege_beast/fire_ai_mix | seat1 | eliminated | 12.4 | 0.000 | 0.616 | 760/1575 |
| flat/750/fire_ai_mix/earth.siege_beast | seat0 | eliminated | 12.7 | 0.656 | 0.000 | 1575/760 |
| flat/750/fire.f_artillery/fire.f_brawler | seat0 | eliminated | 13.7 | 0.257 | 0.000 | 760/750 |
| flat/750/fire.f_brawler/fire.f_artillery | seat1 | eliminated | 19.6 | 0.000 | 0.072 | 750/760 |
| flat/750/fire.f_artillery/fire.f_capstone | seat1 | eliminated | 18.5 | 0.000 | 0.039 | 760/760 |
| flat/750/fire.f_capstone/fire.f_artillery | seat1 | eliminated | 14.0 | 0.000 | 0.056 | 760/760 |
| flat/750/fire.f_artillery/fire.f_core | seat1 | eliminated | 8.8 | 0.000 | 0.425 | 760/800 |
| flat/750/fire.f_core/fire.f_artillery | seat0 | eliminated | 9.1 | 0.375 | 0.000 | 800/760 |
| flat/750/fire.f_artillery/fire.f_flak | seat0 | eliminated | 11.0 | 0.263 | 0.000 | 760/750 |
| flat/750/fire.f_flak/fire.f_artillery | seat1 | eliminated | 16.9 | 0.000 | 0.037 | 750/760 |
| flat/750/fire.f_artillery/skai.roc_rider | seat1 | eliminated | 10.1 | 0.000 | 1.000 | 760/800 |
| flat/750/skai.roc_rider/fire.f_artillery | seat0 | eliminated | 15.2 | 1.000 | 0.000 | 800/760 |
| flat/750/fire.f_artillery/skai.stormcaller | seat0 | eliminated | 11.2 | 0.116 | 0.000 | 760/760 |
| flat/750/skai.stormcaller/fire.f_artillery | seat1 | eliminated | 7.7 | 0.000 | 0.355 | 760/760 |
| flat/750/fire.f_artillery/skai.talon_archer | seat1 | eliminated | 9.8 | 0.000 | 0.308 | 760/800 |
| flat/750/skai.talon_archer/fire.f_artillery | seat0 | eliminated | 11.4 | 0.267 | 0.000 | 800/760 |
| flat/750/fire.f_artillery/skai.thunderhead | seat1 | eliminated | 6.7 | 0.000 | 1.000 | 760/795 |
| flat/750/skai.thunderhead/fire.f_artillery | seat0 | eliminated | 4.3 | 1.000 | 0.000 | 795/760 |
| flat/750/fire.f_artillery/skai.windrunner | seat1 | eliminated | 11.9 | 0.000 | 0.100 | 760/750 |
| flat/750/skai.windrunner/fire.f_artillery | seat0 | eliminated | 10.6 | 0.020 | 0.000 | 750/760 |
| flat/750/fire.f_artillery/water.grasper | seat0 | eliminated | 13.8 | 0.029 | 0.000 | 760/800 |
| flat/750/water.grasper/fire.f_artillery | seat1 | eliminated | 13.6 | 0.000 | 0.218 | 800/760 |
| flat/750/fire.f_artillery/water.ink_lobber | seat1 | eliminated | 8.7 | 0.000 | 0.140 | 760/760 |
| flat/750/water.ink_lobber/fire.f_artillery | seat0 | eliminated | 9.8 | 0.140 | 0.000 | 760/760 |
| flat/750/fire.f_artillery/water.leviathan | seat1 | eliminated | 5.7 | 0.000 | 0.700 | 760/760 |
| flat/750/water.leviathan/fire.f_artillery | seat0 | eliminated | 6.2 | 0.700 | 0.000 | 760/760 |
| flat/750/fire.f_artillery/water.reef_runner | seat1 | eliminated | 12.1 | 0.000 | 0.082 | 760/750 |
| flat/750/water.reef_runner/fire.f_artillery | seat0 | eliminated | 10.3 | 0.236 | 0.000 | 750/760 |
| flat/750/fire.f_artillery/water.shellback | seat1 | eliminated | 16.3 | 0.000 | 0.857 | 760/700 |
| flat/750/water.shellback/fire.f_artillery | seat0 | eliminated | 17.1 | 0.807 | 0.000 | 700/760 |
| flat/750/fire.f_artillery/water.spoutling | seat0 | eliminated | 13.7 | 0.263 | 0.000 | 760/750 |
| flat/750/water.spoutling/fire.f_artillery | seat1 | eliminated | 10.8 | 0.000 | 0.395 | 750/760 |
| flat/750/fire.f_artillery/water_ai_mix | seat1 | eliminated | 11.1 | 0.000 | 0.577 | 760/790 |
| flat/750/water_ai_mix/fire.f_artillery | seat0 | eliminated | 10.2 | 0.726 | 0.000 | 790/760 |
| flat/750/fire.f_artillery/skai_ai_mix | seat1 | eliminated | 10.5 | 0.000 | 0.498 | 760/815 |
| flat/750/skai_ai_mix/fire.f_artillery | seat0 | eliminated | 10.8 | 0.411 | 0.000 | 815/760 |
| flat/750/fire.f_artillery/earth_ai_mix | seat1 | eliminated | 9.1 | 0.000 | 0.700 | 760/1600 |
| flat/750/earth_ai_mix/fire.f_artillery | seat0 | eliminated | 9.6 | 0.713 | 0.000 | 1600/760 |
| flat/750/fire.f_artillery/fire_ai_mix | seat1 | eliminated | 7.2 | 0.000 | 0.665 | 760/1575 |
| flat/750/fire_ai_mix/fire.f_artillery | seat0 | eliminated | 7.4 | 0.657 | 0.000 | 1575/760 |
| flat/750/fire.f_brawler/fire.f_capstone | seat1 | eliminated | 20.3 | 0.000 | 0.318 | 750/760 |
| flat/750/fire.f_capstone/fire.f_brawler | seat0 | eliminated | 16.3 | 0.424 | 0.000 | 760/750 |
| flat/750/fire.f_brawler/fire.f_core | seat0 | eliminated | 22.1 | 0.192 | 0.000 | 750/800 |
| flat/750/fire.f_core/fire.f_brawler | seat1 | eliminated | 25.6 | 0.000 | 0.058 | 800/750 |
| flat/750/fire.f_brawler/fire.f_flak | seat1 | eliminated | 16.8 | 0.000 | 0.138 | 750/750 |
| flat/750/fire.f_flak/fire.f_brawler | seat0 | eliminated | 20.9 | 0.103 | 0.000 | 750/750 |
| flat/750/fire.f_brawler/skai.roc_rider | seat1 | eliminated | 28.0 | 0.000 | 1.000 | 750/800 |
| flat/750/skai.roc_rider/fire.f_brawler | seat0 | eliminated | 26.8 | 1.000 | 0.000 | 800/750 |
| flat/750/fire.f_brawler/skai.stormcaller | seat0 | eliminated | 12.0 | 0.156 | 0.000 | 750/760 |
| flat/750/skai.stormcaller/fire.f_brawler | seat1 | eliminated | 12.7 | 0.000 | 0.141 | 760/750 |
| flat/750/fire.f_brawler/skai.talon_archer | seat0 | eliminated | 18.7 | 0.381 | 0.000 | 750/800 |
| flat/750/skai.talon_archer/fire.f_brawler | seat1 | eliminated | 17.8 | 0.000 | 0.396 | 800/750 |
| flat/750/fire.f_brawler/skai.thunderhead | seat1 | eliminated | 11.9 | 0.000 | 1.000 | 750/795 |
| flat/750/skai.thunderhead/fire.f_brawler | seat0 | eliminated | 11.8 | 1.000 | 0.000 | 795/750 |
| flat/750/fire.f_brawler/skai.windrunner | seat0 | eliminated | 14.8 | 0.443 | 0.000 | 750/750 |
| flat/750/skai.windrunner/fire.f_brawler | seat1 | eliminated | 14.0 | 0.000 | 0.461 | 750/750 |
| flat/750/fire.f_brawler/water.grasper | seat0 | eliminated | 19.7 | 0.111 | 0.000 | 750/800 |
| flat/750/water.grasper/fire.f_brawler | seat1 | eliminated | 19.8 | 0.000 | 0.156 | 800/750 |
| flat/750/fire.f_brawler/water.ink_lobber | seat1 | eliminated | 10.8 | 0.000 | 0.375 | 750/760 |
| flat/750/water.ink_lobber/fire.f_brawler | seat0 | eliminated | 10.9 | 0.512 | 0.000 | 760/750 |
| flat/750/fire.f_brawler/water.leviathan | seat1 | eliminated | 4.8 | 0.000 | 0.953 | 750/760 |
| flat/750/water.leviathan/fire.f_brawler | seat0 | eliminated | 5.0 | 0.938 | 0.000 | 760/750 |
| flat/750/fire.f_brawler/water.reef_runner | seat0 | eliminated | 16.1 | 0.406 | 0.000 | 750/750 |
| flat/750/water.reef_runner/fire.f_brawler | seat1 | eliminated | 16.9 | 0.000 | 0.350 | 750/750 |
| flat/750/fire.f_brawler/water.shellback | seat0 | eliminated | 17.9 | 0.620 | 0.000 | 750/700 |
| flat/750/water.shellback/fire.f_brawler | seat1 | eliminated | 18.1 | 0.000 | 0.620 | 700/750 |
| flat/750/fire.f_brawler/water.spoutling | seat0 | eliminated | 14.2 | 0.383 | 0.000 | 750/750 |
| flat/750/water.spoutling/fire.f_brawler | seat1 | eliminated | 14.5 | 0.000 | 0.364 | 750/750 |
| flat/750/fire.f_brawler/water_ai_mix | seat0 | eliminated | 27.3 | 0.033 | 0.000 | 750/790 |
| flat/750/water_ai_mix/fire.f_brawler | seat1 | eliminated | 23.7 | 0.000 | 0.089 | 790/750 |
| flat/750/fire.f_brawler/skai_ai_mix | seat1 | eliminated | 49.5 | 0.000 | 0.245 | 750/815 |
| flat/750/skai_ai_mix/fire.f_brawler | seat0 | eliminated | 47.7 | 0.245 | 0.000 | 815/750 |
| flat/750/fire.f_brawler/earth_ai_mix | seat1 | eliminated | 10.0 | 0.000 | 0.765 | 750/1600 |
| flat/750/earth_ai_mix/fire.f_brawler | seat0 | eliminated | 10.1 | 0.754 | 0.000 | 1600/750 |
| flat/750/fire.f_brawler/fire_ai_mix | seat1 | eliminated | 8.0 | 0.000 | 0.774 | 750/1575 |
| flat/750/fire_ai_mix/fire.f_brawler | seat0 | eliminated | 7.5 | 0.718 | 0.000 | 1575/750 |
| flat/750/fire.f_capstone/fire.f_core | seat1 | eliminated | 17.7 | 0.000 | 0.105 | 760/800 |
| flat/750/fire.f_core/fire.f_capstone | seat0 | eliminated | 18.3 | 0.092 | 0.000 | 800/760 |
| flat/750/fire.f_capstone/fire.f_flak | seat1 | eliminated | 12.1 | 0.000 | 0.243 | 760/750 |
| flat/750/fire.f_flak/fire.f_capstone | seat0 | eliminated | 12.4 | 0.283 | 0.000 | 750/760 |
| flat/750/fire.f_capstone/skai.roc_rider | seat1 | eliminated | 23.3 | 0.000 | 1.000 | 760/800 |
| flat/750/skai.roc_rider/fire.f_capstone | seat0 | eliminated | 23.3 | 1.000 | 0.000 | 800/760 |
| flat/750/fire.f_capstone/skai.stormcaller | seat0 | eliminated | 12.3 | 0.207 | 0.000 | 760/760 |
| flat/750/skai.stormcaller/fire.f_capstone | seat1 | eliminated | 10.1 | 0.000 | 0.291 | 760/760 |
| flat/750/fire.f_capstone/skai.talon_archer | seat0 | eliminated | 23.2 | 0.118 | 0.000 | 760/800 |
| flat/750/skai.talon_archer/fire.f_capstone | seat1 | eliminated | 20.7 | 0.000 | 0.218 | 800/760 |
| flat/750/fire.f_capstone/skai.thunderhead | seat1 | eliminated | 9.3 | 0.000 | 1.000 | 760/795 |
| flat/750/skai.thunderhead/fire.f_capstone | seat0 | eliminated | 9.3 | 1.000 | 0.000 | 795/760 |
| flat/750/fire.f_capstone/skai.windrunner | seat0 | eliminated | 17.9 | 0.219 | 0.000 | 760/750 |
| flat/750/skai.windrunner/fire.f_capstone | seat1 | eliminated | 19.9 | 0.000 | 0.214 | 750/760 |
| flat/750/fire.f_capstone/water.grasper | seat1 | eliminated | 19.7 | 0.000 | 0.023 | 760/800 |
| flat/750/water.grasper/fire.f_capstone | seat0 | eliminated | 19.8 | 0.034 | 0.000 | 800/760 |
| flat/750/fire.f_capstone/water.ink_lobber | seat1 | eliminated | 14.5 | 0.000 | 0.134 | 760/760 |
| flat/750/water.ink_lobber/fire.f_capstone | seat1 | eliminated | 12.2 | 0.000 | 0.118 | 760/760 |
| flat/750/fire.f_capstone/water.leviathan | seat1 | eliminated | 10.4 | 0.000 | 0.719 | 760/760 |
| flat/750/water.leviathan/fire.f_capstone | seat0 | eliminated | 10.4 | 0.719 | 0.000 | 760/760 |
| flat/750/fire.f_capstone/water.reef_runner | seat0 | eliminated | 18.0 | 0.241 | 0.000 | 760/750 |
| flat/750/water.reef_runner/fire.f_capstone | seat1 | eliminated | 16.0 | 0.000 | 0.275 | 750/760 |
| flat/750/fire.f_capstone/water.shellback | seat1 | eliminated | 27.8 | 0.000 | 1.000 | 760/700 |
| flat/750/water.shellback/fire.f_capstone | seat0 | eliminated | 27.8 | 1.000 | 0.000 | 700/760 |
| flat/750/fire.f_capstone/water.spoutling | seat0 | eliminated | 16.6 | 0.288 | 0.000 | 760/750 |
| flat/750/water.spoutling/fire.f_capstone | seat1 | eliminated | 16.7 | 0.000 | 0.227 | 750/760 |
| flat/750/fire.f_capstone/water_ai_mix | seat1 | eliminated | 15.3 | 0.000 | 0.641 | 760/790 |
| flat/750/water_ai_mix/fire.f_capstone | seat0 | eliminated | 14.7 | 0.632 | 0.000 | 790/760 |
| flat/750/fire.f_capstone/skai_ai_mix | seat1 | eliminated | 34.1 | 0.000 | 0.245 | 760/815 |
| flat/750/skai_ai_mix/fire.f_capstone | seat0 | eliminated | 22.6 | 0.275 | 0.000 | 815/760 |
| flat/750/fire.f_capstone/earth_ai_mix | seat1 | eliminated | 9.9 | 0.000 | 0.766 | 760/1600 |
| flat/750/earth_ai_mix/fire.f_capstone | seat0 | eliminated | 10.2 | 0.793 | 0.000 | 1600/760 |
| flat/750/fire.f_capstone/fire_ai_mix | seat1 | eliminated | 9.2 | 0.000 | 0.691 | 760/1575 |
| flat/750/fire_ai_mix/fire.f_capstone | seat0 | eliminated | 9.0 | 0.700 | 0.000 | 1575/760 |
| flat/750/fire.f_core/fire.f_flak | seat0 | eliminated | 13.2 | 0.535 | 0.000 | 800/750 |
| flat/750/fire.f_flak/fire.f_core | seat1 | eliminated | 13.3 | 0.000 | 0.546 | 750/800 |
| flat/750/fire.f_core/skai.roc_rider | seat0 | eliminated | 21.2 | 0.287 | 0.000 | 800/800 |
| flat/750/skai.roc_rider/fire.f_core | seat1 | eliminated | 19.4 | 0.000 | 0.255 | 800/800 |
| flat/750/fire.f_core/skai.stormcaller | seat0 | eliminated | 7.8 | 0.490 | 0.000 | 800/760 |
| flat/750/skai.stormcaller/fire.f_core | seat1 | eliminated | 8.5 | 0.000 | 0.512 | 760/800 |
| flat/750/fire.f_core/skai.talon_archer | seat0 | eliminated | 17.1 | 0.330 | 0.000 | 800/800 |
| flat/750/skai.talon_archer/fire.f_core | seat1 | eliminated | 17.6 | 0.000 | 0.335 | 800/800 |
| flat/750/fire.f_core/skai.thunderhead | seat1 | eliminated | 9.4 | 0.000 | 0.607 | 800/795 |
| flat/750/skai.thunderhead/fire.f_core | seat0 | eliminated | 9.2 | 0.643 | 0.000 | 795/800 |
| flat/750/fire.f_core/skai.windrunner | seat0 | eliminated | 13.0 | 0.477 | 0.000 | 800/750 |
| flat/750/skai.windrunner/fire.f_core | seat1 | eliminated | 14.0 | 0.000 | 0.431 | 750/800 |
| flat/750/fire.f_core/water.grasper | seat1 | eliminated | 16.1 | 0.000 | 0.464 | 800/800 |
| flat/750/water.grasper/fire.f_core | seat0 | eliminated | 14.8 | 0.510 | 0.000 | 800/800 |
| flat/750/fire.f_core/water.ink_lobber | seat0 | eliminated | 13.3 | 0.156 | 0.000 | 800/760 |
| flat/750/water.ink_lobber/fire.f_core | seat1 | eliminated | 11.2 | 0.000 | 0.213 | 760/800 |
| flat/750/fire.f_core/water.leviathan | seat1 | eliminated | 7.3 | 0.000 | 0.779 | 800/760 |
| flat/750/water.leviathan/fire.f_core | seat0 | eliminated | 7.3 | 0.779 | 0.000 | 760/800 |
| flat/750/fire.f_core/water.reef_runner | seat0 | eliminated | 15.0 | 0.380 | 0.000 | 800/750 |
| flat/750/water.reef_runner/fire.f_core | seat1 | eliminated | 15.9 | 0.000 | 0.380 | 750/800 |
| flat/750/fire.f_core/water.shellback | seat1 | eliminated | 24.6 | 0.000 | 0.985 | 800/700 |
| flat/750/water.shellback/fire.f_core | seat0 | eliminated | 24.7 | 0.913 | 0.000 | 700/800 |
| flat/750/fire.f_core/water.spoutling | seat0 | eliminated | 10.4 | 0.587 | 0.000 | 800/750 |
| flat/750/water.spoutling/fire.f_core | seat1 | eliminated | 10.9 | 0.000 | 0.600 | 750/800 |
| flat/750/fire.f_core/water_ai_mix | seat1 | eliminated | 16.0 | 0.000 | 0.638 | 800/790 |
| flat/750/water_ai_mix/fire.f_core | seat0 | eliminated | 19.3 | 0.586 | 0.000 | 790/800 |
| flat/750/fire.f_core/skai_ai_mix | seat0 | eliminated | 15.5 | 0.267 | 0.000 | 800/815 |
| flat/750/skai_ai_mix/fire.f_core | seat1 | eliminated | 16.4 | 0.000 | 0.260 | 815/800 |
| flat/750/fire.f_core/earth_ai_mix | seat1 | eliminated | 12.8 | 0.000 | 0.828 | 800/1600 |
| flat/750/earth_ai_mix/fire.f_core | seat0 | eliminated | 13.0 | 0.834 | 0.000 | 1600/800 |
| flat/750/fire.f_core/fire_ai_mix | seat1 | eliminated | 9.5 | 0.000 | 0.829 | 800/1575 |
| flat/750/fire_ai_mix/fire.f_core | seat0 | eliminated | 9.2 | 0.833 | 0.000 | 1575/800 |
| flat/750/fire.f_flak/skai.roc_rider | seat0 | eliminated | 13.5 | 0.402 | 0.000 | 750/800 |
| flat/750/skai.roc_rider/fire.f_flak | seat1 | eliminated | 12.5 | 0.000 | 0.418 | 800/750 |
| flat/750/fire.f_flak/skai.stormcaller | seat0 | eliminated | 9.5 | 0.235 | 0.000 | 750/760 |
| flat/750/skai.stormcaller/fire.f_flak | seat1 | eliminated | 9.0 | 0.000 | 0.206 | 760/750 |
| flat/750/fire.f_flak/skai.talon_archer | seat1 | eliminated | 13.6 | 0.000 | 0.462 | 750/800 |
| flat/750/skai.talon_archer/fire.f_flak | seat0 | eliminated | 14.1 | 0.462 | 0.000 | 800/750 |
| flat/750/fire.f_flak/skai.thunderhead | seat1 | eliminated | 6.9 | 0.000 | 0.435 | 750/795 |
| flat/750/skai.thunderhead/fire.f_flak | seat0 | eliminated | 6.9 | 0.435 | 0.000 | 795/750 |
| flat/750/fire.f_flak/skai.windrunner | seat1 | eliminated | 11.9 | 0.000 | 0.500 | 750/750 |
| flat/750/skai.windrunner/fire.f_flak | seat0 | eliminated | 12.7 | 0.410 | 0.000 | 750/750 |
| flat/750/fire.f_flak/water.grasper | seat1 | eliminated | 13.0 | 0.000 | 0.377 | 750/800 |
| flat/750/water.grasper/fire.f_flak | seat0 | eliminated | 12.8 | 0.375 | 0.000 | 800/750 |
| flat/750/fire.f_flak/water.ink_lobber | seat1 | eliminated | 14.2 | 0.000 | 0.230 | 750/760 |
| flat/750/water.ink_lobber/fire.f_flak | seat0 | eliminated | 14.4 | 0.095 | 0.000 | 760/750 |
| flat/750/fire.f_flak/water.leviathan | seat1 | eliminated | 5.1 | 0.000 | 0.700 | 750/760 |
| flat/750/water.leviathan/fire.f_flak | seat0 | eliminated | 5.1 | 0.700 | 0.000 | 760/750 |
| flat/750/fire.f_flak/water.reef_runner | seat1 | eliminated | 13.3 | 0.000 | 0.486 | 750/750 |
| flat/750/water.reef_runner/fire.f_flak | seat0 | eliminated | 13.6 | 0.445 | 0.000 | 750/750 |
| flat/750/fire.f_flak/water.shellback | seat1 | eliminated | 20.6 | 0.000 | 0.768 | 750/700 |
| flat/750/water.shellback/fire.f_flak | seat0 | eliminated | 22.8 | 0.614 | 0.000 | 700/750 |
| flat/750/fire.f_flak/water.spoutling | seat0 | eliminated | 17.0 | 0.263 | 0.000 | 750/750 |
| flat/750/water.spoutling/fire.f_flak | seat1 | eliminated | 15.9 | 0.000 | 0.272 | 750/750 |
| flat/750/fire.f_flak/water_ai_mix | seat1 | eliminated | 15.4 | 0.000 | 0.475 | 750/790 |
| flat/750/water_ai_mix/fire.f_flak | seat0 | eliminated | 18.0 | 0.399 | 0.000 | 790/750 |
| flat/750/fire.f_flak/skai_ai_mix | seat1 | eliminated | 18.5 | 0.000 | 0.258 | 750/815 |
| flat/750/skai_ai_mix/fire.f_flak | seat1 | eliminated | 21.6 | 0.000 | 0.083 | 815/750 |
| flat/750/fire.f_flak/earth_ai_mix | seat1 | eliminated | 11.4 | 0.000 | 0.779 | 750/1600 |
| flat/750/earth_ai_mix/fire.f_flak | seat0 | eliminated | 11.0 | 0.784 | 0.000 | 1600/750 |
| flat/750/fire.f_flak/fire_ai_mix | seat1 | eliminated | 8.5 | 0.000 | 0.792 | 750/1575 |
| flat/750/fire_ai_mix/fire.f_flak | seat0 | eliminated | 9.0 | 0.785 | 0.000 | 1575/750 |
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
| flat/750/skai.roc_rider/fire_ai_mix | seat1 | eliminated | 14.1 | 0.000 | 0.828 | 800/1575 |
| flat/750/fire_ai_mix/skai.roc_rider | seat0 | eliminated | 13.9 | 0.786 | 0.000 | 1575/800 |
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
| flat/750/skai.stormcaller/fire_ai_mix | seat1 | eliminated | 6.8 | 0.000 | 0.775 | 760/1575 |
| flat/750/fire_ai_mix/skai.stormcaller | seat0 | eliminated | 7.0 | 0.656 | 0.000 | 1575/760 |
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
| flat/750/skai.talon_archer/fire_ai_mix | seat1 | eliminated | 9.0 | 0.000 | 0.854 | 800/1575 |
| flat/750/fire_ai_mix/skai.talon_archer | seat0 | eliminated | 8.8 | 0.850 | 0.000 | 1575/800 |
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
| flat/750/skai.thunderhead/fire_ai_mix | seat1 | eliminated | 11.8 | 0.000 | 0.380 | 795/1575 |
| flat/750/fire_ai_mix/skai.thunderhead | seat0 | eliminated | 12.4 | 0.420 | 0.000 | 1575/795 |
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
| flat/750/skai.windrunner/fire_ai_mix | seat1 | eliminated | 7.3 | 0.000 | 0.874 | 750/1575 |
| flat/750/fire_ai_mix/skai.windrunner | seat0 | eliminated | 7.3 | 0.872 | 0.000 | 1575/750 |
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
| flat/750/water.grasper/fire_ai_mix | seat1 | eliminated | 7.8 | 0.000 | 0.852 | 800/1575 |
| flat/750/fire_ai_mix/water.grasper | seat0 | eliminated | 7.8 | 0.857 | 0.000 | 1575/800 |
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
| flat/750/water.ink_lobber/fire_ai_mix | seat1 | eliminated | 7.5 | 0.000 | 0.667 | 760/1575 |
| flat/750/fire_ai_mix/water.ink_lobber | seat0 | eliminated | 8.1 | 0.608 | 0.000 | 1575/760 |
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
| flat/750/water.leviathan/fire_ai_mix | seat1 | eliminated | 14.3 | 0.000 | 0.144 | 760/1575 |
| flat/750/fire_ai_mix/water.leviathan | seat0 | eliminated | 15.0 | 0.084 | 0.000 | 1575/760 |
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
| flat/750/water.reef_runner/fire_ai_mix | seat1 | eliminated | 7.9 | 0.000 | 0.862 | 750/1575 |
| flat/750/fire_ai_mix/water.reef_runner | seat0 | eliminated | 7.9 | 0.865 | 0.000 | 1575/750 |
| flat/750/water.shellback/water.spoutling | seat0 | eliminated | 18.1 | 0.852 | 0.000 | 700/750 |
| flat/750/water.spoutling/water.shellback | seat1 | eliminated | 18.0 | 0.000 | 0.773 | 750/700 |
| flat/750/water.shellback/water_ai_mix | seat0 | eliminated | 60.4 | 0.156 | 0.000 | 700/790 |
| flat/750/water_ai_mix/water.shellback | seat1 | eliminated | 55.3 | 0.000 | 0.408 | 790/700 |
| flat/750/water.shellback/skai_ai_mix | stalemate | dome_absorbed | 47.4 | 0.867 | 0.245 | 700/815 |
| flat/750/skai_ai_mix/water.shellback | stalemate | dome_absorbed | 47.4 | 0.245 | 0.850 | 815/700 |
| flat/750/water.shellback/earth_ai_mix | seat1 | eliminated | 12.9 | 0.000 | 0.905 | 700/1600 |
| flat/750/earth_ai_mix/water.shellback | seat0 | eliminated | 12.5 | 0.918 | 0.000 | 1600/700 |
| flat/750/water.shellback/fire_ai_mix | seat1 | eliminated | 13.4 | 0.000 | 0.863 | 700/1575 |
| flat/750/fire_ai_mix/water.shellback | seat0 | eliminated | 11.0 | 0.885 | 0.000 | 1575/700 |
| flat/750/water.spoutling/water_ai_mix | seat1 | eliminated | 11.7 | 0.000 | 0.724 | 750/790 |
| flat/750/water_ai_mix/water.spoutling | seat0 | eliminated | 13.2 | 0.678 | 0.000 | 790/750 |
| flat/750/water.spoutling/skai_ai_mix | seat1 | eliminated | 14.0 | 0.000 | 0.383 | 750/815 |
| flat/750/skai_ai_mix/water.spoutling | seat0 | eliminated | 12.3 | 0.424 | 0.000 | 815/750 |
| flat/750/water.spoutling/earth_ai_mix | seat1 | eliminated | 9.8 | 0.000 | 0.849 | 750/1600 |
| flat/750/earth_ai_mix/water.spoutling | seat0 | eliminated | 10.1 | 0.850 | 0.000 | 1600/750 |
| flat/750/water.spoutling/fire_ai_mix | seat1 | eliminated | 7.6 | 0.000 | 0.850 | 750/1575 |
| flat/750/fire_ai_mix/water.spoutling | seat0 | eliminated | 7.4 | 0.856 | 0.000 | 1575/750 |
| flat/750/water_ai_mix/skai_ai_mix | seat0 | eliminated | 13.8 | 0.703 | 0.000 | 790/815 |
| flat/750/skai_ai_mix/water_ai_mix | seat1 | eliminated | 13.2 | 0.000 | 0.701 | 815/790 |
| flat/750/water_ai_mix/earth_ai_mix | seat1 | eliminated | 11.6 | 0.000 | 0.738 | 790/1600 |
| flat/750/earth_ai_mix/water_ai_mix | seat0 | eliminated | 11.9 | 0.748 | 0.000 | 1600/790 |
| flat/750/water_ai_mix/fire_ai_mix | seat1 | eliminated | 10.7 | 0.000 | 0.758 | 790/1575 |
| flat/750/fire_ai_mix/water_ai_mix | seat0 | eliminated | 10.6 | 0.779 | 0.000 | 1575/790 |
| flat/750/skai_ai_mix/earth_ai_mix | seat1 | eliminated | 10.9 | 0.000 | 0.763 | 815/1600 |
| flat/750/earth_ai_mix/skai_ai_mix | seat0 | eliminated | 11.4 | 0.793 | 0.000 | 1600/815 |
| flat/750/skai_ai_mix/fire_ai_mix | seat1 | eliminated | 8.2 | 0.000 | 0.784 | 815/1575 |
| flat/750/fire_ai_mix/skai_ai_mix | seat0 | eliminated | 8.0 | 0.797 | 0.000 | 1575/815 |
| flat/750/earth_ai_mix/fire_ai_mix | seat0 | eliminated | 21.6 | 0.269 | 0.000 | 1600/1575 |
| flat/750/fire_ai_mix/earth_ai_mix | seat1 | eliminated | 25.0 | 0.000 | 0.247 | 1575/1600 |
| flat/1500/earth.bruiser/earth.guardian | seat0 | eliminated | 16.7 | 0.855 | 0.000 | 1500/1520 |
| flat/1500/earth.guardian/earth.bruiser | seat1 | eliminated | 16.9 | 0.000 | 0.861 | 1520/1500 |
| flat/1500/earth.bruiser/earth.lancer | seat1 | eliminated | 17.3 | 0.000 | 0.646 | 1500/1500 |
| flat/1500/earth.lancer/earth.bruiser | seat0 | eliminated | 16.9 | 0.670 | 0.000 | 1500/1500 |
| flat/1500/earth.bruiser/earth.sentinel | seat0 | eliminated | 31.4 | 0.380 | 0.000 | 1500/1500 |
| flat/1500/earth.sentinel/earth.bruiser | seat1 | eliminated | 30.2 | 0.000 | 0.406 | 1500/1500 |
| flat/1500/earth.bruiser/earth.siege_beast | seat1 | eliminated | 26.7 | 0.000 | 0.299 | 1500/1520 |
| flat/1500/earth.siege_beast/earth.bruiser | seat0 | eliminated | 30.2 | 0.198 | 0.000 | 1520/1500 |
| flat/1500/earth.bruiser/fire.f_artillery | seat1 | eliminated | 19.7 | 0.000 | 0.268 | 1500/1520 |
| flat/1500/fire.f_artillery/earth.bruiser | seat0 | eliminated | 22.6 | 0.257 | 0.000 | 1520/1500 |
| flat/1500/earth.bruiser/fire.f_brawler | seat1 | eliminated | 22.6 | 0.000 | 0.283 | 1500/1500 |
| flat/1500/fire.f_brawler/earth.bruiser | seat0 | eliminated | 23.5 | 0.224 | 0.000 | 1500/1500 |
| flat/1500/earth.bruiser/fire.f_capstone | seat0 | eliminated | 24.0 | 0.073 | 0.000 | 1500/1520 |
| flat/1500/fire.f_capstone/earth.bruiser | seat0 | eliminated | 23.9 | 0.082 | 0.000 | 1520/1500 |
| flat/1500/earth.bruiser/fire.f_core | seat0 | eliminated | 35.1 | 0.216 | 0.000 | 1500/1500 |
| flat/1500/fire.f_core/earth.bruiser | seat1 | eliminated | 30.5 | 0.000 | 0.333 | 1500/1500 |
| flat/1500/earth.bruiser/fire.f_flak | seat1 | eliminated | 25.1 | 0.000 | 0.346 | 1500/1500 |
| flat/1500/fire.f_flak/earth.bruiser | seat0 | eliminated | 22.9 | 0.405 | 0.000 | 1500/1500 |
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
| flat/1500/earth.bruiser/fire_ai_mix | seat1 | eliminated | 28.1 | 0.000 | 0.194 | 1500/1575 |
| flat/1500/fire_ai_mix/earth.bruiser | seat0 | eliminated | 22.0 | 0.335 | 0.000 | 1575/1500 |
| flat/1500/earth.guardian/earth.lancer | seat1 | eliminated | 14.4 | 0.000 | 0.768 | 1520/1500 |
| flat/1500/earth.lancer/earth.guardian | seat0 | eliminated | 15.5 | 0.771 | 0.000 | 1500/1520 |
| flat/1500/earth.guardian/earth.sentinel | seat0 | eliminated | 71.7 | 0.102 | 0.000 | 1520/1500 |
| flat/1500/earth.sentinel/earth.guardian | seat1 | eliminated | 65.0 | 0.000 | 0.111 | 1500/1520 |
| flat/1500/earth.guardian/earth.siege_beast | seat1 | eliminated | 50.4 | 0.000 | 0.434 | 1520/1520 |
| flat/1500/earth.siege_beast/earth.guardian | seat0 | eliminated | 53.9 | 0.436 | 0.000 | 1520/1520 |
| flat/1500/earth.guardian/fire.f_artillery | seat0 | eliminated | 26.7 | 0.230 | 0.000 | 1520/1520 |
| flat/1500/fire.f_artillery/earth.guardian | seat1 | eliminated | 29.8 | 0.000 | 0.060 | 1520/1520 |
| flat/1500/earth.guardian/fire.f_brawler | seat1 | eliminated | 14.3 | 0.000 | 0.822 | 1520/1500 |
| flat/1500/fire.f_brawler/earth.guardian | seat0 | eliminated | 14.0 | 0.819 | 0.000 | 1500/1520 |
| flat/1500/earth.guardian/fire.f_capstone | seat0 | eliminated | 49.1 | 0.295 | 0.000 | 1520/1520 |
| flat/1500/fire.f_capstone/earth.guardian | seat0 | eliminated | 42.4 | 0.285 | 0.000 | 1520/1520 |
| flat/1500/earth.guardian/fire.f_core | seat1 | eliminated | 48.5 | 0.000 | 0.219 | 1520/1500 |
| flat/1500/fire.f_core/earth.guardian | seat0 | eliminated | 41.5 | 0.280 | 0.000 | 1500/1520 |
| flat/1500/earth.guardian/fire.f_flak | seat1 | eliminated | 19.3 | 0.000 | 0.587 | 1520/1500 |
| flat/1500/fire.f_flak/earth.guardian | seat0 | eliminated | 20.0 | 0.593 | 0.000 | 1500/1520 |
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
| flat/1500/earth.guardian/fire_ai_mix | seat1 | eliminated | 16.8 | 0.000 | 0.788 | 1520/1575 |
| flat/1500/fire_ai_mix/earth.guardian | seat0 | eliminated | 16.7 | 0.783 | 0.000 | 1575/1520 |
| flat/1500/earth.lancer/earth.sentinel | seat0 | eliminated | 24.7 | 0.213 | 0.000 | 1500/1500 |
| flat/1500/earth.sentinel/earth.lancer | seat0 | eliminated | 31.7 | 0.050 | 0.000 | 1500/1500 |
| flat/1500/earth.lancer/earth.siege_beast | seat0 | eliminated | 14.5 | 0.447 | 0.000 | 1500/1520 |
| flat/1500/earth.siege_beast/earth.lancer | seat1 | eliminated | 16.4 | 0.000 | 0.381 | 1520/1500 |
| flat/1500/earth.lancer/fire.f_artillery | seat0 | eliminated | 12.7 | 0.251 | 0.000 | 1500/1520 |
| flat/1500/fire.f_artillery/earth.lancer | seat1 | eliminated | 14.1 | 0.000 | 0.161 | 1520/1500 |
| flat/1500/earth.lancer/fire.f_brawler | seat0 | eliminated | 16.9 | 0.304 | 0.000 | 1500/1500 |
| flat/1500/fire.f_brawler/earth.lancer | seat1 | eliminated | 16.8 | 0.000 | 0.370 | 1500/1500 |
| flat/1500/earth.lancer/fire.f_capstone | seat0 | eliminated | 9.8 | 0.534 | 0.000 | 1500/1520 |
| flat/1500/fire.f_capstone/earth.lancer | seat1 | eliminated | 9.7 | 0.000 | 0.502 | 1520/1500 |
| flat/1500/earth.lancer/fire.f_core | seat1 | eliminated | 27.4 | 0.000 | 0.116 | 1500/1500 |
| flat/1500/fire.f_core/earth.lancer | seat0 | eliminated | 20.4 | 0.305 | 0.000 | 1500/1500 |
| flat/1500/earth.lancer/fire.f_flak | seat0 | eliminated | 16.4 | 0.427 | 0.000 | 1500/1500 |
| flat/1500/fire.f_flak/earth.lancer | seat1 | eliminated | 17.3 | 0.000 | 0.420 | 1500/1500 |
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
| flat/1500/earth.lancer/fire_ai_mix | seat0 | eliminated | 18.8 | 0.379 | 0.000 | 1500/1575 |
| flat/1500/fire_ai_mix/earth.lancer | seat1 | eliminated | 26.2 | 0.000 | 0.131 | 1575/1500 |
| flat/1500/earth.sentinel/earth.siege_beast | seat1 | eliminated | 26.9 | 0.000 | 0.458 | 1500/1520 |
| flat/1500/earth.siege_beast/earth.sentinel | seat0 | eliminated | 26.2 | 0.487 | 0.000 | 1520/1500 |
| flat/1500/earth.sentinel/fire.f_artillery | seat0 | eliminated | 17.9 | 0.083 | 0.000 | 1500/1520 |
| flat/1500/fire.f_artillery/earth.sentinel | seat1 | eliminated | 13.5 | 0.000 | 0.305 | 1520/1500 |
| flat/1500/earth.sentinel/fire.f_brawler | seat1 | eliminated | 21.0 | 0.000 | 0.406 | 1500/1500 |
| flat/1500/fire.f_brawler/earth.sentinel | seat0 | eliminated | 22.5 | 0.383 | 0.000 | 1500/1500 |
| flat/1500/earth.sentinel/fire.f_capstone | seat0 | eliminated | 25.6 | 0.114 | 0.000 | 1500/1520 |
| flat/1500/fire.f_capstone/earth.sentinel | seat1 | eliminated | 28.3 | 0.000 | 0.076 | 1520/1500 |
| flat/1500/earth.sentinel/fire.f_core | seat1 | eliminated | 23.1 | 0.000 | 0.235 | 1500/1500 |
| flat/1500/fire.f_core/earth.sentinel | seat0 | eliminated | 24.6 | 0.197 | 0.000 | 1500/1500 |
| flat/1500/earth.sentinel/fire.f_flak | seat0 | eliminated | 18.3 | 0.415 | 0.000 | 1500/1500 |
| flat/1500/fire.f_flak/earth.sentinel | seat1 | eliminated | 17.7 | 0.000 | 0.435 | 1500/1500 |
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
| flat/1500/earth.sentinel/fire_ai_mix | seat1 | eliminated | 18.9 | 0.000 | 0.499 | 1500/1575 |
| flat/1500/fire_ai_mix/earth.sentinel | seat0 | eliminated | 19.6 | 0.489 | 0.000 | 1575/1500 |
| flat/1500/earth.siege_beast/fire.f_artillery | seat0 | eliminated | 15.5 | 0.541 | 0.000 | 1520/1520 |
| flat/1500/fire.f_artillery/earth.siege_beast | seat1 | eliminated | 15.5 | 0.000 | 0.523 | 1520/1520 |
| flat/1500/earth.siege_beast/fire.f_brawler | seat0 | eliminated | 18.9 | 0.660 | 0.000 | 1520/1500 |
| flat/1500/fire.f_brawler/earth.siege_beast | seat1 | eliminated | 19.0 | 0.000 | 0.644 | 1500/1520 |
| flat/1500/earth.siege_beast/fire.f_capstone | seat0 | eliminated | 37.7 | 0.338 | 0.000 | 1520/1520 |
| flat/1500/fire.f_capstone/earth.siege_beast | seat1 | eliminated | 33.1 | 0.000 | 0.376 | 1520/1520 |
| flat/1500/earth.siege_beast/fire.f_core | seat0 | eliminated | 22.5 | 0.506 | 0.000 | 1520/1500 |
| flat/1500/fire.f_core/earth.siege_beast | seat1 | eliminated | 26.0 | 0.000 | 0.448 | 1500/1520 |
| flat/1500/earth.siege_beast/fire.f_flak | seat0 | eliminated | 28.3 | 0.058 | 0.000 | 1520/1500 |
| flat/1500/fire.f_flak/earth.siege_beast | seat1 | eliminated | 31.0 | 0.000 | 0.016 | 1500/1520 |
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
| flat/1500/earth.siege_beast/fire_ai_mix | seat0 | eliminated | 26.5 | 0.356 | 0.000 | 1520/1575 |
| flat/1500/fire_ai_mix/earth.siege_beast | seat1 | eliminated | 29.5 | 0.000 | 0.329 | 1575/1520 |
| flat/1500/fire.f_artillery/fire.f_brawler | seat0 | eliminated | 10.8 | 0.438 | 0.000 | 1520/1500 |
| flat/1500/fire.f_brawler/fire.f_artillery | seat1 | eliminated | 10.6 | 0.000 | 0.418 | 1500/1520 |
| flat/1500/fire.f_artillery/fire.f_capstone | seat0 | eliminated | 16.8 | 0.138 | 0.000 | 1520/1520 |
| flat/1500/fire.f_capstone/fire.f_artillery | seat0 | eliminated | 21.6 | 0.032 | 0.000 | 1520/1520 |
| flat/1500/fire.f_artillery/fire.f_core | seat1 | eliminated | 12.5 | 0.000 | 0.293 | 1520/1500 |
| flat/1500/fire.f_core/fire.f_artillery | seat0 | eliminated | 13.2 | 0.275 | 0.000 | 1500/1520 |
| flat/1500/fire.f_artillery/fire.f_flak | seat0 | eliminated | 11.0 | 0.488 | 0.000 | 1520/1500 |
| flat/1500/fire.f_flak/fire.f_artillery | seat1 | eliminated | 11.2 | 0.000 | 0.393 | 1500/1520 |
| flat/1500/fire.f_artillery/skai.roc_rider | seat1 | eliminated | 10.1 | 0.000 | 1.000 | 1520/1600 |
| flat/1500/skai.roc_rider/fire.f_artillery | seat0 | eliminated | 10.2 | 1.000 | 0.000 | 1600/1520 |
| flat/1500/fire.f_artillery/skai.stormcaller | seat0 | eliminated | 8.1 | 0.299 | 0.000 | 1520/1520 |
| flat/1500/skai.stormcaller/fire.f_artillery | seat1 | eliminated | 8.1 | 0.000 | 0.257 | 1520/1520 |
| flat/1500/fire.f_artillery/skai.talon_archer | seat1 | eliminated | 16.2 | 0.000 | 0.089 | 1520/1500 |
| flat/1500/skai.talon_archer/fire.f_artillery | seat0 | eliminated | 13.2 | 0.120 | 0.000 | 1500/1520 |
| flat/1500/fire.f_artillery/skai.thunderhead | seat1 | eliminated | 4.5 | 0.000 | 1.000 | 1520/1590 |
| flat/1500/skai.thunderhead/fire.f_artillery | seat0 | eliminated | 6.6 | 1.000 | 0.000 | 1590/1520 |
| flat/1500/fire.f_artillery/skai.windrunner | seat0 | eliminated | 10.8 | 0.380 | 0.000 | 1520/1500 |
| flat/1500/skai.windrunner/fire.f_artillery | seat1 | eliminated | 10.5 | 0.000 | 0.448 | 1500/1520 |
| flat/1500/fire.f_artillery/water.grasper | seat0 | eliminated | 13.5 | 0.328 | 0.000 | 1520/1500 |
| flat/1500/water.grasper/fire.f_artillery | seat1 | eliminated | 11.0 | 0.000 | 0.437 | 1500/1520 |
| flat/1500/fire.f_artillery/water.ink_lobber | seat0 | eliminated | 14.3 | 0.037 | 0.000 | 1520/1520 |
| flat/1500/water.ink_lobber/fire.f_artillery | seat1 | eliminated | 14.8 | 0.000 | 0.001 | 1520/1520 |
| flat/1500/fire.f_artillery/water.leviathan | seat1 | eliminated | 4.9 | 0.000 | 0.800 | 1520/1520 |
| flat/1500/water.leviathan/fire.f_artillery | seat0 | eliminated | 5.1 | 0.775 | 0.000 | 1520/1520 |
| flat/1500/fire.f_artillery/water.reef_runner | seat1 | eliminated | 17.0 | 0.000 | 0.009 | 1520/1500 |
| flat/1500/water.reef_runner/fire.f_artillery | seat1 | eliminated | 13.5 | 0.000 | 0.233 | 1500/1520 |
| flat/1500/fire.f_artillery/water.shellback | seat1 | eliminated | 15.9 | 0.000 | 0.963 | 1520/1575 |
| flat/1500/water.shellback/fire.f_artillery | seat0 | eliminated | 16.0 | 0.970 | 0.000 | 1575/1520 |
| flat/1500/fire.f_artillery/water.spoutling | seat0 | eliminated | 10.6 | 0.559 | 0.000 | 1520/1500 |
| flat/1500/water.spoutling/fire.f_artillery | seat1 | eliminated | 10.8 | 0.000 | 0.586 | 1500/1520 |
| flat/1500/fire.f_artillery/water_ai_mix | seat1 | eliminated | 13.0 | 0.000 | 0.580 | 1520/1580 |
| flat/1500/water_ai_mix/fire.f_artillery | seat0 | eliminated | 14.6 | 0.620 | 0.000 | 1580/1520 |
| flat/1500/fire.f_artillery/skai_ai_mix | seat1 | eliminated | 11.0 | 0.000 | 0.411 | 1520/1630 |
| flat/1500/skai_ai_mix/fire.f_artillery | seat0 | eliminated | 16.3 | 0.245 | 0.000 | 1630/1520 |
| flat/1500/fire.f_artillery/earth_ai_mix | seat1 | eliminated | 18.4 | 0.000 | 0.161 | 1520/1600 |
| flat/1500/earth_ai_mix/fire.f_artillery | seat0 | eliminated | 18.8 | 0.176 | 0.000 | 1600/1520 |
| flat/1500/fire.f_artillery/fire_ai_mix | seat1 | eliminated | 14.3 | 0.000 | 0.319 | 1520/1575 |
| flat/1500/fire_ai_mix/fire.f_artillery | seat1 | eliminated | 26.0 | 0.000 | 0.027 | 1575/1520 |
| flat/1500/fire.f_brawler/fire.f_capstone | seat1 | eliminated | 16.0 | 0.000 | 0.492 | 1500/1520 |
| flat/1500/fire.f_capstone/fire.f_brawler | seat0 | eliminated | 15.9 | 0.515 | 0.000 | 1520/1500 |
| flat/1500/fire.f_brawler/fire.f_core | seat0 | eliminated | 20.4 | 0.329 | 0.000 | 1500/1500 |
| flat/1500/fire.f_core/fire.f_brawler | seat1 | eliminated | 21.2 | 0.000 | 0.321 | 1500/1500 |
| flat/1500/fire.f_brawler/fire.f_flak | seat1 | eliminated | 18.9 | 0.000 | 0.185 | 1500/1500 |
| flat/1500/fire.f_flak/fire.f_brawler | seat0 | eliminated | 20.9 | 0.115 | 0.000 | 1500/1500 |
| flat/1500/fire.f_brawler/skai.roc_rider | seat1 | eliminated | 27.9 | 0.000 | 1.000 | 1500/1600 |
| flat/1500/skai.roc_rider/fire.f_brawler | seat0 | eliminated | 26.8 | 1.000 | 0.000 | 1600/1500 |
| flat/1500/fire.f_brawler/skai.stormcaller | seat1 | eliminated | 14.4 | 0.000 | 0.193 | 1500/1520 |
| flat/1500/skai.stormcaller/fire.f_brawler | seat0 | eliminated | 12.1 | 0.271 | 0.000 | 1520/1500 |
| flat/1500/fire.f_brawler/skai.talon_archer | seat0 | eliminated | 15.1 | 0.504 | 0.000 | 1500/1500 |
| flat/1500/skai.talon_archer/fire.f_brawler | seat1 | eliminated | 17.0 | 0.000 | 0.487 | 1500/1500 |
| flat/1500/fire.f_brawler/skai.thunderhead | seat1 | eliminated | 6.7 | 0.000 | 1.000 | 1500/1590 |
| flat/1500/skai.thunderhead/fire.f_brawler | seat0 | eliminated | 6.7 | 1.000 | 0.000 | 1590/1500 |
| flat/1500/fire.f_brawler/skai.windrunner | seat0 | eliminated | 13.4 | 0.511 | 0.000 | 1500/1500 |
| flat/1500/skai.windrunner/fire.f_brawler | seat1 | eliminated | 12.4 | 0.000 | 0.540 | 1500/1500 |
| flat/1500/fire.f_brawler/water.grasper | seat0 | eliminated | 15.1 | 0.433 | 0.000 | 1500/1500 |
| flat/1500/water.grasper/fire.f_brawler | seat1 | eliminated | 13.8 | 0.000 | 0.478 | 1500/1500 |
| flat/1500/fire.f_brawler/water.ink_lobber | seat1 | eliminated | 10.8 | 0.000 | 0.547 | 1500/1520 |
| flat/1500/water.ink_lobber/fire.f_brawler | seat0 | eliminated | 8.2 | 0.697 | 0.000 | 1520/1500 |
| flat/1500/fire.f_brawler/water.leviathan | seat1 | eliminated | 4.5 | 0.000 | 0.992 | 1500/1520 |
| flat/1500/water.leviathan/fire.f_brawler | seat0 | eliminated | 4.6 | 0.992 | 0.000 | 1520/1500 |
| flat/1500/fire.f_brawler/water.reef_runner | seat0 | eliminated | 14.5 | 0.483 | 0.000 | 1500/1500 |
| flat/1500/water.reef_runner/fire.f_brawler | seat1 | eliminated | 14.2 | 0.000 | 0.528 | 1500/1500 |
| flat/1500/fire.f_brawler/water.shellback | seat0 | eliminated | 21.6 | 0.523 | 0.000 | 1500/1575 |
| flat/1500/water.shellback/fire.f_brawler | seat1 | eliminated | 19.3 | 0.000 | 0.560 | 1575/1500 |
| flat/1500/fire.f_brawler/water.spoutling | seat0 | eliminated | 14.6 | 0.417 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/fire.f_brawler | seat1 | eliminated | 15.0 | 0.000 | 0.466 | 1500/1500 |
| flat/1500/fire.f_brawler/water_ai_mix | seat1 | eliminated | 26.0 | 0.000 | 0.132 | 1500/1580 |
| flat/1500/water_ai_mix/fire.f_brawler | seat1 | eliminated | 24.6 | 0.000 | 0.028 | 1580/1500 |
| flat/1500/fire.f_brawler/skai_ai_mix | seat1 | eliminated | 51.4 | 0.000 | 0.245 | 1500/1630 |
| flat/1500/skai_ai_mix/fire.f_brawler | seat0 | eliminated | 48.1 | 0.245 | 0.000 | 1630/1500 |
| flat/1500/fire.f_brawler/earth_ai_mix | seat1 | eliminated | 22.3 | 0.000 | 0.226 | 1500/1600 |
| flat/1500/earth_ai_mix/fire.f_brawler | seat0 | eliminated | 23.2 | 0.148 | 0.000 | 1600/1500 |
| flat/1500/fire.f_brawler/fire_ai_mix | seat1 | eliminated | 17.0 | 0.000 | 0.279 | 1500/1575 |
| flat/1500/fire_ai_mix/fire.f_brawler | seat0 | eliminated | 21.0 | 0.221 | 0.000 | 1575/1500 |
| flat/1500/fire.f_capstone/fire.f_core | seat1 | eliminated | 22.8 | 0.000 | 0.124 | 1520/1500 |
| flat/1500/fire.f_core/fire.f_capstone | seat0 | eliminated | 25.2 | 0.057 | 0.000 | 1500/1520 |
| flat/1500/fire.f_capstone/fire.f_flak | seat1 | eliminated | 14.1 | 0.000 | 0.243 | 1520/1500 |
| flat/1500/fire.f_flak/fire.f_capstone | seat0 | eliminated | 15.0 | 0.156 | 0.000 | 1500/1520 |
| flat/1500/fire.f_capstone/skai.roc_rider | seat1 | eliminated | 24.6 | 0.000 | 1.000 | 1520/1600 |
| flat/1500/skai.roc_rider/fire.f_capstone | seat0 | eliminated | 24.0 | 1.000 | 0.000 | 1600/1520 |
| flat/1500/fire.f_capstone/skai.stormcaller | seat0 | eliminated | 14.3 | 0.229 | 0.000 | 1520/1520 |
| flat/1500/skai.stormcaller/fire.f_capstone | seat1 | eliminated | 16.3 | 0.000 | 0.161 | 1520/1520 |
| flat/1500/fire.f_capstone/skai.talon_archer | seat0 | eliminated | 20.5 | 0.336 | 0.000 | 1520/1500 |
| flat/1500/skai.talon_archer/fire.f_capstone | seat1 | eliminated | 18.5 | 0.000 | 0.366 | 1500/1520 |
| flat/1500/fire.f_capstone/skai.thunderhead | seat1 | eliminated | 9.2 | 0.000 | 1.000 | 1520/1590 |
| flat/1500/skai.thunderhead/fire.f_capstone | seat0 | eliminated | 9.2 | 1.000 | 0.000 | 1590/1520 |
| flat/1500/fire.f_capstone/skai.windrunner | seat0 | eliminated | 15.8 | 0.393 | 0.000 | 1520/1500 |
| flat/1500/skai.windrunner/fire.f_capstone | seat1 | eliminated | 17.6 | 0.000 | 0.356 | 1500/1520 |
| flat/1500/fire.f_capstone/water.grasper | seat0 | eliminated | 17.8 | 0.348 | 0.000 | 1520/1500 |
| flat/1500/water.grasper/fire.f_capstone | seat1 | eliminated | 20.5 | 0.000 | 0.230 | 1500/1520 |
| flat/1500/fire.f_capstone/water.ink_lobber | seat0 | eliminated | 17.1 | 0.186 | 0.000 | 1520/1520 |
| flat/1500/water.ink_lobber/fire.f_capstone | seat0 | eliminated | 17.3 | 0.150 | 0.000 | 1520/1520 |
| flat/1500/fire.f_capstone/water.leviathan | seat1 | eliminated | 8.8 | 0.000 | 0.813 | 1520/1520 |
| flat/1500/water.leviathan/fire.f_capstone | seat0 | eliminated | 8.7 | 0.813 | 0.000 | 1520/1520 |
| flat/1500/fire.f_capstone/water.reef_runner | seat0 | eliminated | 15.8 | 0.439 | 0.000 | 1520/1500 |
| flat/1500/water.reef_runner/fire.f_capstone | seat1 | eliminated | 15.6 | 0.000 | 0.416 | 1500/1520 |
| flat/1500/fire.f_capstone/water.shellback | seat1 | eliminated | 26.3 | 0.000 | 0.970 | 1520/1575 |
| flat/1500/water.shellback/fire.f_capstone | seat0 | eliminated | 26.4 | 1.000 | 0.000 | 1575/1520 |
| flat/1500/fire.f_capstone/water.spoutling | seat0 | eliminated | 15.9 | 0.333 | 0.000 | 1520/1500 |
| flat/1500/water.spoutling/fire.f_capstone | seat1 | eliminated | 15.2 | 0.000 | 0.364 | 1500/1520 |
| flat/1500/fire.f_capstone/water_ai_mix | seat1 | eliminated | 16.9 | 0.000 | 0.617 | 1520/1580 |
| flat/1500/water_ai_mix/fire.f_capstone | seat0 | eliminated | 17.8 | 0.593 | 0.000 | 1580/1520 |
| flat/1500/fire.f_capstone/skai_ai_mix | seat1 | eliminated | 29.2 | 0.000 | 0.245 | 1520/1630 |
| flat/1500/skai_ai_mix/fire.f_capstone | seat0 | eliminated | 30.4 | 0.245 | 0.000 | 1630/1520 |
| flat/1500/fire.f_capstone/earth_ai_mix | seat1 | eliminated | 19.2 | 0.000 | 0.252 | 1520/1600 |
| flat/1500/earth_ai_mix/fire.f_capstone | seat0 | eliminated | 19.7 | 0.241 | 0.000 | 1600/1520 |
| flat/1500/fire.f_capstone/fire_ai_mix | seat1 | eliminated | 24.8 | 0.000 | 0.163 | 1520/1575 |
| flat/1500/fire_ai_mix/fire.f_capstone | seat0 | eliminated | 25.6 | 0.182 | 0.000 | 1575/1520 |
| flat/1500/fire.f_core/fire.f_flak | seat0 | eliminated | 15.5 | 0.474 | 0.000 | 1500/1500 |
| flat/1500/fire.f_flak/fire.f_core | seat1 | eliminated | 15.1 | 0.000 | 0.467 | 1500/1500 |
| flat/1500/fire.f_core/skai.roc_rider | seat0 | eliminated | 23.2 | 0.260 | 0.000 | 1500/1600 |
| flat/1500/skai.roc_rider/fire.f_core | seat1 | eliminated | 21.6 | 0.000 | 0.316 | 1600/1500 |
| flat/1500/fire.f_core/skai.stormcaller | seat0 | eliminated | 10.2 | 0.338 | 0.000 | 1500/1520 |
| flat/1500/skai.stormcaller/fire.f_core | seat1 | eliminated | 9.1 | 0.000 | 0.435 | 1520/1500 |
| flat/1500/fire.f_core/skai.talon_archer | seat0 | eliminated | 18.2 | 0.340 | 0.000 | 1500/1500 |
| flat/1500/skai.talon_archer/fire.f_core | seat1 | eliminated | 19.7 | 0.000 | 0.309 | 1500/1500 |
| flat/1500/fire.f_core/skai.thunderhead | seat1 | eliminated | 11.8 | 0.000 | 0.637 | 1500/1590 |
| flat/1500/skai.thunderhead/fire.f_core | seat0 | eliminated | 7.0 | 0.709 | 0.000 | 1590/1500 |
| flat/1500/fire.f_core/skai.windrunner | seat0 | eliminated | 17.4 | 0.240 | 0.000 | 1500/1500 |
| flat/1500/skai.windrunner/fire.f_core | seat1 | eliminated | 19.1 | 0.000 | 0.218 | 1500/1500 |
| flat/1500/fire.f_core/water.grasper | seat1 | eliminated | 16.6 | 0.000 | 0.492 | 1500/1500 |
| flat/1500/water.grasper/fire.f_core | seat0 | eliminated | 15.9 | 0.495 | 0.000 | 1500/1500 |
| flat/1500/fire.f_core/water.ink_lobber | seat1 | eliminated | 17.2 | 0.000 | 0.150 | 1500/1520 |
| flat/1500/water.ink_lobber/fire.f_core | seat1 | eliminated | 17.4 | 0.000 | 0.083 | 1520/1500 |
| flat/1500/fire.f_core/water.leviathan | seat1 | eliminated | 5.2 | 0.000 | 0.937 | 1500/1520 |
| flat/1500/water.leviathan/fire.f_core | seat0 | eliminated | 5.4 | 0.931 | 0.000 | 1520/1500 |
| flat/1500/fire.f_core/water.reef_runner | seat0 | eliminated | 20.7 | 0.221 | 0.000 | 1500/1500 |
| flat/1500/water.reef_runner/fire.f_core | seat1 | eliminated | 24.4 | 0.000 | 0.069 | 1500/1500 |
| flat/1500/fire.f_core/water.shellback | seat1 | eliminated | 22.1 | 0.000 | 0.959 | 1500/1575 |
| flat/1500/water.shellback/fire.f_core | seat0 | eliminated | 22.2 | 0.993 | 0.000 | 1575/1500 |
| flat/1500/fire.f_core/water.spoutling | seat0 | eliminated | 12.2 | 0.547 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/fire.f_core | seat1 | eliminated | 13.8 | 0.000 | 0.493 | 1500/1500 |
| flat/1500/fire.f_core/water_ai_mix | seat1 | eliminated | 15.0 | 0.000 | 0.760 | 1500/1580 |
| flat/1500/water_ai_mix/fire.f_core | seat0 | eliminated | 15.7 | 0.713 | 0.000 | 1580/1500 |
| flat/1500/fire.f_core/skai_ai_mix | seat1 | eliminated | 24.5 | 0.000 | 0.198 | 1500/1630 |
| flat/1500/skai_ai_mix/fire.f_core | seat1 | eliminated | 21.1 | 0.000 | 0.089 | 1630/1500 |
| flat/1500/fire.f_core/earth_ai_mix | seat1 | eliminated | 25.1 | 0.000 | 0.467 | 1500/1600 |
| flat/1500/earth_ai_mix/fire.f_core | seat0 | eliminated | 26.4 | 0.462 | 0.000 | 1600/1500 |
| flat/1500/fire.f_core/fire_ai_mix | seat1 | eliminated | 18.5 | 0.000 | 0.417 | 1500/1575 |
| flat/1500/fire_ai_mix/fire.f_core | seat0 | eliminated | 17.8 | 0.472 | 0.000 | 1575/1500 |
| flat/1500/fire.f_flak/skai.roc_rider | seat0 | eliminated | 14.6 | 0.294 | 0.000 | 1500/1600 |
| flat/1500/skai.roc_rider/fire.f_flak | seat1 | eliminated | 13.6 | 0.000 | 0.315 | 1600/1500 |
| flat/1500/fire.f_flak/skai.stormcaller | seat1 | eliminated | 17.6 | 0.000 | 0.100 | 1500/1520 |
| flat/1500/skai.stormcaller/fire.f_flak | seat1 | eliminated | 12.3 | 0.000 | 0.149 | 1520/1500 |
| flat/1500/fire.f_flak/skai.talon_archer | seat1 | eliminated | 16.3 | 0.000 | 0.407 | 1500/1500 |
| flat/1500/skai.talon_archer/fire.f_flak | seat0 | eliminated | 16.7 | 0.393 | 0.000 | 1500/1500 |
| flat/1500/fire.f_flak/skai.thunderhead | seat1 | eliminated | 9.8 | 0.000 | 0.400 | 1500/1590 |
| flat/1500/skai.thunderhead/fire.f_flak | seat0 | eliminated | 9.7 | 0.505 | 0.000 | 1590/1500 |
| flat/1500/fire.f_flak/skai.windrunner | seat1 | eliminated | 13.9 | 0.000 | 0.417 | 1500/1500 |
| flat/1500/skai.windrunner/fire.f_flak | seat0 | eliminated | 13.2 | 0.455 | 0.000 | 1500/1500 |
| flat/1500/fire.f_flak/water.grasper | seat1 | eliminated | 14.8 | 0.000 | 0.336 | 1500/1500 |
| flat/1500/water.grasper/fire.f_flak | seat0 | eliminated | 17.0 | 0.275 | 0.000 | 1500/1500 |
| flat/1500/fire.f_flak/water.ink_lobber | seat1 | eliminated | 12.1 | 0.000 | 0.365 | 1500/1520 |
| flat/1500/water.ink_lobber/fire.f_flak | seat0 | eliminated | 11.9 | 0.309 | 0.000 | 1520/1500 |
| flat/1500/fire.f_flak/water.leviathan | seat1 | eliminated | 4.7 | 0.000 | 0.766 | 1500/1520 |
| flat/1500/water.leviathan/fire.f_flak | seat0 | eliminated | 4.2 | 0.813 | 0.000 | 1520/1500 |
| flat/1500/fire.f_flak/water.reef_runner | seat1 | eliminated | 13.2 | 0.000 | 0.484 | 1500/1500 |
| flat/1500/water.reef_runner/fire.f_flak | seat0 | eliminated | 13.5 | 0.530 | 0.000 | 1500/1500 |
| flat/1500/fire.f_flak/water.shellback | seat1 | eliminated | 21.6 | 0.000 | 0.760 | 1500/1575 |
| flat/1500/water.shellback/fire.f_flak | seat0 | eliminated | 21.3 | 0.801 | 0.000 | 1575/1500 |
| flat/1500/fire.f_flak/water.spoutling | seat0 | eliminated | 18.9 | 0.259 | 0.000 | 1500/1500 |
| flat/1500/water.spoutling/fire.f_flak | seat1 | eliminated | 18.9 | 0.000 | 0.254 | 1500/1500 |
| flat/1500/fire.f_flak/water_ai_mix | seat1 | eliminated | 15.5 | 0.000 | 0.578 | 1500/1580 |
| flat/1500/water_ai_mix/fire.f_flak | seat0 | eliminated | 17.5 | 0.510 | 0.000 | 1580/1500 |
| flat/1500/fire.f_flak/skai_ai_mix | seat1 | eliminated | 17.7 | 0.000 | 0.307 | 1500/1630 |
| flat/1500/skai_ai_mix/fire.f_flak | seat0 | eliminated | 20.4 | 0.252 | 0.000 | 1630/1500 |
| flat/1500/fire.f_flak/earth_ai_mix | seat1 | eliminated | 24.7 | 0.000 | 0.254 | 1500/1600 |
| flat/1500/earth_ai_mix/fire.f_flak | seat0 | eliminated | 28.8 | 0.147 | 0.000 | 1600/1500 |
| flat/1500/fire.f_flak/fire_ai_mix | seat1 | eliminated | 20.9 | 0.000 | 0.262 | 1500/1575 |
| flat/1500/fire_ai_mix/fire.f_flak | seat0 | eliminated | 24.6 | 0.170 | 0.000 | 1575/1500 |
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
| flat/1500/skai.roc_rider/fire_ai_mix | seat1 | eliminated | 28.4 | 0.000 | 0.344 | 1600/1575 |
| flat/1500/fire_ai_mix/skai.roc_rider | seat0 | eliminated | 26.9 | 0.383 | 0.000 | 1575/1600 |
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
| flat/1500/skai.stormcaller/fire_ai_mix | seat1 | eliminated | 12.5 | 0.000 | 0.427 | 1520/1575 |
| flat/1500/fire_ai_mix/skai.stormcaller | seat0 | eliminated | 12.9 | 0.365 | 0.000 | 1575/1520 |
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
| flat/1500/skai.talon_archer/fire_ai_mix | seat1 | eliminated | 15.8 | 0.000 | 0.529 | 1500/1575 |
| flat/1500/fire_ai_mix/skai.talon_archer | seat0 | eliminated | 16.7 | 0.552 | 0.000 | 1575/1500 |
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
| flat/1500/skai.thunderhead/fire_ai_mix | seat0 | eliminated | 9.5 | 0.677 | 0.000 | 1590/1575 |
| flat/1500/fire_ai_mix/skai.thunderhead | seat1 | eliminated | 11.8 | 0.000 | 0.620 | 1575/1590 |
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
| flat/1500/skai.windrunner/fire_ai_mix | seat1 | eliminated | 13.1 | 0.000 | 0.587 | 1500/1575 |
| flat/1500/fire_ai_mix/skai.windrunner | seat0 | eliminated | 13.7 | 0.561 | 0.000 | 1575/1500 |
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
| flat/1500/water.grasper/fire_ai_mix | seat1 | eliminated | 14.1 | 0.000 | 0.497 | 1500/1575 |
| flat/1500/fire_ai_mix/water.grasper | seat0 | eliminated | 16.2 | 0.423 | 0.000 | 1575/1500 |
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
| flat/1500/water.ink_lobber/fire_ai_mix | seat1 | eliminated | 16.6 | 0.000 | 0.163 | 1520/1575 |
| flat/1500/fire_ai_mix/water.ink_lobber | seat1 | eliminated | 17.2 | 0.000 | 0.306 | 1575/1520 |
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
| flat/1500/water.leviathan/fire_ai_mix | seat0 | eliminated | 6.9 | 0.914 | 0.000 | 1520/1575 |
| flat/1500/fire_ai_mix/water.leviathan | seat1 | eliminated | 7.2 | 0.000 | 0.863 | 1575/1520 |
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
| flat/1500/water.reef_runner/fire_ai_mix | seat1 | eliminated | 14.6 | 0.000 | 0.540 | 1500/1575 |
| flat/1500/fire_ai_mix/water.reef_runner | seat0 | eliminated | 15.1 | 0.532 | 0.000 | 1575/1500 |
| flat/1500/water.shellback/water.spoutling | seat0 | eliminated | 17.5 | 0.970 | 0.000 | 1575/1500 |
| flat/1500/water.spoutling/water.shellback | seat1 | eliminated | 18.2 | 0.000 | 0.884 | 1500/1575 |
| flat/1500/water.shellback/water_ai_mix | seat0 | eliminated | 44.0 | 0.596 | 0.000 | 1575/1580 |
| flat/1500/water_ai_mix/water.shellback | seat1 | eliminated | 44.0 | 0.000 | 0.664 | 1580/1575 |
| flat/1500/water.shellback/skai_ai_mix | stalemate | dome_absorbed | 46.1 | 0.941 | 0.245 | 1575/1630 |
| flat/1500/skai_ai_mix/water.shellback | stalemate | dome_absorbed | 46.2 | 0.245 | 0.917 | 1630/1575 |
| flat/1500/water.shellback/earth_ai_mix | seat1 | eliminated | 26.8 | 0.000 | 0.615 | 1575/1600 |
| flat/1500/earth_ai_mix/water.shellback | seat0 | eliminated | 27.1 | 0.605 | 0.000 | 1600/1575 |
| flat/1500/water.shellback/fire_ai_mix | seat0 | eliminated | 39.5 | 0.261 | 0.000 | 1575/1575 |
| flat/1500/fire_ai_mix/water.shellback | seat1 | eliminated | 43.4 | 0.000 | 0.099 | 1575/1575 |
| flat/1500/water.spoutling/water_ai_mix | seat1 | eliminated | 12.7 | 0.000 | 0.724 | 1500/1580 |
| flat/1500/water_ai_mix/water.spoutling | seat0 | eliminated | 12.6 | 0.718 | 0.000 | 1580/1500 |
| flat/1500/water.spoutling/skai_ai_mix | seat1 | eliminated | 13.4 | 0.000 | 0.458 | 1500/1630 |
| flat/1500/skai_ai_mix/water.spoutling | seat0 | eliminated | 12.4 | 0.571 | 0.000 | 1630/1500 |
| flat/1500/water.spoutling/earth_ai_mix | seat1 | eliminated | 18.6 | 0.000 | 0.527 | 1500/1600 |
| flat/1500/earth_ai_mix/water.spoutling | seat0 | eliminated | 19.0 | 0.497 | 0.000 | 1600/1500 |
| flat/1500/water.spoutling/fire_ai_mix | seat1 | eliminated | 14.1 | 0.000 | 0.503 | 1500/1575 |
| flat/1500/fire_ai_mix/water.spoutling | seat0 | eliminated | 13.8 | 0.509 | 0.000 | 1575/1500 |
| flat/1500/water_ai_mix/skai_ai_mix | seat0 | eliminated | 13.6 | 0.687 | 0.000 | 1580/1630 |
| flat/1500/skai_ai_mix/water_ai_mix | seat1 | eliminated | 12.9 | 0.000 | 0.681 | 1630/1580 |
| flat/1500/water_ai_mix/earth_ai_mix | seat0 | eliminated | 36.1 | 0.136 | 0.000 | 1580/1600 |
| flat/1500/earth_ai_mix/water_ai_mix | seat1 | eliminated | 32.1 | 0.000 | 0.256 | 1600/1580 |
| flat/1500/water_ai_mix/fire_ai_mix | seat1 | eliminated | 29.9 | 0.000 | 0.091 | 1580/1575 |
| flat/1500/fire_ai_mix/water_ai_mix | seat1 | eliminated | 23.0 | 0.000 | 0.395 | 1575/1580 |
| flat/1500/skai_ai_mix/earth_ai_mix | seat1 | eliminated | 22.2 | 0.000 | 0.298 | 1630/1600 |
| flat/1500/earth_ai_mix/skai_ai_mix | seat0 | eliminated | 22.0 | 0.318 | 0.000 | 1600/1630 |
| flat/1500/skai_ai_mix/fire_ai_mix | seat1 | eliminated | 16.5 | 0.000 | 0.365 | 1630/1575 |
| flat/1500/fire_ai_mix/skai_ai_mix | seat0 | eliminated | 18.0 | 0.324 | 0.000 | 1575/1630 |
| flat/1500/earth_ai_mix/fire_ai_mix | seat0 | eliminated | 21.6 | 0.269 | 0.000 | 1600/1575 |
| flat/1500/fire_ai_mix/earth_ai_mix | seat1 | eliminated | 25.0 | 0.000 | 0.247 | 1575/1600 |
