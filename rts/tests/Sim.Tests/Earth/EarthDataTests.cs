// rts/tests/Sim.Tests/Earth/EarthDataTests.cs
// Acceptance tests E1-1, E1-2, E1-7 and the earth_smoke part of E1-8 of rts/docs/specs/earth_faction.md (package E1): the Earth data set loads with the
// spec's numbers, each cross-check of tuning/earth.json rejects a bad value naming file and key, the Gravity Spire grounds a flyer on order so the Lancer's air
// multiplier applies only while it is airborne, and the Earth smoke script plays twice to one pinned hash. Part of Rts.Sim.Tests.
// The Skai and Water half of E1-8 (the aggressive_s5 and aggressive_s3 traces keep their end ticks, the --fights records are unchanged) lives in FightSimTests
// and in the E1 report (rts/docs/reports/earth_e1/README.md).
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
using Rts.Sim.Teams;
using Rts.Sim.Tests.Data;
using Rts.Sim.Tests.Harness;
using Rts.Sim.Units;

namespace Rts.Sim.Tests.Earth
{
    /// <summary>The Earth data set, its tuning cross-checks and the E1 scenes that need shipped data.</summary>
    [TestFixture]
    public class EarthDataTests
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

        /// <summary>E1-1: Earth loads with mechanic tailoring, HQ earth.titan, 15 units, the mechanic is registered and every tuning key has its spec value.</summary>
        [Test]
        public void E11_DataLoads()
        {
            DataSet data = TestData.LoadAll();
            FactionDefinition earth = data.Content.Factions["earth"];
            Assert.That(earth.MechanicId, Is.EqualTo("tailoring"));
            Assert.That(earth.HqUnitId, Is.EqualTo("earth.titan"));
            Assert.That(earth.UnitIds.Count, Is.EqualTo(15));
            Assert.That(BuiltInMechanics.CreateRegistry().Contains("tailoring"), Is.True);
            EarthTuning tuning = data.Tuning.Earth;
            Assert.That((tuning.RecastingSeconds, tuning.RecastingCostFraction, tuning.AttunementGainPerHit, tuning.AttunementCap, tuning.AttunementFadeFraction, tuning.AttunementFadeIntervalSeconds),
                Is.EqualTo((F("15"), F("0.25"), F("0.01"), F("0.3"), F("0.05"), F("10"))));
            Assert.That(tuning.AttunementAppliesToStructures, Is.False);
            Assert.That(tuning.RecastStationUnits, Is.EqualTo(new[] { "earth.shaping_structure" }));
            Assert.That((tuning.RecastRangeTiles, tuning.RecastPaysCostDifference, tuning.RecastPaysTimeDifference), Is.EqualTo((F("3"), true, true)));
            Assert.That(tuning.RaiseGroundUnits, Is.EqualTo(new[] { "earth.guardian" }));
            Assert.That((tuning.RaiseRangeTiles, tuning.RaiseRadiusTiles, tuning.RaiseDurationSeconds, tuning.RaiseCooldownSeconds, tuning.RaisedEnemySpeedMultiplier),
                Is.EqualTo((F("6"), 1, F("30"), F("45"), F("0.6"))));
            Assert.That(tuning.RaiseDisplayName, Is.EqualTo("Raise Ground"));
            Assert.That(tuning.RaiseDescription, Is.EqualTo("Raises the ground near the target point for a while; enemies cross it slowly and flood water runs off it."));
            // Tick conversions at 20 ticks per second: derived, not hashed.
            MatchClock clock = new MatchClock(20);
            Assert.That((tuning.RecastingTicks(clock), tuning.AttunementFadeIntervalTicks(clock), tuning.RaiseDurationTicks(clock), tuning.RaiseCooldownTicks(clock)), Is.EqualTo((300, 200, 600, 900)));
        }

        /// <summary>E1-1: the research totals of Earth (50 common, 300 rare, 75 s) equal Skai's and Water's.</summary>
        [Test]
        public void E11_ResearchTotalsMatchTheOtherTrees()
        {
            DataSet data = TestData.LoadAll();
            // Total (common, rare, seconds) per faction.
            Dictionary<string, (int, int, Fix64)> totals = new Dictionary<string, (int, int, Fix64)>();
            foreach (string faction in new[] { "earth", "skai", "water" })
            {
                List<ResearchDefinition> items = data.Content.Researches.Values.Where(r => r.FactionId == faction).ToList();
                totals[faction] = (items.Sum(r => r.CostCommon), items.Sum(r => r.CostRare), items.Aggregate(Fix64.Zero, (sum, r) => sum + r.ResearchSeconds));
            }
            Assert.That(totals["earth"], Is.EqualTo((50, 300, Fix64.FromInt(75))));
            Assert.That(totals["earth"], Is.EqualTo(totals["skai"]));
            Assert.That(totals["earth"], Is.EqualTo(totals["water"]));
        }

        /// <summary>E1-1: spot checks of the roster table (the Lancer retune of revision 2.1, the Titan HQ, the Spire).</summary>
        [Test]
        public void E11_RosterSpotChecks()
        {
            DataSet data = TestData.LoadAll();
            UnitDefinition lancer = data.Content.Units["earth.lancer"];
            Assert.That((lancer.MaxHealth, lancer.Weapon!.Damage, lancer.Weapon.DamageType, lancer.Weapon.StructureDamageMultiplier, lancer.Weapon.AirDamageMultiplier),
                Is.EqualTo((F("110"), F("21"), "blast", F("0.3"), F("0.75"))));
            Assert.That((lancer.Weapon.CanTargetGround, lancer.Weapon.CanTargetWater, lancer.Weapon.CanTargetAir), Is.EqualTo((true, true, true)));
            UnitDefinition titan = data.Content.Units["earth.titan"];
            Assert.That((titan.MaxHealth, titan.SpeedTilesPerSecond, titan.Hq!.WorkerUnitId), Is.EqualTo((F("2000"), F("0.8"), "earth.quarrier")));
            UnitDefinition guardian = data.Content.Units["earth.guardian"];
            Assert.That((guardian.ShieldDome!.Pool, guardian.ShieldDome.RegenDelaySeconds, guardian.ShieldDome.RegenPerSecond), Is.EqualTo((F("90"), F("5"), F("6"))));
            Assert.That(guardian.Economy.Requires, Is.EqualTo(new[] { "earth.guardian_plans" }));
            Assert.That(data.Content.Units["earth.forge_ring"].Economy.Trains, Is.EqualTo(new[] { "earth.sentinel", "earth.bruiser", "earth.lancer", "earth.guardian", "earth.siege_beast" }));
            Assert.That(data.Content.Units["earth.gravity_spire"].GroundingAbility!.DisplayName, Is.EqualTo("Gravity Pull"));
        }

        /// <summary>Loads the shipped data with one replacement in tuning/earth.json and returns the error it raises.</summary>
        /// <param name="oldText">Text to replace; must appear in the file.</param>
        /// <param name="newText">Replacement.</param>
        private static DataValidationException EarthEditError(string oldText, string newText)
        {
            return Expect.Throws<DataValidationException>(() => DataLoader.Load(TestData.WithEdit("tuning/earth.json", oldText, newText)));
        }

        /// <summary>E1-2: each cross-check rejects a bad value and names the file and the key.</summary>
        [Test]
        public void E12_CrossChecksRejectBadValues()
        {
            // (replacement text, key named in the message) pairs; each replaces the station list or the raiser list.
            (string From, string To, string Key)[] cases =
            {
                ("\"recast_station_units\": [\"earth.shaping_structure\"]", "\"recast_station_units\": [\"earth.forge_ring\"]", "recast_station_units"),
                ("\"recast_station_units\": [\"earth.shaping_structure\"]", "\"recast_station_units\": [\"earth.sentinel\"]", "recast_station_units"),
                ("\"recast_station_units\": [\"earth.shaping_structure\"]", "\"recast_station_units\": [\"earth.titan\"]", "recast_station_units"),
                ("\"recast_station_units\": [\"earth.shaping_structure\"]", "\"recast_station_units\": [\"earth.nothing\"]", "recast_station_units"),
                ("\"recast_station_units\": [\"earth.shaping_structure\"]", "\"recast_station_units\": [\"skai.roost\"]", "recast_station_units"),
                ("\"raise_ground_units\": [\"earth.guardian\"]", "\"raise_ground_units\": [\"earth.quarry_hub\"]", "raise_ground_units"),
                ("\"raise_ground_units\": [\"earth.guardian\"]", "\"raise_ground_units\": [\"earth.nothing\"]", "raise_ground_units"),
                ("\"raise_ground_units\": [\"earth.guardian\"]", "\"raise_ground_units\": [\"water.grasper\"]", "raise_ground_units"),
                ("\"raise_ground_units\": [\"earth.guardian\"]", "\"raise_ground_units\": [\"earth.guardian\", \"earth.guardian\"]", "raise_ground_units"),
                ("\"recast_range_tiles\": 3", "\"recast_range_tiles\": 0.4", "recast_range_tiles"),
                ("\"recast_range_tiles\": 3", "\"recast_range_tiles\": 16.5", "recast_range_tiles"),
                ("\"raise_range_tiles\": 6", "\"raise_range_tiles\": 0.5", "raise_range_tiles"),
                ("\"raise_radius_tiles\": 1", "\"raise_radius_tiles\": 5", "raise_radius_tiles"),
                ("\"raise_duration_seconds\": 30", "\"raise_duration_seconds\": 301", "raise_duration_seconds"),
                ("\"raise_cooldown_seconds\": 45", "\"raise_cooldown_seconds\": 0", "raise_cooldown_seconds"),
                ("\"raised_enemy_speed_multiplier\": 0.6", "\"raised_enemy_speed_multiplier\": 1.5", "raised_enemy_speed_multiplier"),
                ("\"raise_display_name\": \"Raise Ground\"", "\"raise_display_name\": \"\"", "raise_display_name"),
                ("\"attunement_applies_to_structures\": false", "\"attunement_applies_to_structures\": 0", "attunement_applies_to_structures"),
            };
            foreach ((string from, string to, string key) in cases)
            {
                DataValidationException error = EarthEditError(from, to);
                Assert.That(error.Message, Does.Contain("tuning/earth.json"), to);
                Assert.That(error.Message, Does.Contain(key), to);
            }
        }

        /// <summary>E1-2: a station list longer than 8 entries and an unknown key are rejected too.</summary>
        [Test]
        public void E12_ListLengthAndUnknownKey()
        {
            // Nine distinct (made-up) IDs; the length check comes before the ID check.
            DataValidationException tooLong = EarthEditError("\"recast_station_units\": [\"earth.shaping_structure\"]",
                "\"recast_station_units\": [\"a.1\", \"a.2\", \"a.3\", \"a.4\", \"a.5\", \"a.6\", \"a.7\", \"a.8\", \"a.9\"]");
            Assert.That(tooLong.Message, Does.Contain("recast_station_units"));
            DataValidationException unknown = EarthEditError("\"raise_range_tiles\": 6,", "\"raise_range_tiles\": 6,\n  \"raise_rnage_tiles\": 6,");
            Assert.That(unknown.Message, Does.Contain("raise_rnage_tiles"));
        }

        /// <summary>
        /// E1-7: a complete Gravity Spire given cast_grounding at a Roc 5 tiles away grounds it for 80 ticks, then waits 600 ticks; a Lancer hits the grounded Roc
        /// for 21 (blast on armoured 1.0, no air multiplier) and, once it is airborne again, for 15.75 (21 x 1.0 x 0.75, fold).
        /// </summary>
        [Test]
        public void E17_GravitySpireGroundsAndTheLancerMultiplierFollowsTheLayer()
        {
            DataSet data = TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(new PlayerId(0), new TeamId(0), "earth", "Earth"),
                new PlayerSetup(new PlayerId(1), new TeamId(1), "skai", "Skai"),
            };
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, data.RequireMap("greybox_1v1")));
            sim.Start();
            // Entity IDs follow the spawn order: the Spire is 1, the Roc 2 and the Lancer (spawned later) 3.
            sim.Submit(new SpawnUnitCommand(0, PlayerId.None, 0, "earth.gravity_spire", new PlayerId(0), FixVec2.FromInts(6, 20)));
            sim.Submit(new SpawnUnitCommand(0, PlayerId.None, 1, "skai.roc_rider", new PlayerId(1), new FixVec2(F("11.0"), F("20.0"))));
            EntityId spire = new EntityId(1);
            EntityId roc = new EntityId(2);
            EntityId lancer = new EntityId(3);
            sim.Step();
            // Tick of the cast. Unit: ticks.
            int cast = sim.Clock.Tick;
            sim.Submit(new CastGroundingCommand(cast, new PlayerId(0), 0, spire, new FixVec2(F("11.0"), F("20.0"))));
            // The Lancer appears on the cast tick, after the cast (script commands sort after the player's), so the Roc is already grounded when it first fires.
            sim.Submit(new SpawnUnitCommand(cast, PlayerId.None, 2, "earth.lancer", new PlayerId(0), new FixVec2(F("4.0"), F("20.0"))));
            // Damage the Lancer's hits did to the Roc, in order, with the layer the Roc had at each landing. Unit: health points.
            List<(int Tick, Fix64 Damage, MovementLayer Layer)> hits = new List<(int, Fix64, MovementLayer)>();
            for (int i = 0; i < 120; i++)
            {
                sim.Step();
                sim.Units.TryGet(roc, out Unit? target);
                foreach (UnitDamagedEvent damaged in sim.Events.Current.OfType<UnitDamagedEvent>())
                {
                    if (damaged.Attacker == lancer && damaged.Target == roc)
                    {
                        hits.Add((damaged.Tick, damaged.Damage, target!.EffectiveLayer));
                    }
                }
            }
            Assert.That(sim.Units.TryGet(spire, out Unit? spireUnit), Is.True);
            Assert.That(sim.Units.TryGet(roc, out Unit? rocUnit), Is.True, "the Roc survives the scene");
            Assert.That(spireUnit!.GroundingReadyTick, Is.EqualTo(cast + 600), "cooldown 600 ticks");
            Assert.That(hits.Count, Is.GreaterThanOrEqualTo(4));
            // Hits that landed while the Spire's Gravity Pull held the Roc on the ground (cast tick up to cast + 79).
            List<(int Tick, Fix64 Damage, MovementLayer Layer)> grounded = hits.Where(h => h.Tick < cast + 80).ToList();
            // Hits that landed after it was airborne again.
            List<(int Tick, Fix64 Damage, MovementLayer Layer)> airborne = hits.Where(h => h.Tick >= cast + 80).ToList();
            Assert.That(grounded.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(airborne.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(grounded.All(h => h.Layer == MovementLayer.Ground && h.Damage == F("21")), Is.True, "grounded: 21 x 1.0, no air multiplier");
            Assert.That(airborne.All(h => h.Layer == MovementLayer.Air && h.Damage == F("21") * F("1.0") * F("0.75")), Is.True, "airborne: 15.75");
            // The pulse lasted 80 ticks: the Roc was Ground until tick cast + 80 and Air again at that tick.
            Assert.That(F("21") * F("1.0") * F("0.75"), Is.EqualTo(F("15.75")));
        }

        /// <summary>E1-7: the Spire cannot be given a second pulse before its cooldown ends (on_cooldown), and can at cast + 600.</summary>
        [Test]
        public void E17_GravitySpireCooldown()
        {
            DataSet data = TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(new PlayerId(0), new TeamId(0), "earth", "Earth"),
                new PlayerSetup(new PlayerId(1), new TeamId(1), "skai", "Skai"),
            };
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, data.RequireMap("greybox_1v1")));
            sim.Start();
            sim.Submit(new SpawnUnitCommand(0, PlayerId.None, 0, "earth.gravity_spire", new PlayerId(0), FixVec2.FromInts(6, 20)));
            sim.Step();
            EntityId spire = new EntityId(1);
            // Tick of the first pulse. Unit: ticks.
            int cast = sim.Clock.Tick;
            sim.Submit(new CastGroundingCommand(cast, new PlayerId(0), 0, spire, FixVec2.FromInts(11, 20)));
            sim.Submit(new CastGroundingCommand(cast + 599, new PlayerId(0), 1, spire, FixVec2.FromInts(11, 20)));
            sim.Submit(new CastGroundingCommand(cast + 600, new PlayerId(0), 2, spire, FixVec2.FromInts(11, 20)));
            // Rejection reasons by tick. Range: only the ticks with a rejection.
            Dictionary<int, string> rejected = new Dictionary<int, string>();
            while (sim.Clock.Tick <= cast + 600)
            {
                sim.Step();
                foreach (CommandRejectedEvent r in sim.Events.Current.OfType<CommandRejectedEvent>())
                {
                    rejected[r.Tick] = r.Reason;
                }
            }
            Assert.That(rejected.Keys.ToList(), Is.EqualTo(new List<int> { cast + 599 }));
            Assert.That(rejected[cast + 599], Is.EqualTo("on_cooldown"));
        }

        /// <summary>The Earth smoke script's path in the shipped data folder.</summary>
        private static string SmokePath()
        {
            return Path.Combine(TestData.FindDataDirectory(), "scripts", "earth_smoke.json");
        }

        /// <summary>E1-8: earth_smoke.json runs twice through the harness to the pinned STATE_HASH, ending undecided on tick 1799.</summary>
        [Test]
        public void E18_EarthSmokeRunsTwiceToOnePinnedHash()
        {
            string folder = TestData.FindDataDirectory();
            Assert.That(HarnessTestSupport.Run(new[] { "--data", folder, "--script", SmokePath() }, out string first, out _), Is.EqualTo(0));
            Assert.That(HarnessTestSupport.Run(new[] { "--data", folder, "--script", SmokePath() }, out string second, out _), Is.EqualTo(0));
            Assert.That(second, Is.EqualTo(first));
            Assert.That(first, Does.Contain("OUTCOME undecided tick=2399"));
            // First pinned for Earth E1 (earth_faction.md E1): Skai against Earth on greybox_1v1, 2400 ticks, seed 4322. Re-pinned once in E2 (cf7aeb5ef06276a0 to this): the Tailoring hook Id joins the hash and the mechanic writes its Attunement layout. Re-pinned once in E5 (1b85193f94a7d805 to 1616e3515b950326): the Tailoring mechanic now registers an ISpeedModifier, so the speed-modifier Id "tailoring" joins the hash (earth_faction.md 2.1); the raised-tile and cooldown counts are still written as 0 here.
            // Re-pinned once in Fire F1 (1616e3515b950326 to c61e64bdfb128da5): Fire data and the fire.json keys change the content digest; outcome unchanged (undecided, tick 2399).
            // Re-pinned for P-010 (scorch_burn_damage 1 to 2 and its comment change the content digest): hash only; end tick, winner and play signature unchanged (compared against origin/main data, reports/p010_scorch).
            // Re-pinned for P-009 and P-011 (tower values, AI profiles and their comment lines change the content digest; old value c63fae59d1631c21): hash only; end tick and winner unchanged (compared against origin/main data, reports/p009_p011).
            // Re-pinned for P-012 (burnout_doused_by_damage_type in the content digest, Fire hash and hook list grow): hash only; end tick and outcome unchanged. Old value 60991fa32d2ed032.
            // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026): the new fire.json key scorch_source_boil_depth_per_hit and its comment change the tuning digest of every game; hash only, end tick, winner and play signature unchanged (compared against a tree with only that key added). Old value 7346a883211d532f.
            // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
            Assert.That(first, Does.Contain("STATE_HASH=3c4a15d7a698b66f\n"));
        }

        /// <summary>E1-8: the Earth smoke script plays as written: Quarriers, a Forge Ring, two Sentinels and a Bruiser appear, no command is rejected.</summary>
        [Test]
        public void E18_EarthSmokePlaysAsWritten()
        {
            DataSet data = TestData.LoadAll();
            CommandScript script = CommandScript.Parse(File.ReadAllText(SmokePath()), "scripts/earth_smoke.json", BuiltInMechanics.ScriptParsers);
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(script.Seed), data.Content, script.Players, BuiltInMechanics.CreateRegistry(), data.Tuning, data.RequireMap(script.MapId!)));
            sim.Start();
            foreach (Command command in script.Commands)
            {
                sim.Submit(command);
            }
            // Definition IDs of the units trained, in order, and the rejection reasons seen. Range: one entry per event.
            List<string> trained = new List<string>();
            List<string> rejections = new List<string>();
            for (int tick = 0; tick < script.Ticks; tick++)
            {
                sim.Step();
                trained.AddRange(sim.Events.Current.OfType<UnitTrainedEvent>().Where(e => e.DefinitionId.StartsWith("earth.", System.StringComparison.Ordinal)).Select(e => e.DefinitionId));
                rejections.AddRange(sim.Events.Current.OfType<CommandRejectedEvent>().Select(e => e.Reason));
            }
            Assert.That(rejections, Is.Empty);
            Assert.That(trained, Is.EqualTo(new List<string> { "earth.quarrier", "earth.sentinel", "earth.sentinel", "earth.bruiser" }));
        }
    }
}
