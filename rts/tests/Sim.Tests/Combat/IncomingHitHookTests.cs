// rts/tests/Sim.Tests/Combat/IncomingHitHookTests.cs
// Acceptance tests E1-4, E1-5 and the hook part of E1-6 of rts/docs/specs/earth_faction.md (core change C2): the incoming-hit hook multiplies the damage
// left after the domes at landing (primary hit and every blast victim), is told about each landed hit in event order, registers only at match start in
// ascending Id order, and reaches the state hash (hook Ids and PendingHit.DamageType). Part of Rts.Sim.Tests. Uses CombatRig: a 24 x 24 flat arena,
// attacker A (player 1) at (2.5, 10.5), victim T (player 2) at (8.5, 10.5), shipped damage table (kinetic 1.0 / 0.75 / 0.5 and blast 0.75 / 1.0 / 1.25
// against light / armoured / structure), splash fraction 0.5.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rts.Sim;
using Rts.Sim.Combat;
using Rts.Sim.Core;
using Rts.Sim.Events;
using Rts.Sim.Units;
using static Rts.Sim.Tests.Combat.CombatRig;

namespace Rts.Sim.Tests.Combat
{
    /// <summary>The faction-neutral incoming-hit hook (core change C2).</summary>
    [TestFixture]
    public class IncomingHitHookTests
    {
        /// <summary>Definition ID of the attacker.</summary>
        private const string Att = "t.att";

        /// <summary>Definition ID of the light ground victim (100 health).</summary>
        private const string Light = "t.light";

        /// <summary>A hook with a settable factor per damage type that records every call it receives.</summary>
        private sealed class RecordingHook : IIncomingHitHook
        {
            /// <summary>Shared log that every hook of a test appends to, so cross-hook order can be read. Range: any text entries.</summary>
            private readonly List<string> _log;

            /// <summary>Factor answered per damage type name; a type not listed gets 1. Unit: fraction. Range: 0 or more.</summary>
            public Dictionary<string, Fix64> Factors { get; } = new Dictionary<string, Fix64>();

            /// <summary>Every OnHitLanded call: target ID then damage type, in call order. Range: one entry per call.</summary>
            public List<(EntityId Target, string Type)> Landed { get; } = new List<(EntityId, string)>();

            /// <summary>Tick of every IncomingDamageMultiplier call, in call order. Unit: ticks. Range: 0 upward.</summary>
            public List<int> MultiplierTicks { get; } = new List<int>();

            /// <summary>Stores the ID and the shared log.</summary>
            /// <param name="id">Hook ID. Range: non-empty text.</param>
            /// <param name="log">The shared log.</param>
            public RecordingHook(string id, List<string> log)
            {
                Id = id;
                _log = log;
            }

            /// <summary>Stable hook ID.</summary>
            public string Id { get; }

            /// <summary>Answers the configured factor and records the call.</summary>
            public Fix64 IncomingDamageMultiplier(Simulation sim, Unit target, string damageType)
            {
                _log.Add("multiplier:" + Id);
                MultiplierTicks.Add(sim.Clock.Tick);
                return Factors.TryGetValue(damageType, out Fix64 factor) ? factor : Fix64.One;
            }

            /// <summary>Records the call.</summary>
            public void OnHitLanded(Simulation sim, Unit target, string damageType)
            {
                _log.Add("landed:" + Id);
                Landed.Add((target.Id, damageType));
            }
        }

        /// <summary>Catalog: an attacker with one weapon (damage type, damage, hit delay and blast radius as given, ground water and air) and a light ground victim.</summary>
        /// <param name="type">Damage type name: "kinetic" or "blast".</param>
        /// <param name="damage">Damage per hit. Unit: health points.</param>
        /// <param name="delay">Hit delay. Unit: ticks. Range: 0 to 10.</param>
        /// <param name="splash">Blast radius text. Unit: tiles. Range: 0 to 4.</param>
        private static ContentCatalog Catalog(string type, int damage, int delay = 0, string splash = "0")
        {
            ContentCatalog catalog = NewCatalog();
            AddUnit(catalog, Att, MovementLayer.Ground, 100, "light",
                new WeaponDefinition(Fix64.FromInt(damage), type, Fix64.FromInt(7), Fix64.FromInt(10), true, true, true, false, delay, F(splash)));
            AddUnit(catalog, Light, MovementLayer.Ground, 100, "light");
            return catalog;
        }

        /// <summary>E1-4 (a): a hook answering 0.5 for kinetic halves a kinetic hit (10 on light removes 5) and leaves a blast hit alone (12 x 0.75 = 9).</summary>
        [Test]
        public void E14_MultipliesTheLandedDamage()
        {
            // Log shared by the hook; unused here.
            List<string> log = new List<string>();
            RecordingHook hook = new RecordingHook("t_hook", log);
            hook.Factors["kinetic"] = F("0.5");
            // Kinetic scene: attacker A, victim T.
            CombatRig kinetic = new CombatRig(Catalog("kinetic", 10), null, null, null, false, new IIncomingHitHook[] { hook });
            EntityId a = kinetic.Add(Att, P1, "2.5", "10.5");
            EntityId t = kinetic.Add(Light, P2, "8.5", "10.5");
            kinetic.Attack(a, t);
            kinetic.Step();
            Assert.That(kinetic.Health(t), Is.EqualTo(F("95")), "10 x 1.0 x 0.5 = 5 removed");
            // Blast scene with a fresh hook that still answers 0.5 for kinetic only.
            RecordingHook second = new RecordingHook("t_hook", log);
            second.Factors["kinetic"] = F("0.5");
            CombatRig blast = new CombatRig(Catalog("blast", 12), null, null, null, false, new IIncomingHitHook[] { second });
            EntityId a2 = blast.Add(Att, P1, "2.5", "10.5");
            EntityId t2 = blast.Add(Light, P2, "8.5", "10.5");
            blast.Attack(a2, t2);
            blast.Step();
            Assert.That(blast.Health(t2), Is.EqualTo(F("91")), "12 x 0.75 = 9 removed, blast untouched");
            Assert.That(second.Landed, Is.EqualTo(new List<(EntityId, string)> { (t2, "blast") }), "the hook is told even when it answered 1");
        }

        /// <summary>E1-4 (b): a delayed hit asks the hook at landing, not at fire time, so a factor changed in between applies.</summary>
        [Test]
        public void E14_DelayedHitUsesTheMultiplierAtLanding()
        {
            RecordingHook hook = new RecordingHook("t_hook", new List<string>());
            hook.Factors["kinetic"] = Fix64.One;
            CombatRig rig = new CombatRig(Catalog("kinetic", 10, 2), null, null, null, false, new IIncomingHitHook[] { hook });
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId t = rig.Add(Light, P2, "8.5", "10.5");
            rig.Attack(a, t);
            // The factor drops to 0.5 on tick 1, after the shot on tick 0 and before the landing on tick 2.
            rig.At(1, sim => hook.Factors["kinetic"] = F("0.5"));
            rig.Step(3);
            Assert.That(rig.Health(t), Is.EqualTo(F("95")), "removed 10 x 0.5 at landing");
            Assert.That(hook.MultiplierTicks, Is.EqualTo(new List<int> { 2 }), "asked once, on the landing tick");
        }

        /// <summary>E1-4 (c): each blast victim is multiplied by the hook (primary 12 x 0.75 x 0.5, victim 6 x 0.75 x 0.5), and OnHitLanded runs once per UnitDamagedEvent in event order.</summary>
        [Test]
        public void E14_EachBlastVictimIsMultiplied()
        {
            RecordingHook hook = new RecordingHook("t_hook", new List<string>());
            hook.Factors["blast"] = F("0.5");
            CombatRig rig = new CombatRig(Catalog("blast", 12, 0, "1.5"), null, null, null, false, new IIncomingHitHook[] { hook });
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId t = rig.Add(Light, P2, "8.5", "10.5");
            EntityId v1 = rig.Add(Light, P2, "9.5", "10.5");
            EntityId v2 = rig.Add(Light, P2, "8.5", "11.5");
            rig.Attack(a, t);
            rig.Step();
            // Damage the primary takes and the damage each blast victim takes, folded in the same order as the code. Unit: health points.
            Fix64 primary = F("12") * F("0.75") * F("0.5");
            Fix64 splash = F("12") * F("0.5") * F("0.75") * F("0.5");
            Assert.That(rig.Health(t), Is.EqualTo(F("100") - primary));
            Assert.That(rig.Health(v1), Is.EqualTo(F("100") - splash));
            Assert.That(rig.Health(v2), Is.EqualTo(F("100") - splash));
            // Targets of the damage events in event order.
            List<EntityId> reported = rig.Of<UnitDamagedEvent>().Select(e => e.Target).ToList();
            Assert.That(reported, Is.EqualTo(new List<EntityId> { t, v1, v2 }));
            Assert.That(hook.Landed.Select(l => l.Target).ToList(), Is.EqualTo(reported), "OnHitLanded once per UnitDamagedEvent, in event order");
            Assert.That(hook.Landed.All(l => l.Type == "blast"), Is.True, "with the weapon's damage type");
        }

        /// <summary>E1-4 (d): a 0-damage hit on an HQ in Last Stand is still reported to the hook, once. (The test starts Last Stand directly; hq.json ships last_stand_enabled false.)</summary>
        [Test]
        public void E14_InvulnerableHitIsStillReported()
        {
            RecordingHook hook = new RecordingHook("t_hook", new List<string>());
            hook.Factors["kinetic"] = F("0.5");
            CombatRig rig = new CombatRig(Catalog("kinetic", 10), null, null, null, false, new IIncomingHitHook[] { hook });
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId hq = rig.Add(TestWorld.HqId, P2, "8.5", "10.5");
            rig.At(0, sim => rig.Get(hq).StartLastStand(100));
            rig.Attack(a, hq);
            rig.Step();
            Assert.That(rig.Health(hq), Is.EqualTo(F("200")));
            Assert.That(rig.Of<UnitDamagedEvent>().Single().Damage, Is.EqualTo(Fix64.Zero));
            Assert.That(hook.Landed, Is.EqualTo(new List<(EntityId, string)> { (hq, "kinetic") }));
        }

        /// <summary>E1-4 (e): a negative answer counts as 0, so damage never heals (the hit is reported with damage 0).</summary>
        [Test]
        public void E14_NegativeAnswerCountsAsZero()
        {
            RecordingHook hook = new RecordingHook("t_hook", new List<string>());
            hook.Factors["kinetic"] = F("-3");
            CombatRig rig = new CombatRig(Catalog("kinetic", 10), null, null, null, false, new IIncomingHitHook[] { hook });
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId t = rig.Add(Light, P2, "8.5", "10.5");
            rig.Attack(a, t);
            rig.Step();
            Assert.That(rig.Health(t), Is.EqualTo(F("100")));
            Assert.That(rig.Of<UnitDamagedEvent>().Single().Damage, Is.EqualTo(Fix64.Zero));
        }

        /// <summary>E1-5 (a): registering a hook outside OnMatchStart throws, on a started match.</summary>
        [Test]
        public void E15_RegistrationOutsideMatchStartThrows()
        {
            CombatRig rig = new CombatRig(Catalog("kinetic", 10));
            RecordingHook hook = new RecordingHook("late", new List<string>());
            Expect.Throws<System.InvalidOperationException>(() => rig.Sim.RegisterIncomingHitHook(hook));
        }

        /// <summary>E1-5 (b): a duplicate Id and an empty Id throw at match start.</summary>
        [Test]
        public void E15_DuplicateAndEmptyIdsThrow()
        {
            List<string> log = new List<string>();
            Expect.Throws<System.InvalidOperationException>(() =>
                new CombatRig(Catalog("kinetic", 10), null, null, null, false, new IIncomingHitHook[] { new RecordingHook("same", log), new RecordingHook("same", log) }));
            Expect.Throws<System.ArgumentException>(() =>
                new CombatRig(Catalog("kinetic", 10), null, null, null, false, new IIncomingHitHook[] { new RecordingHook("", log) }));
        }

        /// <summary>E1-5 (c): two hooks registered in reverse order still multiply in ascending ordinal Id order (result equals the fold in that order), and OnHitLanded follows the same order.</summary>
        [Test]
        public void E15_HooksRunInOrdinalIdOrder()
        {
            List<string> log = new List<string>();
            RecordingHook early = new RecordingHook("a_hook", log);
            RecordingHook late = new RecordingHook("z_hook", log);
            early.Factors["kinetic"] = F("0.3");
            late.Factors["kinetic"] = F("0.7");
            // Registered z first, a second: the simulation must still call a first.
            CombatRig rig = new CombatRig(Catalog("kinetic", 10), null, null, null, false, new IIncomingHitHook[] { late, early });
            Assert.That(rig.Sim.IncomingHitHooks.Select(h => h.Id).ToList(), Is.EqualTo(new List<string> { "a_hook", "z_hook" }));
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId t = rig.Add(Light, P2, "8.5", "10.5");
            rig.Attack(a, t);
            rig.Step();
            Assert.That(log, Is.EqualTo(new List<string> { "multiplier:a_hook", "multiplier:z_hook", "landed:a_hook", "landed:z_hook" }));
            // Damage folded in the code's order: table, then hook a, then hook z. Unit: health points.
            Fix64 removed = F("10") * F("1.0") * F("0.3") * F("0.7");
            Assert.That(rig.Health(t), Is.EqualTo(F("100") - removed));
        }

        /// <summary>E1-6 (hook Ids): two matches that differ only in a registered hook's Id hash differently; the same Id hashes the same.</summary>
        [Test]
        public void E16_HookIdsAreHashed()
        {
            // Hash of a fresh arena whose second faction registers one hook with the given Id.
            ulong HashWith(string id)
            {
                return new CombatRig(Catalog("kinetic", 10), null, null, null, false, new IIncomingHitHook[] { new RecordingHook(id, new List<string>()) }).Sim.ComputeStateHash();
            }
            Assert.That(HashWith("alpha"), Is.EqualTo(HashWith("alpha")));
            Assert.That(HashWith("alpha"), Is.Not.EqualTo(HashWith("beta")));
            Assert.That(new CombatRig(Catalog("kinetic", 10)).Sim.ComputeStateHash(), Is.Not.EqualTo(HashWith("alpha")), "the count is hashed too");
        }

        /// <summary>E1-6 (PendingHit.DamageType): a queued hit's damage type alone changes the state hash.</summary>
        [Test]
        public void E16_PendingHitDamageTypeIsHashed()
        {
            // Hash of a fresh match with one queued hit of the given damage type.
            ulong HashWith(string type)
            {
                Simulation sim = TestWorld.Started();
                sim.PendingHits.Enqueue(5, new EntityId(1), new PlayerId(0), new EntityId(2), Fix64.FromInt(10), false, "", default, 0, default, type);
                return sim.ComputeStateHash();
            }
            Assert.That(HashWith("kinetic"), Is.EqualTo(HashWith("kinetic")));
            Assert.That(HashWith("kinetic"), Is.Not.EqualTo(HashWith("blast")));
        }
    }
}
