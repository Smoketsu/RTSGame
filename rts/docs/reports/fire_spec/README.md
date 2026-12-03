<!-- rts/docs/reports/fire_spec/README.md -->
<!-- Record of the --fights measurement behind section 4 of rts/docs/specs/fire_faction.md: the role frames measured, the command, the seed, the variants tried, and what could not be measured. Part of rts/docs/reports/fire_spec. -->
# Fire spec measurement (role frames)

Branch `review/fire-spec`. Measured on `main` at `31491f6` (Earth E-M merged); `main` then moved to `7c0200a`, which changed documentation only, so the data and code measured are the same. Release build of `rts/tools/BalanceHarness`. Nothing under `rts/data` or `rts/src` was changed: the Fire units exist only in a scratch copy of `rts/data` made by `gen.py`.

## What was measured

Five combat **role frames** plus a worker, an HQ and a production building (`frames.json`), on a scratch Fire faction with `mechanic_id` "none" (so no Scorching, which is unbuilt). The frames are role names, not units: the Fire roster is not in the repository (spec section 1.1, Q-1, Q-2). Spec section 3 maps them.

| Frame | Role |
| --- | --- |
| `fire.f_core` | core ranged, hits ground, water and air |
| `fire.f_brawler` | melee splash, walks through domes (melee ignores domes) |
| `fire.f_flak` | anti-air and anti-armour ranged |
| `fire.f_artillery` | long-range splash, tech-gated |
| `fire.f_capstone` | heavy splash walker, tech-gated |

## Commands

From the repository root:

```
python3 -I rts/docs/reports/fire_spec/gen.py rts/data rts/docs/reports/fire_spec/frames.json <scratch>
dotnet run -c Release --project rts/tools/BalanceHarness -- --data <scratch>/data --fights --fight-settings <scratch>/data/scripts/fights/fire_scratch.json --out <scratch>/out --jobs 4
python3 -I rts/docs/reports/fire_spec/table.py <scratch>/out > tables.md
```

`sweep/` holds the output of that run (`fights.jsonl`, `fights.md`, `hq_floor.jsonl`, `log_sweep.txt`) and the exact settings file (`fire_scratch_settings.json`). 1200 fights in 58 s. `gen.py` run on `rts/data` at `7c0200a` reproduces the scratch data set byte for byte (checked with `diff -r`).

## Seed

No new seed. The settings keep the sweep default `base_seed` 20261118 of `earth_faction.json` (the seed the Earth spec and E-M used); fights are deterministic and the tool did not ask for another. None of the reserved seeds 20261128, 20261219, 20261223 is used.

## Variants tried (none kept except the last)

Ten rounds (v1 to v9 and the final run; v9s is a sensitivity run, not a candidate). What each round taught:

1. v1: a range-2 brawler is a ranged unit, so Shellback domes absorb it (-0.83); every Fire mix lost to `water_ai_mix` by -0.6 or more.
2. v2: a melee brawler (range 1, no hit delay) holds against Water; the composition was then far too strong against `skai_ai_mix` (+0.50).
3. v3 to v4: cutting the brawler's splash to 0.5 moved the Water margin by about -0.5 and the Skai margin by almost nothing: against Water the brawler's splash on clustered Pummelers decides; against Skai the ranged frames decide.
4. v5: six mixes side by side; only brawler-heavy mixes with one or two anti-air frames sit inside +-0.35 of all three existing mixes.
5. v6 to v7: the anti-air frame on blast instead of kinetic (weak against light units, strong against armoured flyers); at structure multiplier 0.5 it killed a Rooted HQ in 14.4 s, so 0.4.
6. v8: brawler splash 0.5 again: Water margin -0.40 to -0.53 for every mix. Reverted.
7. v9 and final: brawler 135 health, 10 damage, splash 0.75; the mix 8 brawler, 3 anti-air, 2 core.
8. v9s (sensitivity, not a roster): a crude proxy for Scorching, the brawler, artillery and capstone dealing 1 more health point per second of cooldown to their primary target. Mix margins moved from +0.34 / -0.15 / -0.26 (Skai / Water / Earth) to +0.34 / -0.05 / -0.13. Read in the spec section 4.5.

## What could not be measured

- **Scorching** (unbuilt; `--fights` uses the real `Simulation`, so F-M measures it once F2 is merged). The v9s proxy is not Scorching: it ignores burn on splash victims, burn that outlasts the fight position, the slow, and boiled water.
- **Burnout** (no rule exists: the design text is not in the repository).
- **Kiting** (`--fights` has no kiting variant), AI play (no Fire AI plan exists), Fire mirror fights, terrain cases, the static defence and buildings (`--fights` fights mobile units only), army values other than 750 and 1500.
- The tool's checks that fail here also fail on `main` without Fire (rule2 drench, rule3 Leviathan, rule5 terrain answers, matchups_agree, rule6 Stormcaller against the Great Aerie) or name the Fire static defence that the scratch set lacks (rule1: "attacked by 0 static defences").
