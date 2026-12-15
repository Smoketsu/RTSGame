// rts/tests/Sim.Tests/Factions/FloodRoutingTests.cs
// Tests of the flood-rules fix (developer's decisions 15 Dec 2026, rts/docs/reports/flood_rules_review): routing off raised ground and its split rule
// (RouteRaised, D1), the release tile (Origin, D6), the flow bands, cliff-versus-ramp spill events (D4), the shared flood-source query (D3) and the
// review's required cases 1 to 11 (cases 12 to 16, the Fire boil rules, are in Fire/ScorchBoilTests.cs). Part of Rts.Sim.Tests; a second half of the
// FloodingTests class so it shares its fixtures. Field-level tests use hand-computed drops; match-level tests use the exact drops the rules give
// (conservation checked by hand) and a pinned state hash where the review asks for one. Drops are 1/256 of a depth unit; the field has 512 drops per
// layer and a cap of 1024 per tile.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Water;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Tests.Statuses;
using Rts.Sim.Units;

namespace Rts.Sim.Tests.Factions
{
    /// <summary>Raised-ground routing, release tile, flow bands, spill events and the shared source query.</summary>
    public sealed partial class FloodingTests
    {
        /// <summary>Predicate for RouteRaised: true for the listed tile indices.</summary>
        /// <param name="tiles">The raised tile indices. Unit: tile index.</param>
        private static System.Func<int, bool> RaisedSet(params int[] tiles)
        {
            return t => tiles.Contains(t);
        }

        /// <summary>Puts <paramref name="drops"/> of <paramref name="team"/>'s water on a field tile.</summary>
        private static void Wet(FloodField field, int tile, int drops, int team = 0)
        {
            field.Drops[tile] = drops;
            field.Team[tile] = team;
        }

        // ------------------------------------------------------------------ review case 1 and 4: lip and wall

        /// <summary>Review 1. A lip blocked by raised ground: water on a ledge cannot flow over the raised tile (it never accepts); the raised tile's own water goes to the lowest outlet, the tile below the lip.</summary>
        [Test]
        public void Raised_LipBlockedByRaisedGround()
        {
            // Heights [1, 1, 0]: ledge, raised lip, lowland. Tile 1 is a footprint (raised).
            FloodField field = Field(3, 1);
            field.LayerHeight[0] = 1;
            field.LayerHeight[1] = 1;
            field.Footprint[1] = true;
            Wet(field, 0, 1000);
            FloodRules.Redistribute(field, 4);
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 1000, 0, 0 }), "the ledge water is held back by the raised lip");
            // The lip itself holds 300 drops: lowest level first, so all of it goes down to tile 2, none to the ledge.
            Wet(field, 1, 300);
            int lost = FloodRules.RouteRaised(field, 1, RaisedSet(1));
            Assert.That((lost, DropsOf(field)), Is.EqualTo((0, new[] { 1000, 0, 300 })));
        }

        /// <summary>Review 4. A wall next to the patch: the search does not pass a wall, so the outlet behind it is never reached; all water goes to the reachable outlet.</summary>
        [Test]
        public void Raised_WallNextToThePatch()
        {
            // [outlet 0][raised 1, wet][wall 2][outlet 3]
            FloodField field = Field(4, 1);
            field.Footprint[1] = true;
            field.Wall[2] = true;
            Wet(field, 1, 301);
            Assert.That(FloodRules.RouteRaised(field, 1, RaisedSet(1)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 301, 0, 0, 0 }));
            // A wall that is also the only way out: the water is lost, all of it reported.
            field = Field(3, 1);
            field.Footprint[0] = true;
            field.Wall[1] = true;
            Wet(field, 0, 50);
            Assert.That(FloodRules.RouteRaised(field, 0, RaisedSet(0)), Is.EqualTo(50));
        }

        // ------------------------------------------------------------------ review 2 and 9: split and tie order

        /// <summary>Review 2. Both outlets of a patch get water in a fixed order: 301 drops over two equal outlets are 151 to the lower index and 150 to the higher, whichever side the search meets first.</summary>
        [Test]
        public void Raised_BothOutletsGetWaterInAFixedOrder()
        {
            // [outlet 0][raised 1, wet][outlet 2]
            FloodField field = Field(3, 1);
            field.Footprint[1] = true;
            Wet(field, 1, 301);
            Assert.That(FloodRules.RouteRaised(field, 1, RaisedSet(1)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 151, 0, 150 }));
            // The same patch seen with the outlets listed the other way round (mirror the field): the lower index still wins the odd drop.
            field = Field(5, 1);
            field.Footprint[1] = true;
            field.Footprint[2] = true;
            field.Footprint[3] = true;
            Wet(field, 2, 7);
            Assert.That(FloodRules.RouteRaised(field, 2, RaisedSet(1, 2, 3)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 4, 0, 0, 0, 3 }), "through the patch to both rim tiles");
        }

        /// <summary>Review 9 (RouteRaised). Ties are by (height level, tile index): four equal outlets share 7 drops 2, 2, 2, 1 in ascending index; a higher outlet gets nothing while a lower level has room.</summary>
        [Test]
        public void Raised_TieOrderIsLevelThenTileIndex()
        {
            // 3x3, centre (index 4) raised and wet; outlets N = 7, E = 5, S = 1, W = 3.
            FloodField field = Field(3, 3);
            field.Footprint[4] = true;
            Wet(field, 4, 7);
            Assert.That(FloodRules.RouteRaised(field, 4, RaisedSet(4)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 0, 2, 0, 2, 0, 2, 0, 1, 0 }));
            // Tile 1 one layer higher: the other three share (7 = 3 + 2 + 2, the extra drop to the lowest index, tile 3).
            field = Field(3, 3);
            field.Footprint[4] = true;
            field.LayerHeight[1] = 1;
            Wet(field, 4, 7);
            Assert.That(FloodRules.RouteRaised(field, 4, RaisedSet(4)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 0, 0, 0, 3, 0, 2, 0, 2, 0 }));
        }

        /// <summary>Review 6 and the split rule's room handling. Outlets with 10 and 20 drops of room share 100 drops 50 each; each takes only its room, the remainder is divided again among outlets with room, and the rest is returned as lost. A full lower level passes the water on to the next level.</summary>
        [Test]
        public void Raised_RoomRemainderAndNextLevel()
        {
            // [outlet 0, room 10][raised 1, 100 drops][outlet 2, room 20]
            FloodField field = Field(3, 1);
            field.Footprint[1] = true;
            Wet(field, 0, 1014);
            Wet(field, 2, 1004);
            Wet(field, 1, 100);
            Assert.That(FloodRules.RouteRaised(field, 1, RaisedSet(1)), Is.EqualTo(70), "full basins: 70 drops reported as lost");
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 1024, 0, 1024 }));
            // Second round of division: rooms 10 and 100, 60 drops: 30 each, tile 0 takes 10, the other 20 are divided again and tile 2 takes them: 10 + 50.
            field = Field(3, 1);
            field.Footprint[1] = true;
            Wet(field, 0, 1014);
            Wet(field, 2, 924);
            Wet(field, 1, 60);
            Assert.That(FloodRules.RouteRaised(field, 1, RaisedSet(1)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 1024, 0, 974 }));
            // Level order: the low outlet (tile 0, level 0) has room 5, the high outlet (tile 2, level 1) takes the other 95.
            field = Field(3, 1);
            field.Footprint[1] = true;
            field.LayerHeight[2] = 1;
            Wet(field, 0, 1019);
            Wet(field, 1, 100);
            Assert.That(FloodRules.RouteRaised(field, 1, RaisedSet(1)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 1024, 0, 95 }));
        }

        // ------------------------------------------------------------------ review 7 and 8: enemy water and no-flood

        /// <summary>Review 7. Enemy water on the edge of the patch is no outlet, and enemy water inside the patch is not entered, so the outlet behind it is unreachable; own water is entered and added to.</summary>
        [Test]
        public void Raised_EnemyWaterOnTheEdgeAndInsideThePatch()
        {
            // [enemy outlet 0][raised 1, wet team 0][outlet 2]: the enemy edge tile takes none.
            FloodField field = Field(3, 1);
            field.Footprint[1] = true;
            Wet(field, 0, 100, 1);
            Wet(field, 1, 90);
            Assert.That(FloodRules.RouteRaised(field, 1, RaisedSet(1)), Is.EqualTo(0));
            Assert.That((DropsOf(field), field.Team[0], field.Team[2]), Is.EqualTo((new[] { 100, 0, 90 }, 1, 0)));
            // [raised 0, wet][raised 1, enemy water][outlet 2]: the enemy patch tile blocks the way; all lost.
            field = Field(3, 1);
            field.Footprint[0] = true;
            field.Footprint[1] = true;
            Wet(field, 0, 90);
            Wet(field, 1, 40, 1);
            Assert.That(FloodRules.RouteRaised(field, 0, RaisedSet(0, 1)), Is.EqualTo(90));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 0, 40, 0 }));
        }

        /// <summary>Review 8. A no-flood tile at the edge is no outlet; a masked raised tile in the middle blocks the search; a masked start tile is still routed (the footprint rule comes before the no-flood rule, as before this change).</summary>
        [Test]
        public void Raised_NoFloodTilesAtTheEdgeAndUnderThePatch()
        {
            // Edge: [masked outlet 0][raised 1, wet][outlet 2].
            FloodField field = Field(3, 1);
            field.Footprint[1] = true;
            field.NoFlood[0] = new[] { true, false, false };
            Wet(field, 1, 80);
            Assert.That(FloodRules.RouteRaised(field, 1, RaisedSet(1)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 0, 0, 80 }));
            // Middle: [outlet 0][raised 1, wet][raised 2, masked][outlet 3]: tile 3 is unreachable.
            field = Field(4, 1);
            field.Footprint[1] = true;
            field.Footprint[2] = true;
            field.NoFlood[0] = new[] { false, false, true, false };
            Wet(field, 1, 80);
            Assert.That(FloodRules.RouteRaised(field, 1, RaisedSet(1, 2)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 80, 0, 0, 0 }));
            // Under the patch: the start tile itself is masked and still routes to the legal outlets.
            field = Field(3, 1);
            field.Footprint[1] = true;
            field.NoFlood[0] = new[] { false, true, false };
            Wet(field, 1, 81);
            Assert.That(FloodRules.RouteRaised(field, 1, RaisedSet(1)), Is.EqualTo(0));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 41, 0, 40 }));
        }

        // ------------------------------------------------------------------ review 5: ramp against cliff, bands

        /// <summary>Review 5. Ramp against cliff: a step down onto a ramp tile (one layer) is not reported, a step down a cliff is, and a drop of two layers onto a ramp is still a cliff. Both are served first as lower terrain (band 0), east before west.</summary>
        [Test]
        public void Redistribute_RampStepIsNotASpillButACliffIs()
        {
            // Heights [0, 1, 0]; tile 0 is a ramp tile, tile 2 is not: 1000 drops on tile 1.
            FloodField field = Field(3, 1);
            field.LayerHeight[1] = 1;
            field.Ramp[0] = true;
            Wet(field, 1, 1000);
            List<(int From, int To, int Drops)> spills = new List<(int, int, int)>();
            FloodRules.Redistribute(field, 1, (from, to, drops) => spills.Add((from, to, drops)));
            // Level of tile 1 is 512 + 1000; both lower neighbours are dry at level 0: one fifth of 1512 = 302 each.
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 302, 396, 302 }));
            Assert.That(spills, Is.EqualTo(new[] { (1, 2, 302) }), "only the cliff step is reported");
            // Two layers down onto a ramp tile is a cliff.
            field = Field(2, 1);
            field.LayerHeight[0] = 2;
            field.Ramp[1] = true;
            Wet(field, 0, 100);
            spills.Clear();
            FloodRules.Redistribute(field, 1, (from, to, drops) => spills.Add((from, to, drops)));
            Assert.That(spills, Is.EqualTo(new[] { (0, 1, 100) }));
            Assert.That(field.IsCliffStep(0, 1) && !field.IsCliffStep(0, 0), Is.True);
        }

        /// <summary>Review 9 (flow bands). With 100 drops on tile 1 and a lower neighbour to the west and a same-height one to the east, the lower one is served first and takes everything; the old N, E, S, W order would have split it 80 and 20.</summary>
        [Test]
        public void Redistribute_LowerTerrainIsServedBeforeTheSameHeightNeighbour()
        {
            // Heights [0, 1, 1]: level of tile 1 = 612; west level 0 (122 wanted), east level 512 (20 wanted).
            FloodField field = Field(3, 1);
            field.LayerHeight[1] = 1;
            field.LayerHeight[2] = 1;
            Wet(field, 1, 100);
            FloodRules.Redistribute(field, 1);
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 100, 0, 0 }));
        }

        /// <summary>Review 9 (Origin, D6). The release tile prefers a ring tile at the source's height with the lowest index; with none at that height it takes the ring's lowest-index accepting tile, even uphill; an inner ring wins over an outer one.</summary>
        [Test]
        public void Origin_PrefersTheSameHeightThenTheLowestIndex()
        {
            // 5x5, source on tile 12 (2, 2) at height 1; ring 1 is tiles 6, 7, 8, 11, 13, 16, 17, 18.
            // The source stands on a footprint, so ring 0 (its own tile) accepts nothing.
            FloodField field = Field(5, 5);
            field.LayerHeight[12] = 1;
            field.Footprint[12] = true;
            // Tile 6 is lower terrain, tile 7 and up are at the source's height except where set: the lowest same-height index is 7.
            field.LayerHeight[7] = 1;
            field.LayerHeight[8] = 1;
            Assert.That(FloodRules.Origin(field, 12, 0, 2), Is.EqualTo(7), "same height beats the lower index 6");
            // No ring tile at height 1: the fallback is the lowest index (tile 6), which here is downhill.
            field.LayerHeight[7] = 0;
            field.LayerHeight[8] = 0;
            Assert.That(FloodRules.Origin(field, 12, 0, 2), Is.EqualTo(6));
            // A source on low ground whose whole ring is higher: the fallback is still the lowest index, uphill.
            field = Field(5, 5);
            for (int tile = 0; tile < 25; tile++)
            {
                field.LayerHeight[tile] = 2;
            }
            field.LayerHeight[12] = 0;
            field.Footprint[12] = true;
            Assert.That(FloodRules.Origin(field, 12, 0, 2), Is.EqualTo(6), "uphill fallback");
            // An enemy-owned tile in ring 1 is skipped (tile 6 holds team 1 water, so the next lowest index, 7, is used).
            Wet(field, 6, 10, 1);
            Assert.That(FloodRules.Origin(field, 12, 0, 2), Is.EqualTo(7));
            // A fully walled ring 1 passes to ring 2, whose lowest index is tile 0.
            foreach (int tile in new[] { 6, 7, 8, 11, 13, 16, 17, 18 })
            {
                field.Wall[tile] = true;
            }
            Assert.That(FloodRules.Origin(field, 12, 0, 2), Is.EqualTo(0));
            // Radius 1 with a walled ring finds nothing.
            Assert.That(FloodRules.Origin(field, 12, 0, 1), Is.EqualTo(-1));
        }

        // ------------------------------------------------------------------ match-level fixtures

        /// <summary>A map of the given size with ground layers and ramp tiles from two functions.</summary>
        /// <param name="width">Map width. Unit: tiles. Range: 8 to 64.</param>
        /// <param name="height">Map height. Unit: tiles. Range: 8 to 64.</param>
        /// <param name="layer">Ground layer of tile (x, y). Unit: layer. Range: 0 to 7.</param>
        /// <param name="ramp">True when tile (x, y) is a ramp tile; null for none.</param>
        private static MapDefinition LayerMap(int width, int height, System.Func<int, int, int> layer, System.Func<int, int, bool>? ramp = null)
        {
            // Per-tile layers and ramp flags, row-major.
            byte[] layers = new byte[width * height];
            bool[] ramps = new bool[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    layers[y * width + x] = (byte)layer(x, y);
                    ramps[y * width + x] = ramp != null && ramp(x, y);
                }
            }
            return new MapDefinition("flood_layers", "Flood Layers", width, height, new List<FixVec2> { FixVec2.FromInts(1, 1), FixVec2.FromInts(width - 2, height - 2) },
                layers, ramps, null, null);
        }

        /// <summary>Total drops of every team on the map.</summary>
        private static long AllDrops(Simulation sim)
        {
            // Sum so far. Unit: drops.
            long total = 0;
            for (int i = 0; i < sim.Terrain.TileCount; i++)
            {
                total += FloodMath.ToDrops(sim.Terrain[i].WaterDepth);
            }
            return total;
        }

        // ------------------------------------------------------------------ review 3, 6, 8, 10, 11 at match level

        /// <summary>Review 3. The patch lowers and the water flows back at the next update: while Raised the tile stays dry (the update at tick 0); once dry again it takes water from its wet neighbour at the update on tick 20.</summary>
        [Test]
        public void Raised_PatchLowersAndWaterFlowsBackAtTheNextUpdate()
        {
            Simulation sim = Build(FlatMap(16, 8), tuning: NoRetreatTuning());
            StatusTestWorld.Run(sim, 0, 0, s =>
            {
                s.Terrain.SetWater(s, s.Terrain.IndexOf(5, 4), FloodMath.ToDepth(1000), new TeamId(0));
                s.Terrain.SetSurface(s, s.Terrain.IndexOf(6, 4), SurfaceState.Raised);
            });
            StatusTestWorld.Run(sim, 1, 1, s => s.Terrain.SetSurface(s, s.Terrain.IndexOf(6, 4), SurfaceState.Dry));
            StatusTestWorld.StepThrough(sim, 0);
            Assert.That(DropsAt(sim, 6, 4), Is.EqualTo(0), "raised: no water enters");
            Assert.That(AllDrops(sim), Is.EqualTo(1000), "conserved");
            StatusTestWorld.StepThrough(sim, 20);
            Assert.That(DropsAt(sim, 6, 4), Is.GreaterThan(0), "dry again: the water flows back");
            Assert.That(AllDrops(sim), Is.EqualTo(1000), "conserved");
            Assert.That(sim.ComputeStateHash(), Is.EqualTo(10615974627697013253UL), "pinned state hash; re-pin when the data digest or the hash layout changes");
        }

        /// <summary>Review 6 (match level). All 63 other tiles hold 1024 drops: a raised tile's 1024 drops have no outlet with room, so the update reports exactly 1024 as displaced_off and nothing else is lost.</summary>
        [Test]
        public void Raised_FullBasinsReportTheRemainderAsDisplacedOff()
        {
            Simulation sim = Build(FlatMap(8, 8), tuning: NoRetreatTuning());
            StatusTestWorld.Run(sim, 0, 0, s =>
            {
                for (int i = 0; i < s.Terrain.TileCount; i++)
                {
                    s.Terrain.SetWater(s, i, FloodMath.ToDepth(1024), new TeamId(0));
                }
                s.Terrain.SetSurface(s, s.Terrain.IndexOf(4, 4), SurfaceState.Raised);
            });
            StatusTestWorld.StepThrough(sim, 0);
            List<FloodWaterRemovedEvent> removed = StatusTestWorld.EventsOf<FloodWaterRemovedEvent>(sim);
            Assert.That(removed.Select(e => (e.Reason, e.Drops)), Is.EqualTo(new[] { ("displaced_off", 1024) }));
            Assert.That(DropsAt(sim, 4, 4), Is.EqualTo(0));
            Assert.That(AllDrops(sim), Is.EqualTo(63 * 1024));
            Assert.That(sim.ComputeStateHash(), Is.EqualTo(3897586312734422095UL), "pinned state hash; re-pin when the data digest or the hash layout changes");
        }

        /// <summary>Review 8 (match level). A raised tile inside its own team's no-flood mask is handled by the footprint rule first: its water is reported displaced_off (no legal outlet is left inside the mask), not resource_gap.</summary>
        [Test]
        public void Raised_TileInsideItsOwnNoFloodMaskIsDisplacedNotGapRemoved()
        {
            Simulation sim = Build(FlatMap(16, 8), tuning: NoRetreatTuning());
            StatusTestWorld.Run(sim, 0, 0, s =>
            {
                // An enemy (team 1) drop-off at (8, 4): its gap of 4 tiles masks team 0's water on x 4 to 12.
                s.SpawnUnit(s.Content.Units[DropOffId], P1, StatusTestWorld.Centre(8, 4));
                s.Terrain.SetWater(s, s.Terrain.IndexOf(6, 4), FloodMath.ToDepth(300), new TeamId(0));
                s.Terrain.SetSurface(s, s.Terrain.IndexOf(6, 4), SurfaceState.Raised);
            });
            StatusTestWorld.StepThrough(sim, 0);
            Assert.That(StatusTestWorld.EventsOf<FloodWaterRemovedEvent>(sim).Select(e => (e.Reason, e.Drops)), Is.EqualTo(new[] { ("displaced_off", 300) }));
            Assert.That(AllDrops(sim), Is.EqualTo(0));
            Assert.That(sim.ComputeStateHash(), Is.EqualTo(3306796445301439437UL), "pinned state hash; re-pin when the data digest or the hash layout changes");
        }

        /// <summary>Review 10. A team with zero surviving sources: its water retreats at the minimum rate (128 drops per update at 0.5 per second) with no seed tile, farthest (highest index) tile first.</summary>
        [Test]
        public void Retreat_TeamWithNoSourcesDrainsAtTheMinimumRate()
        {
            // Direct: no seeds, so every tile is infinitely far and the highest index drains first.
            FloodField field = Field(3, 1);
            Wet(field, 0, 100);
            Wet(field, 1, 200);
            Wet(field, 2, 300);
            Assert.That(FloodRules.Retreat(field, 0, 250, new int[0]), Is.EqualTo(250));
            Assert.That(DropsOf(field), Is.EqualTo(new[] { 100, 200, 50 }));
            // In a match: 500 drops, no source anywhere; the update on tick 0 removes 128 and the flow keeps the rest.
            Simulation sim = Build(FlatMap(16, 8));
            StatusTestWorld.Run(sim, 0, 0, s => s.Terrain.SetWater(s, s.Terrain.IndexOf(8, 4), FloodMath.ToDepth(500), new TeamId(0)));
            StatusTestWorld.StepThrough(sim, 0);
            Assert.That(AllDrops(sim), Is.EqualTo(372));
            StatusTestWorld.StepThrough(sim, 20);
            Assert.That(AllDrops(sim), Is.EqualTo(244));
            Assert.That(sim.ComputeStateHash(), Is.EqualTo(12222597202144372694UL), "pinned state hash; re-pin when the data digest or the hash layout changes");
        }

        /// <summary>
        /// Review 11. Conservation by cause in one update: start 300 drops on a raised tile walled in on all four sides plus 500 elsewhere; a source adds its output
        /// (256 drops), the walled raised tile loses 300 (displaced_off), the tide takes nothing back (held is below the allowed volume), and evaporation is not part of this
        /// change (developer's decision 15 Dec 2026, D5), so no drops go that way: after = before + input - displaced.
        /// </summary>
        [Test]
        public void Conservation_CountedByCause()
        {
            Simulation sim = Build(FlatMap(16, 8), tuning: NoRetreatTuning());
            StatusTestWorld.Run(sim, 0, 0, s =>
            {
                s.SpawnUnit(s.Content.Units[SourceId], P0, StatusTestWorld.Centre(2, 2));
                int walled = s.Terrain.IndexOf(10, 4);
                for (int d = 0; d < 4; d++)
                {
                    s.Terrain.AddBlockers(s, s.Terrain.Neighbour(walled, d), TileBlockers.Wall);
                }
                s.Terrain.SetWater(s, walled, FloodMath.ToDepth(300), new TeamId(0));
                s.Terrain.SetSurface(s, walled, SurfaceState.Raised);
                s.Terrain.SetWater(s, s.Terrain.IndexOf(12, 6), FloodMath.ToDepth(500), new TeamId(0));
            });
            StatusTestWorld.StepThrough(sim, 0);
            // before 800; input 256 (output 1.0 per second, one update per second); recession 0; displaced 300; evaporation not built.
            Assert.That(AllDrops(sim), Is.EqualTo(800 + 256 - 300));
            Assert.That(StatusTestWorld.EventsOf<FloodWaterRemovedEvent>(sim).Select(e => (e.Reason, e.Drops)), Is.EqualTo(new[] { ("displaced_off", 300) }));
            Assert.That(sim.ComputeStateHash(), Is.EqualTo(8744487464353251522UL), "pinned state hash; re-pin when the data digest or the hash layout changes");
        }

        // ------------------------------------------------------------------ spill events (D4)

        /// <summary>The WaterSpilledEvent edges of the current tick as (from, to) tile pairs, in event order.</summary>
        private static List<(int From, int To)> SpillEdges(Simulation sim)
        {
            return StatusTestWorld.EventsOf<WaterSpilledEvent>(sim).Select(e => (e.From, e.To)).ToList();
        }

        /// <summary>D4. Water leaving a plateau (layer 1, x 4 and up) over a cliff is reported as a WaterSpilledEvent, ascending by (from, to); the same water stepping down a ramp tile is not.</summary>
        [Test]
        public void Spill_EventsForACliffButNotForARamp()
        {
            // Cliff: 600 drops on (4, 4), the plateau edge; tile (3, 4) is low ground and not a ramp.
            Simulation cliff = Build(LayerMap(8, 8, (x, y) => x >= 4 ? 1 : 0), tuning: NoRetreatTuning());
            StatusTestWorld.Run(cliff, 0, 0, s => s.Terrain.SetWater(s, s.Terrain.IndexOf(4, 4), FloodMath.ToDepth(600), new TeamId(0)));
            StatusTestWorld.StepThrough(cliff, 0);
            List<WaterSpilledEvent> spills = StatusTestWorld.EventsOf<WaterSpilledEvent>(cliff);
            Assert.That(spills, Is.Not.Empty);
            Assert.That(spills.Select(e => (e.From, e.To)), Is.Ordered, "ascending by (from, to)");
            Assert.That(spills.All(e => e.Drops > 0 && cliff.Terrain[e.From].Height > cliff.Terrain[e.To].Height), Is.True);
            Assert.That(spills.Any(e => e.From == cliff.Terrain.IndexOf(4, 4) && e.To == cliff.Terrain.IndexOf(3, 4)), Is.True);
            Assert.That(cliff.ComputeStateHash(), Is.EqualTo(7346019172473572796UL), "pinned state hash; re-pin when the data digest or the hash layout changes");
            // Ramp: the same set-up with the low column x = 3 made of ramp tiles: one layer down onto a ramp is a walkable step, so nothing is reported.
            Simulation ramp = Build(LayerMap(8, 8, (x, y) => x >= 4 ? 1 : 0, (x, y) => x == 3), tuning: NoRetreatTuning());
            StatusTestWorld.Run(ramp, 0, 0, s => s.Terrain.SetWater(s, s.Terrain.IndexOf(4, 4), FloodMath.ToDepth(600), new TeamId(0)));
            StatusTestWorld.StepThrough(ramp, 0);
            Assert.That(SpillEdges(ramp), Is.Empty);
            Assert.That(DropsAt(ramp, 3, 4), Is.GreaterThan(0), "the water did flow down the ramp");
            Assert.That(ramp.ComputeStateHash(), Is.Not.EqualTo(cliff.ComputeStateHash()));
        }

        /// <summary>D4. Wave water spills too: a wave cast over a plateau edge adds water at the cast, and the first update after it (tick 20) reports the water that leaves the plateau down the cliff; the cast itself is not an update and reports none.</summary>
        [Test]
        public void Spill_WaveWaterIsReportedAtTheNextUpdate()
        {
            // Plateau (layer 1) from x = 6; the strip of a wave cast east from (2, 5) covers x 3 to 8, y 4 to 6.
            Simulation sim = Build(LayerMap(64, 64, (x, y) => x >= 6 ? 1 : 0), tuning: NoRetreatTuning());
            StatusTestWorld.Spawn(sim, 0, 0, CasterId, P0, StatusTestWorld.Centre(2, 5));
            sim.Submit(new CastWaveCommand(5, P0, 0, new EntityId(1), StatusTestWorld.Centre(10, 5)));
            StatusTestWorld.StepThrough(sim, 5);
            Assert.That(StatusTestWorld.EventsOf<WaveCastEvent>(sim), Is.Not.Empty);
            Assert.That(SpillEdges(sim), Is.Empty, "no update on the cast tick");
            StatusTestWorld.StepThrough(sim, 20);
            List<WaterSpilledEvent> spills = StatusTestWorld.EventsOf<WaterSpilledEvent>(sim);
            Assert.That(spills.Any(e => e.From == sim.Terrain.IndexOf(6, 5) && e.To == sim.Terrain.IndexOf(5, 5)), Is.True, "plateau edge (6, 5) spills onto (5, 5)");
            Assert.That(sim.ComputeStateHash(), Is.EqualTo(4697641992373667873UL), "pinned state hash; re-pin when the data digest or the hash layout changes");
        }

        // ------------------------------------------------------------------ shared flood-source query (D3)

        /// <summary>D3. The core exposes one flood-source query, the flooding mechanic itself; a Tidepool and a Tidecaller of a flooding faction are active sources, a caster without output and a unit of another faction are not, and a match without a flooding mechanic has no query. Registering a second query, or any query after the start, throws.</summary>
        [Test]
        public void SourceQuery_IsOneSharedRuleThatNamesNoFaction()
        {
            Simulation sim = Build(FlatMap(16, 8));
            Assert.That(sim.FloodSources, Is.SameAs(Mechanic(sim)));
            StatusTestWorld.Spawn(sim, 0, 0, SourceId, P0, StatusTestWorld.Centre(2, 2));
            StatusTestWorld.Spawn(sim, 0, 1, CasterId, P0, StatusTestWorld.Centre(4, 2));
            StatusTestWorld.Spawn(sim, 0, 2, SourceId, P1, StatusTestWorld.Centre(6, 2));
            StatusTestWorld.StepThrough(sim, 0);
            Assert.That(sim.FloodSources!.IsActiveFloodSource(sim, StatusTestWorld.UnitOf(sim, 1)), Is.True, "source of a flooding faction");
            Assert.That(sim.FloodSources!.IsActiveFloodSource(sim, StatusTestWorld.UnitOf(sim, 2)), Is.False, "wave caster without output");
            Assert.That(sim.FloodSources!.IsActiveFloodSource(sim, StatusTestWorld.UnitOf(sim, 3)), Is.False, "source of a faction that does not flood");
            Expect.Throws<System.InvalidOperationException>(() => sim.RegisterFloodSourceQuery(Mechanic(sim)));
            // No flooding faction in the match: no mechanic, no query.
            SimulationConfig config = new SimulationConfig(new MatchSettings(1234, TestWorld.TicksPerSecond, TestWorld.HashInterval), Catalog("40"),
                new List<PlayerSetup> { new PlayerSetup(P0, new TeamId(0), TestWorld.TestFactionId, "A"), new PlayerSetup(P1, new TeamId(1), TestWorld.TestFactionId, "B") },
                BuiltInMechanics.CreateRegistry(), TestWorld.Tuning, FlatMap(16, 8));
            Simulation plain = new Simulation(config);
            plain.Start();
            Assert.That(plain.FloodSources, Is.Null);
        }
    }
}
