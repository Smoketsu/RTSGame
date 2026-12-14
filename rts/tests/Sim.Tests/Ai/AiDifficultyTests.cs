// rts/tests/Sim.Tests/Ai/AiDifficultyTests.cs
// Tests of step 1 of rts/docs/reports/skirmish_cpu/PLAN.md: the profile key skirmish_difficulty and AiDifficulty.ProfileFor,
// which the skirmish menu uses in place of "first profile by ID". Part of Rts.Sim.Tests.
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Rts.Ai;
using Rts.Sim.Data;
using Rts.Sim.Tests.Data;

namespace Rts.Sim.Tests.Ai
{
    /// <summary>Tests of the public difficulty to profile mapping.</summary>
    [TestFixture]
    public class AiDifficultyTests
    {
        /// <summary>The profile shipped as the Standard difficulty. Range: a shipped profile ID.</summary>
        private const string StandardProfile = "aggressive_s5_rxdd";

        /// <summary>The shipped data, loaded once.</summary>
        private static DataSet? _data;

        /// <summary>The shipped data set.</summary>
        private static DataSet Data => _data ??= TestData.LoadAll();

        /// <summary>Every shipped profile, parsed, ascending ID (the order the menu loads them in).</summary>
        private static List<AiProfile> Shipped()
        {
            // The parsed profiles. Unit: none (objects). Range: one per file under rts/data/ai.
            List<AiProfile> profiles = new List<AiProfile>();
            // One profile ID of the data set. Unit: text ID. Range: each key of Data.AiProfiles once, ordinal order.
            foreach (string id in Data.AiProfiles.Keys)
            {
                profiles.Add(AiProfile.FromDataSet(Data, id));
            }
            return profiles;
        }

        /// <summary>A copy of the Standard profile's text under another ID. Unit: none (object).</summary>
        /// <param name="id">The copy's profile ID. Range: lower-case letters, digits, underscores.</param>
        private static AiProfile CopyAs(string id)
        {
            // The shipped Standard profile text. Unit: text. Range: the file's contents.
            string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", StandardProfile + ".json"));
            return AiProfile.Parse(text.Replace("\"id\": \"" + StandardProfile + "\"", "\"id\": \"" + id + "\""), "ai/" + id + ".json", Data.Content);
        }

        /// <summary>Every faction gets the same Standard profile, although an earlier ID has a plan for it (the menu bug: Skai and Water got abl_s2_blind).</summary>
        [Test]
        public void Standard_IsTheSameProfileForEveryFaction()
        {
            // The shipped profiles, ascending ID.
            List<AiProfile> profiles = Shipped();
            // One faction ID with an HQ. Unit: text ID. Range: the four shipped factions.
            foreach (string faction in new[] { "earth", "fire", "skai", "water" })
            {
                Assert.That(AiDifficulty.ProfileFor(profiles, AiDifficulty.Standard, faction), Is.EqualTo(StandardProfile), faction);
            }
            // The first profile by ID with a Skai plan: the old menu choice. Unit: none (object). Range: a shipped profile.
            AiProfile first = profiles.Find(profile => profile.Factions.ContainsKey("skai"))!;
            Assert.That(string.CompareOrdinal(first.Id, StandardProfile), Is.LessThan(0), "an earlier profile must exist for this test to prove anything");
            Assert.That(first.SkirmishDifficulty, Is.Null);
        }

        /// <summary>Only one shipped profile is public, so test and candidate profiles stay hidden.</summary>
        [Test]
        public void OnlyTheStandardProfileIsPublic()
        {
            // One shipped profile. Unit: none (object). Range: each shipped profile once.
            foreach (AiProfile profile in Shipped())
            {
                Assert.That(profile.SkirmishDifficulty, Is.EqualTo(profile.Id == StandardProfile ? AiDifficulty.Standard : null), profile.Id);
            }
        }

        /// <summary>An unknown difficulty or faction gives null (no silent fallback); two profiles claiming one difficulty resolve to the lowest ID in any list order.</summary>
        [Test]
        public void NoFallback_AndTiesGoToTheLowestId()
        {
            // The shipped profiles, ascending ID.
            List<AiProfile> profiles = Shipped();
            Assert.That(AiDifficulty.ProfileFor(profiles, "hard", "skai"), Is.Null);
            Assert.That(AiDifficulty.ProfileFor(profiles, AiDifficulty.Standard, "no_such_faction"), Is.Null);
            // A second public profile with an earlier ID. Unit: none (object). Range: a copy of the Standard profile.
            AiProfile earlier = CopyAs("aaa_copy");
            profiles.Add(earlier);
            Assert.That(AiDifficulty.ProfileFor(profiles, AiDifficulty.Standard, "water"), Is.EqualTo("aaa_copy"));
            profiles.Reverse();
            Assert.That(AiDifficulty.ProfileFor(profiles, AiDifficulty.Standard, "water"), Is.EqualTo("aaa_copy"));
        }

        /// <summary>The key's range is checked by the profile parser.</summary>
        [Test]
        public void BadDifficultyTextIsRejected()
        {
            // The shipped Standard profile text. Unit: text. Range: the file's contents.
            string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", StandardProfile + ".json"));
            // The parser's error for an upper-case value. Unit: none (object).
            DataValidationException error = Assert.Throws<DataValidationException>(() =>
                AiProfile.Parse(text.Replace("\"skirmish_difficulty\": \"standard\"", "\"skirmish_difficulty\": \"Standard\""), "ai/" + StandardProfile + ".json", Data.Content))!;
            Assert.That(error.Message, Does.Contain("skirmish_difficulty"));
        }
    }
}
