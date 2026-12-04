<!-- rts/docs/proposals/P-009-skai-dominance.md: proposal (4 Dec 2026) on why Skai beats every faction in the 72-game AI cells on prototype_1v1 while passing every fight bar: diagnosis from the committed per-game records and fight sweeps, scratch fight sweeps of the armies the AIs actually train, a 20-game single-game probe on spent seeds, the split into unit numbers, AI behaviour and map, four options with exact values, a recommendation, bars, the human-player picture, open questions. No code, data, test or bar is changed by this file. Index: rts/docs/proposals/README.md. -->
# P-009: Why Skai wins every AI cell

Written 4 Dec 2026 against `main` at `a6ecc31`. **Status: awaiting decision.** Every number is a placeholder; nothing here is built until the developer or the coordinator decides.

## Decision asked (three lines)

1. **The games are decided between 180 and 300 s by Skai's Windrunners and Talons, not by Roc Riders, worker raids or economy.** Income and spending to 300 s are within 5 percent; the first Roc comes at about 281 s; most worker losses come after the army is gone.
2. **Unit numbers in plain fights do not explain it:** at equal value the armies the Earth, Fire and Water AIs actually train beat the army Skai actually trains by +0.41 to +0.79. The measured gap is the AI's kite rule (it flips melee-against-Windrunner fights from about +0.6 to -0.6), plus what no tool measures yet: Momentum kept up while kiting, and fight choice.
3. **Recommendation: change no Skai number before the playtest.** Give the AI kite-aware unit choice for Earth, Fire and Water (option A, a candidate profile), and build a kite control into the fight tool so the bars measure the fights the game plays. **Correction to the brief:** Skai against Water is not balanced. Water has won 0 of 72 in every committed run (section 1).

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

## 6. Options

Probe (scratch, single games, spent seeds): games 0 to 3 of `fire_vs_skai` (seed 20261211) and `earth_vs_skai` (seed 20261207), traced with `--trace`. Each base game reproduced its committed `state_hash`. Variant profiles were scratch copies of `aggressive_s5`; the Skai plan was unchanged in all of them.

| | Change (exact) | What it should do | Probe / precedent | What it could break | Verdict |
| --- | --- | --- | --- | --- | --- |
| **A** | New candidate `rts/data/ai/aggressive_s5_k3.json` = `aggressive_s5` plus `"predictor_kite_factor": 0.4` in `factions.earth`, `factions.fire` and `factions.water` (existing key, `specs/ai_kite_correction.md`; needs `use_unit_control` true, which it is) | Counter mix stops buying melee units against Windrunners and Talons; Earth's army survives past 300 s | Earth, 4 games: Bruisers 95 to 55, Sentinels 32 to 104, Lancers 41 to 77; games lasted 77 s longer on average; 0 of 4 won. Fire: composition about unchanged; 0 of 4 (base 1 of 4). Water-only precedent: 3 of 72 against 1 of 72, not significant (`ai_kite`) | Earth and Fire against Water also shift (Reef Runners kite melee too): Fire against Water may fall from 71, which is wanted; Earth against Water could fall below 24. `ai_kite`'s guard K-G3 (one response scenario) failed for Water. No pin moves (new profile). | **Recommend** (AI-only, cheap, measured direction) |
| **B** | Fire plan in `aggressive_s5`: `fire.skyburner` 25 to 10 and `fire.ember_slinger` 15 to 30 in the faction `composition`, `fire_standard` and `fire_artillery_tech` | Fewer Skyburners against light units | 4 games: Skyburners 163 to 161 in total (53, 18, 75, 17 to 33, 33, 39, 56). **The counter mix (`counter_weight` 0.7), not the plan, decides the share.** | Moves `aggressive_s5` Fire behaviour | **Do not adopt**; a counter-mix fix needs its own AI spec (question 3) |
| **C** | Worker-line defence for every plan: `use_raid_workers` and `use_raid_response` true in `aggressive_s5` (rules PD-3, PD-4) | Fewer workers lost to raids | PD-5: Skai still 72 of 72; worker-loss bars failed (`reports/ai_pd`) | Every `aggressive_s5` pin, the Skai mirror | **Do not adopt**: losses before the overrun are already at the other cells' level |
| **D** | Skai number: `tuning/momentum.json` `damage_bonus_per_stack` 0.04 to **0.02** | Halves what Skai gains from kiting; plain fights hardly move | Plain fights: Skai -0.015 mean, 1 winner flip in 228 (scratch). AI cells not run | Design-doc value (Source line: "Factions / Skai Riders / Signature mechanic"), so the developer decides. Moves every pin with a Skai player (smoke, economy_smoke, `aggressive_s5` pins) and Skai against Water. Human Skai play changes too | **Hold until after the playtest** |

Cap-safe Skai stat nerfs (Roc build 40 s, Talon speed 2.3, Windrunner build 22 s) were already trialled and left Water at 0 of 36 each (`skai_early_numbers.md`), so no further stat variant is offered.

## 7. Recommendation

1. **Before the playtest:** no Skai number change. Build option A as candidate `aggressive_s5_k3` (data only, builder tier).
2. **Instrument:** build the opt-in kite control for `--fights` that `roster_numbers_1.md` Q-2 already recommends (tools only, rule D.6.2 with profile values, a small separate spec). Then fight bars see kited fights, and option D can be judged on fights instead of 72-game cells.
3. **After the playtest:** if the developer, playing Earth, Fire or Water, also loses to kiting Windrunners, that is a unit-level finding and D (or a Windrunner number) goes to a spec. If not, the dominance is AI-only and stays AI work.

## 8. Bars for option A (fixed now, measured once on an unspent seed checked as in `reports/fire_fm`)

Paired design as `reports/ai_kite` (candidate against `aggressive_s5`, `--paired-faction` the non-Skai faction, 72 cross pairs, sign test at 0.05), for each of `earth_vs_skai`, `fire_vs_skai`, `skai_vs_water`:

- PA-1 (mechanism, must be BETTER in `earth_vs_skai`): own army supply at 300 s.
- PA-2 (aim, reported; expectation: not significant): wins. The aim of P-009 as a whole, Earth and Fire each winning at least 12 of 72 against Skai, is not expected from A alone.
- Guards: no cell's own `worker_losses_pre_overrun` WORSE; `skai_vs_skai` pairs identical (the Skai plan is unchanged); `earth_vs_water` Earth wins between 24 and 60 of 72; `fire_vs_water` Fire wins not above 71; response suite not worse than `aggressive_s5`; fight sweep identical (no unit data change: 0 records differ).

## 9. The human-player picture (for the playtest)

- **AI-only (a human will not see these):** the counter mix buying melee against kiters; Fire's 45 percent Skyburners; Skai's AI floating 365 to 929 common, a weakness a human can punish; no raid response. A human playing Earth, Fire or Water who builds ranged units (Ember Slinger, Lancer, Sentinel) and keeps melee out of open chases should beat the Skai AI. Expect the Skai AI's pressure from about 140 s (Talons) and 230 to 300 s (first attack).
- **Not AI-only (a human will see these):** fast ranged units kiting slow melee, with Momentum kept up while moving. A human Skai can kite better than the AI's 0.5 s think and 8 orders per think. **Playing Skai against any AI will probably be easy**, so that playtest says little about Skai's strength.
- **Unknown:** whether the map favours Skai; human Earth or Fire against a human Skai.

## Open questions for the developer

1. Is a fast ranged unit kiting slow melee to death intended (the Pummeler's case was called a designed weakness, `roster_numbers_1.md`), and should Momentum keep building while a unit kites? Default: yes to both until the playtest; option D is held.
2. The brief called Skai against Water "already balanced"; every committed run has Water at 0 of 72. Should Water against Skai be inside P-009's aim (bars in section 8 include it)? Default: yes.
3. Should the Fire counter-mix problem (Skyburner chosen against light Skai units) get its own AI spec now, or wait for option A's numbers? Default: wait.

## Not checked

- Any 72-game cell with options A to D (only the 20-game probe; A's bars are in section 8).
- The map: no cell on another map with current data.
- Kite and Momentum separately: RN-1's kited fights include both; Momentum alone was measured only in plain fights.
- Per-weapon damage by phase for Earth and Fire cells: the 7 percent Roc share is from the Water trace in `skai_early_numbers.md`.
- Why the counter mix picks Skyburners against Skai (`AiCounter` code not read).
- Mixed-value fights: the scratch recipes do not hit equal value exactly (values in the table); rows mismatched by more than 15 percent are marked.
