// rts/tests/Sim.Tests/Harness/FightKiteTests.cs
// Tests of the opt-in fight-tool kite control (rts/docs/reports/fight_kite/README.md): off by default (no kite key gives the same record as an empty kite_units), a melee unit against a
// faster longer-ranged kiter loses more with kiting on, an equal-speed ranged pair is unchanged, and two runs give one record. Part of Rts.Sim.Tests.
using System;
using System.IO;
using NUnit.Framework;
using Rts.Tools.BalanceHarness;

namespace Rts.Sim.Tests.Harness
{
    /// <summary>Kite control tests.</summary>
    [TestFixture]
    public class FightKiteTests
    {
        /// <summary>Kite keys for the Windrunner with the AI profile's values (aggressive_s5.json), as JSON members appended before the closing brace of the settings object.</summary>
        private const string KiteKeys = ",\n  \"kite_units\": [\"skai.windrunner\"],\n  \"kite_interval_seconds\": 0.5,\n  \"kite_trigger_tiles\": 3,\n  \"kite_step_tiles\": 3,\n"
            + "  \"kite_min_range_gap_tiles\": 2,\n  \"kite_speed_ratio_min\": 0.8\n}";

        /// <summary>Melee Bruiser (range 1, speed 2.2) as seat 0 against the Windrunner (range 4, speed 3.5): the kite rule fires. Unit: fight ID.</summary>
        private const string Melee = "flat/1500/earth.bruiser/skai.windrunner";

        /// <summary>Reef Runner (range 4, speed 4.1) against the Windrunner: no range gap, so the rule never fires. Unit: fight ID.</summary>
        private const string Equal = "flat/1500/water.reef_runner/skai.windrunner";

        /// <summary>Deletes the temporary data folders.</summary>
        [OneTimeTearDown]
        public void TearDown()
        {
            HarnessTestSupport.Cleanup();
        }

        /// <summary>Appends <paramref name="tail"/> (members then the closing brace) in place of the closing brace of the settings file of <paramref name="folder"/>.</summary>
        private static void Append(string folder, string tail)
        {
            // Settings file path and its text without the final brace. Unit: file path; JSON text.
            string path = Path.Combine(folder, FightTestSupport.SettingsPath);
            string text = File.ReadAllText(path).TrimEnd();
            Assert.That(text.EndsWith("}", StringComparison.Ordinal), Is.True);
            File.WriteAllText(path, text.Substring(0, text.Length - 1).TrimEnd() + tail);
        }

        /// <summary>A quick data folder with the four fight units, kiting on (<paramref name="kite"/> true) or no kite key at all.</summary>
        private static string Folder(bool kite)
        {
            string folder = FightTestSupport.Quick("units", "[\"earth.bruiser\", \"skai.windrunner\", \"water.grasper\", \"water.reef_runner\"]");
            if (kite)
            {
                Append(folder, KiteKeys);
            }
            return folder;
        }

        /// <summary>Off by default: a settings file with an empty kite_units plays the same record as one without the key.</summary>
        [Test]
        public void OffByDefault_EmptyListEqualsNoKey()
        {
            string plain = Folder(false);
            string empty = Folder(false);
            Append(empty, ",\n  \"kite_units\": []\n}");
            Assert.That(FightTestSupport.Play(empty, Melee).Record.ToJsonLine(), Is.EqualTo(FightTestSupport.Play(plain, Melee).Record.ToJsonLine()));
        }

        /// <summary>Kiting on gives the melee side a clearly worse margin and the kiter's seat extra orders.</summary>
        [Test]
        public void KiteOn_HelpsTheFasterRangedUnitAgainstMelee()
        {
            FightRun off = FightTestSupport.Play(Folder(false), Melee);
            FightRun on = FightTestSupport.Play(Folder(true), Melee);
            // Seat 0 (melee) margin: value left of seat 0 minus value left of seat 1. Unit: fraction of army value. Range: -1 to 1.
            double marginOff = off.Record.Left0 - off.Record.Left1;
            double marginOn = on.Record.Left0 - on.Record.Left1;
            Assert.That(marginOn, Is.LessThan(marginOff - 0.1), "off " + marginOff + " on " + marginOn);
            Assert.That(on.Commands[1], Is.GreaterThan(off.Commands[1]));
        }

        /// <summary>A ranged pair with no range gap and no speed edge is played the same with kiting on.</summary>
        [Test]
        public void KiteOn_DoesNotChangeAnEqualPair()
        {
            FightRun off = FightTestSupport.Play(Folder(false), Equal);
            FightRun on = FightTestSupport.Play(Folder(true), Equal);
            Assert.That(on.Record.ToJsonLine(), Is.EqualTo(off.Record.ToJsonLine()));
        }

        /// <summary>Two runs of the same kite fight give the same record, state hash included.</summary>
        [Test]
        public void KiteOn_IsDeterministic()
        {
            string folder = Folder(true);
            Assert.That(FightTestSupport.Play(folder, Melee).Record.ToJsonLine(), Is.EqualTo(FightTestSupport.Play(folder, Melee).Record.ToJsonLine()));
        }
    }
}
