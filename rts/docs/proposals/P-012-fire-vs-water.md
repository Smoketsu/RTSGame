<!-- rts/docs/proposals/P-012-fire-vs-water.md: proposal (10 Dec 2026) on why Fire beats Water in AI games far above bar FB-9 of specs/fire_faction.md (71 and 67 of 72, band 12 to 60): diagnosis from the committed records, plain fights with the AI's real mixes and paired scratch probes on base seed 7701042219 (reports/fire_vs_water), four options with measured or estimated effects on fire_vs_water and on Fire's other cells, a recommendation, acceptance bars for a re-measure, open questions. No code, data, test or bar is changed by this file. Index: rts/docs/proposals/README.md. -->
# P-012: Fire against Water

Written 10 Dec 2026 against `main` at `00267c3`. **Status: awaiting the developer.** Evidence, commands and every table: `reports/fire_vs_water/README.md`. Every value below is a placeholder; nothing is built until the developer or the coordinator decides.

## Decision asked (three lines)

1. **Burnout is the lever; Scorching, boiling and the map are not.** Turning all of Scorching off (no boiling, no slow, no burn) leaves Fire at 23 of 24 paired games (control 22); halving Burnout's bonuses or removing Burnout takes Fire to 17 and 18.
2. **A general Burnout cut is not acceptable**: halved bonuses cost Fire 6 of its 9 wins against Skai and 11 of 35 against Earth (72 paired games each).
3. **Recommended: water puts out fire** (option A): a drench hit ends a Fire unit's Burnout. Only Water deals drench, so no other cell can move. It needs a small Fire-mechanic change and your approval of the rule; it is not yet measured.

## 1. Where the advantage is not

Measured unless marked; all figures from `reports/fire_vs_water`, re-measure records (`reports/remeasure_p009_p011`, seed 7701042219) and F-M records (`reports/fire_fm`, seed 20261211).

- **Not Water's economy.** Water's income per 60 s at 300 s is 1740 against Fire, 1740 against Earth and 1715 against Skai; its second depot comes at tick 4024 against Fire and 4082 against Earth. Water is not starved.
- **Not `field_depleted`.** Water's 1510 rejections come from 3 of 72 games (780, 266, 464), the three longest of the cell (end ticks 19392 to 21483, median 11005.5): the fields near the surviving bases are mined out. Water won two of the three. `skai_vs_water` shows the same in its long games, and F-M had no game past tick 15606, hence 0. Scorching never touches a resource-field tile (`ScorchingMechanic.cs` line 273).
- **Not the map.** `prototype_1v1` has no water of its own. All water is Water's flood from Tidepools and the Grand Shell (1 depth unit per second each, capacity 40); boiled tiles refill from the sources at the next flood updates.
- **Not Scorching, boiling, the scorch slow and burn on water-layer units, or P-010's burn 2.** The probe with `scorch_boils_water` false, slow 1 and burn 0 (the upper bound of every one of those variants) gave Fire 23 of 24 (flips 1 to Water, 2 to Fire, sign p 1.0). In plain fights with kiting, Scorching off moves Fire's margin by +0.06 (real mixes) and -0.11 (FB-1 mixes) (`reports/fire_vs_water`, section 2).
- **Not the Fire opening.** All three Fire openings win against Water (standard 26 of 26, pressure 23 of 23, artillery tech 18 of 23), and Burnout volume is not higher against Water (73.0 casts per Fire slot-game) than against Earth (78.9).

## 2. Why Fire wins games it loses in plain fights

Bar FB-1 put `fire_ai_mix` at -0.225 against `water_ai_mix` (-0.122 after P-010). The AIs do not train those mixes: against Fire, Water trains Reef Runners 42, Spoutlings 27, Graspers 21, Shellbacks 6 per game, and Fire trains Skyburners 40, Ember Slingers 35, Slagfists 24. With those mixes at 1500 (scratch sweep):

| Pair | Kite off | Kite on (AI rule D.6.2, both seats) |
| --- | --- | --- |
| Fire's game mix against Water's game mix | -0.165 | -0.186 |
| Earth's game mix against Water's game mix | +0.425 | +0.409 |

So in a plain, equal-value fight Water still beats Fire's real army, and kiting does not change that; yet Fire wins 67 of 72 while Earth, which crushes Water's mix, wins 48. The difference the fight tool cannot see is **Burnout**: it never casts it (`FightRunner.cs`), while the AI casts it 60 to 80 times per game, at the start of fights, for 6 s of x1.5 damage and x1.3 speed. Paper reasons it bites hardest on Water: Water's main units are light and cheap (Reef Runner 66 health, Spoutling 90, Grasper 110), and x1.3 makes a Slagfist (2.6 to 3.38 tiles per second) faster than a Grasper or Spoutling on dry ground (2.55) and lets Ember Slingers and Skyburners out-run them; Earth's units are already slower than Fire's (Bruiser and Lancer 2.2), so the speed adds less there.

What the records add (medians): the game turns between 300 and 450 s. Fire's army grows from 33 to 64 supply while Water's stays at 28 to 29 (against Earth, Water reaches 43). Fire earns 1920 per 60 s at 300 s against Water, more than against Earth (1785), and loses only 9.5 workers.

**Probes** (`fire_vs_water`, games 0 to 23 of the re-measure; the control reproduced all 24 records exactly):

| Variant (one change in `tuning/fire.json`) | Fire wins | Flips to Water / to Fire (p) | Water army 300 / 450 s | Fire army 300 / 450 s |
| --- | --- | --- | --- | --- |
| control | 22 of 24 | n/a | 28.5 / 29.5 | 34 / 62 |
| Scorching off (boil off, slow 1, burn 0) | 23 | 1 / 2 (1.00) | 27 / 27 | 32 / 60 |
| Burnout bonuses halved (speed 1.15, damage 1.25) | 17 | 5 / 0 (0.0625) | 29.5 / 38 | 30 / 55 |
| Burnout off (`burnout_units` empty) | 18 | 5 / 1 (0.219) | 28.5 / 34 | 32 / 59 |

On 24 games neither Burnout probe is significant on its own (p 0.0625 and 0.219), but both point the same way, Scorching off does not, and Water's army at 450 s rises only in the Burnout probes. Scaled to 72 games, 17 to 18 of 24 is about 51 to 54 (inference). The 72-game run of the halved variant was stopped for machine time (`reports/fire_vs_water`, section 3).

**Residual.** Even with no Burnout, Fire wins 18 of 24 (about 75 percent, just inside FB-9's 83 percent cap). The visible reasons are Fire's income lead and Water's Reef-Runner-heavy mix (Reef Runners lose to the Slagfist by +0.51 and the Ember Slinger by +0.15 in the F-M sweep; Water trained 25 per game in F-M and 42 now, after P-009's kite-aware choice). No probe isolates them (Not checked).

## 3. Options

| | Change | `fire_vs_water` (Fire wins of 72) | `fire_vs_skai` (9 now) / `earth_vs_fire` (Fire 35 now) | What it breaks | Design |
| --- | --- | --- | --- | --- | --- |
| **A** | Drench douses Burnout (rule text below), new key `burnout_doused_by_damage_type` = `"drench"` | **estimate 50 to 62** (Burnout off measured 18 of 24; a doused unit has still paid its health, so A can exceed Burnout off where Spoutlings fight; early fights before the first Spoutling, about 270 s, are untouched) | **0 / 0 by construction**: only Spoutling, Coral Turret and Grand Shell deal drench; the Fire mirror, Earth and Skai cells cannot change | Fire-mechanic code (sim-reviewer pass); every hash through the data digest; new tests | New rule on Burnout (P-008 placeholder ability); Scorching and boiling untouched; **developer decides** |
| **B** | `burnout_speed_multiplier` 1.3 to **1.15**, `burnout_damage_multiplier` 1.5 to **1.25** | measured: 17 of 24 (paper: about 51 of 72) | measured: **3** of 72 (1 / 7 flips, p 0.070) / **24** of 72 (10 / 21, p 0.071) | data only; every hash through the digest; `FireDataTests` tuple and range rows | P-008 numbers only; no design-doc number |
| **C** | Water AI: in Water's plan only, a new key `burst_fallback_seconds` (placeholder 6): a Water unit whose target or nearest enemy is burning falls back as in rule D.6.2 until the burst ends | not measured; paper: below A (Water also stops shooting while it falls back) | 0 / 0 (the key is absent from every other faction's plan) | AI code in `rts/src/Ai`, no simulation change; AI pins only if a test plays Fire against Water | none |
| **D** | No change now; FB-9's Water half waits for the playtest | 67 | 9 / 35 | nothing | none |

**Rule text for A** (spec 2b, new 2b.6; ScorchingMechanic also implements the existing `IIncomingHitHook`, so no core change):

- `IncomingDamageMultiplier` always returns 1 (A never changes damage).
- `OnHitLanded(sim, target, damageType)`: when `damageType` equals `burnout_doused_by_damage_type`, the key is not empty and the target is burning, append the target's ID to a douse buffer (the mechanic's own state; empty at hash time).
- Step 8.5, before the existing bookkeeping: for each buffered ID in ascending order (duplicates once) whose unit is still burning, set its entry's end tick to the current tick (the ready tick is unchanged, so the cooldown keeps running from the cast) and add a new `BurnoutDousedEvent(tick, unit)`; the existing `BurnoutEndedEvent` fires in the same pass. Clear the buffer.
- Hash: write the douse-buffer count after the Burnout entries (always 0 at hash time, as for the request buffer).
- Key (`tuning/fire.json`): `burnout_doused_by_damage_type`, unit: damage type name, range: empty (off) or a damage type of `tuning/combat.json`, starting value `"drench"`, placeholder. The core names no faction; the value is a damage type from data.
- Harness: `MechanicDetectors` counts `burnout_doused` per player from the new event.

Considered and not offered: **any Scorching lever** (boiling off, scorch effects not on water-layer units, burn back to 1, P-010 option C): their common upper bound measured 23 of 24, no effect. **Burnout cooldown or health cost**: general like B, so the same collateral (not measured). **Water unit buffs**: not specific to the matchup; Earth beats Water 48 of 72 against P-011's R-1 floor of 47, so a Water buff likely breaks R-1 (inference), though it would help Water against Skai (4 of 72).

## 4. Recommendation and what it breaks

**A**, measured as in section 5 before anything ships; **D** until it is built. A is the only option that cannot touch Fire's two other cells, it leaves Burnout as strong as today against Skai and Earth, it keeps Scorching and boiling exactly as designed (FD2, FD4), and it reads well to a player: water puts fire out. B is measured and works on Water but halves Fire's wins against Skai and moves Earth against Fire from even to 48 to 24; it is listed so you can see the price of a general cut. C is the fallback if you do not want water to counter Burnout as a rule.

Edits for A (builder tier, then the sim-reviewer pass every Fire change gets):

- `rts/src/Sim/Factions/Fire/ScorchingMechanic.cs`: implement `IIncomingHitHook`, register it in `OnMatchStart` (`RegisterIncomingHitHook`, order by Id after `tailoring`), the douse buffer, step 8.5 and the hash line above. `BurnoutEvents.cs`: `BurnoutDousedEvent`. `Data/Tuning/FireTuning.cs` and its loader: the key, validated against the combat damage types.
- `rts/data/tuning/fire.json`: the key with its comment line (Source: P-012 option A; placeholder). `docs/specs/fire_faction.md`: 2b.6, the key in the 2b.7 table, the hash layout of 2b.5.
- Tests: `tests/Sim.Tests/Fire/FireDataTests.cs` (shipped tuple, F12 range table, unknown-key and bad-type cases); new `ScorchingTests` cases (a drench hit on a burning unit ends the burst on that tick and leaves the ready tick; a kinetic hit does not; empty key does nothing; two drench hits in one tick give one event; determinism of two runs; hash coverage of the buffer count).
- **Pins**: every pin moves once through the content digest (`fire_smoke`, smoke, economy_smoke, earth_smoke, the `aggressive_s5` traces and every test P-010 re-pinned, for example `DeterminismTests`, `AiFirePlanTests`, `SkirmishAiTests`, `HarnessUnitTests`); older replays are refused; the PC session repeats the Unity hash check. Protocol and replay format unchanged (no new command).

Edits for B, if chosen instead: two values in `tuning/fire.json`, the `FireDataTests` tuple at about line 73 and range rows at lines 165 and 166, the same re-pins.

## 5. Acceptance bars for the re-measure (fixed before any run)

On an unspent base seed checked as in `reports/remeasure_p009_p011` (`git grep` over every remote branch, derived-seed overlap check), `aggressive_s5`, `prototype_1v1`, `--balance`, each cell once:

1. **FB-9, Water half:** `fire_vs_water` Fire wins 12 to 60 of 72.
2. **No collateral (A and C):** on the same seed, `fire_vs_skai` (72), `earth_vs_fire` (72), `fire_vs_fire` (24), `earth_vs_water` (24) and `water_vs_water` (24) played with and without the change give the same result, end tick and play signature in every game (state hash and content digest may differ). For B: report the Skai and Earth cells; B fails if `fire_vs_skai` falls below its pre-change count on the same seed by more than 2.
3. **The rule fires (A):** `burnout_doused` at least once in at least 54 of 72 Fire slot-games of `fire_vs_water`; median reported.
4. **FB-11 still passes** in `fire_vs_skai` and `fire_vs_water` (use share at least 0.9, median casts at least 3, no `insufficient_health`).
5. Information: Water army supply at 450 s (median, now 29) and Fire wins by opening.

The probe numbers above were chosen and measured on the same 24 or 72 games; expect fresh games to show a smaller effect.

## 6. Questions for the developer

1. **Should water put out Burnout (A)?** The design text gives Fire two mechanics and says scorch boils water (FD1, FD4); nothing says water counters Fire. Default until you answer: no rule change (D).
2. If yes, does a drench hit **end the burst** (the rule above) or only **cancel the bonus while the unit is wet**? Default: end the burst (simpler to read; stronger).
3. Even with no Burnout, Fire wins about 75 percent of these games. Is a Fire-leaning matchup intended (fire boils water), with FB-9's 60-of-72 cap as the only limit? Default: yes, keep the cap and do not chase the residual.
4. Burnout's speed and damage (P-008 placeholders) are not the problem against Skai or Earth; keep them? Default: keep.

## 7. Not checked

- Option A and option C in games: both need code, so their Water figures are estimates, not measurements.
- Burnout damage alone (the spec's first named lever), cooldown 60, health cost, and burn 1 as separate probes (machine time; Scorching off bounds burn 1).
- What carries Fire's remaining edge without Burnout (income lead, Reef-Runner-heavy mix): no probe isolates it.
- The Water AI's flood placement (9.1 flood sources per game against Fire, 11.2 against Earth) beyond the Scorching-off probe; whether Water's turrets or Grand Shell would douse often.
- Maps other than `prototype_1v1`; the fight tool's flooded case (decided by which seat owns the water).
- Two traced games read; no per-interval loss timeline for the probes.
