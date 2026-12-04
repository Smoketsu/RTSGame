// rts/tests/Sim.Tests/Combat/AirDamageMultiplierTests.cs
// Acceptance tests E1-9 to E1-13 of rts/docs/specs/earth_faction.md (core change C3): the weapon key air_damage_multiplier. Absent key (bit-identical
// digest), loader bounds, the primary hit at fire time, blast victims at landing with mixed layers, and the full damage order. Part of Rts.Sim.Tests.
// Uses CombatRig: a 24 x 24 flat arena, attacker A (player 1) at (2.5, 10.5), weapon 12 blast range 7 (delay as given), shipped damage table
// (blast 0.75 / 1.0 / 1.25 against light / armoured / structure) and splash fraction 0.5, with air_damage_multiplier 0.5 added unless a test says otherwise.
// "Fold" means the expected value is computed in the test by the same Fix64 operations in the same order as the code.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rts.Sim;
using Rts.Sim.Combat;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Tests.Data;
using Rts.Sim.Units;
using static Rts.Sim.Tests.Combat.CombatRig;

namespace Rts.Sim.Tests.Combat
{
    /// <summary>The per-weapon multiplier on damage against targets whose effective layer is Air.</summary>
    [TestFixture]
    public class AirDamageMultiplierTests
    {
        /// <summary>Definition ID of the attacker (12 blast, air multiplier 0.5 unless a test says otherwise).</summary>
        private const string Att = "t.att";

        /// <summary>Armoured flyer, 100 health.</summary>
        private const string ArmFlyer = "t.armflyer";

        /// <summary>Light flyer, 100 health.</summary>
        private const string LightFlyer = "t.lightflyer";

        /// <summary>Armoured ground unit, 100 health.</summary>
        private const string ArmGround = "t.armground";

        /// <summary>Light ground unit, 100 health.</summary>
        private const string LightGround = "t.lightground";

        /// <summary>Ground unit with a dome of radius 3 and pool 100 (regeneration too slow to matter).</summary>
        private const string Dome100 = "t.dome100";

        /// <summary>Builds the catalog: the attacker with the given hit delay, blast radius and air multiplier (null leaves the key out), and the victim types.</summary>
        /// <param name="delay">Hit delay. Unit: ticks. Range: 0 to 10.</param>
        /// <param name="splash">Blast radius text. Unit: tiles. Range: 0 to 4.</param>
        /// <param name="air">Air multiplier text, or null for the key absent. Unit: multiplier. Range: 0.1 to 4.</param>
        private static ContentCatalog Catalog(int delay = 0, string splash = "0", string? air = "0.5")
        {
            ContentCatalog catalog = NewCatalog();
            AddUnit(catalog, Att, MovementLayer.Ground, 100, "light",
                new WeaponDefinition(Fix64.FromInt(12), "blast", Fix64.FromInt(7), Fix64.FromInt(10), true, true, true, false, delay, F(splash), null, false,
                    air == null ? (Fix64?)null : F(air)));
            AddUnit(catalog, ArmFlyer, MovementLayer.Air, 100, "armoured");
            AddUnit(catalog, LightFlyer, MovementLayer.Air, 100, "light");
            AddUnit(catalog, ArmGround, MovementLayer.Ground, 100, "armoured");
            AddUnit(catalog, LightGround, MovementLayer.Ground, 100, "light");
            AddUnit(catalog, Dome100, MovementLayer.Ground, 100, "light", null, 0, new ShieldDomeDefinition(Fix64.FromInt(3), Fix64.FromInt(100), Fix64.FromInt(60), Fix64.One));
            return catalog;
        }

        /// <summary>Test command code that grounds a flyer the way the statuses tests do: a Grounded status until <paramref name="until"/> and the Ground layer override.</summary>
        /// <param name="rig">The arena.</param>
        /// <param name="flyer">The unit to ground.</param>
        /// <param name="until">First tick the status no longer holds. Unit: ticks. Range: above the current tick.</param>
        private static void Ground(CombatRig rig, EntityId flyer, int until)
        {
            Unit unit = rig.Get(flyer);
            unit.Statuses.SetGrounded(until, "t.test");
            unit.SetLayerOverride(MovementLayer.Ground);
        }

        /// <summary>One shot at a target of the given definition at (8.5, 10.5); returns the damage it took. Unit: health points.</summary>
        /// <param name="catalog">The catalog.</param>
        /// <param name="target">Target definition ID.</param>
        private static Fix64 Shoot(ContentCatalog catalog, string target)
        {
            CombatRig rig = new CombatRig(catalog);
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId t = rig.Add(target, P2, "8.5", "10.5");
            rig.Attack(a, t);
            rig.Step();
            return F("100") - rig.Health(t);
        }

        // ------------------------------------------------------------------ E1-9 and E1-10: data

        /// <summary>True for the four static defences (P-009 gave them an air multiplier of 2).</summary>
        /// <param name="unitId">Unit definition ID. Range: any shipped unit ID.</param>
        private static bool IsTower(string unitId)
        {
            return unitId == "skai.perch_tower" || unitId == "water.coral_turret" || unitId == "earth.gravity_spire" || unitId == "fire.brazier";
        }

        /// <summary>E1-9: every shipped Skai, Water and Earth weapon loads with AirDamageMultiplier 1 except the Earth Lancer (0.75), the Fire Skyburner (1.1) and the four towers (2, P-009 E-lite plus F).</summary>
        [Test]
        public void E19_ShippedWeaponsLoadWithOne()
        {
            foreach (UnitDefinition unit in TestData.LoadAll().Content.Units.Values.Where(u => u.Weapon != null))
            {
                Assert.That(unit.Weapon!.AirDamageMultiplier, Is.EqualTo(unit.Id == "earth.lancer" ? F("0.75") : unit.Id == "fire.skyburner" ? F("1.1") : IsTower(unit.Id) ? F("2") : Fix64.One), unit.Id);
            }
        }

        /// <summary>
        /// E1-9: the digest writes the parsed value, so an absent key and an explicit 1 on every weapon give the same ComputeDigest; one weapon at 0.5 changes it.
        /// (The Lancer already carries 0.75 in both sets.)
        /// </summary>
        [Test]
        public void E19_AbsentKeyAndExplicitOneGiveTheSameDigest()
        {
            // The shipped files with every weapon that lacks the key getting an explicit "air_damage_multiplier": 1.
            List<DataSourceFile> explicitOne = TestData.ReadAll();
            for (int i = 0; i < explicitOne.Count; i++)
            {
                if (explicitOne[i].Path.StartsWith("units/", System.StringComparison.Ordinal) && explicitOne[i].Text.Contains("\"damage_type\":")
                    && !explicitOne[i].Text.Contains("\"air_damage_multiplier\":"))
                {
                    explicitOne[i] = new DataSourceFile(explicitOne[i].Path, explicitOne[i].Text.Replace("\"damage_type\":", "\"air_damage_multiplier\": 1,\n    \"damage_type\":"));
                }
            }
            ulong shipped = TestData.LoadAll().Content.ComputeDigest();
            Assert.That(DataLoader.Load(explicitOne).Content.ComputeDigest(), Is.EqualTo(shipped));
            Assert.That(DataLoader.Load(TestData.WithEdit("units/earth/lancer.json", "\"air_damage_multiplier\": 0.75,", "\"air_damage_multiplier\": 0.5,")).Content.ComputeDigest(), Is.Not.EqualTo(shipped));
        }

        /// <summary>E1-10: 0.09 and 4.01 are rejected naming the file and the key; 0.1 and 4 load; an unknown neighbour key is still rejected.</summary>
        [Test]
        public void E110_Loader()
        {
            foreach (string bad in new[] { "0.09", "4.01" })
            {
                DataValidationException ex = Expect.Throws<DataValidationException>(() =>
                    DataLoader.Load(TestData.WithEdit("units/earth/lancer.json", "\"air_damage_multiplier\": 0.75,", "\"air_damage_multiplier\": " + bad + ",")));
                Assert.That(ex.Message, Does.Contain("lancer.json"));
                Assert.That(ex.Message, Does.Contain("air_damage_multiplier"));
            }
            foreach (string good in new[] { "0.1", "4" })
            {
                Assert.That(DataLoader.Load(TestData.WithEdit("units/earth/lancer.json", "\"air_damage_multiplier\": 0.75,", "\"air_damage_multiplier\": " + good + ",")).Content.Units["earth.lancer"].Weapon!.AirDamageMultiplier,
                    Is.EqualTo(F(good)));
            }
            DataValidationException unknown = Expect.Throws<DataValidationException>(() =>
                DataLoader.Load(TestData.WithEdit("units/earth/lancer.json", "\"air_damage_multiplier\": 0.75,", "\"air_damage_multiplier\": 0.75,\n    \"air_damage_multiplier_typo\": 1,")));
            Assert.That(unknown.Message, Does.Contain("lancer.json"));
            Assert.That(unknown.Message, Does.Contain("air_damage_multiplier_typo"));
        }

        // ------------------------------------------------------------------ E1-11: primary hit at fire time

        /// <summary>E1-11 (a): against an armoured flyer the hit removes 6; an armoured ground unit 12; a light flyer 12 x 0.75 x 0.5 (fold).</summary>
        [Test]
        public void E111_Primary()
        {
            Assert.That(Shoot(Catalog(), ArmFlyer), Is.EqualTo(F("6")));
            Assert.That(Shoot(Catalog(), ArmGround), Is.EqualTo(F("12")));
            Assert.That(Shoot(Catalog(), LightFlyer), Is.EqualTo(F("12") * F("0.75") * F("0.5")));
            Assert.That(Shoot(Catalog(0, "0", null), ArmFlyer), Is.EqualTo(F("12")), "key absent: no change");
        }

        /// <summary>E1-11 (b): with hit_delay_ticks 2, a flyer grounded on the tick between fire and landing still loses 6 (the damage was fixed at fire time).</summary>
        [Test]
        public void E111_GroundedBetweenFireAndLandingStillLosesSix()
        {
            CombatRig rig = new CombatRig(Catalog(2));
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId f = rig.Add(ArmFlyer, P2, "8.5", "10.5");
            rig.Attack(a, f);
            rig.At(1, sim => Ground(rig, f, 100));
            rig.Step(3);
            Assert.That(rig.Get(f).EffectiveLayer, Is.EqualTo(MovementLayer.Ground), "it was grounded when the hit landed");
            Assert.That(F("100") - rig.Health(f), Is.EqualTo(F("6")));
        }

        /// <summary>E1-11 (c): a unit grounded at fire time that is airborne again at landing loses 12 (full damage fixed at fire time).</summary>
        [Test]
        public void E111_GroundedAtFireTimeLosesTwelve()
        {
            CombatRig rig = new CombatRig(Catalog(2));
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId f = rig.Add(ArmFlyer, P2, "8.5", "10.5");
            rig.Attack(a, f);
            // Grounded from tick 0 until tick 2: the status ends in step 3 of tick 2, before the hit lands in step 6.
            rig.At(0, sim => Ground(rig, f, 2));
            rig.Step(3);
            Assert.That(rig.Get(f).EffectiveLayer, Is.EqualTo(MovementLayer.Air), "airborne again when the hit landed");
            Assert.That(F("100") - rig.Health(f), Is.EqualTo(F("12")));
        }

        // ------------------------------------------------------------------ E1-12: blast victims

        /// <summary>E1-12 (a): ground primary 12; the armoured flyer in the radius loses 6 x 1.0 x 0.5 = 3, an armoured ground victim 6, a light ground victim 4.5.</summary>
        [Test]
        public void E112_BlastWithMixedLayers()
        {
            CombatRig rig = new CombatRig(Catalog(0, "1.5"));
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId primary = rig.Add(ArmGround, P2, "8.5", "10.5");
            EntityId flyer = rig.Add(ArmFlyer, P2, "9.5", "10.5");
            EntityId armoured = rig.Add(ArmGround, P2, "8.5", "11.5");
            EntityId light = rig.Add(LightGround, P2, "7.5", "10.5");
            rig.Attack(a, primary);
            rig.Step();
            Assert.That(F("100") - rig.Health(primary), Is.EqualTo(F("12")));
            Assert.That(F("100") - rig.Health(flyer), Is.EqualTo(F("12") * F("0.5") * F("1.0") * F("0.5")), "3");
            Assert.That(F("100") - rig.Health(armoured), Is.EqualTo(F("6")));
            Assert.That(F("100") - rig.Health(light), Is.EqualTo(F("12") * F("0.5") * F("0.75")), "4.5");
        }

        /// <summary>E1-12 (b): with an armoured flyer as the primary (it loses 6), the light ground victim still loses 4.5: the primary's multiplier does not reach the blast.</summary>
        [Test]
        public void E112_PrimaryMultiplierDoesNotReachTheBlast()
        {
            CombatRig rig = new CombatRig(Catalog(0, "1.5"));
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId primary = rig.Add(ArmFlyer, P2, "8.5", "10.5");
            EntityId light = rig.Add(LightGround, P2, "9.5", "10.5");
            rig.Attack(a, primary);
            rig.Step();
            Assert.That(F("100") - rig.Health(primary), Is.EqualTo(F("6")));
            Assert.That(F("100") - rig.Health(light), Is.EqualTo(F("4.5")));
        }

        /// <summary>E1-12 (c): a flyer victim grounded between fire and landing (delay 2) is a ground victim at landing, so the blast takes 6 from it.</summary>
        [Test]
        public void E112_GroundedVictimIsAGroundVictimAtLanding()
        {
            CombatRig rig = new CombatRig(Catalog(2, "1.5"));
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId primary = rig.Add(ArmGround, P2, "8.5", "10.5");
            EntityId flyer = rig.Add(ArmFlyer, P2, "9.5", "10.5");
            rig.Attack(a, primary);
            rig.At(1, sim => Ground(rig, flyer, 100));
            rig.Step(3);
            Assert.That(F("100") - rig.Health(flyer), Is.EqualTo(F("6")));
        }

        // ------------------------------------------------------------------ E1-13: order

        /// <summary>E1-13 (a): with a damage modifier answering 1.2 the flyer loses 12 x 1.0 x 0.5 x 1.2 (fold, in that order).</summary>
        [Test]
        public void E113_ModifierComesAfterTheAirMultiplier()
        {
            CombatRig rig = new CombatRig(Catalog(), F("1.2"));
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId f = rig.Add(ArmFlyer, P2, "8.5", "10.5");
            rig.Attack(a, f);
            rig.Step();
            Assert.That(F("100") - rig.Health(f), Is.EqualTo(F("12") * F("1.0") * F("0.5") * F("1.2")));
        }

        /// <summary>E1-13 (b): an allied dome (pool 100) covering the flyer absorbs the air-scaled amount (12 x 1.0 x 0.5 x 1.2), not 12 x 1.2; the flyer takes nothing.</summary>
        [Test]
        public void E113_DomeAbsorbsTheScaledAmount()
        {
            CombatRig rig = new CombatRig(Catalog(), F("1.2"));
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId f = rig.Add(ArmFlyer, P2, "8.5", "10.5");
            EntityId dome = rig.Add(Dome100, P2, "10.5", "10.5");
            rig.Attack(a, f);
            rig.Step();
            // Amount the dome took. Unit: health points.
            Fix64 scaled = F("12") * F("1.0") * F("0.5") * F("1.2");
            Assert.That(rig.Health(f), Is.EqualTo(F("100")));
            Assert.That(F("100") - rig.Get(dome).ShieldPool, Is.EqualTo(scaled));
        }

        /// <summary>A hook answering a fixed factor for blast damage.</summary>
        private sealed class BlastHook : IIncomingHitHook
        {
            /// <summary>Stable hook ID.</summary>
            public string Id => "t_blast_hook";

            /// <summary>0.5 for blast, 1 otherwise. Unit: fraction.</summary>
            public Fix64 IncomingDamageMultiplier(Simulation sim, Unit target, string damageType)
            {
                return damageType == "blast" ? F("0.5") : Fix64.One;
            }

            /// <summary>Nothing to record.</summary>
            public void OnHitLanded(Simulation sim, Unit target, string damageType)
            {
            }
        }

        /// <summary>E1-13 (c): with a C2 hook answering 0.5 for blast and no dome the flyer loses 12 x 1.0 x 0.5 x 0.5 (fold): the hook comes after the air multiplier.</summary>
        [Test]
        public void E113_IncomingHookComesAfterTheAirMultiplier()
        {
            CombatRig rig = new CombatRig(Catalog(), null, null, null, false, new IIncomingHitHook[] { new BlastHook() });
            EntityId a = rig.Add(Att, P1, "2.5", "10.5");
            EntityId f = rig.Add(ArmFlyer, P2, "8.5", "10.5");
            rig.Attack(a, f);
            rig.Step();
            Assert.That(F("100") - rig.Health(f), Is.EqualTo(F("12") * F("1.0") * F("0.5") * F("0.5")));
        }
    }
}
