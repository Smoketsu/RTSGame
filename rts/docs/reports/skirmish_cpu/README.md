<!-- rts/docs/reports/skirmish_cpu/README.md: skirmish CPU findings, test results and reproduction steps. -->
# RTSGame • Skirmish CPU review

[Smoketsu/RTSGame at 2915e2d](https://github.com/Smoketsu/RTSGame/tree/2915e2d2fd061dbb407f61c441e2a4b44d8b55ad) · December 13, 2026

**Verdict.** Use the current CPU for first playtests with an explicitly chosen profile. The default skirmish experience needs fixes before it can provide a consistent challenge across factions. The strongest evidence concerns profile selection, raid survival and how much of each faction the CPU actually plays. Human difficulty remains unmeasured.

[Six-stage implementation plan](PLAN.md)

## 1. Fix the skirmish menu first

**Confirmed in the loader and selection logic.** The Unity setup sorts every valid profile by ID and picks the first compatible one at setup, after a map reset and after a faction change. I loaded the current data through DataLoader and AiProfile.FromDataSet in .NET 8 and reproduced that ordering. I did not run Unity.

| CPU faction | Compatible profiles | First selection |
|---|---:|---|
| Earth | 7 | aggressive_s5 |
| Fire | 7 | aggressive_s5 |
| Skai | 29 | abl_s2_blind |
| Water | 28 | abl_s2_blind |

The blind profile still scouts. It gives the enemy counter-mix zero weight and disables reactive static defense, tech on demand, research, predictive attacks and unit control. The file labels itself a test profile. Human players who change faction can unknowingly change the competence of their opponent. The balance harness explicitly selecting aggressive_s5 avoids this bug.

**Change.** Give each public difficulty a stable profile ID. Use aggressive_s5 as the interim standard for all four. Keep the selected difficulty when changing faction, show a clear fallback if unsupported, and put experimental profiles behind a developer control. Test new games, faction changes, map changes and the ID actually passed to the controller.

[SkirmishSetup.cs, lines 175–228](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Game/Assets/Scripts/Hud/SkirmishSetup.cs#L175-L228) · [Faction changes](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Game/Assets/Scripts/Hud/SkirmishSetup.cs#L385-L405) · [Blind profile](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/data/ai/abl_s2_blind.json)

## 2. A player can pressure the economy repeatedly

**Reproduced in the current scripted raid test.** Two waves arrive at 120 and 240 seconds. Passing requires no more than three workers lost in either 60-second window and a defense near the tested drop-off by 330 seconds. These are scripted attacks on prototype_1v1, seed 1234. They measure a response, not who won the game.

| Faction and profile | Worst wave losses | Defense nearby | Result |
|---|---:|---|---|
| Skai, menu default | 5 | No | Fail |
| Skai, aggressive_s5 | 4 | No | Fail |
| Water, menu default | 8 | No | Fail |
| Water, aggressive_s5 | 3 | Yes | Pass |
| Skai, aggressive_s5 with both raid switches enabled | 7 | Yes | Fail |

The scratch variant enabled only use_raid_workers and use_raid_response. It built the defense but lost more workers on this seed. The [implementation plan](PLAN.md) reports the follow-up tests of each switch separately. Record first hit, first evacuation, destination, defender arrival, idle worker time and income recovery. A tower completed after the losses can still pass the building check.

**Code risks to test separately**

- A single visible enemy army unit within 12 tiles of any friendly structure can block ExtraProducer while it remains a threat. Existing producers still train and the build order still runs. Test a cheap scout orbiting an outlying structure while the CPU has excess cash and busy production. Compare new producer starts and bank growth to a matched game without the scout.
- With dedicated raid response off, measured defense averages all visible threats across the base network. Equal raids near separate depots can send the defenders toward empty space between them. Split threats by defended site, assign the nearest adequate force, then measure arrival and losses at each site.
- The reactive tower rule uses a global cap of 15% of the completed army’s value. With one 100-value tower, a second 100-value tower needs roughly 1,334 army value. Losses can prevent a desperately needed defensive purchase. This cap applies to the raid branch, not the opening build order. Log the reason for each skipped tower before changing the cap.

[Threat scan](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiBrain.cs#L4244-L4266) · [ExtraProducer](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiBrain.cs#L3906-L3947) · [Defense target](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiBrainFight.cs#L775-L837) · [Tower cap](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiBrain.cs#L2827-L2916)

## 3. Make the CPU play the faction before judging the faction

Water has the clearest gap. In aggressive_s5 both support production and the generic cast path are disabled. P-013 recorded no Tidecallers or waves. The benchmark map has no natural water. Before 450 seconds Water dealt only about 1% of its damage from flood against Earth and 6% against Fire in the report’s observed sample. Fire and Earth have separate ability paths, including Burnout and Raise Ground. A blanket claim that all abilities are disabled would be wrong.

Test Water with an explicit Tidecaller production target, working wave casts and a rule to fight on or retreat toward usable flood. Compare wave opportunities, successful casts, damage from flood, army value surviving contact and wins. Repeat on dry and water-rich terrain. Compare against the P-013 anti-air plan as a separate arm. Keep opponents adaptive.

[Water evidence](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/docs/reports/water_strength/README.md) · [Army control](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiBrain.cs#L4168-L4205) · [Faction abilities](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiBrainAbilities.cs#L20-L45)

## 4. The AI evaluates purchases and engagements differently

Earth, Fire and Water apply a 0.4 kite factor when scoring unit purchases. The main profile omits fight_kite_factor, so attack and retreat use the default 1.0. The formula also omits live Momentum and flooding. A player can try drawing the CPU off favorable terrain and kiting it back toward reinforcements. The code establishes the mismatch. Its effect on wins is unresolved. An earlier combined change to fight evaluation and defensive holding failed to improve Water’s head-to-head results.

Instrument first contact. Record predicted advantage, units within engagement range on each side, distance to reinforcements, flood coverage and army value lost over the next ten seconds. Compare estimates against outcomes before rewriting the predictor. Include cases where part of the attack group is still walking to the fight.

[AiCounter](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiCounter.cs#L272-L308) · [Fight settings](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiBrainFight.cs#L103-L113) · [Retreat](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiBrainFight.cs#L234-L249) · [Earlier experiment](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/docs/reports/ai_midgame/README.md)

## 5. What the existing tests establish

I counted the [archived eight-seed responses](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/docs/reports/ai_midgame/respseeds_aggressive_s5.jsonl). These predate the current balance changes. They are useful for selecting regression tests. Each entry counts scenarios that met all checks.

| Scenario | Skai | Water |
|---|---:|---:|
| Roc rush | 8/8 | 8/8 |
| Mass Windrunner | 8/8 | 8/8 |
| Armored army response | 0/8 | 0/8 |
| Worker raid | 0/8 | 2/8 |
| Fortified opponent | 3/8 | 8/8 |

The armor check includes changing production share. A failed check does not establish a loss. The current ten scenarios cover only Skai and Water as the CPU. Add Earth and Fire, two separate raids, a fake air opening followed by a ground switch, a sealed choke, and a player who retreats toward towers. Check the outcomes directly as well as any change relative to the previous build.

The AI already has a sound foundation for fair play. It gets visible enemy units through team vision, remembers sightings, uses scheduled commands, varies openings and can kite. The main profile thinks twice per second with up to 40 commands per decision. That ceiling alone says little about actual difficulty. Measure command bursts and reaction time in human games.

[World view](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/AiWorldView.cs#L664-L690) · [Controller](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/src/Ai/SkirmishAiController.cs#L90-L145) · [Response tests](https://github.com/Smoketsu/RTSGame/blob/2915e2d/rts/data/scripts/ai_eval/ai_eval.json#L65-L77)

## 6. Why another blanket Skai change is risky

I changed only skai.windrunner weapon.range_tiles from 4 to 2 in a scratch data copy. At two tiles the Windrunner no longer meets the two-tile kite gap against a one-tile enemy. The change also affects shooting reach and how the counter-mix values units. It cannot isolate kiting alone.

| Opponent | Opponent wins at range 4 | Opponent wins at range 2 | Median opponent army supply at 300 s, before → after |
|---|---:|---:|---:|
| Earth | 0/8 | 0/8 | 16 → 22 |
| Fire | 1/8 | 5/8 | 21 → 23 |
| Water | 0/8 | 2/8 | 26.5 → 27 |

All 24 modified games used the first eight games per matchup from base seed 7701042219 with aggressive_s5 on both sides. I matched seeds, seats and openings against the [committed controls](https://github.com/Smoketsu/RTSGame/tree/2915e2d/rts/docs/reports/remeasure_p009_p011). I also checked 21 unchanged replays against those controls, including at least one per matchup. All 21 matched winners, end ticks, play signatures and both players’ summaries. These small reused samples are diagnostic. They do not justify shipping a range change. Earth trained an average of 31.4 Bruisers per modified game versus 15.8 before. The AI’s composition changed along with the unit stat, and game duration also affects training totals.

## Reproduction


From the repository root with .NET 8, run the following. Repeat the response command with abl_s2_blind and with response_worker_raid_water.json. For the range variant, point --data at an independent copy with only the stated range edit and use a separate output folder.

```bash
dotnet build rts/tools/BalanceHarness -c Release -m:1
dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- \
  --data rts/data --response --profile aggressive_s5 --only response_worker_raid_skai.json
dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- \
  --data rts/data --balance --profile aggressive_s5 --maps prototype_1v1 \
  --matchups earth_vs_skai,skai_vs_water,fire_vs_skai --games 8 --seed 7701042219 \
  --jobs 8 --out /tmp/rts-review-control
```

For the raid comparison, use independent copies of aggressive_s5.json inside separate data folders. Change only use_raid_workers and use_raid_response according to the four rows in step 2. Keep the scenario seed unchanged.

The review used the .NET Release harness and individual game records. It did not include a Unity session, human match, full NUnit suite or release certification. No game changes were pushed.
