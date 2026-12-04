<!-- rts/docs/proposals/P-009-skai-dominance.md: proposal (4 Dec 2026) on why Skai beats every faction in the 72-game AI cells on prototype_1v1 while passing every fight bar: diagnosis from the committed per-game records and fight sweeps, scratch fight sweeps of the armies the AIs actually train, a 20-game single-game probe on spent seeds, the split into unit numbers, AI behaviour and map; revision 2 (same day) leads with the developer's direction "make the towers stronger, so that early rush fails" (option E): today's towers, why they do not stop the push, exact values, a 112-game single-game probe of six tower and AI variants, what moves, the re-ranked options, bars, the human-player picture, open questions. No code, data, test or bar is changed by this file. Index: rts/docs/proposals/README.md. -->
# P-009: Why Skai wins every AI cell

Written 4 Dec 2026 against `main` at `a6ecc31`; revision 2 the same day, against `be640a6`, after the developer's direction: **"Make the towers stronger, so that early rush fails."** **Status: awaiting decision.** Every number is a placeholder; nothing here is built until the developer or the coordinator decides.

## Decision asked (three lines)

1. **Lead option E: stronger towers for all four factions** (damage x2, range 7 to 8, health x1.5, build 20 to 15 s, a quarter damage against structures so towers cannot push), **plus one AI rule: one tower in every opening's build order at 12 supply.** Today the AI's first tower comes at 150 s (Water) or 210 to 270 s (Earth, Fire), only after a raid.
2. **The probe says towers alone do not make the AI rush fail.** In 72 Skai-cell games across six tower and AI variants the non-Skai side won 1, as in the 12 base games. The Earth, Fire and Water AIs lose their armies in the field and at their expansions between 210 and 300 s, out of range of the main-base towers. Where Skai does assault a stronger-towered base it loses 12 to 23 Windrunners per wave, then wins later with a bigger economy and Roc Riders.
3. **Recommendation: build E for the playtest**, because a human defender who holds at the towers gets the full benefit. For the AI cells pair it with option A (kite-aware unit choice) and the fight-tool kite control. The next lever, if the AI cells must move, is on Skai's side (option D, Momentum), judged after the playtest. **Correction to the brief:** Skai against Water is not balanced. Water has won 0 of 72 in every committed run (section 1).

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

## 7. Options, re-ranked

| Rank | Option | Exact change | Evidence | Verdict |
| --- | --- | --- | --- | --- |
| 1 | **E**, stronger towers plus the build-order tower | 6.3 | Probe: no AI cell flips; Water holds longer; Skai pays 12 to 23 Windrunners per assault on a towered base | **Build for the playtest** (helps human defenders; the developer's direction) |
| 2 | **A**, kite-aware unit choice, with the fight-tool kite control | Candidate `aggressive_s5_k3`: `"predictor_kite_factor": 0.4` in `factions.earth`, `.fire` and `.water` (existing key, `specs/ai_kite_correction.md`). Kite control: opt-in D.6.2 pass in `--fights` (tools only; `roster_numbers_1.md` Q-2) | Earth: Bruisers 95 to 55, Sentinels 32 to 104, Lancers 41 to 77 over 4 games, games 77 s longer, 0 of 4 won; with E (TBH) Earth's army at 300 s rose to 28/21/32/8, still 0 of 4. No pin moves (new profile) | **Complement to E**: it fixes what the AI buys; the kite control makes fight bars see kited fights |
| 3 | **D**, Momentum `damage_bonus_per_stack` 0.04 to 0.02 (`tuning/momentum.json`) | as written | Plain fights: Skai -0.015, 1 flip in 228. Not probed in games. It is a design-doc value; moves every pin with a Skai player | **Next lever for the AI cells, after the playtest**, measured with the kite control |
| — | H rules (FK, DH) | `fight_kite_factor` 0.4, `use_defence_hold` true | 0 of 12 in the probe; the army still leaves home | Not on their own |
| — | B, Fire plan weights | Skyburner 25 to 10, Ember Slinger 15 to 30 | Skyburners 163 to 161 over 4 games; the counter mix decides | Do not adopt |
| — | C, raid rules PD-3 and PD-4 | `use_raid_workers`, `use_raid_response` true | PD-5: Skai still 72 of 72 | Do not adopt |

Cap-safe Skai stat nerfs (Roc build 40 s, Talon speed 2.3, Windrunner build 22 s) already left Water at 0 of 36 each (`skai_early_numbers.md`).

## 8. Recommendation

1. **Build E now** (data; builder tier, then the re-pins above): the 6.3 tower values in the four unit files, and the build-order tower in a candidate profile `aggressive_s5_e1` (promoted to `aggressive_s5` only after its bars). It is the developer's lever, it makes towers worth building for a human, and it costs Skai attacks into a base.
2. **Pair it with A and the kite control** (a candidate profile and a small tools spec). E alone does not move the AI cells: the AI loses the field fight away from its towers.
3. **No Skai number before the playtest.** If the developer, defending behind the new towers, still loses to kiting Windrunners in the field, take D to a spec and judge it with the kite control.

## 9. Bars to measure after building E (fixed now; one run on an unspent seed checked as in `reports/fire_fm`)

Paired design as `reports/ai_kite` (candidate data and profile against current, `--paired-faction` the non-Skai faction, 72 cross pairs, sign test at 0.05):

- PE-1 (mechanism, must be BETTER in `skai_vs_water` and in at least one of `earth_vs_skai`, `fire_vs_skai`): own army supply at 300 s.
- PE-2 (must be BETTER in all three Skai cells): game length (`end_tick`), the "rush costs more" effect the probe showed for Water.
- PE-3 (aim, reported; expectation from the probe: not significant): non-Skai wins against Skai.
- Guards: `earth_vs_water` Earth wins 24 to 60 of 72; `fire_vs_water` Fire wins not above 71; `fire_vs_fire` and `earth_vs_earth` seat shares inside 0.25 to 0.75; the full fight sweep reproduces (0 records differ); HQ-floor bars unchanged; the response suite not worse than today; median towers per slot-game at 300 s reported for every cell (expect at least 1).

## 10. The human-player picture (for the playtest)

- **E helps a human defender fully.** A human keeps the army inside tower range and does not chase kiters into the open. That is what the AI fails to do, so x2 damage at 8 tiles makes a Windrunner and Talon push at a human's base expensive: about 4 to 5 s per Windrunner per tower, and 450 health takes about 8 s of a 15-unit push. **This addresses the human-against-kiting concern at home; it does not help in the field or at an undefended expansion.**
- **Watch for tower-creep.** The 0.25 structure multiplier stops towers from killing buildings, but a tower built forward still kills units. Whether the 6-per-base cap applies to a tower far from any own drop-off was not checked.
- **AI-only (a human will not see these):** the counter mix buying melee against kiters; Fire's 45 percent Skyburners; the AI's armies leaving their towers; Skai's AI floating 365 to 929 common; no raid response. Expect the Skai AI's pressure from about 140 s (Talons) and its first attack at 230 to 300 s.
- **Not AI-only:** fast ranged units kiting slow melee with Momentum kept up. **Playing Skai against any AI will probably be easy**, so that playtest says little about Skai's strength.

## Open questions for the developer

1. Should towers be this strong for every faction, Skai included (proposed), or only for the factions Skai rushes? Default: all four, for symmetric mirrors.
2. Is a fast ranged unit kiting slow melee to death intended, and should Momentum keep building while a unit kites? Default: yes to both until the playtest; option D is held.
3. The brief called Skai against Water "already balanced"; every committed run has Water at 0 of 72. Should Water against Skai be inside P-009's aim? Default: yes (bars in section 9 include it).

## Not checked

- Any 72-game cell with E, A or D (only the 112-game single-game probe: 16 base games, 8 of them from the first revision, and 96 variant games; bars are in section 9).
- Mirror cells and Earth against Water with the new towers.
- Whether the AI's tower is well placed for the worker line (the build order uses the build ring; rule SD's ring is 2 to 4 tiles from a drop-off).
- Tower-creep and the per-base cap for a forward tower.
- The map: no cell on another map with current data.
- Kite and Momentum separately; why the counter mix picks Skyburners (`AiCounter` not read).
- The AI trace pins and data tests listed in 6.5 were not run with the new values; only `economy_smoke` was.
