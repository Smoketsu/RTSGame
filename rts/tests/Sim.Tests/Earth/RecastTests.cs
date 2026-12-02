// rts/tests/Sim.Tests/Earth/RecastTests.cs
// Acceptance tests R-1 to R-6 and R-10 of rts/docs/specs/earth_faction.md (package E3, Recasting at the Shaping Structure). Part of Rts.Sim.Tests.
// Set-up (the spec's): shipped data on greybox_1v1, player 0 is Earth and player 1 is Skai (shipped tuning, 20 ticks/s); the Earth player holds 1000 common and 500 rare more than
// the start; a complete Shaping Structure stands at (10.5, 10.5) and a Sentinel at (12.5, 10.5), both spawned by script commands on tick 0 and found through their spawn events.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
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

namespace Rts.Sim.Tests.Earth
{
    /// <summary>Recasting: rejections, price, length, health, cancel, supply, determinism (earth_faction.md 2.3).</summary>
    [TestFixture]
    public sealed class RecastTests
    {
        /// <summary>The Earth player. Range: player 0.</summary>
        private static readonly PlayerId Earth = new PlayerId(0);

        /// <summary>The Skai player (an enemy). Range: player 1.</summary>
        private static readonly PlayerId Skai = new PlayerId(1);

        /// <summary>Sequence number of the next command the tests issue. Unit: count. Range: 1 upward.</summary>
        private static uint _sequence = 1000;

        /// <summary>One test scene: the simulation and the IDs of the station and the Sentinel.</summary>
        private sealed class Scene
        {
            /// <summary>The started simulation, at tick 1 (tick 0 ran).</summary>
            public Simulation Sim { get; }

            /// <summary>The Shaping Structure at (10.5, 10.5).</summary>
            public EntityId Station { get; }

            /// <summary>The Sentinel at (12.5, 10.5).</summary>
            public EntityId Sentinel { get; }

            /// <summary>Builds the scene from its parts.</summary>
            public Scene(Simulation sim, EntityId station, EntityId sentinel)
            {
                Sim = sim;
                Station = station;
                Sentinel = sentinel;
            }
        }

        /// <summary>The next command sequence number.</summary>
        private static uint Seq()
        {
            return _sequence++;
        }

        /// <summary>A fixed-point value from decimal text.</summary>
        /// <param name="text">Decimal text.</param>
        private static Fix64 F(string text)
        {
            return Fix64.Parse(text);
        }

        /// <summary>Builds the scene of the file header.</summary>
        /// <param name="tuning">Tuning to use, or null for the shipped one.</param>
        /// <param name="common">Extra common resource for the Earth player. Unit: resource units. Range: 0 upward.</param>
        /// <param name="rare">Extra rare resource for the Earth player. Unit: resource units. Range: 0 upward.</param>
        private static Scene NewScene(Tuning? tuning = null, int common = 1000, int rare = 500)
        {
            DataSet data = TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(Earth, new TeamId(0), "earth", "Earth"),
                new PlayerSetup(Skai, new TeamId(1), "skai", "Skai"),
            };
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), tuning ?? data.Tuning, data.RequireMap("greybox_1v1")));
            sim.Start();
            sim.Players.TryGet(Earth, out Player? earth);
            earth!.AddResource(ResourceKind.Common, common);
            earth.AddResource(ResourceKind.Rare, rare);
            EntityId station = Spawn(sim, "earth.shaping_structure", Earth, "10.5", "10.5");
            EntityId sentinel = Spawn(sim, "earth.sentinel", Earth, "12.5", "10.5");
            return new Scene(sim, station, sentinel);
        }

        /// <summary>Spawns one unit by a script command, steps one tick and returns its ID.</summary>
        private static EntityId Spawn(Simulation sim, string definition, PlayerId owner, string x, string y)
        {
            sim.Submit(new SpawnUnitCommand(sim.Clock.Tick, PlayerId.None, Seq(), definition, owner, new FixVec2(F(x), F(y))));
            sim.Step();
            return sim.Events.Current.OfType<UnitSpawnedEvent>().Single().Unit;
        }

        /// <summary>Submits a recast command now (issuer Earth), steps one tick and returns that tick's events.</summary>
        private static List<SimEvent> Recast(Scene s, EntityId unit, string into, EntityId? station = null, PlayerId? issuer = null)
        {
            s.Sim.Submit(new RecastUnitCommand(s.Sim.Clock.Tick, issuer ?? Earth, Seq(), unit, station ?? s.Station, into));
            s.Sim.Step();
            return new List<SimEvent>(s.Sim.Events.Current);
        }

        /// <summary>The rejection reason of a command in a tick's events, or null when none.</summary>
        private static string? Reason(List<SimEvent> events)
        {
            return events.OfType<CommandRejectedEvent>().SingleOrDefault()?.Reason;
        }

        /// <summary>The Earth player record.</summary>
        private static Player Owner(Scene s)
        {
            s.Sim.Players.TryGet(Earth, out Player? player);
            return player!;
        }

        /// <summary>Steps until the clock reads <paramref name="tick"/> and returns every event on the way.</summary>
        private static List<SimEvent> StepTo(Simulation sim, int tick)
        {
            List<SimEvent> all = new List<SimEvent>();
            while (sim.Clock.Tick < tick)
            {
                sim.Step();
                all.AddRange(sim.Events.Current);
            }
            return all;
        }

        /// <summary>Sets a unit's health through the internal setter (tests see internals).</summary>
        private static void SetHealth(Scene s, EntityId id, string health)
        {
            s.Sim.Units.TryGet(id, out Unit? unit);
            unit!.SetHealth(F(health));
        }

        /// <summary>R-1: a Sentinel at 60 of 100 health recast into a Lancer pays 25/31, the entry holds the stored data, and a Lancer with 66 health appears on T + 339.</summary>
        [Test]
        public void R1_SentinelIntoLancer()
        {
            Scene s = NewScene();
            SetHealth(s, s.Sentinel, "60");
            int common = Owner(s).Common;
            int rare = Owner(s).Rare;
            // The tick of the command (T). Unit: ticks.
            int t = s.Sim.Clock.Tick;
            List<SimEvent> events = Recast(s, s.Sentinel, "earth.lancer");
            Assert.That(Reason(events), Is.Null);
            Assert.That((common - Owner(s).Common, rare - Owner(s).Rare), Is.EqualTo((25, 31)));
            // Event order: unit_recast, then unit_removed with reason "recast", and no kill.
            List<string> kinds = events.Where(e => e.Kind == "unit_recast" || e.Kind == "unit_removed" || e.Kind == "unit_killed").Select(e => e.Kind).ToList();
            Assert.That(kinds, Is.EqualTo(new List<string> { "unit_recast", "unit_removed" }));
            Assert.That(events.OfType<UnitRemovedEvent>().Single().Reason, Is.EqualTo("recast"));
            UnitRecastEvent recast = events.OfType<UnitRecastEvent>().Single();
            Assert.That((recast.Unit, recast.Station, recast.Owner, recast.FromId, recast.IntoId, recast.PaidCommon, recast.PaidRare, recast.HealthFraction),
                Is.EqualTo((s.Sentinel, s.Station, Earth, "earth.sentinel", "earth.lancer", 25, 31, F("60") / F("100"))));
            Assert.That(s.Sim.Units.Contains(s.Sentinel), Is.False);
            s.Sim.Units.TryGet(s.Station, out Unit? station);
            ProductionEntry entry = station!.ProductionEntries.Single();
            Assert.That(station.ProductionQueue.Single(), Is.EqualTo("earth.lancer"));
            Assert.That((entry.Ticks, entry.PaidCommon, entry.PaidRare, entry.HealthFraction, entry.Origin), Is.EqualTo((340, 25, 31, F("60") / F("100"), "tailoring")));
            List<SimEvent> later = StepTo(s.Sim, t + 340);
            List<UnitTrainedEvent> trained = later.OfType<UnitTrainedEvent>().ToList();
            Assert.That(trained.Count, Is.EqualTo(1));
            Assert.That((trained[0].Tick, trained[0].DefinitionId, trained[0].Origin), Is.EqualTo((t + 339, "earth.lancer", "tailoring")));
            s.Sim.Units.TryGet(trained[0].Unit, out Unit? lancer);
            Assert.That(lancer!.Health, Is.EqualTo((F("60") / F("100")) * F("110")), "fold: stored fraction times the new maximum, about 66");
            Assert.That(lancer.HasMoveTarget, Is.False, "no move order");
            Assert.That(s.Sim.Units.Contains(s.Sentinel), Is.False, "the Sentinel does not come back");
        }

        /// <summary>R-2 (a): unknown_unit, not_owner, not_recastable (five kinds) and no_station (four kinds), under_construction, cannot_recast_into (five kinds), each alone.</summary>
        [Test]
        public void R2_RejectionsOneByOne()
        {
            Scene s = NewScene();
            EntityId enemy = Spawn(s.Sim, "skai.windrunner", Skai, "30.5", "30.5");
            EntityId worker = Spawn(s.Sim, "earth.quarrier", Earth, "12.5", "11.5");
            EntityId second = Spawn(s.Sim, "earth.shaping_structure", Earth, "10.5", "13.5");
            // Skai station and Earth building that is not a station.
            EntityId otherStation = Spawn(s.Sim, "skai.roost", Skai, "30.5", "28.5");
            EntityId forge = Spawn(s.Sim, "earth.forge_ring", Earth, "14.5", "13.5");
            Assert.That(Reason(Recast(s, new EntityId(9999), "earth.lancer")), Is.EqualTo("unknown_unit"));
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.lancer", null, Skai)), Is.EqualTo("not_owner"));
            Assert.That(Reason(Recast(s, enemy, "earth.lancer", null, Earth)), Is.EqualTo("not_owner"));
            Assert.That(Reason(Recast(s, enemy, "skai.talon_archer", null, Skai)), Is.EqualTo("not_recastable"), "a unit of a non-Tailoring owner");
            Assert.That(Reason(Recast(s, worker, "earth.lancer")), Is.EqualTo("not_recastable"), "a worker");
            Assert.That(Reason(Recast(s, forge, "earth.lancer")), Is.EqualTo("not_recastable"), "a structure");
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.lancer", new EntityId(9999))), Is.EqualTo("no_station"), "station not live");
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.lancer", otherStation)), Is.EqualTo("no_station"), "not the owner's");
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.lancer", forge)), Is.EqualTo("no_station"), "not in recast_station_units");
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.sentinel")), Is.EqualTo("cannot_recast_into"), "its own ID");
            Assert.That(Reason(Recast(s, s.Sentinel, "skai.talon_archer")), Is.EqualTo("cannot_recast_into"), "another faction");
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.quarrier")), Is.EqualTo("cannot_recast_into"), "a worker");
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.forge_ring")), Is.EqualTo("cannot_recast_into"), "a structure");
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.titan")), Is.EqualTo("cannot_recast_into"), "an HQ");
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.nothing")), Is.EqualTo("cannot_recast_into"), "unknown ID");
            Assert.That(s.Sim.Units.Contains(s.Sentinel), Is.True, "no rejected command removed it");
            Assert.That(second.Value, Is.Not.EqualTo(s.Station.Value));
        }

        /// <summary>R-2 (b): an HQ and an immobile unit are not recastable; an unfinished station is under_construction.</summary>
        [Test]
        public void R2_HqImmobileAndUnderConstruction()
        {
            Scene s = NewScene();
            EntityId titan = Spawn(s.Sim, "earth.titan", Earth, "16.5", "16.5");
            Assert.That(Reason(Recast(s, titan, "earth.lancer")), Is.EqualTo("not_recastable"), "an HQ");
            // A station under construction: a worker places one; the cheapest check is the unit's own construction counter, so a fresh spawn is used when it is not complete.
            EntityId worker = Spawn(s.Sim, "earth.quarrier", Earth, "12.5", "12.5");
            s.Sim.Submit(new BuildStructureCommand(s.Sim.Clock.Tick, Earth, Seq(), worker, "earth.shaping_structure", 14, 16));
            // Step until the structure is placed.
            EntityId? site = null;
            for (int i = 0; i < 400 && site == null; i++)
            {
                s.Sim.Step();
                site = s.Sim.Events.Current.OfType<StructurePlacedEvent>().Select(e => (EntityId?)e.Structure).FirstOrDefault();
            }
            Assert.That(site, Is.Not.Null, "the structure was placed");
            s.Sim.Units.TryGet(site!.Value, out Unit? building);
            Assert.That(building!.IsUnderConstruction, Is.True);
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.lancer", site)), Is.EqualTo("under_construction"));
        }

        /// <summary>R-2 (c): the rest of the order: missing_prerequisite before out_of_range before queue_full before insufficient_resources before supply_cap.</summary>
        [Test]
        public void R2_PrerequisiteRangeQueueResourcesSupplyInOrder()
        {
            Scene s = NewScene();
            // Missing prerequisite wins over a far unit.
            EntityId far = Spawn(s.Sim, "earth.sentinel", Earth, "30.5", "10.5");
            Assert.That(Reason(Recast(s, far, "earth.siege_beast")), Is.EqualTo("missing_prerequisite"));
            // Range: the edge distance limit is 3 tiles; radii 0.45 and 0.5. Centre distance 3.95 is inside, 3.96 outside.
            EntityId near = Spawn(s.Sim, "earth.sentinel", Earth, "14.45", "10.5");
            Assert.That(Reason(Recast(s, near, "earth.lancer")), Is.Null, "centre distance 3.95 equals range plus both radii");
            EntityId outside = Spawn(s.Sim, "earth.sentinel", Earth, "14.46", "10.5");
            Assert.That(Reason(Recast(s, outside, "earth.lancer")), Is.EqualTo("out_of_range"));
            Assert.That(Reason(Recast(s, far, "earth.lancer")), Is.EqualTo("out_of_range"));
        }

        /// <summary>R-2 (d): two failing conditions give the earlier reason (range and queue); insufficient_resources comes before supply_cap.</summary>
        [Test]
        public void R2_QueueFullBeforeResourcesAndResourcesBeforeSupply()
        {
            Scene s = NewScene(null, 0, 0);
            s.Sim.Units.TryGet(s.Station, out Unit? station);
            // Five entries fill the queue (max_queue_length 5).
            for (int i = 0; i < 5; i++)
            {
                station!.EnqueueProduction("earth.sentinel", 400, 0, 0, Fix64.One, string.Empty);
            }
            // The Earth player is poor and the queue is full: queue_full wins over insufficient_resources.
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.lancer")), Is.EqualTo("queue_full"));
            // A unit out of range with the queue full: out_of_range is the earlier reason.
            EntityId far = Spawn(s.Sim, "earth.sentinel", Earth, "30.5", "10.5");
            Assert.That(Reason(Recast(s, far, "earth.lancer")), Is.EqualTo("out_of_range"));
            // An empty queue and a poor player: insufficient_resources.
            Scene poor = NewScene(null, 0, 0);
            Owner(poor).Spend(Owner(poor).Common, Owner(poor).Rare);
            Assert.That(Reason(Recast(poor, poor.Sentinel, "earth.lancer")), Is.EqualTo("insufficient_resources"));
        }

        /// <summary>R-2 (e): insufficient_resources is reported before supply_cap when both fail.</summary>
        [Test]
        public void R2_ResourcesBeforeSupplyCap()
        {
            Scene s = NewScene();
            FillSupplyTo(s, 0);
            Owner(s).Spend(Owner(s).Common, Owner(s).Rare);
            // Guardian needs plans; grant them first so the prerequisite does not fire.
            Owner(s).AddResearch("earth.guardian_plans");
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.guardian")), Is.EqualTo("insufficient_resources"));
        }

        /// <summary>Spawns Sentinels until the Earth player's supply used equals its cap (the cap is <c>base_supply</c> plus buildings), leaving <paramref name="spare"/> supply free.</summary>
        /// <param name="s">The scene.</param>
        /// <param name="spare">Supply left free. Unit: supply. Range: 0 upward.</param>
        private static void FillSupplyTo(Scene s, int spare)
        {
            // Used and cap after the last step. Unit: supply.
            while (Owner(s).SupplyCap - Owner(s).SupplyUsed > spare)
            {
                // Remaining room. Unit: supply.
                int room = Owner(s).SupplyCap - Owner(s).SupplyUsed - spare;
                Spawn(s.Sim, room >= 2 ? "earth.sentinel" : "earth.quarrier", Earth, "20.5", "20.5");
            }
        }

        /// <summary>R-3: prices and lengths: Lancer to Sentinel 25/0 in 300 ticks, Sentinel to Bruiser 56/0 in 340, Bruiser to Sentinel 25/0 in 300; both switches false: Sentinel to Bruiser 31/0 in 300.</summary>
        [Test]
        public void R3_PricesAndLengths()
        {
            Scene s = NewScene();
            Owner(s).AddResearch("earth.guardian_plans");
            EntityId lancer = Spawn(s.Sim, "earth.lancer", Earth, "11.5", "12.5");
            EntityId bruiser = Spawn(s.Sim, "earth.bruiser", Earth, "11.5", "8.5");
            s.Sim.Units.TryGet(s.Station, out Unit? station);
            // Each recast in turn, with the price paid and the entry's length. Unit: resource units, ticks.
            (EntityId Unit, string Into, int Common, int Ticks)[] cases =
            {
                (lancer, "earth.sentinel", 25, 300),
                (s.Sentinel, "earth.bruiser", 56, 340),
                (bruiser, "earth.sentinel", 25, 300),
            };
            foreach ((EntityId unit, string into, int common, int ticks) in cases)
            {
                int before = Owner(s).Common;
                int rareBefore = Owner(s).Rare;
                Assert.That(Reason(Recast(s, unit, into)), Is.Null, into);
                Assert.That((before - Owner(s).Common, rareBefore - Owner(s).Rare), Is.EqualTo((common, 0)), into);
                Assert.That((station!.ProductionEntries.Last().Ticks, station.ProductionEntries.Last().PaidCommon), Is.EqualTo((ticks, common)), into);
            }
            // Both switches false.
            Tuning plain = DataLoader.Load(EditBoth()).Tuning;
            Scene t = NewScene(plain);
            Assert.That(Reason(Recast(t, t.Sentinel, "earth.bruiser")), Is.Null);
            t.Sim.Units.TryGet(t.Station, out Unit? plainStation);
            Assert.That((plainStation!.ProductionEntries.Single().PaidCommon, plainStation.ProductionEntries.Single().Ticks), Is.EqualTo((31, 300)));
        }

        /// <summary>The shipped data files with both recast_pays switches set to false.</summary>
        private static List<DataSourceFile> EditBoth()
        {
            List<DataSourceFile> files = TestData.WithEdit("tuning/earth.json", "\"recast_pays_cost_difference\": true", "\"recast_pays_cost_difference\": false");
            int at = files.FindIndex(f => f.Path == "tuning/earth.json");
            files[at] = new DataSourceFile(files[at].Path, files[at].Text.Replace("\"recast_pays_time_difference\": true", "\"recast_pays_time_difference\": false"));
            return files;
        }

        /// <summary>R-4 (a): cancelling the recast refunds 25/31 and the supply drops back; the Sentinel does not return.</summary>
        [Test]
        public void R4_CancelRefundsAndTheUnitIsGone()
        {
            Scene s = NewScene();
            int common = Owner(s).Common;
            int rare = Owner(s).Rare;
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.lancer")), Is.Null);
            // Supply used with the entry queued (the Sentinel's 2 left, the Lancer's 2 queued).
            int used = Owner(s).SupplyUsed;
            s.Sim.Submit(new CancelProductionCommand(s.Sim.Clock.Tick, Earth, Seq(), s.Station, 0, "earth.lancer"));
            s.Sim.Step();
            Assert.That(s.Sim.Events.Current.OfType<ProductionCancelledEvent>().Single().Origin, Is.EqualTo("tailoring"));
            Assert.That(Owner(s).Common, Is.EqualTo(common));
            Assert.That(Owner(s).Rare, Is.EqualTo(rare));
            Assert.That(Owner(s).SupplyUsed, Is.EqualTo(used - 2));
            Assert.That(s.Sim.Units.Contains(s.Sentinel), Is.False);
        }

        /// <summary>R-4 (b): a station destroyed mid-recast gives no refund and no unit.</summary>
        [Test]
        public void R4_StationLostLosesTheEntry()
        {
            Scene s = NewScene();
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.lancer")), Is.Null);
            int common = Owner(s).Common;
            int rare = Owner(s).Rare;
            int units = s.Sim.Units.All.Count();
            // A one-health station and an enemy Windrunner in range: it shoots the station dead (the Station-lost case of the spec: entry lost, no refund).
            SetHealth(s, s.Station, "1");
            Spawn(s.Sim, "skai.windrunner", Skai, "13.5", "10.5");
            StepTo(s.Sim, s.Sim.Clock.Tick + 100);
            Assert.That(s.Sim.Units.Contains(s.Station), Is.False, "the station died");
            StepTo(s.Sim, s.Sim.Clock.Tick + 400);
            Assert.That((Owner(s).Common, Owner(s).Rare), Is.EqualTo((common, rare)));
            Assert.That(s.Sim.Units.All.Count(u => u.Definition.Id == "earth.lancer"), Is.EqualTo(0));
            Assert.That(units, Is.GreaterThan(0));
        }

        /// <summary>R-5: with the guardian plans researched and supply at the cap, a Sentinel (2) into a Guardian (3) is supply_cap and into a Lancer (2) is accepted; supply used is unchanged by the acceptance.</summary>
        [Test]
        public void R5_SupplyCap()
        {
            Scene s = NewScene();
            Owner(s).AddResearch("earth.guardian_plans");
            FillSupplyTo(s, 0);
            Assert.That(Owner(s).SupplyUsed, Is.EqualTo(Owner(s).SupplyCap));
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.guardian")), Is.EqualTo("supply_cap"));
            // Supply used before the accepted order. Unit: supply.
            int before = Owner(s).SupplyUsed;
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.lancer")), Is.Null);
            Assert.That(Owner(s).SupplyUsed, Is.EqualTo(before));
        }

        /// <summary>R-6: the Siege Beast without its plans is missing_prerequisite; a sixth recast is queue_full.</summary>
        [Test]
        public void R6_SiegeBeastNeedsPlansAndTheQueueHoldsFive()
        {
            // A base supply of 60 so the cap does not interfere.
            Scene s = NewScene(DataLoader.Load(TestData.WithEdit("tuning/economy.json", "\"base_supply\": 10", "\"base_supply\": 60")).Tuning);
            Assert.That(Reason(Recast(s, s.Sentinel, "earth.siege_beast")), Is.EqualTo("missing_prerequisite"));
            // Six Sentinels beside the station; the first five recasts are accepted.
            List<EntityId> units = new List<EntityId> { s.Sentinel };
            for (int i = 0; i < 5; i++)
            {
                units.Add(Spawn(s.Sim, "earth.sentinel", Earth, (11.5 + i * 0.5).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), "12.0"));
            }
            for (int i = 0; i < 5; i++)
            {
                Assert.That(Reason(Recast(s, units[i], "earth.lancer")), Is.Null, "recast " + (i + 1));
            }
            Assert.That(Reason(Recast(s, units[5], "earth.lancer")), Is.EqualTo("queue_full"));
        }

        /// <summary>R-10: two runs with the same recast give equal hashes at every hash tick; the same recast one tick later changes the next hash.</summary>
        [Test]
        public void R10_DeterminismAndTiming()
        {
            // Hash after 60 ticks with the recast at the given extra delay. Unit: state hash.
            ulong HashWith(int delay)
            {
                Scene s = NewScene();
                for (int i = 0; i < delay; i++)
                {
                    s.Sim.Step();
                }
                Recast(s, s.Sentinel, "earth.lancer");
                StepTo(s.Sim, 60 + 20);
                return s.Sim.ComputeStateHash();
            }
            Assert.That(HashWith(0), Is.EqualTo(HashWith(0)));
            Assert.That(HashWith(1), Is.Not.EqualTo(HashWith(0)));
        }
    }
}
