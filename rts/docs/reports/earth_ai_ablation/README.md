<!-- rts/docs/reports/earth_ai_ablation/README.md -->
<!-- Report of the Earth AI ablation (4 Dec 2026): why the Earth AI got worse after it learned its abilities (specs/ai_earth_abilities.md). Profile variants of aggressive_s5 in scratch copies of rts/data, earth_vs_water (and earth_vs_skai) on the A-M seed, paired per game. Evidence for proposals/P-011-earth-ai-ability-use.md. Summaries and the small scripts only; raw per-game output stayed in scratch. -->
# Earth AI ablation

Branch `main` at `a6ecc31`, Release build, built once; the harness binaries were copied to scratch and run from there, so a parallel build by another agent could not change them mid-run. Nothing under `rts/src`, `rts/data` or `rts/tests` changed; every variant is a scratch copy of `rts/data` with only the `earth` plan of `ai/aggressive_s5.json` edited.

## First finding: the two cells played the same 72 games

`SeedDerivation.GameSeed` computes `baseSeed ^ Fnv1a64(map/matchup) ^ gameIndex`. The A-M seed 20261207 and the E-M seed 20261205 differ only in bit 1 (value 2), so game g at 20261207 has the same match seed as game g XOR 2 at 20261205. Checked on all 72 `earth_vs_water` records and all 72 `earth_vs_skai` records: 72 of 72 seeds equal. So the E-M and A-M cells are the same 72 games in a different order, a paired comparison already, and **a seed effect is ruled out**: E-M to A-M in `earth_vs_water` is 30 games won-to-lost and 2 lost-to-won. The seed check in the A-M report (`git grep` for the number) cannot see this; see "Not checked".

Variant D on seed 20261207 reproduces E-M exactly: in the 24 games run, every Earth and Water summary and every play signature equals the E-M record of game g XOR 2 (state hashes differ only because the content digest moved when Fire data was added). So D at 72 games is the E-M cell, and nothing merged between E-M and A-M other than the Earth plan changes the Earth-versus-Water games.

## Variants (scratch only)

Made by `make_variants.py` from `rts/data`:

| ID | Earth plan of `aggressive_s5` |
| --- | --- |
| A | shipped (abilities; openings `earth_standard` 40, `earth_guardian_line` 30, `earth_siege` 30) |
| B | `abilities` object removed; openings kept |
| C | abilities kept; opening weights 40 / 0 / 0 (`earth_standard` only) |
| D | B and C together (the pre-ability plan; control) |
| F | `abilities` holds only `casters` (Guardians still trained by rule SU and its tech; no raise, grounding or recast); openings kept |
| G | F with weights 40 / 0 / 0 |
| H | shipped, but Guardian caster `per_army_supply` 32 (was 16) and `max` 1 (was 2) |
| I | H with opening weights 70 / 0 / 30 (P-011 options O-1 and O-2) |
| J | C with Guardian caster `per_army_supply` 60 and `max` 1 |

In `earth_vs_water` recast and grounding never fire in A (0 of 72 games, by design: no flyers), so F isolates the value of Raise Ground there, and "recast only" or "grounding only" variants would equal B in this cell. Every variant also sets `ladder_verify_games` 0 in its scratch `scripts/ai_eval/ai_eval.json` (the in-process re-play of two games; tool-side, outside the content digest). Determinism was checked instead: a 4-game run of A reproduced games 0 to 3 of the A-M records byte for byte (summaries and state hashes).

## Commands

From the repository root, `S=<scratch>/ablate`:

```
dotnet build rts/RtsGame.sln -c Release -v q                       # once
cp -r rts/build/bin/Rts.Tools.BalanceHarness/Release/net8.0/. $S/bin/
python3 rts/docs/reports/earth_ai_ablation/make_variants.py rts/data $S A B C D F G H I J
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=$S/cache dotnet $S/bin/Rts.Tools.BalanceHarness.dll --data $S/<V>/data --balance --profile aggressive_s5 \
    --maps prototype_1v1 --matchups earth_vs_water --games <24|72> --seed 20261207 --jobs 4 --out $S/out/<V>_earth_vs_water_<n>
python3 rts/docs/reports/earth_ai_ablation/extend_cache.py $S/cache $S/<V>/data earth_vs_water 24 72   # before a 72 run of a variant run at 24
python3 rts/docs/reports/earth_ai_ablation/summarize.py [--first 24] <label>=<balance.jsonl> ...
python3 rts/docs/reports/earth_ai_ablation/paired.py [--xor2] <before.jsonl> <after.jsonl> [games]
```

The same harness arguments as `reports/ai_abilities_am/README.md` (`--balance`, `aggressive_s5`, `prototype_1v1`, seed 20261207, `--jobs 4`), only `--data` points at the variant. `extend_cache.py` copies the 24 finished games under the cache keys of the 72-game run (the key includes `--games`; the records do not depend on it), so a 72 run plays only games 24 to 71. Two traced games (`--trace --game 13` and `--game 44`, variants A and D) were read for timelines. Wall time about 2 hours for all batches on 4 cores shared with another agent.

## Results, `earth_vs_water` (Earth slot; same seed for every variant, so every row is paired with every other)

| Variant | Games | Earth wins (Wilson 95 %) | Army supply at 180 / 300 / 450 s (median) | Forge Rings at 300 s (mean) | Guardians trained / game | Raises / game | Workers lost (median) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| D (pre-ability; = E-M) | 72 | **66** (83 to 96) | 12 / 34 / 62 | 5.28 | 0.24 | 0 | 9.5 |
| B (openings, no abilities) | 72 | **47** (54 to 75) | 12 / 30 / 55.5 | 4.53 | 0.51 | 0 | 13.0 |
| C (abilities, standard only) | 72 | **49** (57 to 78) | 12 / 30 / 56 | 4.49 | 4.68 | 4.93 | 12.5 |
| A (shipped; = A-M) | 72 | **38** (41 to 64) | 12 / 28 / 50.5 | 4.14 | 4.86 | 5.19 | 14.5 |
| F (Guardians, no casts) | 24 | 11 (28 to 65); A on the same 24: 11 | 12 / 28 / 46.5 | 4.17 | 4.92 | 0 | 13.5 |
| G (Guardians, no casts, standard only) | 24 | 18 (55 to 88); C on the same 24: 20 | 12 / 30 / 50 | 4.50 | 4.92 | 0 | 11.5 |
| H (Guardian per 32 supply, max 1) | 72 | **43** (48 to 70) | 12 / 30 / 53 | 4.53 | 1.96 | 2.06 | 14.0 |
| I (H, openings 70 / 0 / 30) | 72 | **52** (61 to 81) | 12 / 31 / 55 | 5.00 | 1.88 | 1.78 (raise in 64 games) | 12.0 |
| J (C, Guardian per 60 supply, max 1) | 24 | 21 (69 to 96); D on the same 24: 22, C: 20 | 12 / 33 / 65 | 5.38 | 0.88 | 0.29 (raise in 5 games) | 8.0 |

Reference rows on the same first 24 games: D 22, B 15, C 20, A 11, H 18, I 20. H shows why 24-game cuts are only a direction: 18 against A's 11 on games 0 to 23, but 25 against 27 on games 24 to 71.

**Paired** (`paired.py`; won-to-lost, lost-to-won): 72 games: D to B 21 and 2; D to C 18 and 1; D to A (E-M to A-M) 30 and 2; A to B 2 and 11. A to H 8 and 13 (24-game cut: 0 and 7); A to I 7 and 21; H to I 0 and 9; D to I 17 and 3. 24 games: A to F 1 and 1; C to G 3 and 1; D to J 1 and 0; C to J 2 and 3.

**By opening drawn** (wins / games; the draw is identical in A, B, F and H, game by game; I draws with other weights: `earth_standard` 43 / 53, `earth_siege` 9 / 19):

| Opening | D (E-M, standard always) on these games | B | A | H |
| --- | --- | --- | --- | --- |
| `earth_standard` | 29 / 31 | 29 / 31 | 21 / 31 | 23 / 31 |
| `earth_guardian_line` | 21 / 22 | **7 / 22** | 9 / 22 | 11 / 22 |
| `earth_siege` | 16 / 19 | 11 / 19 | 8 / 19 | 9 / 19 |

**Tech timing** (Forge Rings at 300 s, mean; army supply at 300 s, median): B with `earth_standard` 5.35 and 34 (the Resonance Vault in 11 of 31 games, median Guardian Plans tick 12179, about 609 s); every arm with the Vault before 300 s is at 3.86 to 4.49 and 26 to 30: C (Guardian Plans at tick 5438, 272 s), A `earth_standard` (5398), `earth_guardian_line` in A and B (5549), `earth_siege` in A and B (Siege Beast Plans about 6300 to 6540). H moves Guardian Plans to tick 6919 (346 s) and gets 4.53 Forge Rings and 30 supply at 300 s: later, but still before the army is built.

## Results, `earth_vs_skai` (24 games)

Same seed, first 24 games; A is the A-M record, D reproduces E-M (24 of 24 summaries equal to E-M game g XOR 2).

| Variant | Earth wins | Army supply at 180 / 300 / 450 s (median of games still running) | Forge Rings at 300 s | Guardians / game | Raises / game | Workers lost (median) |
| --- | --- | --- | --- | --- | --- | --- |
| D | 0 of 24 | 12 / 17 / 18 | 4.33 | 1.71 | 0 | 29.5 |
| B | 0 of 24 | 10 / 13 / 18 | 3.75 | 1.54 | 0 | 28.5 |
| C | 0 of 24 | 12 / 12 / 20.5 | 3.83 | 3.17 | 3.17 | 33.5 |
| A | 0 of 24 | 10 / 12 / 8 | 3.46 | 1.46 | 1.50 | 30.5 |

Earth loses every Skai game in every arm, so the abilities neither cause nor can fix that loss. The same tech-timing cost shows at 300 s (army 17 in D against 12 to 13 elsewhere). Recast fires in 13 of 24 games in A and 18 in C, the Shaping Structure is built in 24 of 24 in both; grounding casts 3.3 per game. The 450 s medians are unreliable here (many games are over or the army is gone by then).

## What the two traces show (games 13 and 44, A against D)

- Game 44 (Earth wins in D, loses in A): at 240 s D starts its fourth Forge Ring where A starts the Resonance Vault; at 360 s D has 7 Forge Rings and 49 army supply, A has 5 and 35. A's common bank then grows from 680 to 1930 between 330 s and 480 s while its supply stays below the cap from 360 s: it is short of producers, not of money.
- Game 13: same pattern (A builds the Vault at 240 s and has 26 army supply at 300 s against 31). A trains 7 Guardians over the game for a cap of 2 alive (all 7 are lost): each replacement costs 150 common, 40 rare and 30 s of a Forge Ring.
- Raises come one at a time per 30 s window (game 13: 8 raises, in the windows ending 360, 420, 480, 540 (2), 570, 630 and 690 s) and nothing in the trace links them to a won fight.
- The "Guardian blocks the army queue" suspicion is not seen in the two traces: when a Guardian is wanted the bank holds 85 to 1900 common and 145 to 330 rare, so `TrainSupport` can pay and does not end `Produce`. Short stalls inside a 30 s window cannot be seen at this resolution.

## Not checked

- The value of one raise inside a fight (no fight-tool support for raises; F against A and G against C are the only measures: 1 and 1, 3 and 1 flips in 24 paired games each, which cannot detect a small effect).
- Where raises land (no raise position in records or traces; the mechanic cannot block own units: `TailoringMechanic.SpeedMultiplier` slows only units of another team, and enemies do not path around a patch).
- Recast and grounding effects in `earth_vs_skai` beyond the 24-game rows above (Earth loses every Skai game in every variant, so wins cannot move).
- F, G and J at 72 games; any variant on a fresh seed; single-ability variants in `earth_vs_skai`; H and I in `earth_vs_skai`; the mirror cell; option O-3 (needs code).
- Short army-queue stalls (needs a counter of thinks ended by `TrainSupport`).
- The seed rule: the A-M report's freshness check greps for the seed number, which misses seeds that differ from a spent one only in the low bits (base XOR game index). Proposed as an open question in P-011.

## Files

`make_variants.py`, `extend_cache.py`, `summarize.py`, `paired.py`, this README. Raw `balance.jsonl` per variant, logs and traces stayed in scratch.
