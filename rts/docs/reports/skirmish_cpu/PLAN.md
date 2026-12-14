<!-- rts/docs/reports/skirmish_cpu/PLAN.md: proposed changes and acceptance tests for player-versus-CPU skirmishes. -->
# Skirmish CPU implementation plan

[Review and test results](README.md) · Based on `2915e2d` · Proposed for review

**Start with the menu and worker raids.** These are the two problems a player can encounter immediately, and each has a reproducible test. Keep unit stats, tower stats and Momentum unchanged through steps 1–5. That gives each change a clear comparison. The thresholds below are proposed playtest targets unless identified as existing checks.

| Order | Deliverable | Evidence needed to move on |
|---|---|---|
| 1 | Same Standard opponent for every faction | Controller receives the expected profile through every setup path |
| 2 | Workers escape and resume gathering | Losses fall without an income collapse |
| 3 | Local defense and production | Two bases receive separate responses and a scout cannot stall safe construction |
| 4 | Water brings flood to combat | A Tidecaller reaches a real fight and uses Wave effectively |
| 5 | Better fight selection and adaptation | Fewer losing commitments without passive play |
| 6 | Difficulty testing and faction tuning | Humans can distinguish difficulty levels and the matchup problem persists across opponents |

Make each numbered change independently reversible. For every behavior change, save the failing scenario first, run the candidate on the same seeds, then use untouched seeds for confirmation. Keep decisions deterministic, respect fog of war, break ties by stable IDs and issue normal commands. Keep new tuning in data. Run the affected tests, the existing response guard and replay checks. Investigate any unexpected change in an unaffected matchup before accepting new reference hashes.

### 1 • Make Standard a deliberate choice

- In SkirmishSetup.cs, replace alphabetical selection with a small public difficulty-to-profile mapping. Start with Standard → aggressive_s5. Use an explicit list of public choices so new experimental files stay hidden automatically. Leave the harness free to load all profiles.
- Preserve difficulty when the map or faction changes. If a profile is missing or incompatible, show the problem and prevent a silent fallback. Include both difficulty and resolved profile ID in the match log.
- Test all four factions on first load, after switching away and back, after a map reset, and when switching a slot from human to CPU. Verify the controller created by SimulationHost, not just the displayed label. Add a fake alphabetically earlier profile to prove sorting cannot change the result.

**Ship this independently.** The existing balance runs explicitly select a profile, so expect their outcomes to stay the same.

### 2 • Get workers out alive

**Additional experiment.** I ran the two missing combinations on the same Skai raid scenario as [section 2 of the review](README.md#2-a-player-can-pressure-the-economy-repeatedly). Each row uses aggressive_s5, seed 1234, with only the two listed switches varied.

| use_raid_workers | use_raid_response | Worst wave losses | Defense nearby at 330 s |
|---|---|---:|---|
| Off | Off | 4 | No |
| On | Off | 6 | No |
| Off | On | 4 | Yes |
| On | On | 7 | Yes |

All four failed the existing three-loss limit. The pattern makes evacuation the first thing I would investigate. One seed cannot tell us whether workers crossed danger, left too late or lost protection for another reason.

1. **Trace before changing behavior.** Extend the harness observer with the time and site of first visible danger, first hit, evacuation order, destination, defender arrival, worker death and return to gathering. Capture a short position trace around each death. Compare each worker’s route with enemy range using only what the CPU could see at that time.
2. **Test the failure path.** In [AiBrainRaids.cs](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiBrainRaids.cs#L277-L315), evacuation currently picks an open field or home. Create one test where the nearest open field lies across the raiders and another where home is threatened and no field is open. Keep the existing field-closure memory and visible-raider refresh. Those already exist in this revision.
3. **Choose a safer destination.** Compare a nearby protected position, reachable open fields and the current position. Prefer less exposure to visible enemy fire, then shorter travel. If all routes are dangerous, move behind nearby cover when that reduces exposure. Avoid sending an entire mining line across the threat. Give workers already under fire first use of the command budget.
4. **Test earlier action separately.** Let visible enemies able to hit a worker before defenders arrive trigger a local warning. Avoid evacuating an entire base on a distant sighting. When the danger clears, return workers gradually to open fields and check for repeated order changes.

Extend AiRaidDefenceTests.cs and the scripted response suite. Run the four switch combinations again on Skai and Water, then add equivalent Earth and Fire scenarios. **Proposed gate** — pass both existing raid checks on at least 6 of 8 fresh seeds per faction, with median common income in the minute after each wave at least 90% of the unchanged CPU on matched runs. Review deaths and income separately so mass idling cannot look like success.

### 3 • Defend each base and keep building

- **Two simultaneous attacks.** In AiBrain.cs and AiBrainFight.cs, group threats by nearest defended site and merge overlapping sites. Score urgency by exposed workers, immediate HQ danger and time to contact. Assign nearby defenders once, subtract their expected contribution, then allocate reserves. If outmatched, gather under reachable tower or rooted HQ coverage. Avoid sending the force to the average position between disconnected attacks.
- **One scout circling an expansion.** Change ExtraProducer so a threat blocks an unsafe construction site or a builder in danger. Let a safe home producer start if resources, reserves and existing production rules allow it. Preserve emergency spending for a genuine assault.
- **A second tower after losses.** Log the exact refusal reason. Only if the value cap repeatedly blocks an otherwise viable defense, test one exception per repeatedly raided, unprotected drop-off. Keep a minimum army budget and compare with spending the same money on mobile defenders.

**Proposed gate** — in a scripted two-site test with enough defenders, each site receives a distinct assignment within two decisions. In a scout-only test with eligible home construction, start the producer within two decisions of the no-scout control. In a real siege test, do not send the builder through the attack.

### 4 • Give Water a working combat plan

Reuse the existing code. The [older mechanics experiment](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/docs/reports/ai_m2/README.md) recorded Tidecallers in 211 of 216 Water player-games and Wave in 167. It also changed other systems. That establishes that the behavior can run, not that it wins.

1. Start with a Water-only test slot. Borrow the aggressive_s5_m target of one Tidecaller per 12 army supply, initially capped at one. Use the existing Tidepool queue and count pending units. Test production and trailing first. Measure the opportunity cost of 100 common, 25 rare and two supply.
2. Enable Wave separately. Keep the caster behind the armed line, use a visible enemy group as the target and avoid pushing a fleeing target out of friendly reach. Record ready opportunities, accepted casts, rejected commands and how long the army benefits from flood.
3. Add terrain-aware staging only after the caster works. Expose legally observable flood state through AiWorldView if needed. Prefer nearby flooded positions when they still protect the objective. Give up the preference when waiting would concede the base.
4. Keep the P-013 anti-air roster as a separate comparison. The current generic cast and support switches affect multiple factions. Isolate the experiment with separate seat profiles, then scope successful behavior to Water before merging.

**Proposed gate** — a controlled encounter must train and escort the caster, cast on a valid group, avoid casting at an empty lane and resume production if rare is unavailable. In full games, compare damage from flood, army value surviving ten seconds after contact and wins against each faction. Reject a change that merely raises cast counts while army survival falls.

### 5 • Improve decisions before adding more micro

- **Fight selection.** In AiBrainFight.cs, log the original estimate beside a second estimate that counts nearby fighters and reinforcements able to arrive within the next few seconds. Compare both with the following ten seconds of army-value trades. Record tower range, visible terrain, movement bonuses and retreat orders. Start with observation only. Change one input at a time and keep the old decision when evidence is sparse.
- **Bait and retreat.** Test a player retreating toward two towers, a player feigning retreat on open ground and a split army with slow reinforcements. Require a meaningful change in local advantage before reversing orders. Count repeated attack/retreat switches and missed opportunities as well as casualties.
- **Composition feints.** In AiIntel.cs and AiCounter.cs, test a visible air opening followed by a ground switch alongside a sustained air attack and an opponent that merely disappears into fog. Track time to the first useful counter and resources spent on obsolete counters. Reduce stale evidence only when new scouting justifies it. Retain enough anti-air for a return attack.
- **Fortified choke.** Test a sealed entrance with a second reachable route. Log repeated unreachable goals, then compare rerouting and a targeted breach using the existing wall-breach code. Do not enable the entire experimental wall package as part of this fix.

**Proposed gate** — on held-out scenarios, lower the value lost in baited fights while maintaining successful attacks on exposed targets. Reject passive candidates that improve survival by never attacking. Keep the existing anti-air and Windrunner response tests as regression checks.

### 6 • Separate difficulty from faction strength

**Difficulty.** Start every level with functioning faction mechanics, scouting and base defense. For Easy, test slower reactions and fewer simultaneous tactical orders. Standard uses the corrected baseline. For Hard, test better coordination of a main force and a harassment group. Keep the economy rules and vision identical across levels.

**Human playtest.** Have players of different experience levels play the same matchup twice, swapping spawn positions. On the second game ask them to repeat the tactic that worked best. Record the opening, first decisive event, result, perceived fairness and whether the exploit worked again. Hide difficulty labels during comparison. If players cannot distinguish adjacent settings, adjust one behavior and repeat.

**Balance.** For each of the six cross-faction matchups, compare a fixed build and unit mix with adaptive play on both sides. Include mirrors, alternate seats, use the dry prototype and a verified water-rich test layout, and report each map separately. Start with eight paired games per comparison for screening. Confirm shortlisted changes with 72 games per affected matchup on unused seeds. Report uncertainty and games that flipped in each direction. Reuse the project’s existing proposal checks and flag conflicting goals explicitly.

| What persists across tests | Next change I would make |
|---|---|
| A faction loses only with the adaptive CPU | Inspect which purchases or engagement decisions changed |
| Water struggles mainly on dry terrain | Revisit map coverage, flood access and dry-ground design together |
| Skai dominates fixed and adaptive play across maps and humans reproduce it | Test one Windrunner or Momentum change at a time |
| Humans repeatedly win with one trick despite even CPU mirror games | Add the tactic to the response suite before further numerical tuning |

**First handoff to Claude Code.** Implement step 1 and the observation-only part of step 2 in separate commits. Return the menu test matrix and a timeline of the first worker death for each of the four Skai variants. Use those timelines to choose the first behavior change. Keep the remaining steps as separate experiments.

## Coordinator review (14 Dec 2026)

Reviewed against the code at `94231cb` before building. The plan's order and its "observe first, one change at a time" rule stand. Changes and cautions, by step:

| Step | Change to the plan | Why |
|---|---|---|
| 1 | The mapping is a profile key, `skirmish_difficulty` (only `aggressive_s5` carries `"standard"`), resolved by `AiDifficulty.ProfileFor` in `rts/src/Ai`; the menu calls it. No list in `SkirmishSetup.cs`. | Tuning lives in data (architecture rule 3), and the rule is then tested headlessly in NUnit, which a cloud session can run; Unity cannot be run there. Profiles are not part of the content digest, so no state hash moves. |
| 1 | An unsupported faction returns null: the menu already shows "(no profile for this faction)" and disables Start. The profile button still cycles every profile by ID; it is the developer control until a second public level exists. | Smallest change that removes the silent fallback. Hiding the button's test profiles and writing the difficulty to the match log are left to the PC session, which can run Unity. |
| 2 | Read `reports/ai_pd` first. `use_raid_workers` and `use_raid_response` were measured in November and parked by the developer on 23 Nov ("stop here and return to the raid rules later"). Step 2 is that return, so it starts from those findings. | Avoids re-deriving a known result. |
| 2, 6 | "Fresh seeds" means fresh derived game seeds, checked with `SeedDerivation.GameSeed`. Base seeds that differ only in low bits replay the same games (20261205 and 20261207 gave the same 72). The spent list is in `reports/p012_remeasure`. | This has already produced one false "fresh" result in this project. |
| 2 to 5 | The gates are the plan's own proposals. A 6-of-8 gate cannot tell a 50% pass rate from a 90% one, so each gate is read together with the paired comparison against the unchanged CPU on the same seeds, and confirmed once on fresh seeds. No threshold is changed after results are seen. | Standing project rule: no tuning toward a bar. |
| 3 to 5 | Each behaviour change is AI code plus profile switches, default off in a candidate profile, promoted to `aggressive_s5` only after its gate. Any change that needs a tuning file (not a profile) is batched, because every tuning edit moves every pinned state hash once and costs a full suite run (about 1.5 hours). | Keeps `main` playable and the hash check stable for the PC session. |
| 4 | P-013 option A (the anti-air Water plan: 21 of 72 against Fire, control 6) is a data-only change awaiting the developer; it is the plan's "separate arm" and can ship independently of the Tidecaller work. The Tidecaller needs `support_units` on for Water only; today that switch is profile-wide. | P-013 found the Tidecaller is never trained for exactly this reason. |
| 4, 6 | A water-rich map is a developer decision: the standing rule is that AI evaluation runs on `prototype_1v1` only. Until that changes, water-rich results are reported as information, not as a gate. | Standing decision of the developer. |
| 6 | The Windrunner range probe (8 games per cell) is too small to act on, as the review says. Skai stays last; Momentum stays as shipped (developer, 10 Dec). | Agreed with the plan; recorded so a later session does not reopen it. |

Not in the plan and still open: Fire against Water (66 of 72 after P-012), which step 4 may or may not move, and the Unity work for Earth and Fire abilities (`HANDOFF_UNITY.md`), which gates any human playtest of those two factions.
