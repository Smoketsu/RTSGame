// rts/tests/Sim.Tests/Economy/QueueEntryTests.cs
// Acceptance tests E1-3 and the production-entry part of E1-6 of rts/docs/specs/earth_faction.md (core change C1): a production queue entry carries its own
// length, price, health fraction and origin; cancel_production refunds the stored price; a finished entry spawns its unit at the stored share of health and
// reports its origin; Unit.ProductionEntries mirrors the queue; and every entry field reaches the state hash. Part of Rts.Sim.Tests.
// Set-up: TestWorld.StartedEconomy (20 ticks/s, P0 starts with 200 common), a complete barracks of P0 at (12, 16) that trains test.runner (100 health,
// 50 common, 50 ticks to build in the catalog) and test.worker. Entries are queued directly with the internal Unit.EnqueueProduction, as a mechanic would.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Economy;
using Rts.Sim.Events;
using Rts.Sim.Units;
using static Rts.Sim.Tests.Economy.EconomyTestKit;

namespace Rts.Sim.Tests.Economy
{
    /// <summary>Production queue entries with their own length, price, health fraction and origin (C1).</summary>
    [TestFixture]
    public sealed class QueueEntryTests
    {
        /// <summary>Definition ID of the unit the entries produce: 100 health.</summary>
        private const string Runner = TestWorld.RunnerId;

        /// <summary>A started economy simulation with a complete barracks of P0; the clock is at tick T (the first tick not yet run).</summary>
        /// <param name="barracks">ID of the barracks.</param>
        private static Simulation WithBarracks(out EntityId barracks)
        {
            Simulation sim = TestWorld.StartedEconomy();
            barracks = Spawn(sim, TestWorld.BarracksId, P0, 12, 16);
            return sim;
        }

        /// <summary>Steps until the clock reads <paramref name="tick"/> and returns every UnitTrainedEvent seen on the way.</summary>
        /// <param name="sim">The simulation.</param>
        /// <param name="tick">Stop tick. Unit: ticks. Range: the current tick or later.</param>
        private static List<UnitTrainedEvent> TrainedUntil(Simulation sim, int tick)
        {
            // Events found, in order.
            List<UnitTrainedEvent> trained = new List<UnitTrainedEvent>();
            while (sim.Clock.Tick < tick)
            {
                sim.Step();
                trained.AddRange(Of<UnitTrainedEvent>(new List<SimEvent>(sim.Events.Current)));
            }
            return trained;
        }

        /// <summary>E1-3 (a): a train order followed by a cancel refunds the definition cost, and the entry stores the length and price of the order.</summary>
        [Test]
        public void E13_TrainThenCancelRefundsTheDefinitionCost()
        {
            Simulation sim = WithBarracks(out EntityId barracks);
            // Resource stock before the order. Unit: resource units.
            int common = PlayerOf(sim, P0).Common;
            AssertAccepted(sim, new TrainUnitCommand(sim.Clock.Tick, P0, Seq(), barracks, Runner));
            Assert.That(PlayerOf(sim, P0).Common, Is.EqualTo(common - 50));
            // The one entry the order queued.
            ProductionEntry entry = Get(sim, barracks).ProductionEntries.Single();
            Assert.That((entry.Ticks, entry.PaidCommon, entry.PaidRare, entry.HealthFraction, entry.Origin), Is.EqualTo((EconomyRules.BuildTicks(sim, sim.Content.Units[Runner]), 50, 0, Fix64.One, "")));
            List<SimEvent> events = Do(sim, new CancelProductionCommand(sim.Clock.Tick, P0, Seq(), barracks, 0, Runner));
            Assert.That(PlayerOf(sim, P0).Common, Is.EqualTo(common));
            Assert.That(Of<ProductionCancelledEvent>(events).Single().Origin, Is.EqualTo(string.Empty));
            Assert.That(Get(sim, barracks).ProductionEntries.Count, Is.EqualTo(0));
        }

        /// <summary>E1-3 (b): entries A (100 ticks, paid 25/6) and B (50 ticks) queued on tick T spawn on T + 99 and T + 149: each starts with its own stored length.</summary>
        [Test]
        public void E13_EntriesRunWithTheirOwnLength()
        {
            Simulation sim = WithBarracks(out EntityId barracks);
            // First tick not yet run (T). Unit: ticks.
            int t = sim.Clock.Tick;
            Get(sim, barracks).EnqueueProduction(Runner, 100, 25, 6, Fix64.One, string.Empty);
            Get(sim, barracks).EnqueueProduction(Runner, 50, 0, 0, Fix64.One, string.Empty);
            Assert.That(Get(sim, barracks).ProductionTicksRemaining, Is.EqualTo(100));
            Assert.That(Get(sim, barracks).ProductionEntries.Select(e => e.Ticks).ToList(), Is.EqualTo(new List<int> { 100, 50 }));
            Assert.That(TrainedUntil(sim, t + 200).Select(e => e.Tick).ToList(), Is.EqualTo(new List<int> { t + 99, t + 149 }));
        }

        /// <summary>E1-3 (c): cancelling A refunds its stored 25/6 (not the definition cost) and B then runs its own 50 ticks.</summary>
        [Test]
        public void E13_CancelRefundsTheStoredPrice()
        {
            Simulation sim = WithBarracks(out EntityId barracks);
            // Stock before anything is cancelled. Unit: resource units.
            int common = PlayerOf(sim, P0).Common;
            int rare = PlayerOf(sim, P0).Rare;
            Get(sim, barracks).EnqueueProduction(Runner, 100, 25, 6, Fix64.One, "test_origin");
            Get(sim, barracks).EnqueueProduction(Runner, 50, 0, 0, Fix64.One, string.Empty);
            StepCollect(sim, 10);
            // Tick the cancel is applied on. Unit: ticks.
            int cancelTick = sim.Clock.Tick;
            List<SimEvent> events = Do(sim, new CancelProductionCommand(cancelTick, P0, Seq(), barracks, 0, Runner));
            Assert.That(Reasons(events), Is.Empty);
            Assert.That(PlayerOf(sim, P0).Common, Is.EqualTo(common + 25));
            Assert.That(PlayerOf(sim, P0).Rare, Is.EqualTo(rare + 6));
            ProductionCancelledEvent cancelled = Of<ProductionCancelledEvent>(events).Single();
            Assert.That((cancelled.RefundCommon, cancelled.RefundRare, cancelled.Origin), Is.EqualTo((25, 6, "test_origin")));
            Assert.That(Get(sim, barracks).ProductionEntries.Single().Ticks, Is.EqualTo(50));
            // B counted down once on the cancel tick (step 7), so it finishes 49 ticks later.
            Assert.That(TrainedUntil(sim, cancelTick + 100).Select(e => e.Tick).ToList(), Is.EqualTo(new List<int> { cancelTick + 49 }));
        }

        /// <summary>E1-3 (d): an entry with fraction 0.5 for a 100-health unit spawns at 50 health; with 0.001 it spawns at 1; fraction 1 spawns at full health.</summary>
        [Test]
        public void E13_HealthFractionSetsTheSpawnHealth()
        {
            Simulation sim = WithBarracks(out EntityId barracks);
            // First tick not yet run (T). Unit: ticks.
            int t = sim.Clock.Tick;
            Get(sim, barracks).EnqueueProduction(Runner, 5, 0, 0, Fix64.Half, string.Empty);
            Get(sim, barracks).EnqueueProduction(Runner, 5, 0, 0, Fix64.Parse("0.001"), string.Empty);
            Get(sim, barracks).EnqueueProduction(Runner, 5, 0, 0, Fix64.One, string.Empty);
            // The three units trained, in order.
            List<UnitTrainedEvent> trained = TrainedUntil(sim, t + 30);
            Assert.That(trained.Count, Is.EqualTo(3));
            Assert.That(Get(sim, trained[0].Unit).Health, Is.EqualTo(Fix64.FromInt(50)));
            Assert.That(Get(sim, trained[1].Unit).Health, Is.EqualTo(Fix64.One));
            Assert.That(Get(sim, trained[2].Unit).Health, Is.EqualTo(Fix64.FromInt(100)));
        }

        /// <summary>E1-3 (e): UnitTrainedEvent.Origin equals the entry's origin ("" for an ordinary train order).</summary>
        [Test]
        public void E13_TrainedEventCarriesTheOrigin()
        {
            Simulation sim = WithBarracks(out EntityId barracks);
            // First tick not yet run (T). Unit: ticks.
            int t = sim.Clock.Tick;
            Get(sim, barracks).EnqueueProduction(Runner, 5, 0, 0, Fix64.One, "test_origin");
            AssertAccepted(sim, new TrainUnitCommand(sim.Clock.Tick, P0, Seq(), barracks, Runner));
            // The two units trained, in order.
            List<UnitTrainedEvent> trained = TrainedUntil(sim, t + 400);
            Assert.That(trained.Select(e => e.Origin).ToList(), Is.EqualTo(new List<string> { "test_origin", string.Empty }));
        }

        /// <summary>EnqueueProduction rejects a length below 1, a paid amount outside 0 to 100000, a health fraction outside (0, 1] and a null origin.</summary>
        [Test]
        public void EnqueueProduction_ValidatesItsArguments()
        {
            Simulation sim = WithBarracks(out EntityId barracks);
            Unit producer = Get(sim, barracks);
            Expect.Throws<System.ArgumentOutOfRangeException>(() => producer.EnqueueProduction(Runner, 0, 0, 0, Fix64.One, string.Empty));
            Expect.Throws<System.ArgumentOutOfRangeException>(() => producer.EnqueueProduction(Runner, 1, -1, 0, Fix64.One, string.Empty));
            Expect.Throws<System.ArgumentOutOfRangeException>(() => producer.EnqueueProduction(Runner, 1, 0, 100001, Fix64.One, string.Empty));
            Expect.Throws<System.ArgumentOutOfRangeException>(() => producer.EnqueueProduction(Runner, 1, 0, 0, Fix64.Zero, string.Empty));
            Expect.Throws<System.ArgumentOutOfRangeException>(() => producer.EnqueueProduction(Runner, 1, 0, 0, Fix64.Parse("1.01"), string.Empty));
            Expect.Throws<System.ArgumentNullException>(() => producer.EnqueueProduction(Runner, 1, 0, 0, Fix64.One, null!));
            Assert.That(producer.ProductionEntries.Count, Is.EqualTo(0), "a rejected call queues nothing");
        }

        /// <summary>E1-6 (entries): each ProductionEntry field alone changes the state hash, and the same values give the same hash.</summary>
        [Test]
        public void E16_EveryEntryFieldIsHashed()
        {
            // Hash of a fresh economy match whose barracks queues one entry with these fields.
            ulong HashWith(int ticks, int common, int rare, string fraction, string origin)
            {
                Simulation sim = WithBarracks(out EntityId barracks);
                Get(sim, barracks).EnqueueProduction(Runner, ticks, common, rare, Fix64.Parse(fraction), origin);
                return sim.ComputeStateHash();
            }
            // Baseline entry: 50 ticks, paid 10 and 5, fraction 0.5, origin "a".
            ulong baseline = HashWith(50, 10, 5, "0.5", "a");
            Assert.That(HashWith(50, 10, 5, "0.5", "a"), Is.EqualTo(baseline));
            Assert.That(HashWith(51, 10, 5, "0.5", "a"), Is.Not.EqualTo(baseline), "Ticks");
            Assert.That(HashWith(50, 11, 5, "0.5", "a"), Is.Not.EqualTo(baseline), "PaidCommon");
            Assert.That(HashWith(50, 10, 6, "0.5", "a"), Is.Not.EqualTo(baseline), "PaidRare");
            Assert.That(HashWith(50, 10, 5, "0.25", "a"), Is.Not.EqualTo(baseline), "HealthFraction");
            Assert.That(HashWith(50, 10, 5, "0.5", "b"), Is.Not.EqualTo(baseline), "Origin");
        }
    }
}
