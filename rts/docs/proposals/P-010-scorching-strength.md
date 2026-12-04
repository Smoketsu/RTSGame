<!-- rts/docs/proposals/P-010-scorching-strength.md: proposal (4 Dec 2026) on why Scorching fails bar FB-6 of specs/fire_faction.md (measured -0.012, wanted +0.02): diagnosis from the code and the committed F-M sweeps, a decomposition of Scorching into its slow and its burn by scratch fight sweeps on the spent sweep seed, four options with measured or paper effects on FB-6 and on Fire against Water, a recommendation, a replacement for FB-6, open questions. No code, data, test or bar is changed by this file. Index: rts/docs/proposals/README.md. -->
# P-010: Scorching's strength and bar FB-6

Written 4 Dec 2026 against `main` at `a6ecc31`. **Status: approved 4 Dec 2026, by the developer (options A and D).** Every number is a placeholder; nothing here is built until the developer or the coordinator decides.

## Decision asked (three lines)

1. **Scorching is weak but not harmful.** Over the whole F-M sweep it helps Fire by +0.017 of margin; FB-6's -0.012 is one of its six fights (Fire's mix against Water's mix, Fire in seat 1) flipping from a win to a loss. FB-6 measures noise, not Scorching.
2. **Raise `scorch_burn_damage` from 1 to 2** (data only). Measured in scratch: FB-6 +0.037, whole-sweep effect +0.028, every other Fire fight bar still passes; Fire's fights against Water gain +0.011.
3. **Replace FB-6** with the mean over all 228 Fire fights at 1500, which can see an effect of 0.02 (section 5).

## 1. What the rule does (read from the code)

`rts/src/Sim/Factions/Fire/ScorchingMechanic.cs`, values from `rts/data/tuning/fire.json`:

- **What scorches.** A shot by a unit in `scorch_units` (Magma Mortar, Pyroclast, Slagfist) or by any burning Fire unit (Burnout), at a target that is not airborne, scorches **the target's tile at fire time** (line 184), radius 0. A tile with a blocker or a resource field is never scorched (line 273). A new strike restarts the 8 s timer; there is no stacking.
- **Slow.** An enemy ground or water unit whose centre is on an enemy-scorched tile moves at x0.8 (`SpeedMultiplier`, line 393). It is a speed modifier, not a Slowed status, so it does not strip Skai Momentum (`MomentumMechanic` reads `Statuses.IsSlowed`).
- **Burn.** Once per second every eligible enemy unit on such a tile loses 1 health, ignoring armour, never below 1 (`Burn`, lines 336 to 356). It is one burn per unit per second however many Fire units hit it.
- **Boil.** Each scorched tile loses its shallow water (deep water drops to 0.25) (lines 284 to 296).
- **The fight tool never casts Burnout.** `rts/tools/BalanceHarness/FightRunner.cs` has no Burnout code; only `MechanicDetectors.cs` mentions it. FB-6 therefore measures `scorch_units` strikes only. In AI games Fire casts Burnout 60 to 75 times per slot-game (`reports/fire_fm/README.md`), and while burning every Fire unit's shots scorch, so the game sees more scorched ground than the bar does (inference).

## 2. Why FB-6 read -0.012

FB-6 = mean over three opponents of (`fire_ai_mix` margin with shipped `fire.json`) minus (the same with `scorch_units` empty), at 1500, two seats each, so six fights (`reports/fire_fm/bars_out.txt`):

| Opponent | Shipped, seat 0 / seat 1 | `scorch_units` empty | Difference of means |
| --- | --- | --- | --- |
| `skai_ai_mix` | +0.306 / +0.365 | +0.324 / +0.365 | -0.009 |
| `water_ai_mix` | -0.372 / **-0.077** | -0.395 / **+0.091** | **-0.073** |
| `earth_ai_mix` | -0.197 / -0.225 | -0.247 / -0.269 | +0.047 |

Five of six fights move by -0.018 to +0.050. The sixth, Water with Fire in seat 1, swings by 0.168 because the fight has two outcomes: Fire wins by +0.091 or loses by -0.077 to -0.132. Across the nine data variants of section 3 it follows the slow, not the burn (won in every variant without a slow, lost in most with one), while the seat-0 fight improved steadily with burn (-0.395 none, -0.372 shipped, -0.335 burn 2, -0.277 burn 3). The two seats of the same pairing differ by 0.30 (-0.372 against -0.077). A +0.02 bar on six fights with that noise cannot be read.

**The whole sweep says Scorching helps.** Over all 574 non-mismatched fights between a Fire side (five units and the mix) and a non-Fire side in the committed sweeps (`reports/fire_fm/sweep` against `sweep_noscorch`, three army values, both seats), Fire's margin with Scorching minus without is **+0.0167** (standard deviation 0.054). By Fire side: Magma Mortar +0.040, Pyroclast +0.032, Slagfist +0.016, `fire_ai_mix` +0.008, Ember Slinger and Skyburner 0.000 (they do not scorch without Burnout). The largest single negative of the 574 is the Water seat-1 fight above (-0.168).

## 3. Mechanism: what the slow and the burn each do (scratch, measured)

**Method.** A scratch copy of `rts/data/scripts/fights/fire_faction.json` with `army_values` cut to `[1500]` (600 fights, about 45 s each run) and scratch copies of `rts/data` with one key changed per variant, run with `--fights` (fights are deterministic; the settings' own base seed 20261118, already used by F-M). Check: the copy with shipped data reproduced all 600 committed records of `reports/fire_fm/sweep` at 1500 exactly (0 differ). "Sweep effect" = mean over the 228 non-mismatched Fire-against-non-Fire fights of (variant margin) minus (`scorch_units` empty margin). Nothing was committed; the copies were deleted.

| Variant (one change from shipped) | FB-6 | FB-1: Skai / Water / Earth | Sweep effect | Slagfist / Mortar / Pyroclast / mix |
| --- | --- | --- | --- | --- |
| `scorch_units` empty | 0 | +0.345 / -0.152 / -0.258 | 0 | 0 / 0 / 0 / 0 |
| shipped | -0.012 | +0.336 / -0.225 / -0.211 | +0.017 | +0.013 / +0.048 / +0.030 / +0.008 |
| slow only (`scorch_burn_damage` 0) | -0.016 | +0.345 / -0.196 / -0.261 | +0.008 | **-0.005** / +0.038 / +0.013 / -0.001 |
| burn only (`scorch_enemy_speed_multiplier` 1) | +0.025 | +0.336 / -0.108 / -0.218 | +0.011 | +0.011 / +0.017 / +0.021 / +0.014 |
| `scorch_duration_seconds` 16 | -0.006 | +0.336 / -0.218 / -0.201 | +0.017 | +0.013 / +0.049 / +0.033 / +0.009 |
| `scorch_radius_tiles` 1 | +0.002 | +0.336 / -0.263 / -0.134 | +0.034 | +0.023 / +0.078 / +0.068 / +0.034 |
| `scorch_burn_damage` 2 | **+0.037** | +0.336 / -0.122 / -0.168 | **+0.028** | +0.022 / +0.064 / +0.049 / +0.034 |
| `scorch_burn_damage` 2, slow 0.9 | +0.007 | +0.336 / -0.238 / -0.142 | +0.026 | +0.018 / +0.061 / +0.049 / +0.029 |
| `scorch_burn_damage` 3 | +0.080 | +0.336 / -0.093 / -0.069 | +0.039 | +0.036 / +0.083 / +0.062 / +0.056 |

Readings (measured unless marked):

- **The slow helps the long-range Mortar and does nothing for the melee Slagfist** (slow only: Mortar +0.038, Slagfist -0.005, mix -0.001). Inference: a unit in melee contact stands still, so a speed cut on its tile changes nothing; the slow matters for enemies walking into a Mortar's range. The spec's guess (4.5: the slow "likely adds more against melee") is not borne out. The slow is also what tips the Water seat-1 fight: with burn and a slow it was lost in four of six variants (shipped, slow 0.9, radius 1, duration 16) and won in two (burn 2, burn 3); with no slow it was won every time (+0.091).
- **The burn is the part that scales.** Burn 1, 2, 3: sweep +0.017, +0.028, +0.039, close to linear (+0.011 per point).
- **Duration does nothing** (16 s equals 8 s within 0.001): the target dies or leaves the tile long before the tile fades.
- **Why the burn is small (paper).** The burn hits only the unit whose tile was struck, once per second, whatever the number of attackers. `fire_ai_mix` at 1500 deals about 120 damage per second (8 Slagfists at 8.3, 3 Skyburners at 12, 2 Ember Slingers at 9, before armour), and at most the 6 to 8 enemy units in contact burn at 1 per second, about 5 percent extra. The never-lethal floor costs at most the last 1 health point per unit, which is negligible at 1 per second.
- **Ruled out.** Boiling: the flat case has no water, and S-12 counted 0 extra flow-field rebuilds (`reports/fire_f2f3/README.md`). Burnout double-counting: the fight tool never casts Burnout, and in games a re-struck tile only restarts its timer. Positioning: scorch lands under the target, which in melee is where it stands; that is why burn reaches the Slagfist's targets and the slow does not matter for them.

## 4. Options

Fire already wins 71 of 72 against Water (`reports/fire_fm`, FB-9 fails high). Every scorch lever raises Fire's fights against Water: per point of burn, about +0.011 against Water, +0.017 against Earth and +0.006 against Skai (measured, table below). None of them avoids Water except option C. The cell cannot go above 72 of 72, so the cost is that the later fix for Fire against Water gets about 0.01 of margin harder per point of burn.

| | Change | FB-6 (as written) | Sweep effect | Change against Water / Earth / Skai fights (vs shipped) | Other Fire bars | What it breaks |
| --- | --- | --- | --- | --- | --- | --- |
| **A** | `tuning/fire.json` `scorch_burn_damage` 1 to **2** | +0.037 (measured) | +0.028 | +0.011 / +0.017 / +0.007 | FB-1 inside ±0.35 (Water -0.122, Earth -0.168); FB-2 +0.565; FB-3 +0.304; FB-4 unchanged except Pyroclast 10 / 6 | `fire_smoke` pin, two test values (section 6) |
| **B** | `scorch_burn_damage` 1 to **3** | +0.080 (measured) | +0.039 | +0.021 / +0.036 / +0.012 | FB-1 Water -0.093, Earth -0.069; FB-2 +0.572; FB-3 +0.304; FB-4 as A | as A; Earth against Fire, Fire 56 of 72 now, drifts toward the FB-9 cap of 60 (inference) |
| **C** | burn 2 on **ground-layer units only**: new key `scorch_burn_layers` (`["ground"]`; range: a non-empty subset of ground, water), read in `Burn` | not measured; paper: Earth part as A (about +0.06), Skai about 0, Water part depends on the two-outcome fight | not measured | paper: about 0 / +0.017 / +0.007 (Water keeps today's slow and loses no extra health) | as A for Earth and Skai pairs | code in `rts/src/Sim` (sim-reviewer pass); a new key in the F12 range tests; changes the design reading of FD2 ("damages and slows" enemy units), so it needs the developer |
| **D** | No number change; replace FB-6 (section 5) | n/a | shipped +0.017 fails the new bar by 0.003 | none | none | nothing in code or data; the spec's bar table changes |

Considered and not offered: **duration** (does nothing, measured); **radius 1** (sweep +0.034, but it boils nine tiles per strike, which in real games hits Water's flood hardest; that is exactly the cell already at 71 of 72; FB-6 +0.002); **percent-of-maximum-health burn** (new code; it scales with target health, so it falls hardest on Water's Shellback at 220 and Leviathan at 320 and on Earth's Bruiser at 170, the wrong direction for the Water cell); **a damage-taken multiplier on scorched tiles** (new code; focus-fired targets are exactly the scorched ones, so it acts as a near-global damage bonus that is hard to bound against the ±0.35 cap); **dropping the never-lethal clause** (the floor costs about 1 health per unit, paper; nothing to gain).

## 5. Is FB-6 a sensible bar? No; replacement

FB-6 sits on six fights, and one of them swings by 0.17 between nearly identical data: burn 2 and burn 2 with slow 0.9 have sweep effects of +0.028 and +0.026, yet FB-6 reads +0.037 and +0.007. The intent ("Scorching is felt in fights") is right; the sample is too small.

**FB-6 (revised), proposed text:** "Scorching is felt: over every non-mismatched fight at 1500 between a Fire side (each Fire combat unit and `fire_ai_mix`) and a non-Fire side, both seats, the mean of (Fire's margin with shipped `fire.json`) minus (the same fight with `scorch_units` emptied in a scratch copy) is at least +0.02, and the `fire_ai_mix` subset of those fights has a mean of at least 0." Measured values: shipped +0.017 and +0.008 (fails by 0.003); burn 2 +0.028 and +0.034 (passes); burn 3 +0.039 and +0.056. The 228-fight mean has a standard error of about 0.054 / sqrt(228), roughly 0.004, so 0.02 is clearly above noise.

## 6. Recommendation and what it breaks

**A and D together**: burn 2 and the revised FB-6. Burn 2 doubles the only part that scales, passes FB-6 both as written and as revised, keeps every other Fire fight bar, and adds the least to the Water problem. B is the fallback if the developer finds Scorching invisible at the playtest. C is the only way to leave Water untouched, but it is code and a design reading, so it is a question below and not the recommendation.

Edits for A (one data key, two test values, one pin; builder tier, then the sim-reviewer pass that every Fire change gets):

- `rts/data/tuning/fire.json`: `"scorch_burn_damage": 2`, comment source "P-010 option A; placeholder".
- `tests/Sim.Tests/Fire/FireDataTests.cs`: the shipped-values tuple (about line 66: `F("1")` for burn to `F("2")`), the F12 range table row `("scorch_burn_damage", "1", ...)` to `"2"`, and the unknown-key edit string at about line 191, which looks for the text `"scorch_burn_damage": 1,`.
- **Pins:** `fire_smoke` only (`F16_FireSmokeRunsTwiceToOnePinnedHash`): `a74f57dcf9e98b72` to **`eef6e8af4af02afd`** (scratch run of `--script rts/data/scripts/fire_smoke.json` on a copy with burn 2; burn 3 gives `e87acd60e54bf657`). smoke, economy_smoke, earth_smoke and every `aggressive_s5` pin have no Fire player and do not move (inference from F2/F3, where only `fire_smoke` moved). `BurnoutReplayTests` compares a replay with its own run, not a pin. Batch records get a new `content_digest`; no test pins it.
- ADRs: none touched (a data value; Fix64 key already exists).

## 7. Bars to measure after (fixed before any run)

1. FB-6 (revised) at least +0.02, mix subset at least 0; FB-6 as written reported for information.
2. FB-1 to FB-5 still pass on the full `fire_faction.json` sweep (750, 1200 held out, 1500).
3. The full sweep with shipped Skai, Water and Earth data: every non-Fire fight record unchanged (0 differ); Scorching touches only Fire fights.
4. AI cells for information only, on an unspent seed checked as in `reports/fire_fm` (`git grep` over every remote branch): `fire_vs_water` Fire wins reported. Expectation: no visible change (71 of 72 cannot rise), so this cell is not a bar for P-010.

## Open questions for the developer

1. Should Scorching burn Water's units at all, or only ground units (option C)? The design text says Scorching "damages and slows" and boils shallow water (FD2, FD4); it does not say whether a Water unit standing on boiled ground burns. Default until you answer: it burns (today's rule).
2. Is a burn you can barely see (2 health per second: about 3 percent of a Windrunner's 60 health, under 1 percent of a Shellback's 220, each second) enough for Scorching to read as Fire's signature at the playtest, or should it be visibly strong (option B or beyond) with Fire's numbers trimmed elsewhere? Default: A, judged at the playtest.

## Not checked

- Any AI game with a changed burn (the cells were not re-run; section 7 says what to run).
- Terrain cases (ramp, choke, flood) of the sweep: only the flat case was measured, so boiling was never exercised in fights.
- Burnout in fights: the fight tool cannot cast it, so the combined Burnout-plus-Scorching effect in games is inferred, not measured.
- 750 and 1200 for the variants (1500 only; the committed sweep shows the same sign at all three values for the shipped data).
- Option C and the percent-of-health and damage-taken variants (they need code).
- Whether the slow should be kept at 0.8: it is design text ("slows"), and it helps the Mortar; only its effect on one Water fight was seen.
