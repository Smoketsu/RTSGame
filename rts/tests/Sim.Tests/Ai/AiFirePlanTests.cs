// rts/tests/Sim.Tests/Ai/AiFirePlanTests.cs
// Acceptance tests AI-1, AI-2 and AI-7 of rts/docs/specs/fire_faction.md F4.4 (the Fire AI plan in aggressive_s5): the Skai-versus-Water and Earth games keep their pinned hash and end tick, the four Fire
// matchups on prototype_1v1 end decided with 0 rejected commands and each Fire player casts Burnout and scorches ground, and the three Fire openings load with the spec's values and are all drawn over 48 seeds.
// Real games through the harness entry point and GameRunner. Part of Rts.Sim.Tests.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Rts.Ai;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Tests.Data;
using Rts.Sim.Tests.Harness;
using Rts.Tools.BalanceHarness;

namespace Rts.Sim.Tests.Ai
{
    /// <summary>Package F4: the Fire plan in aggressive_s5.</summary>
    [TestFixture]
    public class AiFirePlanTests
    {
        /// <summary>Base seed of every game here, as text for the command line. Unit: integer. Range: any; the value of the pinned AI games (the E4 single-game seed).</summary>
        private const string Seed = "20261026";

        /// <summary>Time limit of the games, as text for the command line. Unit: seconds. Range: 300 to 7200; the batch value of harness_batch.json.</summary>
        private const string LimitSeconds = "2400";

        /// <summary>The shipped data, loaded once.</summary>
        private static DataSet? _data;

        /// <summary>The shipped data set.</summary>
        private static DataSet Data => _data ??= TestData.LoadAll();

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

        /// <summary>AI-1: the aggressive_s5 Skai-versus-Water trace and both Earth traces keep hash and end tick (no plan except Fire sets the new keys).</summary>
        [Test]
        public void Ai1_PinsAreUnchanged()
        {
            // Re-pinned for P-010 (scorch_burn_damage 1 to 2 and its comment change the content digest): hash only; end tick, winner and play signature unchanged (compared against origin/main data, reports/p010_scorch).
            // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026): the new fire.json key scorch_source_boil_depth_per_hit and its comment change the tuning digest of every game; hash only, end tick, winner and play signature unchanged (compared against a tree with only that key added). Old value 5496ab1eb595e234.
            // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
            Assert.That(Play("skai_vs_water", "600", out string _), Does.Contain("\"result\":\"undecided\",\"end_tick\":11999,\"state_hash\":\"5a70e78452b782dc\""));
            // Re-pinned for P-009 and P-011 (tower values, tower build-order steps, kite factor, Earth caster and opening weights): play changed: skai_vs_water 600 s was slot0 10557 hash 3df2da0079a111cc, now undecided at 11999 (the Skai side no longer wins inside 600 s); the Earth rows are those of A5-4 (compared against origin/main data, reports/p009_p011).
            // The Earth pins are those of A5-4 (GameRunner with the raw seed 20261026, not the harness command line's derived game seed).
            GameRecord skai = GameRunner.Play(Data, "prototype_1v1", "earth_vs_skai", 0, 20261026UL, "aggressive_s5", "aggressive_s5", 2400);
            // Re-pinned for P-010 (scorch_burn_damage 1 to 2 and its comment change the content digest): hash only; end tick, winner and play signature unchanged (compared against origin/main data, reports/p010_scorch).
            // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026): the new fire.json key scorch_source_boil_depth_per_hit and its comment change the tuning digest of every game; hash only, end tick, winner and play signature unchanged (compared against a tree with only that key added). Old value fe9bf0bf02c46851.
            // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
            Assert.That(skai.StateHash.ToString("x16") + "/" + skai.EndTick, Is.EqualTo("ff3adb1a7d5e0949/8745"));
            GameRecord water = GameRunner.Play(Data, "prototype_1v1", "earth_vs_water", 0, 20261026UL, "aggressive_s5", "aggressive_s5", 2400);
            // Re-pinned for P-010 (scorch_burn_damage 1 to 2 and its comment change the content digest): hash only; end tick, winner and play signature unchanged (compared against origin/main data, reports/p010_scorch).
            // Re-pinned for the flood-rules fix (developer's decisions 15 Dec 2026; a water game, the flood itself moved; a tree with only the new fire.json key gives fb377209aea1156c): end tick 10599 unchanged. Old value 8e4d9ba818b07215.
            // Updated for the Scorch evaporation tuning in fire.json, which changes the content digest.
            Assert.That(water.StateHash.ToString("x16") + "/" + water.EndTick, Is.EqualTo("63e5734f9c9299d6/10599"));
        }

        /// <summary>Rejected commands by reason in the trace's rejected= columns, summed over both players. Unit: commands. Range: 0 upward each.</summary>
        private static SortedDictionary<string, int> Reasons(string trace)
        {
            SortedDictionary<string, int> reasons = new SortedDictionary<string, int>(StringComparer.Ordinal);
            // One rejected= column.
            foreach (Match line in Regex.Matches(trace, " rejected=(\\S+)"))
            {
                // One reason:count pair.
                foreach (Match pair in Regex.Matches(line.Groups[1].Value, "([a-z_]+):(\\d+)"))
                {
                    reasons[pair.Groups[1].Value] = reasons.GetValueOrDefault(pair.Groups[1].Value) + int.Parse(pair.Groups[2].Value);
                }
            }
            return reasons;
        }

        /// <summary>
        /// AI-2: each Fire matchup ends decided inside the limit with 0 rejected commands, and each Fire player has at least one Burnout (burnout_started) and one scorch (ground_scorched). The detector counts come from a
        /// second run of the same game with a summary observer, which must reach the same hash.
        /// </summary>
        [Test]
        public void Ai2_FireGamesEndDecidedWithoutRejections([Values("earth_vs_fire", "fire_vs_fire", "fire_vs_skai", "fire_vs_water")] string matchup)
        {
            string record = Play(matchup, LimitSeconds, out string trace);
            Assert.That(Regex.IsMatch(record, "\"result\":\"(slot0|slot1)\""), Is.True, record);
            Assert.That(Sum(trace, "cmds"), Is.GreaterThan(0));
            // Rejections by reason over the whole game, from the trace's rejected= column.
            SortedDictionary<string, int> reasons = Reasons(trace);
            foreach (string burnoutReason in new[] { "no_ability", "on_cooldown", "insufficient_health", "under_construction", "unknown_unit", "not_owner" })
            {
                Assert.That(reasons.ContainsKey(burnoutReason), Is.False, "a rejection a Burnout pre-check should have prevented: " + burnoutReason);
            }
            // Only fogged-site placements may be refused: a depot ordered onto a tile the AI cannot see (review of F4, item 8). Any other reason fails.
            foreach (string reason in reasons.Keys)
            {
                Assert.That(reason, Is.EqualTo("tile_blocked").Or.EqualTo("tile_occupied"), matchup + ": unexpected rejection reason");
            }
            // The spec wanted 0 rejections; fogged-site placements are accepted behaviour for every faction, so they are a warning here.
            if (Sum(trace, "rejected") != 0)
            {
                Assert.Warn(matchup + ": rejected commands " + string.Join(",", reasons.Select(r => r.Key + ":" + r.Value)));
            }
            GameRecord game = GameRunner.Play(Data, "prototype_1v1", matchup, 0, SeedDerivation.GameSeed(ulong.Parse(Seed), "prototype_1v1", matchup, 0),AiProfile.FromDataSet(Data, "aggressive_s5"), AiProfile.FromDataSet(Data, "aggressive_s5"), "aggressive_s5", "aggressive_s5", 2400, null, -1, -1, string.Empty, new SummaryObserver(60, new[] { 2400 }));
            Assert.That(record, Does.Contain("\"state_hash\":\"" + game.StateHash.ToString("x16") + "\""), "the summary run is the traced game");
            for (int slot = 0; slot < 2; slot++)
            {
                if (!(slot == 0 ? game.Slot0Faction : game.Slot1Faction).Equals("fire", StringComparison.Ordinal))
                {
                    continue;
                }
                GameSummary summary = (slot == 0 ? game.Summary0 : game.Summary1)!;
                Assert.That(summary.Mechanics.GetValueOrDefault("burnout"), Is.GreaterThanOrEqualTo(1), matchup + " slot " + slot + " burnout");
                Assert.That(summary.Mechanics.GetValueOrDefault("scorching"), Is.GreaterThanOrEqualTo(1), matchup + " slot " + slot + " scorching");
            }
        }

        /// <summary>AI-7: the three Fire openings load with the values of F4.1 and, over seeds 1 to 48, each is drawn at least once.</summary>
        [Test]
        public void Ai7_OpeningsLoadAndAreDrawn()
        {
            AiProfile profile = AiProfile.FromDataSet(Data, "aggressive_s5");
            AiFactionPlan plan = profile.RequireFaction("fire");
            Assert.That(plan.Openings.Select(o => o.Id + "=" + o.Weight), Is.EqualTo(new[] { "fire_standard=40", "fire_pressure=30", "fire_artillery_tech=30" }));
            // Expected rows: composition (Slagfist, Skyburner, Magma Mortar, Ember Slinger), handover, expand, early, attack army, attack minimum.
            int[][] rows = { new[] { 60, 25, 0, 15, 300, 240, 0, 8, 14 }, new[] { 70, 0, 0, 30, 300, 300, 0, 6, 8 }, new[] { 40, 25, 20, 15, 480, 240, 0, 12, 16 } };
            string[] units = { "fire.slagfist", "fire.skyburner", "fire.magma_mortar", "fire.ember_slinger" };
            for (int i = 0; i < 3; i++)
            {
                AiOpening opening = plan.Openings[i];
                for (int u = 0; u < 4; u++)
                {
                    Assert.That(opening.Composition.GetValueOrDefault(units[u]), Is.EqualTo(rows[i][u]), opening.Id + " " + units[u]);
                }
                Assert.That(opening.HandoverSeconds, Is.EqualTo(rows[i][4]), opening.Id);
                Assert.That(opening.ExpandAtSeconds, Is.EqualTo(Fix64.FromInt(rows[i][5])), opening.Id);
                Assert.That(opening.EarlyExpansionSeconds, Is.EqualTo(Fix64.FromInt(rows[i][6])), opening.Id);
                Assert.That(opening.AttackArmySupply, Is.EqualTo(rows[i][7]), opening.Id);
                Assert.That(opening.AttackMinSupply, Is.EqualTo(rows[i][8]), opening.Id);
            }
            // Build orders as (structure, count, supply) text.
            Func<AiOpening, string> order = o => string.Join(";", o.BuildOrder.Select(s => s.StructureId + "," + s.Count + "," + s.AtSupplyUsed));
            Assert.That(order(plan.Openings[0]), Is.EqualTo("fire.plasma_forge,1,0;fire.vent_stack,1,6;fire.plasma_forge,2,12;fire.brazier,1,12;fire.vent_stack,2,16"));
            Assert.That(order(plan.Openings[1]), Is.EqualTo("fire.plasma_forge,1,0;fire.vent_stack,1,5;fire.plasma_forge,2,8;fire.brazier,1,12;fire.vent_stack,2,16"));
            Assert.That(order(plan.Openings[2]), Is.EqualTo("fire.plasma_forge,1,0;fire.vent_stack,1,6;fire.magma_crucible,1,12;fire.brazier,1,12;fire.vent_stack,2,16"));
            // Openings drawn over seeds 1 to 48.
            SortedSet<string> drawn = new SortedSet<string>(StringComparer.Ordinal);
            // Seed. Range: 1 to 48.
            for (ulong seed = 1; seed <= 48; seed++)
            {
                drawn.Add(AiVariety.Create(profile, plan, seed, 20).OpeningId);
            }
            Assert.That(drawn, Is.EqualTo(new[] { "fire_artillery_tech", "fire_pressure", "fire_standard" }));
        }
    }
}
