// rts/src/Ai/AiDifficulty.cs
// Maps a public skirmish difficulty to the AI profile that plays it (docs/reports/skirmish_cpu/PLAN.md step 1). The menu
// (rts/src/Game SkirmishSetup) asks here for a slot's profile, so the choice no longer depends on the alphabetical order of
// the files under rts/data/ai: only a profile that names the difficulty in its "skirmish_difficulty" key can be returned.
// Engine-free and pure, so the rule is tested headlessly (rts/tests/Sim.Tests/Ai/AiDifficultyTests.cs).
using System;
using System.Collections.Generic;

namespace Rts.Ai
{
    /// <summary>Resolves public skirmish difficulties to profile IDs. Stateless.</summary>
    public static class AiDifficulty
    {
        /// <summary>The default public difficulty. Unit: text ID. Range: fixed, "standard"; shipped by rts/data/ai/aggressive_s5.json.</summary>
        public const string Standard = "standard";

        /// <summary>
        /// The ID of the profile offered as <paramref name="difficulty"/> that has a plan for <paramref name="factionId"/>, or null
        /// when there is none (the caller shows that and must not fall back to another profile). When several qualify, the lowest
        /// ordinal ID wins, so the answer is stable.
        /// </summary>
        /// <param name="profiles">The loaded profiles, any order. Range: non-null.</param>
        /// <param name="difficulty">A public difficulty ID, for example <see cref="Standard"/>. Range: non-null.</param>
        /// <param name="factionId">The faction the slot plays. Range: non-null.</param>
        public static string? ProfileFor(IEnumerable<AiProfile> profiles, string difficulty, string factionId)
        {
            // Best profile ID found so far, null when none. Unit: text ID. Range: an ID from profiles or null.
            string? best = null;
            foreach (AiProfile profile in profiles)
            {
                if (string.Equals(profile.SkirmishDifficulty, difficulty, StringComparison.Ordinal) && profile.Factions.ContainsKey(factionId)
                    && (best == null || string.CompareOrdinal(profile.Id, best) < 0))
                {
                    best = profile.Id;
                }
            }
            return best;
        }
    }
}
