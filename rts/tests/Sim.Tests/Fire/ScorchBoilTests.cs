// rts/tests/Sim.Tests/Fire/ScorchBoilTests.cs
// Tests of the Fire boil rules after the flood-rules fix (developer's decisions 15 Dec 2026, D2 and D3), review cases 12 to 16: the standard boil of a direct hit
// (shallow dries, deep keeps 56 drops), the flood-source rule (scorch_source_boil_depth_per_hit, 20 drops, per wet unblocked same-Height non-raised field-free cardinal
// neighbour, at every scorch radius), WaterBoiledEvent.Drops against the real depth change, and the Fire mechanic naming no other faction (the source question goes through
// the core's IFloodSourceQuery). Part of Rts.Sim.Tests; uses the scene helpers of ScorchingTests. Set-up: shipped data on the flat 32 x 32 map; player 0 Fire (team 0), player 1
// Skai (team 1), player 2 Water (team 1). The Tidepool (a flood source with a footprint) and the Tidecaller (a mobile one) stand at tile (10, 10); the Slagfist fires from far away.
// Drops are 1/256 of a depth unit; 0.25 depth is a shallow tile (64 drops), 0.75 is deep (192 drops).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Tests.Data;
using static Rts.Sim.Tests.Fire.ScorchingTests;

namespace Rts.Sim.Tests.Fire
{
    /// <summary>Boiling: direct hits, the flood-source rule at every radius, event amounts and the Fire/Water separation.</summary>
    [TestFixture]
    public sealed class ScorchBoilTests
    {
        /// <summary>The Tidepool definition ID (a flood source with footprint 1).</summary>
        private const string Tidepool = "water.tidepool";

        /// <summary>The Tidecaller definition ID (a mobile flood source, no footprint).</summary>
        private const string Tidecaller = "water.tidecaller";

        /// <summary>A scene with the Water player, a Slagfist (first ID) and the given unit of the Water player at (10.5, 10.5) (second ID).</summary>
        /// <param name="data">Data to use, or null for the shipped data.</param>
        /// <param name="target">Definition ID of the Water unit that is struck.</param>
        /// <param name="fields">Resource fields of the map, or null.</param>
        private static (Scene Scene, List<EntityId> Ids) Struck(DataSet? data, string target, List<ResourceField>? fields = null)
        {
            Scene s = NewScene(data, water: true, fields: fields);
            List<EntityId> ids = Spawn(s, ("fire.slagfist", ScorchingTests.Fire, "25.5", "25.5"), (target, Water, "10.5", "10.5"));
            // The flood update of tick 0 already let the new source release water around itself: dry the whole map so only the water a test adds is there.
            Do(s, sim =>
            {
                for (int i = 0; i < sim.Terrain.TileCount; i++)
                {
                    sim.Terrain.SetWater(sim, i, Fix64.Zero, TeamId.None);
                }
            });
            return (s, ids);
        }

        /// <summary>Puts water on a tile in a step: <paramref name="drops"/> of team 1.</summary>
        private static void Fill(Scene s, int x, int y, int drops)
        {
            Do(s, sim => sim.Terrain.SetWater(sim, Tile(s, x, y), Rts.Sim.Factions.Water.FloodMath.ToDepth(drops), new TeamId(1)));
        }

        /// <summary>Whole drops on a tile.</summary>
        private static int DropsAt(Scene s, int x, int y)
        {
            return Rts.Sim.Factions.Water.FloodMath.ToDrops(s.Sim.Terrain.At(x, y).WaterDepth);
        }

        /// <summary>The WaterBoiledEvents of the scene's log.</summary>
        private static List<WaterBoiledEvent> Boiled(Scene s)
        {
            return s.Log.OfType<WaterBoiledEvent>().ToList();
        }

        /// <summary>Asserts that for every tile the event drops sum to the real change from <paramref name="before"/> (review 16).</summary>
        /// <param name="s">The scene.</param>
        /// <param name="before">Drops per tile index before the hit, for the tiles that held water.</param>
        private static void AssertEventsEqualTheDepthChange(Scene s, Dictionary<int, int> before)
        {
            foreach (KeyValuePair<int, int> pair in before.OrderBy(p => p.Key))
            {
                int reported = Boiled(s).Where(e => e.Tile == pair.Key).Sum(e => e.Drops);
                int now = Rts.Sim.Factions.Water.FloodMath.ToDrops(s.Sim.Terrain[pair.Key].WaterDepth);
                Assert.That(reported, Is.EqualTo(pair.Value - now), "tile " + pair.Key);
            }
            Assert.That(Boiled(s).All(e => e.Tile >= 0 && e.Drops > 0), Is.True);
        }

        /// <summary>Review 12, 13 and 16. A direct hit dries a shallow tile (event 64 drops, the whole depth) and leaves 56 drops on a deep one (event 136 of 192); event drops equal the real change.</summary>
        [Test]
        public void Boil_DirectHitShallowDriesAndDeepLeaves56Drops()
        {
            Scene s = NewScene(water: true);
            List<EntityId> ids = Spawn(s, ("fire.slagfist", ScorchingTests.Fire, "25.5", "25.5"), ("skai.windrunner", Enemy, "5.5", "5.5"), ("skai.windrunner", Enemy, "10.5", "5.5"));
            Fill(s, 5, 5, 64);
            Fill(s, 10, 5, 192);
            HookShots(s, (ids[0], ids[1]), (ids[0], ids[2]));
            Assert.That((DropsAt(s, 5, 5), DropsAt(s, 10, 5)), Is.EqualTo((0, 56)));
            Assert.That(Boiled(s).Select(e => (e.Tile, e.Drops)), Is.EqualTo(new[] { (Tile(s, 5, 5), 64), (Tile(s, 10, 5), 136) }));
            AssertEventsEqualTheDepthChange(s, new Dictionary<int, int> { { Tile(s, 5, 5), 64 }, { Tile(s, 10, 5), 192 } });
            Assert.That(s.Sim.Terrain[Tile(s, 5, 5)].WaterTeam, Is.EqualTo(TeamId.None));
        }

        /// <summary>Review 14. A hit on a flood source (a Tidepool) takes 20 drops (the tuned cap) off each wet, unblocked cardinal neighbour at the same Height; a neighbour at another Height, a raised one and one with a resource field keep their water; a second source hit in the same tick takes another 20; a neighbour with less than the cap is dried.</summary>
        [Test]
        public void SourceHit_BoilsTheTunedCapOffEligibleNeighboursOnly()
        {
            // Tile (10, 10) is struck; N (10, 11) plain, E (11, 10) raised, S (10, 9) a resource field, W (9, 10) one layer higher.
            (Scene s, List<EntityId> ids) = Struck(null, Tidepool, new List<ResourceField> { new ResourceField(10, 9, ResourceKind.Common, 1000) });
            Do(s, sim =>
            {
                sim.Terrain.SetHeight(sim, Tile(s, 9, 10), 1);
                sim.Terrain.SetSurface(sim, Tile(s, 11, 10), SurfaceState.Raised);
            });
            foreach ((int x, int y) in new[] { (10, 11), (11, 10), (10, 9), (9, 10) })
            {
                Fill(s, x, y, 128);
            }
            HookShots(s, (ids[0], ids[1]));
            Assert.That(new[] { DropsAt(s, 10, 11), DropsAt(s, 11, 10), DropsAt(s, 10, 9), DropsAt(s, 9, 10) }, Is.EqualTo(new[] { 108, 128, 128, 128 }));
            Assert.That(Boiled(s).Select(e => (e.Tile, e.Drops)), Is.EqualTo(new[] { (Tile(s, 10, 11), 20) }));
            // Two hits in one tick: another 20 each time, and a tile with 10 drops is dried (event 10).
            Fill(s, 10, 11, 128);
            Fill(s, 11, 10, 0);
            Do(s, sim => sim.Terrain.SetSurface(sim, Tile(s, 11, 10), SurfaceState.Dry));
            Fill(s, 11, 10, 10);
            s.Log.Clear();
            HookShots(s, (ids[0], ids[1]), (ids[0], ids[1]));
            Assert.That((DropsAt(s, 10, 11), DropsAt(s, 11, 10)), Is.EqualTo((88, 0)));
            Assert.That(Boiled(s).Select(e => (e.Tile, e.Drops)), Is.EqualTo(new[] { (Tile(s, 10, 11), 20), (Tile(s, 11, 10), 10), (Tile(s, 10, 11), 20) }));
        }

        /// <summary>Decision D2. The source rule applies at EVERY radius and runs after the standard loop: at radius 0 a 64-drop neighbour keeps 44 (20 boiled, shallow water of a neighbour is only touched by the source rule); at radius 1 the standard loop dries the shallow tile (64) and cuts the deep ones to 56 (192 loses 136; 130, just over the deep threshold of 128, loses 74), then the source rule takes 20 off each tile that is still wet (36 left). A source hit never dries a deep tile (second review, major 1). Event drops equal the real change at both radii.</summary>
        [Test]
        public void SourceHit_AppliesAtEveryRadiusAfterTheStandardLoop()
        {
            // radius 0 (shipped).
            (Scene zero, List<EntityId> a) = Struck(null, Tidepool);
            Fill(zero, 10, 11, 64);
            Fill(zero, 11, 10, 192);
            HookShots(zero, (a[0], a[1]));
            Assert.That((DropsAt(zero, 10, 11), DropsAt(zero, 11, 10)), Is.EqualTo((44, 172)));
            AssertEventsEqualTheDepthChange(zero, new Dictionary<int, int> { { Tile(zero, 10, 11), 64 }, { Tile(zero, 11, 10), 192 } });
            // radius 1.
            DataSet radius1 = Edited(("tuning/fire.json", "\"scorch_radius_tiles\": 0", "\"scorch_radius_tiles\": 1"));
            (Scene one, List<EntityId> b) = Struck(radius1, Tidepool);
            Fill(one, 10, 11, 64);
            Fill(one, 11, 10, 192);
            Fill(one, 9, 10, 130);
            HookShots(one, (b[0], b[1]));
            Assert.That((DropsAt(one, 10, 11), DropsAt(one, 11, 10), DropsAt(one, 9, 10)), Is.EqualTo((0, 36, 36)));
            // The standard loop in ascending tile index (row y = 10: x = 9 then x = 11; then row y = 11), then the source rule (N, E, S, W; the south tile is already dry).
            Assert.That(Boiled(one).Select(e => (e.Tile, e.Drops)).ToList(), Is.EqualTo(new[]
            {
                (Tile(one, 9, 10), 74), (Tile(one, 11, 10), 136), (Tile(one, 10, 11), 64), (Tile(one, 11, 10), 20), (Tile(one, 9, 10), 20),
            }));
            AssertEventsEqualTheDepthChange(one, new Dictionary<int, int> { { Tile(one, 10, 11), 64 }, { Tile(one, 11, 10), 192 }, { Tile(one, 9, 10), 130 } });
        }

        /// <summary>Decision D2. A key of 0 switches the source rule off; a hit on a unit that is not a source (a Skai unit) never boils its neighbours; with boiling off nothing boils at all.</summary>
        [Test]
        public void SourceHit_OffByTheKeyAndNeverForOrdinaryTargets()
        {
            DataSet off = Edited(("tuning/fire.json", "\"scorch_source_boil_depth_per_hit\": 0.078125", "\"scorch_source_boil_depth_per_hit\": 0"));
            (Scene s, List<EntityId> ids) = Struck(off, Tidepool);
            Fill(s, 10, 11, 128);
            HookShots(s, (ids[0], ids[1]));
            Assert.That((DropsAt(s, 10, 11), Boiled(s)), Is.EqualTo((128, new List<WaterBoiledEvent>())));
            // An ordinary target at radius 0: the neighbour keeps all its water.
            Scene plain = NewScene(water: true);
            List<EntityId> p = Spawn(plain, ("fire.slagfist", ScorchingTests.Fire, "25.5", "25.5"), ("skai.windrunner", Enemy, "10.5", "10.5"));
            Fill(plain, 10, 11, 128);
            HookShots(plain, (p[0], p[1]));
            Assert.That((DropsAt(plain, 10, 11), Boiled(plain)), Is.EqualTo((128, new List<WaterBoiledEvent>())));
        }

        /// <summary>Decision D3. Fire asks the shared query, so a Tidecaller (an active flood source by the flooding mechanic's rule) counts as a struck source, exactly as the query says; the answer comes through <c>Simulation.FloodSources</c> and Fire's code names no Water type.</summary>
        [Test]
        public void SourceHit_UsesTheSharedQueryTidecallerCounts()
        {
            (Scene s, List<EntityId> ids) = Struck(null, Tidecaller);
            Assert.That(s.Sim.FloodSources!.IsActiveFloodSource(s.Sim, U(s, ids[1])), Is.True);
            Fill(s, 10, 11, 128);
            HookShots(s, (ids[0], ids[1]));
            Assert.That(DropsAt(s, 10, 11), Is.EqualTo(108));
            // The Fire source files reference no Water namespace.
            string fireFolder = Path.Combine(TestData.FindDataDirectory(), "..", "src", "Sim", "Factions", "Fire");
            foreach (string file in Directory.GetFiles(fireFolder, "*.cs"))
            {
                string text = File.ReadAllText(file);
                Assert.That(text, Does.Not.Contain("Factions.Water"), file);
                Assert.That(text, Does.Not.Contain("FloodMath"), file);
            }
        }
    }
}
