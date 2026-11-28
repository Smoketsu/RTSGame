<!-- behaviour.md: written by the balance harness --behaviour (rts/tools/BalanceHarness/BehaviourRunner.cs); not a source file. -->
# Behaviour checks: candidate aggressive_s5_w against baseline aggressive_s5

- Base seed 20261213, 48 games per cell in the paired layout (balance_measurement.md M.1.2), game cap 2400 s; a slot-game is one slot of one game; a profile passes a check when violated / judged is at most the check's max_violation_fraction.
- Pairing kind per faction (M.1.3): skai:full.
- Determinism spot check: 2 games re-run in-process with the observer, 0 mismatches.
- Checks not declared in behaviour_checks.json (not run): none.

**BEHAVIOUR_SUMMARY candidate=aggressive_s5_w passed=12 of=13**

    BEHAVIOUR static_defence_share profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=0.028 metric_max=0.047 bar=0.150 PASS
    BEHAVIOUR static_defence_share profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=0.027 metric_max=0.039 bar=0.150 PASS
    BEHAVIOUR hq_move_new_income profile=aggressive_s5_w games=48 held=19 violated=20 unjudged=9 metric_median=1.000 metric_max=1.000 bar=0.000 FAIL moves=30 violating_moves=20 unjudged_moves=9
    BEHAVIOUR hq_move_new_income profile=aggressive_s5 games=48 held=12 violated=19 unjudged=17 metric_median=1.000 metric_max=1.000 bar=0.000 FAIL moves=38 violating_moves=19 unjudged_moves=17
    BEHAVIOUR workers_at profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=25.000 metric_max=27.000 bar=0.000 PASS
    BEHAVIOUR workers_at profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=25.000 metric_max=27.000 bar=0.000 PASS
    BEHAVIOUR first_drop_off profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=109.000 metric_max=116.000 bar=7200.000 PASS
    BEHAVIOUR first_drop_off profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=109.000 metric_max=116.000 bar=7200.000 PASS
    BEHAVIOUR_PAIRED check=first_drop_off candidate=aggressive_s5_w baseline=aggressive_s5 pairs=24 unjudged_pairs=0 better=0 worse=0 ties=24 p=1.0000 mde_permille=1072 verdict=NO_MEASURABLE_EFFECT faction=skai skipped_pairs=0
    BEHAVIOUR income_by profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=6910.000 metric_max=7220.000 bar=0.000 PASS
    BEHAVIOUR_BY_OPENING check=income_by profile=aggressive_s5_w faction=skai opening=skai_air games=12 metric_median=6960.000
    BEHAVIOUR_BY_OPENING check=income_by profile=aggressive_s5_w faction=skai opening=skai_fast_expand games=8 metric_median=6835.000
    BEHAVIOUR_BY_OPENING check=income_by profile=aggressive_s5_w faction=skai opening=skai_standard games=14 metric_median=6915.000
    BEHAVIOUR_BY_OPENING check=income_by profile=aggressive_s5_w faction=skai opening=skai_windrunner_pressure games=14 metric_median=6840.000
    BEHAVIOUR income_by profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=7085.000 metric_max=7510.000 bar=0.000 PASS
    BEHAVIOUR_BY_OPENING check=income_by profile=aggressive_s5 faction=skai opening=skai_air games=12 metric_median=7125.000
    BEHAVIOUR_BY_OPENING check=income_by profile=aggressive_s5 faction=skai opening=skai_fast_expand games=8 metric_median=6910.000
    BEHAVIOUR_BY_OPENING check=income_by profile=aggressive_s5 faction=skai opening=skai_standard games=14 metric_median=7115.000
    BEHAVIOUR_BY_OPENING check=income_by profile=aggressive_s5 faction=skai opening=skai_windrunner_pressure games=14 metric_median=6870.000
    BEHAVIOUR_PAIRED check=income_by candidate=aggressive_s5_w baseline=aggressive_s5 pairs=24 unjudged_pairs=0 better=2 worse=22 ties=0 p=0.0000 mde_permille=786 verdict=WORSE faction=skai skipped_pairs=0
    BEHAVIOUR econ_gap profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=80.000 metric_max=168.000 bar=1000.000 PASS total_gap_sum=2991 model_error_sum=-1204 gap_judged=48
    BEHAVIOUR_BY_OPENING check=econ_gap profile=aggressive_s5_w faction=skai opening=skai_air games=12 metric_median=88.000
    BEHAVIOUR_BY_OPENING check=econ_gap profile=aggressive_s5_w faction=skai opening=skai_fast_expand games=8 metric_median=67.000
    BEHAVIOUR_BY_OPENING check=econ_gap profile=aggressive_s5_w faction=skai opening=skai_standard games=14 metric_median=84.000
    BEHAVIOUR_BY_OPENING check=econ_gap profile=aggressive_s5_w faction=skai opening=skai_windrunner_pressure games=14 metric_median=48.000
    BEHAVIOUR econ_gap profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=75.000 metric_max=132.000 bar=1000.000 PASS total_gap_sum=1856 model_error_sum=-1551 gap_judged=48
    BEHAVIOUR_BY_OPENING check=econ_gap profile=aggressive_s5 faction=skai opening=skai_air games=12 metric_median=82.000
    BEHAVIOUR_BY_OPENING check=econ_gap profile=aggressive_s5 faction=skai opening=skai_fast_expand games=8 metric_median=65.000
    BEHAVIOUR_BY_OPENING check=econ_gap profile=aggressive_s5 faction=skai opening=skai_standard games=14 metric_median=80.000
    BEHAVIOUR_BY_OPENING check=econ_gap profile=aggressive_s5 faction=skai opening=skai_windrunner_pressure games=14 metric_median=24.000
    BEHAVIOUR depot_losses_young profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=0.000 metric_max=2.000 bar=none PASS
    BEHAVIOUR depot_losses_young profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=0.000 metric_max=2.000 bar=none PASS
    BEHAVIOUR_PAIRED check=depot_losses_young candidate=aggressive_s5_w baseline=aggressive_s5 pairs=24 unjudged_pairs=0 better=4 worse=6 ties=14 p=0.7539 mde_permille=943 verdict=NO_MEASURABLE_EFFECT faction=skai skipped_pairs=0
    BEHAVIOUR harass_trade profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=25.000 metric_max=600.000 bar=none PASS
    BEHAVIOUR harass_trade profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=125.000 metric_max=475.000 bar=none PASS
    BEHAVIOUR_PAIRED check=harass_trade candidate=aggressive_s5_w baseline=aggressive_s5 pairs=24 unjudged_pairs=0 better=9 worse=15 ties=0 p=0.3075 mde_permille=786 verdict=NO_MEASURABLE_EFFECT faction=skai skipped_pairs=0
    BEHAVIOUR harass_squads profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=4.000 metric_max=7.000 bar=none PASS
    BEHAVIOUR harass_squads profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=4.000 metric_max=6.000 bar=none PASS
    BEHAVIOUR_PAIRED check=harass_squads candidate=aggressive_s5_w baseline=aggressive_s5 pairs=24 unjudged_pairs=0 better=9 worse=8 ties=7 p=1.0000 mde_permille=840 verdict=NO_MEASURABLE_EFFECT faction=skai skipped_pairs=0
    BEHAVIOUR won profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=0.000 metric_max=1.000 bar=none PASS
    BEHAVIOUR won profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=1.000 metric_max=1.000 bar=none PASS
    BEHAVIOUR_PAIRED check=won candidate=aggressive_s5_w baseline=aggressive_s5 pairs=24 unjudged_pairs=0 better=3 worse=4 ties=17 p=1.0000 mde_permille=1030 verdict=NO_MEASURABLE_EFFECT faction=skai skipped_pairs=0
    BEHAVIOUR worker_losses_pre_overrun profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=6.000 metric_max=18.000 bar=none PASS
    BEHAVIOUR worker_losses_pre_overrun profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=6.000 metric_max=17.000 bar=none PASS
    BEHAVIOUR_PAIRED check=worker_losses_pre_overrun candidate=aggressive_s5_w baseline=aggressive_s5 pairs=24 unjudged_pairs=0 better=11 worse=12 ties=1 p=1.0000 mde_permille=793 verdict=NO_MEASURABLE_EFFECT faction=skai skipped_pairs=0
    BEHAVIOUR army_supply_ratio_at profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=0.931 metric_max=2.286 bar=none PASS
    BEHAVIOUR army_supply_ratio_at profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=1.034 metric_max=2.385 bar=none PASS
    BEHAVIOUR_PAIRED check=army_supply_ratio_at candidate=aggressive_s5_w baseline=aggressive_s5 pairs=24 unjudged_pairs=0 better=12 worse=12 ties=0 p=1.0000 mde_permille=786 verdict=NO_MEASURABLE_EFFECT faction=skai skipped_pairs=0
    BEHAVIOUR trained_unit profile=aggressive_s5_w games=48 held=48 violated=0 unjudged=0 metric_median=0.000 metric_max=0.000 bar=none PASS
    BEHAVIOUR trained_unit profile=aggressive_s5 games=48 held=48 violated=0 unjudged=0 metric_median=0.000 metric_max=0.000 bar=none PASS
    BEHAVIOUR_PAIRED check=trained_unit candidate=aggressive_s5_w baseline=aggressive_s5 pairs=24 unjudged_pairs=0 better=0 worse=0 ties=24 p=1.0000 mde_permille=1072 verdict=NO_MEASURABLE_EFFECT faction=skai skipped_pairs=0

## Paired

Sign test of the pair sums at alpha 0.0500 (ai_threat_map.md 7.3); mde_permille is the share of decisive pairs in which the candidate must be better to be seen with power 0.80.

| check | candidate | baseline | pairs | unjudged pairs | better | worse | ties | p | mde permille | verdict | faction | skipped pairs |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| first_drop_off | aggressive_s5_w | aggressive_s5 | 24 | 0 | 0 | 0 | 24 | 1.0000 | 1072 | NO_MEASURABLE_EFFECT | skai | 0 |
| income_by | aggressive_s5_w | aggressive_s5 | 24 | 0 | 2 | 22 | 0 | 0.0000 | 786 | WORSE | skai | 0 |
| depot_losses_young | aggressive_s5_w | aggressive_s5 | 24 | 0 | 4 | 6 | 14 | 0.7539 | 943 | NO_MEASURABLE_EFFECT | skai | 0 |
| harass_trade | aggressive_s5_w | aggressive_s5 | 24 | 0 | 9 | 15 | 0 | 0.3075 | 786 | NO_MEASURABLE_EFFECT | skai | 0 |
| harass_squads | aggressive_s5_w | aggressive_s5 | 24 | 0 | 9 | 8 | 7 | 1.0000 | 840 | NO_MEASURABLE_EFFECT | skai | 0 |
| won | aggressive_s5_w | aggressive_s5 | 24 | 0 | 3 | 4 | 17 | 1.0000 | 1030 | NO_MEASURABLE_EFFECT | skai | 0 |
| worker_losses_pre_overrun | aggressive_s5_w | aggressive_s5 | 24 | 0 | 11 | 12 | 1 | 1.0000 | 793 | NO_MEASURABLE_EFFECT | skai | 0 |
| army_supply_ratio_at | aggressive_s5_w | aggressive_s5 | 24 | 0 | 12 | 12 | 0 | 1.0000 | 786 | NO_MEASURABLE_EFFECT | skai | 0 |
| trained_unit | aggressive_s5_w | aggressive_s5 | 24 | 0 | 0 | 0 | 24 | 1.0000 | 1072 | NO_MEASURABLE_EFFECT | skai | 0 |
