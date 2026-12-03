// rts/tests/Replay.Tests/RaiseGroundReplayTests.cs
// Acceptance test G-6 (replay part) of rts/docs/specs/earth_faction.md (package E5): a scripted match with one raise_ground command is recorded with the harness (--record)
// and re-simulated with ReplayCheck, which must print REPLAY OK with the final hash the harness printed; the replay holds the raise command. Part of Rts.Replay.Tests.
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
    /// <summary>A raise-ground match records and replays.</summary>
    public sealed class RaiseGroundReplayTests
    {
        /// <summary>Script text: Skai against Earth on greybox_1v1; an Earth Guardian (entity 1) at tick 0; the Earth player raises ground at (10.5, 30.5) on tick 5; 700 ticks, so the tiles are lowered again inside the run.</summary>
        private const string ScriptText = "{ \"$schema_version\": 1, \"$doc\": \"Raise ground replay test.\", \"seed\": 99, \"ticks\": 700, \"map\": \"greybox_1v1\","
            + " \"players\": [ { \"id\": 0, \"team\": 0, \"faction\": \"skai\", \"name\": \"Skai\" }, { \"id\": 1, \"team\": 1, \"faction\": \"earth\", \"name\": \"Earth\" } ],"
            + " \"commands\": ["
            + " { \"tick\": 0, \"issuer\": 255, \"sequence\": 0, \"type\": \"spawn_unit\", \"definition\": \"earth.guardian\", \"owner\": 1, \"x\": \"8.5\", \"y\": \"30.5\" },"
            + " { \"tick\": 5, \"issuer\": 1, \"sequence\": 0, \"type\": \"raise_ground\", \"unit\": 1, \"x\": \"10.5\", \"y\": \"30.5\" } ] }";

        /// <summary>Record, re-simulate: REPLAY OK with the harness's final hash, and the raise command is in the replay.</summary>
        [Test]
        public void ARaiseGroundMatchReplaysOk()
        {
            string folder = ReplayTestSupport.NewTempDirectory();
            try
            {
                string dataDir = ReplayTestSupport.FindDataDirectory();
                string script = Path.Combine(folder, "raise.json");
                string replayPath = Path.Combine(folder, "raise.rtsreplay");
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
                Assert.That(replay.Commands.OfType<RaiseGroundCommand>().Count(), Is.EqualTo(1), "the replay holds the raise command");
                // The harness prints no events, so acceptance is shown by effect: the same match without the raise command ends on a different hash.
                string plainScript = Path.Combine(folder, "plain.json");
                File.WriteAllText(plainScript, ScriptText.Substring(0, ScriptText.IndexOf(", { \"tick\": 5,", StringComparison.Ordinal)) + " ] }");
                StringWriter plainOut = new StringWriter();
                Assert.That(HarnessProgram.Run(new[] { "--data", dataDir, "--script", plainScript }, plainOut, new StringWriter()), Is.EqualTo(0));
                Assert.That(plainOut.ToString(), Does.Not.Contain("STATE_HASH=" + hash), "the raise changed the match");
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
