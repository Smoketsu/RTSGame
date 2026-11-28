// rts/tests/Sim.Tests/Ai/AiWaterFixesTests.cs
// Acceptance tests WF1 to WF15 of package WF-1 (rts/docs/specs/ai_water_fixes.md section 3.3): the optional profile keys production_commit_seconds (rule HC), research_first (rule RF) and
// attack_min_seen_supply (rule SG), the candidate profile aggressive_s5_w, and the three rules in AiBrain.Produce, AiBrain.ResearchForMix and AiBrainFight.PredictedAttack.
// Part of Rts.Sim.Tests. Each case builds a real greybox_1v1 simulation and runs AiBrain.Decide on its view with a hand-made profile (the shipped text with the counter mix, tech on demand,
// static defence and scouting off, so the plan's composition is the mix). No test pins a game hash.
// Deviation from the spec table, test 4 to 9: unit A is the Shellback (175 common, no rare, Shell Forge) instead of a 300 common unit, B is the Grasper (100 common, Tidepool); the banks
// are scaled to those costs (think 1: 150 against 175; think 2: 160, which pays B but not A; test 6: 450).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Rts.Ai;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Teams;
using Rts.Sim.Tests.Data;
using Rts.Tools.BalanceHarness;

namespace Rts.Sim.Tests.Ai
{
    /// <summary>Tests of rules HC, RF and SG (ai_water_fixes.md WF-1).</summary>
    [TestFixture]
    public class AiWaterFixesTests
    {
        /// <summary>Player slot 0 (the AI under test).</summary>
        private static readonly PlayerId P0 = new PlayerId(0);

        /// <summary>Player slot 1 (the enemy).</summary>
        private static readonly PlayerId P1 = new PlayerId(1);

        /// <summary>The candidate profile ID. Unit: text. Range: a shipped profile.</summary>
        private const string Candidate = "aggressive_s5_w";

        /// <summary>The shipped data, loaded once.</summary>
        private static DataSet? _data;

        /// <summary>The shipped data set.</summary>
        private static DataSet Data => _data ??= TestData.LoadAll();

        /// <summary>Next script sequence number for spawns and orders. Unit: counter. Range: 0 upward.</summary>
        private uint _sequence;

        /// <summary>Text of a shipped profile file with line endings normalised.</summary>
        /// <param name="id">Profile ID (file name without extension). Unit: text. Range: a shipped profile.</param>
        private static string Text(string id)
        {
            return File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", id + ".json")).Replace("\r\n", "\n");
        }

        /// <summary>Parses profile text; every pair of old and new text is applied first (each old text must occur).</summary>
        /// <param name="id">Profile file to start from. Unit: text. Range: a shipped profile.</param>
        /// <param name="oldNewPairs">Old text, new text, old text, new text and so on.</param>
        private static AiProfile Edited(string id, params string[] oldNewPairs)
        {
            // The file text being edited.
            string text = Text(id);
            // Index of the old text of the pair being applied. Range: even numbers from 0.
            for (int i = 0; i < oldNewPairs.Length; i += 2)
            {
                Assert.That(text, Does.Contain(oldNewPairs[i]));
                text = text.Replace(oldNewPairs[i], oldNewPairs[i + 1]);
            }
            return AiProfile.Parse(text, "ai/" + id + ".json", Data.Content);
        }

        /// <summary>A hand-made profile: the file with the counter mix, tech on demand, static defence and scouting off, three workers at most and no composition jitter, then the given pairs.</summary>
        /// <param name="id">Profile file to start from. Unit: text. Range: a shipped profile.</param>
        /// <param name="oldNewPairs">Old text, new text, old text, new text and so on.</param>
        private static AiProfile Hand(string id, params string[] oldNewPairs)
        {
            // The pairs: the switches, then the caller's.
            List<string> pairs = new List<string>
            {
                "\"use_counter_mix\": true", "\"use_counter_mix\": false", "\"use_rare_priority\": true", "\"use_rare_priority\": false",
                "\"use_predictor_mix\": true", "\"use_predictor_mix\": false", "\"use_tech_on_demand\": true", "\"use_tech_on_demand\": false",
                "\"use_static_defence\": true", "\"use_static_defence\": false", "\"use_scouting\": true", "\"use_scouting\": false",
                "\"max_workers\": 48", "\"max_workers\": 3", "\"early_expansion_seconds\": 0,", "\"early_expansion_seconds\": 1800,", "\"composition_jitter_fraction\": 0.25", "\"composition_jitter_fraction\": 0",
            };
            pairs.AddRange(oldNewPairs);
            return Edited(id, pairs.ToArray());
        }

        /// <summary>The faction's plan with an empty build order and the given composition.</summary>
        /// <param name="profile">The profile. Unit: none (object).</param>
        /// <param name="composition">Unit ID and weight pairs. Range: weights 0 to 100 here (the test uses 0 to 1000; the plan does not check).</param>
        private static AiFactionPlan Plan(AiProfile profile, params (string Unit, int Weight)[] composition)
        {
            // The composition as a sorted dictionary.
            SortedDictionary<string, int> weights = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach ((string unit, int weight) in composition)
            {
                weights[unit] = weight;
            }
            return profile.RequireFaction("water").WithOrders(new List<AiBuildStep>(), weights);
        }

        /// <summary>Spawns a unit with a script command, steps once and returns its ID.</summary>
        /// <param name="sim">The running match. Unit: none (object).</param>
        /// <param name="definition">Unit definition ID. Unit: text. Range: a unit of the data set.</param>
        /// <param name="owner">The owning player slot. Unit: player. Range: P0 or P1.</param>
        /// <param name="x">Tile x of the spawn. Unit: tiles (decimal text). Range: inside the map.</param>
        /// <param name="y">Tile y of the spawn. Unit: tiles (decimal text). Range: inside the map.</param>
        private EntityId Spawn(Simulation sim, string definition, PlayerId owner, string x, string y)
        {
            sim.Submit(new SpawnUnitCommand(sim.Clock.Tick, PlayerId.None, _sequence++, definition, owner, new FixVec2(Fix64.Parse(x), Fix64.Parse(y))));
            sim.Step();
            // One event of the step. Unit: none.
            foreach (SimEvent evt in sim.Events.Current)
            {
                if (evt is UnitSpawnedEvent spawned)
                {
                    return spawned.Unit;
                }
            }
            throw new AssertionException("spawn of " + definition + " failed");
        }

        /// <summary>
        /// A started greybox_1v1 match: P0 of <paramref name="faction"/> with its HQ at (8, 8), three workers (gathering field 1 when <paramref name="income"/>), a Tidepool and a Shell Forge (the Shell Forge
        /// training a Shellback when <paramref name="forgeBusy"/>), <paramref name="graspers"/> Graspers, the map explored, stepped to <paramref name="tick"/> and the stock set to <paramref name="common"/> common and
        /// <paramref name="rare"/> rare.
        /// </summary>
        /// <param name="tick">Tick the match is stepped to. Unit: ticks. Range: 100 upward.</param>
        /// <param name="common">Stock of common. Unit: common resource units. Range: 0 upward.</param>
        /// <param name="income">True when the workers gather. Unit: boolean.</param>
        /// <param name="graspers">Graspers P0 owns. Unit: units. Range: 0 to 8.</param>
        /// <param name="forgeBusy">True when the Shell Forge has a Shellback queued. Unit: boolean.</param>
        /// <param name="rare">Stock of rare. Unit: rare resource units. Range: 0 upward.</param>
        /// <param name="workshop">True when a Reef Workshop stands complete. Unit: boolean.</param>
        private Simulation Scene(int tick, int common, bool income = true, int graspers = 0, bool forgeBusy = false, int rare = 0, bool workshop = false)
        {
            // The two players.
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(P0, new TeamId(0), "water", "A"),
                new PlayerSetup(P1, new TeamId(1), "skai", "B"),
            };
            // The match of this case. Unit: none (object).
            Simulation sim = new Simulation(new SimulationConfig(Data.CreateMatchSettings(1234), Data.Content, players,
                BuiltInMechanics.CreateRegistry(), Data.Tuning, Data.RequireMap("greybox_1v1")));
            sim.Start();
            ExploreKit.ExploreAll(sim);
            Spawn(sim, "water.grand_shell", P0, "8", "8");
            // Worker number. Range: 0 to 2.
            for (int i = 0; i < 3; i++)
            {
                EntityId id = Spawn(sim, "water.tender", P0, (10 + i).ToString(), "12");
                if (income)
                {
                    sim.Submit(new GatherCommand(sim.Clock.Tick, P0, _sequence++, id, 1));
                }
            }
            Spawn(sim, "water.tidepool", P0, "13.5", "10.5");
            // The Shell Forge, whose queue is filled below when forgeBusy.
            EntityId forge = Spawn(sim, "water.shell_forge", P0, "16.5", "10.5");
            if (workshop)
            {
                Spawn(sim, "water.reef_workshop", P0, "19.5", "10.5");
            }
            // Grasper number. Range: 0 to graspers - 1.
            for (int i = 0; i < graspers; i++)
            {
                Spawn(sim, "water.grasper", P0, (10 + i).ToString(), "15");
            }
            while (sim.Clock.Tick < tick - 1)
            {
                sim.Step();
            }
            Assert.That(sim.Players.TryGet(P0, out Player? player), Is.True);
            player!.SetStock(5000, 500);
            if (forgeBusy)
            {
                sim.Submit(new TrainUnitCommand(sim.Clock.Tick, P0, _sequence++, forge, "water.shellback"));
            }
            sim.Step();
            player.SetStock(common, rare);
            return sim;
        }

        /// <summary>Decides for P0 on a fresh view with a fresh generator.</summary>
        /// <param name="sim">The running match. Unit: none (object).</param>
        /// <param name="profile">The AI profile. Unit: none (object).</param>
        /// <param name="plan">The faction plan the think uses. Unit: none (object).</param>
        /// <param name="memory">The AI memory, changed by the think. Unit: none (object).</param>
        private static List<AiIntent> Decide(Simulation sim, AiProfile profile, AiFactionPlan plan, AiMemory memory)
        {
            if (memory.AttackThreshold < 0)
            {
                memory.AttackThreshold = 8;
            }
            return AiBrain.Decide(AiWorldView.Build(sim, P0, memory.KnownFieldRemaining), profile, plan, memory, new DeterministicRandom(1));
        }

        /// <summary>The Train intents of one definition.</summary>
        /// <param name="intents">The think's intents. Unit: intents.</param>
        /// <param name="definition">Unit definition ID. Unit: text. Range: a unit of the data set.</param>
        private static int Trains(List<AiIntent> intents, string definition)
        {
            return intents.FindAll(i => i.Kind == AiIntentKind.Train && i.DefinitionId == definition).Count;
        }

        /// <summary>The intents as text (kind, unit, definition, tile, point), for equality checks.</summary>
        /// <param name="intents">The think's intents. Unit: intents.</param>
        private static string Key(List<AiIntent> intents)
        {
            return string.Join(";", intents.ConvertAll(i => i.Kind + ":" + i.Unit.Value + ":" + i.DefinitionId + ":" + i.TileX + "," + i.TileY + ":" + i.Point.X + "," + i.Point.Y));
        }

        /// <summary>The Plan for the rule HC cases: Shellback (A) and Grasper (B) with the given weights.</summary>
        /// <param name="profile">The profile whose Water plan is copied. Unit: none (object).</param>
        /// <param name="a">Weight of A. Unit: weight. Range: 0 to 1000.</param>
        /// <param name="b">Weight of B. Unit: weight. Range: 0 to 1000.</param>
        private static AiFactionPlan Mix(AiProfile profile, int a, int b)
        {
            return Plan(profile, ("water.shellback", a), ("water.grasper", b));
        }

        /// <summary>Shorthand for unit A of the HC cases. Unit: unit ID.</summary>
        private const string A = "water.shellback";

        /// <summary>Shorthand for unit B of the HC cases. Unit: unit ID.</summary>
        private const string B = "water.grasper";

        /// <summary>The candidate text as a hand-made profile (rule HC at 20 s; SG and RF kept).</summary>
        private static AiProfile HcOn => Hand(Candidate);

        /// <summary>The same hand-made profile with the key absent.</summary>
        private static AiProfile HcOff => Hand("aggressive_s5");

        /// <summary>Think 1 of the HC cases at tick 600: A is the head (deficit 1500 against -500), the bank 150 cannot pay its 175. Returns the intents; the commitment is left in <paramref name="memory"/>.</summary>
        /// <param name="profile">The profile with rule HC on. Unit: none (object).</param>
        /// <param name="memory">The AI memory, changed by the think. Unit: none (object).</param>
        private List<AiIntent> HcThink1(AiProfile profile, AiMemory memory)
        {
            // The match of this case. Unit: none (object).
            Simulation sim = Scene(600, 150, graspers: 2);
            return Decide(sim, profile, Mix(profile, 500, 500), memory);
        }

        // ------------------------------------------------------------------ Loader tests

        /// <summary>WF1: every shipped profile but the candidate has the three keys off.</summary>
        [Test]
        public void WF1_OldProfilesAreOff()
        {
            // One profile file path. Range: a *.json file in rts/data/ai.
            foreach (string path in Directory.GetFiles(Path.Combine(TestData.FindDataDirectory(), "ai"), "*.json"))
            {
                // Profile ID, the file name without extension. Unit: text.
                string id = Path.GetFileNameWithoutExtension(path);
                if (id == Candidate)
                {
                    continue;
                }
                AiProfile profile = AiProfile.FromDataSet(Data, id);
                Assert.That(profile.ProductionCommitSeconds, Is.EqualTo(Fix64.Zero), id);
                Assert.That(profile.AttackMinSeenSupply, Is.EqualTo(0), id);
                // One faction plan of the profile. Range: every plan.
                foreach (AiFactionPlan plan in profile.Factions.Values)
                {
                    // One opening of the plan. Range: every opening.
                    foreach (AiOpening opening in plan.Openings)
                    {
                        Assert.That(opening.ResearchFirst, Is.Empty, id + " " + opening.Id);
                    }
                }
            }
        }

        /// <summary>WF2: the candidate differs from aggressive_s5 only in its id, header lines and the three keys (checked on the file text), and parses with the specified values.</summary>
        [Test]
        public void WF2_CandidateDiffersOnlyInTheKeys()
        {
            // The candidate's lines without the added keys and their comment lines.
            List<string> kept = new List<string>();
            foreach (string line in Text(Candidate).Split('\n'))
            {
                if (!line.Contains("\"$doc\"") && !line.StartsWith("// rts/") && (line.Contains("production_commit_seconds") || line.Contains("attack_min_seen_supply") || line.Contains("research_first") || line.Contains("// Rule HC:")
                    || line.Contains("// Rule SG:") || line.Contains("// Rule RF:")))
                {
                    continue;
                }
                kept.Add(line);
            }
            // The baseline's lines.
            List<string> baseline = new List<string>(Text("aggressive_s5").Split('\n'));
            Assert.That(kept.Count, Is.EqualTo(baseline.Count));
            // Line number. Range: 0 to the line count - 1.
            for (int i = 0; i < baseline.Count; i++)
            {
                if (i == 0 || baseline[i].Contains("\"$doc\"") || baseline[i].Contains("\"id\": \"aggressive_s5\""))
                {
                    continue;
                }
                // The line before the removed research_first line carries a trailing comma the baseline lacks.
                Assert.That(kept[i].TrimEnd(','), Is.EqualTo(baseline[i].TrimEnd(',')), "line " + (i + 1));
            }
            // The shipped candidate. Unit: none (object).
            AiProfile candidate = AiProfile.FromDataSet(Data, Candidate);
            Assert.That(candidate.ProductionCommitSeconds, Is.EqualTo(Fix64.FromInt(20)));
            Assert.That(candidate.AttackMinSeenSupply, Is.EqualTo(8));
            // Openings holding research_first, as "faction/opening: units".
            List<string> named = new List<string>();
            foreach (KeyValuePair<string, AiFactionPlan> plan in candidate.Factions)
            {
                foreach (AiOpening opening in plan.Value.Openings)
                {
                    if (opening.ResearchFirst.Count > 0)
                    {
                        named.Add(plan.Key + "/" + opening.Id + ": " + string.Join(",", opening.ResearchFirst));
                    }
                }
            }
            Assert.That(named, Is.EqualTo(new List<string> { "water/water_leviathan_tech: water.leviathan" }));
        }

        /// <summary>The composition text of the water_leviathan_tech opening, for the loader cases.</summary>
        private const string LeviathanComposition = "\"water.ink_lobber\": 20, \"water.shellback\": 20, \"water.leviathan\": 10, \"water.spoutling\": 10, \"water.reef_runner\": 30";

        /// <summary>WF3: every bad value fails to load and the message names the key.</summary>
        [Test]
        public void WF3_LoaderErrors()
        {
            // One case: the old and new text pairs and the key the message must name.
            (string[] Pairs, string Key)[] cases =
            {
                (new[] { "\"production_commit_seconds\": 20", "\"production_commit_seconds\": -1" }, "production_commit_seconds"),
                (new[] { "\"production_commit_seconds\": 20", "\"production_commit_seconds\": 121" }, "production_commit_seconds"),
                (new[] { "\"attack_min_seen_supply\": 8", "\"attack_min_seen_supply\": -1" }, "attack_min_seen_supply"),
                (new[] { "\"attack_min_seen_supply\": 8", "\"attack_min_seen_supply\": 201" }, "attack_min_seen_supply"),
                (new[] { "\"use_predictor_attack\": true", "\"use_predictor_attack\": false" }, "attack_min_seen_supply"),
                (new[] { "[\"water.leviathan\"]", "[\"water.tidecaller\"]" }, "research_first"),
                (new[] { LeviathanComposition, "\"water.ink_lobber\": 20, \"water.shellback\": 20, \"water.leviathan\": 0, \"water.spoutling\": 10, \"water.reef_runner\": 30" }, "research_first"),
                (new[] { LeviathanComposition, LeviathanComposition + ", \"water.grasper\": 10", "[\"water.leviathan\"]", "[\"water.grasper\"]" }, "research_first"),
                (new[] { "[\"water.leviathan\"]", "[\"water.leviathan\", \"water.leviathan\"]" }, "research_first"),
                (new[] { "[\"water.leviathan\"]", "[\"a1\",\"a2\",\"a3\",\"a4\",\"a5\",\"a6\",\"a7\",\"a8\",\"a9\"]" }, "research_first"),
            };
            // Index of the case. Range: 0 to cases.Length - 1.
            for (int i = 0; i < cases.Length; i++)
            {
                // The loader's error for this case.
                Exception? error = null;
                try
                {
                    Edited(Candidate, cases[i].Pairs);
                }
                catch (DataValidationException e)
                {
                    error = e;
                }
                Assert.That(error, Is.Not.Null, "case " + i);
                Assert.That(error!.Message, Does.Contain(cases[i].Key), "case " + i + ": " + error.Message);
            }
        }

        // ------------------------------------------------------------------ Rule HC

        /// <summary>WF4: the head is held while money is saved: think 1 sets the commitment; think 2 (B the deficit head and payable) trains nothing; with the key absent B is trained.</summary>
        [Test]
        public void WF4_HcHoldsTheHead()
        {
            // The AI memory carried across the thinks of this case. Unit: none (object).
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            // Intents of this think. Unit: intents.
            List<AiIntent> first = HcThink1(HcOn, memory);
            Assert.That(Trains(first, A) + Trains(first, B), Is.EqualTo(0), Key(first));
            Assert.That(memory.CommitUnitId, Is.EqualTo(A));
            Assert.That(memory.CommitUntilTick, Is.EqualTo(600 + 400), "tick of setting plus 20 seconds at 20 ticks per second");
            // Tick the think ran at. Unit: ticks.
            int thinkTick = 600;
            // Think 2: weights {A: 200, B: 800}, no Graspers, 160 common.
            AiProfile on = HcOn;
            // Intents of this think. Unit: intents.
            List<AiIntent> second = Decide(Scene(thinkTick + 100, 160), on, Mix(on, 200, 800), memory);
            Assert.That(Trains(second, B), Is.EqualTo(0), Key(second));
            Assert.That(memory.CommitUnitId, Is.EqualTo(A));
            // The held money: no army unit at all is bought (the 160 common would pay B's 100), so A's 175 stays reserved.
            Assert.That(second.FindAll(i => i.Kind == AiIntentKind.Train && i.DefinitionId != "water.tender"), Is.Empty, Key(second));
            // The key absent: the same think trains B.
            AiProfile off = HcOff;
            // Intents of this think. Unit: intents.
            List<AiIntent> baseline = Decide(Scene(thinkTick + 100, 160), off, Mix(off, 200, 800), new AiMemory { AttackThreshold = 8 });
            Assert.That(Trains(baseline, B), Is.EqualTo(1), Key(baseline));
        }

        /// <summary>WF5: one tick after the window the commitment is cleared and B is trained.</summary>
        [Test]
        public void WF5_HcExpires()
        {
            // The AI memory carried across the thinks of this case. Unit: none (object).
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            // The hand-made profile with rule HC on. Unit: none (object).
            AiProfile on = HcOn;
            HcThink1(on, memory);
            Assert.That(memory.CommitUnitId, Is.EqualTo(A));
            // Tick of the first commitment's window end. Unit: ticks.
            int firstEnd = memory.CommitUntilTick;
            // Intents of this think. Unit: intents.
            // At the last tick of the window the commitment still holds: A stays the head and nothing is bought with its money.
            // Intents of the think at the last tick of the window. Unit: intents.
            List<AiIntent> atEnd = Decide(Scene(firstEnd, 160), on, Mix(on, 200, 800), memory);
            Assert.That(memory.CommitUnitId, Is.EqualTo(A));
            Assert.That(memory.CommitUntilTick, Is.EqualTo(firstEnd));
            Assert.That(Trains(atEnd, B), Is.EqualTo(0), Key(atEnd));
            List<AiIntent> second = Decide(Scene(firstEnd + 1, 160), on, Mix(on, 200, 800), memory);
            Assert.That(Trains(second, B), Is.EqualTo(1), Key(second));
            // The old commitment was cleared first; A, still the head after B was bought, was committed again with a new window (rule HC step 3).
            Assert.That(memory.CommitUntilTick, Is.EqualTo(firstEnd + 1 + 400));
        }

        /// <summary>WF6: when the bank pays A it is trained first, the commitment is cleared, and B follows in the same think.</summary>
        [Test]
        public void WF6_HcReleasedOnPurchase()
        {
            // The AI memory carried across the thinks of this case. Unit: none (object).
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            // The hand-made profile with rule HC on. Unit: none (object).
            AiProfile on = HcOn;
            HcThink1(on, memory);
            // Equal weights and no units: both are deficit 500, so by deficit alone the ordinally lower Grasper would go first; the commitment puts A first.
            List<AiIntent> second = Decide(Scene(memory.CommitUntilTick - 300, 450), on, Mix(on, 500, 500), memory);
            // Train intents in order, as definition IDs.
            List<string> trained = second.FindAll(i => i.Kind == AiIntentKind.Train && (i.DefinitionId == A || i.DefinitionId == B)).ConvertAll(i => i.DefinitionId);
            Assert.That(trained, Is.EqualTo(new List<string> { A, B }), Key(second));
            Assert.That(memory.CommitUnitId, Is.Empty);
        }

        /// <summary>WF7: A's producer is busy: it is not a candidate, B is trained by deficit, and the commitment stays.</summary>
        [Test]
        public void WF7_HcSkippedWhenNotACandidate()
        {
            // The AI memory carried across the thinks of this case. Unit: none (object).
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            // The hand-made profile with rule HC on. Unit: none (object).
            AiProfile on = HcOn;
            HcThink1(on, memory);
            // Intents of this think. Unit: intents.
            List<AiIntent> second = Decide(Scene(memory.CommitUntilTick - 300, 160, forgeBusy: true), on, Mix(on, 200, 800), memory);
            Assert.That(Trains(second, B), Is.EqualTo(1), Key(second));
            Assert.That(memory.CommitUnitId, Is.EqualTo(A));
        }

        /// <summary>WF8: A's weight falls to 0: the commitment is cleared and B is trained.</summary>
        [Test]
        public void WF8_HcDroppedWhenOutOfTheMix()
        {
            // The AI memory carried across the thinks of this case. Unit: none (object).
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            // The hand-made profile with rule HC on. Unit: none (object).
            AiProfile on = HcOn;
            HcThink1(on, memory);
            // Intents of this think. Unit: intents.
            List<AiIntent> second = Decide(Scene(memory.CommitUntilTick - 300, 160), on, Mix(on, 0, 800), memory);
            Assert.That(memory.CommitUnitId, Is.Empty);
            Assert.That(Trains(second, B), Is.EqualTo(1), Key(second));
        }

        /// <summary>WF9: with every worker idle (no income) no commitment is set and the think equals the key absent.</summary>
        [Test]
        public void WF9_HcNoIncome()
        {
            // The AI memory carried across the thinks of this case. Unit: none (object).
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            // The hand-made profile with rule HC on. Unit: none (object).
            AiProfile on = HcOn;
            // The hand-made profile with the key absent. Unit: none (object).
            AiProfile off = HcOff;
            // Intents of this think. Unit: intents.
            List<AiIntent> withKey = Decide(Scene(600, 150, income: false, graspers: 2), on, Mix(on, 500, 500), memory);
            // Intents of this think. Unit: intents.
            List<AiIntent> without = Decide(Scene(600, 150, income: false, graspers: 2), off, Mix(off, 500, 500), new AiMemory { AttackThreshold = 8 });
            Assert.That(memory.CommitUnitId, Is.Empty);
            Assert.That(Key(withKey), Is.EqualTo(Key(without)));
        }

        // ------------------------------------------------------------------ Rule RF

        /// <summary>A candidate-like profile (counter mix off, no composition jitter) with Water forced into water_leviathan_tech, and its variety stream for the match's tick rate.</summary>
        /// <param name="text">The key to cut: "keep" leaves research_first in, "drop" removes it. Unit: text. Range: keep or drop.</param>
        /// <param name="profile">The forced profile. Unit: none (object).</param>
        /// <param name="sim">The match the stream is made for. Unit: none (object).</param>
        private static AiVariety Opening(string text, out AiProfile profile, Simulation sim)
        {
            // The hand-made profile before the opening is forced. Unit: none (object).
            AiProfile hand = text == "keep" ? Hand(Candidate) : Hand(Candidate, "[\"water.leviathan\"]", "[]");
            profile = hand.WithForcedOpenings(new Dictionary<string, string> { { "water", "water_leviathan_tech" } });
            return AiVariety.Create(profile, profile.RequireFaction("water"), 7UL, sim.Clock.TicksPerSecond);
        }

        /// <summary>The research item the think trains, or "-".</summary>
        /// <param name="tick">Tick the match is stepped to. Unit: ticks. Range: 100 upward.</param>
        /// <param name="text">"keep" leaves research_first in the opening, "drop" empties it. Unit: text. Range: keep or drop.</param>
        private string ResearchTrained(int tick, string text)
        {
            // The match of this case. Unit: none (object).
            Simulation sim = Scene(tick, 100, rare: 300, workshop: true);
            // The drawn opening stream of the forced profile. Unit: none (object).
            AiVariety variety = Opening(text, out AiProfile profile, sim);
            // The AI memory carried across the thinks of this case. Unit: none (object).
            AiMemory memory = new AiMemory { AttackThreshold = 8, Variety = variety };
            // Intents of this think. Unit: intents.
            List<AiIntent> intents = Decide(sim, profile, profile.RequireFaction("water"), memory);
            // The first Train intent for a research item. Range: a water research ID or null.
            AiIntent? found = intents.Find(i => i.Kind == AiIntentKind.Train && i.DefinitionId.EndsWith("_plans", StringComparison.Ordinal));
            return found == null ? "-" : found.DefinitionId;
        }

        /// <summary>WF10: in the opening with research_first the Leviathan's research is bought first; without it the Brinecaster's (the heavier mix unit).</summary>
        [Test]
        public void WF10_RfOrder()
        {
            Assert.That(ResearchTrained(600, "keep"), Is.EqualTo("water.leviathan_plans"));
            Assert.That(ResearchTrained(600, "drop"), Is.EqualTo("water.ink_lobber_plans"));
        }

        /// <summary>WF11: after the opening hands over (480 s) the order is as today.</summary>
        [Test]
        public void WF11_RfAfterHandover()
        {
            Assert.That(ResearchTrained(480 * 20 + 20, "keep"), Is.EqualTo("water.ink_lobber_plans"));
        }

        // ------------------------------------------------------------------ Rule SG

        /// <summary>A Skai match for P0 with an HQ, Talon Archers (2 supply each) worth <paramref name="supply"/> supply in a block, and a known enemy HQ and Tidepool that only imply the enemy army (nothing sighted).</summary>
        /// <param name="supply">Own army supply. Unit: supply. Range: 2 to 128, even.</param>
        /// <param name="memory">The memory that receives the known structures. Unit: none (object).</param>
        private Simulation SkaiScene(int supply, AiMemory memory)
        {
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(P0, new TeamId(0), "skai", "A"),
                new PlayerSetup(P1, new TeamId(1), "water", "B"),
            };
            // The match of this case. Unit: none (object).
            Simulation sim = new Simulation(new SimulationConfig(Data.CreateMatchSettings(1234), Data.Content, players,
                BuiltInMechanics.CreateRegistry(), Data.Tuning, Data.RequireMap("greybox_1v1")));
            sim.Start();
            Spawn(sim, "skai.great_aerie", P0, "7", "7");
            // Archer number. Range: 0 to supply / 2 - 1.
            for (int i = 0; i < supply / 2; i++)
            {
                Spawn(sim, "skai.talon_archer", P0, (10 + i % 8).ToString(), (10 + i / 8).ToString());
            }
            Know(memory, 900, "water.grand_shell", "40", "40", sim.Clock.Tick, Fix64.One);
            Know(memory, 901, "water.tidepool", "38", "40", sim.Clock.Tick, Fix64.One);
            return sim;
        }

        /// <summary>Puts a known enemy structure in the memory.</summary>
        /// <param name="memory">The memory that receives it. Unit: none (object).</param>
        /// <param name="id">Entity ID number of the structure. Unit: id. Range: 900 upward.</param>
        /// <param name="definition">Structure definition ID. Unit: text. Range: a water structure.</param>
        /// <param name="x">Tile x. Unit: tiles (decimal text). Range: inside the map.</param>
        /// <param name="y">Tile y. Unit: tiles (decimal text). Range: inside the map.</param>
        /// <param name="tick">Tick last seen. Unit: ticks. Range: 0 upward.</param>
        /// <param name="health">Health fraction when last seen. Unit: fraction. Range: 0 to 1.</param>
        private static void Know(AiMemory memory, int id, string definition, string x, string y, int tick, Fix64 health)
        {
            memory.KnownEnemyStructures[new EntityId((uint)id)] = new KnownStructure
            {
                DefinitionId = definition,
                Position = new FixVec2(Fix64.Parse(x), Fix64.Parse(y)),
                IsHq = definition == "water.grand_shell",
                LastSeenTick = tick,
                HealthFraction = health,
            };
        }

        /// <summary>A Skai think and the stance it ends in.</summary>
        /// <param name="profile">The profile. Unit: none (object).</param>
        /// <param name="supply">Own army supply. Unit: supply. Range: 2 to 128, even.</param>
        /// <param name="memory">The memory, changed by the think. Unit: none (object).</param>
        /// <param name="sim">The match built for the think. Unit: none (object).</param>
        private AiStance SkaiThink(AiProfile profile, int supply, AiMemory memory, out Simulation sim)
        {
            sim = SkaiScene(supply, memory);
            memory.AttackThreshold = 8;
            Decide(sim, profile, profile.RequireFaction("skai"), memory);
            return memory.Stance;
        }

        /// <summary>WF12: 16 supply against an implied-only model: with the key the army waits and the latch stays closed; without it (aggressive_s5) the attack starts.</summary>
        [Test]
        public void WF12_SgGate()
        {
            // The AI memory of this case. Unit: none (object).
            AiMemory gated = new AiMemory();
            Assert.That(SkaiThink(AiProfile.FromDataSet(Data, Candidate), 16, gated, out _), Is.EqualTo(AiStance.Massing));
            Assert.That(gated.SeenGateOpen, Is.False);
            // The AI memory of this case. Unit: none (object).
            AiMemory open = new AiMemory();
            Assert.That(SkaiThink(AiProfile.FromDataSet(Data, "aggressive_s5"), 16, open, out _), Is.EqualTo(AiStance.Attack));
        }

        /// <summary>WF13: eight sighted enemy supply opens the latch; it stays open when the sighted supply falls to 2 and the predictor's win then starts the attack.</summary>
        [Test]
        public void WF13_SgLatch()
        {
            AiProfile profile = AiProfile.FromDataSet(Data, Candidate);
            // The AI memory carried across the thinks of this case. Unit: none (object).
            AiMemory memory = new AiMemory();
            SkaiThink(profile, 16, memory, out Simulation sim);
            Assert.That(memory.SeenGateOpen, Is.False);
            // Think 2: four Graspers sighted (2 supply each, 8 supply).
            memory.EnemyTypes["water.grasper"] = new EnemyTypeEstimate { Count = Fix64.FromInt(4), LastSeenTick = sim.Clock.Tick };
            Decide(sim, profile, profile.RequireFaction("skai"), memory);
            Assert.That(memory.SeenGateOpen, Is.True);
            // Think 3: back to Massing, one Grasper sighted (2 supply).
            memory.Stance = AiStance.Massing;
            memory.AttackGroup.Clear();
            memory.EnemyTypes["water.grasper"] = new EnemyTypeEstimate { Count = Fix64.One, LastSeenTick = sim.Clock.Tick };
            Decide(sim, profile, profile.RequireFaction("skai"), memory);
            Assert.That(memory.SeenGateOpen, Is.True);
            Assert.That(memory.Stance, Is.EqualTo(AiStance.Attack));
        }

        /// <summary>WF14: the force supply (60) and rule K start the attack through the closed gate.</summary>
        [Test]
        public void WF14_SgForceAndKill()
        {
            AiProfile profile = AiProfile.FromDataSet(Data, Candidate);
            // The AI memory of this case. Unit: none (object).
            AiMemory forced = new AiMemory();
            Assert.That(SkaiThink(profile, 60, forced, out _), Is.EqualTo(AiStance.Attack));
            Assert.That(forced.SeenGateOpen, Is.False);
            // Rule K: the known HQ is at 10 percent health (below 0.35), seen now, and the army (16 supply) is above kill_min_army_supply.
            AiMemory kill = new AiMemory();
            // The match of this case. Unit: none (object).
            Simulation sim = SkaiScene(16, kill);
            Know(kill, 900, "water.grand_shell", "40", "40", sim.Clock.Tick, Fix64.Parse("0.1"));
            kill.AttackThreshold = 8;
            Decide(sim, profile, profile.RequireFaction("skai"), kill);
            Assert.That(kill.Stance, Is.EqualTo(AiStance.Attack));
            Assert.That(kill.SeenGateOpen, Is.False);
        }

        // ------------------------------------------------------------------ Determinism

        /// <summary>WF15: two traced 300 s games of the candidate against itself with the same seed have the same signature, hash, openings and trace, and the trace shows no rejected command.</summary>
        [Test]
        public void WF15_Deterministic()
        {
            // The two games' records and trace texts.
            GameRecord[] records = new GameRecord[2];
            // The two games' trace texts. Unit: text.
            string[] traces = new string[2];
            // Game number. Range: 0 to 1.
            for (int g = 0; g < 2; g++)
            {
                // Receives this game's trace. Unit: text.
                StringWriter text = new StringWriter();
                records[g] = GameRunner.Play(Data, "prototype_1v1", "skai_vs_water", 0, 20261213UL, Candidate, Candidate, 300, new GameTrace(text, 30));
                traces[g] = text.ToString();
            }
            Assert.That(records[1].PlaySignature, Is.EqualTo(records[0].PlaySignature));
            Assert.That(records[1].StateHash, Is.EqualTo(records[0].StateHash));
            Assert.That(records[1].Opening0, Is.EqualTo(records[0].Opening0));
            Assert.That(records[1].Opening1, Is.EqualTo(records[0].Opening1));
            Assert.That(traces[1], Is.EqualTo(traces[0]));
            // One "rejected=" value of the trace lines. Range: "-" when none.
            foreach (Match match in Regex.Matches(traces[0], "rejected=([^\\s\\[]\\S*)"))
            {
                Assert.That(match.Groups[1].Value, Is.EqualTo("-"), match.Value);
            }
        }
    }
}
