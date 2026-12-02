// rts/tests/Sim.Tests/Earth/AttunementTests.cs
// Acceptance tests A-1 to A-10 of rts/docs/specs/earth_faction.md (package E2, Attunement). Part of Rts.Sim.Tests. Uses CombatRig: a 24 x 24 flat arena, the first
// player (P1) owns the shooters, the second player (P2) owns the victims and its faction has mechanic_id "tailoring" (the real TailoringMechanic, shipped earth.json).
// Shooters: kinetic 10, cooldown 1 s (20 ticks), range 5, no hit delay, so a shooter in range fires on tick 0, 20, 40 and so on. Victims: light, no weapon.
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
using Rts.Sim.Tests.Combat;
using Rts.Sim.Tests.Cycles;
using Rts.Sim.Tests.Data;
using Rts.Sim.Units;
using static Rts.Sim.Tests.Combat.CombatRig;

namespace Rts.Sim.Tests.Earth
{
    /// <summary>Attunement through the incoming-hit hook (earth_faction.md 2.2 and 2.6).</summary>
    [TestFixture]
    public class AttunementTests
    {
        /// <summary>Definition ID of the kinetic shooter.</summary>
        private const string Shooter = "t.shooter";

        /// <summary>Definition ID of the blast shooter (range 7, blast 10, splash radius 1.5).</summary>
        private const string Mortar = "t.mortar";

        /// <summary>Definition ID of the 1000-health light victim.</summary>
        private const string Big = "t.big";

        /// <summary>Definition ID of the 100-health light victim.</summary>
        private const string Light = "t.light";

        /// <summary>Definition ID of the light 1000-health building victim (footprint 1).</summary>
        private const string Building = "t.building";

        /// <summary>Definition ID of the weaponless Titan stand-in: an HQ (Rooted or Uprooted as the test sets it), 1000 health, light armour in both states.</summary>
        private const string Titan = "t.titan";

        /// <summary>The kinetic shooter's damage per hit. Unit: health points.</summary>
        private static readonly Fix64 Ten = Fix64.FromInt(10);

        /// <summary>The shipped attunement gain per hit, 0.01. Unit: fraction.</summary>
        private static readonly Fix64 Gain = Fix64.Parse("0.01");

        /// <summary>The shipped attunement cap, 0.30. Unit: fraction.</summary>
        private static readonly Fix64 Cap = Fix64.Parse("0.3");

        /// <summary>Catalog with the shooters and the victims described in the file header.</summary>
        private static ContentCatalog Catalog()
        {
            ContentCatalog catalog = NewCatalog();
            AddUnit(catalog, Shooter, MovementLayer.Ground, 100, "light",
                new WeaponDefinition(Ten, "kinetic", Fix64.FromInt(5), Fix64.One, true, true, true, false, 0, Fix64.Zero));
            AddUnit(catalog, Mortar, MovementLayer.Ground, 100, "light",
                new WeaponDefinition(Ten, "blast", Fix64.FromInt(7), Fix64.One, true, true, true, false, 0, F("1.5")));
            AddUnit(catalog, Big, MovementLayer.Ground, 1000, "light");
            AddUnit(catalog, Light, MovementLayer.Ground, 100, "light");
            AddUnit(catalog, Building, MovementLayer.Ground, 1000, "light", null, 1);
            catalog.AddUnit(new UnitDefinition(Titan, "Titan", TestWorld.TestFactionId, MovementLayer.Ground, Fix64.FromInt(1000), Fix64.FromInt(2), 0, Fix64.Half, 0, 0,
                "light", Fix64.FromInt(8), null, new HqDefinition("light", "light", TestWorld.WorkerId),
                new UnitEconomyDefinition(Fix64.FromInt(10), false, false, new List<string>(), false, 0, 0)));
            return catalog;
        }

        /// <summary>The arena tuning (separation off) with attunement_applies_to_structures set as given.</summary>
        /// <param name="structures">Value of attunement_applies_to_structures.</param>
        private static Tuning ArenaTuningWith(bool structures)
        {
            // The shipped files; the terrain edits are those of CombatRig.ArenaTuning, the earth edit is this test's.
            List<DataSourceFile> files = TestData.ReadAll();
            // Index of the terrain tuning file in the list.
            int terrain = files.FindIndex(f => f.Path == "tuning/terrain.json");
            files[terrain] = new DataSourceFile(files[terrain].Path, files[terrain].Text
                .Replace("\"separation_strength\": 0.5", "\"separation_strength\": 0")
                .Replace("\"sidestep_strength\": 0.5", "\"sidestep_strength\": 0")
                .Replace("\"crowd_arrival_radius_tiles\": 3", "\"crowd_arrival_radius_tiles\": 0"));
            // Index of the Earth tuning file in the list.
            int earth = files.FindIndex(f => f.Path == "tuning/earth.json");
            files[earth] = new DataSourceFile(files[earth].Path, files[earth].Text
                .Replace("\"attunement_applies_to_structures\": false", "\"attunement_applies_to_structures\": " + (structures ? "true" : "false")));
            return DataLoader.Load(files).Tuning;
        }

        /// <summary>A rig whose second player is a Tailoring player.</summary>
        /// <param name="structures">Value of attunement_applies_to_structures.</param>
        private static CombatRig NewRig(bool structures = false)
        {
            return new CombatRig(Catalog(), null, ArenaTuningWith(structures), null, false, null, TailoringMechanic.MechanicId);
        }

        /// <summary>The running Tailoring mechanic of a rig.</summary>
        private static TailoringMechanic Mech(CombatRig rig)
        {
            return (TailoringMechanic)rig.Sim.Mechanics[TailoringMechanic.MechanicId];
        }

        /// <summary>Resistance of a unit against a type, or 0 when it holds none. Unit: fraction.</summary>
        private static Fix64 Res(CombatRig rig, EntityId id, string type)
        {
            if (Mech(rig).TryGetAttunement(id, out IReadOnlyDictionary<string, Fix64>? all) && all.TryGetValue(type, out Fix64 value))
            {
                return value;
            }
            return Fix64.Zero;
        }

        /// <summary>Damage of every UnitDamagedEvent on a target so far, in order. Unit: health points.</summary>
        private static List<Fix64> Hits(CombatRig rig, EntityId target)
        {
            return rig.Of<UnitDamagedEvent>().Where(e => e.Target == target).Select(e => e.Damage).ToList();
        }

        /// <summary>A-1: the fade interval is 200 ticks at 20 ticks per second and 300 at 30.</summary>
        [Test]
        public void A1_FadeIntervalFollowsTheTickRate()
        {
            EarthTuning earth = TestData.LoadAll().Tuning.Earth;
            Assert.That(earth.AttunementFadeIntervalTicks(new MatchClock(20)), Is.EqualTo(200));
            Assert.That(earth.AttunementFadeIntervalTicks(new MatchClock(30)), Is.EqualTo(300));
        }

        /// <summary>A-2: the first hit removes 10, resistance is then 0.01, the next hit removes 10 x (1 - 0.01).</summary>
        [Test]
        public void A2_FirstHitFullThenOnePercent()
        {
            CombatRig rig = NewRig();
            EntityId a = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId t = rig.Add(Big, P2, "6.5", "10.5");
            rig.Attack(a, t);
            rig.Step();
            Assert.That(rig.Health(t), Is.EqualTo(F("990")));
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Gain));
            rig.Step(20);
            Assert.That(Hits(rig, t), Is.EqualTo(new List<Fix64> { Ten, Ten * (Fix64.One - Gain) }));
        }

        /// <summary>A-3: 31 hits a second apart; resistance after hits 30 and 31 is Min(cap, fold); hit 32 removes 7.</summary>
        [Test]
        public void A3_CapHoldsAfterThirtyHits()
        {
            CombatRig rig = NewRig();
            EntityId a = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId t = rig.Add(Big, P2, "6.5", "10.5");
            rig.Attack(a, t);
            // Fold of the expected resistance after each hit. Unit: fraction. Range: 0 to the cap.
            Fix64 expected = Fix64.Zero;
            // Hit number, counted from 1; hit n lands on tick 20 (n - 1).
            for (int n = 1; n <= 31; n++)
            {
                rig.Step(n == 1 ? 1 : 20);
                expected = Fix64.Min(Cap, expected + Gain);
                Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(expected), "after hit " + n);
            }
            Assert.That(expected, Is.EqualTo(Cap));
            rig.Step(20);
            Fix64 last = Hits(rig, t).Last();
            Assert.That(last, Is.EqualTo(Ten * (Fix64.One - Cap)), "hit 32");
            Assert.That(last >= Fix64.FromInt(7) - Fix64.Epsilon * 4 && last <= Fix64.FromInt(7) + Fix64.Epsilon * 4, Is.True, "about 7");
        }

        /// <summary>A-4: three shooters hit on one tick; each removes 10 and the resistance after the step is 0.03.</summary>
        [Test]
        public void A4_ThreeShootersOnOneTick()
        {
            CombatRig rig = NewRig();
            EntityId a1 = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId a2 = rig.Add(Shooter, P1, "2.5", "9.5");
            EntityId a3 = rig.Add(Shooter, P1, "2.5", "11.5");
            EntityId t = rig.Add(Big, P2, "6.5", "10.5");
            rig.Attack(a1, t);
            rig.Attack(a2, t);
            rig.Attack(a3, t);
            rig.Step();
            Assert.That(Hits(rig, t), Is.EqualTo(new List<Fix64> { Ten, Ten, Ten }));
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Gain * 3));
            Assert.That(Gain * 3, Is.EqualTo(F("0.03")));
        }

        /// <summary>A-5: blast hits add only blast; kinetic damage ignores blast resistance.</summary>
        [Test]
        public void A5_TypesAreSeparate()
        {
            CombatRig rig = NewRig();
            EntityId mortar = rig.Add(Mortar, P1, "2.5", "10.5");
            EntityId t = rig.Add(Big, P2, "8.5", "10.5");
            rig.Attack(mortar, t);
            // The kinetic shooter arrives on tick 41, after three blast hits (ticks 0, 20 and 40).
            rig.Sim.Submit(new SpawnUnitCommand(41, PlayerId.None, 1000, Shooter, P1, new FixVec2(F("4.5"), F("10.5"))));
            rig.Sim.Submit(new AttackUnitCommand(41, PlayerId.None, 1001, new EntityId(3), t));
            rig.Step(41);
            Assert.That(Res(rig, t, "blast"), Is.EqualTo(Gain * 3));
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Fix64.Zero));
            rig.Step(1);
            Assert.That(Hits(rig, t).Last(), Is.EqualTo(Ten), "kinetic is not reduced by blast resistance");
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Gain));
            Assert.That(Res(rig, t, "blast"), Is.EqualTo(Gain * 3));
        }

        /// <summary>A-7: every splash victim gains one hit of blast, the primary target too.</summary>
        [Test]
        public void A7_EachSplashVictimGainsOneHit()
        {
            CombatRig rig = NewRig();
            EntityId mortar = rig.Add(Mortar, P1, "2.5", "10.5");
            EntityId t = rig.Add(Light, P2, "8.5", "10.5");
            EntityId v1 = rig.Add(Light, P2, "9.5", "10.5");
            EntityId v2 = rig.Add(Light, P2, "8.5", "11.5");
            rig.Attack(mortar, t);
            rig.Step();
            Assert.That(rig.Of<UnitDamagedEvent>().Count, Is.EqualTo(3));
            foreach (EntityId id in new[] { t, v1, v2 })
            {
                Assert.That(Res(rig, id, "blast"), Is.EqualTo(Gain), id.ToString());
                Assert.That(Mech(rig).TryGetAttunement(id, out IReadOnlyDictionary<string, Fix64>? all) && all.Count == 1, Is.True);
            }
        }

        /// <summary>A-6: fade steps at t + 200, 400, ... from the cap, the entry is gone at t + 1200, and a later hit moves the next fade.</summary>
        [Test]
        public void A6_Fade()
        {
            CombatRig rig = NewRig();
            EntityId a = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId t = rig.Add(Big, P2, "6.5", "10.5");
            rig.Attack(a, t);
            // The 30th hit lands on tick 580; the shooter is removed after the 31st hit on tick 600, so the last hit is t = 600.
            rig.Remove(601, a);
            rig.Step(601);
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Cap));
            Assert.That(Mech(rig).TryGetLastHitTick(t, out int last), Is.True);
            Assert.That(last, Is.EqualTo(600));
            rig.Step(199);
            Assert.That(rig.Sim.Clock.Tick, Is.EqualTo(800), "stepped through tick 799 = t + 199");
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Cap), "0.30 at the end of t + 199");
            rig.Step(1);
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Cap - F("0.05")), "t + 200");
            rig.Step(200);
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Cap - F("0.05") - F("0.05")), "t + 400");
            rig.Step(800);
            Assert.That(Mech(rig).TryGetAttunement(t, out _), Is.False, "gone at t + 1200");
            Assert.That(Mech(rig).AttunementCount, Is.EqualTo(0));
        }

        /// <summary>A-6 (second half): a hit at t + 300 moves the next fade from t + 400 to t + 500.</summary>
        [Test]
        public void A6_AHitMovesTheNextFade()
        {
            CombatRig rig = NewRig();
            EntityId a = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId t = rig.Add(Big, P2, "6.5", "10.5");
            rig.Attack(a, t);
            // The first shooter fires 31 times (ticks 0 to 600, so t = 600 at the cap) and is removed on 601. A second shooter fires once, on tick 900 = t + 300.
            rig.Remove(601, a);
            rig.Sim.Submit(new SpawnUnitCommand(900, PlayerId.None, 1000, Shooter, P1, new FixVec2(F("2.5"), F("9.5"))));
            rig.Sim.Submit(new AttackUnitCommand(900, PlayerId.None, 1001, new EntityId(3), t));
            rig.Sim.Submit(new RemoveUnitCommand(901, PlayerId.None, 1002, new EntityId(3)));
            // Resistance after the fade at t + 200 (tick 800). Unit: fraction.
            Fix64 faded = Cap - F("0.05");
            rig.Step(801);
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(faded), "t + 200");
            rig.Step(100);
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(faded + Gain), "the hit on tick 900");
            Assert.That(Mech(rig).TryGetLastHitTick(t, out int last), Is.True);
            Assert.That(last, Is.EqualTo(900));
            rig.Step(200);
            Assert.That(rig.Sim.Clock.Tick, Is.EqualTo(1101));
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(faded + Gain - F("0.05")), "faded on tick 1100 = t + 500, and not on tick 1000 = t + 400");
        }

        /// <summary>A-8: a non-Tailoring victim holds no entry.</summary>
        [Test]
        public void A8_NonTailoringVictimHasNoEntry()
        {
            CombatRig rig = NewRig();
            // The P2 shooter hits a P1 unit (P1's faction has no mechanic).
            EntityId a = rig.Add(Shooter, P2, "2.5", "10.5");
            EntityId t = rig.Add(Big, P1, "6.5", "10.5");
            rig.Attack(a, t);
            rig.Step(41);
            Assert.That(Hits(rig, t), Is.EqualTo(new List<Fix64> { Ten, Ten, Ten }));
            Assert.That(Mech(rig).AttunementCount, Is.EqualTo(0));
        }

        /// <summary>A-8: a building gains no entry with the shipped switch false, and an entry with it true.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void A8_BuildingFollowsTheStructureSwitch(bool structures)
        {
            CombatRig rig = NewRig(structures);
            EntityId a = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId t = rig.Add(Building, P2, "6.5", "10.5");
            rig.Attack(a, t);
            rig.Step(21);
            Assert.That(Mech(rig).TryGetAttunement(t, out _), Is.EqualTo(structures));
            // Second hit (tick 20): reduced only when the switch is on.
            Assert.That(Hits(rig, t).Last(), Is.EqualTo(structures ? Ten * (Fix64.One - Gain) : Ten));
        }

        /// <summary>A-8: an Uprooted Titan gains; Rooted it neither gains nor applies its kept entry; uprooting again applies what is left.</summary>
        [Test]
        public void A8_TitanRootedNeitherGainsNorApplies()
        {
            CombatRig rig = NewRig();
            EntityId a = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId t = rig.Add(Titan, P2, "6.5", "10.5");
            rig.Attack(a, t);
            // Rooted at spawn: hits on ticks 0, 20, 40 gain nothing. Uprooted on tick 50: hits on 60 and 80 gain. Rooted on 90: hits on 100 and 120 neither gain nor
            // apply the kept entry. Uprooted on 130: the hit on 140 applies what is left.
            // (An HQ spawned away from resources starts Uprooted, so the test roots it on tick 0, after the spawns.)
            rig.At(0, sim => rig.Get(t).SetHqState(HqState.Rooted, 0));
            rig.At(50, sim => rig.Get(t).SetHqState(HqState.Uprooted, 0));
            rig.At(90, sim => rig.Get(t).SetHqState(HqState.Rooted, 0));
            rig.At(130, sim => rig.Get(t).SetHqState(HqState.Uprooted, 0));
            rig.Step(41);
            Assert.That(Mech(rig).TryGetAttunement(t, out _), Is.False, "Rooted: no gain");
            rig.Step(40);
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Gain * 2), "Uprooted: hits on 60 and 80 gain");
            rig.Step(41);
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Gain * 2), "Rooted again: kept, no gain");
            Assert.That(Hits(rig, t).Skip(5).Take(2), Is.EqualTo(new List<Fix64> { Ten, Ten }), "hits on 100 and 120 are not reduced");
            rig.Step(20);
            Assert.That(Hits(rig, t).Last(), Is.EqualTo(Ten * (Fix64.One - Gain * 2)), "Uprooted again: the kept 0.02 applies on tick 140");
        }

        /// <summary>A-8: the entry a Titan kept while Rooted still fades.</summary>
        [Test]
        public void A8_TitanKeptEntryStillFadesWhileRooted()
        {
            CombatRig rig = NewRig();
            EntityId a = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId t = rig.Add(Titan, P2, "6.5", "10.5");
            rig.Attack(a, t);
            // Uprooted for hits on ticks 0, 20 and 40 (0.03), Rooted from tick 50; the last gaining hit is tick 40, so the fade comes on tick 240.
            rig.At(0, sim => rig.Get(t).SetHqState(HqState.Uprooted, 0));
            rig.At(50, sim => rig.Get(t).SetHqState(HqState.Rooted, 0));
            rig.Step(240);
            Assert.That(Res(rig, t, "kinetic"), Is.EqualTo(Gain * 3), "still held at the end of tick 239");
            rig.Step(1);
            Assert.That(Mech(rig).TryGetAttunement(t, out _), Is.False, "0.03 - 0.05 faded away on tick 240");
        }

        /// <summary>A-9: quake damage is outside CombatSystem and never attunes, even with structures switched on.</summary>
        [Test]
        public void A9_QuakeDamageGivesNoEntry()
        {
            ContentCatalog catalog = CycleWorld.Catalog();
            catalog.AddFaction(new FactionDefinition("tailor", "Tailor", TailoringMechanic.MechanicId, new List<string> { TestWorld.RunnerId }));
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(CycleWorld.P0, CycleWorld.T0, "tailor", "Alice"),
                new PlayerSetup(CycleWorld.P1, CycleWorld.T1, TestWorld.TestFactionId, "Bob"),
            };
            Tuning tuning = CycleWorld.EditedTuning("tuning/earth.json", "\"attunement_applies_to_structures\": false", "\"attunement_applies_to_structures\": true");
            Simulation sim = new Simulation(new SimulationConfig(new MatchSettings(1234, TestWorld.TicksPerSecond, 600), catalog, players, BuiltInMechanics.CreateRegistry(),
                tuning, CycleWorld.Map(), CycleWorld.ShippedCycles()));
            sim.Start();
            sim.Submit(new PickCycleCommand(0, PlayerId.None, 0, "quake"));
            sim.Submit(new SpawnUnitCommand(0, PlayerId.None, 1, CycleWorld.WallId, CycleWorld.P0, new FixVec2(F("5.5"), F("5.5"))));
            // Quake damage events on the wall, counted over the run. Range: 0 or more.
            int quakeHits = 0;
            while (sim.Clock.Tick <= 4900)
            {
                sim.Step();
                quakeHits += sim.Events.Current.OfType<UnitDamagedEvent>().Count(e => e.Target == new EntityId(1) && !e.Attacker.IsValid);
            }
            Assert.That(quakeHits, Is.GreaterThanOrEqualTo(4), "the Quake started on tick 4800 and damaged the wall");
            TailoringMechanic mech = (TailoringMechanic)sim.Mechanics[TailoringMechanic.MechanicId];
            Assert.That(mech.AttunementCount, Is.EqualTo(0));
        }

        /// <summary>A-10: two runs are equal at every hash tick, one extra hit changes the next hash, and the buffer count written is 0.</summary>
        [Test]
        public void A10_HashIsDeterministicAndCoversAttunement()
        {
            // Hashes after each step of a run of 120 ticks with a given number of shooters.
            List<ulong> RunHashes(int shooters)
            {
                CombatRig rig = NewRig();
                EntityId t = rig.Add(Big, P2, "6.5", "10.5");
                for (int i = 0; i < shooters; i++)
                {
                    EntityId a = rig.Add(Shooter, P1, "2.5", (9.5 + i).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                    rig.Attack(a, t);
                }
                List<ulong> hashes = new List<ulong>();
                for (int i = 0; i < 120; i++)
                {
                    rig.Step();
                    hashes.Add(rig.Sim.ComputeStateHash());
                }
                return hashes;
            }
            Assert.That(RunHashes(1), Is.EqualTo(RunHashes(1)), "two runs equal at every tick");
            Assert.That(RunHashes(2)[0], Is.Not.EqualTo(RunHashes(1)[0]), "one extra hit changes the first hash");
            // The buffer count the mechanic writes: hash a mechanic with a buffered hit mid-step is not reachable, so read it through the hasher after a step.
            CombatRig after = NewRig();
            EntityId victim = after.Add(Big, P2, "6.5", "10.5");
            EntityId shooter = after.Add(Shooter, P1, "2.5", "10.5");
            after.Attack(shooter, victim);
            after.Step();
            StateHasher hasher = new StateHasher();
            Mech(after).WriteHash(hasher);
            StateHasher expected = new StateHasher();
            expected.Write(1);
            expected.Write(victim);
            expected.Write(0);
            expected.Write(1);
            expected.Write("kinetic");
            expected.Write(Gain);
            expected.Write(0);
            expected.Write(0);
            expected.Write(0);
            Assert.That(hasher.Hash, Is.EqualTo(expected.Hash), "layout of earth_faction.md 2.6 with a buffer count of 0");
        }

        /// <summary>
        /// A-10 (coverage): two units, two damage types, a non-zero LastHitTick. The mechanic's hash equals the hand-built layout of earth_faction.md 2.6, and changing
        /// one resistance value, one LastHitTick, the type count of one entry or the entry count alone changes the state hash (and undoing it restores the hash).
        /// No entity is added to the match; the flips edit the mechanic's entries directly (internal access, test only).
        /// </summary>
        [Test]
        public void A10_EachAttunementFieldChangesTheHash()
        {
            CombatRig rig = NewRig();
            EntityId v1 = rig.Add(Big, P2, "6.5", "10.5");
            EntityId v2 = rig.Add(Big, P2, "6.5", "13.5");
            EntityId k1 = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId m1 = rig.Add(Mortar, P1, "2.5", "9.5");
            EntityId k2 = rig.Add(Shooter, P1, "2.5", "13.5");
            EntityId m2 = rig.Add(Mortar, P1, "2.5", "14.5");
            rig.Attack(k1, v1);
            rig.Attack(m1, v1);
            rig.Attack(k2, v2);
            rig.Attack(m2, v2);
            // The second mortar is removed on tick 1, after one hit: v2 holds blast 0.01 and kinetic 0.02, v1 holds 0.02 of each; every entry was last hit on tick 20.
            rig.Remove(1, m2);
            rig.Step(21);
            TailoringMechanic mech = Mech(rig);
            StateHasher actual = new StateHasher();
            mech.WriteHash(actual);
            StateHasher expected = new StateHasher();
            expected.Write(2);
            expected.Write(v1);
            expected.Write(20);
            expected.Write(2);
            expected.Write("blast");
            expected.Write(Gain * 2);
            expected.Write("kinetic");
            expected.Write(Gain * 2);
            expected.Write(v2);
            expected.Write(20);
            expected.Write(2);
            expected.Write("blast");
            expected.Write(Gain);
            expected.Write("kinetic");
            expected.Write(Gain * 2);
            expected.Write(0);
            expected.Write(0);
            expected.Write(0);
            Assert.That(actual.Hash, Is.EqualTo(expected.Hash), "two units, two types, last hit on tick 20");
            // State hash of the untouched match, the reference for every flip. Range: any.
            ulong baseline = rig.Sim.ComputeStateHash();
            AttunementState first = mech.Entries[v1];
            AttunementState second = mech.Entries[v2];
            // One resistance value.
            first.Resistance["kinetic"] = first.Resistance["kinetic"] + Fix64.Epsilon;
            Assert.That(rig.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one resistance value");
            first.Resistance["kinetic"] = Gain * 2;
            Assert.That(rig.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            // One LastHitTick.
            second.LastHitTick = 21;
            Assert.That(rig.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one LastHitTick");
            second.LastHitTick = 20;
            Assert.That(rig.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            // The type count of one entry.
            second.Resistance.Remove("blast");
            Assert.That(rig.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one type count");
            second.Resistance["blast"] = Gain;
            Assert.That(rig.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            // The entry count (an entry for an ID no unit has; no unit is added).
            EntityId ghost = new EntityId(99);
            mech.Entries.Add(ghost, new AttunementState());
            Assert.That(rig.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "entry count");
            mech.Entries.Remove(ghost);
            Assert.That(rig.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            Assert.That(rig.Sim.Units.All.Count(), Is.EqualTo(5), "no unit was added by the flips (six spawned, the second mortar removed on tick 1)");
        }

        /// <summary>S2 (architecture rule 8): the view TryGetAttunement returns cannot be cast back to the hashed dictionary.</summary>
        [Test]
        public void TryGetAttunement_ReturnsAReadOnlyView()
        {
            CombatRig rig = NewRig();
            EntityId a = rig.Add(Shooter, P1, "2.5", "10.5");
            EntityId t = rig.Add(Big, P2, "6.5", "10.5");
            rig.Attack(a, t);
            rig.Step();
            Assert.That(Mech(rig).TryGetAttunement(t, out IReadOnlyDictionary<string, Fix64>? view), Is.True);
            Assert.That(view is IDictionary<string, Fix64> writable && !writable.IsReadOnly, Is.False, "not a writable dictionary");
            Assert.That(view is SortedDictionary<string, Fix64>, Is.False, "not the hashed SortedDictionary");
        }
    }
}
