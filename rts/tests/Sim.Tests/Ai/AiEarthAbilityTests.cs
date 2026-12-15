// rts/tests/Sim.Tests/Ai/AiEarthAbilityTests.cs
// Acceptance tests of rts/docs/specs/ai_earth_abilities.md, packages A2 to A5 (casters and Gravity Spire grounding: A2-1 to A2-8; Raise Ground: A3-1 to A3-9; Recasting and the station: A4-1 to A4-10; the three Earth openings and the Earth regression pins: A5-1 to A5-4). Each brain case builds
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
using Rts.Tools.BalanceHarness;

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
        private static readonly string[] CarryingProfiles = { "aggressive_s5", "aggressive_s5_e", "aggressive_s5_kite", "aggressive_s5_mid", "aggressive_s5_s", "aggressive_s5_fp2", "aggressive_s5_rr", "aggressive_s5_rs", "aggressive_s5_rx", "aggressive_s5_rxr", "aggressive_s5_dd", "aggressive_s5_rxdd", "aggressive_s5_rxdb", "aggressive_s5_rxds", "aggressive_s5_rxdd_tc", "aggressive_s5_rxdd_tcw" };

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
        private static Simulation Greybox(string faction0, string faction1, DataSet? edited = null)
        {
            // The data the match runs on: the shipped set, or an edited copy.
            DataSet data = edited ?? Data;
            // The two players of the case.
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(P0, new TeamId(0), faction0, "A"),
                new PlayerSetup(P1, new TeamId(1), faction1, "B"),
            };
            // The started match of this case (tick 0 upward).
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(1234), data.Content, players,
                BuiltInMechanics.CreateRegistry(), data.Tuning, data.RequireMap("greybox_1v1")));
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
        private EntityId EarthScene(out Simulation sim, int bruisers, int guardians = 0, bool plans = true, int forges = 1, string faction1 = "skai", DataSet? edited = null)
        {
            sim = Greybox("earth", faction1, edited);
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
                    Assert.That(pair.Value.Abilities != null, Is.EqualTo(carries && (pair.Key == "earth" || pair.Key == "fire")), id + "/" + pair.Key);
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
            Assert.That(abilities.Casters["earth.guardian"].PerArmySupply, Is.EqualTo(32));
            Assert.That(abilities.Casters["earth.guardian"].Max, Is.EqualTo(1));
            Assert.That(abilities.Casters["earth.guardian"].Needs, Is.EqualTo(new[] { MovementLayer.Ground, MovementLayer.Water }));
            Assert.That(abilities.Grounding!.MinAirSupply, Is.EqualTo(3));
            Assert.That(abilities.Grounding.MaxCommandsPerThink, Is.EqualTo(4));
            Assert.That(abilities.RaiseGround!.MinEnemySupply, Is.EqualTo(Fix64.FromInt(4)));
            Assert.That(abilities.RaiseGround.HomeRadiusTiles, Is.EqualTo(Fix64.FromInt(12)));
            Assert.That(abilities.RaiseGround.HomeWeight, Is.EqualTo(Fix64.FromInt(2)));
            Assert.That(abilities.RaiseGround.RangeMarginTiles, Is.EqualTo(Fix64.Half));
            Assert.That(abilities.RaiseGround.MaxCommandsPerThink, Is.EqualTo(4));
            AiRecastUse recast = abilities.Recast!;
            Assert.That(recast.MinEnemyLayerShare, Is.EqualTo(Fix64.Parse("0.15")));
            Assert.That(recast.StartGap, Is.EqualTo(Fix64.Parse("0.15")));
            Assert.That(recast.StopGap, Is.EqualTo(Fix64.Parse("0.05")));
            Assert.That(recast.MinArmySupply, Is.EqualTo(12));
            Assert.That(recast.SafeRadiusTiles, Is.EqualTo(Fix64.FromInt(10)));
            Assert.That(recast.MaxInFlight, Is.EqualTo(3));
            Assert.That(recast.OrderIntervalSeconds, Is.EqualTo(Fix64.FromInt(5)));
            Assert.That(recast.WalkTimeoutSeconds, Is.EqualTo(Fix64.FromInt(30)));
            Assert.That(recast.RangeMarginTiles, Is.EqualTo(Fix64.Half));
            Assert.That(recast.StationMax, Is.EqualTo(1));
            Assert.That(recast.MaxCommandsPerThink, Is.EqualTo(4));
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

        /// <summary>A3-3b: a raise range below range_margin_tiles clamps the reach to 0 (a negative reach must not square into a positive one): with range 1 and margin 4, Talons one tile away give no raise.</summary>
        [Test]
        public void A3_3b_NegativeReachIsClamped()
        {
            string folder = HarnessTestSupport.CopyData(new[] { new DataEdit("tuning/earth.json", "\"raise_range_tiles\": 6,", "\"raise_range_tiles\": 1,") });
            DataSet edited = HarnessTestSupport.Load(folder);
            Simulation sim = Greybox("earth", "skai", edited);
            Spawn(sim, "earth.titan", P0, "7", "7");
            Spawn(sim, "skai.great_aerie", P1, "57", "57");
            Spawn(sim, "earth.guardian", P0, "16.5", "17.5");
            Spawn(sim, "skai.talon_archer", P1, "17.5", "17.5");
            Spawn(sim, "skai.talon_archer", P1, "17.5", "16.5");
            Assert.That(Raises(Decide(sim, RaiseProfile("\"range_margin_tiles\": 0.5,\n          // Most raise commands", "\"range_margin_tiles\": 4,\n          // Most raise commands"))), Is.Empty);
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

        // ---- Package A4: Recasting and the station (rule RC) ----

        /// <summary>
        /// aggressive_s5 for the A4 brain cases: use_counter_mix false, the earth plan composition Bruiser 50 and Lancer 50 (so the Air mix share is 0.5), the earth openings removed, Guardians not wanted
        /// (caster max 0), then the given old/new pairs (written against that text).
        /// </summary>
        /// <param name="oldNewPairs">Old text, new text, old text, new text and so on; each old text must occur once.</param>
        private static AiProfile RecastProfile(params string[] oldNewPairs)
        {
            // The file text being edited.
            string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", "aggressive_s5.json")).Replace("\r\n", "\n");
            // Start of the earth plan's openings array (the last one before the fire plan) and the end of its closing line. Range: indexes in the text.
            int open = text.LastIndexOf("      \"openings\": [", text.IndexOf("    \"fire\": {", StringComparison.Ordinal), StringComparison.Ordinal);
            int close = text.IndexOf("\n      ],", open, StringComparison.Ordinal) + "\n      ],".Length;
            text = text.Substring(0, open) + "      \"openings\": []," + text.Substring(close);
            // The defaults, then the test's pairs.
            List<string> pairs = new List<string>
            {
                "\"use_counter_mix\": true", "\"use_counter_mix\": false",
                "\"use_tech_on_demand\": true", "\"use_tech_on_demand\": false",
                "\"use_rare_priority\": true", "\"use_rare_priority\": false",
                "\"use_predictor_mix\": true", "\"use_predictor_mix\": false",
                // The kite factor (P-009) needs the predictor mix, so it goes off with it (1 = off).
                "\"predictor_kite_factor\": 0.4", "\"predictor_kite_factor\": 1",
                "\n      \"composition\": { \"earth.bruiser\": 55, \"earth.sentinel\": 5, \"earth.lancer\": 5, \"earth.guardian\": 0, \"earth.siege_beast\": 0 },",
                "\n      \"composition\": { \"earth.bruiser\": 50, \"earth.sentinel\": 0, \"earth.lancer\": 50, \"earth.guardian\": 0, \"earth.siege_beast\": 0 },",
                "\"max\": 1,", "\"max\": 0,",
            };
            pairs.AddRange(oldNewPairs);
            // Index of the old text of the pair being applied. Range: even numbers from 0.
            for (int i = 0; i < pairs.Count; i += 2)
            {
                Assert.That(text, Does.Contain(pairs[i]));
                text = text.Replace(pairs[i], pairs[i + 1]);
            }
            return AiProfile.Parse(text, "ai/aggressive_s5.json", Data.Content);
        }

        /// <summary>The A4 scene: <paramref name="bruisers"/> Bruisers on the army grid (15 to 23, 15 and 16), <paramref name="lancers"/> Lancers at (15 + n, 18), a complete Shaping Structure at (26.5, 17.5) when asked, P0 stock as given.</summary>
        /// <param name="bruisers">Bruisers. Unit: units. Range: 0 to 18.</param>
        /// <param name="lancers">Lancers. Unit: units. Range: 0 to 9.</param>
        /// <param name="station">True for the station.</param>
        /// <param name="forges">Forge Rings (0 or 1; with 0 nothing the AI buys uses rare). Range: 0 or 1.</param>
        /// <param name="workers">Idle Quarriers for builds. Range: 0 to 4.</param>
        /// <param name="common">Common stock. Unit: resource units. Range: 0 upward.</param>
        /// <param name="rare">Rare stock. Unit: resource units. Range: 0 upward.</param>
        /// <param name="edited">An edited data set, or null for the shipped one.</param>
        private (Simulation Sim, EntityId Station, List<EntityId> Bruisers) RecastScene(int bruisers, int lancers, bool station = true, int forges = 1, int workers = 0, int common = 1000, int rare = 500, DataSet? edited = null)
        {
            EarthScene(out Simulation sim, bruisers, plans: false, forges: forges, edited: edited);
            Assert.That(sim.Players.TryGet(P0, out Player? player), Is.True);
            player!.SetStock(common, rare);
            // One Lancer or Quarrier number.
            for (int i = 0; i < lancers; i++)
            {
                Spawn(sim, "earth.lancer", P0, (15 + i).ToString(), "18");
            }
            for (int i = 0; i < workers; i++)
            {
                Spawn(sim, "earth.quarrier", P0, (9 + i).ToString() + ".5", "9.5");
            }
            EntityId stationId = station ? Spawn(sim, "earth.shaping_structure", P0, "26.5", "17.5") : EntityId.None;
            // The Bruisers, ascending ID.
            List<EntityId> ids = sim.Units.All.Where(u => u.Owner == P0 && u.Definition.Id == "earth.bruiser").Select(u => u.Id).OrderBy(i => i.Value).ToList();
            return (sim, stationId, ids);
        }

        /// <summary>A memory whose enemy model holds <paramref name="rocs"/> Roc Riders and <paramref name="windrunners"/> Windrunners, as if seen now.</summary>
        /// <param name="sim">The simulation (for the tick).</param>
        /// <param name="rocs">Roc Riders (3 supply each, Air). Unit: units. Range: 0 upward.</param>
        /// <param name="windrunners">Windrunners (1 supply each, Ground). Unit: units. Range: 0 upward.</param>
        private static AiMemory ModelMemory(Simulation sim, int rocs = 4, int windrunners = 6)
        {
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            memory.EnemyTypes["skai.roc_rider"] = new EnemyTypeEstimate { Count = Fix64.FromInt(rocs), LastSeenTick = sim.Clock.Tick };
            memory.EnemyTypes["skai.windrunner"] = new EnemyTypeEstimate { Count = Fix64.FromInt(windrunners), LastSeenTick = sim.Clock.Tick };
            return memory;
        }

        /// <summary>The Bruiser among <paramref name="ids"/> nearest to the station of the scene (squared distance, ties to the lower ID).</summary>
        private static EntityId NearestTo(Simulation sim, List<EntityId> ids, EntityId station)
        {
            Assert.That(sim.Units.TryGet(station, out Unit? s), Is.True);
            // Best ID and squared distance so far. Unit: squared tiles.
            EntityId best = EntityId.None;
            Fix64 bestSquared = Fix64.Zero;
            foreach (EntityId id in ids)
            {
                Assert.That(sim.Units.TryGet(id, out Unit? u), Is.True);
                Fix64 distance = (u!.Position - s!.Position).LengthSquared();
                if (best == EntityId.None || distance < bestSquared)
                {
                    best = id;
                    bestSquared = distance;
                }
            }
            return best;
        }

        /// <summary>The intents of a decision that name <paramref name="unit"/> as their unit.</summary>
        private static List<AiIntent> About(List<AiIntent> intents, EntityId unit)
        {
            return intents.FindAll(i => i.Unit == unit);
        }

        /// <summary>The RecastUnit intents of a decision.</summary>
        private static List<AiIntent> Recasts(List<AiIntent> intents)
        {
            return intents.FindAll(i => i.Kind == AiIntentKind.RecastUnit);
        }

        /// <summary>Places a unit at a point (internal setter) and returns it.</summary>
        private static void PlaceAt(Simulation sim, EntityId id, string x, string y)
        {
            Assert.That(sim.Units.TryGet(id, out Unit? unit), Is.True);
            unit!.SetPosition(new FixVec2(Fix64.Parse(x), Fix64.Parse(y)));
        }

        /// <summary>A4-1: the layer gap starts rule RC (10 Bruisers and 2 Lancers against a mostly air model), not for a ground model, and the hysteresis holds between 0.15 and 0.05.</summary>
        [Test]
        public void A4_1_HysteresisAndTrigger()
        {
            var scene = RecastScene(10, 2);
            AiMemory memory = ModelMemory(scene.Sim);
            Decide(scene.Sim, RecastProfile(), memory);
            Assert.That(memory.RecastActive, Is.True);
            Assert.That(memory.RecastLayer, Is.EqualTo(MovementLayer.Air));
            var ground = RecastScene(10, 2);
            AiMemory groundMemory = ModelMemory(ground.Sim, 1, 27);
            Decide(ground.Sim, RecastProfile(), groundMemory);
            Assert.That(groundMemory.RecastActive, Is.False, "Air share 0.1");
            // Gap 0.10 (6 Bruisers and 4 Lancers: army share 0.4 against a mix share of 0.5).
            var ten = RecastScene(6, 4);
            AiMemory idle = ModelMemory(ten.Sim);
            Decide(ten.Sim, RecastProfile(), idle);
            Assert.That(idle.RecastActive, Is.False, "gap 0.10 while false");
            AiMemory active = ModelMemory(ten.Sim);
            active.RecastActive = true;
            active.RecastLayer = MovementLayer.Air;
            Decide(ten.Sim, RecastProfile(), active);
            Assert.That(active.RecastActive, Is.True, "gap 0.10 while true");
            // Gap about 0.04 (7 Bruisers and 6 Lancers: army share 0.46).
            var thirteen = RecastScene(7, 6);
            AiMemory falling = ModelMemory(thirteen.Sim);
            falling.RecastActive = true;
            falling.RecastLayer = MovementLayer.Air;
            Decide(thirteen.Sim, RecastProfile(), falling);
            Assert.That(falling.RecastActive, Is.False, "gap 0.04 while true");
        }

        /// <summary>A4-2: the station is built once when the rule is active; not with one standing, building or ordered, with 100 common, in Defend, or with an army supply of 10; and no reservation is added.</summary>
        [Test]
        public void A4_2_StationStep()
        {
            // The Build intents of the station of a decision.
            Func<List<AiIntent>, int> builds = intents => intents.Count(i => i.Kind == AiIntentKind.Build && i.DefinitionId == "earth.shaping_structure");
            var scene = RecastScene(10, 2, station: false, workers: 4);
            Assert.That(builds(Decide(scene.Sim, RecastProfile(), ModelMemory(scene.Sim))), Is.EqualTo(1));
            var building = RecastScene(10, 2, workers: 4);
            Assert.That(building.Sim.Units.TryGet(building.Station, out Unit? under), Is.True);
            under!.SetConstructionTicks(100);
            Assert.That(builds(Decide(building.Sim, RecastProfile(), ModelMemory(building.Sim))), Is.EqualTo(0), "under construction");
            var ordered = RecastScene(10, 2, station: false, workers: 4);
            Assert.That(ordered.Sim.Units.TryGet(ordered.Sim.Units.All.First(u => u.Definition.Id == "earth.quarrier").Id, out Unit? worker), Is.True);
            worker!.SetBuildOrder("earth.shaping_structure", 12, 12, -1);
            Assert.That(builds(Decide(ordered.Sim, RecastProfile(), ModelMemory(ordered.Sim))), Is.EqualTo(0), "a pending build order");
            var poor = RecastScene(10, 2, station: false, workers: 4, common: 100);
            List<string> withRule = Trains(Decide(poor.Sim, RecastProfile(), ModelMemory(poor.Sim)));
            var reference = RecastScene(10, 2, station: false, workers: 4, common: 100);
            Assert.That(builds(Decide(poor.Sim, RecastProfile(), ModelMemory(poor.Sim))), Is.EqualTo(0), "100 common");
            Assert.That(Trains(Decide(reference.Sim, RecastProfile("\"station_max\": 1", "\"station_max\": 0"), ModelMemory(reference.Sim))), Is.EqualTo(withRule), "no reservation is added");
            var defend = RecastScene(10, 2, station: false, workers: 4);
            AiMemory defending = ModelMemory(defend.Sim);
            defending.Stance = AiStance.Defend;
            Assert.That(builds(Decide(defend.Sim, RecastProfile(), defending)), Is.EqualTo(0), "Defend");
            var small = RecastScene(5, 0, station: false, workers: 4);
            Assert.That(builds(Decide(small.Sim, RecastProfile(), ModelMemory(small.Sim))), Is.EqualTo(0), "army supply 10");
        }

        /// <summary>A4-3: the Bruiser nearest the station walks to the stand point and gets no other order; on the next think no second walk and no repeated move.</summary>
        [Test]
        public void A4_3_WalkStartsOnce()
        {
            var scene = RecastScene(10, 2);
            AiMemory memory = ModelMemory(scene.Sim);
            AiProfile profile = RecastProfile();
            EntityId walker = NearestTo(scene.Sim, scene.Bruisers, scene.Station);
            List<AiIntent> first = Decide(scene.Sim, profile, memory);
            List<AiIntent> mine = About(first, walker);
            Assert.That(mine.Count, Is.EqualTo(1), "only the walk's move");
            Assert.That(mine[0].Kind, Is.EqualTo(AiIntentKind.Move));
            Assert.That(mine[0].Point, Is.EqualTo(new FixVec2(Fix64.Parse("25.5"), Fix64.Parse("16.5"))));
            Assert.That(memory.RecastWalks.Keys, Is.EqualTo(new[] { walker }));
            scene.Sim.Submit(mine[0].ToCommand(scene.Sim.Clock.Tick, P0, 1));
            scene.Sim.Step();
            List<AiIntent> second = Decide(scene.Sim, profile, memory);
            Assert.That(About(second, walker), Is.Empty, "same goal, no stance order");
            Assert.That(memory.RecastWalks.Count, Is.EqualTo(1), "no second walk within 5 seconds");
        }

        /// <summary>A4-4: a walker in range recasts; the ledger shrinks by the price (62 rare pays two, 61 rare one); accepted, a Lancer appears 299 ticks after the command tick.</summary>
        [Test]
        public void A4_4_RecastAndLedger()
        {
            var scene = RecastScene(10, 2);
            EntityId walker = scene.Bruisers[0];
            PlaceAt(scene.Sim, walker, "25.5", "16.5");
            AiMemory memory = ModelMemory(scene.Sim);
            memory.RecastWalks[walker] = new AiRecastWalk(scene.Station, "earth.lancer", scene.Sim.Clock.Tick);
            List<AiIntent> recasts = Recasts(Decide(scene.Sim, RecastProfile(), memory));
            Assert.That(recasts.Count, Is.EqualTo(1));
            Assert.That(recasts[0].Unit, Is.EqualTo(walker));
            Assert.That(recasts[0].Target, Is.EqualTo(scene.Station));
            Assert.That(recasts[0].DefinitionId, Is.EqualTo("earth.lancer"));
            Assert.That(memory.RecastWalks.ContainsKey(walker), Is.False, "the walk ended with the recast (another unit may start a new one)");
            // Tick of the command's step. Unit: ticks.
            int commandTick = scene.Sim.Clock.Tick;
            scene.Sim.Submit(recasts[0].ToCommand(commandTick, P0, 1));
            scene.Sim.Step();
            Assert.That(scene.Sim.Events.Current.OfType<CommandRejectedEvent>(), Is.Empty);
            Assert.That(scene.Sim.Events.Current.OfType<UnitRecastEvent>().Count(), Is.EqualTo(1));
            // Tick the new Lancer appeared on, 0 until seen. Unit: ticks.
            int appeared = 0;
            for (int i = 0; i < 400 && appeared == 0; i++)
            {
                scene.Sim.Step();
                foreach (UnitSpawnedEvent spawned in scene.Sim.Events.Current.OfType<UnitSpawnedEvent>())
                {
                    appeared = spawned.DefinitionId == "earth.lancer" ? spawned.Tick : appeared;
                }
            }
            Assert.That(appeared, Is.EqualTo(commandTick + 299));
            // The ledger: two walkers in range, rare stock 62 or 61 (no Forge Ring, so nothing else spends rare).
            foreach (int rare in new[] { 62, 61 })
            {
                var two = RecastScene(10, 2, forges: 0, rare: rare);
                PlaceAt(two.Sim, two.Bruisers[0], "25.5", "16.5");
                PlaceAt(two.Sim, two.Bruisers[1], "27.5", "16.5");
                AiMemory both = ModelMemory(two.Sim);
                both.RecastWalks[two.Bruisers[0]] = new AiRecastWalk(two.Station, "earth.lancer", two.Sim.Clock.Tick);
                both.RecastWalks[two.Bruisers[1]] = new AiRecastWalk(two.Station, "earth.lancer", two.Sim.Clock.Tick);
                Assert.That(Recasts(Decide(two.Sim, RecastProfile(), both)).Count, Is.EqualTo(rare == 62 ? 2 : 1), "rare " + rare);
            }
        }

        /// <summary>A4-5: a visible enemy army unit 9 tiles from the station stops a new walk and drops a walk (the unit is released); at 11 tiles the walk goes on; Defend, Retreat and age drop walks; the attack group is never chosen.</summary>
        [Test]
        public void A4_5_Safety()
        {
            // Walks of the scene's nearest Bruiser, with an enemy Talon at the given x (east of the station at 26.5) and a Sentinel at (33.5, 17.5) that sees it.
            Func<string, AiMemory, Action<AiMemory>?, (List<AiIntent> Intents, AiMemory Memory, EntityId Walker)> run = (enemyX, memory, edit) =>
            {
                var scene = RecastScene(10, 2);
                Spawn(scene.Sim, "earth.sentinel", P0, "33.5", "17.5");
                Spawn(scene.Sim, "skai.talon_archer", P1, enemyX, "17.5");
                EntityId walker = NearestTo(scene.Sim, scene.Bruisers, scene.Station);
                AiMemory m = ModelMemory(scene.Sim);
                edit?.Invoke(m);
                if (memory != null)
                {
                    m.RecastWalks[walker] = new AiRecastWalk(scene.Station, "earth.lancer", scene.Sim.Clock.Tick);
                }
                return (Decide(scene.Sim, RecastProfile(), m), m, walker);
            };
            // 9 tiles from the station: no new walk.
            var near = run("35.5", null!, null);
            Assert.That(near.Memory.RecastWalks, Is.Empty, "no new walk with an enemy 9 tiles from the station");
            // 9 tiles with an existing walk: dropped, the unit gets its stance orders.
            var dropped = run("35.5", new AiMemory(), null);
            Assert.That(dropped.Memory.RecastWalks, Is.Empty, "walk dropped");
            Assert.That(About(dropped.Intents, dropped.Walker), Is.Not.Empty, "released: stance orders");
            // 11 tiles: a new walk starts, and an existing walk goes on.
            var far = run("37.5", null!, null);
            Assert.That(far.Memory.RecastWalks.Count, Is.EqualTo(1), "new walk at 11 tiles");
            var goes = run("37.5", new AiMemory(), null);
            Assert.That(goes.Memory.RecastWalks.ContainsKey(goes.Walker), Is.True, "the existing walk goes on");
            Assert.That(About(goes.Intents, goes.Walker).Count, Is.EqualTo(1));
            // Defend, Retreat: dropped and none started.
            foreach (AiStance stance in new[] { AiStance.Defend, AiStance.Retreat })
            {
                var stanced = run("37.5", new AiMemory(), m => m.Stance = stance);
                Assert.That(stanced.Memory.RecastWalks, Is.Empty, stance.ToString());
            }
            // A walk older than 30 seconds (600 ticks) is dropped.
            var scene = RecastScene(10, 2);
            AiMemory old = ModelMemory(scene.Sim);
            EntityId oldWalker = NearestTo(scene.Sim, scene.Bruisers, scene.Station);
            old.RecastWalks[oldWalker] = new AiRecastWalk(scene.Station, "earth.lancer", scene.Sim.Clock.Tick - 700);
            Decide(scene.Sim, RecastProfile(), old);
            // The unit may start a fresh walk in the same think; the old entry (start tick 700 ticks back) is gone either way.
            Assert.That(old.RecastWalks.TryGetValue(oldWalker, out AiRecastWalk? kept) ? kept.StartTick : scene.Sim.Clock.Tick, Is.EqualTo(scene.Sim.Clock.Tick), "old walk dropped");
            // The attack group is never chosen.
            var grouped = RecastScene(10, 2);
            AiMemory attack = ModelMemory(grouped.Sim);
            EntityId nearest = NearestTo(grouped.Sim, grouped.Bruisers, grouped.Station);
            attack.AttackGroup.Add(nearest);
            Decide(grouped.Sim, RecastProfile(), attack);
            Assert.That(attack.RecastWalks.Count, Is.EqualTo(1));
            Assert.That(attack.RecastWalks.ContainsKey(nearest), Is.False, "the attack group is not a source");
        }

        /// <summary>A4-6: against air, Lancers, Sentinels and a Siege Beast are never sources; with the Lancer a caster the Sentinel is the target.</summary>
        [Test]
        public void A4_6_SourcesAndTargets()
        {
            var scene = RecastScene(0, 2);
            Spawn(scene.Sim, "earth.sentinel", P0, "18", "19");
            for (int i = 0; i < 6; i++)
            {
                Spawn(scene.Sim, "earth.siege_beast", P0, (15 + i).ToString(), "16");
            }
            AiMemory memory = ModelMemory(scene.Sim);
            Decide(scene.Sim, RecastProfile(), memory);
            Assert.That(memory.RecastActive, Is.True);
            Assert.That(memory.RecastWalks, Is.Empty, "Lancers, Sentinels and Siege Beasts are no sources");
            // The shipped Sentinel (value 100) is worth less than a Bruiser (125), so no Bruiser may become one (rule RC throws no value away); the test edit makes the Sentinel cost 150 common so the choice of target shows.
            DataSet dearer = HarnessTestSupport.Load(HarnessTestSupport.CopyData(new[] { new DataEdit("units/earth/sentinel.json", "\"cost_common\": 100,", "\"cost_common\": 150,") }));
            var casters = RecastScene(8, 0, edited: dearer);
            AiMemory caster = ModelMemory(casters.Sim);
            Decide(casters.Sim, RecastProfile("\"earth.sentinel\": 0, \"earth.lancer\": 50", "\"earth.sentinel\": 25, \"earth.lancer\": 50",
                "\"casters\": {", "\"casters\": { \"earth.lancer\": { \"per_army_supply\": 16, \"max\": 2, \"needs\": [] },"), caster);
            Assert.That(caster.RecastWalks.Values.Select(w => w.Into).ToArray(), Is.EqualTo(new[] { "earth.sentinel" }));
        }

        /// <summary>A4-7: payability, supply cap, queue and in-flight limits.</summary>
        [Test]
        public void A4_7_Limits()
        {
            // Walks after one decision with the given scene; the scene has no Forge Ring so nothing else spends.
            Func<int, int, int> walks = (common, rare) =>
            {
                var scene = RecastScene(10, 2, forges: 0, common: common, rare: rare);
                AiMemory memory = ModelMemory(scene.Sim);
                Decide(scene.Sim, RecastProfile(), memory);
                return memory.RecastWalks.Count;
            };
            Assert.That(walks(24, 500), Is.EqualTo(0), "24 common");
            Assert.That(walks(1000, 30), Is.EqualTo(0), "30 rare");
            Assert.That(walks(25, 31), Is.EqualTo(1), "exactly the price");
            // At the supply cap a Bruiser into a Lancer (equal supply) still starts; into a supply-3 Lancer it does not.
            Func<DataSet?, int> atCap = edited =>
            {
                var scene = RecastScene(10, 2, forges: 0, edited: edited);
                // Fill the cap with Bruisers (2 supply) and a Quarrier (1 supply).
                for (int n = 0; n < 40; n++)
                {
                    AiWorldView view = AiWorldView.Build(scene.Sim, P0);
                    int free = view.SupplyCap - view.SupplyUsed;
                    if (free <= 0)
                    {
                        break;
                    }
                    Spawn(scene.Sim, free >= 2 ? "earth.bruiser" : "earth.quarrier", P0, (28 + n % 6).ToString(), (10 + n / 6).ToString());
                }
                AiWorldView full = AiWorldView.Build(scene.Sim, P0);
                Assert.That(full.SupplyUsed, Is.EqualTo(full.SupplyCap));
                AiMemory memory = ModelMemory(scene.Sim);
                Decide(scene.Sim, RecastProfile(), memory);
                return memory.RecastWalks.Count;
            };
            Assert.That(atCap(null), Is.EqualTo(1), "equal supply at the cap");
            string folder = HarnessTestSupport.CopyData(new[] { new DataEdit("units/earth/lancer.json", "\"supply\": 2,", "\"supply\": 3,") });
            Assert.That(atCap(HarnessTestSupport.Load(folder)), Is.EqualTo(0), "a target of higher supply at the cap");
            // The station queue at its length: none.
            var queued = RecastScene(10, 2);
            Assert.That(queued.Sim.Units.TryGet(queued.Station, out Unit? station), Is.True);
            for (int i = 0; i < AiWorldView.Build(queued.Sim, P0).MaxQueueLength; i++)
            {
                station!.EnqueueProduction("earth.lancer", 1000, 0, 0, Fix64.One, TailoringMechanic.MechanicId);
            }
            AiMemory full5 = ModelMemory(queued.Sim);
            // max_in_flight 10, so the five queued entries cannot reach the in-flight limit and the queue-length check is what refuses.
            Decide(queued.Sim, RecastProfile("\"max_in_flight\": 3,", "\"max_in_flight\": 10,"), full5);
            Assert.That(full5.RecastWalks, Is.Empty, "queue full");
            // Three walks in flight: no fourth.
            var flight = RecastScene(10, 2);
            AiMemory three = ModelMemory(flight.Sim);
            for (int i = 0; i < 3; i++)
            {
                three.RecastWalks[flight.Bruisers[i]] = new AiRecastWalk(flight.Station, "earth.lancer", flight.Sim.Clock.Tick);
            }
            Decide(flight.Sim, RecastProfile(), three);
            Assert.That(three.RecastWalks.Count, Is.EqualTo(3), "3 in flight");
        }

        /// <summary>A4-8: a target with an unmet requirement is skipped (the Sentinel is chosen); with no eligible target no walk starts.</summary>
        [Test]
        public void A4_8_Requirements()
        {
            // The Lancer needs a research nobody has; the Sentinel costs 150 common so that a Bruiser (value 125) may become one (see A4-6).
            string folder = HarnessTestSupport.CopyData(new[]
            {
                new DataEdit("units/earth/lancer.json", "\"supply\": 2,", "\"supply\": 2,\n  \"requires\": [\"earth.guardian_plans\"],"),
                new DataEdit("units/earth/sentinel.json", "\"cost_common\": 100,", "\"cost_common\": 150,"),
            });
            DataSet edited = HarnessTestSupport.Load(folder);
            var withSentinel = RecastScene(8, 0, edited: edited);
            AiMemory memory = ModelMemory(withSentinel.Sim);
            Decide(withSentinel.Sim, RecastProfile("\"earth.sentinel\": 0, \"earth.lancer\": 50", "\"earth.sentinel\": 25, \"earth.lancer\": 50"), memory);
            Assert.That(memory.RecastWalks.Values.Select(w => w.Into).ToArray(), Is.EqualTo(new[] { "earth.sentinel" }), "active " + memory.RecastActive + " layer " + memory.RecastLayer + " last " + memory.LastRecastOrderTick);
            var none = RecastScene(8, 0, edited: edited);
            AiMemory empty = ModelMemory(none.Sim);
            Decide(none.Sim, RecastProfile(), empty);
            Assert.That(empty.RecastWalks, Is.Empty, "no eligible target");
        }

        /// <summary>A4-9: in the traced earth_vs_water game no recast and no Shaping Structure; in earth_vs_skai at least one Shaping Structure completes and one recast is issued, none rejected.</summary>
        [Test]
        public void A4_9_TracedGames()
        {
            // The reasons a recast_unit can be refused with.
            const string Reasons = "(unknown_unit|not_owner|not_recastable|no_station|under_construction|cannot_recast_into|missing_prerequisite|out_of_range|queue_full|insufficient_resources|supply_cap)";
            string water = PlayEarth("earth_vs_water");
            Assert.That(Sum(water, "cmds", "recast_unit"), Is.EqualTo(0));
            Assert.That(EarthLines(water), Does.Not.Contain("earth.shaping_structure"));
            string skai = PlayEarth("earth_vs_skai");
            Assert.That(EarthLines(skai), Does.Contain("earth.shaping_structure"), "a Shaping Structure is built");
            Assert.That(Sum(skai, "cmds", "recast_unit"), Is.GreaterThan(0));
            Assert.That(EarthLines(skai), Does.Not.Match("rejected=\\S*" + Reasons));
        }

        // ---- Package A5: the three Earth openings and the Earth regression pins ----

        /// <summary>A5-1: the three Earth openings load with the values of section 5, and over 48 seeds each is drawn at least once.</summary>
        [Test]
        public void A5_1_OpeningsLoadAndAreDrawn()
        {
            AiFactionPlan plan = Shipped.RequireFaction("earth");
            Assert.That(plan.Openings.Select(o => o.Id + "=" + o.Weight), Is.EqualTo(new[] { "earth_standard=70", "earth_guardian_line=0", "earth_siege=30" }));
            // Expected rows: composition (Bruiser, Sentinel, Lancer, Guardian, Siege Beast), handover, expand, early, attack army, attack minimum.
            int[][] rows = { new[] { 55, 5, 5, 0, 0, 300, 240, 0, 8, 14 }, new[] { 50, 5, 10, 10, 0, 420, 240, 0, 12, 18 }, new[] { 45, 5, 10, 0, 10, 480, 240, 0, 16, 24 } };
            string[] units = { "earth.bruiser", "earth.sentinel", "earth.lancer", "earth.guardian", "earth.siege_beast" };
            for (int i = 0; i < 3; i++)
            {
                AiOpening opening = plan.Openings[i];
                for (int u = 0; u < 5; u++)
                {
                    Assert.That(opening.Composition[units[u]], Is.EqualTo(rows[i][u]), opening.Id + " " + units[u]);
                }
                Assert.That(opening.HandoverSeconds, Is.EqualTo(rows[i][5]), opening.Id);
                Assert.That(opening.ExpandAtSeconds, Is.EqualTo(Fix64.FromInt(rows[i][6])), opening.Id);
                Assert.That(opening.EarlyExpansionSeconds, Is.EqualTo(Fix64.FromInt(rows[i][7])), opening.Id);
                Assert.That(opening.AttackArmySupply, Is.EqualTo(rows[i][8]), opening.Id);
                Assert.That(opening.AttackMinSupply, Is.EqualTo(rows[i][9]), opening.Id);
            }
            // Build orders as (structure, count, supply) text.
            Func<AiOpening, string> order = o => string.Join(";", o.BuildOrder.Select(s => s.StructureId + "," + s.Count + "," + s.AtSupplyUsed));
            Assert.That(order(plan.Openings[0]), Is.EqualTo("earth.forge_ring,1,0;earth.column_cluster,1,6;earth.forge_ring,2,12;earth.gravity_spire,1,12;earth.column_cluster,2,16"));
            Assert.That(order(plan.Openings[1]), Is.EqualTo(order(plan.Openings[0])));
            Assert.That(order(plan.Openings[2]), Is.EqualTo("earth.forge_ring,1,0;earth.column_cluster,1,6;earth.forge_ring,2,12;earth.gravity_spire,1,12;earth.resonance_vault,1,16;earth.column_cluster,2,18"));
            // Openings drawn over seeds 1 to 48.
            SortedSet<string> drawn = new SortedSet<string>(StringComparer.Ordinal);
            // Seed. Range: 1 to 48.
            for (ulong seed = 1; seed <= 48; seed++)
            {
                drawn.Add(AiVariety.Create(Shipped, plan, seed, 20).OpeningId);
            }
            Assert.That(drawn, Is.EqualTo(new[] { "earth_siege", "earth_standard" }), "earth_guardian_line has weight 0 (P-011) and is never drawn");
        }

        /// <summary>Plays an earth_vs_water game (seed 20261026, both sides aggressive_s5, the Earth side with <paramref name="opening"/> forced) with a summary observer, for <paramref name="seconds"/> seconds.</summary>
        /// <param name="opening">An Earth opening ID.</param>
        /// <param name="seconds">Time limit. Unit: seconds. Range: 300 to 2400.</param>
        private static GameRecord PlayForced(string opening, int seconds)
        {
            AiProfile forced = AiProfile.FromDataSet(Data, "aggressive_s5").WithForcedOpenings(new Dictionary<string, string> { ["earth"] = opening });
            return GameRunner.Play(Data, "prototype_1v1", "earth_vs_water", 0, 20261026UL, forced, AiProfile.FromDataSet(Data, "aggressive_s5"), "aggressive_s5", "aggressive_s5", seconds, null, -1, -1, string.Empty,
                new SummaryObserver(60, new[] { seconds }));
        }

        /// <summary>A5-2: with earth_siege forced, a 900 s earth_vs_water game completes the Resonance Vault and the Siege Beast research (queued, then 45 s).</summary>
        [Test]
        public void A5_2_SiegeOpeningBuildsTheVaultAndQueuesResearch()
        {
            GameRecord game = PlayForced("earth_siege", 900);
            Assert.That(game.Opening0, Is.EqualTo("earth_siege"));
            Assert.That(game.Summary0!.Completed.GetValueOrDefault("earth.resonance_vault"), Is.GreaterThanOrEqualTo(1));
            Assert.That(game.Summary0.Completed.GetValueOrDefault("earth.siege_beast_plans"), Is.GreaterThanOrEqualTo(1));
        }

        /// <summary>A5-3: with earth_guardian_line forced, the Guardian Plans research is queued before 420 s (it completes within its 30 s of research after that).</summary>
        [Test]
        public void A5_3_GuardianLineQueuesThePlans()
        {
            GameRecord game = PlayForced("earth_guardian_line", 600);
            Assert.That(game.Opening0, Is.EqualTo("earth_guardian_line"));
            Assert.That(game.Summary0!.FirstTick.ContainsKey("earth.guardian_plans"), Is.True);
            // Latest completion tick that still means queued before 420 s: 420 s plus the 30 s of research, at 20 ticks per second. Unit: ticks.
            Assert.That(game.Summary0.FirstTick["earth.guardian_plans"], Is.LessThanOrEqualTo((420 + 30) * 20));
        }

        /// <summary>Pinned traced games (A5-4): matchup, state hash, end tick, play signature. Set once at the end of package A5 from the rules as built, after Fire F1 re-pinned the content digest (before F1 the hashes were 753b0d9a9d531b49 and 7cd0a1bf3154ff09 with the same end ticks and signatures).</summary>
        private static readonly string[][] EarthPins =
        {
            // Re-pinned for P-010 (scorch_burn_damage 1 to 2 and its comment change the content digest): hash only; end tick, winner and play signature unchanged (compared against origin/main data, reports/p010_scorch).
            // Re-pinned for P-009 and P-011 (tower values, tower build-order steps, kite factor, Earth caster and opening weights): play changed: old hash f148a20c145db52a, end tick 10834, signature 509253faa4c144e6, winner slot 1; new end tick 8745, winner slot 1 (compared against origin/main data, reports/p009_p011).
            // Re-pinned for P-012 (burnout_doused_by_damage_type in the content digest, Fire hash and hook list grow): hash only; end tick, winner and play signature unchanged (compared against origin/main data).
            // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026): the new fire.json key scorch_source_boil_depth_per_hit and its comment change the tuning digest of every game; hash only, end tick, winner and play signature unchanged (compared against a tree with only that key added). Old value fe9bf0bf02c46851.
            // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
            new[] { "earth_vs_skai", "ff3adb1a7d5e0949", "8745", "af4d8754d77f1ded" },
            // Re-pinned for P-010 (scorch_burn_damage 1 to 2 and its comment change the content digest): hash only; end tick, winner and play signature unchanged (compared against origin/main data, reports/p010_scorch).
            // Re-pinned for P-009 and P-011 (tower values, tower build-order steps, kite factor, Earth caster and opening weights): play changed: old hash 8433f5d4c0a4f268, end tick 12934, signature f295310adc06d55e, winner slot 1; new end tick 10599, winner slot 1 (compared against origin/main data, reports/p009_p011).
            // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026; a water game, so the flood itself moved: flow bands, release tile, raised-ground routing; fire.json also gains scorch_source_boil_depth_per_hit): end tick 10599 unchanged, hash and play signature moved. Old hash 8e4d9ba818b07215, old signature 14d911ca277b4c7e (a tree with only the new fire.json key gives hash fb377209aea1156c and the old signature).
            // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
            new[] { "earth_vs_water", "63e5734f9c9299d6", "10599", "089a1cbba667c4ba" },
        };

        /// <summary>A5-4: the traced earth_vs_skai and earth_vs_water games (seed 20261026, 2400 s) keep the hash, end tick and play signature recorded after A5. These games moved on purpose with ai_earth_abilities.md (Raise Ground, recasting, casters, openings).</summary>
        [Test]
        public void A5_4_EarthRegressionPins([Values(0, 1)] int row)
        {
            string[] pin = EarthPins[row];
            GameRecord game = GameRunner.Play(Data, "prototype_1v1", pin[0], 0, 20261026UL, "aggressive_s5", "aggressive_s5", 2400);
            // Hash, end tick and play signature of this run.
            string actual = game.StateHash.ToString("x16") + "/" + game.EndTick + "/" + game.PlaySignature.ToString("x16");
            Assert.That(actual, Is.EqualTo(pin[1] + "/" + pin[2] + "/" + pin[3]), pin[0]);
        }

        /// <summary>A4-10: the same view and memory twice give the same intents (with a walk started and one in range).</summary>
        [Test]
        public void A4_10_Deterministic()
        {
            var scene = RecastScene(10, 2);
            Func<List<AiIntent>> decide = () => Decide(scene.Sim, RecastProfile(), ModelMemory(scene.Sim));
            Assert.That(decide().Select(Text), Is.EqualTo(decide().Select(Text)));
        }
    }
}
