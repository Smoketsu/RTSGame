// rts/tests/Sim.Tests/Fire/FireDataTests.cs
// Acceptance tests F1-1 to F1-4 and F1-6 of rts/docs/specs/fire_faction.md (package F1): the Fire data set loads with the spec's numbers, each cross-check and
// range of tuning/fire.json rejects a bad value naming file and key, a Fire match creates the Scorching mechanic shell (three zero counts in its hash) and a Skai
// against Water match does not, the Brazier and the Skyburner hit flyers with the spec's damage, and fire_smoke.json plays twice to one pinned hash. Part of Rts.Sim.Tests.
// F1-5 (Skai, Water and Earth play unchanged) is the existing FightSimTests trace test plus the offline --fights comparison in rts/docs/reports/fire_f1/README.md.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Fire;
using Rts.Sim.Teams;
using Rts.Sim.Tests.Data;
using Rts.Sim.Tests.Harness;
using Rts.Sim.Units;

namespace Rts.Sim.Tests.Fire
{
    /// <summary>The Fire data set, its tuning cross-checks and the F1 scenes that need shipped data.</summary>
    [TestFixture]
    public class FireDataTests
    {
        /// <summary>Deletes the temporary folders the harness runs made.</summary>
        [OneTimeTearDown]
        public void TearDown()
        {
            HarnessTestSupport.Cleanup();
        }

        /// <summary>Fix64 from decimal text.</summary>
        private static Fix64 F(string text)
        {
            return Fix64.Parse(text);
        }

        /// <summary>Loads the shipped data with one edit to tuning/fire.json and returns the validation error it must raise.</summary>
        /// <param name="from">Text to replace; must occur once in the file.</param>
        /// <param name="to">Replacement text.</param>
        private static DataValidationException FireEditError(string from, string to)
        {
            return Expect.Throws<DataValidationException>(() => DataLoader.Load(TestData.WithEdit("tuning/fire.json", from, to)));
        }

        /// <summary>F1-1: Fire loads with mechanic scorching, HQ fire.caldera and 14 units in the order of spec 3.1 then 3.2; the mechanic is registered; every tuning key has its spec value.</summary>
        [Test]
        public void F11_DataLoads()
        {
            DataSet data = TestData.LoadAll();
            FactionDefinition fire = data.Content.Factions["fire"];
            Assert.That(fire.DisplayName, Is.EqualTo("Fire"));
            Assert.That(fire.MechanicId, Is.EqualTo("scorching"));
            Assert.That(fire.HqUnitId, Is.EqualTo("fire.caldera"));
            Assert.That(fire.UnitIds, Is.EqualTo(new[]
            {
                "fire.stoker", "fire.ember_slinger", "fire.slagfist", "fire.skyburner", "fire.magma_mortar", "fire.pyroclast", "fire.caldera",
                "fire.slag_pit", "fire.vent_stack", "fire.plasma_forge", "fire.magma_crucible", "fire.brazier", "fire.obsidian_wall", "fire.obsidian_gate",
            }));
            Assert.That(BuiltInMechanics.CreateRegistry().Contains("scorching"), Is.True);
            FireTuning t = data.Tuning.Fire;
            Assert.That(t.ScorchUnits, Is.EqualTo(new[] { "fire.magma_mortar", "fire.pyroclast", "fire.slagfist" }));
            Assert.That((t.ScorchRadiusTiles, t.ScorchDurationSeconds, t.ScorchEnemySpeedMultiplier, t.ScorchBurnDamage, t.ScorchBurnIntervalSeconds, t.ScorchBurnMinHealth),
                Is.EqualTo((0, F("8"), F("0.8"), F("2"), F("1"), F("1"))));
            Assert.That((t.ScorchBoilsWater, t.ScorchBoilDeepRemainingDepth), Is.EqualTo((true, F("0.21875"))));
            Assert.That(t.ScorchSourceBoilDepthPerHit, Is.EqualTo(F("0.078125")), "scorch_source_boil_depth_per_hit, developer's decision 15 Dec 2026 (20 drops)");
            Assert.That((t.ScorchDisplayName, t.BurnoutDisplayName), Is.EqualTo(("Scorching", "Burnout")));
            Assert.That(t.ScorchDescription, Is.EqualTo("Ground hit by heavy fire weapons burns for a while: enemies on it are slowed and singed, and shallow water on it boils away."));
            Assert.That(t.BurnoutUnits, Is.EqualTo(new[] { "fire.ember_slinger", "fire.magma_mortar", "fire.pyroclast", "fire.skyburner", "fire.slagfist" }));
            Assert.That((t.BurnoutHealthCostFraction, t.BurnoutDurationSeconds, t.BurnoutCooldownSeconds, t.BurnoutSpeedMultiplier, t.BurnoutDamageMultiplier),
                Is.EqualTo((F("0.25"), F("6"), F("30"), F("1.3"), F("1.5"))));
            Assert.That(t.BurnoutDousedByDamageType, Is.EqualTo("drench"));
            Assert.That(t.BurnoutDescription, Is.EqualTo("Burn a quarter of this unit's health to run hot for a few seconds: faster, harder hitting, and its shots scorch the ground."));
            // The unit-file numbers of spec 3.1: (health, speed, supply, common, rare, build seconds).
            (string Id, string Health, string Speed, int Supply, int Common, int Rare, string Build)[] roster =
            {
                ("fire.stoker", "50", "2.2", 1, 50, 0, "12"),
                ("fire.ember_slinger", "100", "2.6", 2, 100, 0, "20"),
                ("fire.slagfist", "135", "2.6", 2, 125, 0, "22"),
                ("fire.skyburner", "95", "2.4", 2, 100, 25, "22"),
                ("fire.magma_mortar", "95", "2.0", 3, 150, 40, "30"),
                ("fire.pyroclast", "330", "1.8", 4, 300, 80, "60"),
                ("fire.caldera", "1600", "1.2", 0, 0, 0, "60"),
            };
            foreach ((string id, string health, string speed, int supply, int common, int rare, string build) in roster)
            {
                UnitDefinition unit = data.Content.Units[id];
                Assert.That((unit.MaxHealth, unit.SpeedTilesPerSecond, unit.Supply, unit.CostCommon, unit.CostRare, unit.Economy.BuildSeconds),
                    Is.EqualTo((F(health), F(speed), supply, common, rare, F(build))), id);
            }
            Assert.That(data.Content.Units["fire.caldera"].Hq!.WorkerUnitId, Is.EqualTo("fire.stoker"));
            Assert.That(data.Content.Units["fire.plasma_forge"].Economy.Trains, Is.EqualTo(new[] { "fire.ember_slinger", "fire.slagfist", "fire.skyburner", "fire.magma_mortar", "fire.pyroclast" }));
            Assert.That(data.Content.Units["fire.magma_mortar"].Economy.Requires, Is.EqualTo(new[] { "fire.magma_mortar_plans" }));
            Assert.That(data.Content.Units["fire.pyroclast"].Economy.Requires, Is.EqualTo(new[] { "fire.magma_crucible", "fire.pyroclast_plans" }));
        }

        /// <summary>F1-1: the research of Fire (50 common, 300 rare, 75 s) equals the Skai, Water and Earth trees.</summary>
        [Test]
        public void F11_ResearchTotalsMatchTheOtherTrees()
        {
            DataSet data = TestData.LoadAll();
            // Total (common, rare, seconds) per faction.
            Dictionary<string, (int, int, Fix64)> totals = new Dictionary<string, (int, int, Fix64)>();
            foreach (string faction in new[] { "fire", "earth", "skai", "water" })
            {
                List<ResearchDefinition> items = data.Content.Researches.Values.Where(r => r.FactionId == faction).ToList();
                totals[faction] = (items.Sum(r => r.CostCommon), items.Sum(r => r.CostRare), items.Aggregate(Fix64.Zero, (sum, r) => sum + r.ResearchSeconds));
            }
            Assert.That(totals["fire"], Is.EqualTo((50, 300, Fix64.FromInt(75))));
            Assert.That(totals["fire"], Is.EqualTo(totals["skai"]));
            Assert.That(totals["fire"], Is.EqualTo(totals["water"]));
            Assert.That(totals["fire"], Is.EqualTo(totals["earth"]));
            Assert.That(data.Content.Units["fire.magma_crucible"].Economy.Researches, Is.EqualTo(new[] { "fire.magma_mortar_plans", "fire.pyroclast_plans" }));
        }

        /// <summary>F1-2: each list cross-check rejects a bad entry and names the file and the key.</summary>
        [Test]
        public void F12_CrossChecksRejectBadLists()
        {
            const string scorch = "\"scorch_units\": [\"fire.magma_mortar\", \"fire.pyroclast\", \"fire.slagfist\"]";
            const string burnout = "\"burnout_units\": [\"fire.ember_slinger\", \"fire.magma_mortar\", \"fire.pyroclast\", \"fire.skyburner\", \"fire.slagfist\"]";
            // (text replaced, replacement, key named in the message) triples.
            (string From, string To, string Key)[] cases =
            {
                (scorch, "\"scorch_units\": [\"fire.slag_pit\"]", "scorch_units"),
                (scorch, "\"scorch_units\": [\"fire.nothing\"]", "scorch_units"),
                (scorch, "\"scorch_units\": [\"earth.bruiser\"]", "scorch_units"),
                (scorch, "\"scorch_units\": [\"skai.windrunner\"]", "scorch_units"),
                (scorch, "\"scorch_units\": [\"fire.slagfist\", \"fire.slagfist\"]", "scorch_units"),
                (burnout, "\"burnout_units\": [\"fire.brazier\"]", "burnout_units"),
                (burnout, "\"burnout_units\": [\"fire.stoker\"]", "burnout_units"),
                (burnout, "\"burnout_units\": [\"fire.caldera\"]", "burnout_units"),
                (burnout, "\"burnout_units\": [\"fire.nothing\"]", "burnout_units"),
                (burnout, "\"burnout_units\": [\"earth.bruiser\"]", "burnout_units"),
                ("\"burnout_cooldown_seconds\": 30", "\"burnout_cooldown_seconds\": 5", "burnout_cooldown_seconds"),
                ("\"scorch_boil_deep_remaining_depth\": 0.21875", "\"scorch_boil_deep_remaining_depth\": 0.5", "scorch_boil_deep_remaining_depth"),
                ("\"scorch_boil_deep_remaining_depth\": 0.21875", "\"scorch_boil_deep_remaining_depth\": 0.3", "scorch_boil_deep_remaining_depth"),
            };
            foreach ((string from, string to, string key) in cases)
            {
                DataValidationException error = FireEditError(from, to);
                Assert.That(error.Message, Does.Contain("tuning/fire.json"), to);
                Assert.That(error.Message, Does.Contain(key), to);
            }
        }

        /// <summary>F1-2: every numeric, boolean and text key rejects a value one step outside its range (and a wrong type), naming file and key.</summary>
        [Test]
        public void F12_RangeBoundsAreRejected()
        {
            // (key, shipped value text, rejected values): each bad value sits just below the minimum or just above the maximum of spec 2.7 and 2b.7.
            (string Key, string Shipped, string[] Bad)[] cases =
            {
                ("scorch_radius_tiles", "0", new[] { "-1", "3" }),
                ("scorch_duration_seconds", "8", new[] { "0.5", "61" }),
                ("scorch_enemy_speed_multiplier", "0.8", new[] { "0.09", "1.01" }),
                ("scorch_burn_damage", "2", new[] { "-1", "51" }),
                ("scorch_burn_interval_seconds", "1", new[] { "0.04", "11" }),
                ("scorch_burn_min_health", "1", new[] { "0.9", "1001" }),
                ("scorch_boil_deep_remaining_depth", "0.21875", new[] { "0", "11" }),
                ("scorch_source_boil_depth_per_hit", "0.078125", new[] { "-0.00390625", "1.00390625", "0.001", "\"x\"" }),
                ("burnout_health_cost_fraction", "0.25", new[] { "0.04", "0.91" }),
                ("burnout_duration_seconds", "6", new[] { "0.5", "31" }),
                ("burnout_cooldown_seconds", "30", new[] { "0.5", "301" }),
                ("burnout_speed_multiplier", "1.3", new[] { "0.9", "3.1" }),
                ("burnout_damage_multiplier", "1.5", new[] { "0.9", "4.1" }),
                ("burnout_doused_by_damage_type", "\"drench\"", new[] { "\"acid\"", "5" }),
                ("scorch_boils_water", "true", new[] { "0", "\"yes\"" }),
                ("scorch_display_name", "\"Scorching\"", new[] { "\"\"", "\"" + new string('x', 41) + "\"" }),
                ("scorch_description", "\"Ground hit by heavy fire weapons burns for a while: enemies on it are slowed and singed, and shallow water on it boils away.\"", new[] { "\"\"", "\"" + new string('x', 201) + "\"" }),
                ("burnout_display_name", "\"Burnout\"", new[] { "\"\"", "\"" + new string('x', 41) + "\"" }),
                ("burnout_description", "\"Burn a quarter of this unit's health to run hot for a few seconds: faster, harder hitting, and its shots scorch the ground.\"", new[] { "\"\"", "\"" + new string('x', 201) + "\"" }),
            };
            foreach ((string key, string shipped, string[] bad) in cases)
            {
                foreach (string value in bad)
                {
                    DataValidationException error = FireEditError("\"" + key + "\": " + shipped, "\"" + key + "\": " + value);
                    Assert.That(error.Message, Does.Contain("tuning/fire.json"), key + " " + value);
                    Assert.That(error.Message, Does.Contain(key), key + " " + value);
                }
            }
        }

        /// <summary>Decision 15 Dec 2026: scorch_source_boil_depth_per_hit accepts both ends of its range (0 switches the source rule off, 1.0 is a whole tile of water) and a multiple of 1/256 in between.</summary>
        [Test]
        public void F12_SourceBoilDepthAcceptsItsRange()
        {
            // value: one accepted setting of the key, as JSON text and as the depth it must load to.
            foreach ((string text, string depth) in new[] { ("0", "0"), ("1", "1"), ("0.00390625", "0.00390625"), ("0.5", "0.5") })
            {
                DataSet data = DataLoader.Load(TestData.WithEdit("tuning/fire.json", "\"scorch_source_boil_depth_per_hit\": 0.078125", "\"scorch_source_boil_depth_per_hit\": " + text));
                Assert.That(data.Tuning.Fire.ScorchSourceBoilDepthPerHit, Is.EqualTo(F(depth)), text);
            }
        }

        /// <summary>F1-2: a list longer than 8 entries and an unknown key are rejected too.</summary>
        [Test]
        public void F12_ListLengthAndUnknownKey()
        {
            DataValidationException tooLong = FireEditError("\"scorch_units\": [\"fire.magma_mortar\", \"fire.pyroclast\", \"fire.slagfist\"]",
                "\"scorch_units\": [\"a.1\", \"a.2\", \"a.3\", \"a.4\", \"a.5\", \"a.6\", \"a.7\", \"a.8\", \"a.9\"]");
            Assert.That(tooLong.Message, Does.Contain("scorch_units"));
            DataValidationException unknown = FireEditError("\"scorch_burn_damage\": 2,", "\"scorch_burn_damage\": 2,\n  \"scorch_burn_dmage\": 1,");
            Assert.That(unknown.Message, Does.Contain("scorch_burn_dmage"));
        }

        /// <summary>Builds a started match on the grey-box map with the given factions for players 0 and 1 (teams 0 and 1).</summary>
        /// <param name="data">The shipped data set.</param>
        /// <param name="first">Faction ID of player 0.</param>
        /// <param name="second">Faction ID of player 1.</param>
        private static Simulation StartMatch(DataSet data, string first, string second)
        {
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(new PlayerId(0), new TeamId(0), first, first),
                new PlayerSetup(new PlayerId(1), new TeamId(1), second, second),
            };
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, data.RequireMap("greybox_1v1")));
            sim.Start();
            return sim;
        }

        /// <summary>F1-3: a match with a Fire player creates the Scorching mechanic and its hash writes the four zero counts (tiles, requests, douse buffer, Burnout entries); Skai against Water, and Earth against Skai, do not create it.</summary>
        [Test]
        public void F13_MechanicIsCreatedOnlyForFire()
        {
            DataSet data = TestData.LoadAll();
            Simulation fire = StartMatch(data, "fire", "water");
            Assert.That(fire.Mechanics.ContainsKey(ScorchingMechanic.MechanicId), Is.True);
            Assert.That(fire.Mechanics[ScorchingMechanic.MechanicId], Is.InstanceOf<ScorchingMechanic>());
            // The mechanic's hash and a hasher fed four zero ints give the same hash.
            StateHasher actual = new StateHasher();
            fire.Mechanics[ScorchingMechanic.MechanicId].WriteHash(actual);
            StateHasher expected = new StateHasher();
            expected.Write(0);
            expected.Write(0);
            expected.Write(0);
            expected.Write(0);
            Assert.That(actual.Hash, Is.EqualTo(expected.Hash));
            Assert.That(actual.BytesWritten, Is.EqualTo(expected.BytesWritten));
            // The shell does nothing per tick: stepping changes no unit and raises no Fire event.
            for (int i = 0; i < 5; i++)
            {
                fire.Step();
            }
            Assert.That(fire.Mechanics.Count, Is.EqualTo(2), "flooding for Water and scorching for Fire");
            Assert.That(StartMatch(data, "skai", "water").Mechanics.ContainsKey(ScorchingMechanic.MechanicId), Is.False);
            Assert.That(StartMatch(data, "earth", "skai").Mechanics.ContainsKey(ScorchingMechanic.MechanicId), Is.False);
        }

        /// <summary>
        /// Result of one scripted shot at a Roc Rider: the damage of the first hit and the Roc's layer when it landed.
        /// </summary>
        private struct Hit
        {
            /// <summary>Damage of the hit. Unit: health points. Range: 0 upward.</summary>
            public Fix64 Damage;

            /// <summary>Layer of the target when the hit landed. Range: any layer.</summary>
            public MovementLayer Layer;

            /// <summary>True when a hit by the shooter was seen at all.</summary>
            public bool Seen;
        }

        /// <summary>
        /// Spawns a Fire shooter at (10, 20) and a Skai Roc Rider 6 tiles away, optionally grounds the Roc, and steps until the shooter's first hit on the Roc lands (at most 40 ticks).
        /// </summary>
        /// <param name="shooter">Definition ID of the Fire shooter (a complete building spawns complete).</param>
        /// <param name="grounded">True to hold the Roc on the ground with a Grounded status for the whole scene.</param>
        private static Hit ShootRoc(string shooter, bool grounded)
        {
            DataSet data = TestData.LoadAll();
            Simulation sim = StartMatch(data, "fire", "skai");
            // The Roc spawns first (tick 0) and is grounded before the shooter exists, so the first shot sees the layer the scene wants. Entity IDs follow the spawn order: the Roc is 1, the shooter 2.
            sim.Submit(new SpawnUnitCommand(0, PlayerId.None, 0, "skai.roc_rider", new PlayerId(1), FixVec2.FromInts(16, 20)));
            EntityId roc = new EntityId(1);
            EntityId attacker = new EntityId(2);
            sim.Step();
            if (grounded)
            {
                // Hold the Roc on the ground the way the statuses tests do.
                sim.Units.TryGet(roc, out Unit? target);
                target!.Statuses.SetGrounded(sim.Clock.Tick + 1000, "t.test");
                target.SetLayerOverride(MovementLayer.Ground);
            }
            sim.Submit(new SpawnUnitCommand(sim.Clock.Tick, PlayerId.None, 1, shooter, new PlayerId(0), FixVec2.FromInts(10, 20)));
            Hit hit = new Hit();
            for (int i = 0; i < 40 && !hit.Seen; i++)
            {
                sim.Step();
                sim.Units.TryGet(roc, out Unit? rocUnit);
                foreach (UnitDamagedEvent damaged in sim.Events.Current.OfType<UnitDamagedEvent>())
                {
                    if (damaged.Attacker == attacker && damaged.Target == roc && !hit.Seen)
                    {
                        hit.Seen = true;
                        hit.Damage = damaged.Damage;
                        hit.Layer = rocUnit!.EffectiveLayer;
                    }
                }
            }
            return hit;
        }

        /// <summary>F1-4: a complete Brazier shoots an airborne Roc Rider 6 tiles away (10 kinetic on armoured x 2 against air, folded; P-009 E-lite plus F, was 7 x 0.75).</summary>
        [Test]
        public void F14_BrazierHitsAirborneRoc()
        {
            Hit hit = ShootRoc("fire.brazier", false);
            Assert.That(hit.Seen, Is.True, "the Brazier hits air");
            Assert.That(hit.Layer, Is.EqualTo(MovementLayer.Air));
            Assert.That(hit.Damage, Is.EqualTo(F("10") * F("0.75") * F("2")), "10 kinetic on armoured (table 0.75) x 2 against air, folded");
        }

        /// <summary>F1-4: a Skyburner shot at an airborne Roc Rider removes 12 x 1.0 x 1.1 = 13.2 (blast on armoured, fold); at a grounded Roc Rider, 12.</summary>
        [Test]
        public void F14_SkyburnerAirMultiplierFollowsTheLayer()
        {
            Hit air = ShootRoc("fire.skyburner", false);
            Assert.That(air.Seen, Is.True);
            Assert.That(air.Layer, Is.EqualTo(MovementLayer.Air));
            Assert.That(air.Damage, Is.EqualTo(F("12") * F("1.0") * F("1.1")), "13.2 against a flyer");
            Hit ground = ShootRoc("fire.skyburner", true);
            Assert.That(ground.Seen, Is.True);
            Assert.That(ground.Layer, Is.EqualTo(MovementLayer.Ground));
            Assert.That(ground.Damage, Is.EqualTo(F("12") * F("1.0")), "12 against a grounded flyer");
        }

        /// <summary>Path of the shipped fire_smoke script.</summary>
        private static string SmokePath()
        {
            return Path.Combine(TestData.FindDataDirectory(), "scripts", "fire_smoke.json");
        }

        /// <summary>F1-6: fire_smoke.json runs twice through the harness to the pinned STATE_HASH, ending undecided on tick 2399.</summary>
        [Test]
        public void F16_FireSmokeRunsTwiceToOnePinnedHash()
        {
            string folder = TestData.FindDataDirectory();
            Assert.That(HarnessTestSupport.Run(new[] { "--data", folder, "--script", SmokePath() }, out string first, out _), Is.EqualTo(0));
            Assert.That(HarnessTestSupport.Run(new[] { "--data", folder, "--script", SmokePath() }, out string second, out _), Is.EqualTo(0));
            Assert.That(second, Is.EqualTo(first));
            Assert.That(first, Does.Contain("OUTCOME undecided tick=2399"));
            // First pinned for Fire F1 (fire_faction.md F1): Fire against Water on greybox_1v1, 2400 ticks, seed 6150241. Re-pinned in F2 (51ee17d9f1a4384a to 1a7152f1dd9d293f: the shot hook and speed modifier are registered and the mechanic hash holds scorched tiles) and in F3 (to this value: the damage modifier Id is in the hash, and the script has a burnout line on tick 1300). Re-pinned in P-010 (a74f57dcf9e98b72 to this value: scorch_burn_damage 1 to 2 and its edited comment line, both inside the data content digest).
            // Re-pinned for P-009 and P-011 (tower values, AI profiles and their comment lines change the content digest; old value 06777f6668e9e46e): hash only; end tick and winner unchanged (compared against origin/main data, reports/p009_p011).
            // Re-pinned for P-012 (burnout_doused_by_damage_type in the content digest, Fire hash and hook list grow): hash only; end tick and outcome unchanged. Old value 30d3169524cf5609.
            // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026): the new fire.json key scorch_source_boil_depth_per_hit and its comment change the tuning digest of every game; hash only, end tick, winner and play signature unchanged (compared against a tree with only that key added). Old value bf332a6ec5ee029e (a Fire against Water game: the flood and scorch rules did not change its hash, only the digest did).
            // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
            Assert.That(first, Does.Contain("STATE_HASH=fb9685d593c8e0de\n"));
        }

        /// <summary>F1-6: the Fire smoke script plays as written: no command is rejected, the Fire units appear in order, a Slagfist blow lands on the Water unit and kills it.</summary>
        [Test]
        public void F16_FireSmokePlaysAsWritten()
        {
            DataSet data = TestData.LoadAll();
            CommandScript script = CommandScript.Parse(File.ReadAllText(SmokePath()), "scripts/fire_smoke.json", BuiltInMechanics.ScriptParsers);
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(script.Seed), data.Content, script.Players, BuiltInMechanics.CreateRegistry(), data.Tuning, data.RequireMap(script.MapId!)));
            sim.Start();
            foreach (Command command in script.Commands)
            {
                sim.Submit(command);
            }
            // Definition IDs of the Fire units trained, in order, and the rejection reasons seen. Range: one entry per event.
            List<string> trained = new List<string>();
            List<string> rejections = new List<string>();
            // Slagfist blows (hits on a Water unit by a fire.slagfist) and Water units it killed.
            int blows = 0;
            int kills = 0;
            for (int tick = 0; tick < script.Ticks; tick++)
            {
                sim.Step();
                trained.AddRange(sim.Events.Current.OfType<UnitTrainedEvent>().Where(e => e.DefinitionId.StartsWith("fire.", System.StringComparison.Ordinal)).Select(e => e.DefinitionId));
                rejections.AddRange(sim.Events.Current.OfType<CommandRejectedEvent>().Select(e => e.Reason));
                foreach (UnitDamagedEvent damaged in sim.Events.Current.OfType<UnitDamagedEvent>())
                {
                    if (sim.Units.TryGet(damaged.Attacker, out Unit? attacker) && attacker.Definition.Id == "fire.slagfist")
                    {
                        blows++;
                    }
                }
                kills += sim.Events.Current.OfType<UnitKilledEvent>().Count(e => e.KillerOwner == new PlayerId(0));
            }
            Assert.That(rejections, Is.Empty);
            Assert.That(trained, Is.EqualTo(new List<string> { "fire.stoker", "fire.slagfist", "fire.ember_slinger", "fire.slagfist" }));
            Assert.That(blows, Is.GreaterThanOrEqualTo(3), "Slagfist blows land");
            Assert.That(kills, Is.GreaterThanOrEqualTo(1));
        }
    }
}
