// rts/tests/Sim.Tests/Earth/RecastIntegrationTests.cs
// Acceptance tests R-7 (codec and script reader), R-8 (harness ledger and trace) and R-9 (AI intel and campaign counting) of rts/docs/specs/earth_faction.md (package E3). Part of
// Rts.Sim.Tests. Scene: shipped data on greybox_1v1, player 0 Skai, player 1 Earth; a complete Shaping Structure (entity 1) at (30.5, 30.5) and an Earth Sentinel (entity 2) at
// (32.5, 30.5) spawned on tick 0; the Earth player holds the 200 common of the start, enough for the 56 common Sentinel-to-Bruiser recast (400 ticks to run the entry: 340).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Rts.Ai;
using Rts.Campaign;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Commands.Codec;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Earth;
using Rts.Sim.Teams;
using Rts.Sim.Tests.Campaign;
using Rts.Sim.Tests.Data;
using Rts.Tools.BalanceHarness;

namespace Rts.Sim.Tests.Earth
{
    /// <summary>Recasting seen from the codec, the script reader, the harness, the AI and the campaign layer.</summary>
    [TestFixture]
    public sealed class RecastIntegrationTests
    {
        /// <summary>The Skai player (slot 0).</summary>
        private static readonly PlayerId Skai = new PlayerId(0);

        /// <summary>The Earth player (slot 1).</summary>
        private static readonly PlayerId Earth = new PlayerId(1);

        /// <summary>Sequence number of the next test command. Unit: count. Range: 1 upward.</summary>
        private static uint _sequence = 5000;

        /// <summary>A started simulation with the scene of the file header, stepped one tick (tick 0 ran); the station is entity 1 and the Sentinel entity 2.</summary>
        /// <param name="watcher">True to add a Skai Windrunner at (26.5, 30.5) that sees the Sentinel (entity 3).</param>
        private static Simulation Scene(bool watcher = false)
        {
            DataSet data = TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(Skai, new TeamId(0), "skai", "Skai"),
                new PlayerSetup(Earth, new TeamId(1), "earth", "Earth"),
            };
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, data.RequireMap("greybox_1v1")));
            sim.Start();
            sim.Submit(new SpawnUnitCommand(0, PlayerId.None, 0, "earth.shaping_structure", Earth, new FixVec2(Fix64.Parse("30.5"), Fix64.Parse("30.5"))));
            sim.Submit(new SpawnUnitCommand(0, PlayerId.None, 1, "earth.sentinel", Earth, new FixVec2(Fix64.Parse("32.5"), Fix64.Parse("30.5"))));
            if (watcher)
            {
                sim.Submit(new SpawnUnitCommand(0, PlayerId.None, 2, "skai.windrunner", Skai, new FixVec2(Fix64.Parse("26.5"), Fix64.Parse("30.5"))));
            }
            sim.Step();
            return sim;
        }

        /// <summary>The Earth recast command of the scene (Sentinel into Bruiser) for the current tick.</summary>
        private static RecastUnitCommand RecastBruiser(Simulation sim)
        {
            return new RecastUnitCommand(sim.Clock.Tick, Earth, _sequence++, new EntityId(2), new EntityId(1), "earth.bruiser");
        }

        /// <summary>R-7 (a): a recast command survives the codec: kind, payload, and every field.</summary>
        [Test]
        public void R7_CodecRoundTrip()
        {
            CommandCodecRegistry registry = BuiltInMechanics.CreateCodecRegistry();
            RecastUnitCommand original = new RecastUnitCommand(12, Earth, 3, new EntityId(77), new EntityId(78), "earth.lancer");
            Assert.That(registry.Contains("recast_unit"), Is.True);
            byte[] payload = registry.EncodePayload(original);
            RecastUnitCommand copy = (RecastUnitCommand)registry.DecodePayload("recast_unit", 12, Earth, 3, payload);
            Assert.That((copy.Tick, copy.Issuer, copy.Sequence, copy.Unit, copy.Station, copy.Into), Is.EqualTo((12, Earth, 3u, new EntityId(77), new EntityId(78), "earth.lancer")));
            // The core registry alone does not know it (the core names no faction).
            CommandCodecRegistry core = new CommandCodecRegistry();
            CoreCommandCodecs.RegisterAll(core);
            Assert.That(core.Contains("recast_unit"), Is.False);
        }

        /// <summary>R-7 (b): the script reader builds the command; unknown keys and missing keys are rejected naming the file.</summary>
        [Test]
        public void R7_ScriptReaderAndUnknownKeys()
        {
            // A script with one recast_unit command.
            string good = "{ \"$schema_version\": 1, \"seed\": 1, \"ticks\": 10, \"map\": \"greybox_1v1\", \"players\": [ { \"id\": 0, \"team\": 0, \"faction\": \"earth\", \"name\": \"E\" } ], \"commands\": ["
                + " { \"tick\": 3, \"issuer\": 0, \"sequence\": 0, \"type\": \"recast_unit\", \"unit\": 2, \"station\": 1, \"into\": \"earth.bruiser\" } ] }";
            CommandScript script = CommandScript.Parse(good, "test_script.json", BuiltInMechanics.ScriptParsers);
            RecastUnitCommand command = (RecastUnitCommand)script.Commands.Single();
            Assert.That((command.Tick, command.Unit, command.Station, command.Into), Is.EqualTo((3, new EntityId(2), new EntityId(1), "earth.bruiser")));
            DataValidationException unknown = Expect.Throws<DataValidationException>(() => CommandScript.Parse(good.Replace("\"into\"", "\"flavour\": 1, \"into\""), "test_script.json", BuiltInMechanics.ScriptParsers));
            Assert.That(unknown.Message, Does.Contain("flavour"));
            DataValidationException missing = Expect.Throws<DataValidationException>(() => CommandScript.Parse(good.Replace("\"station\": 1, ", string.Empty), "test_script.json", BuiltInMechanics.ScriptParsers));
            Assert.That(missing.Message, Does.Contain("station"));
            // Without the built-in parsers the type is unknown.
            Expect.Throws<DataValidationException>(() => CommandScript.Parse(good, "test_script.json"));
            // The parsers stay sorted by type, ordinal.
            List<string> types = BuiltInMechanics.ScriptParsers.Select(p => p.Type).ToList();
            Assert.That(types, Is.EqualTo(types.OrderBy(t => t, System.StringComparer.Ordinal).ToList()));
        }

        /// <summary>Steps a scene with a recast on its first tick through both harness observers and returns the Earth summary and the trace text.</summary>
        /// <param name="cancelAtTick">Tick to cancel the recast entry on, or -1 for no cancel.</param>
        /// <param name="ticks">Ticks to run. Unit: ticks.</param>
        /// <param name="trace">Receives the trace text.</param>
        private static GameSummary RunObserved(int cancelAtTick, int ticks, out string trace)
        {
            Simulation sim = Scene();
            StringWriter text = new StringWriter();
            GameTrace gameTrace = new GameTrace(text, 30);
            gameTrace.Begin(sim, "recast test");
            SummaryObserver summary = new SummaryObserver(30, new[] { 60 });
            summary.Begin(sim);
            sim.Submit(RecastBruiser(sim));
            for (int i = 0; i < ticks; i++)
            {
                if (sim.Clock.Tick == cancelAtTick)
                {
                    sim.Submit(new CancelProductionCommand(sim.Clock.Tick, Earth, _sequence++, new EntityId(1), 0, "earth.bruiser"));
                }
                sim.Step();
                gameTrace.AfterStep(sim);
                summary.AfterStep(sim);
            }
            gameTrace.Finish(sim, MatchOutcome.Evaluate(sim.Players), sim.Clock.Tick - 1, 60);
            trace = text.ToString();
            return summary.Finish(sim.Clock.Tick - 1)[1];
        }

        /// <summary>R-8 (a): a game with one recast: the ledger and the trace both charge the 56 common, no loss is recorded, and the Bruiser is not a trained unit.</summary>
        [Test]
        public void R8_HarnessChargesTheRecastAndCountsNoLossOrTraining()
        {
            GameSummary earth = RunObserved(-1, 400, out string trace);
            Assert.That((earth.SpentCommon, earth.SpentRare), Is.EqualTo((56, 0)));
            Assert.That(earth.Trained, Is.Empty, "the Bruiser a recast produced is not a trained unit");
            Assert.That(trace, Does.Contain("spent=56c/0r"));
            // Both players' totals show no unit trained and no unit lost.
            // Both players' totals read "trained=-" and "lost=-": nothing trained, nothing lost (the old Sentinel's removal is not a loss).
            Assert.That(System.Text.RegularExpressions.Regex.Matches(trace, "  trained=-\n").Count, Is.EqualTo(2));
            Assert.That(System.Text.RegularExpressions.Regex.Matches(trace, "  lost=-\n").Count, Is.EqualTo(2));
        }

        /// <summary>R-8 (b): with the recast cancelled the net spend is 0 in the ledger and in the trace.</summary>
        [Test]
        public void R8_CancelledRecastNetsToZero()
        {
            GameSummary earth = RunObserved(5, 60, out string trace);
            Assert.That((earth.SpentCommon, earth.SpentRare), Is.EqualTo((0, 0)));
            Assert.That(trace, Does.Not.Contain("spent=56c"));
            Assert.That(trace, Does.Not.Contain("earth.sentinel(recast)"));
        }

        /// <summary>R-9 (a): after an enemy recast the AI's known-enemy count is unchanged once the new unit is seen: the removed Sentinel is subtracted and the Bruiser counted.</summary>
        [Test]
        public void R9_AiIntelDropsARecastEnemyOnce()
        {
            Simulation sim = Scene(true);
            AiProfile profile = AiProfile.FromDataSet(TestData.LoadAll(), "aggressive_s5");
            SkirmishAiController controller = new SkirmishAiController(Skai, profile);
            controller.OnMatchStart(sim);
            DiscardSink sink = new DiscardSink(sim);
            // Think once on a think tick so the enemy Sentinel is in the model.
            while (!controller.IsThinkTick(sim.Clock.Tick))
            {
                sim.Step();
            }
            controller.Think(sim, sink);
            sim.Step();
            Assert.That(controller.Memory.LastVisibleEnemyTypes.Values, Does.Contain("earth.sentinel"), "the Windrunner sees the Sentinel");
            // Total enemy army the model holds. Unit: units.
            Fix64 Known() => controller.Memory.EnemyTypes.Values.Aggregate(Fix64.Zero, (sum, e) => sum + e.Count);
            Assert.That(Known(), Is.EqualTo(Fix64.One));
            sim.Submit(RecastBruiser(sim));
            // Every tick the AI reads the events, as a host does; the model updates on think ticks.
            bool seenRemoval = false;
            for (int i = 0; i < 420; i++)
            {
                controller.Think(sim, sink);
                seenRemoval |= controller.Memory.PendingEnemyKills.Contains(new EntityId(2));
                sim.Step();
            }
            controller.Think(sim, sink);
            Assert.That(seenRemoval, Is.True, "the recast removal is read as an enemy leaving, so the model can subtract it");
            Assert.That(controller.Memory.LastVisibleEnemyTypes.Values, Does.Contain("earth.bruiser"), "the new unit is seen");
            Assert.That(controller.Memory.EnemyTypes["earth.sentinel"].Count, Is.EqualTo(Fix64.Zero));
            Assert.That(Known(), Is.EqualTo(Fix64.One), "one enemy before, one after: not counted twice");
        }

        /// <summary>A command sink that drops everything, so the AI's own units do nothing in the scene.</summary>
        private sealed class DiscardSink : ICommandSink
        {
            /// <summary>The simulation whose tick is reported.</summary>
            private readonly Simulation _sim;

            /// <summary>Builds the sink.</summary>
            public DiscardSink(Simulation sim)
            {
                _sim = sim;
            }

            /// <summary>The current tick. Unit: ticks.</summary>
            public int ScheduleTick => _sim.Clock.Tick;

            /// <summary>Drops the command.</summary>
            public void Submit(Command command)
            {
            }
        }

        /// <summary>R-9 (b): a campaign "units trained" objective does not count the unit a recast produced, and does count one a Forge Ring trains.</summary>
        [Test]
        public void R9_CampaignDoesNotCountARecast()
        {
            string players = "[ { \"id\": 0, \"team\": 0, \"faction\": \"skai\", \"name\": \"A\", \"controller\": \"human\" },"
                + " { \"id\": 1, \"team\": 1, \"faction\": \"earth\", \"name\": \"B\", \"controller\": \"human\" } ]";
            string setup = "[ { \"type\": \"spawn_unit\", \"definition\": \"skai.great_aerie\", \"owner\": 0, \"x\": \"7\", \"y\": \"7\" },"
                + " { \"type\": \"spawn_unit\", \"definition\": \"earth.shaping_structure\", \"owner\": 1, \"x\": \"30.5\", \"y\": \"30.5\" },"
                + " { \"type\": \"spawn_unit\", \"definition\": \"earth.sentinel\", \"owner\": 1, \"x\": \"32.5\", \"y\": \"30.5\" },"
                + " { \"type\": \"spawn_unit\", \"definition\": \"earth.forge_ring\", \"owner\": 1, \"x\": \"46.5\", \"y\": \"46.5\" } ]";
            string objectives = "[ { \"id\": \"recast_counts\", \"text\": \"Bruiser trained.\", \"requires\": [], \"complete_when\": { \"type\": \"event_count\", \"event\": \"unit_trained\", \"owner\": 1, \"definition\": \"earth.bruiser\", \"min_count\": 1 } },"
                + " { \"id\": \"train_counts\", \"text\": \"Sentinel trained.\", \"requires\": [], \"complete_when\": { \"type\": \"event_count\", \"event\": \"unit_trained\", \"owner\": 1, \"definition\": \"earth.sentinel\", \"min_count\": 1 } } ]";
            MissionDefinition mission = CampaignTestSupport.Parse(CampaignTestSupport.Mission("recast_count", objectives, "[]", "train_counts", string.Empty, 900, false, players, setup), "recast_count");
            // Whether the Bruiser appeared by a recast, and whether the objectives completed at the end.
            bool bruiser = false;
            CampaignTestSupport.Drive(mission, null, 600, (tick, sim, runner) =>
            {
                if (tick == 1)
                {
                    sim.Submit(new RecastUnitCommand(1, Earth, 1, new EntityId(3), new EntityId(2), "earth.bruiser"));
                    sim.Submit(new TrainUnitCommand(1, Earth, 2, new EntityId(4), "earth.sentinel"));
                }
            }, (tick, sim, runner) =>
            {
                bruiser |= sim.Events.Current.OfType<UnitTrainedEvent>().Any(e => e.DefinitionId == "earth.bruiser" && e.Origin == "tailoring");
            }, out MissionRunner finished);
            Assert.That(bruiser, Is.True, "the recast produced a Bruiser");
            ObjectiveStatus Status(string id) => finished.Objectives.Single(o => o.Definition.Id == id).Status;
            Assert.That(Status("recast_counts"), Is.Not.EqualTo(ObjectiveStatus.Completed), "a recast is not a trained unit");
            Assert.That(Status("train_counts"), Is.EqualTo(ObjectiveStatus.Completed), "a Forge Ring's Sentinel is");
        }
    }
}
