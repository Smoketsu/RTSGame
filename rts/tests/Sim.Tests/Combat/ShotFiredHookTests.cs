// rts/tests/Sim.Tests/Combat/ShotFiredHookTests.cs
// Acceptance tests SF-2 to SF-5 of rts/docs/specs/fire_faction.md (core change FC-1, package F0): the shot-fired hook is called once per shot on its fire
// tick with the target's fire-time position (also for melee), in ascending attacker ID; a shell a dome absorbs in full calls nothing and a partly absorbed
// one calls once; registration is only at match start in ascending Id order; the hook Ids reach the state hash only when a hook exists and the hook adds no
// entity, event or random draw. SF-1 (nothing moves) is the unchanged existing suite and its pins. Part of Rts.Sim.Tests. Uses CombatRig: a 24 x 24 flat
// arena, attackers (player 1) near x 2.5, victims (player 2) near x 8.5, shipped damage table (blast 0.75 against light), no splash here.
using System;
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
    /// <summary>The faction-neutral shot-fired hook (core change FC-1).</summary>
    [TestFixture]
    public class ShotFiredHookTests
    {
        /// <summary>Definition ID of the ranged attacker (blast 12, range 7, hit delay 2).</summary>
        private const string Ranged = "t.ranged";

        /// <summary>Definition ID of the melee attacker (kinetic 10, range 1).</summary>
        private const string Melee = "t.melee";

        /// <summary>Definition ID of the light ground victim (100 health, no weapon).</summary>
        private const string Light = "t.light";

        /// <summary>Definition ID of the dome carrier (no weapon, dome radius 3, pool as given by the test's catalog).</summary>
        private const string Dome = "t.dome";

        /// <summary>One recorded call of the test hook.</summary>
        private readonly struct Call
        {
            /// <summary>Tick of the call. Unit: ticks. Range: 0 upward.</summary>
            public readonly int Tick;

            /// <summary>Attacker ID. Range: a registered unit ID (the unit may have been killed earlier in the same tick).</summary>
            public readonly EntityId Attacker;

            /// <summary>Target ID. Range: a live unit ID.</summary>
            public readonly EntityId Target;

            /// <summary>Target position at the call. Unit: tiles. Range: inside the map.</summary>
            public readonly FixVec2 Position;

            /// <summary>Definition ID of the attacker, the weapon's owner. Range: non-empty.</summary>
            public readonly string Definition;

            /// <summary>Stores one call.</summary>
            public Call(int tick, EntityId attacker, EntityId target, FixVec2 position, string definition)
            {
                Tick = tick;
                Attacker = attacker;
                Target = target;
                Position = position;
                Definition = definition;
            }
        }

        /// <summary>A hook that records every call into a log shared between hooks.</summary>
        private sealed class RecordingShotHook : IShotFiredHook
        {
            /// <summary>Shared log of "id:attacker" strings, so cross-hook order can be read. Range: one entry per call.</summary>
            private readonly List<string> _order;

            /// <summary>Every call, in call order. Range: one entry per shot.</summary>
            public List<Call> Calls { get; } = new List<Call>();

            /// <summary>Stores the ID and the shared log.</summary>
            public RecordingShotHook(string id, List<string> order)
            {
                Id = id;
                _order = order;
            }

            /// <summary>Stable hook ID.</summary>
            public string Id { get; }

            /// <summary>Records the call.</summary>
            public void OnShotFired(Simulation sim, Unit attacker, Unit target, WeaponDefinition weapon)
            {
                _order.Add(Id + ":" + attacker.Id);
                Calls.Add(new Call(sim.Clock.Tick, attacker.Id, target.Id, target.Position, attacker.Definition.Id));
            }
        }

        /// <summary>Catalog: ranged and melee attackers, a light victim and a dome carrier with the given pool.</summary>
        /// <param name="pool">Dome pool. Unit: health points. Range: above 0.</param>
        private static ContentCatalog Catalog(int pool = 100)
        {
            ContentCatalog catalog = NewCatalog();
            AddUnit(catalog, Ranged, MovementLayer.Ground, 100, "light", Weapon(12, 2, "0"));
            AddUnit(catalog, Melee, MovementLayer.Ground, 100, "light",
                new WeaponDefinition(Fix64.FromInt(10), "kinetic", Fix64.One, Fix64.FromInt(10), true, true, false));
            AddUnit(catalog, Light, MovementLayer.Ground, 100, "light");
            AddUnit(catalog, Dome, MovementLayer.Ground, 100, "light", null, 0,
                new ShieldDomeDefinition(Fix64.FromInt(3), Fix64.FromInt(pool), Fix64.FromInt(60), Fix64.One));
            return catalog;
        }

        /// <summary>Starts an arena whose second faction registers the given shot hooks.</summary>
        private static CombatRig Rig(ContentCatalog catalog, params IShotFiredHook[] hooks)
        {
            return new CombatRig(catalog, null, null, null, false, null, null, hooks);
        }

        /// <summary>SF-2: a ranged shot with hit delay 2 is recorded once, on its fire tick, at the target's fire-time position even though the target walks away.</summary>
        [Test]
        public void SF2_RangedShotIsRecordedOnceAtFireTimePosition()
        {
            // The hook under test and its shared log.
            RecordingShotHook hook = new RecordingShotHook("test", new List<string>());
            CombatRig rig = Rig(Catalog(), hook);
            EntityId a = rig.Add(Ranged, P1, "2.5", "10.5");
            EntityId t = rig.Add(Light, P2, "8.5", "10.5");
            rig.Attack(a, t);
            // The target is moved on the tick after the shot, inside the hit delay.
            rig.At(1, sim => Move(rig.Get(t)));
            rig.Step(6);
            // The one ShotFiredEvent of the match.
            ShotFiredEvent shot = rig.Of<ShotFiredEvent>().Single();
            Assert.That(hook.Calls.Count, Is.EqualTo(1));
            Assert.That(hook.Calls[0].Tick, Is.EqualTo(shot.Tick), "on the fire tick");
            Assert.That(hook.Calls[0].Position, Is.EqualTo(new FixVec2(F("8.5"), F("10.5"))), "the position at fire time");
            Assert.That(rig.Get(t).Position, Is.Not.EqualTo(hook.Calls[0].Position), "the target moved afterwards");
            Assert.That(hook.Calls[0].Attacker, Is.EqualTo(a));
            Assert.That(hook.Calls[0].Target, Is.EqualTo(t));
            Assert.That(hook.Calls[0].Definition, Is.EqualTo(Ranged));
        }

        /// <summary>Moves a unit one tile in y through the internal setter, for the walking-away test. </summary>
        private static void Move(Unit unit)
        {
            unit.SetPosition(new FixVec2(unit.Position.X, unit.Position.Y + Fix64.One));
        }

        /// <summary>SF-2: a melee hit calls the hook once.</summary>
        [Test]
        public void SF2_MeleeHitIsRecordedOnce()
        {
            RecordingShotHook hook = new RecordingShotHook("test", new List<string>());
            CombatRig rig = Rig(Catalog(), hook);
            EntityId a = rig.Add(Melee, P1, "8.0", "10.5");
            EntityId t = rig.Add(Light, P2, "8.5", "10.5");
            rig.Attack(a, t);
            rig.Step(3);
            Assert.That(rig.Of<ShotFiredEvent>().Count, Is.EqualTo(1));
            Assert.That(hook.Calls.Count, Is.EqualTo(1));
            Assert.That(hook.Calls[0].Definition, Is.EqualTo(Melee));
        }

        /// <summary>SF-2: two attackers firing on one tick are recorded in ascending attacker ID.</summary>
        [Test]
        public void SF2_TwoAttackersAreRecordedInAscendingId()
        {
            RecordingShotHook hook = new RecordingShotHook("test", new List<string>());
            CombatRig rig = Rig(Catalog(), hook);
            EntityId a1 = rig.Add(Ranged, P1, "2.5", "9.5");
            EntityId a2 = rig.Add(Ranged, P1, "2.5", "11.5");
            EntityId t = rig.Add(Light, P2, "8.5", "10.5");
            // Order the orders against the IDs: the higher ID is ordered first.
            rig.Attack(a2, t);
            rig.Attack(a1, t);
            rig.Step(2);
            Assert.That(hook.Calls.Count, Is.EqualTo(2));
            Assert.That(hook.Calls[0].Tick, Is.EqualTo(hook.Calls[1].Tick), "one tick");
            Assert.That(hook.Calls.Select(c => c.Attacker).ToList(), Is.EqualTo(new List<EntityId> { a1, a2 }));
        }

        /// <summary>Shared dome scene: attacker outside the dome, the dome carrier and the target inside it. Returns the hook's calls and the shot count.</summary>
        /// <param name="pool">Dome pool. Unit: health points. Range: above 0.</param>
        private static (List<Call> Calls, int Shots) DomeScene(int pool)
        {
            RecordingShotHook hook = new RecordingShotHook("test", new List<string>());
            CombatRig rig = Rig(Catalog(pool), hook);
            EntityId a = rig.Add(Ranged, P1, "2.5", "10.5");
            rig.Add(Dome, P2, "8.5", "10.5");
            EntityId t = rig.Add(Light, P2, "9.5", "10.5");
            rig.Attack(a, t);
            rig.Step(2);
            return (hook.Calls, rig.Of<ShotFiredEvent>().Count);
        }

        /// <summary>SF-3: a shell a dome absorbs in full (12 x 0.75 = 9 against a pool of 100) is not recorded; one absorbed in part (pool 5) is recorded once.</summary>
        [Test]
        public void SF3_DomeAbsorbedInFullIsNotRecordedAndInPartIsRecordedOnce()
        {
            (List<Call> fullCalls, int fullShots) = DomeScene(100);
            Assert.That(fullShots, Is.EqualTo(1), "the shot was fired");
            Assert.That(fullCalls.Count, Is.EqualTo(0), "absorbed in full: no call");
            (List<Call> partCalls, int partShots) = DomeScene(5);
            Assert.That(partShots, Is.EqualTo(1));
            Assert.That(partCalls.Count, Is.EqualTo(1), "absorbed in part: one call");
        }

        /// <summary>SF-4: registering after the match started throws; an empty Id and a duplicate Id throw.</summary>
        [Test]
        public void SF4_RegistrationRules()
        {
            CombatRig rig = Rig(Catalog());
            Expect.Throws<InvalidOperationException>(() => rig.Sim.RegisterShotFiredHook(new RecordingShotHook("late", new List<string>())));
            Expect.Throws<ArgumentException>(() => Rig(Catalog(), new RecordingShotHook("", new List<string>())));
            Expect.Throws<InvalidOperationException>(() => Rig(Catalog(), new RecordingShotHook("same", new List<string>()), new RecordingShotHook("same", new List<string>())));
        }

        /// <summary>SF-4: hooks "a" and "b" are called a then b for every shot, whatever the registration order.</summary>
        [Test]
        public void SF4_HooksAreCalledInAscendingIdOrder()
        {
            // Shared log of "id:attacker".
            List<string> order = new List<string>();
            CombatRig rig = Rig(Catalog(), new RecordingShotHook("b", order), new RecordingShotHook("a", order));
            EntityId a = rig.Add(Ranged, P1, "2.5", "10.5");
            EntityId t = rig.Add(Light, P2, "8.5", "10.5");
            rig.Attack(a, t);
            rig.Step(2);
            Assert.That(rig.Sim.ShotFiredHooks.Select(h => h.Id).ToList(), Is.EqualTo(new List<string> { "a", "b" }));
            Assert.That(order, Is.EqualTo(new List<string> { "a:" + a, "b:" + a }));
        }

        /// <summary>SF-5: one hook changes the state hash against none, renaming it changes it again, and it adds no entity, event or random draw.</summary>
        [Test]
        public void SF5_HashAndNoSideEffects()
        {
            // Runs the same fight with the given hooks; returns the rig after 6 ticks.
            CombatRig Run(params IShotFiredHook[] hooks)
            {
                CombatRig rig = Rig(Catalog(), hooks);
                EntityId a = rig.Add(Ranged, P1, "2.5", "10.5");
                EntityId t = rig.Add(Light, P2, "8.5", "10.5");
                rig.Attack(a, t);
                rig.Step(6);
                return rig;
            }
            CombatRig none = Run();
            CombatRig one = Run(new RecordingShotHook("alpha", new List<string>()));
            CombatRig renamed = Run(new RecordingShotHook("beta", new List<string>()));
            Assert.That(one.Sim.ComputeStateHash(), Is.Not.EqualTo(none.Sim.ComputeStateHash()));
            Assert.That(renamed.Sim.ComputeStateHash(), Is.Not.EqualTo(one.Sim.ComputeStateHash()));
            Assert.That(Run(new RecordingShotHook("alpha", new List<string>())).Sim.ComputeStateHash(), Is.EqualTo(one.Sim.ComputeStateHash()));
            Assert.That(one.Log.Count, Is.EqualTo(none.Log.Count), "no extra events");
            Assert.That(one.Sim.Units.Count, Is.EqualTo(none.Sim.Units.Count), "no extra entity");
            Assert.That(one.Sim.Rng.State, Is.EqualTo(none.Sim.Rng.State));
            Assert.That(one.Sim.Rng.DrawCount, Is.EqualTo(none.Sim.Rng.DrawCount));
        }
    }
}
