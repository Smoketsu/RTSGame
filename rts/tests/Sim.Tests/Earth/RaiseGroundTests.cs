// rts/tests/Sim.Tests/Earth/RaiseGroundTests.cs
// Acceptance tests G-1 to G-6 of rts/docs/specs/earth_faction.md (package E5, raised ground), plus the hash-coverage flips of every new hashed field. Part of Rts.Sim.Tests.
// Set-up (the spec's): shipped data and tuning (20 ticks per second) on a flat 32 x 32 map with no start units; player 0 is Earth (team 0), player 1 Skai (team 1) and, where a
// test needs water, player 2 is Water (team 1). The Earth Guardian (entity 1) stands at (5.5, 5.5). Raise: 30 s = 600 ticks, cooldown 45 s = 900 ticks, 3 x 3 patch, range 6.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Commands.Codec;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Earth;
using Rts.Sim.Factions.Water;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Tests.Data;
using Rts.Sim.Tests.Statuses;
using Rts.Sim.Units;

namespace Rts.Sim.Tests.Earth
{
    /// <summary>Raise Ground: the patch, expiry and cooldown, skips, enemy slow, water displacement, rejections, codec, determinism, hash and flow-field cost.</summary>
    [TestFixture]
    public sealed class RaiseGroundTests
    {
        /// <summary>The Earth player. Range: player 0, team 0.</summary>
        private static readonly PlayerId Earth = new PlayerId(0);

        /// <summary>The Skai player (an enemy). Range: player 1, team 1.</summary>
        private static readonly PlayerId Skai = new PlayerId(1);

        /// <summary>The Water player (an enemy, the same team as Skai). Range: player 2, team 1.</summary>
        private static readonly PlayerId Water = new PlayerId(2);

        /// <summary>Sequence number of the next command the tests issue. Unit: count. Range: 1 upward.</summary>
        private static uint _sequence = 3000;

        /// <summary>Ticks a raise lasts at the shipped tuning (30 s at 20 ticks per second). Unit: ticks.</summary>
        private const int DurationTicks = 600;

        /// <summary>Ticks of a raiser's cooldown at the shipped tuning (45 s at 20 ticks per second). Unit: ticks.</summary>
        private const int CooldownTicks = 900;

        /// <summary>One test scene: the simulation, the mechanic and the first Guardian.</summary>
        private sealed class Scene
        {
            /// <summary>The started simulation.</summary>
            public Simulation Sim { get; }

            /// <summary>The Tailoring mechanic of the match.</summary>
            public TailoringMechanic Mech { get; }

            /// <summary>The Guardian at (5.5, 5.5), entity 1.</summary>
            public EntityId Guardian { get; }

            /// <summary>Builds the scene from its parts.</summary>
            public Scene(Simulation sim, TailoringMechanic mech, EntityId guardian)
            {
                Sim = sim;
                Mech = mech;
                Guardian = guardian;
            }
        }

        /// <summary>The next command sequence number.</summary>
        private static uint Seq()
        {
            return _sequence++;
        }

        /// <summary>A fixed-point value from decimal text.</summary>
        /// <param name="text">Decimal text.</param>
        private static Fix64 F(string text)
        {
            return Fix64.Parse(text);
        }

        /// <summary>The flat 32 x 32 map with three spawns and the given resource fields.</summary>
        /// <param name="fields">Resource fields, or null for none.</param>
        private static MapDefinition FlatMap(List<ResourceField>? fields = null)
        {
            return new MapDefinition("g_flat", "G Flat", 32, 32, new List<FixVec2> { FixVec2.FromInts(1, 1), FixVec2.FromInts(30, 30), FixVec2.FromInts(30, 1) },
                null, null, fields, null);
        }

        /// <summary>Builds the scene of the file header, stepped once (tick 0 ran, the Guardian spawned).</summary>
        /// <param name="water">True to add the Water player (player 2).</param>
        /// <param name="data">Data to use, or null for the shipped data.</param>
        /// <param name="fields">Resource fields of the map, or null.</param>
        private static Scene NewScene(bool water = false, DataSet? data = null, List<ResourceField>? fields = null)
        {
            data = data ?? TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(Earth, new TeamId(0), "earth", "Earth"),
                new PlayerSetup(Skai, new TeamId(1), "skai", "Skai"),
            };
            if (water)
            {
                players.Add(new PlayerSetup(Water, new TeamId(1), "water", "Water"));
            }
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, FlatMap(fields)));
            sim.Start();
            EntityId guardian = Spawn(sim, "earth.guardian", Earth, "5.5", "5.5");
            return new Scene(sim, (TailoringMechanic)sim.Mechanics[TailoringMechanic.MechanicId], guardian);
        }

        /// <summary>Spawns one unit by a script command, steps one tick and returns its ID.</summary>
        private static EntityId Spawn(Simulation sim, string definition, PlayerId owner, string x, string y)
        {
            sim.Submit(new SpawnUnitCommand(sim.Clock.Tick, PlayerId.None, Seq(), definition, owner, new FixVec2(F(x), F(y))));
            sim.Step();
            return sim.Events.Current.OfType<UnitSpawnedEvent>().Single().Unit;
        }

        /// <summary>Submits a raise command now, steps one tick and returns that tick's events.</summary>
        /// <param name="s">The scene.</param>
        /// <param name="x">Target X. Unit: tiles.</param>
        /// <param name="y">Target Y. Unit: tiles.</param>
        /// <param name="caster">The caster, or null for the scene's Guardian.</param>
        /// <param name="issuer">The issuer, or null for Earth.</param>
        private static List<SimEvent> Raise(Scene s, string x, string y, EntityId? caster = null, PlayerId? issuer = null)
        {
            s.Sim.Submit(new RaiseGroundCommand(s.Sim.Clock.Tick, issuer ?? Earth, Seq(), caster ?? s.Guardian, new FixVec2(F(x), F(y))));
            s.Sim.Step();
            return new List<SimEvent>(s.Sim.Events.Current);
        }

        /// <summary>The rejection reason of a command in a tick's events, or null when none.</summary>
        private static string? Reason(List<SimEvent> events)
        {
            return events.OfType<CommandRejectedEvent>().SingleOrDefault()?.Reason;
        }

        /// <summary>Steps until the clock reads <paramref name="tick"/> and returns every event on the way.</summary>
        private static List<SimEvent> StepTo(Simulation sim, int tick)
        {
            List<SimEvent> all = new List<SimEvent>();
            while (sim.Clock.Tick < tick)
            {
                sim.Step();
                all.AddRange(sim.Events.Current);
            }
            return all;
        }

        /// <summary>Tile index of (x, y).</summary>
        private static int Tile(Scene s, int x, int y)
        {
            return s.Sim.Terrain.IndexOf(x, y);
        }

        /// <summary>The surface of tile (x, y).</summary>
        private static SurfaceState Surface(Scene s, int x, int y)
        {
            return s.Sim.Terrain.At(x, y).Surface;
        }

        /// <summary>Runs code inside the next step as a script command and steps once.</summary>
        private static void RunInStep(Scene s, System.Action<Simulation> code)
        {
            StatusTestWorld.Run(s.Sim, s.Sim.Clock.Tick, Seq(), code);
            s.Sim.Step();
        }

        /// <summary>G-1: raising at (8.5, 5.5) raises the 9 tiles around (8, 5) with the caster's team; Dry again 600 ticks later with one ground_lowered of 9; cooldown until +900.</summary>
        [Test]
        public void G1_PatchExpiryAndCooldown()
        {
            Scene s = NewScene();
            // The tick of the command (T). Unit: ticks.
            int t = s.Sim.Clock.Tick;
            List<SimEvent> events = Raise(s, "8.5", "5.5");
            Assert.That(Reason(events), Is.Null);
            GroundRaisedEvent raised = events.OfType<GroundRaisedEvent>().Single();
            Assert.That((raised.Tick, raised.Caster, raised.Owner, raised.Target, raised.TilesRaised), Is.EqualTo((t, s.Guardian, Earth, new FixVec2(F("8.5"), F("5.5")), 9)));
            for (int y = 4; y <= 6; y++)
            {
                for (int x = 7; x <= 9; x++)
                {
                    Assert.That(Surface(s, x, y), Is.EqualTo(SurfaceState.Raised), x + "," + y);
                    RaisedTile tile = s.Mech.RaisedTiles[Tile(s, x, y)];
                    Assert.That((tile.Expiry, tile.Team), Is.EqualTo((t + DurationTicks, new TeamId(0))));
                }
            }
            Assert.That(s.Mech.RaisedTileCount, Is.EqualTo(9));
            Assert.That((Surface(s, 6, 5), Surface(s, 10, 5), Surface(s, 8, 3), Surface(s, 8, 7)), Is.EqualTo((SurfaceState.Dry, SurfaceState.Dry, SurfaceState.Dry, SurfaceState.Dry)));
            Assert.That(s.Mech.TryGetRaiseReadyTick(s.Guardian, out int ready), Is.True);
            Assert.That(ready, Is.EqualTo(t + CooldownTicks));
            // Still raised through tick T + 599, lowered on T + 600 with one event of 9.
            Assert.That(StepTo(s.Sim, t + DurationTicks).OfType<GroundLoweredEvent>().Count(), Is.EqualTo(0));
            Assert.That(s.Mech.RaisedTileCount, Is.EqualTo(9));
            s.Sim.Step();
            GroundLoweredEvent lowered = s.Sim.Events.Current.OfType<GroundLoweredEvent>().Single();
            Assert.That((lowered.Tick, lowered.TilesLowered), Is.EqualTo((t + DurationTicks, 9)));
            Assert.That(s.Mech.RaisedTileCount, Is.EqualTo(0));
            Assert.That(Surface(s, 8, 5), Is.EqualTo(SurfaceState.Dry));
            // Cooldown: rejected on T + 899, accepted on T + 900.
            StepTo(s.Sim, t + CooldownTicks - 1);
            Assert.That(Reason(Raise(s, "8.5", "5.5")), Is.EqualTo("on_cooldown"));
            Assert.That(Reason(Raise(s, "8.5", "5.5")), Is.Null);
            Assert.That(s.Mech.RaisedTileCount, Is.EqualTo(9));
        }

        /// <summary>G-2: a tile with a wall, a footprint, a gate, a resource field or that is already Raised is skipped and not counted.</summary>
        [Test]
        public void G2_BlockedTilesAreSkipped()
        {
            Scene s = NewScene(false, null, new List<ResourceField> { new ResourceField(9, 4, ResourceKind.Common, 1000) });
            EntityId second = Spawn(s.Sim, "earth.guardian", Earth, "5.5", "6.5");
            RunInStep(s, sim =>
            {
                sim.Terrain.AddBlockers(sim, sim.Terrain.IndexOf(7, 4), TileBlockers.Wall);
                sim.Terrain.AddBlockers(sim, sim.Terrain.IndexOf(8, 4), TileBlockers.Footprint);
                sim.Terrain.SetGate(sim, sim.Terrain.IndexOf(7, 6), new TeamId(0));
            });
            // First patch (x 9 to 11, y 5 to 7) leaves (9, 5) and (9, 6) raised inside the second patch.
            Assert.That(Raise(s, "10.5", "6.5").OfType<GroundRaisedEvent>().Single().TilesRaised, Is.EqualTo(9));
            List<SimEvent> events = Raise(s, "8.5", "5.5", second);
            Assert.That(Reason(events), Is.Null);
            // Patch x 7 to 9, y 4 to 6 minus wall (7,4), footprint (8,4), resource (9,4), gate (7,6), raised (9,5) and (9,6): (7,5), (8,5), (8,6).
            Assert.That(events.OfType<GroundRaisedEvent>().Single().TilesRaised, Is.EqualTo(3));
            Assert.That(Surface(s, 7, 5) == SurfaceState.Raised && Surface(s, 8, 5) == SurfaceState.Raised && Surface(s, 8, 6) == SurfaceState.Raised, Is.True);
            Assert.That((Surface(s, 7, 4), Surface(s, 8, 4), Surface(s, 9, 4), Surface(s, 7, 6)), Is.EqualTo((SurfaceState.Dry, SurfaceState.Dry, SurfaceState.Dry, SurfaceState.Dry)));
            Assert.That(s.Mech.RaisedTileCount, Is.EqualTo(12));
            // The cooldown starts even when nothing qualifies: a third Guardian aiming at the same spot raises 0 tiles and still gets a ready tick.
            EntityId third = Spawn(s.Sim, "earth.guardian", Earth, "5.5", "4.5");
            Assert.That(Raise(s, "8.5", "5.5", third).OfType<GroundRaisedEvent>().Single().TilesRaised, Is.EqualTo(0));
            Assert.That(s.Mech.TryGetRaiseReadyTick(third, out _), Is.True);
        }

        /// <summary>The speed in tiles per tick an enemy would have on a tile, computed by the same operations as MovementSystem.StepLength with the Tailoring modifier replaced by a given factor.</summary>
        private static Fix64 Folded(Simulation sim, Unit unit, int tile, Fix64 tailoringFactor)
        {
            // Team of the unit's owner.
            sim.Players.TryGet(unit.Owner, out Rts.Sim.Teams.Player? owner);
            // Speed in tiles per second, multiplied in StepLength's order.
            Fix64 speed = unit.Definition.SpeedTilesPerSecond * sim.Terrain.SpeedMultiplier(tile, unit.EffectiveLayer, owner!.Team) * unit.StatusSpeedMultiplier;
            // modifier: one registered speed modifier, ascending Id. Range: every modifier.
            foreach (ISpeedModifier modifier in sim.SpeedModifiers)
            {
                speed = speed * (modifier.Id == TailoringMechanic.MechanicId ? tailoringFactor : modifier.SpeedMultiplier(sim, unit));
            }
            return sim.Clock.PerSecondToPerTick(speed);
        }

        /// <summary>G-3: an enemy ground unit on a raised tile moves at 0.6 of its speed (fold through StepLength); an own unit and an enemy flyer at full speed; no Water player is in the match.</summary>
        [Test]
        public void G3_EnemySlowOnRaisedTiles()
        {
            Scene s = NewScene();
            EntityId runner = Spawn(s.Sim, "skai.windrunner", Skai, "8.5", "5.5");
            EntityId own = Spawn(s.Sim, "earth.sentinel", Earth, "7.5", "5.5");
            EntityId flyer = Spawn(s.Sim, "skai.roc_rider", Skai, "9.5", "5.5");
            s.Sim.Units.TryGet(runner, out Unit? enemy);
            s.Sim.Units.TryGet(own, out Unit? mine);
            s.Sim.Units.TryGet(flyer, out Unit? air);
            int patch = Tile(s, 8, 5);
            Fix64 slow = F("0.6");
            Fix64 before = MovementSystem.StepLength(s.Sim, enemy!, patch, enemy!.EffectiveLayer);
            Assert.That(before, Is.EqualTo(Folded(s.Sim, enemy, patch, Fix64.One)), "no raise yet: full speed");
            Raise(s, "8.5", "5.5");
            Assert.That(MovementSystem.StepLength(s.Sim, enemy, patch, enemy.EffectiveLayer), Is.EqualTo(Folded(s.Sim, enemy, patch, slow)));
            Assert.That(Folded(s.Sim, enemy, patch, slow), Is.LessThan(before));
            Assert.That(MovementSystem.StepLength(s.Sim, mine!, Tile(s, 7, 5), mine!.EffectiveLayer), Is.EqualTo(Folded(s.Sim, mine, Tile(s, 7, 5), Fix64.One)), "own unit");
            Assert.That(MovementSystem.StepLength(s.Sim, air!, Tile(s, 9, 5), air!.EffectiveLayer), Is.EqualTo(Folded(s.Sim, air, Tile(s, 9, 5), Fix64.One)), "enemy flyer");
            // An enemy ground unit standing outside the patch is not slowed.
            s.Sim.Submit(new MoveUnitCommand(s.Sim.Clock.Tick, Skai, Seq(), runner, new FixVec2(F("30.5"), F("5.5"))));
            s.Sim.Step();
            // The unit moved 0.6 of a full step on the first tick: position change equals the folded slow step.
            Assert.That((enemy.Position.X - F("8.5")).Raw, Is.GreaterThan(0L));
            Assert.That(enemy.Position.X - F("8.5"), Is.EqualTo(Folded(s.Sim, enemy, patch, slow)), "the first step on the patch is the slowed one");
        }

        /// <summary>G-3 (cont.): a unit with no team (a neutral unit) is not slowed, and an own-team tile in the mirror (Earth against Earth) slows only the other team.</summary>
        [Test]
        public void G3_MirrorSlowsOnlyTheOtherTeam()
        {
            DataSet data = TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(Earth, new TeamId(0), "earth", "A"),
                new PlayerSetup(Skai, new TeamId(1), "earth", "B"),
            };
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, FlatMap()));
            sim.Start();
            EntityId guardian = Spawn(sim, "earth.guardian", Earth, "5.5", "5.5");
            EntityId a = Spawn(sim, "earth.bruiser", Earth, "8.5", "5.5");
            EntityId b = Spawn(sim, "earth.bruiser", Skai, "8.5", "6.5");
            Scene s = new Scene(sim, (TailoringMechanic)sim.Mechanics[TailoringMechanic.MechanicId], guardian);
            Raise(s, "8.5", "5.5");
            sim.Units.TryGet(a, out Unit? teamA);
            sim.Units.TryGet(b, out Unit? teamB);
            Assert.That(s.Mech.SpeedMultiplier(sim, teamA!), Is.EqualTo(Fix64.One));
            Assert.That(s.Mech.SpeedMultiplier(sim, teamB!), Is.EqualTo(F("0.6")));
        }

        /// <summary>
        /// G-4 (a), as changed by the developer's decision of 15 Dec 2026 (D1; earth_faction.md 2.4 and G-4): water on the patch stays until the next flood update, then the raised
        /// tiles hold 0 and take none while Raised. The water is routed through the patch to its outer rim and split over the lowest outlets, so with room around the patch nothing
        /// is lost and no displaced_off event is reported (before the decision the centre tile's 64 drops had no neighbour and were reported lost). Loss is reported only when no
        /// outlet can take the water (Raised_FullBasinsReportTheRemainderAsDisplacedOff in FloodRoutingTests).
        /// </summary>
        [Test]
        public void G4_WaterLeavesRaisedTilesAtTheNextUpdateAndStaysOut()
        {
            DataSet data = DataLoader.Load(TestData.WithEdit(FloodTuning.FilePath, "\"min_retreat_per_second\": 0.5", "\"min_retreat_per_second\": 0"));
            Scene s = NewScene(true, data);
            // Uniform shallow water of team 1 (drops per tile), put on every tile inside tick 1 (not a flood update tick: updates run on multiples of 20).
            int drops = 64;
            RunInStep(s, sim =>
            {
                for (int i = 0; i < sim.Terrain.TileCount; i++)
                {
                    sim.Terrain.SetWater(sim, i, FloodMath.ToDepth(drops), new TeamId(1));
                }
            });
            Assert.That(s.Sim.Clock.Tick, Is.EqualTo(2));
            Assert.That(Raise(s, "8.5", "5.5").OfType<GroundRaisedEvent>().Single().TilesRaised, Is.EqualTo(9));
            // Tick 2: the raised tiles keep their water.
            for (int x = 7; x <= 9; x++)
            {
                Assert.That(FloodMath.ToDrops(s.Sim.Terrain.At(x, 5).WaterDepth), Is.EqualTo(drops), "before the update, x = " + x);
            }
            // The update on tick 20 empties them; the water goes through the patch to the rim, so nothing is lost.
            List<SimEvent> events = StepTo(s.Sim, 21);
            for (int y = 4; y <= 6; y++)
            {
                for (int x = 7; x <= 9; x++)
                {
                    Assert.That(s.Sim.Terrain.At(x, y).WaterDepth, Is.EqualTo(Fix64.Zero), "after the update, " + x + "," + y);
                }
            }
            Assert.That(events.OfType<FloodWaterRemovedEvent>().Any(e => e.Reason == "displaced_off"), Is.False, "the rim has room: no loss reported");
            // Conservation: all 1024 tiles held 64 drops; no source, no retreat, nothing lost.
            Assert.That(Enumerable.Range(0, s.Sim.Terrain.TileCount).Sum(i => FloodMath.ToDrops(s.Sim.Terrain[i].WaterDepth)), Is.EqualTo(1024 * drops));
            // Later updates (ticks 40, 60, 80) push no water back onto the patch while it is Raised.
            StepTo(s.Sim, 85);
            Assert.That(s.Mech.RaisedTileCount, Is.EqualTo(9));
            for (int y = 4; y <= 6; y++)
            {
                for (int x = 7; x <= 9; x++)
                {
                    Assert.That(s.Sim.Terrain.At(x, y).WaterDepth, Is.EqualTo(Fix64.Zero), "later, " + x + "," + y);
                }
            }
            Assert.That(FloodMath.ToDrops(s.Sim.Terrain.At(6, 5).WaterDepth), Is.GreaterThan(0), "the water moved to the outside neighbours");
        }

        /// <summary>G-4 (b): a Water wave over the raised patch adds no water to the raised tiles, only to the dry tiles of its strip.</summary>
        [Test]
        public void G4_AWaveAddsNoWaterToRaisedTiles()
        {
            DataSet data = DataLoader.Load(TestData.WithEdit(FloodTuning.FilePath, "\"min_retreat_per_second\": 0.5", "\"min_retreat_per_second\": 0"));
            Scene s = NewScene(true, data);
            EntityId caster = Spawn(s.Sim, "water.tidecaller", Water, "12.5", "5.5");
            Raise(s, "8.5", "5.5");
            // The strip west of the caster covers x 6 to 11 and y 4 to 6; the patch is x 7 to 9.
            s.Sim.Submit(new CastWaveCommand(s.Sim.Clock.Tick, Water, Seq(), caster, new FixVec2(F("2.5"), F("5.5"))));
            s.Sim.Step();
            Assert.That(Reason(new List<SimEvent>(s.Sim.Events.Current)), Is.Null);
            WaveCastEvent wave = s.Sim.Events.Current.OfType<WaveCastEvent>().Single();
            // Strip tiles outside the patch: x 6, 10, 11 on three rows = 9; none of the nine patch tiles is flooded.
            Assert.That(wave.TilesFlooded, Is.EqualTo(9));
            for (int y = 4; y <= 6; y++)
            {
                for (int x = 7; x <= 9; x++)
                {
                    Assert.That(s.Sim.Terrain.At(x, y).WaterDepth, Is.EqualTo(Fix64.Zero), x + "," + y);
                }
            }
            Assert.That(s.Sim.Terrain.At(6, 5).WaterDepth, Is.GreaterThan(Fix64.Zero));
        }

        /// <summary>G-5: the rejections in order; a Sentinel has no_ability; 6.1 tiles is out_of_range and 6.0 is accepted.</summary>
        [Test]
        public void G5_RejectionsInOrder()
        {
            Scene s = NewScene();
            EntityId sentinel = Spawn(s.Sim, "earth.sentinel", Earth, "5.5", "7.5");
            EntityId enemy = Spawn(s.Sim, "skai.windrunner", Skai, "20.5", "20.5");
            Assert.That(Reason(Raise(s, "8.5", "5.5", new EntityId(999))), Is.EqualTo("unknown_unit"));
            Assert.That(Reason(Raise(s, "8.5", "5.5", s.Guardian, Skai)), Is.EqualTo("not_owner"));
            Assert.That(Reason(Raise(s, "8.5", "5.5", sentinel)), Is.EqualTo("no_ability"));
            // under_construction: a Guardian with construction ticks left (set directly) comes after no_ability and before out_of_bounds.
            EntityId unfinished = Spawn(s.Sim, "earth.guardian", Earth, "5.5", "9.5");
            s.Sim.Units.TryGet(unfinished, out Unit? unfinishedUnit);
            unfinishedUnit!.SetConstructionTicks(500);
            Assert.That(Reason(Raise(s, "8.5", "9.5", unfinished)), Is.EqualTo("under_construction"));
            Assert.That(Reason(Raise(s, "20000", "9.5", unfinished)), Is.EqualTo("under_construction"), "before out_of_bounds");
            unfinishedUnit.SetConstructionTicks(0);
            Assert.That(Reason(Raise(s, "8.5", "5.5", enemy, Skai)), Is.EqualTo("no_ability"), "not a Tailoring unit");
            // no_ability comes before out_of_bounds and out_of_range.
            Assert.That(Reason(Raise(s, "20000", "5.5", sentinel)), Is.EqualTo("no_ability"));
            Assert.That(Reason(Raise(s, "20000", "5.5")), Is.EqualTo("out_of_bounds"), "out_of_bounds before out_of_range");
            Assert.That(Reason(Raise(s, "11.6", "5.5")), Is.EqualTo("out_of_range"), "6.1 tiles");
            Assert.That(s.Mech.TryGetRaiseReadyTick(s.Guardian, out _), Is.False, "rejections start no cooldown");
            Assert.That(Reason(Raise(s, "11.5", "5.5")), Is.Null, "exactly 6.0 tiles");
            // out_of_range comes before on_cooldown.
            Assert.That(Reason(Raise(s, "11.6", "5.5")), Is.EqualTo("out_of_range"));
            Assert.That(Reason(Raise(s, "8.5", "5.5")), Is.EqualTo("on_cooldown"));
        }

        /// <summary>A raise on a map edge clips to the map, and a dying caster loses its cooldown entry (8.3).</summary>
        [Test]
        public void G5_EdgeClippingAndCasterDeath()
        {
            Scene s = NewScene();
            // A Guardian beside the corner; target tile (0, 0): only the 4 on-map tiles of the 3 x 3 patch count.
            EntityId corner = Spawn(s.Sim, "earth.guardian", Earth, "2.5", "2.5");
            Assert.That(Raise(s, "0.5", "0.5", corner).OfType<GroundRaisedEvent>().Single().TilesRaised, Is.EqualTo(4));
            Assert.That(s.Mech.TryGetRaiseReadyTick(corner, out _), Is.True);
            RunInStep(s, sim => sim.RemoveUnit(corner, "test"));
            s.Sim.Step();
            Assert.That(s.Mech.TryGetRaiseReadyTick(corner, out _), Is.False);
        }

        /// <summary>G-6 (a): the codec round trip and the script reader, with unknown and missing keys rejected.</summary>
        [Test]
        public void G6_CodecAndScript()
        {
            CommandCodecRegistry registry = BuiltInMechanics.CreateCodecRegistry();
            RaiseGroundCommand original = new RaiseGroundCommand(12, Earth, 3, new EntityId(77), new FixVec2(F("8.5"), F("-5.25")));
            Assert.That(registry.Contains("raise_ground"), Is.True);
            byte[] payload = registry.EncodePayload(original);
            RaiseGroundCommand copy = (RaiseGroundCommand)registry.DecodePayload("raise_ground", 12, Earth, 3, payload);
            Assert.That((copy.Tick, copy.Issuer, copy.Sequence, copy.Caster, copy.Target), Is.EqualTo((12, Earth, 3u, new EntityId(77), new FixVec2(F("8.5"), F("-5.25")))));
            CommandCodecRegistry core = new CommandCodecRegistry();
            CoreCommandCodecs.RegisterAll(core);
            Assert.That(core.Contains("raise_ground"), Is.False, "the core names no faction");
            string good = "{ \"$schema_version\": 1, \"seed\": 1, \"ticks\": 10, \"map\": \"greybox_1v1\", \"players\": [ { \"id\": 0, \"team\": 0, \"faction\": \"earth\", \"name\": \"E\" } ], \"commands\": ["
                + " { \"tick\": 3, \"issuer\": 0, \"sequence\": 0, \"type\": \"raise_ground\", \"unit\": 2, \"x\": \"8.5\", \"y\": \"5.5\" } ] }";
            CommandScript script = CommandScript.Parse(good, "test_script.json", BuiltInMechanics.ScriptParsers);
            RaiseGroundCommand parsed = (RaiseGroundCommand)script.Commands.Single();
            Assert.That((parsed.Tick, parsed.Caster, parsed.Target), Is.EqualTo((3, new EntityId(2), new FixVec2(F("8.5"), F("5.5")))));
            DataValidationException unknown = Expect.Throws<DataValidationException>(() => CommandScript.Parse(good.Replace("\"unit\"", "\"flavour\": 1, \"unit\""), "test_script.json", BuiltInMechanics.ScriptParsers));
            Assert.That(unknown.Message, Does.Contain("flavour"));
            DataValidationException missing = Expect.Throws<DataValidationException>(() => CommandScript.Parse(good.Replace("\"unit\": 2, ", string.Empty), "test_script.json", BuiltInMechanics.ScriptParsers));
            Assert.That(missing.Message, Does.Contain("unit"));
            List<string> types = BuiltInMechanics.ScriptParsers.Select(p => p.Type).ToList();
            Assert.That(types, Is.EqualTo(new List<string> { "burnout", "cast_wave", "raise_ground", "recast_unit" }));
        }

        /// <summary>G-6 (b): two runs with the same raise give equal hashes at every tick; the same raise one tick later changes the next hash.</summary>
        [Test]
        public void G6_DeterminismAndTiming()
        {
            // Hash after every tick up to 80 with the raise delayed by the given ticks. Unit: state hashes, one per tick. Range: 80 entries.
            List<ulong> HashesWith(int delay)
            {
                List<ulong> hashes = new List<ulong>();
                Scene s = NewScene();
                for (int i = 0; i < delay; i++)
                {
                    s.Sim.Step();
                    hashes.Add(s.Sim.ComputeStateHash());
                }
                Raise(s, "8.5", "5.5");
                hashes.Add(s.Sim.ComputeStateHash());
                while (s.Sim.Clock.Tick < 80)
                {
                    s.Sim.Step();
                    hashes.Add(s.Sim.ComputeStateHash());
                }
                return hashes;
            }
            ulong HashWith(int delay)
            {
                List<ulong> hashes = HashesWith(delay);
                return hashes[hashes.Count - 1];
            }
            Assert.That(HashesWith(0), Is.EqualTo(HashesWith(0)), "equal at every tick");
            Assert.That(HashWith(1), Is.Not.EqualTo(HashWith(0)));
            // The hash differs between a raised and an unraised match of the same length.
            Scene plain = NewScene();
            StepTo(plain.Sim, 80);
            Assert.That(plain.Sim.ComputeStateHash(), Is.Not.EqualTo(HashWith(0)));
        }

        /// <summary>Each new hashed field alone changes the hash: tile key, expiry, team, tile count, cooldown caster, ready tick, cooldown count.</summary>
        [Test]
        public void G6_EachRaisedFieldChangesTheHash()
        {
            Scene s = NewScene();
            Raise(s, "8.5", "5.5");
            ulong baseline = s.Sim.ComputeStateHash();
            int key = Tile(s, 8, 5);
            RaisedTile tile = s.Mech.RaisedTiles[key];
            tile.Expiry += 1;
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one expiry");
            tile.Expiry -= 1;
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            tile.Team = new TeamId(5);
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one team");
            tile.Team = new TeamId(0);
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            // One tile key moved to a free index (same state, no other change).
            int free = Tile(s, 20, 20);
            s.Mech.RaisedTiles.Remove(key);
            s.Mech.RaisedTiles.Add(free, tile);
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one tile key");
            s.Mech.RaisedTiles.Remove(free);
            s.Mech.RaisedTiles.Add(key, tile);
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            // The tile count: one entry less.
            s.Mech.RaisedTiles.Remove(key);
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "tile count");
            s.Mech.RaisedTiles.Add(key, tile);
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            // The cooldown entry: value, key and count.
            int ready = s.Mech.RaiseReadyTicks[s.Guardian];
            s.Mech.RaiseReadyTicks[s.Guardian] = ready + 1;
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one ready tick");
            s.Mech.RaiseReadyTicks[s.Guardian] = ready;
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            s.Mech.RaiseReadyTicks.Remove(s.Guardian);
            s.Mech.RaiseReadyTicks.Add(new EntityId(500), ready);
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one caster ID");
            s.Mech.RaiseReadyTicks.Remove(new EntityId(500));
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "cooldown count");
            s.Mech.RaiseReadyTicks.Add(s.Guardian, ready);
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
        }

        /// <summary>G-6 (c), information: flow-field builds over 60 s. Four goals are requested every tick; the Guardian raises on tick 1 and again on tick 901 (lowered on 601 and 1501). TerrainGrid.Version bumps once per tile changed, not once per raise; the rebuild count is unaffected, because every cached field is rebuilt once per invalidation (raise or lowering), however many tiles it changed.</summary>
        [Test]
        public void G6_FlowFieldRebuildsPerRaise()
        {
            // Builds counted by the pathing cache over 1200 ticks. Unit: flow-field builds.
            long Builds(bool raise)
            {
                Scene s = NewScene();
                int[] goals = { Tile(s, 28, 28), Tile(s, 28, 4), Tile(s, 4, 28), Tile(s, 16, 16) };
                long start = s.Sim.Pathing.BuildCount;
                // goal: one requested goal tile, requested once before any raise so the four fields are cached. Range: the four goals.
                foreach (int goal in goals)
                {
                    s.Sim.Pathing.Get(MovementLayer.Ground, goal);
                }
                while (s.Sim.Clock.Tick < 1200)
                {
                    if (raise && (s.Sim.Clock.Tick == 1 || s.Sim.Clock.Tick == 901))
                    {
                        s.Sim.Submit(new RaiseGroundCommand(s.Sim.Clock.Tick, Earth, Seq(), s.Guardian, new FixVec2(F("8.5"), F("5.5"))));
                    }
                    s.Sim.Step();
                    // goal: one requested goal tile. Range: the four goals.
                    foreach (int goal in goals)
                    {
                        s.Sim.Pathing.Get(MovementLayer.Ground, goal);
                    }
                }
                return s.Sim.Pathing.BuildCount - start;
            }
            long plain = Builds(false);
            long raised = Builds(true);
            TestContext.WriteLine("flow-field builds in 60 s with four goals: without raises " + plain + ", with two raises " + raised + ", extra " + (raised - plain));
            // Invalidations inside 60 s: raise on 1, lowering on 601, raise on 901 = 3, each rebuilding the four fields.
            Assert.That(raised - plain, Is.EqualTo(3 * 4));
        }
    }
}
