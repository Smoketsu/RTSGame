// rts/tests/Sim.Tests/Harness/RaidTraceTests.cs
// Tests of the worker-raid trace of the harness response mode (--raid-trace, rts/tools/BalanceHarness/RaidTrace.cs): a traced run ends in the same hash and report line as an untraced
// one (so with the flag off nothing changes), a short scripted raid yields the first-visible, first-hit, death and recovery records in order, two runs give identical text, and the
// command line rejects the flag outside a single raid scenario. Part of Rts.Sim.Tests.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rts.Sim.Data;
using Rts.Sim.Tests.Data;
using Rts.Tools.BalanceHarness;

namespace Rts.Sim.Tests.Harness
{
    /// <summary>Raid trace tests.</summary>
    [TestFixture]
    public class RaidTraceTests
    {
        /// <summary>The shipped data set.</summary>
        private static readonly DataSet Data = TestData.LoadAll();

        /// <summary>Script file of the short raid inside the temporary data folder. Range: fixed.</summary>
        private const string Script = "response_worker_raid_skai.json";

        /// <summary>Removes the temporary folders.</summary>
        [OneTimeTearDown]
        public void Cleanup()
        {
            HarnessTestSupport.Cleanup();
        }

        /// <summary>A temporary data folder whose raid script ends after 140 s, so only the first wave (spawned at 120 s, as shipped) is played; the scenario entry has one wave at 120 s with a 20 s window.</summary>
        private static string ShortRaid(out ResponseTest test)
        {
            string folder = HarnessTestSupport.CopyData(new[]
            {
                new DataEdit("scripts/ai_eval/" + Script, "\"ticks\": 6600", "\"ticks\": 2800"),
            });
            Dictionary<string, double> numbers = new Dictionary<string, double>
            {
                ["window_seconds"] = 20, ["max_workers_lost"] = 3, ["defence_by_seconds"] = 140, ["defence_radius_tiles"] = 10,
            };
            test = new ResponseTest(Script, "raid", numbers, new[] { 120 });
            return folder;
        }

        /// <summary>Runs the short raid with a trace and returns the result and the trace text.</summary>
        private static string Traced(string folder, ResponseTest test, out ResponseResult result)
        {
            RaidTrace trace = new RaidTrace(folder, test);
            result = ResponseRunner.Run(Data, folder, test, "aggressive_s5", true, null, trace);
            return trace.ToText();
        }

        /// <summary>The parsed JSON lines of a trace.</summary>
        private static List<JsonValue> Records(string text)
        {
            return text.Split('\n', System.StringSplitOptions.RemoveEmptyEntries).Select(line => JsonReader.Parse(line, "trace")).ToList();
        }

        /// <summary>Flag off: the traced run's hash and report line equal the untraced run's (the trace only reads).</summary>
        [Test]
        public void Traced_RunEqualsUntracedRun()
        {
            string folder = ShortRaid(out ResponseTest test);
            Traced(folder, test, out ResponseResult traced);
            ResponseResult plain = ResponseRunner.Run(Data, folder, test, "aggressive_s5", true);
            Assert.That(traced.FinalHash, Is.EqualTo(plain.FinalHash));
            Assert.That(traced.Line(), Is.EqualTo(plain.Line()));
        }

        /// <summary>A short raid: raiders are seen near a drop-off, then a worker is hit, then a worker dies, with a position trace and the recovery fields present.</summary>
        [Test]
        public void ShortRaid_RecordsFirstVisibleFirstHitAndDeath()
        {
            string folder = ShortRaid(out ResponseTest test);
            List<JsonValue> records = Records(Traced(folder, test, out ResponseResult _));
            Assert.That(records[0].RequireString("type"), Is.EqualTo("header"));
            JsonValue wave = records.First(r => r.RequireString("type") == "wave");
            int visible = wave.Require("first_visible").RequireInt("tick", 0, 100000);
            int hit = wave.Require("first_hit_on_worker").RequireInt("tick", 0, 100000);
            Assert.That(visible, Is.GreaterThanOrEqualTo(2400), "raiders spawn at tick 2400");
            Assert.That(hit, Is.GreaterThanOrEqualTo(visible));
            Assert.That(wave.RequireInt("gathering_before", 0, 1000), Is.GreaterThan(0));
            int fell = wave.Require("gathering_fell_below_fraction").RequireInt("tick", 0, 100000);
            int back = wave.Require("gathering_back_at_fraction").RequireInt("tick", 0, 100000);
            Assert.That(back, Is.GreaterThan(fell), "gathering drops below 90% of the pre-wave count, then recovers, in this seeded scenario");
            List<JsonValue> deaths = records.Where(r => r.RequireString("type") == "worker_death").ToList();
            Assert.That(deaths.Count, Is.GreaterThan(0));
            Assert.That(deaths[0].RequireInt("tick", 0, 100000), Is.GreaterThanOrEqualTo(hit));
            Assert.That(deaths[0].RequireString("killer_type"), Is.EqualTo("skai.windrunner"));
            Assert.That(deaths[0].RequireArray("trace").Count, Is.GreaterThan(0));
        }

        /// <summary>Two runs of the same scenario give identical trace text.</summary>
        [Test]
        public void ShortRaid_TwoRunsGiveIdenticalText()
        {
            string folder = ShortRaid(out ResponseTest test);
            Assert.That(Traced(folder, test, out ResponseResult _), Is.EqualTo(Traced(folder, test, out ResponseResult _)));
        }

        /// <summary>The flag needs --response with --only; without them the harness exits 1 and names the flag.</summary>
        [Test]
        public void RaidTraceFlag_NeedsResponseAndOnly()
        {
            int exit = HarnessTestSupport.Run(new[] { "--data", TestData.FindDataDirectory(), "--response", "--profile", "aggressive_s5", "--raid-trace", "x.jsonl" }, out string _, out string error);
            Assert.That(exit, Is.EqualTo(1));
            Assert.That(error, Does.Contain("--raid-trace"));
        }
    }
}
