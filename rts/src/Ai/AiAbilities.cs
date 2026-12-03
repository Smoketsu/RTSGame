// rts/src/Ai/AiAbilities.cs
// Pure target choosers for the casts of the skirmish AI (rts/docs/specs/ai_mechanic_use.md package P1): ChooseGrounding picks the Downdraft
// centre (M1) and ChooseWave picks the wave direction (M2.3), both from the AiWorldView only (own caster, visible enemies, public map size
// and the wave strip size), so they cannot see through the fog. Part of Rts.Ai; read by the rules CG and CW in AiBrain. Fix64 and integers only,
// enemies walked in ascending ID order, distances compared squared, ties to the lower ID or direction index. Changes nothing.
// rts/docs/specs/ai_earth_abilities.md: rule AB (AiBrainAbilities.cs) reuses ChooseGrounding for the Gravity Spire; ChooseRaise (package A3, rule RG) picks the Raise Ground patch and
// RecastPrice (package A4, rule RC) is the Sim's recast price formula, both pure and from the AiWorldView only.
using System;
using System.Collections.Generic;
using Rts.Sim.Core;
using Rts.Sim.Terrain;
using Rts.Sim.Units;

namespace Rts.Ai
{
    /// <summary>Downdraft and wave target choice. Stateless.</summary>
    public static class AiAbilities
    {
        /// <summary>
        /// Distance, along the wave direction, of the target point from the caster. The Sim's WaveDirection maps a straight offset (one axis more than
        /// twice the other) and a diagonal offset (equal axes) back to the direction step. Unit: tiles. Range: fixed at 4 (any value above 0 works).
        /// </summary>
        private const int WaveAimTiles = 4;

        /// <summary>
        /// The best Downdraft target for <paramref name="caster"/>: candidate points are the positions of visible enemy flyers within the ability range;
        /// a point scores the supply of every visible enemy flyer within the ability radius plus that flyer's own radius of it. Returns the best score
        /// (ties to the lower candidate entity ID), or 0 with <paramref name="target"/> at the caster when there is no candidate or no ability.
        /// </summary>
        /// <param name="view">What the AI may know this think.</param>
        /// <param name="caster">An own unit with a grounding ability.</param>
        /// <param name="target">The best centre. Unit: tiles. Range: inside the map; the caster's position when the score is 0.</param>
        public static int ChooseGrounding(AiWorldView view, AiUnitView caster, out FixVec2 target)
        {
            target = caster.Position;
            // The caster's ability; null when its type has none.
            GroundingAbilityDefinition? ability = caster.Definition.GroundingAbility;
            if (ability == null)
            {
                return 0;
            }
            // Squared ability range. Unit: squared tiles. Range: 0.25 to 1024.
            Fix64 rangeSquared = ability.RangeTiles * ability.RangeTiles;
            // Best score so far. Unit: supply. Range: 0 upward.
            int best = 0;
            // One candidate flyer, ascending ID.
            foreach (AiUnitView candidate in view.VisibleEnemies)
            {
                if (candidate.Layer != MovementLayer.Air || (candidate.Position - caster.Position).LengthSquared() > rangeSquared)
                {
                    continue;
                }
                // Supply caught by a pulse centred on this candidate. Unit: supply. Range: 0 upward.
                int score = 0;
                // One flyer tested against the pulse.
                foreach (AiUnitView flyer in view.VisibleEnemies)
                {
                    if (flyer.Layer != MovementLayer.Air)
                    {
                        continue;
                    }
                    // Largest centre distance that counts: pulse radius plus the flyer's own radius. Unit: tiles. Range: 0.5 upward.
                    Fix64 reach = ability.RadiusTiles + flyer.Definition.Radius;
                    if ((flyer.Position - candidate.Position).LengthSquared() <= reach * reach)
                    {
                        score += view.SupplyOf(flyer.Definition);
                    }
                }
                if (score > best)
                {
                    best = score;
                    target = candidate.Position;
                }
            }
            return best;
        }

        /// <summary>
        /// The best Raise Ground target for <paramref name="caster"/> (ai_earth_abilities.md 3.2 steps 3 to 5). Counted enemies are visible army units on Ground or Water with a weapon, not in
        /// <paramref name="covered"/>; one standing within Chebyshev raise radius of an own raise centre weighs 0; the weight is its supply, times the entry's home weight inside the home radius of any
        /// <paramref name="homes"/> point. A candidate is a counted enemy whose tile centre is within the raise range minus the margin of the caster; its score is the weight of every counted enemy
        /// within Chebyshev raise radius of its tile. Returns the best score (ties to the lower candidate ID), or 0 with <paramref name="target"/> at the caster when there is no candidate.
        /// </summary>
        /// <param name="view">What the AI may know this think.</param>
        /// <param name="caster">An own unit that can raise ground.</param>
        /// <param name="covered">Enemies already inside a patch raised this think. Range: any set of IDs.</param>
        /// <param name="ownRaises">Centre tile index of each own raise still standing to its expiry tick. Range: keys 0 to tile count - 1.</param>
        /// <param name="entry">The plan's raise keys.</param>
        /// <param name="homes">Positions of the own HQ and complete drop-offs. Unit: tiles. Range: inside the map.</param>
        /// <param name="target">The best patch centre, a tile centre. Unit: tiles. Range: inside the map; the caster's position when the score is 0.</param>
        public static Fix64 ChooseRaise(AiWorldView view, AiUnitView caster, ISet<EntityId> covered, SortedDictionary<int, int> ownRaises, AiRaiseUse entry,
            IReadOnlyList<FixVec2> homes, out FixVec2 target)
        {
            target = caster.Position;
            // Patch radius, Chebyshev. Unit: tiles. Range: 0 to 4.
            int radius = view.RaiseRadiusTiles;
            // Squared home radius. Unit: squared tiles. Range: 0 to 4096.
            Fix64 homeSquared = entry.HomeRadiusTiles * entry.HomeRadiusTiles;
            // Counted enemies, ascending ID, and their weights (same order). Unit: supply (weighted). Range: 0 upward.
            List<AiUnitView> counted = new List<AiUnitView>();
            List<Fix64> weights = new List<Fix64>();
            // One visible enemy, ascending ID.
            foreach (AiUnitView foe in view.VisibleEnemies)
            {
                if (!IsRaiseCounted(view, foe) || covered.Contains(foe.Id))
                {
                    continue;
                }
                // True when the enemy already stands on own raised ground.
                bool raised = false;
                // One own raise: centre tile index to expiry tick.
                foreach (KeyValuePair<int, int> own in ownRaises)
                {
                    // Tile of the own raise centre. Unit: tiles. Range: on the map.
                    int ox = own.Key % view.Width;
                    int oy = own.Key / view.Width;
                    raised |= Math.Max(Math.Abs(foe.TileX - ox), Math.Abs(foe.TileY - oy)) <= radius;
                }
                // Weight of this enemy. Unit: supply (weighted). Range: 0 to 10 times its supply.
                Fix64 weight = Fix64.Zero;
                if (!raised)
                {
                    weight = Fix64.FromInt(view.SupplyOf(foe.Definition));
                    // One own home point (HQ or drop-off).
                    foreach (FixVec2 home in homes)
                    {
                        if ((foe.Position - home).LengthSquared() <= homeSquared)
                        {
                            weight *= entry.HomeWeight;
                            break;
                        }
                    }
                }
                counted.Add(foe);
                weights.Add(weight);
            }
            // Largest centre distance of a candidate from the caster: the raise range minus the margin, clamped to 0 so a margin above the range cannot square to a positive reach. Unit: tiles. Range: 0 to 16.
            Fix64 reach = Fix64.Max(Fix64.Zero, view.RaiseRangeTiles - entry.RangeMarginTiles);
            // Best score so far. Unit: supply (weighted). Range: 0 upward.
            Fix64 best = Fix64.Zero;
            // Index of the candidate, ascending ID.
            for (int c = 0; c < counted.Count; c++)
            {
                // Centre of the candidate's tile. Unit: tiles.
                FixVec2 centre = view.CentreOf(counted[c].TileX, counted[c].TileY);
                if ((centre - caster.Position).LengthSquared() > reach * reach)
                {
                    continue;
                }
                // Weight inside the patch around this candidate. Unit: supply (weighted). Range: 0 upward.
                Fix64 score = Fix64.Zero;
                // Index of an enemy tested against the patch.
                for (int f = 0; f < counted.Count; f++)
                {
                    if (Math.Max(Math.Abs(counted[f].TileX - counted[c].TileX), Math.Abs(counted[f].TileY - counted[c].TileY)) <= radius)
                    {
                        score += weights[f];
                    }
                }
                if (score > best)
                {
                    best = score;
                    target = centre;
                }
            }
            return best;
        }

        /// <summary>
        /// Rule BU (fire_faction.md F4.3): true when <paramref name="caster"/> should cast Burnout now. The caster has the ability (BurnoutHealthCost above 0), a weapon and is complete;
        /// it keeps at least min_health_after_fraction of its maximum health after paying (never suicidal); and the visible enemy army units it can shoot within weapon range plus
        /// engage_extra_tiles weigh at least min_enemy_supply. Cooldown and falling back are checked by the caller.
        /// </summary>
        /// <param name="view">What the AI may know this think.</param>
        /// <param name="caster">An own unit.</param>
        /// <param name="use">The plan's burnout keys.</param>
        public static bool ChooseBurnout(AiWorldView view, AiUnitView caster, AiBurnoutUse use)
        {
            if (caster.BurnoutHealthCost <= Fix64.Zero || caster.Definition.Weapon == null || caster.IsUnderConstruction)
            {
                return false;
            }
            if (caster.Health - caster.BurnoutHealthCost < use.MinHealthAfterFraction * caster.Definition.MaxHealth)
            {
                return false;
            }
            // Distance within which a foe counts: weapon range plus the extra. Unit: tiles. Range: 0.5 to 20.
            Fix64 reach = caster.Definition.Weapon.RangeTiles + use.EngageExtraTiles;
            // Supply of the foes the caster can shoot within reach. Unit: supply. Range: 0 upward.
            int score = 0;
            // One visible enemy, ascending ID.
            foreach (AiUnitView foe in view.VisibleEnemies)
            {
                if (foe.IsArmy && caster.Definition.Weapon.CanTarget(foe.Layer) && (foe.Position - caster.Position).LengthSquared() <= reach * reach)
                {
                    score += view.SupplyOf(foe.Definition);
                }
            }
            return score >= use.MinEnemySupply;
        }

        /// <summary>True for an enemy that rule RG counts: an army unit on Ground or Water with a weapon, standing on the map (Raise Ground slows no flyer).</summary>
        /// <param name="view">What the AI may know this think.</param>
        /// <param name="foe">A visible enemy unit.</param>
        public static bool IsRaiseCounted(AiWorldView view, AiUnitView foe)
        {
            return foe.IsArmy && foe.Layer != MovementLayer.Air && foe.Definition.Weapon != null && view.Contains(foe.TileX, foe.TileY);
        }

        /// <summary>
        /// Price of one recast in one resource, the Sim's formula (RecastUnitCommand.Pay): the floor of the target's cost times the fee fraction, plus the upward cost difference when the switch is on.
        /// </summary>
        /// <param name="intoCost">Cost of the target unit in this resource. Unit: resource units. Range: 0 to 100000.</param>
        /// <param name="fromCost">Cost of the old unit in this resource. Unit: resource units. Range: 0 to 100000.</param>
        /// <param name="fraction">Fee fraction (view.RecastCostFraction). Unit: fraction. Range: 0 to 1.</param>
        /// <param name="paysDifference">True when the upward cost difference is paid too (view.RecastPaysCostDifference).</param>
        public static int RecastPrice(int intoCost, int fromCost, Fix64 fraction, bool paysDifference)
        {
            return (Fix64.FromInt(intoCost) * fraction).FloorToInt() + (paysDifference ? Math.Max(0, intoCost - fromCost) : 0);
        }

        /// <summary>
        /// The tiles a wave covers (flooding.md section 5): s = 1..length along the direction (ux, uy), o = -(width - 1) / 2 .. (width - 1) / 2 across it,
        /// tile (cx + s ux - o uy, cy + s uy + o ux); tiles off the map are skipped.
        /// </summary>
        /// <param name="casterX">Caster tile column. Unit: tiles. Range: any.</param>
        /// <param name="casterY">Caster tile row. Unit: tiles. Range: any.</param>
        /// <param name="ux">Direction step in x. Unit: tile step. Range: -1, 0 or 1.</param>
        /// <param name="uy">Direction step in y. Unit: tile step. Range: -1, 0 or 1.</param>
        /// <param name="length">Strip length. Unit: tiles. Range: 1 to 20.</param>
        /// <param name="width">Strip width. Unit: tiles. Range: 1 to 9, odd.</param>
        /// <param name="mapWidth">Map width, to skip off-map tiles. Unit: tiles. Range: 8 to 1024.</param>
        /// <param name="mapHeight">Map height. Unit: tiles. Range: 8 to 1024.</param>
        public static SortedSet<int> WaveTiles(int casterX, int casterY, int ux, int uy, int length, int width, int mapWidth, int mapHeight)
        {
            // Covered tile indices (y * mapWidth + x), ascending.
            SortedSet<int> tiles = new SortedSet<int>();
            // Half the width, rounded down. Unit: tiles. Range: 0 to 4.
            int half = (width - 1) / 2;
            // Distance along the direction. Unit: tiles. Range: 1 to length.
            for (int s = 1; s <= length; s++)
            {
                // Offset across the direction, left negative. Unit: tiles. Range: -half to half.
                for (int o = -half; o <= half; o++)
                {
                    // Tile column of the covered tile at distance s along and offset o across. Unit: tiles. Range: any, kept only inside the map.
                    int x = casterX + s * ux - o * uy;
                    // Tile row of the same covered tile. Unit: tiles. Range: any, kept only inside the map.
                    int y = casterY + s * uy + o * ux;
                    if (x >= 0 && y >= 0 && x < mapWidth && y < mapHeight)
                    {
                        tiles.Add(y * mapWidth + x);
                    }
                }
            }
            return tiles;
        }

        /// <summary>
        /// The best wave direction for <paramref name="caster"/>: for each of the eight directions of <see cref="TerrainGrid.NeighbourDx"/> order, the
        /// supply of visible enemy army units that are not flyers, have a weapon and stand in the strip (with <paramref name="meleeOnly"/>, only those
        /// whose weapon range is at most <paramref name="meleeRange"/>). Best score; ties to the lower direction index. The target is
        /// 4 tiles from the caster along the best direction. Returns 0 when nothing is in any strip.
        /// </summary>
        /// <param name="view">What the AI may know this think.</param>
        /// <param name="caster">An own wave caster.</param>
        /// <param name="meleeOnly">True for the melee aim.</param>
        /// <param name="meleeRange">Weapon range at or below which a unit is melee. Unit: tiles. Range: 0.5 to 3.</param>
        /// <param name="target">Point that gives the best direction. Unit: tiles. Range: caster position plus 4 tiles in each axis of the direction.</param>
        public static Fix64 ChooseWave(AiWorldView view, AiUnitView caster, bool meleeOnly, Fix64 meleeRange, out FixVec2 target)
        {
            target = caster.Position;
            // Best score so far. Unit: supply. Range: 0 upward.
            Fix64 best = Fix64.Zero;
            // Caster tile. Unit: tiles.
            int cx = caster.TileX;
            int cy = caster.TileY;
            // Direction index, 0 to 7.
            for (int d = 0; d < TerrainGrid.NeighbourDx.Length; d++)
            {
                // Direction steps. Unit: tile step.
                int ux = TerrainGrid.NeighbourDx[d];
                int uy = TerrainGrid.NeighbourDy[d];
                // The strip as tile indices on this map.
                SortedSet<int> strip = WaveTiles(cx, cy, ux, uy, view.WaveLengthTiles, view.WaveWidthTiles, view.Width, view.Height);
                // Supply in this strip. Unit: supply.
                Fix64 score = Fix64.Zero;
                // One visible enemy, ascending ID.
                foreach (AiUnitView foe in view.VisibleEnemies)
                {
                    if (!foe.IsArmy || foe.Layer == MovementLayer.Air || foe.Definition.Weapon == null)
                    {
                        continue;
                    }
                    if (meleeOnly && foe.Definition.Weapon.RangeTiles > meleeRange)
                    {
                        continue;
                    }
                    if (view.Contains(foe.TileX, foe.TileY) && strip.Contains(view.IndexOf(foe.TileX, foe.TileY)))
                    {
                        score += Fix64.FromInt(view.SupplyOf(foe.Definition));
                    }
                }
                if (score > best)
                {
                    best = score;
                    target = new FixVec2(caster.Position.X + Fix64.FromInt(WaveAimTiles * ux), caster.Position.Y + Fix64.FromInt(WaveAimTiles * uy));
                }
            }
            return best;
        }
    }
}
