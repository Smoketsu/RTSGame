// rts/tests/Sim.Tests/Ai/SkirmishAiTests.cs
// Tests for the Phase 1 skirmish AI (rts/src/Ai, spec rts/docs/specs/skirmish_ai.md section 7): the AI generator seed, hands off
// the simulation, think cadence, the opening (gather and train within the first second), placement of the first structure,
// composition by largest deficit, the attack trigger, retreat and regroup, defence, never acting on enemies the team cannot see,
// profile validation with file-and-field errors and the loader's ai/ route, a 2000-tick AI-versus-AI match on the test economy
// map with no rejected command, and the Phase 1 exit test: two full runs of rts/data/scripts/ai_vs_ai.json on greybox_1v1 give
// identical hashes and a decided outcome within the script's tick limit. Part of Rts.Sim.Tests. Test code only (may use System.IO).
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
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
using Rts.Sim.Units;

namespace Rts.Sim.Tests.Ai
{
    /// <summary>Skirmish AI behaviour and determinism.</summary>
    [TestFixture]
    public class SkirmishAiTests
    {
        /// <summary>Player slot 0 (Skai in the greybox scenarios).</summary>
        private static readonly PlayerId P0 = new PlayerId(0);

        /// <summary>Player slot 1 (Water in the greybox scenarios).</summary>
        private static readonly PlayerId P1 = new PlayerId(1);

        /// <summary>The Skai start spawn on greybox_1v1 is (8, 8); the Water one, the attack target here, is (56, 56). Unit: tiles.</summary>
        private static readonly FixVec2 WaterSpawn = FixVec2.FromInts(56, 56);

        /// <summary>The real data folder, loaded once.</summary>
        private static DataSet? _data;

        /// <summary>The shipped data set (every file under rts/data).</summary>
        private static DataSet Data => _data ??= TestData.LoadAll();

        /// <summary>Next script sequence number for spawn commands. Unit: counter. Range: 0 upward.</summary>
        private uint _scriptSequence;

        // ---------------------------------------------------------------- helpers

        /// <summary>Text of a shipped AI profile file.</summary>
        private static string ProfileText(string id)
        {
            return File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", id + ".json"));
        }

        /// <summary>A shipped profile with text edits applied (each old text must occur once).</summary>
        private static AiProfile EditedProfile(string id, params string[] oldNewPairs)
        {
            // The file text being edited.
            string text = ProfileText(id);
            // Index into the old/new pairs. Range: even numbers from 0.
            for (int i = 0; i < oldNewPairs.Length; i += 2)
            {
                Assert.That(text.Contains(oldNewPairs[i]), Is.True, "profile text should contain " + oldNewPairs[i]);
                text = text.Replace(oldNewPairs[i], oldNewPairs[i + 1]);
            }
            return AiProfile.Parse(text, "ai/" + id + ".json", Data.Content);
        }

        /// <summary>The aggressive profile's numbers with <paramref name="factionsJson"/> as its factions object, validated against <paramref name="content"/>.</summary>
        private static AiProfile WithFactions(string factionsJson, ContentCatalog content)
        {
            // The shipped text and the start of its factions object.
            string text = ProfileText("aggressive");
            // Index where the factions object starts in the shipped text.
            int start = text.IndexOf("\"factions\": {", StringComparison.Ordinal);
            return AiProfile.Parse(text.Substring(0, start) + "\"factions\": " + factionsJson + " }", "ai/aggressive.json", content);
        }

        /// <summary>A plan object for the in-code test faction (TestWorld.Catalog): worker, barracks, runners.</summary>
        private const string TestFactionPlan = "{ \"test\": { \"worker_unit\": \"test.worker\", \"supply_building\": \"test.barracks\", "
            + "\"build_order\": [ { \"structure\": \"test.barracks\", \"count\": 2, \"at_supply_used\": 0 } ], \"composition\": { \"test.runner\": 1 }, "
            + "\"attack_tide_min\": 0, \"attack_tide_max\": 1, \"attack_tide_override_supply\": 20, \"cycle_preference\": [], \"openings\": [], \"support_units\": {}, \"support_needs\": {} } }";

        /// <summary>The aggressive profile with no jitter and no staging, so thresholds and targets are exact.</summary>
        private static AiProfile ExactAggressive(params string[] extra)
        {
            // Text edits: no jitter, no staging, then the caller's extra pairs.
            List<string> pairs = new List<string> { "\"attack_supply_jitter\": 2", "\"attack_supply_jitter\": 0", "\"stage_distance_tiles\": 14", "\"stage_distance_tiles\": 0" };
            pairs.AddRange(extra);
            return EditedProfile("aggressive", pairs.ToArray());
        }

        /// <summary>A started greybox_1v1 simulation (Skai slot 0, Water slot 1, real data) with nothing spawned yet.</summary>
        private static Simulation Greybox(ulong seed = 1234)
        {
            // The two player slots of the match.
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(P0, new TeamId(0), "skai", "Skai"),
                new PlayerSetup(P1, new TeamId(1), "water", "Water"),
            };
            // The simulation under test.
            Simulation sim = new Simulation(new SimulationConfig(Data.CreateMatchSettings(seed), Data.Content, players,
                BuiltInMechanics.CreateRegistry(), Data.Tuning, Data.RequireMap("greybox_1v1")));
            sim.Start();
            return sim;
        }

        /// <summary>Spawns a unit through a script command on the next step and steps once; returns its ID.</summary>
        private EntityId Spawn(Simulation sim, string definition, PlayerId owner, string x, string y)
        {
            sim.Submit(new SpawnUnitCommand(sim.Clock.Tick, PlayerId.None, _scriptSequence++, definition, owner, new FixVec2(Fix64.Parse(x), Fix64.Parse(y))));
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

        /// <summary>Greybox with both HQs Rooted (Skai at (7, 7), Water at (57, 57)), no workers.</summary>
        private Simulation GreyboxWithHqs()
        {
            // The simulation under test.
            Simulation sim = Greybox();
            Spawn(sim, "skai.great_aerie", P0, "7", "7");
            Spawn(sim, "water.grand_shell", P1, "57", "57");
            return sim;
        }

        /// <summary>Steps (with no commands) until <paramref name="controller"/> thinks on the current tick, then thinks into a list.</summary>
        private static List<Command> ThinkNow(Simulation sim, SkirmishAiController controller)
        {
            if (controller.Rng == null)
            {
                controller.OnMatchStart(sim);
            }
            while (!controller.IsThinkTick(sim.Clock.Tick))
            {
                sim.Step();
            }
            // Collects (or submits) the controller's commands.
            ListCommandSink sink = new ListCommandSink(sim.Clock.Tick);
            controller.Think(sim, sink);
            return sink.Commands;
        }

        /// <summary>The commands of type T among <paramref name="commands"/>, in order.</summary>
        private static List<T> OfType<T>(List<Command> commands) where T : Command
        {
            // Matching commands in order.
            List<T> found = new List<T>();
            foreach (Command command in commands)
            {
                if (command is T match)
                {
                    found.Add(match);
                }
            }
            return found;
        }

        /// <summary>Puts every mobile non-worker unit of P0 into the attack group of <paramref name="memory"/> (for tests that set the Attack stance by hand).</summary>
        private static void AddAllArmyToGroup(Simulation sim, AiMemory memory)
        {
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.Owner == P0 && unit.Definition.Hq == null && unit.Definition.Economy.FootprintTiles <= 0 && !unit.Definition.Economy.CanGather)
                {
                    memory.AttackGroup.Add(unit.Id);
                }
            }
        }

        /// <summary>Result of one AI-controlled run.</summary>
        private sealed class RunResult
        {
            /// <summary>Every StateHashedEvent hash in order.</summary>
            public List<ulong> Hashes { get; } = new List<ulong>();

            /// <summary>Rejections of AI-issued commands, as "tick kind reason".</summary>
            public List<string> Rejections { get; } = new List<string>();

            /// <summary>build_structure commands naming a wall definition (is_wall), as "tick definition"; the AI never builds walls (walls_and_tech.md W-14).</summary>
            public List<string> WallBuilds { get; } = new List<string>();

            /// <summary>build_structure commands naming a gate definition (is_gate) and every build_wall_line, as "tick definition"; the AI issues neither (walls_and_tech.md G-14, D-14).</summary>
            public List<string> GateOrLineBuilds { get; } = new List<string>();

            /// <summary>train_unit commands naming a research item or a unit that requires one, as "tick definition"; the AI never researches in R1 (research_and_unlocks.md R-17b).</summary>
            public List<string> ResearchGated { get; } = new List<string>();

            /// <summary>Violations of the vision rule found while the AIs played.</summary>
            public List<string> VisionViolations { get; } = new List<string>();

            /// <summary>Outcome after the last step.</summary>
            public MatchOutcome? Outcome { get; set; }

            /// <summary>Last tick stepped. Unit: ticks.</summary>
            public int LastTick { get; set; } = -1;

            /// <summary>Final state hash.</summary>
            public ulong FinalHash { get; set; }

            /// <summary>Commands the AIs submitted, all players together.</summary>
            public int CommandCount { get; set; }
        }

        /// <summary>
        /// Runs a started simulation with AI controllers the way the harness does (think in ascending slot order, then step) until
        /// the outcome is decided or <paramref name="maxTicks"/> ticks have run. Checks every AI command against the vision rule:
        /// an attack_unit target must be visible to the issuer's team, and an attack-move or move goal must be on a tile the team has
        /// explored or be a map spawn (public knowledge).
        /// </summary>
        private static RunResult RunAi(Simulation sim, List<SkirmishAiController> controllers, int maxTicks)
        {
            // What the run produced.
            RunResult result = new RunResult();
            foreach (SkirmishAiController controller in controllers)
            {
                controller.OnMatchStart(sim);
            }
            // Controllers in ascending player order.
            controllers.Sort((a, b) => a.Player.CompareTo(b.Player));
            // Loop counter. Unit: ticks or repetitions.
            for (int i = 0; i < maxTicks; i++)
            {
                // Collects (or submits) the controller's commands.
                SimulationCommandSink sink = new SimulationCommandSink(sim);
                foreach (SkirmishAiController controller in controllers)
                {
                    controller.Think(sim, sink);
                    result.CommandCount += controller.LastCommands.Count;
                    CheckVision(sim, controller, result.VisionViolations);
                    foreach (Command command in controller.LastCommands)
                    {
                        if (command is BuildStructureCommand build && sim.Content.Units.TryGetValue(build.DefinitionId, out UnitDefinition? built) && built.Economy.IsWall)
                        {
                            result.WallBuilds.Add(sim.Clock.Tick + " " + build.DefinitionId);
                        }
                        if (command is TrainUnitCommand train && (sim.Content.Researches.ContainsKey(train.DefinitionId)
                            || (sim.Content.Units.TryGetValue(train.DefinitionId, out UnitDefinition? trained) && trained.Economy.Requires.Any(r => sim.Content.Researches.ContainsKey(r)))))
                        {
                            result.ResearchGated.Add(sim.Clock.Tick + " " + train.DefinitionId);
                        }
                        if ((command is BuildStructureCommand gateBuild && sim.Content.Units.TryGetValue(gateBuild.DefinitionId, out UnitDefinition? gateDef) && gateDef.Economy.IsGate) || command is BuildWallLineCommand)
                        {
                            result.GateOrLineBuilds.Add(sim.Clock.Tick + " " + command.GetType().Name);
                        }
                    }
                }
                result.LastTick = sim.Clock.Tick;
                sim.Step();
                foreach (SimEvent evt in sim.Events.Current)
                {
                    if (evt is StateHashedEvent hashed)
                    {
                        result.Hashes.Add(hashed.Hash);
                    }
                    else if (evt is CommandRejectedEvent rejected && rejected.Command.Issuer.IsValid)
                    {
                        result.Rejections.Add(rejected.Tick + " " + rejected.Command.Kind + " " + rejected.Reason);
                    }
                }
                result.Outcome = MatchOutcome.Evaluate(sim.Players);
                if (result.Outcome.IsDecided)
                {
                    break;
                }
            }
            result.FinalHash = sim.ComputeStateHash();
            return result;
        }

        /// <summary>Adds a line to <paramref name="violations"/> for each of the controller's last commands that uses hidden information.</summary>
        private static void CheckVision(Simulation sim, SkirmishAiController controller, List<string> violations)
        {
            // Team of the controller's player, whose vision is checked.
            TeamId team = sim.Players.TeamOf(controller.Player);
            foreach (Command command in controller.LastCommands)
            {
                if (command is AttackUnitCommand attack)
                {
                    if (!sim.Units.TryGet(attack.Target, out Unit? target) || !sim.Vision.IsUnitVisibleTo(team, target))
                    {
                        violations.Add(command + " names unseen " + attack.Target);
                    }
                    continue;
                }
                // Goal of a movement order, if this is one.
                FixVec2? goal = command is AttackMoveCommand am ? am.Goal : command is MoveUnitCommand mv ? mv.Target : (FixVec2?)null;
                if (goal == null)
                {
                    continue;
                }
                // True when the goal comes from public map data: a spawn point, or the staging point short of one (the spawn moved
                // stage_distance_tiles toward the own HQ), each give or take the 1.5-tile standable adjustment.
                bool isPublic = false;
                foreach (FixVec2 spawn in sim.Map.Spawns)
                {
                    isPublic |= (spawn - goal.Value).LengthSquared() <= Fix64.FromInt(3);
                    foreach (Unit own in sim.Units.All)
                    {
                        if (own.Owner == controller.Player && own.Definition.Hq != null)
                        {
                            // Staging point short of this spawn for this HQ. Unit: tiles.
                            FixVec2 stage = spawn.MoveTowards(own.Position, controller.Profile.StageDistanceTiles);
                            isPublic |= (stage - goal.Value).LengthSquared() <= Fix64.FromInt(3);
                        }
                    }
                }
                // The Core is public map data too: a profile with rally_at_core gathers its massing army at the Core centre.
                if (sim.Map.Core != null)
                {
                    isPublic |= (sim.Map.Core.Centre - goal.Value).LengthSquared() <= Fix64.FromInt(3);
                }
                // Resource field positions are public map data (skirmish_ai_v2.md section 0): a relocating HQ and the workers following it
                // go to the stand-off point beside a field (relocate_stand_off_tiles, 3 tiles, plus the standable adjustment).
                foreach (ResourceFieldState field in sim.Resources.All)
                {
                    // Centre of the field's tile. Unit: tiles.
                    FixVec2 fieldCentre = new FixVec2(Fix64.FromInt(field.X) + Fix64.Half, Fix64.FromInt(field.Y) + Fix64.Half);
                    isPublic |= (fieldCentre - goal.Value).LengthSquared() <= Fix64.FromInt(20);
                }
                if (!isPublic && !sim.Vision.IsTileExplored(team, goal.Value.X.FloorToInt(), goal.Value.Y.FloorToInt()))
                {
                    violations.Add(command + " goes to unexplored " + goal.Value);
                }
            }
        }

        /// <summary>Parses rts/data/scripts/ai_vs_ai.json, builds and starts its simulation, submits its commands and creates its AI controllers.</summary>
        private static Simulation StartAiVsAi(out List<SkirmishAiController> controllers, out CommandScript script, bool research = false)
        {
            // Path of the exit script in the real data folder.
            string path = Path.Combine(TestData.FindDataDirectory(), "scripts", "ai_vs_ai.json");
            script = CommandScript.Parse(File.ReadAllText(path), "scripts/ai_vs_ai.json", BuiltInMechanics.ScriptParsers);
            // The simulation under test.
            Simulation sim = new Simulation(new SimulationConfig(Data.CreateMatchSettings(script.Seed), Data.Content, script.Players,
                BuiltInMechanics.CreateRegistry(), Data.Tuning, Data.RequireMap(script.MapId)));
            sim.Start();
            foreach (Command command in script.Commands)
            {
                sim.Submit(command);
            }
            controllers = new List<SkirmishAiController>();
            foreach (KeyValuePair<PlayerId, string> pair in script.AiProfiles)
            {
                // The profile as shipped, or (RA-7) with use_research written true in its text.
                AiProfile profile = research
                    ? AiProfile.Parse(File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", pair.Value + ".json")).Replace("\"use_research\": false", "\"use_research\": true"), "ai/" + pair.Value + ".json", Data.Content)
                    : AiProfile.FromDataSet(Data, pair.Value);
                controllers.Add(new SkirmishAiController(pair.Key, profile));
            }
            return sim;
        }

        // ---------------------------------------------------------------- tests

        /// <summary>Spec test 1: the AI seed formula and its generator, which is the simulation's own PCG32 class seeded independently.</summary>
        [Test]
        public void Seed_FollowsSpecFormula_AndIsAPrivateGenerator()
        {
            Assert.That(SkirmishAiController.SeedFor(1234, P0), Is.EqualTo(0x9E3779B97F4A78C7UL));
            Assert.That(SkirmishAiController.SeedFor(1234, P1), Is.EqualTo(0x3C6EF372FE94FCF8UL));
            // The spec's pinned draws: player 0's first four NextInt(2), player 1's first NextInt(7).
            DeterministicRandom first = new DeterministicRandom(SkirmishAiController.SeedFor(1234, P0));
            Assert.That(new[] { first.NextInt(2), first.NextInt(2), first.NextInt(2), first.NextInt(2) }, Is.EqualTo(new[] { 0, 1, 1, 0 }));
            Assert.That(new DeterministicRandom(SkirmishAiController.SeedFor(1234, P1)).NextInt(7), Is.EqualTo(1));
            // The simulation under test.
            Simulation sim = Greybox(1234);
            // The AI under test.
            SkirmishAiController controller = new SkirmishAiController(P0, AiProfile.FromDataSet(Data, "aggressive"));
            controller.OnMatchStart(sim);
            // A generator seeded identically, for comparison.
            DeterministicRandom reference = new DeterministicRandom(0x9E3779B97F4A78C7UL);
            // Draw index. Range: 0 to 7.
            for (int i = 0; i < 8; i++)
            {
                Assert.That(controller.Rng!.NextInt(7), Is.EqualTo(reference.NextInt(7)));
            }
            Assert.That(sim.Rng.DrawCount, Is.EqualTo(0UL), "the AI never draws from the simulation's generator");
        }

        /// <summary>Spec test 2: thinking reads only; the simulation RNG, state hash and command queue are unchanged.</summary>
        [Test]
        public void Think_LeavesTheSimulationUntouched()
        {
            // The simulation under test.
            Simulation sim = StartAiVsAi(out List<SkirmishAiController> controllers, out _);
            RunAi(sim, controllers, 40);
            // The Water AI (slot 1).
            SkirmishAiController water = controllers[1];
            while (!water.IsThinkTick(sim.Clock.Tick))
            {
                sim.Step();
            }
            // Simulation RNG state before the think.
            ulong state = sim.Rng.State;
            // Simulation RNG draw count before the think.
            ulong draws = sim.Rng.DrawCount;
            // State hash before the think.
            ulong hash = sim.ComputeStateHash();
            // Commands waiting in the simulation queue before the think.
            int pending = sim.Commands.PendingCount;
            // Collects (or submits) the controller's commands.
            ListCommandSink sink = new ListCommandSink(sim.Clock.Tick);
            water.Think(sim, sink);
            Assert.That(water.Memory.ThinkCount, Is.GreaterThan(0));
            Assert.That(sim.Rng.State, Is.EqualTo(state));
            Assert.That(sim.Rng.DrawCount, Is.EqualTo(draws));
            Assert.That(sim.ComputeStateHash(), Is.EqualTo(hash));
            Assert.That(sim.Commands.PendingCount, Is.EqualTo(pending), "a list sink submits nothing");
        }

        /// <summary>Spec test 3: think_interval_seconds 0.5 is 10 ticks; player 1 thinks on ticks 9, 19, 29 and never on 10.</summary>
        [Test]
        public void Cadence_IsStaggeredByPlayerSlot()
        {
            // The simulation under test.
            Simulation sim = Greybox();
            // The AI under test.
            SkirmishAiController controller = new SkirmishAiController(P1, AiProfile.FromDataSet(Data, "defensive"));
            controller.OnMatchStart(sim);
            Assert.That(controller.ThinkTicks, Is.EqualTo(10));
            Assert.That(new[] { controller.IsThinkTick(9), controller.IsThinkTick(19), controller.IsThinkTick(29) }, Is.All.True);
            Assert.That(new[] { controller.IsThinkTick(0), controller.IsThinkTick(10), controller.IsThinkTick(20) }, Is.All.False);
        }

        /// <summary>The opening: within the first second each AI sends its four workers to gather and trains a worker at the Rooted HQ, all accepted.</summary>
        [Test]
        public void Opening_GathersAndTrainsWithinTheFirstSecond()
        {
            // The simulation under test.
            Simulation sim = StartAiVsAi(out List<SkirmishAiController> controllers, out _);
            // Commands per player in the first second.
            SortedDictionary<PlayerId, List<Command>> issued = new SortedDictionary<PlayerId, List<Command>> { { P0, new List<Command>() }, { P1, new List<Command>() } };
            foreach (SkirmishAiController controller in controllers)
            {
                controller.OnMatchStart(sim);
            }
            // Rejection descriptions seen.
            List<string> rejections = new List<string>();
            while (sim.Clock.Tick < sim.Clock.TicksPerSecond)
            {
                foreach (SkirmishAiController controller in controllers)
                {
                    controller.Think(sim, new SimulationCommandSink(sim));
                    issued[controller.Player].AddRange(controller.LastCommands);
                }
                sim.Step();
                foreach (SimEvent evt in sim.Events.Current)
                {
                    if (evt is CommandRejectedEvent rejected)
                    {
                        rejections.Add(rejected.Describe());
                    }
                }
            }
            Assert.That(rejections, Is.Empty);
            foreach (KeyValuePair<PlayerId, List<Command>> pair in issued)
            {
                // Gather orders of this player.
                List<GatherCommand> gathers = OfType<GatherCommand>(pair.Value);
                // Train orders of this player.
                List<TrainUnitCommand> trains = OfType<TrainUnitCommand>(pair.Value);
                Assert.That(gathers.Count, Is.EqualTo(4), pair.Key + " sends its four workers to gather");
                Assert.That(trains.Count, Is.GreaterThanOrEqualTo(1), pair.Key + " trains a worker");
                Assert.That(trains[0].DefinitionId, Is.EqualTo(pair.Key == P0 ? "skai.fledgling" : "water.tender"));
                // Fields the gather orders use: only the player's own main fields (0 and 1 for Skai, 2 and 3 for Water).
                foreach (GatherCommand gather in gathers)
                {
                    Assert.That(gather.FieldIndex, pair.Key == P0 ? Is.EqualTo(0).Or.EqualTo(1) : Is.EqualTo(2).Or.EqualTo(3));
                }
            }
        }

        /// <summary>The first structure goes on a free, unblocked, non-ramp tile of the HQ's height, rings 3 to 10 from the HQ, clear of the fields; it is accepted.</summary>
        [Test]
        public void FirstStructure_IsPlacedOnAValidSiteNearTheHq()
        {
            // The simulation under test.
            Simulation sim = GreyboxWithHqs();
            Spawn(sim, "skai.fledgling", P0, "6", "9");
            // The AI under test.
            SkirmishAiController controller = new SkirmishAiController(P0, AiProfile.FromDataSet(Data, "aggressive"));
            // Commands of the think.
            List<Command> commands = ThinkNow(sim, controller);
            // Build orders of the think.
            List<BuildStructureCommand> builds = OfType<BuildStructureCommand>(commands);
            Assert.That(builds.Count, Is.EqualTo(1));
            // The one build order.
            BuildStructureCommand build = builds[0];
            Assert.That(build.DefinitionId, Is.EqualTo("skai.roost"));
            // Chebyshev distance from the HQ tile (7, 7). Unit: tiles.
            int ring = Math.Max(Math.Abs(build.TileX - 7), Math.Abs(build.TileY - 7));
            Assert.That(ring, Is.InRange(3, 10));
            foreach (ResourceField field in sim.Map.ResourceFields)
            {
                Assert.That(Math.Max(Math.Abs(field.X - build.TileX), Math.Abs(field.Y - build.TileY)), Is.GreaterThan(2));
            }
            // Row and column offsets of the 3x3 block. Range: -1 to 1.
            for (int dy = -1; dy <= 1; dy++)
            {
                // Column offset in the 3x3 block. Range: -1 to 1.
                for (int dx = -1; dx <= 1; dx++)
                {
                    // One tile of the 3x3 block around the site.
                    Rts.Sim.Terrain.TerrainTile tile = sim.Terrain.At(build.TileX + dx, build.TileY + dy);
                    Assert.That(tile.IsBlocked || tile.IsRamp, Is.False);
                    Assert.That(tile.Height, Is.EqualTo(sim.Terrain.At(7, 7).Height));
                }
            }
            foreach (Command command in commands)
            {
                sim.Submit(command);
            }
            // True once the structure has appeared (the worker walks to the site and places it, worker_construction.md). Range: true or false.
            bool placed = false;
            // Ticks stepped while waiting for the worker. Unit: ticks. Range: 0 to 1200.
            for (int i = 0; i < 1200 && !placed; i++)
            {
                sim.Step();
                foreach (SimEvent evt in sim.Events.Current)
                {
                    Assert.That(evt, Is.Not.InstanceOf<CommandRejectedEvent>(), evt.Describe());
                    Assert.That(evt, Is.Not.InstanceOf<BuildOrderCancelledEvent>(), evt.Describe());
                    placed |= evt is StructurePlacedEvent;
                }
            }
            Assert.That(placed, Is.True, "the worker places the structure");
            Assert.That(sim.Terrain.At(build.TileX, build.TileY).IsBlocked, Is.True, "the new structure's footprint blocks its tile");
        }

        /// <summary>Spec test 6: the composition rule trains the unit with the largest deficit w*(N+1) - c*W, ties to the lowest ordinal ID.</summary>
        [Test]
        public void Composition_TrainsTheLargestDeficit()
        {
            // The spec example weights: windrunner 3, roc 1 (W = 4).
            SortedDictionary<string, int> weights = new SortedDictionary<string, int>(StringComparer.Ordinal) { { "skai.roc_rider", 1 }, { "skai.windrunner", 3 } };
            // Producer filter accepting every unit.
            Func<string, bool> any = id => true;
            Assert.That(AiBrain.PickByDeficit(weights, new SortedDictionary<string, int> { { "skai.windrunner", 2 }, { "skai.roc_rider", 0 } }, any), Is.EqualTo("skai.roc_rider"));
            Assert.That(AiBrain.PickByDeficit(weights, new SortedDictionary<string, int> { { "skai.windrunner", 2 }, { "skai.roc_rider", 1 } }, any), Is.EqualTo("skai.windrunner"));
            Assert.That(AiBrain.PickByDeficit(weights, new SortedDictionary<string, int>(), id => id == "skai.windrunner"), Is.EqualTo("skai.windrunner"), "only units the producer trains");
            Assert.That(AiBrain.PickByDeficit(weights, new SortedDictionary<string, int>(), id => false), Is.Null);
        }

        /// <summary>Spec test 7: with threshold 8 (no jitter), army supply 7 gives no attack; 8 gives one attack-move per army unit, ascending ID, to the enemy spawn.</summary>
        [Test]
        public void AttackTrigger_FiresWhenArmySupplyReachesTheThreshold()
        {
            // The simulation under test.
            Simulation sim = GreyboxWithHqs();
            // Seven Windrunners (1 supply each) at the rally area.
            for (int i = 0; i < 7; i++)
            {
                Spawn(sim, "skai.windrunner", P0, "10", "10");
            }
            // The AI under test.
            SkirmishAiController controller = new SkirmishAiController(P0, ExactAggressive());
            // Commands of the first think (7 supply).
            List<Command> first = ThinkNow(sim, controller);
            Assert.That(controller.Memory.AttackThreshold, Is.EqualTo(8));
            Assert.That(controller.Memory.Stance, Is.EqualTo(AiStance.Massing));
            foreach (AttackMoveCommand move in OfType<AttackMoveCommand>(first))
            {
                Assert.That(move.Goal, Is.Not.EqualTo(WaterSpawn), "no attack below the threshold");
            }
            // The eighth Windrunner, which crosses the threshold.
            EntityId eighth = Spawn(sim, "skai.windrunner", P0, "10", "10");
            // Attack-move orders of the second think.
            List<AttackMoveCommand> attack = OfType<AttackMoveCommand>(ThinkNow(sim, controller));
            Assert.That(controller.Memory.Stance, Is.EqualTo(AiStance.Attack));
            Assert.That(controller.Memory.AttackStartSupply, Is.EqualTo(8));
            Assert.That(attack.Count, Is.EqualTo(8));
            // Previous unit ID, for the ascending-order check.
            uint previous = 0;
            foreach (AttackMoveCommand move in attack)
            {
                Assert.That(move.Goal, Is.EqualTo(WaterSpawn));
                Assert.That(move.Unit.Value, Is.GreaterThan(previous));
                previous = move.Unit.Value;
            }
            Assert.That(attack[7].Unit, Is.EqualTo(eighth));
        }

        /// <summary>Spec test 9: an attack that falls below retreat_army_fraction of its start supply moves every army unit home and waits regroup_seconds before attacking again.</summary>
        [Test]
        public void Retreat_MovesHomeAndRegroupsBeforeTheNextAttack()
        {
            // The simulation under test.
            Simulation sim = GreyboxWithHqs();
            // Loop counter. Unit: ticks or repetitions.
            for (int i = 0; i < 7; i++)
            {
                Spawn(sim, "skai.windrunner", P0, "20", "20");
            }
            // The AI under test.
            SkirmishAiController controller = new SkirmishAiController(P0, ExactAggressive());
            controller.OnMatchStart(sim);
            controller.Memory.AttackThreshold = 8;
            controller.Memory.Stance = AiStance.Attack;
            controller.Memory.AttackStaged = true;
            controller.Memory.AttackStartSupply = 30;
            // Rule G (skirmish_ai_v2.md): only the attack group is ordered, so the hand-set attack needs its group.
            AddAllArmyToGroup(sim, controller.Memory);
            // 7 supply left of 30 is below 0.25 x 30 = 7.5.
            List<Command> commands = ThinkNow(sim, controller);
            // Tick of the retreat think. Unit: ticks.
            int retreatTick = sim.Clock.Tick;
            // Movement orders of the think.
            List<MoveUnitCommand> moves = OfType<MoveUnitCommand>(commands);
            Assert.That(moves.Count, Is.EqualTo(7));
            foreach (MoveUnitCommand move in moves)
            {
                Assert.That(move.Target, Is.EqualTo(FixVec2.FromInts(7, 7)), "home is the HQ");
            }
            Assert.That(controller.Memory.Retreats, Is.EqualTo(1));
            Assert.That(controller.Memory.Stance, Is.EqualTo(AiStance.Massing));
            Assert.That(controller.Memory.RegroupUntilTick, Is.EqualTo(retreatTick + 200), "regroup_seconds 10 at 20 ticks per second");
            foreach (Command command in commands)
            {
                sim.Submit(command);
            }
            sim.Step();
            // Back at 8 supply during the regroup window: no attack yet.
            Spawn(sim, "skai.windrunner", P0, "9", "9");
            ThinkNow(sim, controller);
            Assert.That(controller.Memory.Stance, Is.EqualTo(AiStance.Massing));
            Assert.That(controller.Memory.AttacksStarted, Is.EqualTo(0));
            // After the window the attack starts again.
            while (sim.Clock.Tick < controller.Memory.RegroupUntilTick)
            {
                sim.Step();
            }
            ThinkNow(sim, controller);
            Assert.That(controller.Memory.Stance, Is.EqualTo(AiStance.Attack));
            Assert.That(controller.Memory.AttacksStarted, Is.EqualTo(1));
        }

        /// <summary>Visible enemy workers are not army power: 8 Windrunners facing 30 Tenders keep attacking, but facing 30 Graspers (army) they retreat.</summary>
        [Test]
        public void Retreat_IgnoresEnemyWorkersButCountsEnemyArmy()
        {
            // Retreats counted when the 8-supply army meets 30 supply of the given enemy unit, standing 3 tiles from the army.
            int RetreatsAgainst(string enemyDefinition)
            {
                Simulation sim = GreyboxWithHqs();
                for (int i = 0; i < 8; i++)
                {
                    Spawn(sim, "skai.windrunner", P0, "20", "20");
                }
                for (int i = 0; i < 30; i++)
                {
                    Spawn(sim, enemyDefinition, P1, "23", "20");
                }
                SkirmishAiController controller = new SkirmishAiController(P0, ExactAggressive());
                controller.OnMatchStart(sim);
                controller.Memory.AttackThreshold = 8;
                controller.Memory.Stance = AiStance.Attack;
                controller.Memory.AttackStaged = true;
                AddAllArmyToGroup(sim, controller.Memory);
                // Full strength, so only the power comparison can cause a retreat.
                controller.Memory.AttackStartSupply = 8;
                ThinkNow(sim, controller);
                return controller.Memory.Retreats;
            }
            Assert.That(RetreatsAgainst("water.tender"), Is.EqualTo(0), "workers are not army power");
            Assert.That(RetreatsAgainst("water.grasper"), Is.EqualTo(1), "30 supply of army outguns 8 supply");
        }

        /// <summary>Spec test 10: a visible enemy soldier inside the base draws the army; one outside defend_radius_tiles does not; a hit on an own unit in the base also does.</summary>
        [Test]
        public void Defend_ReactsToVisibleThreatsAndHitsInsideTheBase()
        {
            // The simulation under test.
            Simulation sim = GreyboxWithHqs();
            Spawn(sim, "skai.windrunner", P0, "5", "5");
            Spawn(sim, "skai.windrunner", P0, "5", "6");
            // An enemy 20 tiles from the HQ, outside defend_radius_tiles.
            EntityId far = Spawn(sim, "water.grasper", P1, "27.5", "7.5");
            // The AI under test.
            SkirmishAiController controller = new SkirmishAiController(P0, ExactAggressive());
            // Commands while the only enemy is far away.
            List<Command> quiet = ThinkNow(sim, controller);
            Assert.That(controller.Memory.Stance, Is.EqualTo(AiStance.Massing), "20 tiles away is outside defend_radius_tiles 12");
            Assert.That(OfType<AttackUnitCommand>(quiet), Is.Empty);
            sim.Submit(new RemoveUnitCommand(sim.Clock.Tick, PlayerId.None, _scriptSequence++, far));
            sim.Step();
            Spawn(sim, "water.grasper", P1, "17.5", "7.5");
            // Commands once an enemy is inside the base.
            List<Command> defend = ThinkNow(sim, controller);
            Assert.That(controller.Memory.Stance, Is.EqualTo(AiStance.Defend));
            // Movement orders of the think.
            List<AttackMoveCommand> moves = OfType<AttackMoveCommand>(defend);
            Assert.That(moves.Count, Is.EqualTo(2));
            foreach (AttackMoveCommand move in moves)
            {
                Assert.That((move.Goal - FixVec2.FromInts(17, 7)).LengthSquared(), Is.LessThanOrEqualTo(Fix64.FromInt(4)), "attack-move to the threat");
            }

            // A hit report on an own unit inside the base, with no enemy in sight, also calls the army.
            Simulation quietSim = GreyboxWithHqs();
            Spawn(quietSim, "skai.windrunner", P0, "5", "5");
            // An own worker inside the base that was hit.
            EntityId worker = Spawn(quietSim, "skai.fledgling", P0, "11.5", "11.5");
            // A fresh AI for the hit-report case.
            SkirmishAiController second = new SkirmishAiController(P0, ExactAggressive());
            second.OnMatchStart(quietSim);
            second.Memory.RecentDamage.Add(worker, new DamageReport { Tick = quietSim.Clock.Tick, Position = FixVec2.FromInts(11, 11) });
            // Attack-moves toward the hit.
            List<AttackMoveCommand> toHit = OfType<AttackMoveCommand>(ThinkNow(quietSim, second));
            Assert.That(second.Memory.Stance, Is.EqualTo(AiStance.Defend));
            Assert.That(toHit.Count, Is.EqualTo(1));
            Assert.That(toHit[0].Goal, Is.EqualTo(FixVec2.FromInts(11, 11)));
        }

        /// <summary>An enemy inside defend_radius_tiles but outside the team's sight is ignored and never named; once an own unit sees it, the army reacts.</summary>
        [Test]
        public void HiddenEnemy_IsNeverTargeted_UntilTheTeamSeesIt()
        {
            // The simulation under test.
            Simulation sim = GreyboxWithHqs();
            Spawn(sim, "skai.windrunner", P0, "9", "9");
            // 16 tiles north of the HQ: inside defend_radius_tiles 20, outside every Skai unit's sight.
            EntityId hidden = Spawn(sim, "water.grasper", P1, "7.5", "23.5");
            // The AI under test.
            SkirmishAiController controller = new SkirmishAiController(P0, ExactAggressive("\"defend_radius_tiles\": 12", "\"defend_radius_tiles\": 20"));
            Assert.That(sim.Vision.IsUnitVisibleTo(new TeamId(0), EconomyGet(sim, hidden)), Is.False, "precondition: the grasper is in the fog");
            // Commands while the grasper is hidden.
            List<Command> blind = ThinkNow(sim, controller);
            foreach (AiUnitView seen in AiWorldView.Build(sim, P0).VisibleEnemies)
            {
                Assert.That(seen.Id, Is.Not.EqualTo(hidden));
            }
            Assert.That(controller.Memory.Stance, Is.EqualTo(AiStance.Massing));
            foreach (Command command in blind)
            {
                Assert.That(command, Is.Not.InstanceOf<AttackUnitCommand>());
                if (command is AttackMoveCommand move)
                {
                    Assert.That((move.Goal - FixVec2.FromInts(7, 23)).LengthSquared(), Is.GreaterThan(Fix64.FromInt(25)), "no order toward the hidden unit");
                }
            }
            // A scout 6 tiles from the grasper reveals it.
            Spawn(sim, "skai.windrunner", P0, "7.5", "17.5");
            Assert.That(sim.Vision.IsUnitVisibleTo(new TeamId(0), EconomyGet(sim, hidden)), Is.True);
            ThinkNow(sim, controller);
            Assert.That(controller.Memory.Stance, Is.EqualTo(AiStance.Defend));
        }

        /// <summary>The unit with this ID; fails when it is gone.</summary>
        private static Unit EconomyGet(Simulation sim, EntityId id)
        {
            Assert.That(sim.Units.TryGet(id, out Unit? unit), Is.True);
            return unit!;
        }

        /// <summary>Profile validation errors name the file and the field.</summary>
        [Test]
        public void ProfileValidation_NamesFileAndField()
        {
            // Pairs of (edit old, edit new, expected message start).
            string[][] cases =
            {
                new[] { "  \"attack_army_supply\": 8,\n", "", "ai/aggressive.json: field 'attack_army_supply' is missing" },
                new[] { "\"max_commands_per_think\": 40", "\"max_commands_per_think\": 0", "ai/aggressive.json: field 'max_commands_per_think'" },
                new[] { "\"think_interval_seconds\": 0.5,", "\"think_interval_seconds\": 0.5, \"bogus\": 1,", "ai/aggressive.json: field 'bogus' is not a known key" },
                new[] { "\"supply_building\": \"skai.roost\"", "\"supply_building\": \"skai.windrunner\"", "ai/aggressive.json: field 'factions.skai.supply_building' must be a structure" },
                new[] { "\"worker_unit\": \"skai.fledgling\"", "\"worker_unit\": \"water.tender\"", "ai/aggressive.json: field 'factions.skai.worker_unit' names 'water.tender', which belongs to faction 'water'" },
                new[] { "\"skai.windrunner\": 3", "\"skai.nope\": 3", "ai/aggressive.json: field 'factions.skai.composition.skai.nope' names an unknown unit" },
                new[] { "\"id\": \"aggressive\"", "\"id\": \"other\"", "ai/aggressive.json: field 'id' must be 'aggressive'" },
            };
            foreach (string[] test in cases)
            {
                // The validation error of this case.
                DataValidationException error = Expect.Throws<DataValidationException>(() => EditedProfile("aggressive", test[0], test[1]));
                Assert.That(error.Message, Does.StartWith(test[2]), test[1]);
            }
            // A profile without a plan for the player's faction fails when the controller starts, naming the missing faction.
            Assert.That(Expect.Throws<DataValidationException>(() => WithFactions("{ \"atlantis\": {} }", Data.Content)).Message,
                Does.StartWith("ai/aggressive.json: field 'factions.atlantis' names an unknown faction"));
            // The test catalog the test-faction plan is checked against.
            ContentCatalog content = TestWorld.Catalog();
            // An AI whose profile has no plan for its faction (water).
            SkirmishAiController noPlan = new SkirmishAiController(P1, WithFactions(TestFactionPlan, content));
            Assert.That(Expect.Throws<DataValidationException>(() => noPlan.OnMatchStart(Greybox())).Message,
                Does.StartWith("ai/aggressive.json: field 'factions.water' is missing"));
        }

        /// <summary>The loader routes ai/ (header and id checked), the shipped profiles validate against the content, and a misnamed file is rejected.</summary>
        [Test]
        public void Loader_RoutesAiFolder_AndShippedProfilesValidate()
        {
            Assert.That(Data.AiProfiles.Keys, Is.SupersetOf(new[] { "aggressive", "defensive", "rt_roc_rush", "rt_mass_pummeler", "rt_mass_windrunner", "rt_worker_raid", "rt_turtle", "aggressive_s2", "aggressive_s2b", "abl_s2_blind" }));
            foreach (string id in Data.AiProfiles.Keys)
            {
                // The profile being checked or used.
                AiProfile profile = AiProfile.FromDataSet(Data, id);
                Assert.That(profile.Id, Is.EqualTo(id));
                // The two standard profiles hold both plans; a responder profile (rt_*) holds one (skirmish_ai_v3.md A.4).
                Assert.That(profile.Factions.Count, Is.EqualTo(id.StartsWith("rt_", StringComparison.Ordinal) ? 1 : profile.Factions.ContainsKey("earth") ? 4 : 2), id);
                if (profile.Factions.ContainsKey("skai"))
                {
                    Assert.That(profile.RequireFaction("skai").WorkerUnitId, Is.EqualTo("skai.fledgling"));
                }
                if (profile.Factions.ContainsKey("water"))
                {
                    Assert.That(profile.RequireFaction("water").WorkerUnitId, Is.EqualTo("water.tender"));
                }
            }
            // Error for an ai/ file whose id does not match its name.
            DataValidationException misnamed = Expect.Throws<DataValidationException>(
                () => DataLoader.Load(TestData.WithEdit("ai/defensive.json", "\"id\": \"defensive\"", "\"id\": \"other\"")));
            Assert.That(misnamed.Message, Does.StartWith("ai/defensive.json: field 'id' must be 'defensive'"));
            Assert.That(Expect.Throws<DataValidationException>(() => AiProfile.FromDataSet(Data, "missing")).Message,
                Does.StartWith("ai/missing.json"));
        }

        /// <summary>A 2000-tick AI-versus-AI match on the test economy map (test faction both sides) never has an AI command rejected and never uses hidden information.</summary>
        [Test]
        public void TestEconomyMap_2000TickAiMatch_HasNoRejectedCommands()
        {
            // The two player slots of the match.
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(P0, new TeamId(0), TestWorld.TestFactionId, "A"),
                new PlayerSetup(P1, new TeamId(1), TestWorld.TestFactionId, "B"),
            };
            // The simulation under test.
            Simulation sim = new Simulation(new SimulationConfig(new MatchSettings(77, TestWorld.TicksPerSecond, TestWorld.HashInterval),
                TestWorld.Catalog(), players, BuiltInMechanics.CreateRegistry(), TestWorld.Tuning, TestWorld.EconomyMap()));
            sim.Start();
            // HQs next to field 0 (12 units, mined out early) and field 2 (1500 units), two workers each.
            Spawn(sim, TestWorld.HqId, P0, "12", "12");
            Spawn(sim, TestWorld.WorkerId, P0, "13", "11");
            Spawn(sim, TestWorld.WorkerId, P0, "11", "13");
            Spawn(sim, TestWorld.HqId, P1, "52", "52");
            Spawn(sim, TestWorld.WorkerId, P1, "53", "51");
            Spawn(sim, TestWorld.WorkerId, P1, "51", "53");
            // A profile for the test faction: the aggressive numbers with a test plan.
            AiProfile profile = WithFactions(TestFactionPlan, TestWorld.Catalog());
            // The two AI controllers.
            List<SkirmishAiController> controllers = new List<SkirmishAiController> { new SkirmishAiController(P0, profile), new SkirmishAiController(P1, profile) };
            // What the run produced.
            RunResult result = RunAi(sim, controllers, 2000);
            Assert.That(result.CommandCount, Is.GreaterThan(20), "the AIs actually played");
            Assert.That(result.Rejections, Is.Empty);
            Assert.That(result.VisionViolations, Is.Empty);
            // The AI thinks every 10 ticks (0.5 s at 20 ticks per second) until the match ends: since skirmish_ai_v2.md package B the
            // match may be decided before tick 2000 (a starved HQ relocates to a field it must fight for), so the check is relative.
            Assert.That(controllers[0].Memory.ThinkCount, Is.GreaterThanOrEqualTo(result.LastTick / 10 - 1));
            Assert.That(controllers[0].Memory.ThinkCount, Is.GreaterThan(100));
        }

        /// <summary>
        /// Final state hash of rts/data/scripts/ai_vs_ai.json (aggressive vs defensive, seed 1234, decided at tick 7613 since worker construction) on the data as it stood after the Reef Runner was added
        /// (skirmish_ai_v3.md A.3) and before any v3 AI code change; the harness prints the same value as its STATE_HASH line. Every later package keeps every new profile switch
        /// off in aggressive.json and defensive.json, so this value must never change unless the shipped data or the simulation changes on purpose. Unit: state hash. Range: any ulong.
        /// Re-pinned for worker construction (specs/worker_construction.md): new tuning key `worker_placement_seconds` and workers walk to build sites. Old value 0x9422f0628a36cfca,
        /// decided at tick 5631; new value decided at tick 7613 (winner 1 as before).
        /// Re-pinned for the missing roster (specs/missing_roster.md R2-9): the content digest includes the three new unit files. Old value 0x368285be720371c6; outcome unchanged (winner 1, tick 7613).
        /// Re-pinned for combat mechanics package 1 (specs/combat_mechanics.md): the content digest includes splash_damage_fraction and SplashRadiusTiles. Old value 0x8b437ebc2b943b25; outcome unchanged (winner 1, tick 7613).
        /// Re-pinned for combat mechanics package 2 (specs/combat_mechanics.md): the weapon field structure_damage_multiplier is in the content digest and the Leviathan carries 1.5. Old value 0xdc02e08d8f5ea150; outcome unchanged (winner 1, tick 7613).
        /// Re-pinned for F0 (specs/micro_benchmark.md 3.3, developer decision 4 of 18 Nov 2026: Rooted HQ floor 20 s to 15 s in hq.json and harness.json, both in the content digest). Old value 0xe63298d8a0fd6954; outcome unchanged (winner 1, tick 7613).
        /// Re-pinned for combat mechanics package 3 (specs/combat_mechanics.md: can_target_air_on_water is in the weapon digest, Reef Runner and Shellback carry it). Old value 0xe617bf6cc6ffd055; outcome unchanged (winner 1, tick 7613).
        /// Re-pinned for combat mechanics package 4 (specs/combat_mechanics.md: grounding_ability in the content digest and Unit.GroundingReadyTick in the unit hash, the Stormcaller carries the ability). Old value 0xc055605b9505f7a0; outcome unchanged (winner 1, tick 7613; the AI never casts).
        /// Re-pinned for walls (specs/walls_and_tech.md package W: is_wall in the content digest, two wall unit files). Old value 0x9ce80037ea382870; outcome unchanged (winner 1, tick 7613; the AI never builds walls).
        /// Re-pinned for tech prerequisites (specs/walls_and_tech.md package T: requires in the content digest, two tech building files, the Thunderhead and Leviathan carry requires). Old value 0x6afcdd53a683b20f; outcome unchanged (winner 1, tick 7613; this script trains no gated unit).
        /// Re-pinned for gates (specs/walls_and_tech.md package G: GateTeam in the tile hash, is_gate in the content digest, two gate unit files). Old value 0xacd32f73604e2bd3; outcome unchanged (winner 1, tick 7613; the AI never builds gates).
        /// Re-pinned for drag to place (specs/walls_and_tech.md package D: Unit.BuildQueue in the unit hash, wall_line_max_tiles in the tuning digest). Old value 0x849c8691d566adde; outcome unchanged (winner 1, tick 7613; the AI never issues build_wall_line).
        /// Re-pinned for field saturation (specs/field_saturation.md): gather slot keys in the tuning digest, `GatherQueuedTick` in the unit hash. Old value 0x38e1f3919c6d0aeb; the outcome is unchanged (OUTCOME winner=1 tick=7613, the scripted AI never crowds a field). Re-pinned again for the slot queue tie-break (`GatherSlotGrants` hashed after `GatherQueuedTick`): old d016e3d25fb28d6a, new 1b76cd03ef38ef55; outcome unchanged.
        /// Re-pinned for research and unlocks (specs/research_and_unlocks.md R1.9): research in the content digest and player hash, and the Stormcaller and Ink Lobber now need research the AI never does. Old value 0x1b76cd03ef38ef55; OUTCOME winner=1 tick=7613 before and after (the outcome did not move).
        /// Re-pinned for the rally state, now always hashed per unit (specs/interface_support.md I5.4, determinism review of I1 to I5): hash only, the game is otherwise identical. Old value 0x1c0951645337b54e; winner 1 and tick 7613 unchanged.
        /// Re-pinned for roster_numbers_1 (Reef Runner max_health 60 to 66 changes the content digest): old value 0xdfc8991f885607f2; outcome unchanged (winner 1, tick 7613).
        /// Re-pinned for roster_numbers_2 (Shellback build 28 to 20 s, Spoutling damage 5 to 10 and health 70 to 90): old value 0xd4d353b73e0eae16 and OUTCOME winner=1 tick=7613; new OUTCOME winner=1 tick=5850 (winner unchanged, the game ends earlier).
        /// </summary>
        // Re-pinned for Fire F1 (Fire data and fire.json change the content digest): old hash 0x293ee3d4fbaaab81; OUTCOME winner=1 tick=5850 does not move.
        // Re-pinned for Earth E1: old hash 0x94a98279b5b8d5c6 (same reasons as the other Earth E1 pins); OUTCOME winner=1 tick=5850 does not move.
        // Re-pinned for P-010 (scorch_burn_damage 1 to 2 and its comment change the content digest): hash only; end tick, winner and play signature unchanged (compared against origin/main data, reports/p010_scorch).
        // Re-pinned for P-009 and P-011 (tower values, tower build-order steps, kite factor, Earth caster and opening weights): hash only; OUTCOME winner=1 tick=5850 unchanged, old value 0xe1bd6c464d92d206 (compared against origin/main data, reports/p009_p011).
        // Re-pinned for P-012 (burnout_doused_by_damage_type in the content digest, Fire hash and hook list grow): hash only; end tick, winner and play signature unchanged (compared against origin/main data).
        // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026): the new fire.json key scorch_source_boil_depth_per_hit and its comment change the tuning digest of every game; hash only, end tick, winner and play signature unchanged (compared against a tree with only that key added). Old value 0x7db0f85b44f92fd8.
        // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
        private const ulong V2ReferenceHash = 0x95e3cc2bda940a18UL;

        /// <summary>A-11 (skirmish_ai_v3.md A.5): the harness run of the exit script still prints the pinned v2 reference hash, so profile switches added later cannot change today's behaviour.</summary>
        [Test]
        public void AiVsAi_FinalHash_MatchesTheV2Reference()
        {
            // The shipped data folder, and the harness run of the exit script (the same path CI takes, with the match cycles on).
            string folder = TestData.FindDataDirectory();
            Assert.That(Rts.Sim.Tests.Harness.HarnessTestSupport.Run(new[] { "--data", folder, "--script", Path.Combine(folder, "scripts", "ai_vs_ai.json") }, out string output, out string error),
                Is.EqualTo(0), error);
            // Re-pinned for Earth E1 (Earth data and earth.json change the content digest, air_damage_multiplier is in the weapon digest, the incoming-hit hook count is in the state hash): old hash 0x94a98279b5b8d5c6; the winner (slot 1) and the tick (5850) do not move.
            Assert.That(output, Does.Contain("OUTCOME winner=1 tick=5850\n"));
            Assert.That(output, Does.Contain("STATE_HASH=" + V2ReferenceHash.ToString("x16", System.Globalization.CultureInfo.InvariantCulture) + "\n"));
        }

        /// <summary>
        /// End tick and final state hash of the traced game prototype_1v1, water_vs_water, seed 20261117, game 0, abl_s2_blind against abl_s2_blind, recorded before any
        /// package C2 code change (skirmish_ai_v3.md C2-11). Unit: ticks and state hash. Range: fixed by the shipped data; changes only on purpose.
        /// Re-pinned for worker construction (specs/worker_construction.md): new tuning key `worker_placement_seconds` and workers walk to build sites. Old values 18210 and 584d762eb253f6ce (first worker construction pin 11435 and 5c4f6eb8e55be64e, before the WC-2 review fixes).
        /// Re-pinned for the missing roster (specs/missing_roster.md R2-9): the hash changes (old 963068ebe8578f25), the end tick does not.
        /// Re-pinned for combat mechanics package 1 (specs/combat_mechanics.md): Brinecasters now splash, so the outcome moved (not tuned to keep it). Old end tick 11438 and hash 57b6a930c9cec707; new end tick 20151 and hash fcfe74fa7880221d.
        /// Re-pinned for combat mechanics package 2 (specs/combat_mechanics.md): structure_damage_multiplier is in the content digest and the Leviathan carries 1.5. Old hash fcfe74fa7880221d; the end tick (20151) and the winner (slot 0) do not move.
        /// Re-pinned for F0 (specs/micro_benchmark.md 3.3, developer decision 4 of 18 Nov 2026: Rooted HQ floor 20 s to 15 s in hq.json and harness.json, both in the content digest). Old hash 8a7d8fbb4093f9ef; the end tick (20151) and the winner (slot 0) do not move.
        /// Re-pinned for combat mechanics package 3 (specs/combat_mechanics.md: can_target_air_on_water is in the weapon digest, Reef Runner and Shellback carry it). Old hash 31aa48cc6f7c681b; the end tick (20151) and the winner (slot 0) do not move (the water units in this game never meet a flyer).
        /// Re-pinned for combat mechanics package 4 (specs/combat_mechanics.md: grounding_ability in the content digest and Unit.GroundingReadyTick in the unit hash, the Stormcaller carries the ability). Old hash 79031cdfce62011e; the end tick (20151) and the winner (slot 0) do not move.
        /// Re-pinned for walls (specs/walls_and_tech.md package W: is_wall in the content digest, two wall unit files). Old hash 22b692cd508a7958; the end tick (20151) and the winner (slot 0) do not move.
        /// Re-pinned for tech prerequisites (specs/walls_and_tech.md package T: requires in the content digest, two tech building files, the Thunderhead and Leviathan carry requires). Old hash 10177cc3d3df74e9; the end tick (20151) and the winner (slot 0) do not move.
        /// Re-pinned for gates (specs/walls_and_tech.md package G: GateTeam in the tile hash, is_gate in the content digest, two gate unit files). Old hash a8211dfa11746641; the end tick (20151) and the winner (slot 0) do not move.
        /// Re-pinned for drag to place (specs/walls_and_tech.md package D: Unit.BuildQueue in the unit hash, wall_line_max_tiles in the tuning digest). Old hash b68b2102f6713a46; the end tick (20151) and the winner (slot 0) do not move.
        /// Re-pinned for field saturation (specs/field_saturation.md): gather slot keys in the tuning digest, `GatherQueuedTick` in the unit hash. Old end tick 20151 and hash 015496c40671ead9; new end tick 13219 and hash dd13f646a7502e2f; the winner is still slot 0 (decided). Re-pinned again for the slot queue tie-break (`GatherSlotGrants` hashed after `GatherQueuedTick`): end tick stays 13219, hash dd13f646a7502e2f is now 5db5cdb273174f34, winner still slot 0.
        /// Re-pinned for research and unlocks (specs/research_and_unlocks.md R1.9): the Water mix names the Ink Lobber, which now needs research the AI never does. Old end tick 13219 and hash 5db5cdb273174f34; new end tick 10910 and hash 6a39af6718193ef8; the winner is still slot 0.
        /// Re-pinned for the rally state, now always hashed per unit (specs/interface_support.md I5.4, determinism review of I1 to I5): hash only, the game is otherwise identical. Old hash 6a39af6718193ef8; end tick 10910 unchanged.
        /// Re-pinned for roster_numbers_1 (Reef Runner max_health 60 to 66): old end tick 10910 and hash 846056c1a9efe5f4; new end tick 10355 and hash 82998543e32dcfe0; the winner (slot 0) is unchanged.
        /// Re-pinned for roster_numbers_2 (Shellback build 28 to 20 s, Spoutling damage 5 to 10 and health 70 to 90): old end tick 10355 and hash 82998543e32dcfe0, new end tick 20401 and hash f2176c63a13a133e; the winner moves from slot 0 to slot 1.
        /// </summary>
        // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026; a water_vs_water game, the flood itself moved): old end tick 20401, new 20446 (a tree with only the new fire.json key keeps 20401). Old hash 824f355434ab8190, new 865e9452223772c2.
        private const int BlindTraceEndTick = 20446;

        /// <summary>The state hash that goes with <see cref="BlindTraceEndTick"/>, as 16 lower-case hex digits.</summary>
        // Re-pinned for Earth E1 (Earth data and earth.json change the content digest, air_damage_multiplier is in the weapon digest, the incoming-hit hook count is in the state hash): old hash f2176c63a13a133e; the end tick (20401) and the winner (slot 1) do not move.
        // Re-pinned for Fire F1 (Fire data and fire.json change the content digest): old hash a4faa226994138a9; the end tick (20401), the play signature and the winner (slot 1) are unchanged.
        // Re-pinned for P-010 (scorch_burn_damage 1 to 2 and its comment change the content digest): hash only; end tick, winner and play signature unchanged (compared against origin/main data, reports/p010_scorch).
        // Re-pinned for P-009 and P-011 (tower values, tower build-order steps, kite factor, Earth caster and opening weights): hash only; end tick 20401, winner slot 1 and play signature f22e5d60d0327a5e unchanged, old value 2c37be8daede3a2e (compared against origin/main data, reports/p009_p011).
        // Re-pinned for P-012 (burnout_doused_by_damage_type in the content digest, Fire hash and hook list grow): hash only; end tick, winner and play signature unchanged (compared against origin/main data).
        // See BlindTraceEndTick: re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026). Old value 824f355434ab8190 (a tree with only the new fire.json key gives d42ef55d1cec564f).
        // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
        private const string BlindTraceHash = "1ce484958d0ff805";

        /// <summary>C2-11: abl_s2_blind plays exactly as before package C2: the traced game still ends on the same tick with the same state hash.</summary>
        [Test]
        public void AblationBlind_TracedGame_IsUnchangedByPackageC2()
        {
            // Temporary trace file the harness writes.
            string file = Path.Combine(Path.GetTempPath(), "c2_11_" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                Assert.That(Rts.Sim.Tests.Harness.HarnessTestSupport.Run(new[] { "--data", TestData.FindDataDirectory(), "--trace", "--map", "prototype_1v1", "--matchup", "water_vs_water",
                    "--seed", "20261117", "--profile-a", "abl_s2_blind", "--profile-b", "abl_s2_blind", "--game", "0", "--out", file }, out string output, out string error), Is.EqualTo(0), error);
                // The harness prints one JSON record line holding the end tick and the final hash (the timeline goes to the file).
                string text = output;
                Assert.That(text, Does.Contain("\"end_tick\":" + BlindTraceEndTick.ToString(System.Globalization.CultureInfo.InvariantCulture) + ","));
                Assert.That(text, Does.Contain("\"state_hash\":\"" + BlindTraceHash + "\""));
            }
            finally
            {
                File.Delete(file);
            }
        }

        /// <summary>
        /// The Phase 1 exit test: two full AI-versus-AI runs of rts/data/scripts/ai_vs_ai.json (Skai aggressive vs Water defensive on
        /// greybox_1v1, seed 1234) produce identical per-interval and final hashes and reach a decided outcome within the script's tick limit, with
        /// no rejected AI command and no use of hidden information.
        /// </summary>
        [Test]
        public void ExitTest_AiVsAi_TwoRunsAreIdenticalAndDecided()
        {
            // The two runs of the exit script.
            RunResult[] runs = new RunResult[2];
            // The script's tick limit. Unit: ticks. Range: 1 upward (read from the script, 24000 today).
            int limit = 0;
            // Run index. Range: 0 to 1.
            for (int run = 0; run < 2; run++)
            {
                // The simulation under test.
                Simulation sim = StartAiVsAi(out List<SkirmishAiController> controllers, out CommandScript script);
                limit = script.Ticks;
                Assert.That(script.Ticks, Is.GreaterThan(0));
                Assert.That(controllers.Count, Is.EqualTo(2));
                runs[run] = RunAi(sim, controllers, script.Ticks);
            }
            Assert.That(runs[1].Hashes, Is.EqualTo(runs[0].Hashes));
            Assert.That(runs[1].FinalHash, Is.EqualTo(runs[0].FinalHash));
            Assert.That(runs[1].LastTick, Is.EqualTo(runs[0].LastTick));
            Assert.That(runs[0].Outcome!.IsDecided, Is.True, "decided within script.Ticks");
            Assert.That(runs[0].Outcome!.IsDraw, Is.False);
            Assert.That(runs[0].LastTick, Is.LessThan(limit));
            Assert.That(runs[0].Rejections, Is.Empty);
            Assert.That(runs[0].WallBuilds, Is.Empty, "W-14: no build_structure names a wall definition");
            Assert.That(runs[0].GateOrLineBuilds, Is.Empty, "G-14, D-14: no gate build_structure and no build_wall_line");
            Assert.That(runs[0].ResearchGated, Is.Empty, "R-17b: no train_unit names a research item or a research-gated unit");
            Assert.That(runs[0].VisionViolations, Is.Empty);
        }

        /// <summary>RA-7 (research_and_unlocks.md R2.4): the exit script with both profiles on use_research runs twice with identical hashes, is decided and has zero rejections.</summary>
        [Test]
        public void ExitTest_AiVsAi_WithResearch_TwoRunsAreIdenticalAndDecided()
        {
            // The two runs of the exit script.
            RunResult[] runs = new RunResult[2];
            // Run index. Range: 0 to 1.
            for (int run = 0; run < 2; run++)
            {
                Simulation sim = StartAiVsAi(out List<SkirmishAiController> controllers, out CommandScript script, true);
                runs[run] = RunAi(sim, controllers, script.Ticks);
            }
            Assert.That(runs[1].Hashes, Is.EqualTo(runs[0].Hashes));
            Assert.That(runs[1].FinalHash, Is.EqualTo(runs[0].FinalHash));
            Assert.That(runs[0].Outcome!.IsDecided, Is.True, "decided within script.Ticks");
            Assert.That(runs[0].Rejections, Is.Empty);
        }
    }
}
