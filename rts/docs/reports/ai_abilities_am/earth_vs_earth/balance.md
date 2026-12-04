<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 20261207, 24 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest aa736c526c85b0f0; 24 games, 24 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth |
| --- | --- |
| earth | seat 12/24 [31.4, 68.6] (distinct 24) |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_guardian_line | earth_siege | earth_standard |
| --- | --- | --- | --- |
| earth_guardian_line | - | 3/3 [43.8, 100.0] (distinct 3) | 6/7 [48.7, 97.4] (distinct 7) |
| earth_siege | 0/3 [0.0, 56.2] (distinct 3) | games 3 (distinct 3) | 4/6 [30.0, 90.3] (distinct 6) |
| earth_standard | 1/7 [2.6, 51.3] (distinct 7) | 2/6 [9.7, 70.0] (distinct 6) | games 5 (distinct 5) |

Opening rows (draws, use share, mirror games against other openings, wins, distinct games, interval, cross games):

| faction | opening | draws | use share | mirror games | distinct | wins | cross games | cross wins |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth | earth_guardian_line | 10 | 0.208 | 10 | 10 | 9 | 0 | 0 |
| earth | earth_siege | 15 | 0.313 | 9 | 9 | 4 | 0 | 0 |
| earth | earth_standard | 23 | 0.479 | 13 | 13 | 3 | 0 | 0 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | earth.bruiser | 48 | 48 | 1.000 |
| earth | earth.column_cluster | 48 | 48 | 1.000 |
| earth | earth.forge_ring | 48 | 48 | 1.000 |
| earth | earth.gravity_spire | 48 | 48 | 1.000 |
| earth | earth.guardian | 48 | 48 | 1.000 |
| earth | earth.lancer | 48 | 48 | 1.000 |
| earth | earth.quarry_hub | 48 | 48 | 1.000 |
| earth | earth.resonance_vault | 48 | 48 | 1.000 |
| earth | earth.sentinel | 48 | 48 | 1.000 |
| earth | earth.shaping_structure | 0 | 48 | 0.000 |
| earth | earth.siege_beast | 10 | 48 | 0.208 |
| earth | earth.stone_gate | 0 | 48 | 0.000 |
| earth | earth.stone_wall | 0 | 48 | 0.000 |
| earth | earth.guardian_plans | 48 | 48 | 1.000 |
| earth | earth.siege_beast_plans | 15 | 48 | 0.313 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | splash | 6 | 48 | 0.125 |
| earth | shield_dome | 48 | 48 | 1.000 |
| earth | wall | 0 | 48 | 0.000 |
| earth | gate | 0 | 48 | 0.000 |
| earth | static_defence | 48 | 48 | 1.000 |
| earth | expansion | 48 | 48 | 1.000 |
| earth | rare | 48 | 48 | 1.000 |
| earth | hq_move | 46 | 48 | 0.958 |
| earth | hq_last_stand | 0 | 48 | 0.000 |
| earth | core_capture | 48 | 48 | 1.000 |
| earth | cycle_pick | 26 | 48 | 0.542 |
| earth | raise_ground | 48 | 48 | 1.000 |
| earth | recast | 0 | 48 | 0.000 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| earth | 300 | 48 | 375 | 215 |
| earth | 600 | 26 | 65 | 160 |
| earth | 900 | 2 | 15 | 145 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth mirror | 48 | 16 | 3 | 73 | 8 | 331.5 | 380 | 1725 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth mirror | 48 | 42 | 414.5 | 5 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth mirror | 180 | 48 | 2 | 680 | 1250 | 12 | 1 | 32 |
| earth mirror | 300 | 48 | 4 | 1360 | 1725 | 32 | 2 | 47 |
| earth mirror | 450 | 48 | 7 | 2380 | 2012.5 | 56.5 | 3 | 71 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 7 of 28 items below 0.100: earth/earth.shaping_structure 0.000, earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, earth/wall 0.000, earth/gate 0.000, earth/hq_last_stand 0.000, earth/recast 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@300s common=375 rare=215, earth@600s common=65 rare=160
    CHECK balance_openings PASS openings judged=2 all within 0.100 to 0.900 of distinct mirror games (at least 10)
