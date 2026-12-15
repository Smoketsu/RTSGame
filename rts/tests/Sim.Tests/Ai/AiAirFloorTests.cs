// rts/tests/Sim.Tests/Ai/AiAirFloorTests.cs
// Acceptance tests AI-3 to AI-6 of rts/docs/specs/fire_faction.md F4.4 (rule AI-1, the anti-air floor, AiAirFloor.Apply): the worked example, the cases that leave the mix unchanged,
// the basis fallback to the pool and the loader ranges of the two plan keys. Calls the pure rule on a real view (the shipped fire plan, a started greybox_1v1 match) and a hand-made
// enemy model. Part of Rts.Sim.Tests.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Rts.Ai;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Factions;
using Rts.Sim.Teams;
using Rts.Sim.Tests.Data;
using Rts.Sim.Units;

namespace Rts.Sim.Tests.Ai
{
    /// <summary>Rule AI-1, package F4.</summary>
    [TestFixture]
    public class AiAirFloorTests
    {
        /// <summary>The shipped data, loaded once.</summary>
        private static DataSet? _data;

        /// <summary>The shipped data set.</summary>
        private static DataSet Data => _data ??= TestData.LoadAll();

        /// <summary>The seven profiles that carry the fire plan (the spec's section 0 list). Range: profile IDs.</summary>
        private static readonly string[] CarryingProfiles = { "aggressive_s5", "aggressive_s5_e", "aggressive_s5_kite", "aggressive_s5_mid", "aggressive_s5_s", "aggressive_s5_fp2", "aggressive_s5_rr", "aggressive_s5_rs", "aggressive_s5_rx", "aggressive_s5_rxr", "aggressive_s5_dd", "aggressive_s5_rxdd", "aggressive_s5_rxdb", "aggressive_s5_rxds", "aggressive_s5_rxdd_tc", "aggressive_s5_rxdd_tcw" };

        /// <summary>A view of a started greybox_1v1 match, Fire in slot 0 and Skai in slot 1 (only the unit catalogue and supply are read).</summary>
        private static AiWorldView View()
        {
            // The two players of the case.
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(new PlayerId(0), new TeamId(0), "fire", "A"),
                new PlayerSetup(new PlayerId(1), new TeamId(1), "skai", "B"),
            };
            Simulation sim = new Simulation(new SimulationConfig(Data.CreateMatchSettings(1234), Data.Content, players,
                BuiltInMechanics.CreateRegistry(), Data.Tuning, Data.RequireMap("greybox_1v1")));
            sim.Start();
            return AiWorldView.Build(sim, new PlayerId(0));
        }

        /// <summary>The shipped aggressive_s5 fire plan.</summary>
        private static AiFactionPlan FirePlan => AiProfile.FromDataSet(Data, "aggressive_s5").RequireFaction("fire");

        /// <summary>The enemy model with <paramref name="rocs"/> Roc Riders. Unit: units.</summary>
        private static SortedDictionary<string, Fix64> Model(int rocs)
        {
            SortedDictionary<string, Fix64> model = new SortedDictionary<string, Fix64>(StringComparer.Ordinal);
            if (rocs > 0)
            {
                model["skai.roc_rider"] = Fix64.FromInt(rocs);
            }
            return model;
        }

        /// <summary>A mix as a dictionary.</summary>
        private static Dictionary<string, int> Mix(int slagfist, int ember, int skyburner)
        {
            return new Dictionary<string, int> { ["fire.slagfist"] = slagfist, ["fire.ember_slinger"] = ember, ["fire.skyburner"] = skyburner };
        }

        /// <summary>The result as "id=weight" text in ordinal ID order, zero weights kept.</summary>
        private static string Text(IReadOnlyDictionary<string, int> mix)
        {
            return string.Join(",", mix.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key.Substring(5) + "=" + p.Value));
        }

        /// <summary>AI-3: the worked example of F4.2 exactly (D 539; Skyburner 337, Ember Slinger 202, Slagfist 1000; share 539 / 1539), and the same when the mix is the plan composition (counter-mix off).</summary>
        [Test]
        public void AI3_WorkedExample()
        {
            AiWorldView view = View();
            AiFactionPlan plan = FirePlan;
            IReadOnlyDictionary<string, int> result = AiAirFloor.Apply(view, plan, Mix(1000, 0, 0), Model(1));
            Assert.That(Text(result), Is.EqualTo("ember_slinger=202,skyburner=337,slagfist=1000"));
            Assert.That(202 + 337, Is.EqualTo(539));
            // Mix = plan composition (use_counter_mix off): scaled 75 / 15 / 10 gives an anti-air weight of 25 of 100; the floor adds D 16 (9 Skyburner, 6 Ember Slinger, remainder 1 to the Skyburner).
            Dictionary<string, int> composition = new Dictionary<string, int> { ["fire.slagfist"] = 75, ["fire.skyburner"] = 15, ["fire.ember_slinger"] = 10 };
            AiFactionPlan custom = new AiFactionPlan("fire", plan.WorkerUnitId, plan.SupplyBuildingId, plan.BuildOrder, composition, Fix64.Zero, Fix64.One, 20,
                minAntiAirShare: Fix64.Parse("0.35"));
            Assert.That(Text(AiAirFloor.Apply(view, custom, custom.Composition, Model(1))), Is.EqualTo("ember_slinger=16,skyburner=25,slagfist=75"));
        }

        /// <summary>AI-4: unchanged (the same object) when the keys are absent, s is 0, no flyer is in the model with g 1, or the share is already met.</summary>
        [Test]
        public void AI4_UnchangedCases()
        {
            AiWorldView view = View();
            AiFactionPlan plan = FirePlan;
            Dictionary<string, int> mix = Mix(1000, 0, 0);
            // Keys absent: the earth plan of aggressive_s5 never sets them.
            AiFactionPlan earth = AiProfile.FromDataSet(Data, "aggressive_s5").RequireFaction("earth");
            Assert.That(earth.MinAntiAirShare, Is.EqualTo(Fix64.Zero));
            Assert.That(earth.AntiAirTriggerSupply, Is.EqualTo(1));
            Assert.That(AiAirFloor.Apply(view, earth, mix, Model(1)), Is.SameAs(mix), "keys absent");
            // s 0.
            AiFactionPlan zero = new AiFactionPlan("fire", plan.WorkerUnitId, plan.SupplyBuildingId, plan.BuildOrder, plan.Composition, Fix64.Zero, Fix64.One, 20, minAntiAirShare: Fix64.Zero);
            Assert.That(AiAirFloor.Apply(view, zero, mix, Model(1)), Is.SameAs(mix), "s is 0");
            // No flyer in the model, g 1.
            Assert.That(AiAirFloor.Apply(view, plan, mix, Model(0)), Is.SameAs(mix), "no flyer");
            // Share already met: 400 of 1000.
            Dictionary<string, int> met = Mix(600, 150, 250);
            Assert.That(AiAirFloor.Apply(view, plan, met, Model(1)), Is.SameAs(met), "share met");
            // g 0 applies before any flyer is seen.
            AiFactionPlan trigger0 = new AiFactionPlan("fire", plan.WorkerUnitId, plan.SupplyBuildingId, plan.BuildOrder, plan.Composition, Fix64.Zero, Fix64.One, 20,
                minAntiAirShare: Fix64.Parse("0.35"), antiAirTriggerSupply: 0);
            Assert.That(AiAirFloor.Apply(view, trigger0, mix, Model(0)), Is.Not.SameAs(mix), "g 0");
        }

        /// <summary>AI-5: a plan with no anti-air weight above 0 spreads D equally over the pool's anti-air units, the remainder to the lowest ordinal ID.</summary>
        [Test]
        public void AI5_BasisFallbackToThePool()
        {
            AiWorldView view = View();
            AiFactionPlan plan = FirePlan;
            AiFactionPlan ground = new AiFactionPlan("fire", plan.WorkerUnitId, plan.SupplyBuildingId, plan.BuildOrder, new Dictionary<string, int> { ["fire.slagfist"] = 100 }, Fix64.Zero, Fix64.One, 20,
                minAntiAirShare: Fix64.Parse("0.35"));
            // The pool's anti-air unit IDs, ordinal.
            List<string> antiAir = AiCounter.Pool(view, "fire").Where(u => u.Weapon != null && u.Weapon.CanTargetAir).Select(u => u.Id).OrderBy(i => i, StringComparer.Ordinal).ToList();
            Assert.That(antiAir.Count, Is.GreaterThanOrEqualTo(2));
            IReadOnlyDictionary<string, int> result = AiAirFloor.Apply(view, ground, new Dictionary<string, int> { ["fire.slagfist"] = 1000 }, Model(1));
            // D is 539 for T 1000.
            int each = 539 / antiAir.Count;
            int remainder = 539 - each * antiAir.Count;
            for (int i = 0; i < antiAir.Count; i++)
            {
                Assert.That(result[antiAir[i]], Is.EqualTo(each + (i == 0 ? remainder : 0)), antiAir[i]);
            }
            Assert.That(result["fire.slagfist"], Is.EqualTo(1000));
        }

        /// <summary>The text of aggressive_s5.json with one replacement applied, parsed.</summary>
        private static AiProfile Edited(string oldText, string newText)
        {
            string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", "aggressive_s5.json")).Replace("\r\n", "\n");
            Assert.That(text, Does.Contain(oldText));
            return AiProfile.Parse(text.Replace(oldText, newText), "ai/aggressive_s5.json", Data.Content);
        }

        /// <summary>AI-6: min_anti_air_share 0.91 and -0.01 and anti_air_trigger_supply 201 and -1 are rejected naming the key; the bounds are accepted; the fire block is present and equal in all seven profiles.</summary>
        [Test]
        public void AI6_LoaderAndProfiles()
        {
            foreach (string bad in new[] { "0.91", "-0.01" })
            {
                DataValidationException error = Expect.Throws<DataValidationException>(() => Edited("\"min_anti_air_share\": 0.35", "\"min_anti_air_share\": " + bad));
                Assert.That(error.Message, Does.Contain("min_anti_air_share"));
            }
            foreach (string bad in new[] { "201", "-1" })
            {
                DataValidationException error = Expect.Throws<DataValidationException>(() => Edited("\"anti_air_trigger_supply\": 1", "\"anti_air_trigger_supply\": " + bad));
                Assert.That(error.Message, Does.Contain("anti_air_trigger_supply"));
            }
            Assert.That(Edited("\"min_anti_air_share\": 0.35", "\"min_anti_air_share\": 0.9").RequireFaction("fire").MinAntiAirShare, Is.EqualTo(Fix64.Parse("0.9")));
            Assert.That(Edited("\"anti_air_trigger_supply\": 1", "\"anti_air_trigger_supply\": 0").RequireFaction("fire").AntiAirTriggerSupply, Is.EqualTo(0));
            // The fire plan text (from its key to the end of the file) of each carrying profile.
            string reference = string.Empty;
            foreach (string id in CarryingProfiles)
            {
                string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", id + ".json")).Replace("\r\n", "\n");
                string block = text.Substring(text.IndexOf("    \"fire\": {", StringComparison.Ordinal));
                reference = reference.Length == 0 ? block : reference;
                Assert.That(block, Is.EqualTo(reference), id + " carries the same fire block");
                AiFactionPlan plan = AiProfile.FromDataSet(Data, id).RequireFaction("fire");
                Assert.That(plan.MinAntiAirShare, Is.EqualTo(Fix64.Parse("0.35")), id);
                Assert.That(plan.Abilities!.Burnout, Is.Not.Null, id);
            }
        }
    }
}
