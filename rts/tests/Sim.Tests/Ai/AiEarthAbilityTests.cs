// rts/tests/Sim.Tests/Ai/AiEarthAbilityTests.cs
// Acceptance tests of rts/docs/specs/ai_earth_abilities.md, packages A2 and A3 so far (casters and Gravity Spire grounding: A2-1 to A2-8; Raise Ground: A3-1 to A3-9; the later packages append A4 and A5 here). Each brain case builds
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
using Rts.Sim.Factions.Earth;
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
            Assert.That(abilities.RaiseGround!.MinEnemySupply, Is.EqualTo(Fix64.FromInt(4)));
            Assert.That(abilities.RaiseGround.HomeRadiusTiles, Is.EqualTo(Fix64.FromInt(12)));
            Assert.That(abilities.RaiseGround.HomeWeight, Is.EqualTo(Fix64.FromInt(2)));
            Assert.That(abilities.RaiseGround.RangeMarginTiles, Is.EqualTo(Fix64.Half));
            Assert.That(abilities.RaiseGround.MaxCommandsPerThink, Is.EqualTo(4));
            Assert.That(abilities.Recast, Is.Null, "package A4");
        }

        /// <summary>Plays the traced earth_vs_skai game of AiEarthPlanTests.Ai2 (seed 20261026, 2400 s, aggressive_s5 on both sides); returns the trace text.</summary>
        private static string PlayEarthVersusSkai()
        {
            return PlayEarth("earth_vs_skai");
        }

        /// <summary>Trace texts of the games already played, by matchup ID (each game is played once per test run). Range: earth_vs_skai or earth_vs_water.</summary>
        private static readonly Dictionary<string, string> PlayedTraces = new Dictionary<string, string>();

        /// <summary>Plays the traced game of <paramref name="matchup"/> (prototype_1v1, seed 20261026, 2400 s, aggressive_s5 on both sides) once and returns its trace text.</summary>
        /// <param name="matchup">Matchup ID. Range: a matchup of the harness, here earth_vs_skai or earth_vs_water.</param>
        private static string PlayEarth(string matchup)
        {
            lock (PlayedTraces)
            {
                if (PlayedTraces.TryGetValue(matchup, out string? known))
                {
                    return known;
                }
                // Trace file path in a temporary folder.
                string path = Path.Combine(HarnessTestSupport.NewFolder(), "trace.txt");
                int exit = HarnessTestSupport.Run(new[] { "--data", TestData.FindDataDirectory(), "--trace", "--map", "prototype_1v1", "--matchup", matchup, "--profile-a", "aggressive_s5",
                    "--profile-b", "aggressive_s5", "--seed", "20261026", "--max-game-seconds", "2400", "--out", path }, out string output, out string error);
                Assert.That(exit, Is.EqualTo(0), error);
                PlayedTraces[matchup] = File.ReadAllText(path);
                return PlayedTraces[matchup];
            }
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

        // ---- Package A3: Raise Ground (rule RG) ----

        /// <summary>aggressive_s5 with home_weight 1 (the A3 brain tests' default), plus any further old/new pairs.</summary>
        /// <param name="oldNewPairs">Old text, new text, old text, new text and so on.</param>
        private static AiProfile RaiseProfile(params string[] oldNewPairs)
        {
            // The pairs, the home weight edit first.
            List<string> pairs = new List<string> { "\"home_weight\": 2", "\"home_weight\": 1" };
            pairs.AddRange(oldNewPairs);
            return Edited(pairs.ToArray());
        }

        /// <summary>The current position of every unit of the simulation, by ID. Unit: tiles.</summary>
        private static Dictionary<EntityId, FixVec2> Positions(Simulation sim)
        {
            // Positions by unit ID.
            Dictionary<EntityId, FixVec2> result = new Dictionary<EntityId, FixVec2>();
            foreach (Unit unit in sim.Units.All)
            {
                result[unit.Id] = unit.Position;
            }
            return result;
        }

        /// <summary>Steps once, then puts every unit back at its recorded position and at full health, so a long wait keeps the scene standing where it was set up.</summary>
        /// <param name="sim">The simulation.</param>
        /// <param name="home">Positions from <see cref="Positions"/>. Unit: tiles.</param>
        private static void StepHeld(Simulation sim, Dictionary<EntityId, FixVec2> home)
        {
            sim.Step();
            // One unit of the simulation.
            foreach (Unit unit in sim.Units.All)
            {
                unit.SetHealth(unit.Definition.MaxHealth);
                if (home.TryGetValue(unit.Id, out FixVec2 point))
                {
                    unit.SetPosition(point);
                }
            }
        }

        /// <summary>Raise scene: P0's Titan, Guardians at the given "x,y" points (ascending IDs in the given order), then Skai Talons at the given points.</summary>
        /// <param name="guardians">Guardian points as "x,y" text. Unit: tiles. Range: on the map.</param>
        /// <param name="talons">Talon points as "x,y" text. Unit: tiles. Range: on the map.</param>
        /// <param name="titan">Titan position, x and y alike. Unit: tiles. Range: a free tile of the home area.</param>
        private (Simulation Sim, List<EntityId> Guardians, List<EntityId> Talons) RaiseScene(string[] guardians, string[] talons, string titan = "7")
        {
            Simulation sim = Greybox("earth", "skai");
            Spawn(sim, "earth.titan", P0, titan, titan);
            // The spawned Guardian and Talon IDs, in spawn order.
            List<EntityId> g = new List<EntityId>();
            List<EntityId> t = new List<EntityId>();
            // One "x,y" point.
            foreach (string point in guardians)
            {
                g.Add(Spawn(sim, "earth.guardian", P0, point.Split(',')[0], point.Split(',')[1]));
            }
            foreach (string point in talons)
            {
                t.Add(Spawn(sim, "skai.talon_archer", P1, point.Split(',')[0], point.Split(',')[1]));
            }
            // The enemy's HQ, far from the scene, so the enemy is not eliminated (and its Talons removed) during a long step.
            Spawn(sim, "skai.great_aerie", P1, "57", "57");
            return (sim, g, t);
        }

        /// <summary>The RaiseGround intents of a decision, in order.</summary>
        private static List<AiIntent> Raises(List<AiIntent> intents)
        {
            return intents.FindAll(i => i.Kind == AiIntentKind.RaiseGround);
        }

        /// <summary>A3-1: the Guardian raises at the first of three equal candidates; submitted, the raise is accepted and covers tiles.</summary>
        [Test]
        public void A3_1_RaisesAtTheDensestGroup()
        {
            var scene = RaiseScene(new[] { "16.5,17.5" }, new[] { "20.5,17.5", "21.5,17.5", "21.5,16.5" });
            List<AiIntent> raises = Raises(Decide(scene.Sim, RaiseProfile()));
            Assert.That(raises.Count, Is.EqualTo(1));
            Assert.That(raises[0].Unit, Is.EqualTo(scene.Guardians[0]));
            Assert.That(raises[0].Point, Is.EqualTo(new FixVec2(Fix64.Parse("20.5"), Fix64.Parse("17.5"))));
            scene.Sim.Submit(raises[0].ToCommand(scene.Sim.Clock.Tick, P0, 1));
            scene.Sim.Step();
            Assert.That(scene.Sim.Events.Current.OfType<CommandRejectedEvent>(), Is.Empty);
            // The raise event of the step.
            GroundRaisedEvent raised = scene.Sim.Events.Current.OfType<GroundRaisedEvent>().Single();
            Assert.That(raised.TilesRaised, Is.GreaterThan(0));
        }

        /// <summary>A3-2: two Talons (score 4) raise, one (score 2) does not, one with min_enemy_supply 2 does.</summary>
        [Test]
        public void A3_2_MinimumEnemySupply()
        {
            Assert.That(Raises(Decide(RaiseScene(new[] { "16.5,17.5" }, new[] { "20.5,17.5", "21.5,17.5" }).Sim, RaiseProfile())).Count, Is.EqualTo(1));
            var one = RaiseScene(new[] { "16.5,17.5" }, new[] { "20.5,17.5" });
            Assert.That(Raises(Decide(one.Sim, RaiseProfile())), Is.Empty);
            Assert.That(Raises(Decide(one.Sim, RaiseProfile("\"min_enemy_supply\": 4", "\"min_enemy_supply\": 2"))).Count, Is.EqualTo(1));
        }

        /// <summary>A3-3: range 5.6 gives none, 5.5 a raise; flyers do not count; enemies beyond sight are not in the view and give none.</summary>
        [Test]
        public void A3_3_RangeFlyersAndFog()
        {
            Assert.That(Raises(Decide(RaiseScene(new[] { "16.9,17.5" }, new[] { "22.5,17.5", "22.5,16.5" }).Sim, RaiseProfile())), Is.Empty, "5.6 tiles");
            Assert.That(Raises(Decide(RaiseScene(new[] { "17,17.5" }, new[] { "22.5,17.5", "22.5,16.5" }).Sim, RaiseProfile())).Count, Is.EqualTo(1), "5.5 tiles");
            Simulation air = Greybox("earth", "skai");
            Spawn(air, "earth.titan", P0, "7", "7");
            Spawn(air, "earth.guardian", P0, "16.5", "17.5");
            // Row of one Roc Rider. Range: 16 to 18.
            for (int row = 16; row <= 18; row++)
            {
                Spawn(air, "skai.roc_rider", P1, "20.5", row.ToString() + ".5");
            }
            Assert.That(Raises(Decide(air, RaiseProfile())), Is.Empty, "flyers");
            var far = RaiseScene(new[] { "16.5,17.5" }, new[] { "29.5,17.5", "30.5,17.5" });
            Assert.That(AiWorldView.Build(far.Sim, P0).VisibleEnemies.Count, Is.EqualTo(0), "beyond the Guardian's sight of 9 tiles");
            Assert.That(Raises(Decide(far.Sim, RaiseProfile())), Is.Empty, "unseen");
        }

        /// <summary>A3-4: after an accepted raise on tick T no raise before T + 900 less the command delay; on that think it may raise again.</summary>
        [Test]
        public void A3_4_CooldownFollowsTheReadyTick()
        {
            var scene = RaiseScene(new[] { "16.5,17.5" }, new[] { "20.5,17.5", "21.5,17.5", "21.5,16.5" });
            Dictionary<EntityId, FixVec2> home = Positions(scene.Sim);
            scene.Sim.Submit(Raises(Decide(scene.Sim, RaiseProfile()))[0].ToCommand(scene.Sim.Clock.Tick, P0, 1));
            scene.Sim.Step();
            // The ready tick the view shows (the cast tick plus 900). Unit: ticks.
            int ready = AiWorldView.Build(scene.Sim, P0).OwnUnits.First(u => u.Id == scene.Guardians[0]).RaiseReadyTick;
            Assert.That(ready, Is.GreaterThan(0));
            // Command delay of the test think. Unit: ticks.
            const int Delay = 3;
            while (scene.Sim.Clock.Tick + Delay < ready - 1)
            {
                StepHeld(scene.Sim, home);
            }
            // One step before the first think that may raise: none (fresh memory, so no raise memory interferes).
            Assert.That(Raises(Decide(scene.Sim, RaiseProfile(), new AiMemory { AttackThreshold = 8, CommandDelayTicks = Delay })), Is.Empty);
            scene.Sim.Step();
            Assert.That(scene.Sim.Clock.Tick + Delay, Is.EqualTo(ready));
            Assert.That(Raises(Decide(scene.Sim, RaiseProfile(), new AiMemory { AttackThreshold = 8, CommandDelayTicks = Delay })).Count, Is.EqualTo(1));
        }

        /// <summary>A3-5: two Guardians never raise on one group in one think: the second takes the next group; without it only the first raises.</summary>
        [Test]
        public void A3_5_GuardiansDoNotStack()
        {
            var both = RaiseScene(new[] { "16.5,17.5", "19.5,18.5" }, new[] { "20.5,17.5", "21.5,17.5", "21.5,16.5", "24.5,17.5", "24.5,18.5" });
            List<AiIntent> raises = Raises(Decide(both.Sim, RaiseProfile()));
            Assert.That(raises.Count, Is.EqualTo(2));
            Assert.That(raises[0].Unit, Is.EqualTo(both.Guardians[0]));
            Assert.That(raises[0].Point, Is.EqualTo(new FixVec2(Fix64.Parse("20.5"), Fix64.Parse("17.5"))));
            Assert.That(raises[1].Unit, Is.EqualTo(both.Guardians[1]));
            Assert.That(raises[1].Point, Is.EqualTo(new FixVec2(Fix64.Parse("24.5"), Fix64.Parse("17.5"))));
            var only = RaiseScene(new[] { "16.5,17.5", "19.5,18.5" }, new[] { "20.5,17.5", "21.5,17.5", "21.5,16.5" });
            Assert.That(Raises(Decide(only.Sim, RaiseProfile())).Count, Is.EqualTo(1));
        }

        /// <summary>A3-6: a patch the memory holds weighs 0 on the next think, and counts again once its entry has expired.</summary>
        [Test]
        public void A3_6_OwnRaiseIsNotRepeated()
        {
            var scene = RaiseScene(new[] { "16.5,17.5", "17.5,17.5" }, new[] { "20.5,17.5", "21.5,17.5", "21.5,16.5" });
            Dictionary<EntityId, FixVec2> home = Positions(scene.Sim);
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            AiProfile profile = RaiseProfile();
            Assert.That(Raises(Decide(scene.Sim, profile, memory)).Count, Is.EqualTo(1));
            // Expiry of the entry: this tick plus the raise duration (600 ticks at 20 ticks per second). Unit: ticks.
            int expiry = scene.Sim.Clock.Tick + 600;
            Assert.That(memory.OwnRaises.Values, Is.EqualTo(new[] { expiry }));
            StepHeld(scene.Sim, home);
            Assert.That(Raises(Decide(scene.Sim, profile, memory)), Is.Empty, "the Talons stand on own raised ground");
            while (scene.Sim.Clock.Tick < expiry)
            {
                StepHeld(scene.Sim, home);
            }
            Assert.That(Raises(Decide(scene.Sim, profile, memory)).Count, Is.EqualTo(1), "the entry expired");
        }

        /// <summary>A3-7: home_weight 2 picks the group within 12 tiles of the own Titan; 1 picks the group with the lower ID.</summary>
        [Test]
        public void A3_7_HomeWeight()
        {
            // Q (outside home, spawned first so with the lower IDs), then P (near the Titan at (10, 10)).
            var scene = RaiseScene(new[] { "19.5,16.5" }, new[] { "24.5,17.5", "25.5,17.5", "14.5,15.5", "15.5,15.5" }, "10");
            // The point of the raise with home_weight 2 (the shipped value) and with 1.
            FixVec2 homeFirst = Raises(Decide(scene.Sim, Edited()))[0].Point;
            FixVec2 plain = Raises(Decide(scene.Sim, RaiseProfile()))[0].Point;
            Assert.That(homeFirst, Is.EqualTo(new FixVec2(Fix64.Parse("14.5"), Fix64.Parse("15.5"))));
            Assert.That(plain, Is.EqualTo(new FixVec2(Fix64.Parse("24.5"), Fix64.Parse("17.5"))));
        }

        /// <summary>One intent as text, for comparing two decisions.</summary>
        private static string Text(AiIntent intent)
        {
            return intent.Kind + "/" + intent.Unit.Value + "/" + intent.Target.Value + "/" + intent.Point + "/" + intent.DefinitionId;
        }

        /// <summary>A3-8: the same view and memory twice give the same intents.</summary>
        [Test]
        public void A3_8_Deterministic()
        {
            var scene = RaiseScene(new[] { "16.5,17.5", "19.5,18.5" }, new[] { "20.5,17.5", "21.5,17.5", "21.5,16.5", "24.5,17.5", "24.5,18.5" });
            List<AiIntent> first = Decide(scene.Sim, RaiseProfile());
            List<AiIntent> second = Decide(scene.Sim, RaiseProfile());
            Assert.That(second.Select(Text), Is.EqualTo(first.Select(Text)));
        }

        /// <summary>The per-interval lines of the Earth player (label "P0 earth") of a trace.</summary>
        private static string EarthLines(string trace)
        {
            return string.Join("\n", trace.Split('\n').Where(l => l.Contains(" P0 earth ")));
        }

        /// <summary>A3-9: in the traced earth_vs_skai and earth_vs_water games Earth issues at least one raise_ground and none is rejected.</summary>
        [Test]
        public void A3_9_TracedGamesRaise()
        {
            // One matchup of the two traced games.
            foreach (string matchup in new[] { "earth_vs_skai", "earth_vs_water" })
            {
                string trace = PlayEarth(matchup);
                Assert.That(Sum(trace, "cmds", "raise_ground"), Is.GreaterThan(0), matchup + ": a raise is issued");
                Assert.That(EarthLines(trace), Does.Not.Match("rejected=\\S*(unknown_unit|not_owner|no_ability|under_construction|out_of_bounds|out_of_range|on_cooldown)"), matchup + ": no raise is rejected");
            }
        }
    }
}
