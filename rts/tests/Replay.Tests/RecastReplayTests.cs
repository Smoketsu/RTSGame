// rts/tests/Replay.Tests/RecastReplayTests.cs
// Acceptance test R-7 (replay part) of rts/docs/specs/earth_faction.md (package E3): a scripted match with one recast_unit command is recorded with the harness (--record)
// and re-simulated with ReplayCheck, which must print REPLAY OK with the final hash the harness printed; the replay holds the recast command. Part of Rts.Replay.Tests.
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Rts.Replay;
using Rts.Sim.Commands;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Earth;
using HarnessProgram = Rts.Tools.BalanceHarness.Program;
using CheckProgram = Rts.Tools.ReplayCheck.Program;

namespace Rts.Replay.Tests
{
    /// <summary>A recast match records and replays.</summary>
    public sealed class RecastReplayTests
    {
        /// <summary>Script text: Skai against Earth on greybox_1v1; a Shaping Structure (entity 1) and a Sentinel (entity 2) of Earth at tick 0; the Earth player recasts the Sentinel into a Bruiser on tick 5; 450 ticks.</summary>
        private const string ScriptText = "{ \"$schema_version\": 1, \"$doc\": \"Recast replay test.\", \"seed\": 99, \"ticks\": 450, \"map\": \"greybox_1v1\","
            + " \"players\": [ { \"id\": 0, \"team\": 0, \"faction\": \"skai\", \"name\": \"Skai\" }, { \"id\": 1, \"team\": 1, \"faction\": \"earth\", \"name\": \"Earth\" } ],"
            + " \"commands\": ["
            + " { \"tick\": 0, \"issuer\": 255, \"sequence\": 0, \"type\": \"spawn_unit\", \"definition\": \"earth.shaping_structure\", \"owner\": 1, \"x\": \"30.5\", \"y\": \"30.5\" },"
            + " { \"tick\": 0, \"issuer\": 255, \"sequence\": 1, \"type\": \"spawn_unit\", \"definition\": \"earth.sentinel\", \"owner\": 1, \"x\": \"32.5\", \"y\": \"30.5\" },"
            + " { \"tick\": 5, \"issuer\": 1, \"sequence\": 0, \"type\": \"recast_unit\", \"unit\": 2, \"station\": 1, \"into\": \"earth.bruiser\" } ] }";

        /// <summary>Record, re-simulate: REPLAY OK with the harness's final hash, and the recast command is in the replay.</summary>
        [Test]
        public void ARecastMatchReplaysOk()
        {
            string folder = ReplayTestSupport.NewTempDirectory();
            try
            {
                string dataDir = ReplayTestSupport.FindDataDirectory();
                string script = Path.Combine(folder, "recast.json");
                string replayPath = Path.Combine(folder, "recast.rtsreplay");
                File.WriteAllText(script, ScriptText);
                StringWriter output = new StringWriter();
                StringWriter error = new StringWriter();
                Assert.That(HarnessProgram.Run(new[] { "--data", dataDir, "--script", script, "--record", replayPath }, output, error), Is.EqualTo(0), error.ToString());
                // Final hash the harness printed: the 16 hex digits after STATE_HASH=.
                string text = output.ToString();
                int at = text.IndexOf("STATE_HASH=", StringComparison.Ordinal);
                Assert.That(at, Is.GreaterThanOrEqualTo(0), text);
                string hash = text.Substring(at + "STATE_HASH=".Length, 16);
                ReplayData replay = ReplayReader.Read(File.ReadAllBytes(replayPath), BuiltInMechanics.CreateCodecRegistry());
                Assert.That(replay.Commands.OfType<RecastUnitCommand>().Count(), Is.EqualTo(1), "the replay holds the recast command");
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
