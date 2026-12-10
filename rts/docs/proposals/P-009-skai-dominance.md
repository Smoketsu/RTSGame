<!-- rts/docs/proposals/P-009-skai-dominance.md: proposal (4 Dec 2026) on why Skai beats every faction in the 72-game AI cells on prototype_1v1 while passing every fight bar: diagnosis from the committed per-game records and fight sweeps, scratch fight sweeps of the armies the AIs actually train, a 20-game single-game probe on spent seeds, the split into unit numbers, AI behaviour and map; revision 2 (same day) leads with the developer's direction "make the towers stronger, so that early rush fails" (option E): today's towers, why they do not stop the push, exact values, a 112-game single-game probe of six tower and AI variants, what moves, the re-ranked options, bars, the human-player picture, open questions; revision 3 (same day) adds the developer's option F, towers that deal double damage to flyers: air units per faction, shots-to-kill arithmetic, the Gravity Spire grounding rule, a 48-game probe, the proposed E-lite plus F combination; revision 4 (10 Dec 2026) measures the held option D (Momentum damage per stack) with the fight-tool kite control and paired AI games on the re-measure seed (rts/docs/reports/skai_momentum). No code, data, test or bar is changed by this file. Index: rts/docs/proposals/README.md. -->
# P-009: Why Skai wins every AI cell

Written 4 Dec 2026 against `main` at `a6ecc31`; revision 2 the same day, against `be640a6`, after the developer's direction: **"Make the towers stronger, so that early rush fails."** Revision 3 the same day, against `ec4c6ff`, after his further direction: **"have them [towers] deal extra damage to flying units, that way a ground army has to pave the way for flying harassers."** **Status: approved 4 Dec 2026 (revision 3 parts: E-lite plus F tower values, one build-order tower per AI opening at 12 supply, and the kite-aware AI unit choice, option A).** Built as one data change with one re-pin: `reports/p009_p011/README.md`. **Not built:** the fight-tool kite control (a separate package) and every other option (E alone, E + F, D Momentum, the H, B and C rules). Skai's own unit numbers are unchanged (only the Perch Tower, like the other three towers, changed). One code change was needed: the profile loader now accepts `predictor_kite_factor` under `predictor_model` `sim` and ignores it there, so the Earth and Fire plan blocks stay identical in every profile. Every number is still a placeholder.

## Decision asked (three lines)

1. **Lead option: E-lite plus F, for all four factions' towers.**
   - Towers deal **double damage to flyers** (`air_damage_multiplier` 2).
   - Ground damage x1.5 (7 to 10, 6 to 9), range 7 to 8, health x1.5, build 20 to 15 s, a quarter damage against structures.
   - One AI rule: one tower in every opening's build order at 12 supply.
   - A Roc raid then needs 7 to 10 Rocs to break one tower (2 to 3 today), so flyers need a ground army to clear the way.
2. **The probes say towers do not change who wins AI games.** In 108 Skai-cell games across nine tower and AI variants (sections 6.4 and 6.7) the non-Skai side won 1, as in the 12 base games. The AIs lose their armies in the field between 210 and 300 s, out of tower range and before any Roc arrives. Stronger towers make Skai pay: 12 to 23 Windrunners per assault on a towered base, and more Roc Riders lost against Water (26 in 4 games with F against 11). Skai then still wins later.
3. **Recommendation: build E-lite plus F for the playtest**, because a human defender who holds at the towers gets the full benefit against both the ground push and the Roc raids. For the AI cells pair it with option A and the fight-tool kite control; the next lever is Skai's Momentum (option D), after the playtest. **Correction to the brief:** Skai against Water is not balanced. Water has won 0 of 72 in every committed run (section 1).

## 1. The cells

`aggressive_s5` both slots, `prototype_1v1`, 72 games, factions swap seats on odd games.

| Cell | Non-Skai wins | Source |
| --- | --- | --- |
| Earth against Skai | 0 of 72 (twice) | `reports/earth_first/earth_vs_skai`, `reports/ai_abilities_am/earth_vs_skai` |
| Fire against Skai | 5 of 72 | `reports/fire_fm/fire_vs_skai` |
| Water against Skai | **0 of 72** in every run since `balance_first` | `reports/ai_water_fixes/self_s5`, `reports/ai_midgame/self_s5`, `reports/roster_numbers_2/main_after`, `reports/ai_pd/balance`; candidates: `reports/ai_kite` 3 of 72, `reports/ai_reef_defence` 0 of 72 |
| For contrast: Earth against Water, Fire against Water, Fire against Earth | Earth 66 then 38 of 72; Fire 71 of 72; Fire 56 of 72 | `earth_first`, `ai_abilities_am`, `fire_fm` |

## 2. Where the game is decided (per-game records, medians)

From each cell's `balance.jsonl` (`summary0`/`summary1`; income buckets are 30 s; army supply is sampled at 180, 300 and 450 s). "Against Skai" is the non-Skai slot; "Same faction elsewhere" is that faction against a non-Skai opponent.

| Quantity | Earth vs Skai (E-M / A-M) | Earth vs Water (E-M / A-M) | Fire vs Skai | Fire vs Water | Water vs Skai (`ai_water_fixes/self_s5`) |
| --- | --- | --- | --- | --- | --- |
| Common income to 300 s, own / opponent | 5,850 / 6,125; 5,775 / 6,145 | 6,190 / 5,995; 6,085 / 6,015 | 6,043 / 6,203 | 6,335 / 5,980 | 5,955 / 6,423 |
| Workers at 300 s, own | 22; 20.5 | 26; 25 | 22 | 26 | 22 |
| Non-worker spend to 300 s, own / opponent | 4,400 / 4,388; 4,250 / 4,400 | 4,500 / 4,200 | 4,438 / 4,625 | 4,525 / 4,575 | 4,575 / 4,450 |
| Army supply 180 / 300 / 450 s, own | 12 / 16 / 24; 10 / 12 / 17 | 12 / 34 / 62; 12 / 28 / 50.5 | 10 / 18 / 29 | 14 / 38 / 67.5 | 12 / 28 / 12 |
| Skai army supply 180 / 300 / 450 s | 14 / 32 / 62; 13 / 33 / 64 | | 13 / 29.5 / 56 | | 13 / 33 / 67 |
| Workers lost: total / before overrun | 32.5 / 6; 26.5 / 6 | 9.5 / 5; 14.5 / 5 | 24 / 9.5 | 8.5 / 5 | 34 / 5 |
| Overrun second | 316; 330 | | 359 | | 325 |
| Raid seconds; unanswered | 122.5; 7.5 | 68.5; 7 | 110.5; 6 | 71; 6 | 105.5; 5 |
| Skai harass squads; worker kills by harass | 5; 2 | | 5; 3 | | 4; 3 |
| Skai mean bank, common | 677; 761 | | 365 | | 929 |

Readings (measured):

- **Same money, smaller army.** Against Skai the non-Skai side earns 3 to 8 percent less common by 300 s and spends the same on non-worker items (4,250 to 4,575 against Skai's 4,388 to 4,625). Its army at 300 s is 12 to 18 supply (Water 28) against 28 to 38 for the same faction elsewhere. Losing 5 percent of income would cost about 3 supply of army; the gap is 16 to 22. **The army is traded away between 180 and 300 s.**
- **Worker raids are not the cause.** Losses before the overrun are 5 to 9.5, against 5 elsewhere; harass kills 2 to 3 workers per game; unanswered raid seconds (5 to 7.5) equal the other cells (5 to 8). The 27 to 34 workers lost per game die after the army is beaten (E-M: 6 of 32.5 before the overrun).
- **Skai does not out-spend.** It floats a 365 to 929 common bank; it wins on trades, as `proposals/skai_early_numbers.md` 1.1 found against Water.

## 3. The four signatures, explained

- **About 19 Roc Riders per game.** Skai's first Roc is at a median 281 s (E-M), 283 s (F-M) and 274 s (Water). That is after the 180 to 300 s collapse and just before the overrun (316 to 359 s). In a scratch damage trace against Water, the Roc did 7 percent of Skai's damage from 210 to 300 s; the Windrunner did 63 percent and the Talon 30 percent (`skai_early_numbers.md` 1.2). The Rocs are bought later from the floated bank and clean up. Trial evidence: delaying the Roc by building it in 40 s left Water at 0 of 36 (same proposal).
- **27 to 32 Earth workers lost.** Mostly after the overrun (above).
- **Fire's army is 29 at 450 s against Skai although 0.78 of what it trains hits air.** Against Skai, Fire trains 0.454 Skyburner, 0.327 Ember Slinger and 0.214 Slagfist (`fire_fm/README.md`). In the committed sweep the Skyburner, a blast weapon (x0.75 against light armour), **loses to the Windrunner by -0.44 and to the Talon by -0.40** at 1500. Those two units are about 80 percent of what Skai trains (69 Windrunners and 17 Talons per game against 17 Rocs). The Ember Slinger beats them (+0.23, +0.32) and does as well against the Roc (+0.29 against the Skyburner's +0.30). Fire's anti-air share is high, but the anti-air unit it picks is the wrong one for Skai's ground mass. `specs/fire_faction.md` 4.4 calls the Skyburner a specialist for that reason.
- **22 of 72 games end before Earth's first Guardian** (`ai_abilities_am`). Earth is overrun at 316 to 330 s, and its first Guardian comes at a median 344 s.

## 4. Fights against games

**Plain fights favour the others even with the armies the AIs really train.** Scratch sweep (`--fights` with the shipped data and a scratch settings file, the settings' base seed 20261118 already used by F-M; recipes from the trained shares above). At 3000, mean of both seats, non-Skai view:

| Non-Skai army (recipe) | Skai as trained against Fire (4 Windrunner, 1 Talon, 1 Roc) | Skai as trained against Earth (5 Windrunner, 2 Roc, 1 Talon) |
| --- | --- | --- |
| Fire as trained (2 Ember Slinger, 1 Slagfist, 3 Skyburner), 2800 value | **+0.41** (Skai 3000) | +0.66 (Skai 2625) |
| Earth as trained (5 Bruiser, 4 Lancer, 1 Sentinel), 2450 | +0.52 (Skai 3000, mismatched by more than 15 percent) | **+0.65** (Skai 2625) |
| Water as trained (3 Pummeler, 2 Reef Runner, 1 Shellback, 1 Spoutling; `skai_early_numbers.md` 1.1), 3000 | **+0.79** | +0.85 |

The spec mixes agree: `fire_ai_mix` +0.336, `earth_ai_mix` +0.308 and `water_ai_mix` about +0.68 against `skai_ai_mix` (`fire_fm`, `earth_first`, scratch run).

**What games have that fights do not:**

1. **The AI's kite rule (measured).** Rule D.6.2 (`AiBrainFight.TryKite`, on in `aggressive_s5`: gap 2 tiles, speed ratio 0.8) makes a ranged unit step back from a melee enemy. From the unit data: the Windrunner (range 4, speed 3.5) and the Talon (range 6, speed 2.5) kite the Bruiser (range 1, 2.2), the Slagfist (1, 2.6) and the Pummeler (1, 3.0). No Earth, Fire or Water unit kites a Skai unit: none is both fast enough and long-ranged enough, and the rule only fires against melee. Measured with a scratch kite pass in the fight tool (`specs/roster_numbers_1.md` 1.2): Pummeler against Windrunner goes from +0.61 (attack-move) to -0.61 (kited); against Talon from +0.56 to -0.71. Melee units are 48 percent of what Earth trains against Skai (Bruiser), 21 percent of Fire's (Slagfist) and about 37 percent of Water's (Pummeler).
2. **Momentum while kiting (inference).** Momentum (`tuning/momentum.json`: +4 percent damage and speed per stack, 5 stacks, 1 stack per second moving, drains after 1.5 s still) counts a kite step as moving (`MomentumMechanic`: `LastSelfMoveTick`). In plain fights units stop to shoot and their stacks drain, so the fight tool barely sees it: halving `damage_bonus_per_stack` to 0.02 in a scratch sweep moved Skai's mean margin over its 228 cross-faction fights at 1500 by only -0.015 (1 winner flip). A Windrunner that kites keeps close to +20 percent damage. The kited figures in point 1 already include this, because RN-1's instrument ran the real simulation, but they cannot separate the two.
3. **Fight choice and speed (not measured).** Skai's ground army moves at 3.5 (2.5 for Talons) against 2.2 to 2.6, so Skai picks where it fights. Fire's loss (only 21 percent melee) is not fully explained by points 1 and 2; Fire's Skyburner share (section 3) and this are the rest.

## 5. Where the dominance comes from

| Source | Verdict | Evidence |
| --- | --- | --- |
| (a) Skai unit and economy numbers: cost efficiency | **Not the cause** in plain fights | section 4: Skai loses at equal value to every trained army |
| (a) Speed and range of Windrunner and Talon | **Main cause, through (b)'s kite rule and Momentum** | data plus RN-1's measured flip |
| (a) Flyers ignoring terrain and walls | **Not the cause in AI games** | no AI builds a wall: 0 walls or gates completed per game in all four Skai cells (records); Rocs arrive after the collapse |
| (a) Worker raiding, economy | Minor: about 5 percent income, 3 supply | section 2 |
| (a) Tech timing (Roc 281 s, Thunderhead 381 to 413 s) | Not the cause | after the collapse |
| (b) AI: kite rule one-sided; counter mix ignores it | **Main cause** | `aggressive_s5` has no `predictor_kite_factor`, so Earth, Fire and Water pick melee units against kiters |
| (b) AI: Fire's Skyburner share | **Cause for Fire** | section 3; the plan weight does not steer it (probe, section 6) |
| (b) AI: no worker-line defence | Minor | unanswered raid seconds equal other cells; PD-5 ran raid rules and Skai still won 72 of 72 (`reports/ai_pd`) |
| (c) The map | **Not separated** | every cell is on `prototype_1v1`; no other map on current data |

## 6. Option E: stronger defensive towers (the developer's direction)

### 6.1 The towers today

Each faction has one static defence (`is_static_defence`, 1 supply from `tuning/supply.json`, at most 6 per base). None needs tech; all hit ground and air. Earliest possible completion is about 25 s into a match: 200 starting common, 2 s placement (`economy.json` `worker_placement_seconds`), a 20 s build and the walk. Data from `rts/data/units/<faction>/`:

| Faction | ID | Cost | Build | Health (armour) | Weapon | DPS | Range | Air | Extra |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Skai | `skai.perch_tower` | 100 common | 20 s | 300 (structure) | 7 kinetic, 1.0 s | 7 | 7 | yes | |
| Water | `water.coral_turret` | 100 | 20 s | 320 | 6 drench, 1.0 s | 6 | 7 | yes | |
| Earth | `earth.gravity_spire` | 100 | 20 s | 320 | 6 kinetic, 1.0 s | 6 | 7 | yes | Gravity Pull: grounds flyers, radius 2, cooldown 30 s |
| Fire | `fire.brazier` | 100 | 20 s | 300 | 7 kinetic, 1.0 s | 7 | 7 | yes | |

**What the `aggressive_s5` AI builds.** Towers are never in a build order. Rule SD builds one only after a raid (`static_defence_after_raids` 1, `raid_min_supply` 3), on a ring 2 to 4 tiles from the raided drop-off. It builds at most 2 per base (`static_defence_max_per_base`), and towers may be worth at most 0.15 of the army's value (`static_defence_max_value_share`). The probe's base traces (section 6.4) show the first tower at 150 s for Water and 210 to 270 s for Earth and Fire, with 0 to 2 towers by 300 s. Committed records give per-game totals: Earth 2.6 to 3.35 Gravity Spires, Fire 3.31 Braziers, Water 2.89 Coral Turrets, Skai 3.3 to 4.4 Perch Towers. Earth and Fire's towers therefore arrive in the middle of the 180 to 300 s window, one or two at a time.

### 6.2 Why towers do not stop the push today

- **Range is not the problem.** At 7 tiles a tower out-ranges the Talon (6) and the Windrunner (4) and covers 7 tiles around itself. The push does not need to fight it: the decisive losses happen elsewhere (6.4).
- **Damage and health are small next to a 30-supply army.** Against light armour (x1.0) a tower needs 9 s for a Windrunner (60 health) and 13 s for a Talon (90). Against structure armour Skai's kinetic shots do half damage, so 10 Windrunners and 4 Talons do about 54 per second and kill a 300-health tower in about 6 s, before it kills one unit.
- **Cost.** 100 common and 1 supply buys about 1.3 Windrunners. The tower's 7 per second is less than the 7.5 of one 75-common Windrunner, but it is about four times as hard to kill. Per common it is a tank, not a damage dealer, and the AI's 0.15 value cap keeps it to one or two.

### 6.3 Proposed values (option E)

The same change for all four towers, Skai's included, so mirrors stay symmetric. Data files `rts/data/units/{skai/perch_tower,water/coral_turret,earth/gravity_spire,fire/brazier}.json`:

| Key | Now | Proposed | Why |
| --- | --- | --- | --- |
| `weapon.damage` | 7 (Perch Tower, Brazier), 6 (Coral Turret, Gravity Spire) | **14, 12** | x2: a tower kills a Windrunner in about 4 to 5 s |
| `weapon.range_tiles` | 7 | **8** | out-ranges the Talon by 2 and the Roc (5) by 3; still under the Siege Beast and Leviathan (9), so artillery can still siege towers |
| `max_health` | 300, 320 | **450, 480** | survives the first volley of a 15-unit push (about 8 s) |
| `build_seconds` | 20 | **15** | an answer can come in time |
| `weapon.structure_damage_multiplier` (new on these units; existing key, used by the Skyburner) | absent (1) | **0.25** | towers cannot be used to push buildings (anti tower-creep) |

**AI rule (data only):** in `aggressive_s5` (or first in a candidate profile), add `{ "structure": "<faction tower>", "count": 1, "at_supply_used": 12 }` to the faction `build_order` and to every opening's `build_order`, before the first step above 12 supply. That is 18 steps in all, and the profile loader accepts any structure with a footprint. The probe places the tower at about 120 s. Without this rule the stronger towers still arrive only after the first raid.

Not proposed: a bonus against light units (no such weapon key exists; it would need code); range 9 or more (out-ranges the artillery); cheaper towers (the 0.15 value cap, not the price, limits the AI).

### 6.4 Probe (scratch, measured)

Single games, `--trace`, `aggressive_s5` both slots, `prototype_1v1`, games 0 to 3 of each cell on spent seeds: `earth_vs_skai` 20261207, `fire_vs_skai` 20261211, `skai_vs_water` 20261213, side check `fire_vs_water` 20261211. Base games reproduced their committed records (state hash for the Earth and Fire cells; for `skai_vs_water` the same winner and end tick, with a hash that differs because current code hashes more state). Variants on scratch copies of `rts/data`, deleted after:

- **T**: the 6.3 tower values.
- **B**: the build-order tower only.
- **TB**: both.
- **T2B**: towers x3 damage, range 9, health 600 and 640, 15 s, structure 0.25, plus B, as an upper bound.
- **H**: AI only, kite-aware everywhere: `fight_kite_factor` 0.4 and `use_defence_hold` true (rules FK and DH, `aggressive_s5_mid`) plus option A's `predictor_kite_factor` 0.4 for Earth, Fire and Water.
- **TBH**: TB plus H.

Non-Skai wins of 4 | median end tick | non-Skai army supply at 300 s (per game) | non-Skai towers at 300 s:

| Variant | Earth vs Skai | Fire vs Skai | Water vs Skai | Fire vs Water (Fire wins) |
| --- | --- | --- | --- | --- |
| base | 0, 9763, 10/6/26/10, 1/1/2/0 | 1, 12327, 18/6/22/18, 1/1/1/0 | 0, 10730, 20/34/29/20, 2/2/2/2 | 4, 13007 |
| T | 0, 11060, 12/12/14/12, 1/1/2/1 | 0, 11101, 16/10/16/22, 1/1/1/1 | 0, 11458, 31/32/34/25, 2/2/2/2 | 4, 9922 |
| B | 0, 8944, 12/9/20/4, 1/1/2/1 | 0, 12952, 28/20/10/6, 2/2/1/1 | 0, 10425, 15/33/18/24, 2/2/2/2 | 4, 11249 |
| TB | 0, 9178, 8/9/14/6, 1/1/2/1 | 0, 11973, 34/20/24/10, 2/2/1/1 | 0, 10761, 33/33/20/33, 2/2/2/2 | 4, 10141 |
| T2B | 0, 9782, 4/9/14/4, 1/1/2/1 | 1, 12248, 28/24/18/14, 1/2/1/1 | 0, 12660, 27/34/22/33, 2/2/1/2 | 4, 11613 |
| H | 0, 9486, 22/12/18/12, 2/0/2/1 | 0, 10425, 16/30/20/12, 2/1/2/1 | 0, 13902, 34/23/24/20, 2/2/2/2 | 4, 15033 |
| TBH | 0, 9343, 28/21/32/8, 1/1/2/1 | 0, 10689, 16/16/20/10, 2/2/1/1 | 0, 10124, 34/42/26/13, 2/2/1/2 | 4, 11526 |

Skai's army at 300 s stayed at 22 to 43 supply in every variant.

Readings:

- **The rush does not fail in AI games.** 1 non-Skai win in 72 variant games (T2B Fire game 0), against 1 in 12 base games (base Fire game 2). Four games per cell detect only large effects, but no variant shows one.
- **Why (traces).** The non-Skai army leaves its towers: stance `Attack` or `Defend` at 210 to 300 s with the army 15 to 30 tiles from the HQ. It is beaten there; for example Earth TB game 0 lost 5 and 5 Bruisers in two 30-s samples for 1 Windrunner. Skai then kills workers and expansion drop-offs (13 Quarriers and 2 Quarry Hubs, 270 to 330 s, same game). Main-base towers 2 to 4 tiles from the HQ never see that fight. Rules FK and DH (H, TBH) did not keep the army home (`Attack` stances at 300 s remain).
- **What the towers do change.** Water games last longer with stronger towers (median end 11,458 to 12,660 ticks against 10,730), and Water's army at 300 s is larger under T (median 31.5 against 24.5). When Skai assaults a T2B base it loses 23 and then 12 Windrunners in two waves (Water game 1, 540 to 600 s).
- **Skai then wins later.** In the games that held at 300 s Skai had 12 to 14 Roc Riders by 540 to 600 s and a larger economy (the defender had lost expansions), and won. The next lever is not more tower: it is the field fight (kiting, section 4) and Skai's late air.
- **Non-Skai side effect:** Fire against Water stays 4 of 4 in every variant; end ticks move both ways (9,922 to 15,033), no direction.

### 6.5 What option E moves

- **Data:** the four tower files (values, comments, Source "P-009 option E; placeholder"); `rts/data/ai/aggressive_s5.json` build orders, or a candidate copy first. Tower numbers are placeholders ("placeholder for Phase 1 unit docs"), so no design-doc number is touched. The design-doc limits (6 per base, 1 supply) are unchanged. No ADR is touched.
- **Pins (scratch-verified where marked):** `economy_smoke` builds a tower: `40b4d352b3931f29` to **`d115603a3139b93f`** (verified, T values) in `HarnessUnitTests` (line 183) and `WorkerConstructionTests` (line 743). Likely to move because towers are built in those games (not run): AI trace pins `AiEarthAbilityTests` (lines 1127 to 1128), `AiVarietyTests.S3SelfTraceHash`, `SkirmishAiTests.BlindTraceHash`, plus every test that reads tower stats from data: `FireDataTests.F14_BrazierHitsAirborneRoc` (asserts 7 x 0.75), `FightPredictorTests` (Coral Turret entries) and the Gravity Spire tests in `EarthDataTests` and `GroundingAbilityTests`. smoke, `earth_smoke` and `fire_smoke` build no tower (their scripts name none), so they should not move. The response suite's turtle scenarios (`response_turtle_skai`, `response_turtle_water`) build towers, so their results move.
- **Fight bars and HQ floor:** unchanged. Towers are not in the fight sweep (mobile units only) or in the HQ-floor trials (mobile attackers against Rooted HQs). Bar: the full sweep reproduces with 0 records differing.
- **Mirrors:** same values for all four factions, so no seat or faction bias by construction. Mirror cells were not probed.

### 6.6 Option F: towers deal extra damage to flyers (revision 3, the developer's direction)

The developer's words: **"have them [towers] deal extra damage to flying units, that way a ground army has to pave the way for flying harassers."** It is data only: the weapon key `air_damage_multiplier` (optional, 0.1 to 4, 1 when absent; `rts/data/README.md`) multiplies a hit on a target whose **effective layer** is Air (`CombatSystem.Fire`, about line 454).

**Who flies (all four factions, from `rts/data/units`).** Skai has the Roc Rider (160 health, armoured, 14 kinetic every 1.2 s, range 5, hits ground and air) and the Thunderhead (190 health, armoured, 44 blast every 2.5 s, range 5, ground targets only). **Earth, Fire and Water have no air-layer unit**; Water's units are on the water layer and are not flyers. So F changes only Skai's air play: the Roc raids from about 281 s (12 to 19 Rocs per game) and the Thunderhead. Windrunners and Talons are ground units and are untouched; the 180 to 300 s ground push is E's job, not F's.

**Grounding (Earth).** The Gravity Spire's Gravity Pull grounds flyers for 4 s (`tuning/statuses.json` `grounded_duration_seconds`). A grounded flyer's effective layer is Ground, so **the air bonus stops for those 4 s**; the code comment says so explicitly ("a grounded flyer is a ground target"). It is the same rule that removes the Lancer's 0.75 air penalty. The trade is the intended one: grounding takes away the Spire's own bonus but lets every Earth ground-only unit hit the target. Recommendation: keep it (4 s out of every 30 s cooldown; the rule stays one sentence).

**Shots to kill and Rocs to kill a tower (paper).** The damage table gives kinetic x0.75 and drench x1.0 against armoured. Towers fire once per second, so shots equal seconds. A Roc hits a tower for 14 x 0.5 (structure) every 1.2 s, about 5.8 per second. "Rocs to kill a tower first" is the smallest n with tower health / (5.8 n) below the tower's time to kill one Roc.

| Tower set | Perch Tower / Brazier: Roc, Thunderhead shots | Gravity Spire | Coral Turret (drench) | Rocs needed to kill the tower before losing one (Perch / Spire / Turret) |
| --- | --- | --- | --- | --- |
| Today (7 or 6 damage, 300 or 320 health) | 31, 37 | 36, 43 | 27, 32 | 2 / 2 / 3 |
| F alone, x2 air | 16, 19 | 18, 22 | 14, 16 | 4 / 4 / 4 |
| E alone (x2 damage, 450 or 480 health) | 16, 19 | 18, 22 | 14, 16 | 5 / 5 / 6 |
| **E-lite + F** (10 or 9 damage, 450 or 480 health, x2 air) | **11, 13** | **12, 15** | **9, 11** | **8 / 7 / 10** |
| E + F (14 or 12 damage, x2 air) | 8, 10 | 9, 11 | 7, 8 | 10 / 10 / 12 |

**A Roc raid on a worker line (paper, Perch Tower or Brazier numbers).** An AI harass squad is about 4 supply, so 1 to 2 Rocs (`harass_squad_supply` 4; a Roc is 3 supply). Two Rocs kill a 40 to 50 health worker about every 2.4 s (4 shots of 14 each at 1.2 s). They cannot out-range a tower (5 tiles against 7 or 8). Workers lost before the first Roc dies, if the raid stays:

- Today: about 13 with one tower, 6 with two.
- F alone: about 6 with one, 3 with two.
- E-lite + F: about 4 to 5 with one, 2 with two.

The Thunderhead (22 per second against structures) kills a 450-health tower in about 20 s, while one E-lite + F tower kills it in about 13 s. So two Thunderheads, or a ground army, are needed to break a tower. That is the developer's "pave the way".

**Proposed: E-lite + F**, one value for all four towers:

- `air_damage_multiplier` **2**.
- Ground damage only x1.5: `weapon.damage` **10** (Perch Tower, Brazier) and **9** (Coral Turret, Gravity Spire).
- E's other values kept: range 8, health 450 or 480, build 15 s, `structure_damage_multiplier` 0.25.
- The build-order tower at 12 supply kept.

With F present, x1.5 ground damage is enough. A tower then kills a Windrunner in 6 to 7 s (60 health, x1.0 against light) instead of 4 to 5 s, so an early ground attack with superior numbers still wins at a tower, while a Roc raid needs 7 to 10 Rocs to break one first. Water's turret ends up strongest against air (drench does full damage to armoured); one value keeps the rule simple.

### 6.7 Probe of F (scratch, measured; same cells, seeds and method as 6.4, all with the build-order tower)

- **F**: today's towers plus `air_damage_multiplier` 2.
- **E+F**: the 6.3 values plus x2 air.
- **E-lite+F**: the proposal above.
- E alone is the TB row of 6.4, reused; one TB game re-run reproduced its hash.

Medians, 4 games each. Roc Riders lost by Skai and trained by Skai are per-game lists from the traces. Workers lost are the defender's, whole game, from any cause: the traces do not say who killed them, and the counts follow game length.

| Cell | Variant | Non-Skai wins | End tick | Defender army at 300 s | Defender workers lost | Rocs lost by Skai | Rocs trained by Skai |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Earth vs Skai | base | 0 | 9763 | 10 | 33.5 | 0/0/1/4 | 2/14/12/16 |
| | E (TB) | 0 | 9178 | 8.5 | 29 | 0/0/1/0 | 15/4/12/9 |
| | F | 0 | 8955 | 10.5 | 23.5 | 0/0/0/1 | 8/8/2/12 |
| | E+F | 0 | 9472 | 8.5 | 30.5 | 0/0/2/6 | 4/9/13/24 |
| | E-lite+F | 0 | 9201 | 8.5 | 29.5 | 1/2/0/3 | 7/12/4/19 |
| Fire vs Skai | base | 1 | 12327 | 18 | 40 | 22/2/5/12 | 22/9/13/28 |
| | E (TB) | 0 | 11973 | 22 | 33 | 8/14/15/2 | 13/26/37/11 |
| | F | 0 | 11856 | 15 | 39 | 15/3/10/11 | 26/7/26/17 |
| | E+F | 0 | 11448 | 22 | 33.5 | 16/8/12/4 | 27/13/21/11 |
| | E-lite+F | 0 | 12360 | 21 | 33 | 13/3/31/14 | 18/11/40/28 |
| Water vs Skai | base | 0 | 10730 | 24.5 | 36.5 | 4/4/2/1 | 15/18/14/9 |
| | E (TB) | 0 | 10761 | 33 | 38.5 | 8/0/5/2 | 27/9/17/12 |
| | F | 0 | 10109 | 21 | 27.5 | 2/1/4/3 | 8/12/16/12 |
| | E+F | 0 | 11438 | 33 | 37 | 3/5/3/4 | 16/17/18/14 |
| | E-lite+F | 0 | 11232 | 25.5 | 35.5 | 3/10/6/7 | 19/22/14/13 |
| Fire vs Water (side check) | base / E / F / E+F / E-lite+F | Fire 4 / 4 / 4 / 4 / 3 | 13007 / 10141 / 11249 / 10141 / 11661 | (Fire) 38 / 39 / 39 / 39 / 38 | (Water) 42 / 16.5 / 26.5 / 16.5 / 26 | none | none |

Readings:

- **Skai's late win still happens in every game.** 0 of 36 Skai-cell games with F were won by the non-Skai side; the base had 1 of 12.
- **Up to 300 s F changes nothing.** The Earth army at 300 s is identical game by game with and without the air bonus (8/9/14/6 under E, E+F and E-lite+F), because no flyer meets a tower before then.
- **Skai loses more Rocs to E-lite+F against Water:** 26 in 4 games, against 11 base and 15 under E or E+F. Fire's many Skyburners already kill Rocs in every variant (39 to 61 per 4 games).
- Defender workers lost fall under F alone against Earth (23.5 against 33.5) and Water (27.5 against 36.5), but those games were also shorter, so the probe cannot separate air kills.
- Fire against Water: one Water win under E-lite+F (3 of 4); four games cannot tell that from noise.
- **So F does what the developer described** (Roc raids into towers cost Rocs) **but does not change who wins AI games.** The AI's loss happens before any Roc arrives (section 6.4).

### 6.8 What F adds to the list of moving parts (beyond 6.5)

- **Data:** one key per tower file. No design-doc number; tower values are placeholders.
- **Pins:** `economy_smoke` with E-lite + F: `40b4d352b3931f29` to **`df5e16000a78112a`** (scratch run; replaces E's `d115603a3139b93f`).
- **Tests that assert tower weapon numbers or towers shooting flyers:**
  - `FireDataTests.F14_BrazierHitsAirborneRoc` asserts 7 x 0.75; under the proposal it becomes 10 x 0.75 x 2 = 15.
  - `EarthDataTests.E17_GravitySpireGroundsAndTheLancerMultiplierFollowsTheLayer` spawns a Spire next to a Roc; its Roc health path may change.
  - The AI and predictor tests that name towers next to flyers (`AiArmyMixTests`, `AiFightTests`, `FightPredictorTests`, `AiPlacementTests`) if they read the tower's weapon.
- **Not run.**

## 7. Options, re-ranked

| Rank | Option | Exact change | Evidence | Verdict |
| --- | --- | --- | --- | --- |
| 1 | **E-lite + F**, towers for all four factions plus the build-order tower | 6.6: damage 10 or 9, `air_damage_multiplier` 2, range 8, health 450 or 480, build 15 s, structure 0.25; one tower at 12 supply in every opening | Paper: a Roc raid needs 7 to 10 Rocs per tower (2 to 3 today). Probe: no AI cell flips; Skai lost 26 Rocs against Water in 4 games (11 base) | **Build for the playtest** (the developer's direction; helps human defenders against the push and the raids) |
| 1b | E (x2 ground damage) or E + F | 6.3, optionally with x2 air | Probe: the same outcomes as E-lite + F; x2 ground damage makes every early ground attack on a tower costlier | Fallback if x1.5 feels weak at the playtest |
| 2 | **A**, kite-aware unit choice, with the fight-tool kite control | Candidate `aggressive_s5_k3`: `"predictor_kite_factor": 0.4` in `factions.earth`, `.fire` and `.water`. Kite control: opt-in D.6.2 pass in `--fights` (tools only; `roster_numbers_1.md` Q-2) | Earth: Bruisers 95 to 55, Sentinels 32 to 104, games 77 s longer, 0 of 4 won; with E (TBH) Earth's army at 300 s 28/21/32/8, still 0 of 4 | **Complement**: the AI's loss is the field fight, which towers cannot reach |
| 3 | **D**, Momentum `damage_bonus_per_stack` 0.04 to 0.02 | `tuning/momentum.json` | Plain fights: Skai -0.015, 1 flip in 228; not probed in games; design-doc value | **Next lever for the AI cells, after the playtest**, measured with the kite control |
| — | H rules (FK, DH); B (Fire plan weights); C (raid rules) | as in revision 2 | 0 of 12; Skyburners 163 to 161; PD-5 72 of 72 | Not adopted |

## 8. Recommendation

1. **Build E-lite + F now** (data; builder tier, then the re-pins in 6.5 and 6.8):
   - The 6.6 values in the four tower files.
   - The build-order tower in a candidate profile `aggressive_s5_e1`, promoted to `aggressive_s5` only after its bars.

   It is the developer's design: towers punish the early ground push and make flyers wait for a ground army.
2. **Pair it with A and the kite control.** The towers do not move the AI cells, because the AI loses the field fight before 300 s, away from its towers and before any Roc flies.
3. **No Skai number before the playtest.** If the developer, holding behind the new towers, still loses to kiting Windrunners in the field, take D to a spec and judge it with the kite control.

## 9. Bars to measure after building E-lite + F (fixed now; one run on an unspent seed checked as in `reports/fire_fm`)

Paired design as `reports/ai_kite`: candidate data and profile against current, `--paired-faction` the non-Skai faction, 72 cross pairs, sign test at 0.05.

- **PE-1** (mechanism; must be BETTER in `skai_vs_water` and in at least one of `earth_vs_skai`, `fire_vs_skai`): own army supply at 300 s.
- **PE-2** (must be BETTER in all three Skai cells): game length (`end_tick`).
- **PF-1** (must be BETTER in all three Skai cells): the defender's workers killed by Skai flyers (Roc Rider or Thunderhead as the attacker). The records do not hold the killer, so this needs a small harness counter (a read-only tally of `UnitKilledEvent` by attacker type, as the scratch trace of `skai_early_numbers.md` 1.2 did); the counter is a tools spec of its own.
- **PF-2** (reported, expected above today): Roc Riders lost by Skai per Skai assault on a base with at least one complete tower. Same counter, counting Roc deaths within 8 tiles of a defender's tower.
- **PE-3** (aim, reported; the probe expects it not significant): non-Skai wins against Skai.
- **Guards:**
  - `earth_vs_water` Earth wins 24 to 60 of 72; `fire_vs_water` Fire wins not above 71.
  - `fire_vs_fire` and `earth_vs_earth` seat shares inside 0.25 to 0.75.
  - The full fight sweep reproduces (0 records differ); HQ-floor bars unchanged.
  - The response suite is not worse than today.
  - Median towers per slot-game at 300 s, reported for every cell (expect at least 1).

## 10. The human-player picture (for the playtest)

- **E-lite + F helps a human defender against both phases.**
  - Ground push: a human keeps the army inside tower range, which the AI fails to do. Each tower kills a Windrunner in 6 to 7 s, and 450 health survives about 8 s of a 15-unit push.
  - Roc raids: one tower kills a Roc in 9 to 12 s, two in about half that. A raid of 2 Rocs takes about 2 workers against two towers instead of about 6 today.

  **This addresses the human-against-kiting concern at home and against Roc raids at towered worker lines. It does not help in the open field or at an undefended expansion.**
- **For a human Skai** it means what the developer asked: Rocs cannot dive a towered base alone. Ground units, or Thunderheads in pairs, must clear the towers first.
- **Watch for tower-creep.** The 0.25 structure multiplier stops towers from killing buildings, but a forward tower still kills units. Whether the 6-per-base cap applies far from an own drop-off was not checked.
- **AI-only (a human will not see these):** the counter mix buying melee against kiters; Fire's 45 percent Skyburners; the AI's armies leaving their towers; Skai's AI floating 365 to 929 common; no raid response.
- **Not AI-only:** fast ranged units kiting slow melee, with Momentum kept up. **Playing Skai against any AI will probably be easy.**

## Open questions for the developer

1. Towers this strong for every faction, Skai included, with one air multiplier (proposed), or per faction? Default: all four, one value of 2.
2. Should Gravity Pull keep switching off the Spire's air bonus while a flyer is grounded (today's rule: a grounded flyer is a ground target)? Default: yes.
3. Is a fast ranged unit kiting slow melee to death intended, and should Momentum keep building while a unit kites? Default: yes to both until the playtest; option D is held.
4. The brief called Skai against Water "already balanced"; every committed run has Water at 0 of 72. Should Water against Skai be inside P-009's aim? Default: yes (section 9 includes it).

## Not checked

- Any 72-game cell with E, F, A or D. Only single-game probes: 160 games in total (16 base and 144 variant), bars in section 9.
- Workers killed by flyers as such (no killer in traces or records; PF-1 needs a counter).
- Mirror cells and Earth against Water with the new towers.
- Whether the AI's tower is well placed for the worker line (the build order uses the build ring; rule SD's ring is 2 to 4 tiles from a drop-off).
- Tower-creep and the per-base cap for a forward tower.
- The map: no cell on another map with current data.
- Kite and Momentum separately; why the counter mix picks Skyburners (`AiCounter` not read).
- The AI trace pins and data tests in 6.5 and 6.8 were not run with the new values; only `economy_smoke` was.

## Revision 4: option D measured (10 Dec 2026)

Against `main` at `00267c3`, at the developer's request to measure option D before his playtest "so you have the number in hand". Evidence, commands and every table: `rts/docs/reports/skai_momentum/README.md`. Scratch data only; nothing shipped changed.

### R4.1 Result in three lines

1. **Momentum does stay up while a unit kites** (code plus a traced fight): kiting Windrunners and Talons land their hits at 3.2 to 3.7 stacks on average (about +14 percent damage and speed, nearly half the hits at the full +20 percent) against 0.3 to 0.9 in a stand-up fight. Inference 2 of section 4 is now measured.
2. **Halving Momentum damage (option D, 0.04 to 0.02) is not enough; it measured as no change.** Paired on the re-measure's own games (seed 7701042219, 24 per cell): Earth 1 of 24 (was 0), Fire 2 (was 2; 2 flips each way), Water 2 (was 0). 0.01 gave 0, 6 and 4 of 24.
3. **Even no Momentum damage at all (0, the bound) does not bring every cell into 12 to 60 of 72**: Earth 13 of 72 (was 0; 13 flips to a win, none back), Fire 26 (was 9; 22 and 5), **Water 9 (was 4; 9 and 4) stays below 12**. Halving the speed bonus does nothing measurable in fights, and the AI's kite rule reads base speed, so speed is not the lever. **Momentum is not the lever for Water, and only its removal moves Earth.**

### R4.2 Why

In the kited fight sweep every melee pair stays a clear Skai win with no Momentum damage at all (Windrunner against Bruiser -0.60 shipped, -0.42 at 0; Talon against Slagfist -0.50, -0.38). Kiting is worth +0.104 to Skai's mean margin over its 228 cross-faction fights at 1500; Momentum damage is 0.045 of that, the speed bonus 0.005. The kite (fast ranged units against slow melee, rule D.6.2 and the speed and range gap in the unit data) is the root; Momentum damage is a multiplier on it.

### R4.3 Recommendation, exact values

- **Do not change Momentum for the playtest.** Keep `tuning/momentum.json` as shipped (`damage_bonus_per_stack` 0.04, `speed_bonus_per_stack` 0.04). Option D (0.02) is measured as no effect on the AI cells; it would cost a design-doc number and a full re-pin for nothing measurable.
- **If, after the playtest, the developer wants Momentum to carry the fix,** the only value measured to move the AI cells is `damage_bonus_per_stack` **0** with `speed_bonus_per_stack` 0.04 unchanged (Momentum becomes a speed-only mechanic). It takes Earth and Fire into the band (Earth by one game) and leaves Water out. **This changes a design-doc number** ("Each stack adds 4% speed and damage") and needs the developer's explicit decision. These results were chosen and measured on the same games (D1 and the extension of the 0 variant were picked after the first 24 games), so they are optimistic; Earth's 13 of 72 (Wilson 10.9 to 28.5 percent) could easily read below 12 on fresh games.
- **For Water, look elsewhere.** The re-measure's Water findings (31 workers lost, 1741 `field_depleted` gather rejections against Skai, army 21.5 at 300 s) point at Water's own AI economy and its answer to kiting, not at Skai's numbers.
- **The next lever for the AI cells is the kite matchup itself**, not Momentum: what the non-Skai AIs build and do against kiters (option A went part of the way), or the speed and range gap in the Windrunner and Talon data. Neither was measured here.

### R4.4 What a Momentum change moves (if the developer chooses 0, or any value)

- **Every state hash.** The state hash holds the data digest, so any edit of `tuning/momentum.json` moves every pinned hash in the three classes of `reports/p009_p011` (scripts with no Skai play: hash only; AI pins with Skai: play changes; "unchanged by package X" pins).
- **Tests that name the value:** `rts/tests/Sim.Tests/Data/DataLoaderTests.cs` line 68 (asserts 0.04); `rts/tests/Sim.Tests/Factions/MomentumTests.cs` line 35 (`Bonus` 0.04, which reads the shipped tuning; for damage it is used by test 10 `DamageMultiplier_AppliesToHits`, line 402; the speed tests at lines 88, 152, 153, 271 and 309 only move if the speed bonus changes, so a separate damage constant is needed); `rts/tests/Sim.Tests/Ai/FightSimTests.cs` FP2-2-10 `Momentum_AddsDamageAfterApproach` (lines 373 to 391: asserts the shipped text holds 0.04 and compares it with 0, so at 0 it must be rewritten to compare a non-zero value with the shipped 0).
- **Docs:** the comment and Source line in `momentum.json`, the table and tests 3 and 10 of `specs/momentum.md`.
- **AI behaviour:** `Rts.Ai.FightSim` reads the Momentum tuning, so every AI fight prediction involving Skai changes (part of what the games measured).
- **Fights:** every fight with a Skai side (228 of 228 at 1500 in `fire_faction.json`) changes its record; the reduced sweep's design-rule checks read the same in every variant.
- **A human Skai player:** at 0 a kiting Windrunner loses up to 20 percent of its damage per hit (about 14 percent on average while kiting, 2 to 5 percent in a stand-up fight); Momentum would still make Skai faster but hit-and-run would no longer hit harder, which is the payoff the design doc's intent "strike, pull back and strike again" promises. At 0.02 the loss is half that. The developer will feel this in the playtest, which is a reason to play the shipped value first.

### R4.5 Bars for a re-measure on fresh games (only if a Momentum change is adopted)

Paired design: candidate data against shipped on one **unspent** base seed checked as in `reports/remeasure_p009_p011` (seed freshness against every spent seed), `aggressive_s5` both slots, `prototype_1v1`, 72 games per versus-Skai cell, 24 per mirror.

- **M-1:** `earth_vs_skai` Earth wins 12 to 60 of 72, and paired flips lost-to-won exceed won-to-lost with sign test p below 0.05.
- **M-2:** `fire_vs_skai` Fire wins 12 to 60 of 72, same sign test.
- **M-3 (reported, not a pass bar for a Momentum change):** `skai_vs_water` Water wins; this measurement expects about 9 of 72, below 12.
- **M-4:** `skai_vs_skai` slot 0 share 0.25 to 0.75 of 24 with 0 undecided.
- **M-5:** the cells without Skai (`earth_vs_water`, `fire_vs_water`, `earth_vs_fire`, the three non-Skai mirrors) play the same games: every winner and end tick identical to shipped (the hash moves with the digest).
- **M-6 (reported):** Skai's mean margin over its 228 cross-faction fights at 1500 with `fire_faction_kite.json`; this measurement read +0.065 at 0 against +0.110 shipped.

### R4.6 Open questions for the developer (revision 4)

1. Option D measured as no change in the AI cells. Drop it, or keep it held? Default: drop D (0.02); keep Momentum at the design values for the playtest.
2. Is a speed-only Momentum (damage 0) acceptable as a design, if the playtest shows kiting Skai is too strong for human opponents too? It brings Earth and Fire into the band in AI games but not Water, and it changes the design doc's "4% speed and damage". Default: no; look at the kite matchup first.
3. Should Momentum keep building from kite steps at all? A rule such as "a move away from an enemy in weapon range does not build stacks" would target kiting without touching the stand-up value; it is a rule change, not a number, and was not measured. Default: no change until the playtest.
4. Water against Skai stays at 4 to 9 of 72 whatever Momentum does. Treat it as a Water AI task (economy, gather rejections, answer to kiters) rather than a Skai number? Default: yes.
