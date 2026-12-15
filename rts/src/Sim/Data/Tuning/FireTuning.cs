// rts/src/Sim/Data/Tuning/FireTuning.cs
// Typed view of rts/data/tuning/fire.json. Part of Rts.Sim.Data. Fire faction Scorching and Burnout (Phase 6, rts/docs/specs/fire_faction.md 2.7 and 2b.7). Read by the Fire Scorching mechanic
// (rts/src/Sim/Factions/Fire) at match start; loaded by the data loader at match start. Every value is a placeholder for playtesting.
// Generated once from the data file's comments and then maintained by hand: when a key is added to the JSON file, add the property here with the same Unit, Range and Source text,
// or the loader reports the key as unknown.
using System.Collections.Generic;
using Rts.Sim.Core;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Fire;
using Rts.Sim.Units;

namespace Rts.Sim.Data
{
    /// <summary>Scorching and Burnout values for the Fire faction that the Scorching mechanic reads at match start. Loaded from "tuning/fire.json". Immutable. Durations are Fix64 seconds.</summary>
    public sealed class FireTuning
    {
        /// <summary>Data-root-relative path of the file this class is read from.</summary>
        public const string FilePath = "tuning/fire.json";

        /// <summary>Units whose shots scorch the ground they strike. Unit: list of unit IDs, ordinal order of the file. Range: 0 to 8 distinct mobile armed units (speed above 0, footprint 0) of a faction whose mechanic_id is scorching (checked by <see cref="CheckReferences"/>). Source: fire_faction.md 2.7 (Q-4); placeholder.</summary>
        public IReadOnlyList<string> ScorchUnits { get; }

        /// <summary>Radius of the scorched patch around the struck tile. Unit: tiles, Chebyshev (0 = the struck tile only). Range: 0 to 2. Source: fire_faction.md 2.7 (Q-6); placeholder.</summary>
        public int ScorchRadiusTiles { get; }

        /// <summary>How long a scorched tile stays scorched before it fades. Unit: seconds. Range: 1 to 60. Source: fire_faction.md 2.7 (Q-6); placeholder.</summary>
        public Fix64 ScorchDurationSeconds { get; }

        /// <summary>Speed multiplier for enemy ground and water units on a tile this team scorched. Unit: multiplier of base speed. Range: 0.1 to 1. Source: fire_faction.md 2.7 (FD2); placeholder.</summary>
        public Fix64 ScorchEnemySpeedMultiplier { get; }

        /// <summary>Health lost at each burn application, ignoring armour. Unit: health points per application. Range: 0 to 50. Source: fire_faction.md 2.7 (FD2); placeholder.</summary>
        public Fix64 ScorchBurnDamage { get; }

        /// <summary>Time between two burn applications. Unit: seconds. Range: 0.05 to 10. Source: fire_faction.md 2.7; placeholder.</summary>
        public Fix64 ScorchBurnIntervalSeconds { get; }

        /// <summary>Health below which burn never takes a unit (burn cannot kill). Unit: health points. Range: 1 to 1000. Source: fire_faction.md 2.7 (Q-5); placeholder.</summary>
        public Fix64 ScorchBurnMinHealth { get; }

        /// <summary>Whether scorching boils water on the tile. Unit: boolean. Range: true or false. Source: fire_faction.md 2.7 (FD4).</summary>
        public bool ScorchBoilsWater { get; }

        /// <summary>Depth a boiled deep tile is left with. Unit: depth units. Range: above 0, below terrain.json deep_water_depth_threshold, a whole multiple of 1/256 (checked by <see cref="CheckReferences"/>). Source: fire_faction.md 2.7 (Q-7); placeholder.</summary>
        public Fix64 ScorchBoilDeepRemainingDepth { get; }

        /// <summary>Depth boiled off each eligible wet cardinal neighbour of a struck flood source, at every scorch radius; 0 switches the source rule off. Unit: depth units (1.0 = one tile of water height), a whole multiple of 1/256. Range: 0 to 1.0. Source: developer's decision 15 Dec 2026; placeholder.</summary>
        public Fix64 ScorchSourceBoilDepthPerHit { get; }

        /// <summary>Name of the Scorching mechanic shown to players. Unit: text. Range: 1 to 40 characters. Source: fire_faction.md 2.7 (FD1).</summary>
        public string ScorchDisplayName { get; }

        /// <summary>One-line description of Scorching shown to players. Unit: text. Range: 1 to 200 characters. Source: fire_faction.md 2.7; placeholder.</summary>
        public string ScorchDescription { get; }

        /// <summary>Units that can cast Burnout. Unit: list of unit IDs, ordinal order of the file. Range: 0 to 8 distinct mobile armed non-worker non-HQ units of a faction whose mechanic_id is scorching (checked by <see cref="CheckReferences"/>). Source: fire_faction.md 2b.7 (P-008); placeholder.</summary>
        public IReadOnlyList<string> BurnoutUnits { get; }

        /// <summary>Share of the unit's maximum health that Burnout costs at the cast. Unit: fraction of maximum health. Range: 0.05 to 0.9. Source: fire_faction.md 2b.7 (P-008); placeholder.</summary>
        public Fix64 BurnoutHealthCostFraction { get; }

        /// <summary>How long the Burnout burst lasts. Unit: seconds. Range: 1 to 30. Source: fire_faction.md 2b.7 (P-008); placeholder.</summary>
        public Fix64 BurnoutDurationSeconds { get; }

        /// <summary>Time from a cast until the same unit can cast again. Unit: seconds, counted from the cast. Range: <see cref="BurnoutDurationSeconds"/> to 300. Source: fire_faction.md 2b.7 (P-008); placeholder.</summary>
        public Fix64 BurnoutCooldownSeconds { get; }

        /// <summary>Speed multiplier of a burning unit. Unit: multiplier of base speed. Range: 1 to 3. Source: fire_faction.md 2b.7 (P-008); placeholder.</summary>
        public Fix64 BurnoutSpeedMultiplier { get; }

        /// <summary>Multiplier of the outgoing damage of a burning unit's shots. Unit: multiplier of damage. Range: 1 to 4. Source: fire_faction.md 2b.7 (P-008); placeholder.</summary>
        public Fix64 BurnoutDamageMultiplier { get; }

        /// <summary>Damage type whose hit on a burning Fire unit ends its burst at once. Unit: damage type name. Range: empty text (off) or a name in damage_types of combat.json (checked by <see cref="CheckReferences"/>). Source: P-012 option A; placeholder.</summary>
        public string BurnoutDousedByDamageType { get; }

        /// <summary>Name of the Burnout ability shown to players. Unit: text. Range: 1 to 40 characters. Source: fire_faction.md 2b.7 (FD1).</summary>
        public string BurnoutDisplayName { get; }

        /// <summary>One-line description of Burnout shown to players. Unit: text. Range: 1 to 200 characters. Source: fire_faction.md 2b.7 (P-008); placeholder.</summary>
        public string BurnoutDescription { get; }

        /// <summary>Reads and validates every key of the file. Unknown keys, missing keys, wrong types and out-of-range values throw <see cref="DataValidationException"/> naming the file and key.</summary>
        /// <param name="root">The parsed file (root must be an object).</param>
        public FireTuning(JsonValue root)
        {
            root.RejectUnknownKeys("scorch_units", "scorch_radius_tiles", "scorch_duration_seconds", "scorch_enemy_speed_multiplier", "scorch_burn_damage",
                "scorch_burn_interval_seconds", "scorch_burn_min_health", "scorch_boils_water", "scorch_boil_deep_remaining_depth", "scorch_source_boil_depth_per_hit", "scorch_display_name", "scorch_description",
                "burnout_units", "burnout_health_cost_fraction", "burnout_duration_seconds", "burnout_cooldown_seconds", "burnout_speed_multiplier",
                "burnout_damage_multiplier", "burnout_doused_by_damage_type", "burnout_display_name", "burnout_description");
            ScorchUnits = EarthTuning.ReadIdList(root, "scorch_units");
            ScorchRadiusTiles = root.RequireInt("scorch_radius_tiles", 0, 2);
            ScorchDurationSeconds = root.RequireFix64("scorch_duration_seconds", "1", "60");
            ScorchEnemySpeedMultiplier = root.RequireFix64("scorch_enemy_speed_multiplier", "0.1", "1");
            ScorchBurnDamage = root.RequireFix64("scorch_burn_damage", "0", "50");
            ScorchBurnIntervalSeconds = root.RequireFix64("scorch_burn_interval_seconds", "0.05", "10");
            ScorchBurnMinHealth = root.RequireFix64("scorch_burn_min_health", "1", "1000");
            ScorchBoilsWater = root.RequireBool("scorch_boils_water");
            // Largest depth any tuning could allow here; the real bound (the deep-water threshold) is checked in CheckReferences. Unit: depth units.
            ScorchBoilDeepRemainingDepth = root.RequireFix64("scorch_boil_deep_remaining_depth", "0.00390625", "10");
            ScorchSourceBoilDepthPerHit = root.RequireFix64("scorch_source_boil_depth_per_hit", "0", "1");
            // The depth times 256; a non-zero fraction in its low 32 bits means the depth is not a whole number of 1/256 (the flood's drop size).
            if (((ScorchSourceBoilDepthPerHit * Fix64.FromInt(256)).Raw & (Fix64.One.Raw - 1L)) != 0L)
            {
                throw root.Require("scorch_source_boil_depth_per_hit").Fail("must be a whole multiple of 1/256 (the flood's drop size); " + ScorchSourceBoilDepthPerHit + " is not");
            }
            ScorchDisplayName = EarthTuning.ReadText(root, "scorch_display_name", 40);
            ScorchDescription = EarthTuning.ReadText(root, "scorch_description", 200);
            BurnoutUnits = EarthTuning.ReadIdList(root, "burnout_units");
            BurnoutHealthCostFraction = root.RequireFix64("burnout_health_cost_fraction", "0.05", "0.9");
            BurnoutDurationSeconds = root.RequireFix64("burnout_duration_seconds", "1", "30");
            BurnoutCooldownSeconds = root.RequireFix64("burnout_cooldown_seconds", "1", "300");
            BurnoutSpeedMultiplier = root.RequireFix64("burnout_speed_multiplier", "1", "3");
            BurnoutDamageMultiplier = root.RequireFix64("burnout_damage_multiplier", "1", "4");
            BurnoutDousedByDamageType = root.RequireString("burnout_doused_by_damage_type");
            BurnoutDisplayName = EarthTuning.ReadText(root, "burnout_display_name", 40);
            BurnoutDescription = EarthTuning.ReadText(root, "burnout_description", 200);
            if (BurnoutCooldownSeconds < BurnoutDurationSeconds)
            {
                throw root.Require("burnout_cooldown_seconds").Fail("must be at least burnout_duration_seconds (" + BurnoutDurationSeconds + ")");
            }
        }

        /// <summary>
        /// Cross-checks the lists and the boil depth against the loaded content (fire_faction.md 2.7 and 2b.7): every listed ID is a mobile armed unit (speed above 0, footprint 0, a weapon)
        /// of a faction whose mechanic_id is "scorching"; a Burnout unit is also neither an HQ nor a worker; the douse damage type is empty or a damage type of the combat tuning; the boil depth is below the deep-water threshold and a whole multiple of 1/256.
        /// Throws <see cref="DataValidationException"/> naming the file and key.
        /// </summary>
        /// <param name="content">The catalog with every unit and faction loaded.</param>
        /// <param name="terrain">The terrain tuning, for the deep-water threshold.</param>
        /// <param name="combat">The combat tuning, for the damage type names.</param>
        /// <param name="filePath">Data-root-relative path of the tuning file, for messages. Range: normally <see cref="FilePath"/>.</param>
        public void CheckReferences(ContentCatalog content, TerrainTuning terrain, CombatTuning combat, string filePath)
        {
            foreach (string id in ScorchUnits)
            {
                RequireMobileArmedFireUnit(content, filePath, "scorch_units", id);
            }
            foreach (string id in BurnoutUnits)
            {
                // The listed unit, already known to be mobile, armed and of a scorching faction.
                UnitDefinition unit = RequireMobileArmedFireUnit(content, filePath, "burnout_units", id);
                if (unit.Hq != null)
                {
                    throw new DataValidationException(filePath, "burnout_units", "names '" + id + "', which is an HQ; Burnout is for combat units");
                }
                if (unit.Economy.CanGather)
                {
                    throw new DataValidationException(filePath, "burnout_units", "names '" + id + "', which can gather; Burnout is for combat units, not workers");
                }
            }
            if (BurnoutDousedByDamageType.Length > 0 && !System.Linq.Enumerable.Contains(combat.DamageTypes, BurnoutDousedByDamageType))
            {
                throw new DataValidationException(filePath, "burnout_doused_by_damage_type", "must be empty or one of the damage types of " + CombatTuning.FilePath + " (found \"" + BurnoutDousedByDamageType + "\")");
            }
            if (ScorchBoilDeepRemainingDepth >= terrain.DeepWaterDepthThreshold)
            {
                throw new DataValidationException(filePath, "scorch_boil_deep_remaining_depth", "must be below deep_water_depth_threshold (" + terrain.DeepWaterDepthThreshold + ") in " + TerrainTuning.FilePath);
            }
            // The depth times 256, whose low 32 bits are the fraction; a non-zero fraction means the depth is not a whole number of 1/256 (the flood's drop size).
            Fix64 scaled = ScorchBoilDeepRemainingDepth * Fix64.FromInt(256);
            if ((scaled.Raw & (Fix64.One.Raw - 1L)) != 0L)
            {
                throw new DataValidationException(filePath, "scorch_boil_deep_remaining_depth", "must be a whole multiple of 1/256 (the flood's drop size); " + ScorchBoilDeepRemainingDepth + " is not");
            }
        }

        /// <summary>Looks a unit up and checks it is mobile (speed above 0, footprint 0), armed, and of a faction that runs the Scorching mechanic; throws a file-and-key error otherwise.</summary>
        /// <param name="content">The catalog.</param>
        /// <param name="filePath">Tuning file path for messages.</param>
        /// <param name="key">The list the ID came from, for messages.</param>
        /// <param name="id">Unit ID to look up.</param>
        private static UnitDefinition RequireMobileArmedFireUnit(ContentCatalog content, string filePath, string key, string id)
        {
            if (!content.Units.TryGetValue(id, out UnitDefinition? unit))
            {
                throw new DataValidationException(filePath, key, "names the unit '" + id + "', which has no file in units/");
            }
            if (!content.Factions.TryGetValue(unit.FactionId, out FactionDefinition? faction)
                || !string.Equals(faction.MechanicId, ScorchingMechanic.MechanicId, System.StringComparison.Ordinal))
            {
                throw new DataValidationException(filePath, key, "names '" + id + "', whose faction does not use the '" + ScorchingMechanic.MechanicId + "' mechanic");
            }
            if (unit.SpeedTilesPerSecond <= Fix64.Zero || unit.Economy.FootprintTiles != 0)
            {
                throw new DataValidationException(filePath, key, "names '" + id + "', which is not a mobile unit (speed above 0, footprint 0)");
            }
            if (unit.Weapon == null)
            {
                throw new DataValidationException(filePath, key, "names '" + id + "', which has no weapon");
            }
            return unit;
        }
    }
}
