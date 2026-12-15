// rts/tools/BalanceHarness/WaveMetrics.cs
// The wave metrics of one player slot of one game (spec: rts/docs/specs/ai_water_wave.md section 3.2, --wave-observe): opportunities and their conversion, one row per Wave cast with its validity, survival and trade, rejected casts,
// damage by own water or dry ground and army value lost. WaveMetricsCollector fills it; GameSummary writes it as the last member "wave" of a slot summary and parses it back, so the evaluation reads records only. Integers only. Immutable.
// Tool-side only. Part of Rts.Tools.BalanceHarness.
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Rts.Sim.Data;

namespace Rts.Tools.BalanceHarness
{
    /// <summary>What one slot's Tidecallers and Wave casts did in one game, in integers.</summary>
    public sealed class WaveMetrics
    {
        /// <summary>Number of integers in one cast row: tick, wet, strip_supply, strip_visible_supply, pushed_supply, survived, own_lost, enemy_lost. Unit: integers. Range: 8.</summary>
        public const int CastColumns = 8;

        /// <summary>Seconds with a ready caster whose best strip held at least wave_valid_min_supply visible enemy army supply. Unit: seconds. Range: 0 upward.</summary>
        public int OpportunitySeconds { get; }

        /// <summary>Of <see cref="OpportunitySeconds"/>, seconds in which the lowest-ID qualifying caster stood on own water. Unit: seconds. Range: 0 to OpportunitySeconds.</summary>
        public int OpportunitySecondsWet { get; }

        /// <summary>Maximal runs of consecutive opportunity seconds. Unit: episodes. Range: 0 upward.</summary>
        public int OpportunityEpisodes { get; }

        /// <summary>Of <see cref="OpportunityEpisodes"/>, those with a cast from the episode's first sample to its last sample plus one second. Unit: episodes. Range: 0 to OpportunityEpisodes.</summary>
        public int EpisodesWithCast { get; }

        /// <summary>Seconds with at least one complete caster alive. Unit: seconds. Range: 0 upward.</summary>
        public int CasterAliveSeconds { get; }

        /// <summary>Seconds in which some caster had a visible enemy and an own armed army unit within wave_contest_radius_tiles. Unit: seconds. Range: 0 to CasterAliveSeconds.</summary>
        public int ContestedSeconds { get; }

        /// <summary>One row per Wave cast of the slot in event order: [tick, wet, strip_supply, strip_visible_supply, pushed_supply, survived, own_lost, enemy_lost]. Unit: ticks, 0 or 1, supply, supply, supply, -1/0/1, army value, army value. Range: 8 integers each.</summary>
        public IReadOnlyList<int[]> Casts { get; }

        /// <summary>Cast Wave commands of the slot that the simulation rejected. Unit: commands. Range: 0 upward.</summary>
        public int RejectedCasts { get; }

        /// <summary>Damage dealt by the slot's armed army units that stood on own water. Unit: health points (floored). Range: 0 upward.</summary>
        public int DamageOwnWater { get; }

        /// <summary>Damage dealt by the slot's armed army units that did not stand on own water. Unit: health points (floored). Range: 0 upward.</summary>
        public int DamageDry { get; }

        /// <summary>Damage taken by the slot's armed army units that stood on own water. Unit: health points (floored). Range: 0 upward.</summary>
        public int DamageTakenOwnWater { get; }

        /// <summary>Damage taken by the slot's armed army units that did not stand on own water. Unit: health points (floored). Range: 0 upward.</summary>
        public int DamageTakenDry { get; }

        /// <summary>Army value (common plus rare cost) of the slot's army units killed over the game. Unit: resource units. Range: 0 upward.</summary>
        public int ArmyValueLost { get; }

        /// <summary>Army value of the slot's army units killed before wave_trade_window_seconds. Unit: resource units. Range: 0 to ArmyValueLost.</summary>
        public int ArmyValueLostWindow { get; }

        /// <summary>Bundles the values.</summary>
        public WaveMetrics(int opportunitySeconds, int opportunitySecondsWet, int opportunityEpisodes, int episodesWithCast, int casterAliveSeconds, int contestedSeconds, IReadOnlyList<int[]> casts,
            int rejectedCasts, int damageOwnWater, int damageDry, int damageTakenOwnWater, int damageTakenDry, int armyValueLost, int armyValueLostWindow)
        {
            OpportunitySeconds = opportunitySeconds;
            OpportunitySecondsWet = opportunitySecondsWet;
            OpportunityEpisodes = opportunityEpisodes;
            EpisodesWithCast = episodesWithCast;
            CasterAliveSeconds = casterAliveSeconds;
            ContestedSeconds = contestedSeconds;
            Casts = casts;
            RejectedCasts = rejectedCasts;
            DamageOwnWater = damageOwnWater;
            DamageDry = damageDry;
            DamageTakenOwnWater = damageTakenOwnWater;
            DamageTakenDry = damageTakenDry;
            ArmyValueLost = armyValueLost;
            ArmyValueLostWindow = armyValueLostWindow;
        }

        /// <summary>The member text appended to a slot summary: <c>,"wave":{...}</c> with the keys in the fixed order of the spec.</summary>
        public string ToJsonMember()
        {
            StringBuilder sb = new StringBuilder(",\"wave\":{\"opportunity_seconds\":").Append(Int(OpportunitySeconds)).Append(",\"opportunity_seconds_wet\":").Append(Int(OpportunitySecondsWet))
                .Append(",\"opportunity_episodes\":").Append(Int(OpportunityEpisodes)).Append(",\"episodes_with_cast\":").Append(Int(EpisodesWithCast))
                .Append(",\"caster_alive_seconds\":").Append(Int(CasterAliveSeconds)).Append(",\"contested_seconds\":").Append(Int(ContestedSeconds)).Append(",\"casts\":[");
            for (int i = 0; i < Casts.Count; i++)
            {
                sb.Append(i > 0 ? "," : "").Append('[');
                for (int c = 0; c < CastColumns; c++)
                {
                    sb.Append(c > 0 ? "," : "").Append(Int(Casts[i][c]));
                }
                sb.Append(']');
            }
            return sb.Append("],\"rejected_casts\":").Append(Int(RejectedCasts)).Append(",\"damage_own_water\":").Append(Int(DamageOwnWater)).Append(",\"damage_dry\":").Append(Int(DamageDry))
                .Append(",\"damage_taken_own_water\":").Append(Int(DamageTakenOwnWater)).Append(",\"damage_taken_dry\":").Append(Int(DamageTakenDry))
                .Append(",\"army_value_lost\":").Append(Int(ArmyValueLost)).Append(",\"army_value_lost_window\":").Append(Int(ArmyValueLostWindow)).Append('}').ToString();
        }

        /// <summary>Reads the "wave" member of a slot summary written by <see cref="ToJsonMember"/>; throws <see cref="DataValidationException"/> naming the field when it is malformed.</summary>
        /// <param name="wave">The value of the "wave" member.</param>
        public static WaveMetrics Parse(JsonValue wave)
        {
            // The cast rows.
            List<int[]> casts = new List<int[]>();
            foreach (JsonValue row in wave.RequireArray("casts"))
            {
                if (row.Items.Count != CastColumns)
                {
                    throw row.Fail("must have exactly 8 integers");
                }
                int[] values = new int[CastColumns];
                for (int c = 0; c < CastColumns; c++)
                {
                    values[c] = row.Items[c].AsInt();
                }
                casts.Add(values);
            }
            return new WaveMetrics(wave.RequireInt("opportunity_seconds", 0, int.MaxValue), wave.RequireInt("opportunity_seconds_wet", 0, int.MaxValue), wave.RequireInt("opportunity_episodes", 0, int.MaxValue),
                wave.RequireInt("episodes_with_cast", 0, int.MaxValue), wave.RequireInt("caster_alive_seconds", 0, int.MaxValue), wave.RequireInt("contested_seconds", 0, int.MaxValue), casts,
                wave.RequireInt("rejected_casts", 0, int.MaxValue), wave.RequireInt("damage_own_water", 0, int.MaxValue), wave.RequireInt("damage_dry", 0, int.MaxValue),
                wave.RequireInt("damage_taken_own_water", 0, int.MaxValue), wave.RequireInt("damage_taken_dry", 0, int.MaxValue), wave.RequireInt("army_value_lost", 0, int.MaxValue),
                wave.RequireInt("army_value_lost_window", 0, int.MaxValue));
        }

        /// <summary>An integer as invariant text.</summary>
        private static string Int(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
