// rts/src/Sim/Factions/Water/FloodRules.cs
// The pure integer rules of flooding over a FloodField: where a team's water is accepted, the downhill redistribution
// passes (lower terrain first, then N, E, S, W; cliff steps are reported to an optional observer, ramp steps are not), tide
// retreat toward the sources, displacement off a tile that became a footprint (Displace), the routing of water off raised
// ground through the raised patch to its outer rim and split over the outlets of the lowest ground level (RouteRaised,
// developer's decision 15 Dec 2026, D1), the no-flood mask around enemy anchors and the release tile of a source (same height
// as the source preferred, D6). Part of Rts.Sim.Factions.Water (spec: rts/docs/specs/flooding.md sections 4 and 6; earth_faction.md
// 2.4 and G-4). Everything is integers (drops, tiles, ticks): no floating point, no random numbers, tiles always visited in
// ascending index order and neighbours in the order N, E, S, W, and every tie is broken by (ground height level, tile index),
// never by search discovery order, so the same field gives the same result on every machine.
using System;
using System.Collections.Generic;

namespace Rts.Sim.Factions.Water
{
    /// <summary>Static flood rules over a <see cref="FloodField"/>.</summary>
    public static class FloodRules
    {
        /// <summary>
        /// Divisor of the level difference in one redistribution step: 4 neighbours plus the tile itself, so a tile never gives
        /// away more than it can level with all four neighbours (no overshoot). Range: fixed 5.
        /// </summary>
        public const int FlowDivisor = 5;

        /// <summary>
        /// True when team <paramref name="team"/>'s water may be put on tile <paramref name="tile"/>: on the map, no wall, no
        /// footprint, outside the team's no-flood mask, and the tile holds no other team's water (water pending from this pass
        /// counts as the owner).
        /// </summary>
        /// <param name="field">The working field.</param>
        /// <param name="tile">Candidate tile index, or -1 for off the map (always false).</param>
        /// <param name="team">The water's team. Range: 0 to 254.</param>
        /// <param name="pending">Owners claimed so far in the current redistribution pass per tile, or null outside a pass.</param>
        public static bool Accepts(FloodField field, int tile, int team, int[]? pending)
        {
            if (tile < 0 || field.Wall[tile] || field.Footprint[tile] || field.IsNoFlood(team, tile))
            {
                return false;
            }
            // Team that holds or has claimed the tile, or NoTeam.
            int owner = field.Team[tile];
            if (owner == FloodField.NoTeam && pending != null)
            {
                owner = pending[tile];
            }
            return owner == FloodField.NoTeam || owner == team;
        }

        /// <summary>Free space on a tile. Unit: drops. Range: 0 to MaxDrops.</summary>
        public static int Room(FloodField field, int tile)
        {
            return field.MaxDrops - field.Drops[tile];
        }

        /// <summary>
        /// Runs <paramref name="passes"/> Jacobi passes of downhill flow: every pass reads one snapshot of the levels and gives
        /// each water tile (ascending index) a share of one fifth of the level difference to each lower accepting neighbour
        /// (neighbours on lower terrain first, then the rest, N, E, S, W in each group), capped by the water it still holds and by the
        /// neighbour's room. Water crosses cliffs downward freely and climbs only when levels allow it. Total drops are conserved. A
        /// tile owned by nobody, or a wall, never gives. Ramp steps count as lower terrain for the order but are never reported.
        /// </summary>
        /// <param name="field">The working field; its Drops and Team arrays change.</param>
        /// <param name="passes">Number of passes. Unit: passes. Range: 1 to 16 (0 does nothing).</param>
        public static void Redistribute(FloodField field, int passes) => Redistribute(field, passes, null);

        /// <summary>Same solver with an optional observer that is told every transfer down a cliff (not a ramp step).</summary>
        /// <param name="field">The working field; its Drops and Team arrays change.</param>
        /// <param name="passes">Number of passes. Unit: passes. Range: 1 to 16 (0 does nothing).</param>
        /// <param name="spill">Called as (from tile, to tile, drops) for each transfer to lower ground that is a cliff step; null for none. Unit: tile index, tile index, drops (1 upward). It must not change the field.</param>
        public static void Redistribute(FloodField field, int passes, Action<int, int, int>? spill)
        {
            // Per-pass snapshot of every tile's level. Unit: drops.
            int[] level = new int[field.TileCount];
            // Net change of every tile in the current pass. Unit: drops.
            int[] delta = new int[field.TileCount];
            // Owner claimed on a dry tile in the current pass, NoTeam when unclaimed.
            int[] pending = new int[field.TileCount];
            // Pass counter. Unit: passes. Range: 0 to passes - 1.
            for (int pass = 0; pass < passes; pass++)
            {
                for (int i = 0; i < field.TileCount; i++)
                {
                    level[i] = field.Level(i);
                    delta[i] = 0;
                    pending[i] = FloodField.NoTeam;
                }
                for (int i = 0; i < field.TileCount; i++)
                {
                    if (field.Drops[i] == 0 || field.Wall[i] || field.Team[i] == FloodField.NoTeam)
                    {
                        continue;
                    }
                    // Owner of this tile's water and the part of it not yet given away this pass. Unit: drops.
                    int team = field.Team[i];
                    int remaining = field.Drops[i];
                    // Give the lower beds first claim on the available water. Both bands read the same snapshot and spend one
                    // shared budget. Band 0 is the neighbours on lower terrain, band 1 the others. Range: 0 or 1.
                    for (int band = 0; band < 2 && remaining > 0; band++)
                    {
                        // Direction counter in the order N, E, S, W.
                        for (int direction = 0; direction < 4; direction++)
                        {
                            // Neighbour index in that direction, -1 off the map.
                            int j = field.Neighbour(i, direction);
                            if (!Accepts(field, j, team, pending))
                            {
                                continue;
                            }
                            // True when the neighbour stands on lower terrain (band 0 serves those first).
                            bool drop = field.LayerHeight[j] < field.LayerHeight[i];
                            if (drop != (band == 0))
                            {
                                continue;
                            }
                            // Level difference to the neighbour. Unit: drops. Positive means downhill.
                            int difference = level[i] - level[j];
                            if (difference <= 0)
                            {
                                continue;
                            }
                            // Drops to move: one fifth of the difference, at most what is left and what the neighbour can still take.
                            int amount = Math.Min(difference / FlowDivisor, Math.Min(remaining, field.MaxDrops - field.Drops[j] - delta[j]));
                            if (amount <= 0)
                            {
                                continue;
                            }
                            remaining -= amount;
                            delta[i] -= amount;
                            delta[j] += amount;
                            if (drop && field.IsCliffStep(i, j))
                            {
                                spill?.Invoke(i, j, amount);
                            }
                            if (field.Team[j] == FloodField.NoTeam && pending[j] == FloodField.NoTeam)
                            {
                                pending[j] = team;
                            }
                        }
                    }
                }
                for (int i = 0; i < field.TileCount; i++)
                {
                    field.Drops[i] += delta[i];
                    if (pending[i] != FloodField.NoTeam && field.Team[i] == FloodField.NoTeam)
                    {
                        field.Team[i] = pending[i];
                    }
                    if (field.Drops[i] == 0)
                    {
                        field.Team[i] = FloodField.NoTeam;
                    }
                }
            }
        }

        /// <summary>
        /// Takes <paramref name="amount"/> drops of team <paramref name="team"/>'s water away, farthest from the sources first:
        /// a breadth-first search (N, E, S, W) from the seed tiles over that team's water tiles gives each a distance;
        /// tiles are drained in order of distance descending then index descending. Tiles the search never reaches count as
        /// infinitely far. A drained tile becomes dry and unowned.
        /// </summary>
        /// <param name="field">The working field.</param>
        /// <param name="team">The team whose water retreats. Range: 0 to 254.</param>
        /// <param name="amount">Drops to remove. Unit: drops. Range: 0 upward.</param>
        /// <param name="seeds">Release tiles of the team's sources (any order, duplicates allowed); empty when the team has none.</param>
        /// <returns>The drops actually removed. Unit: drops. Range: 0 to amount.</returns>
        public static int Retreat(FloodField field, int team, int amount, IReadOnlyList<int> seeds)
        {
            if (amount <= 0)
            {
                return 0;
            }
            // Breadth-first distance from the nearest seed per tile; int.MaxValue marks unreached tiles.
            int[] distance = new int[field.TileCount];
            for (int i = 0; i < field.TileCount; i++)
            {
                distance[i] = int.MaxValue;
            }
            // Seed tiles, ascending and without duplicates, so the search order never depends on the caller's list order.
            List<int> ordered = new List<int>(seeds);
            ordered.Sort();
            // First-in first-out queue of tiles to expand, as an array with a read and a write position.
            int[] queue = new int[field.TileCount];
            int head = 0;
            int tail = 0;
            foreach (int seed in ordered)
            {
                if (seed >= 0 && seed < field.TileCount && distance[seed] == int.MaxValue)
                {
                    distance[seed] = 0;
                    queue[tail++] = seed;
                }
            }
            while (head < tail)
            {
                // Tile being expanded.
                int current = queue[head++];
                for (int direction = 0; direction < 4; direction++)
                {
                    // Neighbour in that direction; only the retreating team's water tiles are walked through.
                    int next = field.Neighbour(current, direction);
                    if (next >= 0 && distance[next] == int.MaxValue && field.Team[next] == team)
                    {
                        distance[next] = distance[current] + 1;
                        queue[tail++] = next;
                    }
                }
            }
            // The team's water tiles in drain order: farthest first, then the higher index first.
            List<int> tiles = new List<int>();
            for (int i = 0; i < field.TileCount; i++)
            {
                if (field.Team[i] == team && field.Drops[i] > 0)
                {
                    tiles.Add(i);
                }
            }
            tiles.Sort((a, b) =>
            {
                if (distance[a] != distance[b])
                {
                    return distance[a] > distance[b] ? -1 : 1;
                }
                return b.CompareTo(a);
            });
            // Drops still to remove. Unit: drops.
            int left = amount;
            foreach (int tile in tiles)
            {
                if (left == 0)
                {
                    break;
                }
                // Drops taken from this tile.
                int take = Math.Min(field.Drops[tile], left);
                field.Drops[tile] -= take;
                left -= take;
                if (field.Drops[tile] == 0)
                {
                    field.Team[tile] = FloodField.NoTeam;
                }
            }
            return amount - left;
        }

        /// <summary>
        /// Moves the water off a raised tile (developer's decision 15 Dec 2026, D1). A breadth-first search (N, E, S, W) from the tile through
        /// contiguous raised tiles finds the outlets: non-raised tiles next to the patch that accept the team's water and have room. The tile
        /// ends dry and unowned. Its drops go to the outlets on the lowest ground height level that has room, divided equally (integer
        /// division) with the remainder handed out one drop at a time in ascending tile index; an outlet never gets more than its room, and
        /// what it cannot take is divided again among the outlets of that level that still have room; a full level passes the rest to
        /// the next higher level. Outlets are ordered only by (ground height level, tile index), never by discovery order. The search does
        /// not enter walls, tiles in the team's no-flood mask or tiles holding another team's water. A tile inside its own team's no-flood
        /// mask is routed like any other (the footprint rule comes before the no-flood rule, as before this change).
        /// </summary>
        /// <param name="field">The working field.</param>
        /// <param name="tile">The raised tile to clear. Unit: tile index. Range: 0 to TileCount - 1.</param>
        /// <param name="raised">True for a tile of raised ground (the patch is the raised tiles connected to <paramref name="tile"/>).</param>
        /// <returns>The drops no outlet could take, removed from the map. Unit: drops. Range: 0 to the tile's water.</returns>
        public static int RouteRaised(FloodField field, int tile, Func<int, bool> raised)
        {
            // Water on the tile and its owner; the tile is emptied at once.
            int drops = field.Drops[tile];
            int team = field.Team[tile];
            field.Drops[tile] = 0;
            field.Team[tile] = FloodField.NoTeam;
            if (drops <= 0 || team == FloodField.NoTeam || field.Wall[tile])
            {
                return drops;
            }
            // Tiles of the patch still to expand, first in first out. Unit: tile indices.
            Queue<int> queue = new Queue<int>();
            // Tiles already looked at (membership test only, never iterated). Unit: tile indices.
            HashSet<int> seen = new HashSet<int> { tile };
            // Outlets found, in discovery order until sorted below. Unit: tile indices.
            List<int> rim = new List<int>();
            queue.Enqueue(tile);
            while (queue.Count > 0)
            {
                // Patch tile being expanded.
                int cell = queue.Dequeue();
                // Direction counter in the order N, E, S, W.
                for (int direction = 0; direction < 4; direction++)
                {
                    // Neighbour in that direction, -1 off the map.
                    int j = field.Neighbour(cell, direction);
                    if (j < 0 || !seen.Add(j) || field.Wall[j] || field.IsNoFlood(team, j))
                    {
                        continue;
                    }
                    if (field.Team[j] != FloodField.NoTeam && field.Team[j] != team)
                    {
                        continue;
                    }
                    if (raised(j))
                    {
                        queue.Enqueue(j);
                    }
                    else if (Accepts(field, j, team, null) && Room(field, j) > 0)
                    {
                        rim.Add(j);
                    }
                }
            }
            // Order by ground height level, then tile index: the result never depends on the search order.
            rim.Sort((a, b) => field.LayerHeight[a] != field.LayerHeight[b] ? field.LayerHeight[a].CompareTo(field.LayerHeight[b]) : a.CompareTo(b));
            // First outlet of the level being filled. Unit: position in rim. Range: 0 to rim.Count.
            int start = 0;
            while (drops > 0 && start < rim.Count)
            {
                // One past the last outlet of this ground height level. Unit: position in rim. Range: start + 1 to rim.Count.
                int end = start + 1;
                while (end < rim.Count && field.LayerHeight[rim[end]] == field.LayerHeight[rim[start]])
                {
                    end++;
                }
                // True when the last round moved at least one drop (a round that moves nothing ends the level); the loop divides again among the
                // level's outlets that still have room until the drops or the room run out.
                bool gave = true;
                while (drops > 0 && gave)
                {
                    // Outlets of this level with room left, ascending tile index.
                    List<int> open = new List<int>();
                    // k: position in rim of the outlet being tested. Range: start to end - 1.
                    for (int k = start; k < end; k++)
                    {
                        if (Room(field, rim[k]) > 0)
                        {
                            open.Add(rim[k]);
                        }
                    }
                    // Equal share and remainder of this round. Unit: drops. Range: share 0 to drops, remainder 0 to open.Count - 1.
                    int share = open.Count == 0 ? 0 : drops / open.Count;
                    int remainder = open.Count == 0 ? 0 : drops % open.Count;
                    gave = false;
                    // k: position in open of the outlet being served. Range: 0 to open.Count - 1.
                    for (int k = 0; k < open.Count; k++)
                    {
                        // Drops this outlet takes now: its share (one more for the first remainder outlets), capped by its room.
                        int moved = Math.Min(share + (k < remainder ? 1 : 0), Room(field, open[k]));
                        if (moved <= 0)
                        {
                            continue;
                        }
                        field.Drops[open[k]] += moved;
                        field.Team[open[k]] = team;
                        drops -= moved;
                        gave = true;
                    }
                }
                start = end;
            }
            return drops;
        }

        /// <summary>
        /// Moves the water off a tile that may no longer hold it (a building footprint; raised ground uses RouteRaised): to the accepting
        /// neighbour with the lowest level (ties to the earlier of N, E, S, W), as much as fits there; whatever does not fit,
        /// or all of it when no neighbour accepts, is removed. The tile ends dry and unowned.
        /// </summary>
        /// <param name="field">The working field.</param>
        /// <param name="tile">The tile index to clear.</param>
        /// <returns>The drops removed from the map (not moved). Unit: drops. Range: 0 to the tile's water.</returns>
        public static int Displace(FloodField field, int tile)
        {
            // The water on the tile and its owner.
            int drops = field.Drops[tile];
            int team = field.Team[tile];
            if (drops == 0)
            {
                field.Team[tile] = FloodField.NoTeam;
                return 0;
            }
            field.Drops[tile] = 0;
            field.Team[tile] = FloodField.NoTeam;
            if (team == FloodField.NoTeam)
            {
                return drops;
            }
            // Best target so far and its level; -1 while none qualifies.
            int best = -1;
            int bestLevel = 0;
            for (int direction = 0; direction < 4; direction++)
            {
                // Neighbour in that direction, -1 off the map.
                int j = field.Neighbour(tile, direction);
                if (!Accepts(field, j, team, null))
                {
                    continue;
                }
                // Level of the candidate; only a strictly lower one replaces the earlier choice.
                int level = field.Level(j);
                if (best < 0 || level < bestLevel)
                {
                    best = j;
                    bestLevel = level;
                }
            }
            if (best < 0)
            {
                return drops;
            }
            // Drops that fit on the target; the rest is removed.
            int moved = Math.Min(drops, Room(field, best));
            if (moved > 0)
            {
                field.Drops[best] += moved;
                if (field.Team[best] == FloodField.NoTeam)
                {
                    field.Team[best] = team;
                }
            }
            return drops - moved;
        }

        /// <summary>
        /// Marks every tile within <paramref name="gapTiles"/> Chebyshev tiles of any anchor tile: the tiles an enemy's water may
        /// not occupy. With a gap of 4 and an anchor at x = 12 the marked columns are 8 to 16 (four dry tiles between the
        /// water's edge and the anchor).
        /// </summary>
        /// <param name="width">Map width in tiles.</param>
        /// <param name="height">Map height in tiles.</param>
        /// <param name="anchors">Anchor tile indices (enemy drop-off footprints and enemy resource fields).</param>
        /// <param name="gapTiles">Whole tiles of dry gap. Unit: tiles. Range: 0 to 12.</param>
        public static bool[] NoFloodMask(int width, int height, IReadOnlyList<int> anchors, int gapTiles)
        {
            // Result mask, false everywhere at first.
            bool[] mask = new bool[width * height];
            foreach (int anchor in anchors)
            {
                // Anchor coordinates and the clamped square around them. Unit: tiles.
                int ax = anchor % width;
                int ay = anchor / width;
                int x0 = Math.Max(0, ax - gapTiles);
                int x1 = Math.Min(width - 1, ax + gapTiles);
                int y0 = Math.Max(0, ay - gapTiles);
                int y1 = Math.Min(height - 1, ay + gapTiles);
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        mask[y * width + x] = true;
                    }
                }
            }
            return mask;
        }

        /// <summary>
        /// The tile a source at <paramref name="tile"/> releases onto: rings of Chebyshev radius 0 up to <paramref name="radius"/> around it are
        /// searched in order (developer's decision 15 Dec 2026, D6). In each ring, in ascending tile index, the first tile that accepts the
        /// team's water AND stands at the same ground height as the source wins. When no ring tile at that height accepts, the ring's
        /// lowest-index accepting tile is used instead (the fallback), which can be UPHILL or downhill of the source (the search does not
        /// look at the direction). A ring with no accepting tile passes to the next ring. Returns -1 when no ring has one.
        /// </summary>
        /// <param name="field">The working field.</param>
        /// <param name="tile">The source's own tile. Unit: tile index.</param>
        /// <param name="team">The source owner's team. Range: 0 to 254.</param>
        /// <param name="radius">Largest ring. Unit: tiles. Range: 0 to 6.</param>
        /// <returns>The release tile index, or -1. Unit: tile index. Range: -1 or 0 to TileCount - 1.</returns>
        public static int Origin(FloodField field, int tile, int team, int radius)
        {
            // Source coordinates. Unit: tiles.
            int sx = tile % field.Width;
            int sy = tile / field.Width;
            // Ring being searched. Unit: tiles. Range: 0 to radius.
            for (int ring = 0; ring <= radius; ring++)
            {
                // Lowest-index accepting tile of this ring at another height, -1 while none. Unit: tile index.
                int fallback = -1;
                // Rows then columns, ascending, which is ascending tile index.
                for (int y = sy - ring; y <= sy + ring; y++)
                {
                    if (y < 0 || y >= field.Height)
                    {
                        continue;
                    }
                    for (int x = sx - ring; x <= sx + ring; x++)
                    {
                        if (x < 0 || x >= field.Width || Math.Max(Math.Abs(x - sx), Math.Abs(y - sy)) != ring)
                        {
                            continue;
                        }
                        // Candidate tile index.
                        int candidate = y * field.Width + x;
                        if (Accepts(field, candidate, team, null))
                        {
                            // Prefer a release on the source's own height; the first such tile in the ring is the lowest index.
                            if (field.LayerHeight[candidate] == field.LayerHeight[tile])
                            {
                                return candidate;
                            }
                            if (fallback < 0)
                            {
                                fallback = candidate;
                            }
                        }
                    }
                }
                if (fallback >= 0)
                {
                    return fallback;
                }
            }
            return -1;
        }
    }
}
