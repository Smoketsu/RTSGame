// rts/tests/Sim.Tests/Ai/AiAbilityPlanTests.cs
// Acceptance tests A1-1 to A1-6 and A1-9 of rts/docs/specs/ai_earth_abilities.md (package A1, the ability path without behaviour): the optional "abilities" object of a faction plan
// (parse, validation, copies), the view's raise ready tick and Earth tuning, the RaiseGround and RecastUnit intents, and the raise_ground and recast harness detectors. A1-7 is the existing
// P2 and P2b tests passing unchanged and A1-8 is the pin tests, both run as part of the suite. Part of Rts.Sim.Tests.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Rts.Ai;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Earth;
using Rts.Sim.Teams;
using Rts.Sim.Tests.Data;
using Rts.Sim.Units;
using Rts.Tools.BalanceHarness;

namespace Rts.Sim.Tests.Ai
{
    /// <summary>Package A1 of ai_earth_abilities.md: the abilities plan object, the view fields, the intents and the detectors.</summary>
    [TestFixture]
    public class AiAbilityPlanTests
    {
        /// <summary>Player slot 0 (Earth in these tests). Range: player 0.</summary>
        private static readonly PlayerId P0 = new PlayerId(0);

        /// <summary>Player slot 1 (the enemy). Range: player 1.</summary>
        private static readonly PlayerId P1 = new PlayerId(1);

        /// <summary>The shipped data, loaded once.</summary>
        private static DataSet? _data;

        /// <summary>The shipped data set.</summary>
        private static DataSet Data => _data ??= TestData.LoadAll();

        /// <summary>Next script sequence number for spawns and orders. Unit: counter. Range: 0 upward.</summary>
        private uint _sequence;

        /// <summary>The spec's default values (1.3, 2, 3.2, 4.4) by "section.key". Unit: as each key. Range: inside each key's range.</summary>
        private static readonly SortedDictionary<string, string> Defaults = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["casters.per_army_supply"] = "16",
            ["casters.max"] = "2",
            ["grounding.min_air_supply"] = "3",
            ["grounding.max_commands_per_think"] = "4",
            ["raise_ground.min_enemy_supply"] = "4",
            ["raise_ground.home_radius_tiles"] = "12",
            ["raise_ground.home_weight"] = "2",
            ["raise_ground.range_margin_tiles"] = "0.5",
            ["raise_ground.max_commands_per_think"] = "4",
            ["recast.min_enemy_layer_share"] = "0.15",
            ["recast.start_gap"] = "0.15",
            ["recast.stop_gap"] = "0.05",
            ["recast.min_army_supply"] = "12",
            ["recast.safe_radius_tiles"] = "10",
            ["recast.max_in_flight"] = "3",
            ["recast.order_interval_seconds"] = "5",
            ["recast.walk_timeout_seconds"] = "30",
            ["recast.range_margin_tiles"] = "0.5",
            ["recast.station_max"] = "1",
            ["recast.max_commands_per_think"] = "4",
        };

        /// <summary>The abilities JSON object text with the defaults and the given overrides.</summary>
        /// <param name="overrides">Pairs "section.key", value text; each key must be one of <see cref="Defaults"/>.</param>
        /// <param name="needs">The caster's needs list text. Range: a JSON array.</param>
        /// <param name="casterId">The caster's unit ID. Range: any text.</param>
        private static string Block(IReadOnlyDictionary<string, string>? overrides = null, string needs = "[\"ground\", \"water\"]", string casterId = "earth.guardian")
        {
            // Value of a key: the override, else the default. Range: JSON number text.
            Func<string, string> value = key => overrides != null && overrides.TryGetValue(key, out string? v) ? v : Defaults[key];
            return "\"abilities\": {\n"
                + "  \"casters\": { \"" + casterId + "\": { \"per_army_supply\": " + value("casters.per_army_supply") + ", \"max\": " + value("casters.max") + ", \"needs\": " + needs + " } },\n"
                + "  \"grounding\": { \"min_air_supply\": " + value("grounding.min_air_supply") + ", \"max_commands_per_think\": " + value("grounding.max_commands_per_think") + " },\n"
                + "  \"raise_ground\": { \"min_enemy_supply\": " + value("raise_ground.min_enemy_supply") + ", \"home_radius_tiles\": " + value("raise_ground.home_radius_tiles")
                + ", \"home_weight\": " + value("raise_ground.home_weight") + ", \"range_margin_tiles\": " + value("raise_ground.range_margin_tiles")
                + ", \"max_commands_per_think\": " + value("raise_ground.max_commands_per_think") + " },\n"
                + "  \"recast\": { \"min_enemy_layer_share\": " + value("recast.min_enemy_layer_share") + ", \"start_gap\": " + value("recast.start_gap") + ", \"stop_gap\": " + value("recast.stop_gap")
                + ", \"min_army_supply\": " + value("recast.min_army_supply") + ", \"safe_radius_tiles\": " + value("recast.safe_radius_tiles") + ", \"max_in_flight\": " + value("recast.max_in_flight")
                + ", \"order_interval_seconds\": " + value("recast.order_interval_seconds") + ", \"walk_timeout_seconds\": " + value("recast.walk_timeout_seconds")
                + ", \"range_margin_tiles\": " + value("recast.range_margin_tiles") + ", \"station_max\": " + value("recast.station_max")
                + ", \"max_commands_per_think\": " + value("recast.max_commands_per_think") + " }\n"
                + "},";
        }

        /// <summary>The text of aggressive_s5 with the earth plan's abilities object replaced by <paramref name="block"/> (any shipped block is removed first).</summary>
        /// <param name="block">The full "abilities" member text with its trailing comma, or empty for none.</param>
        private static string WithAbilities(string block)
        {
            // The shipped file text, unix line ends.
            string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", "aggressive_s5.json")).Replace("\r\n", "\n");
            // Start of a shipped abilities member. Range: -1 (none) or an index in the text.
            int start = text.IndexOf("\"abilities\": {", StringComparison.Ordinal);
            if (start >= 0)
            {
                // Index scanning to the matching closing brace. Range: start to text length.
                int i = text.IndexOf('{', start);
                // Nesting depth. Range: 1 upward while inside.
                int depth = 0;
                for (; i < text.Length; i++)
                {
                    if (text[i] == '{') { depth++; }
                    else if (text[i] == '}') { depth--; if (depth == 0) { break; } }
                }
                // End of the member, after its trailing comma. Range: an index in the text.
                int end = i + 1;
                if (text[end] == ',') { end++; }
                text = text.Substring(0, start) + text.Substring(end);
            }
            // The earth plan's support_needs line is the anchor (the last occurrence before the fire plan, which follows the earth plan since package F4).
            const string anchor = "\"support_needs\": {},";
            // Position of the anchor. Range: an index in the text.
            int at = text.LastIndexOf(anchor, text.IndexOf("\"fire\": {", StringComparison.Ordinal), StringComparison.Ordinal);
            Assert.That(at, Is.GreaterThan(0));
            return text.Substring(0, at + anchor.Length) + "\n" + block + text.Substring(at + anchor.Length);
        }

        /// <summary>Parses aggressive_s5 with the earth plan carrying <paramref name="block"/>.</summary>
        private static AiProfile Parsed(string block)
        {
            return AiProfile.Parse(WithAbilities(block), "ai/aggressive_s5.json", Data.Content);
        }

        /// <summary>A started greybox_1v1 simulation with the given factions in slots 0 and 1.</summary>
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

        /// <summary>The own unit view of an ID in a view.</summary>
        private static AiUnitView Own(AiWorldView view, EntityId id)
        {
            return view.OwnUnits.First(u => u.Id == id);
        }

        /// <summary>A1-1: every shipped profile parses; only the earth plan of the seven Earth-carrying profiles has abilities (added by package A2, inventory in A2-7), every other plan has none; a plan built with the old constructor arguments has none.</summary>
        [Test]
        public void A1_1_ShippedProfilesParseWithoutAbilities()
        {
            foreach (string id in Data.AiProfiles.Keys)
            {
                AiProfile profile = AiProfile.FromDataSet(Data, id);
                foreach (KeyValuePair<string, AiFactionPlan> pair in profile.Factions)
                {
                    if ((pair.Key == "earth" || pair.Key == "fire") && id.StartsWith("aggressive_s5", StringComparison.Ordinal) && pair.Value.Abilities != null)
                    {
                        continue;
                    }
                    Assert.That(pair.Value.Abilities, Is.Null, id + "/" + pair.Key);
                }
            }
            AiFactionPlan old = new AiFactionPlan("earth", "earth.quarrier", "earth.column_cluster", new List<AiBuildStep>(), new Dictionary<string, int> { ["earth.bruiser"] = 1 },
                Fix64.Zero, Fix64.One, 20);
            Assert.That(old.Abilities, Is.Null);
        }

        /// <summary>A1-2: the full block with the values of 1.3, 2, 3.2 and 4.4 parses and every key reads back its value.</summary>
        [Test]
        public void A1_2_FullBlockParsesAndReadsBack()
        {
            AiAbilityPlan? abilities = Parsed(Block()).RequireFaction("earth").Abilities;
            Assert.That(abilities, Is.Not.Null);
            AiCasterEntry guardian = abilities!.Casters["earth.guardian"];
            Assert.That(guardian.PerArmySupply, Is.EqualTo(16));
            Assert.That(guardian.Max, Is.EqualTo(2));
            Assert.That(guardian.Needs, Is.EqualTo(new[] { MovementLayer.Ground, MovementLayer.Water }));
            Assert.That(abilities.Grounding!.MinAirSupply, Is.EqualTo(3));
            Assert.That(abilities.Grounding.MaxCommandsPerThink, Is.EqualTo(4));
            AiRaiseUse raise = abilities.RaiseGround!;
            Assert.That(raise.MinEnemySupply, Is.EqualTo(Fix64.FromInt(4)));
            Assert.That(raise.HomeRadiusTiles, Is.EqualTo(Fix64.FromInt(12)));
            Assert.That(raise.HomeWeight, Is.EqualTo(Fix64.FromInt(2)));
            Assert.That(raise.RangeMarginTiles, Is.EqualTo(Fix64.Parse("0.5")));
            Assert.That(raise.MaxCommandsPerThink, Is.EqualTo(4));
            AiRecastUse recast = abilities.Recast!;
            Assert.That(recast.MinEnemyLayerShare, Is.EqualTo(Fix64.Parse("0.15")));
            Assert.That(recast.StartGap, Is.EqualTo(Fix64.Parse("0.15")));
            Assert.That(recast.StopGap, Is.EqualTo(Fix64.Parse("0.05")));
            Assert.That(recast.MinArmySupply, Is.EqualTo(12));
            Assert.That(recast.SafeRadiusTiles, Is.EqualTo(Fix64.FromInt(10)));
            Assert.That(recast.MaxInFlight, Is.EqualTo(3));
            Assert.That(recast.OrderIntervalSeconds, Is.EqualTo(Fix64.FromInt(5)));
            Assert.That(recast.WalkTimeoutSeconds, Is.EqualTo(Fix64.FromInt(30)));
            Assert.That(recast.RangeMarginTiles, Is.EqualTo(Fix64.Parse("0.5")));
            Assert.That(recast.StationMax, Is.EqualTo(1));
            Assert.That(recast.MaxCommandsPerThink, Is.EqualTo(4));
        }

        /// <summary>The (key, lowest bad value, highest bad value, lowest good value, highest good value) of every range in the spec's key tables.</summary>
        private static readonly string[][] Ranges =
        {
            new[] { "casters.per_army_supply", "0", "201", "1", "200" },
            new[] { "casters.max", "-1", "11", "0", "10" },
            new[] { "grounding.min_air_supply", "0", "201", "1", "200" },
            new[] { "grounding.max_commands_per_think", "-1", "41", "0", "40" },
            new[] { "raise_ground.min_enemy_supply", "0.49", "200.01", "0.5", "200" },
            new[] { "raise_ground.home_radius_tiles", "-0.01", "64.01", "0", "64" },
            new[] { "raise_ground.home_weight", "0.99", "10.01", "1", "10" },
            new[] { "raise_ground.range_margin_tiles", "-0.01", "4.01", "0", "4" },
            new[] { "raise_ground.max_commands_per_think", "-1", "41", "0", "40" },
            new[] { "recast.min_enemy_layer_share", "0.04", "1.01", "0.05", "1" },
            new[] { "recast.start_gap", "0.009", "1.01", "0.01", "1" },
            new[] { "recast.stop_gap", "-0.01", "0.16", "0", "0.15" },
            new[] { "recast.min_army_supply", "0", "201", "1", "200" },
            new[] { "recast.safe_radius_tiles", "1.99", "40.01", "2", "40" },
            new[] { "recast.max_in_flight", "0", "11", "1", "10" },
            new[] { "recast.order_interval_seconds", "-0.01", "120.01", "0", "120" },
            new[] { "recast.walk_timeout_seconds", "4.99", "300.01", "5", "300" },
            new[] { "recast.range_margin_tiles", "-0.01", "2.01", "0", "2" },
            new[] { "recast.station_max", "-1", "5", "0", "4" },
            new[] { "recast.max_commands_per_think", "-1", "41", "0", "40" },
        };

        /// <summary>A1-3 (ranges): one step below the minimum and above the maximum is rejected with a message naming the file and the key; the bounds themselves parse.</summary>
        [Test]
        public void A1_3_EveryKeyRangeIsEnforced([ValueSource(nameof(RangeKeys))] string key)
        {
            string[] row = Ranges.First(r => r[0] == key);
            string name = key.Substring(key.IndexOf('.') + 1);
            // stop_gap's upper bound is the start_gap value, so its bound tests keep start_gap at 0.15.
            foreach (string bad in new[] { row[1], row[2] })
            {
                DataValidationException error = Expect.Throws<DataValidationException>(() => Parsed(Block(new Dictionary<string, string> { [key] = bad })));
                Assert.That(error.Message, Does.Contain("ai/aggressive_s5.json"), key + " = " + bad);
                Assert.That(error.Message, Does.Contain(name), key + " = " + bad);
            }
            foreach (string good in new[] { row[3], row[4] })
            {
                // start_gap's lowest good value needs a stop_gap that is not above it.
                Dictionary<string, string> values = new Dictionary<string, string> { [key] = good };
                if (key == "recast.start_gap")
                {
                    values["recast.stop_gap"] = "0";
                }
                Expect.DoesNotThrow(() => Parsed(Block(values)));
            }
        }

        /// <summary>The keys of <see cref="Ranges"/>, for the range test cases.</summary>
        public static IEnumerable<string> RangeKeys => Ranges.Select(r => r[0]);

        /// <summary>A1-3 (shape): unknown members, an empty object, bad casters, bad needs and stop_gap above start_gap are rejected.</summary>
        [Test]
        public void A1_3_ShapeErrorsAreRejected()
        {
            // Rejects a block, with the file name in the message.
            Action<string, string, string> rejectNaming = (block, why, key) =>
            {
                DataValidationException error = Expect.Throws<DataValidationException>(() => Parsed(block));
                Assert.That(error.Message, Does.Contain("ai/aggressive_s5.json"), why);
                Assert.That(error.Message, Does.Contain(key), why + ": the message names " + key);
            };
            Action<string, string> reject = (block, why) => rejectNaming(block, why, string.Empty);
            reject("\"abilities\": {},", "empty abilities");
            reject(Block().Replace("\"abilities\": {", "\"abilities\": { \"extra\": {},"), "unknown member of abilities");
            reject(Block().Replace("\"grounding\": {", "\"grounding\": { \"extra\": 1,"), "unknown key of grounding");
            reject(Block().Replace("\"raise_ground\": {", "\"raise_ground\": { \"extra\": 1,"), "unknown key of raise_ground");
            reject(Block().Replace("\"recast\": {", "\"recast\": { \"extra\": 1,"), "unknown key of recast");
            reject(Block().Replace("\"max\": 2,", "\"max\": 2, \"extra\": 1,"), "unknown key of a caster entry");
            rejectNaming(Block(casterId: "skai.stormcaller"), "a unit of another faction", "casters");
            reject(Block(casterId: "earth.nothing"), "an unknown unit");
            rejectNaming(Block(casterId: "earth.forge_ring"), "a structure", "casters");
            rejectNaming(Block(casterId: "earth.quarrier"), "a worker", "casters");
            rejectNaming(Block(casterId: "earth.titan"), "an HQ", "casters");
            reject(Block(needs: "[\"sky\"]"), "an unknown layer");
            reject(Block(needs: "[\"air\", \"air\"]"), "a repeated layer");
            reject(Block(new Dictionary<string, string> { ["recast.start_gap"] = "0.04", ["recast.stop_gap"] = "0.05" }), "stop_gap above start_gap");
            // A caster that is also a support_units key.
            string text = WithAbilities(Block());
            // The earth plan's support_units line is the last occurrence before the fire plan; the caster is added there.
            int at = text.LastIndexOf("\"support_units\": {},", text.IndexOf("\"fire\": {", StringComparison.Ordinal), StringComparison.Ordinal);
            Assert.That(at, Is.GreaterThan(0));
            text = text.Substring(0, at) + "\"support_units\": { \"earth.guardian\": 16 }," + text.Substring(at + "\"support_units\": {},".Length);
            DataValidationException both = Expect.Throws<DataValidationException>(() => AiProfile.Parse(text, "ai/aggressive_s5.json", Data.Content));
            Assert.That(both.Message, Does.Contain("support_units"));
            // Nine casters: more than eight entries are rejected (the data has fewer mobile earth units, so the count check fires first).
            string many = string.Join(", ", Enumerable.Range(0, 9).Select(i => "\"earth.unit" + i + "\": { \"per_army_supply\": 16, \"max\": 2, \"needs\": [] }"));
            reject("\"abilities\": { \"casters\": { " + many + " } },", "nine casters");
        }

        /// <summary>A1-4: WithOrders and the forced-opening copy keep the same Abilities object.</summary>
        [Test]
        public void A1_4_CopiesKeepTheAbilitiesObject()
        {
            AiProfile profile = Parsed(Block());
            AiFactionPlan plan = profile.RequireFaction("earth");
            Assert.That(plan.Abilities, Is.Not.Null);
            Assert.That(plan.WithOrders(plan.BuildOrder, plan.Composition).Abilities, Is.SameAs(plan.Abilities));
            AiProfile forced = profile.WithForcedOpenings(new Dictionary<string, string> { ["earth"] = "earth_standard" });
            Assert.That(forced.RequireFaction("earth").Abilities, Is.SameAs(plan.Abilities));
        }

        /// <summary>A1-5: the raise ready tick of an own Guardian (0, then the mechanic's value after a raise), enemies and a Skai-versus-Water game show 0, and the tuning fields equal earth.json.</summary>
        [Test]
        public void A1_5_ViewShowsRaiseReadyTickAndTuning()
        {
            Simulation sim = Greybox("earth", "skai");
            EntityId guardian = Spawn(sim, "earth.guardian", P0, "16.5", "17.5");
            EntityId talon = Spawn(sim, "skai.talon_archer", P1, "20.5", "17.5");
            AiWorldView before = AiWorldView.Build(sim, P0);
            Assert.That(Own(before, guardian).RaiseReadyTick, Is.EqualTo(0));
            Assert.That(before.VisibleEnemies.Count, Is.GreaterThan(0), "the Talon is visible");
            Assert.That(before.VisibleEnemies.All(u => u.RaiseReadyTick == 0), Is.True);
            // The raise, accepted on tick T (the tick the command is submitted for).
            int t = sim.Clock.Tick;
            sim.Submit(new RaiseGroundCommand(t, P0, _sequence++, guardian, new FixVec2(Fix64.Parse("20.5"), Fix64.Parse("17.5"))));
            sim.Step();
            Assert.That(sim.Events.Current.OfType<GroundRaisedEvent>().Count(), Is.EqualTo(1));
            AiWorldView after = AiWorldView.Build(sim, P0);
            Assert.That(after.Tick, Is.EqualTo(t + 1));
            Assert.That(sim.Mechanics.TryGetValue(TailoringMechanic.MechanicId, out IFactionMechanic? mechanic), Is.True);
            Assert.That(((TailoringMechanic)mechanic!).TryGetRaiseReadyTick(guardian, out int ready), Is.True);
            Assert.That(Own(after, guardian).RaiseReadyTick, Is.EqualTo(ready));
            Assert.That(ready, Is.EqualTo(t + 900));
            Assert.That(after.VisibleEnemies.All(u => u.RaiseReadyTick == 0), Is.True);
            Assert.That(after.RaiseUnitIds, Is.EqualTo(new[] { "earth.guardian" }));
            Assert.That(after.RaiseRangeTiles, Is.EqualTo(Fix64.FromInt(6)));
            Assert.That(after.RaiseRadiusTiles, Is.EqualTo(1));
            Assert.That(after.RaiseDurationTicks, Is.EqualTo(600));
            Assert.That(after.RecastStationIds, Is.EqualTo(new[] { "earth.shaping_structure" }));
            Assert.That(after.RecastRangeTiles, Is.EqualTo(Fix64.FromInt(3)));
            Assert.That(after.RecastCostFraction, Is.EqualTo(Fix64.Parse("0.25")));
            Assert.That(after.RecastPaysCostDifference, Is.True);
            // A Skai-versus-Water match: no tailoring mechanic, every unit shows 0.
            Simulation other = Greybox("skai", "water");
            Spawn(other, "skai.talon_archer", P0, "16.5", "17.5");
            Spawn(other, "water.grasper", P1, "17.5", "17.5");
            AiWorldView plain = AiWorldView.Build(other, P0);
            Assert.That(plain.OwnUnits.Count, Is.GreaterThan(0));
            Assert.That(plain.OwnUnits.All(u => u.RaiseReadyTick == 0), Is.True);
            Assert.That(plain.VisibleEnemies.All(u => u.RaiseReadyTick == 0), Is.True);
        }

        /// <summary>A1-6: the RaiseGround and RecastUnit intents become the right commands, with consecutive sequence numbers through the writer.</summary>
        [Test]
        public void A1_6_IntentsBecomeCommands()
        {
            EntityId g = new EntityId(5);
            EntityId s = new EntityId(9);
            FixVec2 p = new FixVec2(Fix64.Parse("7.5"), Fix64.Parse("3.5"));
            RaiseGroundCommand raise = (RaiseGroundCommand)AiIntent.RaiseGround(g, p).ToCommand(10, P0, 3);
            Assert.That(raise.Caster, Is.EqualTo(g));
            Assert.That(raise.Target, Is.EqualTo(p));
            Assert.That(raise.Tick, Is.EqualTo(10));
            RecastUnitCommand recast = (RecastUnitCommand)AiIntent.RecastUnit(g, s, "earth.lancer").ToCommand(10, P0, 4);
            Assert.That(recast.Unit, Is.EqualTo(g));
            Assert.That(recast.Station, Is.EqualTo(s));
            Assert.That(recast.Into, Is.EqualTo("earth.lancer"));
            Assert.That((int)AiIntentKind.RaiseGround, Is.EqualTo(12));
            Assert.That((int)AiIntentKind.RecastUnit, Is.EqualTo(13));
            ListCommandSink sink = new ListCommandSink(20);
            AiMemory memory = new AiMemory { NextSequence = 7 };
            List<Command> written = AiCommandWriter.Write(new List<AiIntent> { AiIntent.RaiseGround(g, p), AiIntent.RecastUnit(g, s, "earth.lancer") }, P0, sink, memory);
            Assert.That(written.Select(c => c.Sequence), Is.EqualTo(new uint[] { 7, 8 }));
            Assert.That(written[0], Is.InstanceOf<RaiseGroundCommand>());
            Assert.That(written[1], Is.InstanceOf<RecastUnitCommand>());
        }

        /// <summary>A1-9: one accepted raise and one accepted recast give raise_ground 1 and recast 1 for the Earth slot; the detectors apply to earth only and come after the old ones.</summary>
        [Test]
        public void A1_9_DetectorsCountRaiseAndRecast()
        {
            Simulation sim = Greybox("earth", "skai");
            sim.Players.TryGet(P0, out Player? earth);
            earth!.AddResource(ResourceKind.Common, 1000);
            earth.AddResource(ResourceKind.Rare, 500);
            EntityId guardian = Spawn(sim, "earth.guardian", P0, "16.5", "17.5");
            EntityId station = Spawn(sim, "earth.shaping_structure", P0, "10.5", "10.5");
            EntityId sentinel = Spawn(sim, "earth.sentinel", P0, "12.5", "10.5");
            SummaryObserver observer = new SummaryObserver(60, new[] { 60 });
            observer.Begin(sim);
            sim.Submit(new RaiseGroundCommand(sim.Clock.Tick, P0, _sequence++, guardian, new FixVec2(Fix64.Parse("20.5"), Fix64.Parse("17.5"))));
            sim.Submit(new RecastUnitCommand(sim.Clock.Tick, P0, _sequence++, sentinel, station, "earth.lancer"));
            for (int i = 0; i < 5; i++)
            {
                observer.AfterThink(new List<IPlayerController>());
                sim.Step();
                observer.AfterStep(sim);
            }
            GameSummary[] summaries = observer.Finish(sim.Clock.Tick);
            Assert.That(summaries[0].Mechanics["raise_ground"], Is.EqualTo(1));
            Assert.That(summaries[0].Mechanics["recast"], Is.EqualTo(1));
            Assert.That(summaries[1].Mechanics.ContainsKey("raise_ground"), Is.False);
            foreach (string id in new[] { "raise_ground", "recast" })
            {
                Assert.That(MechanicDetectors.Require(id).Applicable(Data.Content, "earth", true), Is.True, id);
                Assert.That(MechanicDetectors.Require(id).Applicable(Data.Content, "skai", true), Is.False, id);
                Assert.That(MechanicDetectors.Require(id).Applicable(Data.Content, "water", true), Is.False, id);
            }
            Assert.That(MechanicDetectors.All.Select(d => d.Id).TakeLast(5), Is.EqualTo(new[] { "raise_ground", "recast", "scorching", "burnout", "burnout_doused" }));
            Assert.That(MechanicDetectors.All.Select(d => d.Id).Take(4), Is.EqualTo(new[] { "downdraft", "wave", "drench", "splash" }));
        }
    }
}
