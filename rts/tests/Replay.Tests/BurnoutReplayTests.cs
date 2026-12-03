// rts/tests/Replay.Tests/BurnoutReplayTests.cs
// Acceptance test B-11 (replay part) of rts/docs/specs/fire_faction.md (package F3): the shipped fire_smoke.json (which holds one burnout command) is recorded with the harness (--record)
// and re-simulated with ReplayCheck, which must print REPLAY OK with the final hash the harness printed; the replay holds the burnout command. Part of Rts.Replay.Tests.
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Rts.Replay;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Fire;
using HarnessProgram = Rts.Tools.BalanceHarness.Program;
using CheckProgram = Rts.Tools.ReplayCheck.Program;

namespace Rts.Replay.Tests
{
    /// <summary>A Fire match with a Burnout cast records and replays.</summary>
    public sealed class BurnoutReplayTests
    {
        /// <summary>Record fire_smoke, re-simulate: REPLAY OK with the harness's final hash, and the burnout command is in the replay.</summary>
        [Test]
        public void AFireSmokeMatchWithBurnoutReplaysOk()
        {
            string folder = ReplayTestSupport.NewTempDirectory();
            try
            {
                string dataDir = ReplayTestSupport.FindDataDirectory();
                string script = Path.Combine(dataDir, "scripts", "fire_smoke.json");
                string replayPath = Path.Combine(folder, "fire_smoke.rtsreplay");
                StringWriter output = new StringWriter();
                StringWriter error = new StringWriter();
                Assert.That(HarnessProgram.Run(new[] { "--data", dataDir, "--script", script, "--record", replayPath }, output, error), Is.EqualTo(0), error.ToString());
                // Final hash the harness printed: the 16 hex digits after STATE_HASH=.
                string text = output.ToString();
                int at = text.IndexOf("STATE_HASH=", StringComparison.Ordinal);
                Assert.That(at, Is.GreaterThanOrEqualTo(0), text);
                string hash = text.Substring(at + "STATE_HASH=".Length, 16);
                ReplayData replay = ReplayReader.Read(File.ReadAllBytes(replayPath), BuiltInMechanics.CreateCodecRegistry());
                Assert.That(replay.Commands.OfType<BurnoutCommand>().Count(), Is.EqualTo(1), "the replay holds the burnout command");
                StringWriter checkOut = new StringWriter();
                StringWriter checkErr = new StringWriter();
                Assert.That(CheckProgram.Run(new[] { "--data", dataDir, "--replay", replayPath }, checkOut, checkErr), Is.EqualTo(0), checkErr + checkOut.ToString());
                Assert.That(checkOut.ToString().Trim(), Is.EqualTo("REPLAY OK final=" + hash));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}
