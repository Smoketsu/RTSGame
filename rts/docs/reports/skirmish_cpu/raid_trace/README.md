<!-- rts/docs/reports/skirmish_cpu/raid_trace/README.md: worker-raid trace of the four Skai raid variants (plan step 2, observation only). -->
# Worker-raid trace: why the first Skai worker dies

[Plan, step 2](../PLAN.md) · [Review](../README.md#2-a-player-can-pressure-the-economy-repeatedly) · Branch `review/raid-trace` · Nothing was tuned and no game behaviour changed.

## What was built

`--raid-trace <out.jsonl>` in the balance harness response mode (needs `--only <raid scenario>`; off by default, and with it off nothing runs or prints differently). It listens to simulation events, reads state between steps, and watches the commands the CPU submits through a wrapper that forwards them unchanged. A traced run ends in the same state hash as an untraced one (tested). Code: `rts/tools/BalanceHarness/RaidTrace.cs`; settings (sample interval, look-back, recovery fraction, income window): `rts/data/scripts/ai_eval/raid_trace.json`.

Per wave it records: first raider the CPU's team could see within 12 tiles (the scenario's `raid_radius_tiles`) of a drop-off and which site; first hit on a worker; defender arrival (first own army unit or finished tower within weapon range of a raider at a drop-off); when gathering fell below and returned to 90% of its pre-wave count; idle worker-seconds in the wave window; common income in the 60 s before, during and after. Per worker death: position, killer, the worker's order, whether and when it was last sent away (and whether that line crossed raider reach, or it was already inside reach), and its position every 0.5 s for the preceding 5 s with the distance to the nearest visible raider. Per order that sends workers elsewhere: tick, worker count, destination, and the same line check.

**Not available:** the reactive-tower decisions the AI skipped, with reasons. The AI does not expose them, and adding a hook would mean editing `rts/src/Ai`. The trace header says `tower_decisions: not_exposed_by_the_ai`. A pure read-only hook is the one thing needed before the plan's "log the exact refusal reason" item.

## Reproduction of the plan's table

Seed 1234, `aggressive_s5`, `response_worker_raid_skai.json`, only `use_raid_workers` and `use_raid_response` changed (scratch copies of `rts/data`).

| use_raid_workers | use_raid_response | Worst wave losses (plan) | Worst wave losses (here) | Defence nearby at 330 s (plan) | Here |
|---|---|---:|---:|---|---|
| Off | Off | 4 | 4 | No | No |
| On | Off | 6 | 6 | No | No |
| Off | On | 4 | 4 | Yes | Yes |
| On | On | 7 | 7 | Yes | Yes |

The plan's table is reproduced exactly.

## Commands

```bash
dotnet build rts/RtsGame.sln -c Release -v q
S=<scratch>/raid_trace            # outside the repository
for v in off_off on_off off_on on_on; do
  cp -r rts/data $S/$v
done
# in $S/<v>/ai/aggressive_s5.json set only these two keys (false/false, true/false, false/true, true/true):
#   "use_raid_workers": ...,  "use_raid_response": ...
for v in off_off on_off off_on on_on; do
  dotnet rts/build/bin/Rts.Tools.BalanceHarness/Release/net8.0/Rts.Tools.BalanceHarness.dll \
    --data $S/$v --response --profile aggressive_s5 --only response_worker_raid_skai.json --raid-trace $S/$v.jsonl
done
```

Raw traces (not committed): `raid_trace/off_off.jsonl`, `on_off.jsonl`, `off_on.jsonl`, `on_on.jsonl` in the session scratch folder.

## Reading the traces

**The four runs are identical up to 125.0 s.** The same raid reaches the same depot, and the same worker (ID 36, gathering on field 3 at about 26.5, 15.2) is the first to die in all four.

### First worker death, per variant (seconds of game time)

| Event | off / off | on / off | off / on | on / on |
|---|---|---|---|---|
| Wave spawns | 120.00 | 120.00 | 120.00 | 120.00 |
| First raider visible near a drop-off (Windrunner 25, depot 31 at 27.5, 13.5) | 123.10 | 123.10 | 123.10 | 123.10 |
| First hit on a worker (worker 36) | 124.65 | 124.65 | 124.65 | 124.65 |
| Evacuation order for worker 36 | none | 125.00: 3 workers (32, 36, 43) to field at 10.5, 7.5 (home) | none | 125.00: same order |
| Worker 36 dies | 125.60 (gathering) | 125.95 (walking, at 24.5, 13.2) | 125.60 (gathering) | 125.95 (walking) |
| Defender in weapon range of a raider | 128.70 (own Windrunner 44) | 127.45 (own Windrunner 44) | 148.90 (Talon Archer 48) | 147.45 (Talon Archer 48) |

Time from first sight to death: 2.5 s (no order) and 2.85 s (ordered). The trace of worker 36: no raider visible to it until 2.1 s before death; then the nearest visible raider was 7.8, 6.4, 4.7, 4.1 and 3.8 tiles away; the margin to raider weapon reach was +3.1, +1.7, 0.0, -0.6 and -0.9 tiles. Orders at 125.00 came when the worker was already at margin about -0.5.

### Why that worker died

- **Off / off.** Never ordered away. The raid switches are off, so nothing in the AI reacts to a hit on a worker field; the worker kept gathering for 3.0 s after the raiders appeared and 1.0 s after the first hit. The defender (an army Windrunner) arrived 3.1 s after the death.
- **On / off.** Left too late, and crossed the raiders. The evacuation rule fired at the first think after the hit (125.00; think interval 0.5 s), 0.35 s after the hit and 1.9 s after the raiders were first visible. The worker was already inside raider reach, and its way home (10.5, 7.5) passes the raiders' reach. It died 0.95 s after the order. The code explains the delay: raiders are only added to the raid list by a hit or a worker loss (`AiBrainRaids.cs`, "a visible enemy army unit ... never creates or moves a raid"), so a sighting alone closes no field and orders no one.
- **Off / on.** Never ordered away, as in off / off. Here the response rule also holds the army back: the first defender in range arrives at 148.9 s, 23.3 s after the death and 20.2 s later than in off / off.
- **On / on.** Same death as on / off (same order, same line, 125.95 s); defence is late as in off / on (147.45 s).

### Summary of all deaths by cause

Causes are decided from the trace by these rules, in order: no evacuation order since the wave began is "never ordered away"; ordered while already inside a visible raider's weapon reach is "left too late"; line to the destination passed through reach is "crossed the raiders"; everything else (a clear line when ordered, the worker died later) is "other". "Defender in range" counts the never-ordered deaths where a defender was already in weapon range of some raider at a drop-off.

| Variant | Deaths (both waves) | Never ordered away (of which defender in range) | Left too late | Crossed the raiders | Other | Worst wave |
|---|---:|---:|---:|---:|---:|---:|
| off / off | 13 | 6 (4) | 0 | 5 | 2 | 4 |
| on / off | 13 | 4 (0) | 2 | 4 | 3 | 6 |
| off / on | 13 | 9 (7) | 0 | 2 | 2 | 4 |
| on / on | 14 | 2 (2) | 7 | 1 | 4 | 7 |

Also from the waves: gathering recovered to 90% in 5 to 6 s after the first wave in off / off (130.85 to 136.00) and off / on (147.05 to 148.00); it never fell below 90% in on / off wave 0 (losses were slow, 125 to 195 s); in on / on it fell at 193.25 and recovered at 198.00. Idle worker-seconds in the first wave window: 10.2, 10.65, 0.2, 9.15 (off / off, on / off, off / on, on / on); in wave 2: 0.15, 0.1, 12.25, 33.2. Income in the 60 s before / during / after wave 1: 850 / 940 / 965 (off / off), 850 / 925 / 600 (on / off), 850 / 960 / 950 (off / on), 850 / 740 / 690 (on / on). Wave 2 has only 30 s after it before the scenario ends at 330 s, so its "after" figure is short (see `after_covered_s` in the trace).

### What the traces show, in plain language

1. **The raid is over before the CPU can react.** From first sight to the first death is 2.5 s. With a 0.5 s think interval and an order that only starts after a hit, the evacuation order lands when the worker is already in weapon reach. The worker was shot within 1 s of the order.
2. **The evacuation switch made the first deaths worse, not better, on this seed** because the first order sent the workers on a line through raider reach to the home field (10.5, 7.5), after they were already inside it. In on / on wave 2, all seven deaths in the 60 s window were workers ordered at 258.5 to 261.5 s: six were already inside reach and all seven had a line through reach.
3. **Later "other" deaths are mostly destination exposure.** In on / off wave 0, three workers died at 188 to 194 s near the second depot (about 35 to 38, 17 to 19), after orders to the fields at 30.5, 13.5 and 40.5, 18.5. The raiders were not visible at the time of the orders for two of them, so the line check cannot flag it.
4. **The response rule delays the defence.** First defender in range: 128.7 s with it off, 148.9 s with it on. It does build a tower (defence nearby: Yes) but not in time for these deaths.
5. **Wave 2 starts with raiders left from wave 1.** In off / off and off / on "first visible" and "defender arrival" for wave 2 read 240.0 s because raiders from the first wave are still around. Judge wave 2 by first hit and deaths. In on / off wave 2, the first hit was on a worker at the second depot at 240.75 s, and the raiders there were first visible at 258.85 s: the CPU had no sight of the second depot for 18 s while workers died.

## Which single change the evidence points to first (recommendation only)

**Start the local warning when a raider that can reach a worker field is visible near a drop-off, instead of waiting for a hit.** In all four variants the first death is 2.5 s after first sight, and the first on / off and on / on order only comes 1.9 s after first sight because sightings never create a raid. Everything else in plan step 2 comes second: a better destination does not help worker 36, which was already inside reach at order time. An order on sight would come about 1.9 s earlier; whether that is enough to get out of reach is a hypothesis the trace cannot answer, only a test can. Keep the old destination rule for that first experiment so the effect of timing is not confused with the effect of destination. Then test the destination as a separate change, with exposure to visible raiders and the far-depot fields included.

## What this does not show

- One seed, one scenario. The Water scenario was not run. No other seed was run, so "never ordered away" versus "crossed" counts are descriptive of seed 1234.
- Orders that move workers also include ordinary re-gather orders given while raiders are visible; for example the 124.00 s order for worker 43 appears in off / off, where no raid rule is on. Only the cause rules above separate them, so a "crossed" count can include non-evacuation moves.
- "Defender in range" only says some defender could hit some raider at a drop-off. It does not say the raider that killed the worker was in range.
- A worker's position and order come from the state after the step before its death; the unit is removed in the same step.
- November's raid rules (`rts/docs/reports/ai_pd/README.md`) were measured on Water and Skai self-play and parked by the developer. That report's two hypotheses fit what is seen here. H2 (a raid entry expires 10 s after its last hit, even with raiders present) and H1 (the stored raid position moves with each hit and reopens fields) both concern field closing after the first hit; this trace shows the earlier problem, that nothing happens until a hit. The report said "the traces do not print raid state, so no trace evidence"; this trace now does for one scenario. The report's own Skai-mirror result (worker losses 14.5 before, 11 after, limit 8) shows the same partial effect. The production-capacity half of that work is not touched by these four variants.
