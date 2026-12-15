// rts/tests/Sim.Tests/Harness/RaidObservationTests.cs
// Tests of the opt-in raid observation of the harness response mode (--raid-observe, rts/tools/BalanceHarness/RaidObservation.cs and RaidObserverAdapter.cs): five fixtures on synthetic
// frames (an unfinished tower, a completed tower with no possible shot, a lost depot, two simultaneous raids, a feint followed by a switch) plus ambiguity and unavailable-value cases;
// real short games that end in the same hash, report line and legacy record members with the observation on as off (and in the pinned hash of the full seed-1234 Skai raid); and the
// settings (diagnostic scenarios never join the counted suite). Part of Rts.Sim.Tests.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Rts.Sim.Data;
using Rts.Sim.Tests.Data;
using Rts.Tools.BalanceHarness;

namespace Rts.Sim.Tests.Harness
{
    /// <summary>Raid observation tests.</summary>
    [TestFixture]
    public class RaidObservationTests
    {
        /// <summary>The shipped data set.</summary>
        private static readonly DataSet Data = TestData.LoadAll();

        /// <summary>Tick rate of the synthetic frames. Unit: ticks per second. Range: 20.</summary>
        private const int Tps = 20;

        /// <summary>Wave start of the synthetic observer. Unit: ticks. Range: 200 (10 s).</summary>
        private const int Wave = 200;

        /// <summary>Removes the temporary folders.</summary>
        [OneTimeTearDown]
        public void Cleanup()
        {
            HarnessTestSupport.Cleanup();
        }

        /// <summary>An observer with one wave at tick 200, a 60 s window, radius 10 tiles, the legacy deadline at 330 s and 60 s income windows.</summary>
        private static RaidObserver NewObserver()
        {
            return new RaidObserver(new[] { Wave }, 60 * Tps, 10, 330 * Tps, 60 * Tps, Tps);
        }

        /// <summary>A frame at <paramref name="tick"/> holding the depots (ID to position) given.</summary>
        private static RaidFrame Frame(int tick, params (int Id, double X, double Y)[] depots)
        {
            RaidFrame frame = new RaidFrame { Tick = tick };
            foreach ((int id, double x, double y) in depots)
            {
                frame.DropOffs.Add(new RaidDropOffView { Id = id, X = x, Y = y });
            }
            return frame;
        }

        /// <summary>Adds a gathering worker (field 0 unless given) at a position.</summary>
        private static RaidFrame Worker(RaidFrame frame, int id, double x, double y, int field = 0)
        {
            frame.Workers.Add(new RaidWorkerView { Id = id, X = x, Y = y, Radius = 0.35, Field = field });
            return frame;
        }

        /// <summary>Adds an armed visible raider (ground layer, 4 tiles of reach) at a position.</summary>
        private static RaidFrame Raider(RaidFrame frame, int id, double x, double y, int layer = 0)
        {
            frame.Enemies.Add(new RaidEnemyView { Id = id, X = x, Y = y, Radius = 0.4, Range = 4, Layer = layer, Armed = true, Visible = true });
            return frame;
        }

        /// <summary>Plays frames into an observer and returns the parsed JSON.</summary>
        private static JsonValue Run(RaidObserver observer, IEnumerable<RaidFrame> frames)
        {
            foreach (RaidFrame frame in frames)
            {
                observer.Observe(frame);
            }
            return JsonReader.Parse(observer.ToJson(), "observation");
        }

        /// <summary>The raid records of an observation.</summary>
        private static IReadOnlyList<JsonValue> Raids(JsonValue observation)
        {
            return observation.RequireArray("raids");
        }

        /// <summary>True when the member of the record holds an observed time, false when it holds {"unavailable": ...}.</summary>
        private static bool Observed(JsonValue record, string member, out string reason)
        {
            JsonValue value = record.Require(member);
            reason = value.TryGetMember("unavailable", out JsonValue? why) ? why.AsString() : string.Empty;
            return reason.Length == 0;
        }

        /// <summary>
        /// Frames of a first raid at depot 100 (10, 10): four workers gathering beside it from tick 190, a raider that walks into reach at tick 210 (and stays), and the tower the caller supplies.
        /// Frames run from tick 190 to <paramref name="last"/> in steps of 10; <paramref name="towerAt"/> decides the tower's state at each tick.
        /// </summary>
        private static List<RaidFrame> RaidAtDepot(int last, System.Func<int, RaidDefenceView?> towerAt, int layer = 0)
        {
            List<RaidFrame> frames = new List<RaidFrame>();
            for (int tick = 190; tick <= last; tick += 10)
            {
                RaidFrame frame = Frame(tick, (100, 10, 10));
                for (int w = 2; w <= 5; w++)
                {
                    Worker(frame, w, 9 + 0.2 * w, 10);
                }
                // The raider is 8 tiles away until tick 200, then inside reach of the workers.
                Raider(frame, 50, tick < 210 ? 18 : 12.5, 10, layer);
                RaidDefenceView? tower = towerAt(tick);
                if (tower != null)
                {
                    frame.Defences.Add(tower);
                }
                frames.Add(frame);
            }
            return frames;
        }

        /// <summary>A tower view at (12, 12), complete or not, targeting the given layers.</summary>
        private static RaidDefenceView Tower(bool complete, int layers)
        {
            return new RaidDefenceView { Id = 200, X = 12, Y = 12, Radius = 0.5, Range = 6, Complete = complete, Armed = true, TargetLayers = layers };
        }

        /// <summary>Fixture 1: an unfinished tower passes the legacy proximity part but fails completed coverage, and its completion and shot are unavailable, not zero.</summary>
        [Test]
        public void UnfinishedTower_PassesLegacyProximity_FailsCompletedCoverage()
        {
            RaidObserver observer = NewObserver();
            // The foundation stands from tick 250 and never completes.
            JsonValue result = Run(observer, RaidAtDepot(7000, tick => tick >= 250 ? Tower(false, 1) : null));
            JsonValue raid = Raids(result).Single();
            Assert.That(raid.RequireString("depot"), Is.EqualTo("100"));
            Assert.That(raid.RequireString("depot_status"), Is.EqualTo("resolved"));
            Assert.That(Observed(raid, "first_foundation", out _), Is.True);
            Assert.That(Observed(raid, "first_completion", out string completion), Is.False);
            Assert.That(completion, Is.EqualTo("never_completed"));
            Assert.That(Observed(raid, "first_eligible_target", out string eligible), Is.False);
            Assert.That(eligible, Is.EqualTo("no_completed_defence"));
            Assert.That(Observed(raid, "first_defensive_shot", out _), Is.False);
            Assert.That(raid.Require("coverage").RequireInt("completed_in_radius_at_deadline", 0, 100), Is.EqualTo(0));
            Assert.That(result.Require("completed_coverage").RequireBool("passed"), Is.False);
            Assert.That(result.Require("completed_coverage").RequireString("reason"), Is.EqualTo("not_covered"));
            // The legacy check on the same facts: a defence in any state within 10 tiles of the drop-off nearest the spawn point at 330 s passes.
            ResponseSeries series = new ResponseSeries { WaveSpawnPoint = new TilePoint(23, 23) };
            series.Samples.Add(new ResponseSample(330 * Tps, 0, new[] { new TilePoint(12, 12) }, new[] { new TilePoint(10, 10) }));
            ResponseTest test = new ResponseTest("response_worker_raid_skai.json", "raid", new Dictionary<string, double>
            {
                ["window_seconds"] = 60, ["max_workers_lost"] = 3, ["defence_by_seconds"] = 330, ["defence_radius_tiles"] = 10,
            }, new[] { 120 });
            Assert.That(ResponseChecks.Raid(test, series)[0].Passed, Is.True, "the legacy proximity part accepts the unfinished foundation");
        }

        /// <summary>Fixture 2: a completed tower that cannot target the raiders' layer (ground-only tower, air raiders) counts as completed but not engaging, never gets an eligible target or a shot, and fails; a tower that can engage and fires passes.</summary>
        [Test]
        public void CompletedTower_WithNoPossibleShot_FailsCoverage_WithNamedUnavailableTimes()
        {
            // Ground-only tower (layer bit 0), air raider (layer 2): complete from tick 300.
            JsonValue blocked = Run(NewObserver(), RaidAtDepot(7000, tick => tick >= 300 ? Tower(true, 1) : null, 2));
            JsonValue raid = Raids(blocked).Single();
            Assert.That(raid.Require("coverage").RequireInt("completed_in_radius_at_deadline", 0, 100), Is.EqualTo(1));
            Assert.That(raid.Require("coverage").RequireInt("completed_engaging_at_deadline", 0, 100), Is.EqualTo(0));
            Assert.That(Observed(raid, "first_completion", out _), Is.True);
            Assert.That(Observed(raid, "first_eligible_target", out string eligible), Is.False);
            Assert.That(eligible, Is.EqualTo("no_target_arose"));
            Assert.That(Observed(raid, "first_defensive_shot", out string shot), Is.False);
            Assert.That(shot, Is.EqualTo("no_shot_fired"));
            Assert.That(blocked.Require("completed_coverage").RequireBool("passed"), Is.False);
            // Control: the same tower can hit ground raiders, one is in reach at tick 300 and the tower fires at tick 310.
            List<RaidFrame> frames = RaidAtDepot(7000, tick => tick >= 300 ? Tower(true, 1) : null, 0);
            frames.First(f => f.Tick == 310).Shots.Add(new RaidPair(200, 50));
            JsonValue armed = Run(NewObserver(), frames);
            JsonValue good = Raids(armed).Single();
            Assert.That(Observed(good, "first_eligible_target", out _), Is.True);
            Assert.That(Observed(good, "first_defensive_shot", out _), Is.True);
            Assert.That(good.Require("first_defensive_shot").RequireInt("tick", 0, 100000), Is.EqualTo(310));
            Assert.That(armed.Require("completed_coverage").RequireBool("passed"), Is.True);
        }

        /// <summary>Fixture 3: the depot dies, a replacement depot appears on the same spot and a tower completes after the loss; the record keeps the original ID and neither the replacement nor the late tower is credited.</summary>
        [Test]
        public void LostDepot_KeepsItsId_AndNeverCreditsAReplacement()
        {
            List<RaidFrame> frames = RaidAtDepot(7000, tick => tick >= 250 ? Tower(tick >= 500, 1) : null);
            foreach (RaidFrame frame in frames)
            {
                if (frame.Tick == 400)
                {
                    frame.Gone.Add(100);
                }
                if (frame.Tick >= 400)
                {
                    frame.DropOffs.Clear();
                    if (frame.Tick >= 450)
                    {
                        frame.DropOffs.Add(new RaidDropOffView { Id = 101, X = 10, Y = 10 });
                    }
                }
            }
            // A deposit at the replacement after the loss must not count as the original depot resuming.
            frames.First(f => f.Tick == 600).Deposits.Add(new RaidDeposit(600, 2, 101, 10));
            JsonValue result = Run(NewObserver(), frames);
            JsonValue raid = Raids(result).Single();
            Assert.That(raid.RequireString("depot"), Is.EqualTo("100"));
            Assert.That(raid.Require("depot_id").AsInt(0, 1000), Is.EqualTo(100));
            Assert.That(Observed(raid, "depot_lost", out _), Is.True);
            Assert.That(raid.Require("depot_lost").RequireInt("tick", 0, 100000), Is.EqualTo(400));
            Assert.That(Observed(raid, "first_completion", out string completion), Is.False, "the tower completed after the depot died");
            Assert.That(completion, Is.EqualTo("never_completed"));
            Assert.That(Observed(raid, "first_resumed_deposit", out string resumed), Is.False);
            Assert.That(resumed, Is.EqualTo("depot_lost"));
            Assert.That(result.Require("completed_coverage").RequireBool("passed"), Is.False);
            Assert.That(Raids(result).Count, Is.EqualTo(1), "no record for the replacement");
        }

        /// <summary>Fixture 4: two raids in the same wave at different depots give two records, each keyed by its own depot ID with its own workers.</summary>
        [Test]
        public void SimultaneousRaids_GiveOneRecordPerDepot()
        {
            List<RaidFrame> frames = new List<RaidFrame>();
            for (int tick = 190; tick <= 260; tick += 10)
            {
                RaidFrame frame = Frame(tick, (100, 10, 10), (101, 60, 60));
                Worker(frame, 2, 9, 10);
                Worker(frame, 3, 9.5, 10);
                Worker(frame, 6, 59, 60);
                Worker(frame, 7, 59.5, 60);
                Raider(frame, 50, tick < 210 ? 18 : 12.5, 10);
                Raider(frame, 51, tick < 210 ? 68 : 62.5, 60);
                frames.Add(frame);
            }
            JsonValue result = Run(NewObserver(), frames);
            IReadOnlyList<JsonValue> raids = Raids(result);
            Assert.That(raids.Count, Is.EqualTo(2));
            Assert.That(raids.Select(r => r.RequireString("depot")).ToArray(), Is.EqualTo(new[] { "100", "101" }));
            Assert.That(raids.All(r => r.Require("first_exposure").RequireInt("tick", 0, 100000) == 210), Is.True);
            Assert.That(raids.All(r => r.Require("workers").RequireInt("exposed", 0, 100) == 2), Is.True);
            Assert.That(raids.All(r => r.RequireInt("wave", 0, 10) == 0), Is.True);
        }

        /// <summary>Fixture 5: a feint at depot 100 (raiders reach the workers, leave, nobody is hurt) followed by a switch to depot 101: two records in one wave, the first with no kills and the second with the death, each keyed by its original depot; the coverage verdict follows the first-threatened depot.</summary>
        [Test]
        public void FeintThenSwitch_KeepsBothDepotsApartAndJudgesTheFirst()
        {
            List<RaidFrame> frames = new List<RaidFrame>();
            for (int tick = 190; tick <= 400; tick += 10)
            {
                RaidFrame frame = Frame(tick, (100, 10, 10), (101, 60, 60));
                Worker(frame, 2, 9, 10);
                if (tick != 330)
                {
                    Worker(frame, 6, 59, 60);
                }
                // The raider is at depot 100 from tick 210 to 250 (feint), travels, and is at depot 101 from tick 300.
                double x = tick < 210 ? 18 : tick <= 250 ? 12.5 : tick < 300 ? 40 : 62.5;
                double y = tick < 300 && tick >= 250 ? 40 : tick < 300 ? 10 : 60;
                Raider(frame, 50, x, y);
                if (tick == 330)
                {
                    frame.Gone.Add(6);
                }
                frames.Add(frame);
            }
            JsonValue result = Run(NewObserver(), frames);
            IReadOnlyList<JsonValue> raids = Raids(result);
            Assert.That(raids.Select(r => r.RequireString("depot")).ToArray(), Is.EqualTo(new[] { "100", "101" }));
            Assert.That(raids[0].Require("workers").RequireInt("killed", 0, 100), Is.EqualTo(0));
            Assert.That(raids[1].Require("workers").RequireInt("killed", 0, 100), Is.EqualTo(1));
            Assert.That(raids[1].Require("workers").RequireArray("killed_ticks").Select(t => t.AsInt(0, 100000)).ToArray(), Is.EqualTo(new[] { 330 }));
            Assert.That(raids[0].Require("first_exposure").RequireInt("tick", 0, 100000), Is.LessThan(raids[1].Require("first_exposure").RequireInt("tick", 0, 100000)));
            Assert.That(result.Require("completed_coverage").RequireString("reason"), Is.EqualTo("not_covered"), "the verdict follows depot 100, the first one threatened, which has no tower");
            Assert.That(Observed(raids[0], "first_evacuation_order", out string none), Is.False);
            Assert.That(none, Is.EqualTo("none_ordered"));
        }

        /// <summary>A worker equally near two depots gives the explicit "ambiguous" key, a worker without a field gives "no_assignment"; neither has a depot ID or coverage, and the verdict is unavailable.</summary>
        [Test]
        public void UnresolvableDepot_IsWrittenExplicitly()
        {
            RaidObserver ambiguous = NewObserver();
            RaidFrame tie = Frame(210, (100, 10, 10), (101, 20, 10));
            Worker(tie, 2, 15, 10);
            Raider(tie, 50, 17, 10);
            JsonValue first = Run(ambiguous, new[] { tie });
            Assert.That(Raids(first).Single().RequireString("depot"), Is.EqualTo(RaidObserver.Ambiguous));
            Assert.That(Raids(first).Single().Require("depot_id").Kind, Is.EqualTo(JsonKind.Null));
            Assert.That(first.Require("completed_coverage").Require("passed").Kind, Is.EqualTo(JsonKind.Null));
            Assert.That(first.Require("completed_coverage").RequireString("reason"), Is.EqualTo("depot_unresolved"));
            RaidFrame loose = Frame(210, (100, 10, 10));
            Worker(loose, 2, 9, 10, -1);
            Raider(loose, 50, 12, 10);
            JsonValue second = Run(NewObserver(), new[] { loose });
            Assert.That(Raids(second).Single().RequireString("depot"), Is.EqualTo(RaidObserver.NoAssignment));
        }

        /// <summary>Records whose depot cannot be resolved (builders and idle workers have no field) are skipped by the coverage verdict and counted; the verdict then judges the earliest resolved depot.</summary>
        [Test]
        public void UnresolvedRecords_AreSkippedByTheVerdict_AndCounted()
        {
            List<RaidFrame> frames = RaidAtDepot(7000, tick => Tower(true, 1));
            // A builder with no field (lowest ID, so filed first) is exposed at tick 200: record "no_assignment"; the gatherers are in reach of the same raider that tick (the order of filing is by worker ID, so the builder has ID 1).
            RaidFrame first = frames.First(f => f.Tick == 200);
            Worker(first, 1, 9, 10, -1);
            first.Enemies.Add(new RaidEnemyView { Id = 51, X = 11, Y = 10, Radius = 0.4, Range = 4, Layer = 0, Armed = true, Visible = true });
            JsonValue result = Run(NewObserver(), frames);
            Assert.That(Raids(result).Select(r => r.RequireString("depot")).ToArray(), Is.EqualTo(new[] { RaidObserver.NoAssignment, "100" }));
            Assert.That(result.Require("completed_coverage").RequireInt("unresolved_records_skipped", 0, 100), Is.EqualTo(1));
            Assert.That(result.Require("completed_coverage").RequireString("reason"), Is.EqualTo("covered"));
        }

        /// <summary>A worker the AI already re-tasked (no field when the raiders reach it) is filed under the depot of its last gather assignment, and counted as such.</summary>
        [Test]
        public void RetaskedWorker_IsResolvedFromItsLastAssignment()
        {
            RaidFrame gathering = Frame(190, (100, 10, 10), (101, 60, 60));
            Worker(gathering, 2, 9, 10);
            // Ordered away to the other base (no field, on a move order) and reached by raiders there.
            RaidFrame fleeing = Frame(200, (100, 10, 10), (101, 60, 60));
            Worker(fleeing, 2, 58, 60, -1);
            Raider(fleeing, 50, 60, 60);
            JsonValue result = Run(NewObserver(), new[] { gathering, fleeing });
            JsonValue raid = Raids(result).Single();
            Assert.That(raid.RequireString("depot"), Is.EqualTo("100"), "assigned depot, not the one it now stands beside");
            Assert.That(raid.Require("workers").RequireInt("assignment_from_history", 0, 100), Is.EqualTo(1));
        }

        /// <summary>Evacuation orders (a move, or a gather order for another field) after the exposure are counted; an order before it is not.</summary>
        [Test]
        public void EvacuationOrders_AreCountedAfterExposureOnly()
        {
            RaidObserver observer = NewObserver();
            List<RaidFrame> frames = RaidAtDepot(260, tick => null);
            // Before the exposure (tick 210): ignored. After: a move and a gather for field 1 (the worker had field 0).
            observer.Observe(frames[0]);
            observer.OnCommand(new RaidCommandView { Tick = 191, Kind = RaidCommandKind.Move, Worker = 2 });
            observer.Observe(frames[1]);
            observer.Observe(frames[2]);
            observer.OnCommand(new RaidCommandView { Tick = 211, Kind = RaidCommandKind.Move, Worker = 2 });
            observer.OnCommand(new RaidCommandView { Tick = 211, Kind = RaidCommandKind.Gather, Worker = 3, Field = 1 });
            observer.OnCommand(new RaidCommandView { Tick = 211, Kind = RaidCommandKind.Gather, Worker = 4, Field = 0 });
            // Worker 2 (ordered away at 211) deposits at tick 240, worker 3 (a gather order for field 1) at tick 250.
            frames.First(f => f.Tick == 240).Deposits.Add(new RaidDeposit(240, 2, 100, 10));
            foreach (RaidFrame frame in frames.Skip(3))
            {
                observer.Observe(frame);
            }
            JsonValue raid = Raids(JsonReader.Parse(observer.ToJson(), "observation")).Single();
            Assert.That(raid.Require("workers").RequireInt("evacuated", 0, 100), Is.EqualTo(2));
            Assert.That(raid.Require("first_evacuation_order").RequireInt("tick", 0, 100000), Is.EqualTo(211));
            Assert.That(raid.Require("first_deposit_by_evacuated_worker").RequireInt("tick", 0, 100000), Is.EqualTo(240));
        }

        /// <summary>A temporary data folder whose Skai raid script ends after 140 s, so only the first wave (at 120 s) is played; the scenario has one wave with a 20 s window.</summary>
        private static string ShortRaid(out ResponseTest test)
        {
            string folder = HarnessTestSupport.CopyData(new[]
            {
                new DataEdit("scripts/ai_eval/response_worker_raid_skai.json", "\"ticks\": 6600", "\"ticks\": 2800"),
            });
            test = new ResponseTest("response_worker_raid_skai.json", "raid", new Dictionary<string, double>
            {
                ["window_seconds"] = 20, ["max_workers_lost"] = 3, ["defence_by_seconds"] = 140, ["defence_radius_tiles"] = 10,
            }, new[] { 120 });
            return folder;
        }

        /// <summary>Observation on: the final hash, the RESPONSE line, the parts and every legacy record member equal the run with it off; the new member is added after final_hash and holds a resolved depot.</summary>
        [Test]
        public void ObservationOn_ChangesNothingLegacy_AndAddsTheNewMember()
        {
            string folder = ShortRaid(out ResponseTest test);
            ResponseResult off = ResponseRunner.Run(Data, folder, test, "aggressive_s5", true, 77UL);
            ResponseResult on = ResponseRunner.Run(Data, folder, test, "aggressive_s5", true, 77UL, null, true);
            Assert.That(on.FinalHash, Is.EqualTo(off.FinalHash));
            Assert.That(on.Line(), Is.EqualTo(off.Line()));
            Assert.That(off.RaidObservation, Is.Null);
            Assert.That(on.RaidObservation, Is.Not.Null);
            string recordOff = ResponseSeeded.Record(off, 0, 77UL);
            string recordOn = ResponseSeeded.Record(on, 0, 77UL);
            Assert.That(recordOn, Does.StartWith(recordOff.Substring(0, recordOff.Length - 1) + ",\"raid_observation\":{"));
            JsonValue observation = JsonReader.Parse(on.RaidObservation!, "observation");
            Assert.That(Raids(observation).Count, Is.GreaterThan(0));
            Assert.That(Raids(observation)[0].RequireString("depot_status"), Is.EqualTo("resolved"));
            Assert.That(Raids(observation)[0].Require("workers").RequireInt("exposed", 0, 100), Is.GreaterThan(0));
            // Two observed runs give the same text.
            Assert.That(ResponseRunner.Run(Data, folder, test, "aggressive_s5", true, 77UL, null, true).RaidObservation, Is.EqualTo(on.RaidObservation));
        }

        /// <summary>The full seed-1234 Skai raid of aggressive_s5 still ends in the pinned hash b400666c894e6aa2 with the observation on (the same pin as RaidTraceTests.RefusalObservation_ChangesNoCommand).</summary>
        [Test]
        public void ObservationOn_KeepsThePinnedFullGameHash()
        {
            string folder = TestData.FindDataDirectory();
            ResponseTest test = AiEvalSettings.Load(folder).ResponseTests.First(t => t.Script == "response_worker_raid_skai.json");
            ResponseResult on = ResponseRunner.Run(Data, folder, test, "aggressive_s5", true, 2316436243785421356UL, null, true);
            // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026): the new fire.json key scorch_source_boil_depth_per_hit and its comment change the tuning digest of every game; hash only, end tick, winner and play signature unchanged (compared against a tree with only that key added). Old value 0xb400666c894e6aa2.
            // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
            Assert.That(on.FinalHash, Is.EqualTo(0x78f733802eb8019aUL));
            Assert.That(on.RaidObservation, Is.Not.Null);
        }

        /// <summary>--raid-observe needs --response.</summary>
        [Test]
        public void RaidObserveFlag_NeedsResponse()
        {
            int exit = HarnessTestSupport.Run(new[] { "--data", TestData.FindDataDirectory(), "--batch", "--raid-observe" }, out string _, out string error);
            Assert.That(exit, Is.EqualTo(1));
            Assert.That(error, Does.Contain("--raid-observe"));
        }

        /// <summary>The Earth and Fire raid scenarios are diagnostic only: the counted suite stays at ten scenarios and never includes them, --only reaches them, and a counted name is rejected in the diagnostic list.</summary>
        [Test]
        public void DiagnosticScenarios_AreNeverCounted()
        {
            string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "scripts", "ai_eval", "ai_eval.json"));
            AiEvalSettings settings = AiEvalSettings.Parse(text);
            Assert.That(settings.ResponseTests.Count, Is.EqualTo(10));
            Assert.That(settings.DiagnosticResponseTests.Select(t => t.Script).ToArray(), Is.EqualTo(new[] { "response_worker_raid_earth.json", "response_worker_raid_fire.json" }));
            Assert.That(settings.SelectedTests(string.Empty).Count, Is.EqualTo(10));
            Assert.That(settings.SelectedTests(string.Empty).Any(t => t.Script.Contains("earth") || t.Script.Contains("fire")), Is.False);
            Assert.That(settings.SelectedTests("response_worker_raid_earth.json").Single().Check, Is.EqualTo("raid"));
            Assert.That(settings.SelectedTests("response_worker_raid_skai.json").Single().Script, Is.EqualTo("response_worker_raid_skai.json"));
            Assert.That(settings.SelectedTests("nothing.json").Count, Is.EqualTo(0));
            string clash = text.Replace("\"script\": \"response_worker_raid_earth.json\"", "\"script\": \"response_worker_raid_skai.json\"");
            DataValidationException error = Expect.Throws<DataValidationException>(() => AiEvalSettings.Parse(clash));
            Assert.That(error.Message, Does.Contain("diagnostic_response_tests"));
        }

        /// <summary>The Earth and Fire scripts parse, name only units that exist for their faction, and differ from the Skai and Water ones only in slot 0's faction, HQ and worker definitions.</summary>
        [Test]
        public void EarthAndFireScripts_UseTheirOwnUnitsAndTheSameRaid()
        {
            string folder = Path.Combine(TestData.FindDataDirectory(), "scripts", "ai_eval");
            foreach ((string name, string faction, string source) in new[] { ("earth", "earth", "skai"), ("fire", "fire", "water") })
            {
                CommandScript script = CommandScript.Parse(File.ReadAllText(Path.Combine(folder, "response_worker_raid_" + name + ".json")), name, Rts.Sim.Factions.BuiltInMechanics.ScriptParsers);
                CommandScript reference = CommandScript.Parse(File.ReadAllText(Path.Combine(folder, "response_worker_raid_" + source + ".json")), source, Rts.Sim.Factions.BuiltInMechanics.ScriptParsers);
                Assert.That(script.Ticks, Is.EqualTo(reference.Ticks));
                Assert.That(script.MapId, Is.EqualTo(reference.MapId));
                Assert.That(script.Commands.Count, Is.EqualTo(reference.Commands.Count));
                Assert.That(Data.Content.Units.Values.Count(u => u.FactionId == faction && u.Hq != null), Is.EqualTo(1));
                foreach (Rts.Sim.Commands.Command command in script.Commands)
                {
                    if (command is Rts.Sim.Commands.SpawnUnitCommand spawn)
                    {
                        Assert.That(Data.Content.Units.ContainsKey(spawn.DefinitionId), Is.True, spawn.DefinitionId);
                        Assert.That(spawn.Owner.Value == 0 ? spawn.DefinitionId.StartsWith(faction + ".") : spawn.DefinitionId.StartsWith("skai."), Is.True, spawn.DefinitionId);
                    }
                }
            }
        }
    }
}
