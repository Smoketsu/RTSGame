// rts/src/Sim/Factions/Water/FloodMath.cs
// The flooding maths' names for the drop (one 256th of a depth unit) and its conversions to and from Fix64 depth. Part of
// Rts.Sim.Factions.Water (spec: rts/docs/specs/flooding.md section 3). The conversions themselves live in the core class
// Rts.Sim.Terrain.WaterDrops so that Fire can use them without referencing this faction (developer's decision 15 Dec 2026, D3);
// this class only forwards, so existing Water code and tests keep their names.
using Rts.Sim.Core;
using Rts.Sim.Terrain;

namespace Rts.Sim.Factions.Water
{
    /// <summary>Drops (integer water volume) and depth (Fix64) conversions; forwards to <see cref="WaterDrops"/>.</summary>
    public static class FloodMath
    {
        /// <summary>Drops in one depth unit. Unit: drops per depth unit. Range: fixed 256 (equal to <see cref="WaterDrops.PerDepthUnit"/>).</summary>
        public const int DropsPerDepthUnit = WaterDrops.PerDepthUnit;

        /// <summary>Whole drops in a depth, rounding down. Unit: drops. Range: 0 upward for non-negative depths.</summary>
        /// <param name="depth">A depth. Unit: depth units. Range: 0 to max_water_depth.</param>
        public static int ToDrops(Fix64 depth) => WaterDrops.ToDrops(depth);

        /// <summary>The exact depth of a whole number of drops. Unit: depth units. Range: 0 to max_water_depth.</summary>
        /// <param name="drops">Water volume. Unit: drops. Range: 0 to the per-tile cap (max_water_depth times 256).</param>
        public static Fix64 ToDepth(int drops) => WaterDrops.ToDepth(drops);

        /// <summary>A depth that is a multiple of 1/256 as drops. Unit: drops. Range: 0 upward.</summary>
        /// <param name="depth">A depth validated as a multiple of 1/256. Unit: depth units.</param>
        public static int RoundToDrops(Fix64 depth) => WaterDrops.RoundToDrops(depth);
    }
}
