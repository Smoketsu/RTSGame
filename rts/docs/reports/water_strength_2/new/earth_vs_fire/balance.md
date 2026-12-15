<!-- balance.md: written by the balance harness --balance (rts/tools/BalanceHarness/BalanceRunner.cs); not a source file. -->
# Balance report: aggressive_s5

- Profile aggressive_s5 plays both slots; base seed 6428197350846, 24 games per cell, game cap 2400 s; factions swap on odd games.
- Content digest 10f15e2908c29393; 24 games, 24 distinct decided games, 0 undecided, 0 draws.
- Intervals are Wilson at z = 1.96 over distinct games (play signature); a cell shows wins/decided games.

## Faction matrix

Row faction's wins against the column faction; the diagonal is slot 0's win share in the mirror (seat).

| | earth | fire |
| --- | --- | --- |
| earth | seat - | 11/24 [27.9, 64.9] (distinct 24) |
| fire | 13/24 [35.1, 72.1] (distinct 24) | seat - |

## Opening matrix

### earth (rows) against earth (columns)

| | earth_siege | earth_standard |
| --- | --- | --- |
| earth_siege | - | - |
| earth_standard | - | - |

### earth (rows) against fire (columns)

| | fire_artillery_tech | fire_pressure | fire_standard |
| --- | --- | --- | --- |
| earth_siege | 2/3 [20.8, 93.9] (distinct 3) | 1/3 [6.1, 79.2] (distinct 3) | 0/5 [0.0, 43.4] (distinct 5) |
| earth_standard | 3/3 [43.8, 100.0] (distinct 3) | 2/5 [11.8, 76.9] (distinct 5) | 3/5 [23.1, 88.2] (distinct 5) |

### fire (rows) against fire (columns)

| | fire_artillery_tech | fire_pressure | fire_standard |
| --- | --- | --- | --- |
| fire_artillery_tech | - | - | - |
| fire_pressure | - | - | - |
| fire_standard | - | - | - |

Opening rows (draws, use share, mirror games against other openings, wins, distinct games, interval, cross games):

| faction | opening | draws | use share | mirror games | distinct | wins | cross games | cross wins |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth | earth_siege | 11 | 0.458 | 0 | 0 | 0 | 11 | 3 |
| earth | earth_standard | 13 | 0.542 | 0 | 0 | 0 | 13 | 8 |
| fire | fire_artillery_tech | 6 | 0.250 | 0 | 0 | 0 | 6 | 1 |
| fire | fire_pressure | 8 | 0.333 | 0 | 0 | 0 | 8 | 5 |
| fire | fire_standard | 10 | 0.417 | 0 | 0 | 0 | 10 | 7 |

## Unit use

Share of the faction's slot-games that trained (or completed) the definition at least once.

| faction | definition | used | slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | earth.bruiser | 24 | 24 | 1.000 |
| earth | earth.column_cluster | 24 | 24 | 1.000 |
| earth | earth.forge_ring | 24 | 24 | 1.000 |
| earth | earth.gravity_spire | 24 | 24 | 1.000 |
| earth | earth.guardian | 24 | 24 | 1.000 |
| earth | earth.lancer | 24 | 24 | 1.000 |
| earth | earth.quarry_hub | 24 | 24 | 1.000 |
| earth | earth.resonance_vault | 24 | 24 | 1.000 |
| earth | earth.sentinel | 24 | 24 | 1.000 |
| earth | earth.shaping_structure | 0 | 24 | 0.000 |
| earth | earth.siege_beast | 7 | 24 | 0.292 |
| earth | earth.stone_gate | 0 | 24 | 0.000 |
| earth | earth.stone_wall | 0 | 24 | 0.000 |
| earth | earth.guardian_plans | 24 | 24 | 1.000 |
| earth | earth.siege_beast_plans | 11 | 24 | 0.458 |
| fire | fire.brazier | 24 | 24 | 1.000 |
| fire | fire.ember_slinger | 24 | 24 | 1.000 |
| fire | fire.magma_crucible | 6 | 24 | 0.250 |
| fire | fire.magma_mortar | 6 | 24 | 0.250 |
| fire | fire.obsidian_gate | 0 | 24 | 0.000 |
| fire | fire.obsidian_wall | 0 | 24 | 0.000 |
| fire | fire.plasma_forge | 24 | 24 | 1.000 |
| fire | fire.pyroclast | 0 | 24 | 0.000 |
| fire | fire.skyburner | 24 | 24 | 1.000 |
| fire | fire.slag_pit | 24 | 24 | 1.000 |
| fire | fire.slagfist | 24 | 24 | 1.000 |
| fire | fire.vent_stack | 24 | 24 | 1.000 |
| fire | fire.magma_mortar_plans | 6 | 24 | 0.250 |
| fire | fire.pyroclast_plans | 0 | 24 | 0.000 |

## Mechanic use

Share of the faction's applicable slot-games with at least one use.

| faction | mechanic | used | applicable slot-games | share |
| --- | --- | ---: | ---: | ---: |
| earth | splash | 2 | 24 | 0.083 |
| fire | splash | 24 | 24 | 1.000 |
| earth | shield_dome | 22 | 24 | 0.917 |
| earth | wall | 0 | 24 | 0.000 |
| fire | wall | 0 | 24 | 0.000 |
| earth | gate | 0 | 24 | 0.000 |
| fire | gate | 0 | 24 | 0.000 |
| earth | static_defence | 24 | 24 | 1.000 |
| fire | static_defence | 24 | 24 | 1.000 |
| earth | expansion | 24 | 24 | 1.000 |
| fire | expansion | 24 | 24 | 1.000 |
| earth | rare | 24 | 24 | 1.000 |
| fire | rare | 24 | 24 | 1.000 |
| earth | hq_move | 21 | 24 | 0.875 |
| fire | hq_move | 24 | 24 | 1.000 |
| earth | hq_last_stand | 0 | 24 | 0.000 |
| fire | hq_last_stand | 0 | 24 | 0.000 |
| earth | core_capture | 24 | 24 | 1.000 |
| fire | core_capture | 24 | 24 | 1.000 |
| earth | cycle_pick | 12 | 24 | 0.500 |
| fire | cycle_pick | 14 | 24 | 0.583 |
| earth | raise_ground | 22 | 24 | 0.917 |
| earth | recast | 0 | 24 | 0.000 |
| fire | scorching | 24 | 24 | 1.000 |
| fire | burnout | 24 | 24 | 1.000 |
| fire | burnout_doused | 0 | 24 | 0.000 |

Not measurable as "used" from events or state today:

- focus fire, kiting and retreats: AI micro; only its commands show it, no event or state does.
- regeneration and Windstorm range: passive or global, not a choice.
- tech choices as such: covered by the unit use table: each tech structure is a definition.

## Unspent resources

Lower median of the bank over the slot-games still running at the time (n).

| faction | time (s) | n | common | rare |
| --- | ---: | ---: | ---: | ---: |
| earth | 300 | 24 | 340 | 190 |
| earth | 600 | 7 | 25 | 190 |
| earth | 900 | 0 | - | - |
| fire | 300 | 24 | 600 | 225 |
| fire | 600 | 7 | 55 | 190 |
| fire | 900 | 0 | - | - |

## Production and defence metrics

Median over the cell's slot-games (the mean of the two middle values for an even count); cells are the slot's faction in a cross or a mirror matchup. Window 600 s; raid radius 12 tiles; income 240-300 is the sum of the income buckets covering 240 to 300 s (slot-games whose last bucket had not started are left out).

| cell | slot-games | worker_losses | worker_fed_losses | raid_seconds | raid_unanswered_edge_seconds | bank_mean | bank at 300 s | income 240-300 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 24 | 15 | 2 | 84 | 12 | 222.5 | 352.5 | 1750 |
| fire cross | 24 | 10.5 | 2 | 79.5 | 13.5 | 615 | 615 | 1802.5 |

Overrun cut (reported only, not a bar): overrun_second is the first second at which enemy army supply near the slot's base reached 20 (median over the slot-games that reached it); the pre-overrun counts are the losses before it (all losses when never).

| cell | slot-games | reached overrun | overrun_second | worker_losses_pre_overrun | worker_fed_losses_pre_overrun |
| --- | ---: | ---: | ---: | ---: | ---: |
| earth cross | 24 | 19 | 366 | 5 | 1 |
| fire cross | 24 | 16 | 406 | 5 | 1 |

Samples (null after the game's end are left out). The last two columns are the median of producers x 1000 / income_60 and of capacity x 60 / income_60 per slot-game (integer division; slot-games with income_60 0 left out).

| cell | time (s) | n | producers | capacity | income_60 | army_supply | producers x 1000 / income_60 | capacity x 60 / income_60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| earth cross | 180 | 24 | 2 | 680 | 1260 | 12 | 1 | 32 |
| earth cross | 300 | 24 | 5 | 1700 | 1750 | 25 | 2 | 57 |
| earth cross | 450 | 24 | 7 | 2380 | 1822.5 | 40.5 | 3 | 75.5 |
| fire cross | 180 | 24 | 2 | 680 | 1282.5 | 14 | 1 | 31.5 |
| fire cross | 300 | 24 | 5 | 1700 | 1802.5 | 38 | 2 | 57 |
| fire cross | 450 | 24 | 8 | 2720 | 2125 | 52.5 | 3 | 75.5 |

## Trust checks

Bars are placeholders for the developer (balance_report.json).

    CHECK balance_use FAIL 16 of 55 items below 0.100: earth/earth.shaping_structure 0.000, earth/earth.stone_gate 0.000, earth/earth.stone_wall 0.000, fire/fire.obsidian_gate 0.000, fire/fire.obsidian_wall 0.000, fire/fire.pyroclast 0.000, fire/fire.pyroclast_plans 0.000, earth/splash 0.083, earth/wall 0.000, fire/wall 0.000, earth/gate 0.000, fire/gate 0.000, earth/hq_last_stand 0.000, fire/hq_last_stand 0.000, earth/recast 0.000, fire/burnout_doused 0.000
    CHECK balance_predictor FAIL accuracy=0.708 correct=543 decided=767 bar=0.850
    CHECK balance_unspent FAIL over bars common=400 rare=150: earth@300s common=340 rare=190, earth@600s common=25 rare=190, fire@300s common=600 rare=225, fire@600s common=55 rare=190
    CHECK balance_openings PASS openings judged=0 all within 0.100 to 0.900 of distinct mirror games (at least 10)
