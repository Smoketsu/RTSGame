<!-- rts/docs/reports/skirmish_cpu/water_wave/README.md -->
# Water Tidecaller and Wave candidates: evaluation report (spec 5.7)

Spec: `rts/docs/specs/ai_water_wave.md`. Commits: `ca872a7` (AI, harness, tests, data), `c75a537` (PREDECLARED.md, pushed before the first evaluation game). Base seeds B = 7391062845917 (this run), B2 = 9186402573815 (confirmation, not yet run). Commands, derived-seed check and decision rule: `PREDECLARED.md`. Analysis: `wave_eval.py`; its full output: `wave_eval_out.txt`; per-pair rows: `pairs.csv`.

Runs: R1 = Standard against `aggressive_s5_rxdd_tc` (5762 s, exit 0, 192 records). R2 = Standard against `aggressive_s5_rxdd_tcw` (5774 s, exit 0, 192 records). No container restart, no discarded cell, no error lines.

## Integrity (spec 5.5): OK
- I-1 192 records per run, exit 0: met.
- I-2 Standard-against-Standard games, same state_hash and play_signature in R1 and R2: 0 of 72 differ.
- I-3 Standard Water slot-games with a Tidecaller, cast or rejected cast: 0 of 240.
- I-4 R1 candidate slot-games with a cast: 0 of 120.
- Pins `7db0f85b44f92fd8` and `5865c21561f4eb86` did not move (narrow AI test run).

## Step 1 (tc): FAIL (T-5)
| Test | Result |
|---|---|
| T-1 caster trained | 120/120 = 1.000, PASS |
| T-2 reaches a fight | 118/120 = 0.983, PASS |
| T-3 economy | income_by 35/36/25 p=1.0, army ratio 36/33/27 p=0.81, median deposited ratio 1.006, PASS |
| T-4 trades (margin) | 39/56/1 p=0.100, NO_MEASURABLE_EFFECT, PASS |
| T-5 wins | better 8, worse 23, ties 65, p=0.0107, WORSE, FAIL |

Pooled win rate: Standard 0.40 [0.32, 0.49], step 1 0.26 [0.19, 0.34]. Step 1 stays hidden. Nothing was tuned.

## Step 2 (tcw): PASS on B, confirmation on B2 still required
| Test | Result |
|---|---|
| W-1 casts at fights | 112/118 = 0.949, PASS |
| W-2 valid targets | wet 93 casts, dry 217; 0 below 4 visible supply, 0 empty lane, 0 rejected, PASS |
| W-3 against step 1 (margin) | 45/41/10 p=0.75; trade ratio 0.841 against 0.819, PASS |
| W-4 trades against Standard | 43/52/1 p=0.41, PASS |
| W-5 wins | against Standard 12/18/66 p=0.36 NO_MEASURABLE_EFFECT; against step 1 18/9/69 p=0.12 |
| W-6 economy | income_by 34/37/25 p=0.81, army 38/32/26 p=0.55, deposited ratio 1.016, PASS |

Pooled win rate step 2: 0.33 [0.26, 0.42] against Standard 0.40. Pooled reported measures (step 2): 2.58 casts per game, wet share 0.30, strip supply 4.8, pushed 4.5, 10 s survival 192/310, swing per cast -61.7, opportunity episodes 93, converted 84 (0.90). Per-cell and per-arm numbers are in `wave_eval_out.txt`.

Read with care: the rule passes because nothing is measurably worse, not because anything is better. Win point estimates are below Standard in both steps (0.33 and 0.26 against 0.40), the power is low (MDE about 750 permille on wins), and the swing per cast is negative. Step 1 shows 379 opportunity episodes, 0 converted (no Wave without key `use_casts`).

## Built against the spec
Key `support_skip_unaffordable` (AiProfile, AiBrain.TrainSupport); wave-aim draw fix (AiVariety); hidden profiles `aggressive_s5_rxdd_tc` and `_tcw`; harness flags `--candidate-faction` and `--wave-observe` (WaveMetrics, WaveMetricsCollector); tests WW-1 to WW-16, H-1 to H-8.

## Deviations
- WW-5: the stall assertion is "no non-tender Train"; worker Train of `water.tender` still occurs.
- WW-13 and H-5: enemy units are removed (RemoveUnitCommand) so the Tidecaller survives the window under test.
- Profile-ID lists in seven existing AI test files and three profile tests were extended for the new IDs.

## Not run
Full test suite (about 100 minutes). Narrow runs: 326 of 328 then both fixed; harness narrow run 132 passed. Confirmation on B2. Review by `sim-reviewer` of the `rts/src/Ai` diff.

## Merge checks (coordinator, 15 Dec 2026)
- Determinism review of the `rts/src/Ai` diff (`sim-reviewer`): ready with minors, no blocker. Neither skip leaves state half-set; with the key false the code reads as before; both aim weights cannot be 0 (the loader rejects a sum of 0); the three deviated tests (WW-5, WW-13, H-5) can still fail. Minor, left as is: with budget queues on, a skipped Tidecaller records no want, so cheaper units can keep spending and delay it. The reviewer ran no tests.
- On the merged tree: Release build 0 warnings; AI, wave-harness, AI-eval and data-loader tests 631 passed, 0 failed. Full suite not run.
- One fix at merge: the key name was listed twice in the known-keys list of `AiProfile.cs`; the duplicate was removed.
- Confirmation on B2 is put off until P-013 and the flood rules are decided (both change the Water data it would be measured on). Step 2 stays unconfirmed and hidden.

## Rollback
Delete the two profile files. The key and the draw fix change no shipped profile's play (pins unmoved).
