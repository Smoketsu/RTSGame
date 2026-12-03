// rts/tests/Sim.Tests/Ai/AiEarthAbilityTests.cs
// Acceptance tests of rts/docs/specs/ai_earth_abilities.md, package A2 so far (casters and Gravity Spire grounding: A2-1 to A2-8; the later packages append A3 to A5 here). Each brain case builds
// a real greybox_1v1 simulation (flat at height 1 for x 14 to 33, y 15 to 19) with P0 earth and P1 skai unless stated, spawns units by script and runs AiBrain.Decide on the built view, as
// AiMechanicTests does; the profile is aggressive_s5 as shipped, edited per test where stated. A2-8 plays the traced earth_vs_skai game of AiEarthPlanTests.Ai2. Part of Rts.Sim.Tests.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Rts.Ai;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Economy;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Teams;
using Rts.Sim.Tests.Data;
using Rts.Sim.Tests.Harness;
using Rts.Sim.Units;

namespace Rts.Sim.Tests.Ai
{
    /// <summary>Packages A2 and later of ai_earth_abilities.md.</summary>
    [TestFixture]
    public class AiEarthAbilityTests
    {
        /// <summary>Player slot 0 (the Earth AI under test). Range: player 0.</summary>
        private static readonly PlayerId P0 = new PlayerId(0);

        /// <summary>Player slot 1 (the enemy). Range: player 1.</summary>
        private static readonly PlayerId P1 = new PlayerId(1);

        /// <summary>The shipped data, loaded once.</summary>
        private static DataSet? _data;

        /// <summary>The shipped data set.</summary>
        private static DataSet Data => _data ??= TestData.LoadAll();

        /// <summary>The seven profiles that carry the earth abilities block (the spec's section 0). Range: profile IDs.</summary>
        private static readonly string[] CarryingProfiles = { "aggressive_s5", "aggressive_s5_e", "aggressive_s5_kite", "aggressive_s5_mid", "aggressive_s5_s", "aggressive_s5_fp2", "aggressive_s5_rr" };

        /// <summary>Next script sequence number for spawns and orders. Unit: counter. Range: 0 upward.</summary>
        private uint _sequence;

        /// <summary>Deletes the temporary folders of the traced game.</summary>
        [OneTimeTearDown]
        public void TearDown()
        {
            HarnessTestSupport.Cleanup();
        }

        /// <summary>The text of aggressive_s5.json with the given old/new pairs applied (each old text must occur once), parsed.</summary>
        /// <param name="oldNewPairs">Old text, new text, old text, new text and so on.</param>
        private static AiProfile Edited(params string[] oldNewPairs)
        {
            // The file text being edited.
            string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", "aggressive_s5.json")).Replace("\r\n", "\n");
            // Index of the old text of the pair being applied. Range: even numbers from 0.
            for (int i = 0; i < oldNewPairs.Length; i += 2)
            {
                Assert.That(text, Does.Contain(oldNewPairs[i]));
                text = text.Replace(oldNewPairs[i], oldNewPairs[i + 1]);
            }
            return AiProfile.Parse(text, "ai/aggressive_s5.json", Data.Content);
        }

        /// <summary>The shipped aggressive_s5.</summary>
        private static AiProfile Shipped => AiProfile.FromDataSet(Data, "aggressive_s5");

        /// <summary>A started greybox_1v1 simulation with the given factions in slots 0 and 1, the map explored.</summary>
        private static Simulation Greybox(string faction0, string faction1)
        {
            // The two players of the case.
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(P0, new TeamId(0), faction0, "A"),
                new PlayerSetup(P1, new TeamId(1), faction1, "B"),
            };
            // The started match of this case (tick 0 upward).
            Simulation sim = new Simulation(new SimulationConfig(Data.CreateMatchSettings(1234), Data.Content, players,
                BuiltInMechanics.CreateRegistry(), Data.Tuning, Data.RequireMap("greybox_1v1")));
            sim.Start();
            ExploreKit.ExploreAll(sim);
            return sim;
        }

        /// <summary>Spawns a unit with a script command, steps once and returns its ID.</summary>
        private EntityId Spawn(Simulation sim, string definition, PlayerId owner, string x, string y)
        {
            sim.Submit(new SpawnUnitCommand(sim.Clock.Tick, PlayerId.None, _sequence++, definition, owner, new FixVec2(Fix64.Parse(x), Fix64.Parse(y))));
            sim.Step();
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
        /// The Earth scene: P0's Titan at (7, 7), 5000 common and 400 rare, four Column Clusters, an optional idle Forge Ring (the returned ID) and <paramref name="bruisers"/> Bruisers on the
        /// army grid, <paramref name="guardians"/> Guardians, and the Guardian Plans research when asked.
        /// </summary>
        private EntityId EarthScene(out Simulation sim, int bruisers, int guardians = 0, bool plans = true, int forges = 1, string faction1 = "skai")
        {
            sim = Greybox("earth", faction1);
            Spawn(sim, "earth.titan", P0, "7", "7");
            Assert.That(sim.Players.TryGet(P0, out Player? player), Is.True);
            player!.SetStock(5000, 400);
            if (plans)
            {
                player.AddResearch("earth.guardian_plans");
            }
            for (int i = 0; i < 4; i++)
            {
                Spawn(sim, "earth.column_cluster", P0, (17 + 3 * i).ToString() + ".5", "6.5");
            }
            // The lowest-ID Forge Ring. Range: an own complete idle structure.
            EntityId forge = EntityId.None;
            for (int i = 0; i < forges; i++)
            {
                EntityId id = Spawn(sim, "earth.forge_ring", P0, (11 + 3 * i).ToString() + ".5", "10.5");
                forge = i == 0 ? id : forge;
            }
            // One army unit number. Range: 0 to bruisers + guardians - 1.
            for (int i = 0; i < bruisers + guardians; i++)
            {
                Spawn(sim, i < bruisers ? "earth.bruiser" : "earth.guardian", P0, (15 + i % 9).ToString(), (15 + i / 9).ToString());
            }
            return forge;
        }

        /// <summary>Decides for P0 on a fresh view.</summary>
        private static List<AiIntent> Decide(Simulation sim, AiProfile profile, AiMemory? memory = null)
        {
            memory ??= new AiMemory { AttackThreshold = 8 };
            return AiBrain.Decide(AiWorldView.Build(sim, P0, memory.KnownFieldRemaining), profile, profile.RequireFaction("earth"), memory, new DeterministicRandom(1));
        }

        /// <summary>The Train intents as "producer:definition", in order.</summary>
        private static List<string> Trains(List<AiIntent> intents)
        {
            return intents.FindAll(i => i.Kind == AiIntentKind.Train).ConvertAll(i => i.Unit.Value + ":" + i.DefinitionId);
        }

        /// <summary>The Guardian Train intents of a decision.</summary>
        private static List<string> GuardianTrains(List<AiIntent> intents)
        {
            return Trains(intents).FindAll(t => t.EndsWith(":earth.guardian"));
        }

        /// <summary>A2-1: 32 army supply and a ground enemy seen: one Guardian is trained at the Forge Ring; two owned, 14 supply, or only flyers in the model: none.</summary>
        [Test]
        public void A2_1_GuardianIsTrainedByArmySize()
        {
            EntityId forge = EarthScene(out Simulation sim, 16);
            Spawn(sim, "skai.talon_archer", P1, "24.5", "17.5");
            List<string> trains = GuardianTrains(Decide(sim, Shipped));
            Assert.That(trains, Is.EqualTo(new[] { forge.Value + ":earth.guardian" }));
            EarthScene(out Simulation two, 16, 2);
            Spawn(two, "skai.talon_archer", P1, "24.5", "17.5");
            Assert.That(GuardianTrains(Decide(two, Shipped)), Is.Empty, "2 Guardians owned");
            EarthScene(out Simulation small, 7);
            Spawn(small, "skai.talon_archer", P1, "24.5", "17.5");
            Assert.That(GuardianTrains(Decide(small, Shipped)), Is.Empty, "14 supply");
            EarthScene(out Simulation air, 16);
            Spawn(air, "skai.roc_rider", P1, "24.5", "17.5");
            Assert.That(GuardianTrains(Decide(air, Shipped)), Is.Empty, "only Roc Riders in the model");
        }

        /// <summary>A2-2: without the research and with an idle Resonance Vault RQ-1 queues the plans there; with no Vault (and a worker) it builds one.</summary>
        [Test]
        public void A2_2_ResearchComesFromRq1()
        {
            EarthScene(out Simulation withVault, 16, plans: false);
            EntityId vault = Spawn(withVault, "earth.resonance_vault", P0, "11.5", "13.5");
            Spawn(withVault, "skai.talon_archer", P1, "24.5", "17.5");
            Assert.That(Trains(Decide(withVault, Shipped)), Does.Contain(vault.Value + ":earth.guardian_plans"));
            EarthScene(out Simulation noVault, 16, plans: false);
            // Three idle workers: the build-order step and the rare field claim the first ones.
            for (int i = 0; i < 3; i++)
            {
                Spawn(noVault, "earth.quarrier", P0, (9 + i).ToString() + ".5", "9.5");
            }
            Spawn(noVault, "skai.talon_archer", P1, "24.5", "17.5");
            List<AiIntent> intents = Decide(noVault, Shipped);
            Assert.That(intents.Exists(i => i.Kind == AiIntentKind.Build && i.DefinitionId == "earth.resonance_vault"), Is.True);
        }

        /// <summary>A2-3: with the counter-mix on and a Talons-only model (Guardian mix weight 0) the Guardian is still trained, before the first composition unit.</summary>
        [Test]
        public void A2_3_CounterMixCannotRemoveTheCaster()
        {
            Assert.That(Shipped.UseCounterMix, Is.True);
            EntityId forge = EarthScene(out Simulation sim, 16, forges: 2);
            Spawn(sim, "skai.talon_archer", P1, "24.5", "17.5");
            Spawn(sim, "skai.talon_archer", P1, "25.5", "17.5");
            List<string> trains = Trains(Decide(sim, Shipped));
            // Index of the Guardian train and of the first train of a unit in the plan composition (rule P's purchases; the HQ's worker is not one). Range: -1 (none) or 0 upward.
            int guardianAt = trains.IndexOf(forge.Value + ":earth.guardian");
            int compositionAt = trains.FindIndex(t => Shipped.RequireFaction("earth").Composition.ContainsKey(t.Substring(t.IndexOf(':') + 1)) && !t.EndsWith(":earth.guardian"));
            Assert.That(guardianAt, Is.GreaterThanOrEqualTo(0), string.Join(",", trains));
            Assert.That(compositionAt, Is.GreaterThan(guardianAt), "rule P trains with the second Forge Ring after the Guardian: " + string.Join(",", trains));
        }

        /// <summary>The Gravity Spire scene: P0's Titan, a Spire at (18.5, 17.5) and a Skai Roc Rider 5 tiles east; returns the Spire and the Roc.</summary>
        private (Simulation Sim, EntityId Spire, EntityId Roc) SpireScene()
        {
            Simulation sim = Greybox("earth", "skai");
            Spawn(sim, "earth.titan", P0, "7", "7");
            EntityId spire = Spawn(sim, "earth.gravity_spire", P0, "18.5", "17.5");
            EntityId roc = Spawn(sim, "skai.roc_rider", P1, "23.5", "17.5");
            return (sim, spire, roc);
        }

        /// <summary>A2-4: the Spire casts at the Roc Rider (accepted); min_air_supply 4, a cooling Spire, and a Spire under construction give none.</summary>
        [Test]
        public void A2_4_SpireGrounds()
        {
            var scene = SpireScene();
            List<AiIntent> casts = Decide(scene.Sim, Shipped).FindAll(i => i.Kind == AiIntentKind.CastGrounding);
            Assert.That(casts.Count, Is.EqualTo(1));
            Assert.That(casts[0].Unit, Is.EqualTo(scene.Spire));
            Assert.That(scene.Sim.Units.TryGet(scene.Roc, out Unit? roc), Is.True);
            Assert.That(casts[0].Point, Is.EqualTo(roc!.Position));
            scene.Sim.Submit(casts[0].ToCommand(scene.Sim.Clock.Tick, P0, 1));
            scene.Sim.Step();
            Assert.That(scene.Sim.Events.Current.OfType<GroundingCastEvent>().Count(), Is.EqualTo(1));
            Assert.That(scene.Sim.Events.Current.OfType<CommandRejectedEvent>(), Is.Empty);
            Assert.That(Decide(scene.Sim, Shipped).Exists(i => i.Kind == AiIntentKind.CastGrounding), Is.False, "the Spire is cooling down");
            var higher = SpireScene();
            Assert.That(Decide(higher.Sim, Edited("\"min_air_supply\": 3", "\"min_air_supply\": 4")).Exists(i => i.Kind == AiIntentKind.CastGrounding), Is.False, "min_air_supply 4");
            var building = SpireScene();
            Assert.That(building.Sim.Units.TryGet(building.Spire, out Unit? spire), Is.True);
            spire!.SetConstructionTicks(100);
            Assert.That(Decide(building.Sim, Shipped).Exists(i => i.Kind == AiIntentKind.CastGrounding), Is.False, "under construction");
        }

        /// <summary>A2-5: with use_casts true and the plan entry present, exactly one cast per ready Spire per think.</summary>
        [Test]
        public void A2_5_UseCastsRunsGroundingOnce()
        {
            var scene = SpireScene();
            AiProfile profile = Edited("\"use_casts\": false", "\"use_casts\": true");
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            memory.Variety = AiVariety.ForTest(profile.RequireFaction("earth"), 1);
            memory.Variety.SetWaveAimForTest(WaveAim.Melee);
            Assert.That(Decide(scene.Sim, profile, memory).FindAll(i => i.Kind == AiIntentKind.CastGrounding).Count, Is.EqualTo(1));
        }

        /// <summary>A2-6: a Skai Stormcaller with a flyer clump in range gets no cast under aggressive_s5 (use_casts false and no abilities in the Skai plan).</summary>
        [Test]
        public void A2_6_SkaiPlanIsUnchanged()
        {
            Simulation sim = Greybox("skai", "skai");
            Spawn(sim, "skai.great_aerie", P0, "7", "7");
            Spawn(sim, "skai.stormcaller", P0, "18.5", "17.5");
            Spawn(sim, "skai.roc_rider", P1, "23.5", "17.5");
            Spawn(sim, "skai.roc_rider", P1, "24.5", "17.5");
            AiProfile profile = Shipped;
            Assert.That(profile.RequireFaction("skai").Abilities, Is.Null);
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            List<AiIntent> intents = AiBrain.Decide(AiWorldView.Build(sim, P0, memory.KnownFieldRemaining), profile, profile.RequireFaction("skai"), memory, new DeterministicRandom(1));
            Assert.That(intents.Exists(i => i.Kind == AiIntentKind.CastGrounding), Is.False);
        }

        /// <summary>A2-7: the abilities block is present and byte-identical in the seven profiles, absent from every other profile and every Skai or Water plan, and holds the A2 values.</summary>
        [Test]
        public void A2_7_InventoryAndByteIdenticalBlocks()
        {
            // The block text of the first carrying profile, from its "abilities" line to the matching brace and comma.
            string reference = string.Empty;
            foreach (string id in Data.AiProfiles.Keys)
            {
                AiProfile profile = AiProfile.FromDataSet(Data, id);
                bool carries = Array.IndexOf(CarryingProfiles, id) >= 0;
                foreach (KeyValuePair<string, AiFactionPlan> pair in profile.Factions)
                {
                    Assert.That(pair.Value.Abilities != null, Is.EqualTo(carries && pair.Key == "earth"), id + "/" + pair.Key);
                }
                if (carries)
                {
                    string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", id + ".json")).Replace("\r\n", "\n");
                    // Start of the Ability rules comment line. Range: an index in the text.
                    int start = text.IndexOf("      // Ability rules of the earth plan", StringComparison.Ordinal);
                    // End of the block, at the line "      }," after it. Range: an index in the text.
                    int end = text.IndexOf("\n      },\n", start, StringComparison.Ordinal);
                    Assert.That(start, Is.GreaterThan(0), id);
                    Assert.That(end, Is.GreaterThan(start), id);
                    string block = text.Substring(start, end - start);
                    reference = reference.Length == 0 ? block : reference;
                    Assert.That(block, Is.EqualTo(reference), id);
                }
            }
            AiAbilityPlan abilities = Shipped.RequireFaction("earth").Abilities!;
            Assert.That(abilities.Casters.Keys, Is.EqualTo(new[] { "earth.guardian" }));
            Assert.That(abilities.Casters["earth.guardian"].PerArmySupply, Is.EqualTo(16));
            Assert.That(abilities.Casters["earth.guardian"].Max, Is.EqualTo(2));
            Assert.That(abilities.Casters["earth.guardian"].Needs, Is.EqualTo(new[] { MovementLayer.Ground, MovementLayer.Water }));
            Assert.That(abilities.Grounding!.MinAirSupply, Is.EqualTo(3));
            Assert.That(abilities.Grounding.MaxCommandsPerThink, Is.EqualTo(4));
            Assert.That(abilities.RaiseGround, Is.Null, "package A3");
            Assert.That(abilities.Recast, Is.Null, "package A4");
        }

        /// <summary>Plays the traced earth_vs_skai game of AiEarthPlanTests.Ai2 (seed 20261026, 2400 s, aggressive_s5 on both sides); returns the trace text.</summary>
        private static string PlayEarthVersusSkai()
        {
            // Trace file path in a temporary folder.
            string path = Path.Combine(HarnessTestSupport.NewFolder(), "trace.txt");
            int exit = HarnessTestSupport.Run(new[] { "--data", TestData.FindDataDirectory(), "--trace", "--map", "prototype_1v1", "--matchup", "earth_vs_skai", "--profile-a", "aggressive_s5",
                "--profile-b", "aggressive_s5", "--seed", "20261026", "--max-game-seconds", "2400", "--out", path }, out string output, out string error);
            Assert.That(exit, Is.EqualTo(0), error);
            return File.ReadAllText(path);
        }

        /// <summary>Commands in the per-interval trace columns (the kind:count pairs of the cmds= or rejected= column), summed over both players, for one key and one kind (empty = every kind).</summary>
        private static int Sum(string trace, string key, string kind)
        {
            // Running total. Unit: commands. Range: 0 upward.
            int total = 0;
            foreach (Match line in Regex.Matches(trace, " " + key + "=(\\S+)"))
            {
                foreach (Match pair in Regex.Matches(line.Groups[1].Value, "([a-z_]+):(\\d+)"))
                {
                    if (kind.Length == 0 || pair.Groups[1].Value == kind)
                    {
                        total += int.Parse(pair.Groups[2].Value);
                    }
                }
            }
            return total;
        }

        /// <summary>A2-8: in the traced earth_vs_skai game at least one Guardian is trained and no grounding cast is rejected; the rejection bar of AI-2 holds.</summary>
        [Test]
        public void A2_8_TracedEarthVersusSkai()
        {
            string trace = PlayEarthVersusSkai();
            // The Earth player's own interval lines (label "P0 earth").
            string earthLines = string.Join("\n", trace.Split('\n').Where(l => l.Contains(" P0 earth ")));
            Assert.That(earthLines, Does.Match("trained=\\S*earth\\.guardian"), "a Guardian is trained");
            // A command is not named in the rejected column, only its reason; these are every reason a cast_grounding can be refused with.
            Assert.That(earthLines, Does.Not.Match("rejected=\\S*(unknown_unit|not_owner|no_ability|under_construction|out_of_bounds|out_of_range|on_cooldown)"), "no cast_grounding by Earth is rejected");
            int issued = Sum(trace, "cmds", string.Empty);
            int rejected = Sum(trace, "rejected", string.Empty);
            Assert.That(issued, Is.GreaterThan(0));
            Assert.That(rejected * 10, Is.LessThan(issued), "rejected " + rejected + " of " + issued);
        }
    }
}
