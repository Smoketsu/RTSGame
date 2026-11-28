<!-- rts/docs/specs/ai_water_fixes.md -->
<!-- Build spec (28 Nov 2026, developer's choice of AI work over a roster change, Q-3 of proposals/water_dry_ground_anti_air.md): three small general AI rules behind optional profile keys, each aimed at a root cause found in reports/water_ai_diagnosis/README.md. Rule HC: the head of production stays the head while money is saved for it. Rule RF: an opening may name the units whose research comes first. Rule SG: no predicted attack before enough of the enemy army has been seen. All are off when absent and on only in the new candidate aggressive_s5_w. Fixes the measurement (base seed 20261213, head-to-head primary, both-sides and V1-data secondary, guard RG, verdicts) before any run. Part of rts/docs/specs (index: README.md); built by Sonnet builders; the sim-reviewer pass is required for package WF-1. -->
# Spec: Water AI fixes (Leviathan starvation, attack on a token enemy model)

Written 28 Nov 2026 against `main` at `872bd1d`. Every value here is a **placeholder** for playtesting unless a source is named.

## 0. Goal, sources, ground rules

**Goal.** Fix the two faults traced in `reports/water_ai_diagnosis/README.md` with the smallest general rules:
- **A.** The Leviathan is chosen but never paid for after it is unlocked, and in the Leviathan opening its research waits behind Brinecaster Plans.
- **B.** The attack decision trusts an enemy model whose unseen part is a token. On current data, token flyers hold Water back by accident. Giving Water more mobile anti-air removes that brake, and the 300 s army collapses.

**Sources read.** `CLAUDE.md`; `STATUS.md`; `proposals/water_dry_ground_anti_air.md`; `reports/water_ai_diagnosis/README.md` (the evidence for every rule here); `specs/ai_midgame_window.md` (the pattern for keys, candidate profile and measurement); `specs/research_and_unlocks.md` R2.2 (rule RQ-1); `specs/response_suite_guard.md` (RG). Code in `rts/src/Ai`:
- `AiBrain.cs`: `Decide`, `Produce`, `PickByDeficit`, `ResearchForMix`, `Mass`;
- `AiBrainFight.cs`: `PredictedAttack`;
- `AiIntel.cs`: `SeenCounts`, `ModelCounts`;
- `AiCounter.cs`, `AiMemory.cs`, `AiVariety.cs` (`InOpening`), `AiProfile.cs` (loader, the optional-key pattern of `fight_kite_factor`).

**Ground rules (standing developer rules).**
- One strong AI. The rules name no faction and no unit. Each sits behind a profile key that is off when absent and is on only in the new candidate `aggressive_s5_w`.
- Variety stays. No rule removes an opening, a unit type or harass. Rule RF acts only in an opening that names it.
- Evaluation only on `prototype_1v1`. Nothing is tuned toward a bar, and nothing is tuned on the confirming seed. The values below were fixed before any trial. The trials in the report used exactly these values and no other.
- With the keys absent, every existing profile plays exactly as before: no pin moves.

## 1. Diagnosis in brief (details and tables: `reports/water_ai_diagnosis/README.md`)

| Fault | Root cause (file, function) | Evidence (spent seeds) |
| --- | --- | --- |
| A1: starved after unlock | `AiBrain.Produce` re-picks the head by deficit every think, and its rule-R hold lasts one think. `AiCounter.PredictorMix` / `Integers` give the Leviathan about 30 of 1,000 except in brief spikes. The bank is near 0. | 3 full traces: Shell Forge idle in 132 to 224 thinks after unlock; Leviathan head in short runs; 0 to 1 bought |
| A2: late research | `AiBrain.ResearchForMix` (RQ-1) ranks by mix weight. The Leviathan opening weighs the Brinecaster 20 and the Leviathan 10, so Brinecaster Plans go first in 11 of its 19 games. | `ai_midgame/self_s5`: Leviathan Plans done at a median 363 s, overrun 325 s, first Leviathan 483 s, none before the overrun |
| A3: data timing | Rare from 150 to 180 s; 305 to 430 rare and 135 s of serial build time before the first Leviathan | Best case about 360 s (arithmetic, README A.4): **no AI rule brings a Leviathan into the 180 to 300 s fight** |
| B: attack on a token model | `AiBrainFight.PredictedAttack` decides on `AiIntel.ModelCounts`, whose unseen part is `enemy_model_implied_count` of every type a known structure trains. Nothing requires that any of the enemy army has been seen. | 72 traces, V1 against base: first attack 30 s earlier in 34 of 36 games, at 16.5 against 21 supply, having seen 5 against 12 enemy supply. Water army lost 150 to 300 s 34 against 18.5; Skai's 6 against 7 |

## 2. The rules

### 2.1 Rule HC: the head of production stays the head while money is saved (fault A1)

**Key** `production_commit_seconds` (top level of the profile). Unit: seconds. Range: 0 to 120. Absent or 0: off.

**Memory** (`AiMemory`, per controller, not hashed by the simulation, like the other AI memory):

| Field | Type | Meaning | Range |
| --- | --- | --- | --- |
| `CommitUnitId` | string | Unit ID of the committed head; empty when none | empty or a key of the units catalogue |
| `CommitUntilTick` | int | Last tick at which the commitment holds; -1 when none | -1, or tick of setting plus `SecondsToTicks(production_commit_seconds)` |

**Behaviour, in `AiBrain.Produce` only (the purchase loop of rule 5), when the key is above 0:**
1. **Clear first.** At the start of `Produce`, clear the commitment when any of these holds:
   - `_view.Tick > CommitUntilTick`;
   - the committed unit's weight in this think's `_composition` is 0 or absent;
   - the player has no income this think (`_income` false).
2. **Override the choice.** In each pass of the loop, after the candidates are built: if a commitment exists and the committed unit is among the candidates (weight above 0, not marked unaffordable, rare covered, a free producer with requirements met), the choice is the committed unit instead of `PickByDeficit`. If it is not a candidate this pass (producer busy, rare short, requirements unmet), the pass picks by deficit as today, and the commitment stays.
3. **Set.** When the loop stops because the choice is the head that waits for money:
   - the rule-R branch with income (reserve and return), or
   - with budget queues, the `BqWant` branch;

   and no commitment exists: set `CommitUnitId` to the choice and `CommitUntilTick` to now plus `SecondsToTicks(production_commit_seconds)`. A commitment is never extended or replaced while it exists.
4. **Release.** When the committed unit is bought (the `Train` intent is emitted), clear the commitment; the loop then continues as today.
5. Nothing else changes: the payment, the reservation of rule R, the supply test, rule SU (support units, before the loop), the scout (rule 4c), workers (rule 4b).

**Edge cases.**
- Without income no commitment is set or kept (the no-deadlock branch of rule R stays as is).
- A committed unit that stops being in the mix is dropped at once.
- A supply-blocked head (`HasSupply` false) sets a commitment like a money-blocked one, because both take the same reserve branch today.
- The window bounds how long other production can be held: at the measured Water income (about 1,800 common per 60 s at 300 s) a 300-common unit is saved in about 10 s.

**Why 20 s for the candidate.** About twice the saving time of the dearest mix unit at that income. Placeholder; set before the trial.

### 2.2 Rule RF: an opening may name the units whose research comes first (fault A2)

**Key** `research_first` (optional, inside one entry of a faction's `openings`). Unit: list of unit IDs. Range: 0 to 8 distinct IDs. Absent or empty: off.

**Loader (`AiProfile`, the opening parser):**
- add `research_first` to the opening's `RejectUnknownKeys` list.
- Each ID must be a key of that opening's `composition` with weight above 0, a unit of the faction, and have at least one research item among its `requires`.
- Duplicates are an error.
- Errors use the existing `Fail` messages and name the key.

**Behaviour, in `AiBrain.ResearchForMix` (rule RQ-1) only.** While `_memory.Variety.InOpening(_view.Tick)` is true and the current opening has `research_first`, the `considered` list is built in this order:
1. the `research_first` units, in list order, whose weight in this think's `_composition` is above 0;
2. the existing list (composition units by descending weight, then ordinal ID, then support units), without the units already listed.

The loop over `considered` is unchanged: it stops at the first research bought or waited for. RQ-2, rule T, rule T2 and every other rule are unchanged. After the opening hands over, RQ-1 is as today.

**Edge cases.**
- If a listed unit's research is already finished, RQ-1 moves to the next unit, as today.
- If its researcher does not exist, RQ-1 builds it as today (the ordinally lowest researcher definition).
- A listed unit whose producer does not exist is skipped (`AnyOwnTrains`), as today.

**Candidate value.** In `water_leviathan_tech` only: `"research_first": ["water.leviathan"]`. Every other opening of both factions: absent. This settles nothing about the design (Q-2).

### 2.3 Rule SG: no predicted attack before enough of the enemy army has been seen (fault B)

**Key** `attack_min_seen_supply` (top level). Unit: supply. Range: 0 to 200. Absent or 0: off. Valid only with `use_predictor_attack` true; the loader rejects a value above 0 without it.

**Memory:**

| Field | Type | Meaning | Range |
| --- | --- | --- | --- |
| `SeenGateOpen` | bool | True once, in some think, the sighted enemy army supply reached `attack_min_seen_supply`; never cleared in a match | false or true |

**Behaviour:**
1. **Open the latch.** Every think, in `AiBrain.Decide` right after the intel step (rule 0, which updates the enemy model), when the key is above 0 and `SeenGateOpen` is false:
   - S = the sum over `AiIntel.SeenCounts(view, profile, memory)` of count x `view.SupplyOf(definition)`, in `Fix64`, in the dictionary's ordinal order. This is the sighted part of the model, without implied counts: the same part the predictor mix takes its confidence from (C2.2 step 6).
   - If S is at least `attack_min_seen_supply`, set `SeenGateOpen` to true.
2. **Gate.** In `AiBrainFight.PredictedAttack`, after `win` is computed: when the key is above 0, `SeenGateOpen` is false and `armySupply < attack_force_supply`, set `win` to false. The method still returns true, so the v2 threshold rule in `Mass` does not take over.
3. **Unchanged:**
   - the no-information case (`PredictedAttack` returns false; the v2 threshold decides);
   - rule K (kill a low HQ);
   - all-in when mined out (`Mass` skips `PredictedAttack`);
   - Defend, Retreat, harass, the measured defence, the predictor mix, rule SD.

**Edge cases.**
- An enemy that never fields `attack_min_seen_supply` of army in sight is attacked only at `attack_force_supply` (60 in `aggressive_s5`), by rule K, or when all in. This is the turtle risk for RG (4.5).
- After the latch opens, a later fall in sighted supply (losses, decay) does not close it. So the AI can press a won fight.
- The trial in the report (README B.4) used an unlatched gate, tested every think. The latched rule is identical to it until the latch first opens, and weaker after that.

**Candidate value.** 8, the existing `counter_full_confidence_supply` of `aggressive_s5` (the sighted supply at which the predictor mix trusts the model fully). Placeholder; the only value tried.

### 2.4 Considered and not proposed

- **Implied types respect their requirements** (no Thunderhead token without a known Storm Spire). The Roc Rider token would stay (no requirement), so base behaviour barely changes. Removing every token would remove base Water's brake, which is what V1 did. Not a fix for B.
- **A parity floor on the enemy side in the attack test.** Tried in two forms (README B.4). The predictor still gives Water 1.35 to 3.0 at 8 supply. Does not work.
- **Rule FK** (the kite term, `aggressive_s5_mid`). Did not stop the V1 early attack in the trial. Already measured (`reports/ai_midgame`).
- **Rule RR alone** (a rare-only wait holds no common; today bundled in `use_production_capacity`). The Leviathan opening holds 150 common for its Reef Workshop from 40 to 204 s (README A.2). Separating RR is a change to every opening's structure waits and is not a root cause of A or B. Left for a later spec (Q-4).
- **Smoothing the predictor mix** (hysteresis on the kept set). It would act on every unit's weight in every think, so it is larger than rule HC for the same effect on A1.

## 3. Package WF-1 (`rts/src/Ai`, one new profile, tests; sim-reviewer afterwards)

### 3.1 Code

- `AiProfile.cs`:
  - `ProductionCommitSeconds` (Fix64, 0 when absent), `AttackMinSeenSupply` (int, 0 when absent), and `AiOpening.ResearchFirst` (read-only list, empty when absent);
  - optional-key parsing in the `fight_kite_factor` pattern; the known-keys list; the loader checks of 2.2 and 2.3;
  - the header comment lists the package and the keys.
- `AiMemory.cs`: `CommitUnitId`, `CommitUntilTick`, `SeenGateOpen`, with the documentation standard's comments.
- `AiBrain.cs`: rule HC in `Produce`; rule RF in `ResearchForMix`; the latch of rule SG in `Decide` after rule 0. The rule list in the file header gains HC, RF and SG at their places.
- `AiBrainFight.cs`: the gate of rule SG in `PredictedAttack`.
- No `rts/src/Sim` change; no new random draw. The generator's draw sequence must be unchanged, so the opening and jitter draws of every game are identical to `aggressive_s5`.

### 3.2 Data: `rts/data/ai/aggressive_s5_w.json`

A copy of `aggressive_s5.json` with:
- `id` `aggressive_s5_w`;
- `$doc` naming this spec;
- `"production_commit_seconds": 20`;
- `"attack_min_seen_supply": 8`;
- `"research_first": ["water.leviathan"]` in the `water_leviathan_tech` opening.

Every value carries the tuning comment line, for example: `// Rule HC: seconds the head of production stays the head while money is saved for it. Unit: seconds. Range: 0 to 120 (0 = off). Source: specs/ai_water_fixes.md 2.1; placeholder.` Nothing else differs. If `aggressive_s5` changes on `main` before the build, copy the current file.

### 3.3 Acceptance tests (NUnit, `rts/tests/Sim.Tests/Ai`, new class `AiWaterFixesTests`)

Build views with the helpers that `AiProductionTests`, `AiResearchTests` and `AiMidgameTests` already use. Expected values are exact.

| # | Name | Setup | Expected |
| --- | --- | --- | --- |
| 1 | `WF1_OldProfilesAreOff` | Load every profile in `rts/data/ai` except `aggressive_s5_w` | `ProductionCommitSeconds` 0, `AttackMinSeenSupply` 0, every opening's `ResearchFirst` empty; every existing pinned test passes unchanged |
| 2 | `WF2_CandidateDiffersOnlyInTheKeys` | Load `aggressive_s5` and `aggressive_s5_w` | Equal in every property but `Id`, the two top-level keys (20 and 8) and `water_leviathan_tech`'s `ResearchFirst` = [`water.leviathan`] |
| 3 | `WF3_LoaderErrors` | Profiles with: `production_commit_seconds` -1 and 121; `attack_min_seen_supply` -1 and 201; `attack_min_seen_supply` 8 with `use_predictor_attack` false; `research_first` naming a unit not in the opening's composition, a unit with weight 0, a unit without a research requirement (`water.grasper`), a duplicate, nine IDs | Each fails to load, and the message names the key |
| 4 | `WF4_HcHoldsTheHead` | Key 20. Composition {A: 500, B: 500}; A costs 300, B 100, no rare; one free producer of each; counts A 0, B 2; bank 150; income on | Think 1: A is the head (deficit 1500 against -500), not affordable: no `Train`, reserve 300, `CommitUnitId` = A, `CommitUntilTick` = tick + 400. Think 2 (composition {A: 200, B: 800}, counts B 0, bank 200, so B is the deficit head and affordable): no `Train`, 300 reserved for A. Key absent, think 2: B is trained |
| 5 | `WF5_HcExpires` | As 4, think 2 at `CommitUntilTick` + 1 | Commitment cleared; B trained |
| 6 | `WF6_HcReleasedOnPurchase` | As 4; next think bank 450 | A trained, commitment cleared, then B trained in the same think (both producers free) |
| 7 | `WF7_HcSkippedWhenNotACandidate` | As 4; A's producer has a queue | B trained (pick by deficit); `CommitUnitId` still A |
| 8 | `WF8_HcDroppedWhenOutOfTheMix` | As 4; next think A's weight 0 | Commitment cleared; B trained |
| 9 | `WF9_HcNoIncome` | As 4 with every worker idle (`_income` false) | No commitment set; behaviour equals the key absent |
| 10 | `WF10_RfOrder` | Water view in `water_leviathan_tech`, in the opening; Reef Workshop complete and idle; Shell Forge complete; rare 300, common 100; mix `ink_lobber` 55, `leviathan` 41 | With `research_first` [`water.leviathan`]: `Train` of `water.leviathan_plans` at the workshop. Without it: `water.ink_lobber_plans` |
| 11 | `WF11_RfAfterHandover` | As 10, tick after the opening's handover | `water.ink_lobber_plans` (order as today) |
| 12 | `WF12_SgGate` | Key 8, `use_predictor_attack` true. Massing army of 16 supply that the predictor gives advantage at least 2 against an enemy model with implied entries only (sighted supply 0) | `PredictedAttack` returns true with `win` false; no attack starts. Same with the key absent: attack starts |
| 13 | `WF13_SgLatch` | As 12; then a think with 8 sighted enemy army supply; then a think with sighted supply 2 | `SeenGateOpen` true from the second think; the third think's `win` is the predictor's (true) |
| 14 | `WF14_SgForceAndKill` | As 12 with army supply 60 (`attack_force_supply`); separately, a known enemy HQ below `kill_hq_health_fraction` | Attack starts in both cases |
| 15 | `WF15_Deterministic` | Two headless `prototype_1v1` `skai_vs_water` games, `aggressive_s5_w` both sides, the same seed, 300 s cap | Identical `play_signature`, final hash and opening draws; no rejected command (`rejected=-`) |

Run the whole suite in chunks (`reports/ai_kite/suite_chunks.md`). No existing pin may move. If a test counts the profiles in `rts/data/ai`, update the count and say so in the report.

## 4. Measurement WF-B (fixed before any run; nothing tuned after a result)

### 4.0 Design

- **Primary:** head to head, `aggressive_s5_w` against `aggressive_s5`, `--paired-faction water`, 144 games (72 pairs). This is the design of `reports/ai_midgame` MG-B: in a pair, both games share seed and seats, and the candidate plays Water in one and Skai in the other.
- **Secondary, both sides:** self-play `aggressive_s5_w` against itself and `aggressive_s5` against itself, 72 games each, paired by game index.
- **Secondary, V1 data (rule SG's mechanism):** the same two self-play runs on a scratch copy of `rts/data` with variant V1 of the proposal. V1 is `units/water/reef_runner.json` `can_target` `["ground", "water", "air"]`, with `can_target_air_on_water` and its comment line removed. The copy is made outside the repository and deleted after the run; its diff goes into the report.
- **Base seed 20261213** for every game run and trace. It is in no result file on any `origin` branch at `872bd1d`, and no session has run it. The proposal's V1 plan named it too (Q-5). Spent: 5551, 8086, 31337, 20261117, 20261127, 20261201, 20261203, 20261209; **20261128** is the RG seed.
- `<dir>` is `rts/docs/reports/ai_water_fixes`. Release build of `main` with WF-1 merged.

### 4.1 Runs

```
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<dir>/cache_h2h     dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data rts/data --behaviour --profile-a aggressive_s5 --profile-b aggressive_s5_w --maps prototype_1v1 --matchups skai_vs_water --games 144 --seed 20261213 --paired-faction water --jobs 4 --out <dir>/h2h
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<dir>/cache_h2h     dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data rts/data --behaviour --profile-a aggressive_s5 --profile-b aggressive_s5_w --maps prototype_1v1 --matchups skai_vs_water --games 144 --seed 20261213 --paired-faction skai  --jobs 4 --out <dir>/h2h_skai
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<dir>/cache_self_s5 dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data rts/data --balance --profile aggressive_s5   --maps prototype_1v1 --matchups skai_vs_water --games 72 --seed 20261213 --jobs 4 --out <dir>/self_s5
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<dir>/cache_self_w  dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data rts/data --balance --profile aggressive_s5_w --maps prototype_1v1 --matchups skai_vs_water --games 72 --seed 20261213 --jobs 4 --out <dir>/self_w
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<dir>/cache_v1_s5   dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data <scratch_v1> --balance --profile aggressive_s5   --maps prototype_1v1 --matchups skai_vs_water --games 72 --seed 20261213 --jobs 4 --out <dir>/v1_s5
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<dir>/cache_v1_w    dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data <scratch_v1> --balance --profile aggressive_s5_w --maps prototype_1v1 --matchups skai_vs_water --games 72 --seed 20261213 --jobs 4 --out <dir>/v1_w
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<dir>/cache_mirrors dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data rts/data --behaviour --profile-a aggressive_s5 --profile-b aggressive_s5_w --maps prototype_1v1 --matchups skai_vs_skai   --games 48 --seed 20261213 --paired-faction skai  --jobs 4 --out <dir>/mirror_skai
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=<dir>/cache_mirrors dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data rts/data --behaviour --profile-a aggressive_s5 --profile-b aggressive_s5_w --maps prototype_1v1 --matchups water_vs_water --games 48 --seed 20261213 --paired-faction water --jobs 4 --out <dir>/mirror_water
dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data rts/data --response --profile aggressive_s5   --seeds 8 --seed 20261128 --jobs 4 --out <dir>/respseeds_aggressive_s5.jsonl
dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data rts/data --response --profile aggressive_s5_w --seeds 8 --seed 20261128 --jobs 4 --out <dir>/respseeds_aggressive_s5_w.jsonl
dotnet run --project rts/tools/BalanceHarness -c Release --no-build -- --data rts/data --response-guard --from-a <dir>/respseeds_aggressive_s5.jsonl --from-b <dir>/respseeds_aggressive_s5_w.jsonl > <dir>/response_guard.txt
```

- **Traces:** `--trace --map prototype_1v1 --matchup skai_vs_water --seed 20261213 --max-game-seconds 600 --game <g>`, for g = 0 to 3, once with both profiles `aggressive_s5` and once with both `aggressive_s5_w`, to `<dir>/traces/<profile>_game<g>.txt`.
- **Checks that stop the run:**
  - `h2h_skai` must replay no game (a re-tally of `cache_h2h`); if it plays games, stop and report.
  - The `h2h` header must read `pairing kind: skai:full,water:full`; anything else, stop and report.
- **Commits:** commit and push the cache and outputs after every 24 games and after each run. Rerunning a command resumes from its cache. Keep committed artifacts small, as in `reports/ai_midgame`.
- **Pairing:** join the `--balance` runs on (`matchup`, `game`) with a throwaway script, not committed. Commit `<dir>/pairs.md`, one row per pair: game; Water slot; Water won; Water and Skai army supply at 180, 300 and 450 s (`army_supply[0..2]`, null = dead = 0); Water `trained["water.leviathan"]` (absent = 0) and `first_tick["water.leviathan"]`; `overrun_second`; income to 300 s (sum of the first 10 `income` entries, common); end tick.
- **Sign test:** exact two-sided, α 0.05, on decisive pairs (ties left out). Per bar, print D, better, worse, ties and p.

### 4.2 Bars (Water's view)

Primary, `h2h/behaviour.jsonl` (72 pairs, candidate's Water game against baseline's Water game of the same pair):

| ID | Measure (direction) | Kind | Pass when |
| --- | --- | --- | --- |
| WB-1 | Water won (higher) | primary | BETTER |
| WB-2 | Water Leviathans trained, `trained["water.leviathan"]`, absent = 0 (higher) | mechanism, rules HC and RF | BETTER |
| WB-3 | Army ratio Water / Skai at 300 s (higher); a pair with Skai null is left out, Water null = 0 | secondary | not WORSE |
| WB-4 | Water income to 300 s, common (higher) | secondary (HC holds money) | not WORSE |
| WB-5 | Water `worker_losses_pre_overrun` (lower) | secondary | not WORSE |

Secondary, reported and judged with the same tests but not part of the verdict except SV-1:

| ID | Runs | Measure | Pass when |
| --- | --- | --- | --- |
| SB-1 to SB-5 | `self_s5` / `self_w` | WB-1 to WB-5 on self-play pairs | reported |
| **SV-1** | `v1_s5` / `v1_w` | Army ratio Water / Skai at 300 s (higher) | **BETTER**: mechanism of rule SG |
| SV-2 | `v1_s5` / `v1_w` | Water won (higher) | reported |

Guards:

| ID | Run | Check | Holds when |
| --- | --- | --- | --- |
| WG-1 | h2h_skai | Skai `won` (higher) | not WORSE |
| WG-2 | mirror_skai | `won` (higher) | not WORSE |
| WG-3 | mirror_water | `won` (higher) | not WORSE |
| RG | respseeds, response_guard | seeded response guard (`response_suite_guard.md` 3) | `RESPONSE_GUARD HOLDS` |
| WG-4 Clean commands | traces, h2h | (a) no `aggressive_s5_w` trace line has a rejection reason, or a larger count of one, than the `aggressive_s5` trace of the same game (`site_occupied` excepted); (b) the h2h spot check prints 0 mismatches | holds |
| WG-5 Variety | h2h, self-play, traces | (a) pairing kind `full`, and the Water and Skai opening draws are identical in `self_s5` and `self_w`, game by game; (b) `harass_squads` not WORSE for Water in h2h and for Skai in h2h_skai; (c) for each opening of each faction in self-play, no army unit type with baseline median trained at least 2 has candidate median 0; (d) in each candidate trace, each side alive at 300 s starts at least one attack before 600 s or its HQ's death, or did so in the `aggressive_s5` trace of the same game | holds |
| WG-6 Suite and pins | suite | full suite green on the measured commit; no existing pin moved; no assertion loosened | holds |

### 4.3 Stated power (before the run)

Thresholds, exact two-sided 0.05: 8 decisive pairs need 8, 12 need 10, 24 need 18, 48 need 32, 72 need 45.
- **WB-1.** Water wins about 0 of 72 today. The minimum detectable effect at power 0.8 is about 8 of 72 pairs in which only the candidate's Water wins.
- **WB-2.** A Leviathan appears in about 25 percent of Water games today (`ai_midgame` 18 of 72; `roster_numbers_2` 20 to 33 of 72). If the candidate raises that to 50 percent, about 30 pairs are decisive with 25 better: power about 0.9. At 35 percent the power is low (about 0.3).
- **SV-1.** The trial gave 21 better and 7 worse of 36 for the gate alone (README B.4). If the true better share is 0.7, about 60 decisive pairs give power of about 0.9.
- **Guards** detect only large regressions, as in MG-B.

### 4.4 Verdicts

- **Switch on:**
  - when: WB-1 BETTER, WB-2 BETTER, SV-1 BETTER, no bar WORSE, every guard holds.
  - what happens: the developer decides whether the three keys go into `aggressive_s5`, which moves the `aggressive_s5` pins once (re-pin table as in `roster_numbers_2`).
- **Merge off:**
  - when: WB-1 not significant and not WORSE, WB-2 BETTER or SV-1 BETTER, no bar WORSE, every guard holds.
  - what happens: WF-1 is merged with the keys absent from every profile but `aggressive_s5_w`, which stays a candidate. A rule whose own mechanism bar is not BETTER is removed from `aggressive_s5_w` before the merge: HC and RF go together on WB-2, SG on SV-1. The report records which rules stayed.
- **Drop:**
  - when: any bar WORSE, a guard fails, or neither WB-2 nor SV-1 is BETTER.
  - what happens: WF-1 is not merged. The branch and the report stay for the record.
- There is **no revision round on 20261213**: a new value or rule is a new spec revision with a new unspent seed.

### 4.5 Expected result (stated before the run)

- **WB-1: no measurable effect.** 0 to 2 candidate-only Water wins of 72. No trial game was won by Water, and A.4 of the report shows no Leviathan can reach the 180 to 300 s fight. **These rules are not expected to make Water win.** They remove two AI faults, so that the next lever (a roster or data change, or the predictor's over-rating of small armies) is measured on an AI that does not hide or amplify it.
- **WB-2: BETTER, probably.** More games with a Leviathan, mostly after 360 s.
- **WB-3: not WORSE**, leaning better (base with the gate: 14 / 7 in the trial; not significant).
- **WB-4: the risk.** Rule HC holds money for up to 20 s. Income itself should not fall, but if HC delays workers' depots, WB-4 could lean worse.
- **SV-1: BETTER** (trial 21 / 7 at 36 games).
- **RG: a risk.** Rule SG makes the AI slower to attack an enemy it has not seen. The two turtle scenarios are the noisy ones (`response_suite_guard.md` 1).
- **Skai still wins at least 66 of 72** self-play games on base data.
- **Verdict most likely: Merge off.**

### 4.6 Reported, not judged

For both profiles, over the Water slot-games of h2h, self-play and V1:
- median trained units per type;
- army supply at 180, 300 and 450 s, own and Skai's;
- the first Leviathan tick, and its count before `overrun_second`;
- Leviathan Plans completion tick;
- income per 30 s bucket to 300 s;
- worker losses before the overrun, the overrun second and the end tick.

From the traces: stance, attacks and losses at 150 to 360 s in the table form of `ai_midgame_window.md` 1.1, plus the first `Attack` stance tick of each side.

## 5. Build order (each package sized for one Sonnet session)

1. **WF-1** (builder): section 3, on a branch from `main`. Run the suite in chunks. Then the `sim-reviewer` (Opus) reviews `rts/src/Ai` for determinism and for "no faction or unit named". Merge after review. No pin moves.
2. **WF-B** (builder): section 4 on `main` with WF-1 merged.
   - Run the commands in the order of 4.1, committing and pushing as stated.
   - Write `pairs.md` and the sign tests, judge every bar and guard, and write `<dir>/README.md` (path header): commands, wall times, the data commit, the V1 diff, every bar row, the guards with evidence, 4.6 and the verdict.
   - Do not tune or rerun on another seed.
   - Give changelog bullets to the coordinator; do not edit `CHANGELOG.md` or `STATUS.md`.

## 6. Out of scope

- Any change to unit, research, map or tuning data (the Leviathan's tech chain, the rare economy, V1 itself), and any `rts/src/Sim` change.
- The fight predictor's over-rating of small Water armies at 150 to 250 s (README B.6). This needs its own spec.
- Rule RR as a separate key; implied-type requirements; mix smoothing (2.4).
- Maps other than `prototype_1v1`; Unity.

## Questions for the developer (builders use the defaults)

| # | Question | Default |
| --- | --- | --- |
| Q-1 | The Leviathan cannot be on the field before about 360 s with the current tech chain: Reef Workshop, Leviathan Plans (175 rare, 45 s), then 300 + 80 and 60 s, with rare from 150 s. The median game is decided at 325 s. Is the Leviathan meant to be a late-game unit, or should it reach the midgame (a data question: cost, research, build time)? | Late-game, as the data stands; no data change here. If you want it earlier, a separate data spec. |
| Q-2 | In the Leviathan opening, should Leviathan Plans come before Brinecaster Plans? The opening's composition weighs the Brinecaster 20 and the Leviathan 10, which RQ-1 reads as "Brinecaster first". | Yes, in the candidate only (`research_first`), without changing the opening's weights. |
| Q-3 | Should the AI hold back its first attack until it has seen a real part of the enemy army (rule SG)? It makes the AI slower against an enemy that hides its army. | Yes, at 8 supply, in the candidate only, until the measurement says otherwise. |
| Q-4 | Today the Leviathan opening holds 150 common for its Reef Workshop from about 40 to 204 s, while it waits for rare. Is a separate spec for "a wait for rare holds no common" (rule RR on its own) wanted? | Not now; noted for later. |
| Q-5 | The proposal's V1 measurement also named seed 20261213. This spec uses it, as the coordinator directed. If the V1 roster measurement is ever run, it needs a new seed. Agree? | Yes; the V1 measurement takes the next unspent seed. |
| Q-6 | If the verdict is "merge off", should `aggressive_s5_w` stay as a candidate to stack with later Water work? | Yes. |
