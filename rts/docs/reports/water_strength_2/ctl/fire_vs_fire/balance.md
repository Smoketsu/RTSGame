<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 6428197350846, 24 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest c659d87052519dd5; 24 games, 24 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | fire |
| --- | --- |
| fire | seat 11/24 [27.9, 64.9] (distinct 24) |

## Opening matrix

### fire (rows) against fire (columns)

| | fire_artillery_tech | fire_pressure | fire_standard |
| --- | --- | --- | --- |
| fire_artillery_tech | games 4 (distinct 4) | 0/4 [0.0, 49.0] (distinct 4) | 1/7 [2.6, 51.3] (distinct 7) |
| fire_pressure | 4/4 [51.0, 100.0] (distinct 4) | games 3 (distinct 3) | 3/4 [30.1, 95.4] (distinct 4) |
| fire_standard | 6/7 [48.7, 97.4] (distinct 7) | 1/4 [4.6, 69.9] (distinct 4) | games 2 (distinct 2) |

Opening rows (draws, use share, mirror games against other openings, wins, distinct games, interval, cross games):

| faction | opening | draws | use share | mirror games | distinct | wins | cross games | cross wins |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire | fire_artillery_tech | 19 | 0.396 | 11 | 11 | 1 | 0 | 0 |
| fire | fire_pressure | 14 | 0.292 | 8 | 8 | 7 | 0 | 0 |
| fire | fire_standard | 15 | 0.313 | 11 | 11 | 7 | 0 | 0 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| fire | fire.brazier | 48 | 48 | 1.000 |
| fire | fire.ember_slinger | 48 | 48 | 1.000 |
| fire | fire.magma_crucible | 19 | 48 | 0.396 |
| fire | fire.magma_mortar | 19 | 48 | 0.396 |
| fire | fire.obsidian_gate | 0 | 48 | 0.000 |
| fire | fire.obsidian_wall | 0 | 48 | 0.000 |
| fire | fire.plasma_forge | 48 | 48 | 1.000 |
| fire | fire.pyroclast | 0 | 48 | 0.000 |
| fire | fire.skyburner | 48 | 48 | 1.000 |
| fire | fire.slag_pit | 48 | 48 | 1.000 |
| fire | fire.slagfist | 48 | 48 | 1.000 |
| fire | fire.vent_stack | 48 | 48 | 1.000 |
| fire | fire.magma_mortar_plans | 19 | 48 | 0.396 |
| fire | fire.pyroclast_plans | 0 | 48 | 0.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| fire | splash | 48 | 48 | 1.000 |
| fire | wall | 0 | 48 | 0.000 |
| fire | gate | 0 | 48 | 0.000 |
| fire | static_defence | 48 | 48 | 1.000 |
| fire | expansion | 48 | 48 | 1.000 |
| fire | rare | 48 | 48 | 1.000 |
| fire | hq_move | 47 | 48 | 0.979 |
| fire | hq_last_stand | 0 | 48 | 0.000 |
| fire | core_capture | 48 | 48 | 1.000 |
| fire | cycle_pick | 18 | 48 | 0.375 |
| fire | scorching | 48 | 48 | 1.000 |
| fire | burnout | 48 | 48 | 1.000 |
| fire | burnout_doused | 0 | 48 | 0.000 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| fire | 300 | 48 | 305 | 185 |
| fire | 600 | 22 | 55 | 185 |
| fire | 900 | 4 | 60 | 140 |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire mirror | 48 | 15 | 3 | 84 | 9 | 314.5 | 307.5 | 1757.5 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| fire mirror | 48 | 35 | 378 | 5.5 | 2 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| fire mirror | 180 | 48 | 2 | 680 | 1280 | 12 | 1 | 31 |
| fire mirror | 300 | 48 | 5 | 1700 | 1757.5 | 34 | 2 | 60 |
| fire mirror | 450 | 48 | 8 | 2720 | 1930 | 45 | 3 | 80 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 8 of 27 items below 0.100: fire/fire.obsidian_gate 0.000, fire/fire.obsidian_wall 0.000, fire/fire.pyroclast 0.000, fire/fire.pyroclast_plans 0.000, fire/wall 0.000, fire/gate 0.000, fire/hq_last_stand 0.000, fire/burnout_doused 0.000
    CHECK balance_predictor FAIL accuracy=0.693 correct=531 decided=766 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: fire@300s common=305 rare=185, fire@600s common=55 rare=185
    CHECK balance_openings FAIL outside 0.100 to 0.900 of distinct mirror games (at least 10): fire/fire_artillery_tech 1/11
