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

        /// <summary>
        /// Part B of raid_exposure_2, same game same hash: the full seed-1234 Skai worker-raid game of aggressive_s5 ends in the hash the build before the refusal-reason observation produced
        /// (b400666c894e6aa2, from the harness at commit 9cf347d; game seed 2316436243785421356, game 0 of base seed 1234), traced or not: writing the reasons changes no command.
        /// </summary>
        [Test]
        public void RefusalObservation_ChangesNoCommand()
        {
            string folder = TestData.FindDataDirectory();
            ResponseTest test = AiEvalSettings.Load(folder).ResponseTests.First(t => t.Script == Script);
            // Hash of the same game as the build without the observation ended in. Unit: 64-bit state hash.
            // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026): the new fire.json key scorch_source_boil_depth_per_hit and its comment change the tuning digest of every game; hash only, end tick, winner and play signature unchanged (compared against a tree with only that key added). Old value 0xb400666c894e6aa2.
            // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
            const ulong before = 0x78f733802eb8019aUL;
            // Game seed of that run. Unit: seed. Range: 0 to 2^64 - 1.
            const ulong seed = 2316436243785421356UL;
            Assert.That(ResponseRunner.Run(Data, folder, test, "aggressive_s5", true, seed).FinalHash, Is.EqualTo(before));
            RaidTrace trace = new RaidTrace(folder, test);
            Assert.That(ResponseRunner.Run(Data, folder, test, "aggressive_s5", true, seed, trace).FinalHash, Is.EqualTo(before));
            Assert.That(trace.ToText(), Does.Contain("defence_refusal"));
        }

        /// <summary>The trace of the short raid holds one defence_refusal line per own drop-off per think from the first think on, each with a known reason code and a position, and the reasons include the value cap or a raid-log reason.</summary>
        [Test]
        public void ShortRaid_WritesDefenceRefusalLines()
        {
            string folder = ShortRaid(out ResponseTest test);
            List<JsonValue> lines = Records(Traced(folder, test, out ResponseResult _)).Where(r => r.RequireString("type") == "defence_refusal").ToList();
            Assert.That(lines.Count, Is.GreaterThan(100));
            Assert.That(lines[0].RequireString("step3"), Is.Not.Null);
            // Codes rule SD and TryBuild may write.
            string[] known = { "no_raid_logged", "no_raid_in_window", "defences_at_cap", "value_cap", "defence_cap_zero", "defence_under_construction", "no_defence_fits", "no_defence_site", "queue_blocked", "tech_missing",
                "not_reached_after_value_cap", "not_reached_after_build_order", "value_cap_skipped", "builder_exposed", "no_safe_pair", "ordered_cap_exempt", "ordered_cap_exempt_alt_site", "ordered_cap_exempt_alt_builder", "ordered_cap_exempt_alt_site_builder", "retry_wait", "no_supply", "budget_share_cap", "money_short", "no_builder", "no_site", "site_unexplored_builder_sent", "ordered", "command_refused" };
            foreach (JsonValue line in lines)
            {
                Assert.That(known, Does.Contain(line.RequireString("reason")));
                Assert.That(line.RequireInt("tick", 0, 100000), Is.GreaterThanOrEqualTo(0));
            }
            Assert.That(lines.Select(l => l.RequireString("reason")).Distinct().Count(), Is.GreaterThan(1), "the reason changes once the raid starts");
        }

        /// <summary>depot_defence observation: the trace holds one "army" line per 10 game seconds with a non-negative army supply, and the file stays one JSON object per line.</summary>
        [Test]
        public void ShortRaid_WritesArmyLines()
        {
            string folder = ShortRaid(out ResponseTest test);
            List<JsonValue> lines = Records(Traced(folder, test, out ResponseResult _)).Where(r => r.RequireString("type") == "army").ToList();
            Assert.That(lines.Count, Is.GreaterThan(2));
            foreach (JsonValue line in lines)
            {
                Assert.That(line.RequireInt("army_supply", 0, 100000), Is.GreaterThanOrEqualTo(0));
            }
            Assert.That(lines.Select(l => l.RequireInt("tick", 0, 100000)).Distinct().Count(), Is.EqualTo(lines.Count), "one line per bucket");
        }
    }
}
