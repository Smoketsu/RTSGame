<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 7701042219, 24 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 194e5eb8e8564b47; 24 games, 24 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | skai |
| --- | --- |
| skai | seat 12/24 [31.4, 68.6] (distinct 24) |

## Opening matrix

### skai (rows) against skai (columns)

| | skai_air | skai_fast_expand | skai_standard | skai_windrunner_pressure |
| --- | --- | --- | --- | --- |
| skai_air | games 1 (distinct 1) | 1/2 [9.5, 90.5] (distinct 2) | 0/3 [0.0, 56.2] (distinct 3) | 0/2 [0.0, 65.8] (distinct 2) |
| skai_fast_expand | 1/2 [9.5, 90.5] (distinct 2) | games 3 (distinct 3) | 5/5 [56.6, 100.0] (distinct 5) | - |
| skai_standard | 3/3 [43.8, 100.0] (distinct 3) | 0/5 [0.0, 43.4] (distinct 5) | games 4 (distinct 4) | 1/3 [6.1, 79.2] (distinct 3) |
| skai_windrunner_pressure | 2/2 [34.2, 100.0] (distinct 2) | - | 2/3 [20.8, 93.9] (distinct 3) | games 1 (distinct 1) |

Opening rows (draws, use share, mirror games against other openings, wins, distinct games, interval, cross games):

| faction | opening | draws | use share | mirror games | distinct | wins | cross games | cross wins |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| skai | skai_air | 9 | 0.188 | 7 | 7 | 1 | 0 | 0 |
| skai | skai_fast_expand | 13 | 0.271 | 7 | 7 | 6 | 0 | 0 |
| skai | skai_standard | 19 | 0.396 | 11 | 11 | 4 | 0 | 0 |
| skai | skai_windrunner_pressure | 7 | 0.146 | 5 | 5 | 4 | 0 | 0 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| skai | skai.perch_depot | 48 | 48 | 1.000 |
| skai | skai.perch_tower | 48 | 48 | 1.000 |
| skai | skai.roc_rider | 48 | 48 | 1.000 |
| skai | skai.roost | 48 | 48 | 1.000 |
| skai | skai.storm_spire | 48 | 48 | 1.000 |
| skai | skai.stormcaller | 10 | 48 | 0.208 |
| skai | skai.talon_archer | 48 | 48 | 1.000 |
| skai | skai.thunderhead | 35 | 48 | 0.729 |
| skai | skai.wind_baffle | 0 | 48 | 0.000 |
| skai | skai.wind_gate | 0 | 48 | 0.000 |
| skai | skai.windrunner | 48 | 48 | 1.000 |
| skai | skai.windspire | 48 | 48 | 1.000 |
| skai | skai.stormcaller_plans | 48 | 48 | 1.000 |
| skai | skai.thunderhead_plans | 48 | 48 | 1.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| skai | downdraft | 0 | 48 | 0.000 |
| skai | splash | 34 | 48 | 0.708 |
| skai | momentum | 48 | 48 | 1.000 |
| skai | wall | 0 | 48 | 0.000 |
| skai | gate | 0 | 48 | 0.000 |
| skai | static_defence | 48 | 48 | 1.000 |
| skai | expansion | 48 | 48 | 1.000 |
| skai | rare | 48 | 48 | 1.000 |
| skai | hq_move | 38 | 48 | 0.792 |
| skai | hq_last_stand | 0 | 48 | 0.000 |
| skai | core_capture | 48 | 48 | 1.000 |
| skai | cycle_pick | 6 | 48 | 0.125 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| skai | 300 | 48 | 245 | 195 |
| skai | 600 | 28 | 50 | 230 |
| skai | 900 | 4 | 25 | 180 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| skai mirror | 48 | 16.5 | 3.5 | 60.5 | 6 | 230 | 247.5 | 1787.5 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| skai mirror | 48 | 38 | 379.5 | 5 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| skai mirror | 180 | 48 | 4 | 1050 | 1380 | 11 | 2 | 45 |
| skai mirror | 300 | 48 | 7 | 2100 | 1787.5 | 25.5 | 3 | 62 |
| skai mirror | 450 | 48 | 11 | 3300 | 1902.5 | 44 | 5 | 99.5 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 6 of 26 items below 0.100: skai/skai.wind_baffle 0.000, skai/skai.wind_gate 0.000, skai/downdraft 0.000, skai/wall 0.000, skai/gate 0.000, skai/hq_last_stand 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: skai@300s common=245 rare=195, skai@600s common=50 rare=230, skai@900s common=25 rare=180
    CHECK balance_openings PASS openings judged=1 all within 0.100 to 0.900 of distinct mirror games (at least 10)
