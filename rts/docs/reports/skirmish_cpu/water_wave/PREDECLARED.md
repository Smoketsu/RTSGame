<!-- rts/docs/reports/skirmish_cpu/water_wave/PREDECLARED.md -->
<!-- Predeclaration of the water_wave evaluation (spec rts/docs/specs/ai_water_wave.md section 5): arms, cells, game counts, base seeds with the seed check, settings, commands and the decision rule, committed and pushed before the first evaluation game and never edited afterwards. Part of rts/docs/reports/skirmish_cpu/water_wave. -->
# PREDECLARED: Water uses the Tidecaller and Wave (CPU part of work item 4)

Written 15 Dec 2026 by the builder, before the first evaluation game. **This file is never edited after the first game.** Nothing below (arms, cells, game counts, thresholds, settings values, profile values, seeds) changes after a game has run. A defect (crash, determinism break, a rejected cast caused by a code fault) is fixed, the fix is reported, and everything is re-run from the start on the same seeds. A failed candidate stays hidden. Nothing is loosened without the developer's decision.

## Fixed inputs

- Code and data commit the harness is built from: the commit that holds this file (parent `ca872a7`: AI keys, profiles, harness flags and tests). The evaluation runs a copy of the Release build of that tree and of `rts/data`, outside the checkout.
- Profiles: Standard `aggressive_s5_rxdd`; step 1 `aggressive_s5_rxdd_tc` (use_support_units true, support_max_per_type 1, water plan support_units `{ "water.tidecaller": 12 }`, support_needs `{ "water.tidecaller": ["ground", "water"] }`, support_skip_unaffordable true); step 2 `aggressive_s5_rxdd_tcw` (step 1 plus use_casts true, wave_aim_weights `{ "melee": 0, "all": 100 }`, wave_min_enemy_supply 4, wave_max_commands_per_think 4, wave_melee_range_tiles 1 as in Standard).
- Observer settings in `rts/data/scripts/ai_eval/ai_eval.json`: wave_valid_min_supply 4, wave_contest_radius_tiles 8, wave_survival_seconds 10, wave_trade_window_seconds 600.
- Analysis: `wave_eval.py` of this folder, committed with this file. Constants in it: 20 ticks per second, 30 s income buckets, 300 s army-supply sample index 1, sign test alpha 0.05 (exact, ties out), Z 28016, valid minimum 4; thresholds T-1 0.80, T-2 0.60, T-3 median 0.95, W-1 0.50, W-3 0.95 (the placeholders of 5.6).
- Base seed **B = 7391062845917** (13 digits) for R1 and R2; confirmation seed **B2 = 9186402573815**. Both fresh by the check below.
- The two runs R1 and R2 use the same B (the pair-matched comparison of step 2 against step 1 needs identical seeds).
- Maps and cells: `prototype_1v1`; `skai_vs_water`, `fire_vs_water`, `earth_vs_water`, `water_vs_water`; 48 games per cell (24 pairs), `--max-game-seconds 2400`, `--jobs 2` (the other agents share the 4 cores).

## Seed check (done before the first game)

Checker: `seedcheck.py` in this folder (method of `raid_exposure/README.md` and `safe_build/PREDECLARED.md`), run on this tree and the fetched `origin/review/p013-water`, `flood-rules-fix`, `timing-ab`, `art-v18` and `flood-balance` (fetched 15 Dec 2026; `timing-ab` appeared on the remote during the build and was added before this file was committed; its base 3162580947381 and the flood-balance base 5738206419273 are among the spent numbers). Plus the numbers the coordinator listed as spent, and 20261128, 20261219 and 20261223. Other runs still in progress may commit seeds after this check; that residual risk is reported.

```
verify GameSeed(20261213, prototype_1v1, skai_vs_water, 0) = 8831828278328383155 expected 8831828278328383155 OK
spent numbers 28139 branches read p013-water,flood-rules-fix,timing-ab,art-v18,flood-balance
spent seeds 34982761
7391062845917 itself spent: False | evaluation derived seeds 96 distinct 96 collisions 0 | all 72-game derived 2592 distinct 2592 collisions 0 literal collisions 0
9186402573815 itself spent: False | evaluation derived seeds 96 distinct 96 collisions 0 | all 72-game derived 2592 distinct 2592 collisions 0 literal collisions 0
```

Positive control (the same script on the same tree, run before `timing-ab` was added): base 4829371650284 (spent) reports itself spent and 96 of 96 evaluation-derived seeds and 2592 of 2592 72-game derived seeds colliding. The script's verify line above reproduces `8831828278328383155` for base 20261213, `prototype_1v1`, `skai_vs_water`, game 0.

Tool smoke runs (not evaluation games, never used): the commands below with `--games 4`, `--matchups skai_vs_water,water_vs_water`, `--max-game-seconds 700` and the throwaway seed 424242 were run once per arm to test the flags and `wave_eval.py`; their games are not part of any result.

## Derived game seeds (decimal), `SeedDerivation.GameSeed(base, "prototype_1v1", cell, pair)`; game g uses pair g / 2

### B = 7391062845917
- `skai_vs_water`, pairs 0 to 23: 5092692753379348916, 5694332839737757969, 18229891541035070134, 13531865114150841450, 11047607300240355319, 4773068582669805696, 3235639676281223897, 7587880967965524243, 1991470371377164997, 14126607661095803287, 3342202965310736229, 14075398494355827941, 2086745477801692414, 14799614939191571109, 1768605360388524304, 17169880975598253251, 8339936820462911042, 428021952675374504, 5145359686215780727, 8770114117736842477, 8723997108504754194, 11402331883740171402, 16188447979731298726, 4089108016337007036
- `fire_vs_water`, pairs 0 to 23: 18048280067426778873, 9744385009335037476, 15228350980837783916, 3088705137690605596, 9937065103553210810, 7992840754921447537, 16174384462225855982, 10603877375490167338, 12806775144849579542, 15704841775458883257, 10030324656534531530, 14181290937707873619, 4915625941092255756, 11474204379919705986, 12811103059252112432, 13299661914237155346, 8549175616716419546, 17600570184092291690, 7077251934055960760, 12079965239629567234, 18419706257661862391, 4624849966846705177, 781222216379058487, 11753506443583534404
- `earth_vs_water`, pairs 0 to 23: 9485191840923820313, 7221560185597462700, 7749682486120891828, 2582204092935216317, 5515153506241979359, 1901347378552092704, 8111902745978796888, 16705771568464274917, 9060947937221812942, 13332626004531942632, 13173190056488892055, 11928946923409285158, 1528786227702931656, 7466132674603740929, 5748611516613545219, 7927338482093737227, 12544295758296276740, 9391548525470066617, 13078846445866647914, 4759586939138333665, 3325261290348955576, 10841622072642258661, 15068258249833990329, 17243311098424502998
- `water_vs_water`, pairs 0 to 23: 1196611702642855329, 2535529489967048972, 12104116095753918921, 2858905526130678470, 1665838675049402082, 2272215418915793573, 4480667263500170346, 4023503661834519400, 3165530869830652674, 15822984421217372500, 2599215215671948005, 15165637277779071010, 8794421443674220427, 9574743939072236385, 11628601401611461400, 1614318500454462458, 7451003752947842884, 1557582623447370281, 8641735401491231712, 9453718352410937692, 4749438145074398304, 5373091427858089216, 647557313169506137, 4740157149702115584
### B2 = 9186402573815
- `skai_vs_water`, pairs 0 to 23: 17121173216103644471, 7102002275627588213, 17299533825104439254, 2512041823975712879, 16387935845047984596, 15849773167418035503, 3280094758986159790, 7506959404165577139, 7291130774340044414, 2447077852705153673, 4547420952605296453, 7075499552157394158, 7198439498466398347, 16437850685538535554, 15694465350647938049, 12734555275212125317, 5174085862646495696, 14196398845683921050, 873292360248777809, 4090293619760872296, 252004717086528091, 3307562294171035458, 2161633459273807130, 10583504294348988351
- `fire_vs_water`, pairs 0 to 23: 18023907157883480935, 16228670169947553112, 6982408819180377172, 10350569925010011399, 2736609482512474506, 10521315351803443044, 11932875930735483336, 10514758140804740007, 17091332223120774385, 7078512500769850198, 2253586523489669730, 9744711612118315430, 14802066317977421690, 12621551092883154216, 7814248037769987967, 3277239381700538767, 299621061265739559, 15273978873637722351, 10039587366483322928, 861924351709982739, 16462715739211590961, 122510444767488937, 964387881347566093, 1786444709854673410
- `earth_vs_water`, pairs 0 to 23: 11927911409382766252, 15106242593953775325, 8630534003550273646, 15122807587963047084, 3494722908346191125, 18232242710497297368, 15572107489787629698, 17727723736381446419, 7901447990093117460, 6319421732952804829, 11423223455599318137, 1198637655809583074, 11674510086324443861, 4242166139345374695, 10594202638827764921, 14099084767762540812, 9434049797654518150, 12111140298945795472, 485396374024290695, 14913344393544202075, 516567162610046282, 692676890127871983, 1254083950671293134, 17603082211263829230
- `water_vs_water`, pairs 0 to 23: 14765279096063669662, 4655610105863675241, 9689491802934349340, 14375384614471476166, 12759380511133438259, 7628403922055729589, 4243625645509767511, 1315405969156679520, 16762746781915387505, 10756380963480259778, 11443217641600729950, 1805559710664922048, 3056380245825379555, 13603968454958436268, 17916173433709753391, 18199295242463167178, 8092102109492762161, 8740877300473219191, 18142359253548827320, 6070532416231494564, 4689818165949899704, 1253649598117412925, 17768398343951078572, 17972459440440778837

## Commands

Scratch folder `S=/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/cpu_pr4` (harness copy `$S/H`, data copy `$S/data`; raw outputs `$S/R1`, `$S/R2`, `$S/cache_R1`, `$S/cache_R2`, `$S/R1.stdout`, `$S/R2.stdout`). R1 first, then R2, never at the same time:

```
cd $S
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=$S/cache_R1 dotnet $S/H/Rts.Tools.BalanceHarness.dll --data $S/data --behaviour --profile-a aggressive_s5_rxdd --profile-b aggressive_s5_rxdd_tc --candidate-faction water --paired-faction water --wave-observe --checks won,income_by,army_supply_ratio_at,worker_losses_pre_overrun --games 48 --maps prototype_1v1 --matchups skai_vs_water,fire_vs_water,earth_vs_water,water_vs_water --seed 7391062845917 --max-game-seconds 2400 --jobs 2 --out $S/R1
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=$S/cache_R2 dotnet $S/H/Rts.Tools.BalanceHarness.dll ... --profile-b aggressive_s5_rxdd_tcw ... --out $S/R2   (every other argument as for R1)
python3 -I rts/docs/reports/skirmish_cpu/water_wave/wave_eval.py $S/R1/behaviour.jsonl $S/R2/behaviour.jsonl $S/pairs.csv > wave_eval_out.txt
```

A container restart in the middle of a run: the interrupted cell's partial output is discarded and the cell is re-run with the same commands and seeds (the worker cache keeps only finished workers), and the report says so. The confirmation run on B2 uses the same commands with `--seed 9186402573815` and is run only after a PASS.

## The evaluation as written in the spec (sections 5.1 to 5.6, copied unchanged)

### 5.1 Arms, seats, cells

- **Arms:** Standard (`aggressive_s5_rxdd`), step 1 (`aggressive_s5_rxdd_tc`), step 2 (`aggressive_s5_rxdd_tcw`).
- **Water-only test seat:** the candidate profile plays only the Water seat. The opponent seat always plays `aggressive_s5_rxdd` (3.1). In the Water mirror, the candidate's Water seat plays a Standard Water seat.
- **Map:** `prototype_1v1` only. **Cells:** `skai_vs_water`, `fire_vs_water`, `earth_vs_water`, `water_vs_water`. Each pair swaps factions on odd pairs, so the Water seat starts from both positions equally.
- **Dry and water-rich conditions:** the map has no water of its own (P-013), so the two conditions are recorded per cast and per opportunity second through the `wet` flag (caster on own water or not). All arms play the same data, so the terrain and flood rules are identical across arms.

### 5.2 Runs and size

| Run | `--profile-a` | `--profile-b` | Games per cell | Pairs per cell (per start position) |
| --- | --- | --- | --- | --- |
| R1 | `aggressive_s5_rxdd` | `aggressive_s5_rxdd_tc` | 48 | 24 (12) |
| R2 | `aggressive_s5_rxdd` | `aggressive_s5_rxdd_tcw` | 48 | 24 (12) |

Total: 384 games plus the spot check's 2 per run. **Size from earlier runs:** 72-game cells at `--jobs 4` took 2380 s for 144 Skai-Water games (`ai_water_fixes`, about 66 core-seconds per game), 1365 s for 48 Water mirrors (about 114), and 2278 s for 72 Earth-Water games (`ai_abilities_am`, about 127); Fire-Water is assumed to be about 70. That gives 48 x (66 + 70 + 127 + 114), about 18,100 core-seconds per run, about 9,050 s at `--jobs 2`, or about 10,000 s with 10 percent for the observer. **Both runs take about 5.5 hours.** The run is not cut short if it is slower; the wall time is reported.

The step 2 against step 1 comparison is made offline. In R1 and R2 the candidate's Water slot-game of pair p of a cell has the same seed, slot, opponent and opponent profile, so the two are matched by (matchup, game). The Standard-against-Standard games of the cross cells are played in both runs and must be byte-identical (check I-2).

### 5.3 Commands (repository root, after `dotnet build rts/RtsGame.sln -c Release`; harness copy outside the checkout as in `safe_build`)

```
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<scratch>/cache_R1 dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data rts/data --behaviour --profile-a aggressive_s5_rxdd --profile-b aggressive_s5_rxdd_tc --candidate-faction water --paired-faction water --wave-observe --checks won,income_by,army_supply_ratio_at,worker_losses_pre_overrun --games 48 --maps prototype_1v1 --matchups skai_vs_water,fire_vs_water,earth_vs_water,water_vs_water --seed <B> --max-game-seconds 2400 --jobs 2 --out <scratch>/R1
```

R2: the same with `--profile-b aggressive_s5_rxdd_tcw`, `cache_R2` and `<scratch>/R2`. Analysis: `python3 -I rts/docs/reports/skirmish_cpu/water_wave/wave_eval.py <scratch>/R1/behaviour.jsonl <scratch>/R2/behaviour.jsonl > wave_eval_out.txt`. The builder writes and commits this script. It reproduces the harness's `BEHAVIOUR_PAIRED` lines for `won`, `income_by` and `army_supply_ratio_at` exactly, as a check of itself, and uses the exact two-sided sign test (`math.comb`, ties left out, alpha 0.05).

### 5.4 Seeds

The builder picks one fresh 13-digit base seed B before anything runs, and a second one B2 for confirmation. Freshness check: the checkers of earlier reports were kept in scratch folders, not committed. Their method is in `rts/docs/reports/skirmish_cpu/raid_exposure/README.md` ("Seeds") and `rts/docs/reports/skirmish_cpu/safe_build/PREDECLARED.md` ("Seeds"). Rewrite it as `rts/docs/reports/skirmish_cpu/water_wave/seedcheck.py` and commit it:
- **Spent numbers:** every integer of 4 or more digits on any line mentioning "seed" under `rts/docs`, `rts/tools`, `rts/tests` and `rts/data/scripts/ai_eval/ai_eval.json` of this tree, and of `origin/review/p013-water`, `origin/review/flood-rules-fix`, `origin/review/timing-ab` and `origin/review/art-v18` (`git grep` on the fetched refs). Add 20261128, 20261219 and 20261223 (never to use).
- **Spent seeds:** each spent number used as a base for games 0 to 71 of every `<a>_vs_<b>` of the four factions on `prototype_1v1` and `greybox_1v1`, of the raid script stems, and as a literal seed.
- **Check:** none of B's derived seeds may be among them. The derived seeds are `GameSeed(B, "prototype_1v1", cell, p)` for p 0 to 23 of the four cells, and the same for B2. B and B2 must not be spent numbers themselves.
- Implement `GameSeed` as `SeedDerivation.cs` does (FNV-1a 64 of `map + "/" + matchup`, xor base and index, SplitMix64 finaliser, all mod 2^64). **Verify** that it reproduces `8831828278328383155` for base 20261213, `prototype_1v1`, `skai_vs_water`, index 0 (`reports/ai_water_fixes/h2h/behaviour.jsonl`, game 0). Positive control: base 4829371650284 must be reported as colliding. Print the counts into `PREDECLARED.md`.

### 5.5 Integrity checks (any failure: INVALID; fix, report, re-run all on the same seeds)

- **I-1** Both runs exit without a spot-check failure (exit code not 3), with 192 records each and no error line.
- **I-2** For every cross-cell pair, the Standard-against-Standard game has the same `state_hash` and `play_signature` in R1 and R2.
- **I-3** In every Standard Water slot-game: no Tidecaller trained, `casts` empty, `rejected_casts` 0.
- **I-4** Every R1 candidate slot-game has `casts` empty (step 1 casts nothing).

### 5.6 Decision rule

Notation:
- **C** = candidate Water slot-games and **S** = Standard Water slot-games of a run, as `--paired-faction water` selects them.
- **Not worse** = the exact two-sided sign test over pairs (ties out) is not significant at 0.05 with the candidate behind (a `BEHAVIOUR_PAIRED` verdict other than `WORSE`; the same rule offline).
- **Margin** of a slot-game = the opponent slot's `army_value_lost_window` minus its own.
- **Trade ratio** of a set of slot-games = the sum of opponent `army_value_lost_window` over the sum of own. All pooled over the four cells unless a cell is named.

**Step 1 passes** when all of these hold (R1):
- **T-1 Caster trained:** at least 80 percent of the C slot-games whose game reached 300 s train at least one Tidecaller (placeholder).
- **T-2 Reaches a fight:** at least 60 percent of the C slot-games that trained a Tidecaller have `contested_seconds` at least 1 (placeholder).
- **T-3 Production not held:** `income_by` (300 s) and `army_supply_ratio_at` (300 s) are not worse; and the median of C's common plus rare deposited by 600 s (from `income` buckets; games ended earlier count their total) is at least 0.95 of S's median (placeholder).
- **T-4 Trades:** the margin is not worse (C against S, paired).
- **T-5 Wins:** `won` is not worse.

**Step 2 passes** when all of these hold (R2, and R2 against R1 matched by (matchup, game)):
- **W-1 Casts at fights:** at least one cast in at least 50 percent of the C slot-games with `contested_seconds` at least 1 (placeholder).
- **W-2 Valid targets:** every cast has `strip_visible_supply` at least `wave_valid_min_supply`, no cast has `strip_supply` 0 (empty lane), and `rejected_casts` is 0 in every C slot-game. Reported separately for wet and dry casts. Both splits must hold.
- **W-3 No more casting with worse trades (the plan's rejection rule):** against step 1 on matched slot-games, the margin is not worse **and** step 2's trade ratio is at least 0.95 of step 1's (placeholder). Step 2 casts more than step 1 by construction, so failing either half rejects step 2.
- **W-4 Trades against Standard:** the margin is not worse.
- **W-5 Wins:** `won` is not worse against Standard, and not worse against step 1 on matched slot-games.
- **W-6 Economy:** T-3 holds for R2.

**Verdicts.**
- Each step is PASS or FAIL. A FAIL names the failed items.
- A PASS means only "confirm": run the same command(s) on B2. For step 1 that is R1. For step 2 it is R1 and R2, since W-3 needs both. That is about 2.8 or 5.5 hours, scheduled separately. A step is **confirmed** only if every one of its items passes again on B2.
- Neither verdict promotes anything. The developer decides, and every result needs a re-measure after P-013 and the flood-rule change land.

**Reported, not judged** (each per arm, per cell and pooled):
- Opportunity seconds (wet and dry) and episodes, and conversion (`episodes_with_cast / opportunity_episodes`).
- Casts per C slot-game; wet share of casts; strip and pushed supply.
- Ten-second survival rate (`survived` 1 over judged casts), wet and dry.
- Per-cast ten-second swing (`enemy_lost - own_lost`).
- Flooded damage share (`damage_own_water / (own + dry)`) dealt and taken.
- Tidecallers per game and the first Tidecaller time.
- Wins per cell with Wilson intervals, and the minimum detectable effect printed by the harness.
- Game length; worker losses before overrun.
- Every regression seen, whether or not it is in the rule.
