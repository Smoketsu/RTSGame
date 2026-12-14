// rts/tests/Sim.Tests/Ai/AiEarthPlanTests.cs
// Acceptance tests AI-1 to AI-3 of rts/docs/specs/earth_faction.md (package E4, the Earth AI plan and harness cells): the Skai-versus-Water aggressive_s5 game
// is unchanged, earth_vs_skai and earth_vs_water on prototype_1v1 end decided inside the time limit with fewer than 1 rejected command per 10 issued, and
// the median-length limit of earth_vs_water is PASS or FAIL, never DEFERRED. Real games through the harness entry point. Part of Rts.Sim.Tests.
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Rts.Sim.Data;
using Rts.Sim.Tests.Data;
using Rts.Sim.Tests.Harness;
using Rts.Tools.BalanceHarness;

namespace Rts.Sim.Tests.Ai
{
    /// <summary>Package E4: the Earth plan in aggressive_s5.</summary>
    [TestFixture]
    public class AiEarthPlanTests
    {
        /// <summary>Base seed of every game here, as text for the command line. Unit: integer. Range: any; the value of the pinned AI games.</summary>
        private const string Seed = "20261026";

        /// <summary>Time limit of the Earth games, as text for the command line. Unit: seconds. Range: 300 to 7200; the batch value of harness_batch.json.</summary>
        private const string LimitSeconds = "2400";

        /// <summary>Deletes the temporary folders.</summary>
        [OneTimeTearDown]
        public void TearDown()
        {
            HarnessTestSupport.Cleanup();
        }

        /// <summary>Plays one traced prototype_1v1 game with aggressive_s5 on both sides; returns the record line and the trace text.</summary>
        private static string Play(string matchup, string limitSeconds, out string trace)
        {
            // Trace file path in a temporary folder.
            string path = Path.Combine(HarnessTestSupport.NewFolder(), "trace.txt");
            int exit = HarnessTestSupport.Run(new[] { "--data", TestData.FindDataDirectory(), "--trace", "--map", "prototype_1v1", "--matchup", matchup, "--profile-a", "aggressive_s5",
                "--profile-b", "aggressive_s5", "--seed", Seed, "--max-game-seconds", limitSeconds, "--out", path }, out string output, out string error);
            Assert.That(exit, Is.EqualTo(0), error);
            trace = File.ReadAllText(path);
            return output;
        }

        /// <summary>Commands in the per-interval trace lines (the kind:count pairs of the cmds= or rejected= column), summed over both players. Unit: commands. Range: 0 upward.</summary>
        private static int Sum(string trace, string key)
        {
            // Running total. Unit: commands. Range: 0 upward.
            int total = 0;
            foreach (Match line in Regex.Matches(trace, " " + key + "=(\\S+)"))
            {
                foreach (Match pair in Regex.Matches(line.Groups[1].Value, ":(\\d+)"))
                {
                    total += int.Parse(pair.Groups[1].Value);
                }
            }
            return total;
        }

        /// <summary>AI-1: the aggressive_s5 Skai-versus-Water trace hash and end tick are the pinned ones (the Earth plan changes no other plan).</summary>
        [Test]
        public void Ai1_SkaiVersusWaterIsUnchanged()
        {
            // Re-pinned for Fire F1 (Fire data and fire.json change the content digest): old hash 47bac1d5b3cba903, new c51cc32a7055cace; end tick 10557 and winner slot0 unchanged.
            string output = Play("skai_vs_water", "600", out string _);
            // Re-pinned for P-010 (scorch_burn_damage 1 to 2 and its comment change the content digest): hash only; end tick, winner and play signature unchanged (compared against origin/main data, reports/p010_scorch).
            // Re-pinned for P-009 and P-011 (tower values, tower build-order steps, kite factor, Earth caster and opening weights): play changed: was slot0 10557 hash 3df2da0079a111cc, now undecided at 11999 (compared against origin/main data, reports/p009_p011).
            // Re-pinned for P-013 option A (Water plan of aggressive_s5: composition, build orders, min_anti_air_share; data only, content digest unchanged): end tick 11999 and undecided unchanged, hash old 5496ab1eb595e234, new 8a2a090042ee06e9.
            // Re-pinned for P-013 option C (water_unit_dry_speed_multiplier 0.85 to 1.0 changes the content digest): hash only; end tick 11999 and undecided unchanged (the play signature moved to 084f37e7d327a8ec: a Water game). Old value 8a2a090042ee06e9.
            Assert.That(output, Does.Contain("\"result\":\"undecided\",\"end_tick\":11999,\"state_hash\":\"5cacb586ead38599\""));
        }

        /// <summary>AI-2: both Earth matchups end decided in time with fewer than 1 rejected command per 10 issued.</summary>
        [Test]
        public void Ai2_EarthGamesEndDecidedWithFewRejections([Values("earth_vs_skai", "earth_vs_water")] string matchup)
        {
            string record = Play(matchup, LimitSeconds, out string trace);
            Assert.That(record, Does.Contain("\"slot0\":\"earth\""));
            Assert.That(Regex.IsMatch(record, "\"result\":\"(slot0|slot1)\""), Is.True, record);
            // Commands issued and rejected over the whole game. Unit: commands. Range: 0 upward.
            int issued = Sum(trace, "cmds");
            int rejected = Sum(trace, "rejected");
            Assert.That(issued, Is.GreaterThan(0));
            Assert.That(rejected * 10, Is.LessThan(issued), "rejected " + rejected + " of " + issued);
            Assert.That(trace, Does.Contain("earth.forge_ring"));
        }

        /// <summary>AI-3: with a played earth_vs_water game the median-length limit is PASS or FAIL, not DEFERRED.</summary>
        [Test]
        public void Ai3_MedianCapIsNotDeferred()
        {
            DataSet data = TestData.LoadAll();
            GameRecord game = GameRunner.Play(data, "prototype_1v1", "earth_vs_water", 0, ulong.Parse(Seed), "aggressive_s5", "aggressive_s5", 2400);
            ReportInput input = new ReportInput { Data = data, BaseSeed = 1, GamesPerCell = 1, AiProfile = "aggressive_s5", MaxGameSeconds = 2400, Games = new List<GameRecord> { game } };
            Assert.That(ReportWriter.EvaluateMedianCap(input).Result, Is.AnyOf("PASS", "FAIL"));
        }
    }
}
