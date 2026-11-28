<!-- rts/docs/reports/ai_water_fixes/suite_chunks.md -->
<!-- Per-chunk totals of the WF-1 suite run (Debug build of the WF-1 commit), one line per chunk, so a restart can resume. Part of rts/docs/reports/ai_water_fixes. -->
ai_econ_raid Passed!  - Failed:     0, Passed:    66, Skipped:     0, Total:    66, Duration: 39 s - Rts.Sim.Tests.dll (net8.0)
ai_mech Passed!  - Failed:     0, Passed:    50, Skipped:     0, Total:    50, Duration: 9 m 42 s - Rts.Sim.Tests.dll (net8.0)
ai_fight Failed!  - Failed:     1, Passed:   107, Skipped:     0, Total:   108, Duration: 29 m 59 s - Rts.Sim.Tests.dll (net8.0)
harness_1 Passed!  - Failed:     0, Passed:    49, Skipped:     0, Total:    49, Duration: 52 m 40 s - Rts.Sim.Tests.dll (net8.0)
net Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 3 m 37 s - Rts.Net.Tests.dll (net8.0)
lane 1 done
ai_rest (one chunk) was stopped by the tool's two-hour limit; split into ai_r1, ai_r2, ai_r3 below
ai_fight_d Passed!  - Failed:     0, Passed:    24, Skipped:     0, Total:    24, Duration: 2 s - Rts.Sim.Tests.dll (net8.0)
ai_r3 Passed!  - Failed:     0, Passed:    84, Skipped:     0, Total:    84, Duration: 33 m 8 s - Rts.Sim.Tests.dll (net8.0)
rest Passed!  - Failed:     0, Passed:   725, Skipped:     0, Total:   725, Duration: 1 m 26 s - Rts.Sim.Tests.dll (net8.0)
ai_r1 Passed!  - Failed:     0, Passed:    72, Skipped:     0, Total:    72, Duration: 42 m 3 s - Rts.Sim.Tests.dll (net8.0)
harness_2 Passed!  - Failed:     0, Passed:   114, Skipped:     0, Total:   114, Duration: 48 m 58 s - Rts.Sim.Tests.dll (net8.0)
lane B done
ai_r2 Passed!  - Failed:     0, Passed:    73, Skipped:     0, Total:    73, Duration: 1 h 17 m - Rts.Sim.Tests.dll (net8.0)
replay Passed!  - Failed:     0, Passed:    30, Skipped:     0, Total:    30, Duration: 1 m 44 s - Rts.Replay.Tests.dll (net8.0)
ai_water_fixes (final tweak commit, comments and two added assertions) Passed!  - Failed:     0, Passed:    15, Skipped:     0, Total:    15
ai_fight failure was AiFightTests.DProfiles_SwitchesAndValidation (profile-list exemption lacked aggressive_s5_w; same list fixed in AiOpeningTests L1 and AiVarietyTests); re-run ai_fight_d 24/24 green. Sim total: 50+66+108(ai_fight 107+1 fixed)+49+114+725+72+73+84+15 chunks, all green; Net 33, Replay 30.
