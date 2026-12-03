// rts/src/Sim/Data/Tuning/EarthTuning.cs
// Typed view of rts/data/tuning/earth.json. Part of Rts.Sim.Data. Earth faction Tailoring prototype, Recasting and Attunement (Phase 4). Read by the Earth Tailoring simulation system. Part of rts/data/tuning; loaded by the data loader (rts/src/Sim/Data) at match start. Every value is a starting value for playtesting from the Game Design Proposal (26 Oct 2026).
// Generated once from the data file's comments and then maintained by hand: when a key is added to the JSON file, add
// the property here with the same Unit, Range and Source text, or the loader reports the key as unknown.
using System.Collections.Generic;
using Rts.Sim.Core;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Earth;
using Rts.Sim.Units;

namespace Rts.Sim.Data
{
    /// <summary>Recasting and Attunement values for the Earth Tailoring prototype (Phase 4) that the Earth Tailoring simulation reads at match start. Loaded from "tuning/earth.json". Immutable. Durations are Fix64 seconds with a matching <c>...Ticks(MatchClock)</c> method.</summary>
    public sealed class EarthTuning
    {
        /// <summary>Data-root-relative path of the file this class is read from.</summary>
        public const string FilePath = "tuning/earth.json";

        /// <summary>Time a Recasting takes to complete. Unit: seconds. Range: 1 to 60. Source: Factions / Earth / Recasting.</summary>
        public Fix64 RecastingSeconds { get; }

        /// <summary>Share of the unit's cost paid to Recast. Unit: fraction of cost (0.25 = 25%). Range: 0 to 1. Source: Factions / Earth / Recasting.</summary>
        public Fix64 RecastingCostFraction { get; }

        /// <summary>Resistance to a damage type gained each time the unit is hit by that type. Unit: fraction of incoming damage of that type resisted, per hit (0.01 = 1%). Range: 0 to 0.1. Source: Factions / Earth / Attunement.</summary>
        public Fix64 AttunementGainPerHit { get; }

        /// <summary>Maximum resistance Attunement can reach against one damage type. Unit: fraction of incoming damage resisted (0.30 = 30%). Range: 0 to 1. Source: Factions / Earth / Attunement.</summary>
        public Fix64 AttunementCap { get; }

        /// <summary>Resistance lost at each fade step while out of combat. Unit: fraction of incoming damage resisted (0.05 = 5 percentage points). Range: 0 to 0.3. Source: Factions / Earth / Attunement.</summary>
        public Fix64 AttunementFadeFraction { get; }

        /// <summary>Time between Attunement fade steps. Unit: seconds. Range: 1 to 60. Source: Factions / Earth / Attunement.</summary>
        public Fix64 AttunementFadeIntervalSeconds { get; }

        /// <summary>Whether structures (footprint above 0, and a Rooted HQ) also gain and use Attunement. Unit: boolean. Range: true or false. Source: developer, 1 Dec 2026 (off; an Uprooted Titan still attunes); earth_faction.md 2.2.</summary>
        public bool AttunementAppliesToStructures { get; }

        /// <summary>Buildings at which a unit can be recast. Unit: list of unit IDs, ordinal order of the file. Range: 0 to 8 distinct buildings (footprint 1, no trains) of a faction whose mechanic_id is tailoring (checked by <see cref="CheckReferences"/>). Source: Shaping structure (concept brief, round 18); placeholder, earth_faction.md 2.3.</summary>
        public IReadOnlyList<string> RecastStationUnits { get; }

        /// <summary>Farthest a unit may stand from a station, edge to edge, and still be recast there. Unit: tiles. Range: 0.5 to 16. Source: placeholder (earth_faction.md Q-3).</summary>
        public Fix64 RecastRangeTiles { get; }

        /// <summary>Whether a recast into a dearer unit also pays the upward cost difference (per resource, nothing back for a cheaper target). Unit: boolean. Range: true or false. Source: placeholder (earth_faction.md Q-2).</summary>
        public bool RecastPaysCostDifference { get; }

        /// <summary>Whether a recast into a unit with a longer build time adds the upward build-time difference to the recast time. Unit: boolean. Range: true or false. Source: developer, 1 Dec 2026; earth_faction.md 2.3.</summary>
        public bool RecastPaysTimeDifference { get; }

        /// <summary>Units that can raise ground. Unit: list of unit IDs. Range: 0 to 8 distinct mobile units (speed above 0) of a faction whose mechanic_id is tailoring (checked by <see cref="CheckReferences"/>). Source: placeholder (earth_faction.md Q-6).</summary>
        public IReadOnlyList<string> RaiseGroundUnits { get; }

        /// <summary>Farthest point a raise can be aimed at, from the caster's centre. Unit: tiles. Range: 1 to 16. Source: placeholder, earth_faction.md 2.4.</summary>
        public Fix64 RaiseRangeTiles { get; }

        /// <summary>Radius of the raised patch around the target tile. Unit: tiles, Chebyshev (1 = a 3 x 3 patch). Range: 0 to 4. Source: placeholder, earth_faction.md 2.4.</summary>
        public int RaiseRadiusTiles { get; }

        /// <summary>How long raised tiles stay raised before they are lowered. Unit: seconds. Range: 1 to 300. Source: placeholder, earth_faction.md 2.4.</summary>
        public Fix64 RaiseDurationSeconds { get; }

        /// <summary>Time before the same unit can raise ground again. Unit: seconds. Range: 1 to 300. Source: placeholder, earth_faction.md 2.4.</summary>
        public Fix64 RaiseCooldownSeconds { get; }

        /// <summary>Speed multiplier for enemy ground and water units standing on a raised tile of the raiser's team. Unit: multiplier of speed (0.6 = 60% of normal). Range: 0.1 to 1. Source: placeholder (earth_faction.md Q-5).</summary>
        public Fix64 RaisedEnemySpeedMultiplier { get; }

        /// <summary>Name of the raise-ground ability shown to players. Unit: text. Range: 1 to 40 characters. Source: placeholder, earth_faction.md 2.4.</summary>
        public string RaiseDisplayName { get; }

        /// <summary>One-line description of the raise-ground ability shown to players. Unit: text. Range: 1 to 200 characters. Source: placeholder, earth_faction.md 2.4.</summary>
        public string RaiseDescription { get; }

        /// <summary>Raised tiles stay raised this long, converted from <see cref="RaiseDurationSeconds"/> to whole ticks, at least 1 (derived, not hashed). Unit: ticks. Range: 1 to 300 seconds times the tick rate.</summary>
        /// <param name="clock">The match clock whose tick rate is used.</param>
        public int RaiseDurationTicks(MatchClock clock)
        {
            return System.Math.Max(1, clock.SecondsToTicks(RaiseDurationSeconds));
        }

        /// <summary>Time between two raises of one unit, converted from <see cref="RaiseCooldownSeconds"/> to whole ticks, at least 1 (derived, not hashed). Unit: ticks. Range: 1 to 300 seconds times the tick rate.</summary>
        /// <param name="clock">The match clock whose tick rate is used.</param>
        public int RaiseCooldownTicks(MatchClock clock)
        {
            return System.Math.Max(1, clock.SecondsToTicks(RaiseCooldownSeconds));
        }

        /// <summary>Time a Recasting takes to complete, converted from <see cref="RecastingSeconds"/> to whole simulation ticks (rounded to nearest, ADR-004). Unit: ticks. Range: 1 to 60 seconds times the tick rate.</summary>
        /// <param name="clock">The match clock whose tick rate is used.</param>
        public int RecastingTicks(MatchClock clock)
        {
            return clock.SecondsToTicks(RecastingSeconds);
        }

        /// <summary>Time between Attunement fade steps, converted from <see cref="AttunementFadeIntervalSeconds"/> to whole simulation ticks (rounded to nearest, ADR-004). Unit: ticks. Range: 1 to 60 seconds times the tick rate.</summary>
        /// <param name="clock">The match clock whose tick rate is used.</param>
        public int AttunementFadeIntervalTicks(MatchClock clock)
        {
            return clock.SecondsToTicks(AttunementFadeIntervalSeconds);
        }

        /// <summary>Reads and validates every key of the file. Unknown keys, missing keys, wrong types and out-of-range values throw <see cref="DataValidationException"/> naming the file and key.</summary>
        /// <param name="root">The parsed file (root must be an object).</param>
        public EarthTuning(JsonValue root)
        {
            root.RejectUnknownKeys("recasting_seconds", "recasting_cost_fraction", "attunement_gain_per_hit", "attunement_cap", "attunement_fade_fraction", "attunement_fade_interval_seconds",
                "attunement_applies_to_structures", "recast_station_units", "recast_range_tiles", "recast_pays_cost_difference", "recast_pays_time_difference",
                "raise_ground_units", "raise_range_tiles", "raise_radius_tiles", "raise_duration_seconds", "raise_cooldown_seconds", "raised_enemy_speed_multiplier",
                "raise_display_name", "raise_description");
            AttunementAppliesToStructures = root.RequireBool("attunement_applies_to_structures");
            RecastStationUnits = ReadIdList(root, "recast_station_units");
            RecastRangeTiles = root.RequireFix64("recast_range_tiles", "0.5", "16");
            RecastPaysCostDifference = root.RequireBool("recast_pays_cost_difference");
            RecastPaysTimeDifference = root.RequireBool("recast_pays_time_difference");
            RaiseGroundUnits = ReadIdList(root, "raise_ground_units");
            RaiseRangeTiles = root.RequireFix64("raise_range_tiles", "1", "16");
            RaiseRadiusTiles = root.RequireInt("raise_radius_tiles", 0, 4);
            RaiseDurationSeconds = root.RequireFix64("raise_duration_seconds", "1", "300");
            RaiseCooldownSeconds = root.RequireFix64("raise_cooldown_seconds", "1", "300");
            RaisedEnemySpeedMultiplier = root.RequireFix64("raised_enemy_speed_multiplier", "0.1", "1");
            RaiseDisplayName = ReadText(root, "raise_display_name", 40);
            RaiseDescription = ReadText(root, "raise_description", 200);
            RecastingSeconds = root.RequireFix64("recasting_seconds", "1", "60");
            RecastingCostFraction = root.RequireFix64("recasting_cost_fraction", "0", "1");
            AttunementGainPerHit = root.RequireFix64("attunement_gain_per_hit", "0", "0.1");
            AttunementCap = root.RequireFix64("attunement_cap", "0", "1");
            AttunementFadeFraction = root.RequireFix64("attunement_fade_fraction", "0", "0.3");
            AttunementFadeIntervalSeconds = root.RequireFix64("attunement_fade_interval_seconds", "1", "60");
        }

        /// <summary>Reads a required array of 0 to 8 distinct unit ID strings. The IDs are checked against the catalog later, by <see cref="CheckReferences"/>.</summary>
        /// <param name="root">The tuning file's root object.</param>
        /// <param name="key">Member name of the array.</param>
        internal static IReadOnlyList<string> ReadIdList(JsonValue root, string key)
        {
            // Elements of the array in file order. Range: 0 to 8 entries.
            IReadOnlyList<JsonValue> items = root.RequireArray(key);
            if (items.Count > 8)
            {
                throw root.Require(key).Fail("must list 0 to 8 unit IDs (found " + items.Count + ")");
            }
            // IDs read so far, in file order, for the duplicate check.
            List<string> ids = new List<string>();
            foreach (JsonValue item in items)
            {
                // The ID text of this element. Range: non-empty.
                string id = item.AsString();
                if (id.Length == 0 || ids.Contains(id))
                {
                    throw item.Fail(id.Length == 0 ? "must not be empty" : "lists '" + id + "' twice");
                }
                ids.Add(id);
            }
            return ids.AsReadOnly();
        }

        /// <summary>Reads a required text member of 1 to <paramref name="maxLength"/> characters.</summary>
        /// <param name="root">The tuning file's root object.</param>
        /// <param name="key">Member name.</param>
        /// <param name="maxLength">Longest accepted text. Unit: characters. Range: 1 upward.</param>
        internal static string ReadText(JsonValue root, string key, int maxLength)
        {
            // The member's text, non-empty.
            string text = root.RequireNonEmptyString(key);
            if (text.Length > maxLength)
            {
                throw root.Require(key).Fail("must be 1 to " + maxLength + " characters (found " + text.Length + ")");
            }
            return text;
        }

        /// <summary>
        /// Cross-checks the unit lists against the loaded content (earth_faction.md 2.5): every listed ID is a unit of the catalog that belongs to a faction whose
        /// mechanic_id is "tailoring"; a recast station is a building (footprint 1) that trains nothing; a raiser moves (speed above 0). Throws
        /// <see cref="DataValidationException"/> naming the file and key.
        /// </summary>
        /// <param name="content">The catalog with every unit and faction loaded.</param>
        /// <param name="filePath">Data-root-relative path of the tuning file, for messages. Range: normally <see cref="FilePath"/>.</param>
        public void CheckReferences(ContentCatalog content, string filePath)
        {
            foreach (string id in RecastStationUnits)
            {
                UnitDefinition unit = RequireTailoringUnit(content, filePath, "recast_station_units", id);
                if (unit.Economy.FootprintTiles != 1 || unit.Hq != null)
                {
                    throw new DataValidationException(filePath, "recast_station_units", "names '" + id + "', which is not a building (footprint 1)");
                }
                if (unit.Economy.Trains.Count > 0)
                {
                    throw new DataValidationException(filePath, "recast_station_units", "names '" + id + "', which trains units; a recast station must not be a producer");
                }
            }
            foreach (string id in RaiseGroundUnits)
            {
                UnitDefinition unit = RequireTailoringUnit(content, filePath, "raise_ground_units", id);
                if (unit.SpeedTilesPerSecond <= Fix64.Zero)
                {
                    throw new DataValidationException(filePath, "raise_ground_units", "names '" + id + "', which cannot move (speed 0); a raiser must be a mobile unit");
                }
            }
        }

        /// <summary>Looks a unit up and checks its faction runs the Tailoring mechanic; throws a file-and-key error otherwise.</summary>
        /// <param name="content">The catalog.</param>
        /// <param name="filePath">Tuning file path for messages.</param>
        /// <param name="key">The list the ID came from, for messages.</param>
        /// <param name="id">Unit ID to look up.</param>
        private static UnitDefinition RequireTailoringUnit(ContentCatalog content, string filePath, string key, string id)
        {
            if (!content.Units.TryGetValue(id, out UnitDefinition? unit))
            {
                throw new DataValidationException(filePath, key, "names the unit '" + id + "', which has no file in units/");
            }
            if (!content.Factions.TryGetValue(unit.FactionId, out FactionDefinition? faction)
                || !string.Equals(faction.MechanicId, TailoringMechanic.MechanicId, System.StringComparison.Ordinal))
            {
                throw new DataValidationException(filePath, key, "names '" + id + "', whose faction does not use the '" + TailoringMechanic.MechanicId + "' mechanic");
            }
            return unit;
        }
    }
}
