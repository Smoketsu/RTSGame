// rts/tests/Sim.Tests/Fire/ScorchingTests.cs
// Acceptance tests S-1 to S-15 of rts/docs/specs/fire_faction.md (package F2, Scorching), plus the hash-coverage flips of every new hashed field. Part of Rts.Sim.Tests.
// Set-up (the spec's): shipped data and tuning (20 ticks per second) on a flat 32 x 32 map with no start units; player 0 is Fire (team 0), player 1 the enemy (Skai, team 1, or Earth
// where a test says so), player 2 Water (team 1) and player 3 a second Fire player (team 2) only where a test asks. Real shots are used where the spec says "blow" or "shot"; the
// mechanic's own shot hook is called directly inside a step where a test needs an exact request pattern (several requests in one tick, a dome-free radius test). Scorched tiles are
// inserted directly (internal test access) where a test only needs the slow or the burn.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Earth;
using Rts.Sim.Factions.Fire;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Tests.Data;
using Rts.Sim.Tests.Statuses;
using Rts.Sim.Units;

namespace Rts.Sim.Tests.Fire
{
    /// <summary>Scorching: scorch on strikes, fade, overwrite, slow, burn, boil, pathing cost, determinism and hash coverage.</summary>
    [TestFixture]
    public sealed class ScorchingTests
    {
        /// <summary>The Fire player. Range: player 0, team 0.</summary>
        internal static readonly PlayerId Fire = new PlayerId(0);

        /// <summary>The enemy player (Skai, or Earth where asked). Range: player 1, team 1.</summary>
        internal static readonly PlayerId Enemy = new PlayerId(1);

        /// <summary>The Water player (same team as the enemy). Range: player 2, team 1.</summary>
        internal static readonly PlayerId Water = new PlayerId(2);

        /// <summary>The second Fire player, in a team of its own. Range: player 3, team 2.</summary>
        internal static readonly PlayerId FireB = new PlayerId(3);

        /// <summary>Sequence number of the next command the tests issue. Unit: count. Range: 1 upward.</summary>
        internal static uint _sequence = 4000;

        /// <summary>Ticks a scorch lasts at the shipped tuning (8 s at 20 ticks per second). Unit: ticks.</summary>
        internal const int DurationTicks = 160;

        /// <summary>One test scene: the simulation, the mechanic and every event since the start.</summary>
        internal sealed class Scene
        {
            /// <summary>The started simulation.</summary>
            public Simulation Sim { get; }

            /// <summary>The Scorching mechanic of the match.</summary>
            public ScorchingMechanic Mech { get; }

            /// <summary>Every event of every step so far, oldest first.</summary>
            public List<SimEvent> Log { get; } = new List<SimEvent>();

            /// <summary>Builds the scene from its parts.</summary>
            public Scene(Simulation sim, ScorchingMechanic mech)
            {
                Sim = sim;
                Mech = mech;
            }

            /// <summary>Steps one tick and appends its events to <see cref="Log"/>.</summary>
            public void Step()
            {
                Sim.Step();
                Log.AddRange(Sim.Events.Current);
            }

            /// <summary>Steps until the given tick has been stepped (the clock then reads that tick + 1).</summary>
            /// <param name="lastTick">The last tick to step. Unit: ticks. Range: 0 upward.</param>
            public void StepTo(int lastTick)
            {
                while (Sim.Clock.Tick <= lastTick)
                {
                    Step();
                }
            }
        }

        /// <summary>The next command sequence number.</summary>
        internal static uint Seq()
        {
            return _sequence++;
        }

        /// <summary>A fixed-point value from decimal text.</summary>
        internal static Fix64 F(string text)
        {
            return Fix64.Parse(text);
        }

        /// <summary>The flat 32 x 32 map with three spawns and the given resource fields.</summary>
        /// <param name="fields">Resource fields, or null for none.</param>
        internal static MapDefinition FlatMap(List<ResourceField>? fields = null)
        {
            return new MapDefinition("s_flat", "S Flat", 32, 32, new List<FixVec2> { FixVec2.FromInts(1, 1), FixVec2.FromInts(30, 30), FixVec2.FromInts(30, 1) },
                null, null, fields, null);
        }

        /// <summary>Loads the shipped data with text edits applied, each to the first occurrence in its file; a missing file or text fails the test.</summary>
        /// <param name="edits">(data-relative path, text to replace, replacement) triples, applied in order.</param>
        internal static DataSet Edited(params (string Path, string From, string To)[] edits)
        {
            // The real files, edited below.
            List<DataSourceFile> files = TestData.ReadAll();
            // edit: one text edit. Range: every edit given.
            foreach ((string path, string from, string to) in edits)
            {
                // Position of the file in the list, or -1.
                int at = files.FindIndex(f => f.Path == path);
                Assert.That(at, Is.GreaterThanOrEqualTo(0), "data file " + path);
                // Position of the text to replace in the file.
                int where = files[at].Text.IndexOf(from, System.StringComparison.Ordinal);
                Assert.That(where, Is.GreaterThanOrEqualTo(0), "text '" + from + "' in " + path);
                files[at] = new DataSourceFile(path, files[at].Text.Substring(0, where) + to + files[at].Text.Substring(where + from.Length));
            }
            return DataLoader.Load(files);
        }

        /// <summary>Builds the scene of the file header; no tick has run.</summary>
        /// <param name="data">Data to use, or null for the shipped data.</param>
        /// <param name="enemyFaction">Faction ID of player 1.</param>
        /// <param name="water">True to add the Water player (player 2, team 1).</param>
        /// <param name="mirror">True to add the second Fire player (player 3, team 2).</param>
        /// <param name="fields">Resource fields of the map, or null.</param>
        /// <param name="ticksPerSecond">Tick rate, or 0 for the data's.</param>
        internal static Scene NewScene(DataSet? data = null, string enemyFaction = "skai", bool water = false, bool mirror = false, List<ResourceField>? fields = null, int ticksPerSecond = 0)
        {
            data = data ?? TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(Fire, new TeamId(0), "fire", "Fire"),
                new PlayerSetup(Enemy, new TeamId(1), enemyFaction, "Enemy"),
            };
            if (water)
            {
                players.Add(new PlayerSetup(Water, new TeamId(1), "water", "Water"));
            }
            if (mirror)
            {
                players.Add(new PlayerSetup(FireB, new TeamId(2), "fire", "Fire B"));
            }
            MatchSettings settings = ticksPerSecond > 0 ? new MatchSettings(7, ticksPerSecond, 10) : data.CreateMatchSettings(7);
            Simulation sim = new Simulation(new SimulationConfig(settings, data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, FlatMap(fields)));
            sim.Start();
            return new Scene(sim, (ScorchingMechanic)sim.Mechanics[ScorchingMechanic.MechanicId]);
        }

        /// <summary>Spawns units by script commands in the given order on the current tick, steps one tick and returns their IDs in that order.</summary>
        /// <param name="s">The scene.</param>
        /// <param name="units">(definition ID, owner, x, y) per unit; x and y in tiles as decimal text.</param>
        internal static List<EntityId> Spawn(Scene s, params (string Definition, PlayerId Owner, string X, string Y)[] units)
        {
            // unit: one unit to spawn. Range: every unit given.
            foreach ((string definition, PlayerId owner, string x, string y) in units)
            {
                s.Sim.Submit(new SpawnUnitCommand(s.Sim.Clock.Tick, PlayerId.None, Seq(), definition, owner, new FixVec2(F(x), F(y))));
            }
            // Events already in the log before this step.
            int before = s.Log.Count;
            s.Step();
            return s.Log.Skip(before).OfType<UnitSpawnedEvent>().Select(e => e.Unit).ToList();
        }

        /// <summary>The live unit with the given ID.</summary>
        internal static Unit U(Scene s, EntityId id)
        {
            Assert.That(s.Sim.Units.TryGet(id, out Unit? unit), Is.True);
            return unit!;
        }

        /// <summary>Runs code inside the next step (as a script command) and steps that tick.</summary>
        internal static void Do(Scene s, System.Action<Simulation> code)
        {
            StatusTestWorld.Run(s.Sim, s.Sim.Clock.Tick, Seq(), code);
            s.Step();
        }

        /// <summary>Tile index of tile (x, y) in the scene's map.</summary>
        internal static int Tile(Scene s, int x, int y)
        {
            return s.Sim.Terrain.IndexOf(x, y);
        }

        /// <summary>Steps until the attacker's first shot has been fired (or finds it already in the log) and returns that tick; the state is then the end of that tick when it was just stepped.</summary>
        /// <param name="s">The scene.</param>
        /// <param name="attacker">The firing unit.</param>
        internal static int StepToShot(Scene s, EntityId attacker)
        {
            for (int i = 0; i < 600; i++)
            {
                ShotFiredEvent? shot = s.Log.OfType<ShotFiredEvent>().FirstOrDefault(e => e.Attacker == attacker);
                if (shot != null)
                {
                    return shot.Tick;
                }
                s.Step();
            }
            Assert.Fail("no shot from " + attacker + " within 600 ticks");
            return -1;
        }

        /// <summary>Calls the mechanic's shot hook for the attacker's weapon on the target, inside a step, then steps (the buffer is applied in the same step). Several pairs are several requests in one tick.</summary>
        /// <param name="s">The scene.</param>
        /// <param name="pairs">(attacker, target) pairs, in call order.</param>
        internal static void HookShots(Scene s, params (EntityId Attacker, EntityId Target)[] pairs)
        {
            Do(s, sim =>
            {
                // pair: one simulated shot. Range: every pair given.
                foreach ((EntityId attacker, EntityId target) in pairs)
                {
                    Unit shooter = U(s, attacker);
                    s.Mech.OnShotFired(sim, shooter, U(s, target), shooter.Definition.Weapon!);
                }
            });
        }

        /// <summary>The ground_scorched events of a log, in order.</summary>
        internal static List<GroundScorchedEvent> ScorchEvents(IEnumerable<SimEvent> log)
        {
            return log.OfType<GroundScorchedEvent>().ToList();
        }

        /// <summary>Puts a scorched tile into the mechanic directly (test access), owned by a team, fading far in the future.</summary>
        internal static void Scorch(Scene s, int tile, byte team)
        {
            s.Mech.ScorchedTiles[tile] = new ScorchedTile(1000000, new TeamId(team));
        }

        /// <summary>S-1: duration 160 ticks and burn interval 20 ticks at 20 ticks per second; 240 and 30 at 30.</summary>
        [Test]
        public void S1_Conversions()
        {
            Scene at20 = NewScene();
            Assert.That((at20.Mech.DurationTicks, at20.Mech.BurnIntervalTicks), Is.EqualTo((160, 20)));
            Scene at30 = NewScene(ticksPerSecond: 30);
            Assert.That((at30.Mech.DurationTicks, at30.Mech.BurnIntervalTicks), Is.EqualTo((240, 30)));
        }

        /// <summary>S-2: a Slagfist blow on an enemy at (10.5, 10.5) on tick T scorches tile (10, 10) for team 0 until T + 160 with one ground_scorched; an Ember Slinger shot scorches nothing; an enemy unit's shot at a Fire unit scorches nothing.</summary>
        [Test]
        public void S2_SlagfistBlowScorchesTheTargetsTile()
        {
            Scene s = NewScene();
            List<EntityId> ids = Spawn(s, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.slagfist", Fire, "9.5", "10.5"));
            int t = StepToShot(s, ids[1]);
            Assert.That(s.Sim.Terrain.TileOf(U(s, ids[0]).Position), Is.EqualTo(Tile(s, 10, 10)), "the target stands on tile (10, 10)");
            Assert.That(s.Mech.TryGetScorch(Tile(s, 10, 10), out TeamId team, out int expiry), Is.True);
            Assert.That((team, expiry), Is.EqualTo((new TeamId(0), t + DurationTicks)));
            Assert.That(s.Mech.ScorchedTileCount, Is.EqualTo(1));
            List<GroundScorchedEvent> events = ScorchEvents(s.Log.Where(e => e.Tick == t));
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That((events[0].Team, events[0].Tiles), Is.EqualTo((new TeamId(0), (IReadOnlyList<int>)new List<int> { Tile(s, 10, 10) })));
        }

        /// <summary>S-2: an Ember Slinger's shots scorch nothing, and a Skai Windrunner's shots at a Fire unit scorch nothing (not a Fire unit).</summary>
        [Test]
        public void S2_OnlyListedFireUnitsScorch()
        {
            Scene s = NewScene();
            List<EntityId> ids = Spawn(s, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.ember_slinger", Fire, "7.5", "10.5"));
            StepToShot(s, ids[1]);
            for (int i = 0; i < 60; i++)
            {
                s.Step();
            }
            Assert.That(s.Log.OfType<ShotFiredEvent>().Any(e => e.Attacker == ids[1]), Is.True, "the Ember Slinger fired");
            Assert.That(s.Log.OfType<ShotFiredEvent>().Any(e => e.Attacker == ids[0]), Is.True, "the Windrunner fired at the Fire unit");
            Assert.That(s.Mech.ScorchedTileCount, Is.EqualTo(0));
            Assert.That(ScorchEvents(s.Log), Is.Empty);
        }

        /// <summary>S-3: with scorch_radius_tiles 1 the nine tiles in ascending index are the patch; a wall, a footprint, a gate and a resource-field tile inside the square are skipped and not reported.</summary>
        [Test]
        public void S3_RadiusPatchSkipsBlockedAndFieldTiles()
        {
            DataSet data = Edited(("tuning/fire.json", "\"scorch_radius_tiles\": 0", "\"scorch_radius_tiles\": 1"));
            Scene s = NewScene(data, fields: new List<ResourceField> { new ResourceField(11, 11, ResourceKind.Common, 1000) });
            List<EntityId> ids = Spawn(s, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.slagfist", Fire, "25.5", "25.5"));
            Do(s, sim =>
            {
                sim.Terrain.AddBlockers(sim, Tile(s, 9, 9), TileBlockers.Wall);
                sim.Terrain.AddBlockers(sim, Tile(s, 10, 9), TileBlockers.Footprint);
                sim.Terrain.SetGate(sim, Tile(s, 11, 9), new TeamId(1));
            });
            // Full square first, on a scene without blockers, to see the nine tiles.
            Scene open = NewScene(data);
            List<EntityId> openIds = Spawn(open, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.slagfist", Fire, "25.5", "25.5"));
            HookShots(open, (openIds[1], openIds[0]));
            List<int> nine = new List<int>();
            for (int y = 9; y <= 11; y++)
            {
                for (int x = 9; x <= 11; x++)
                {
                    nine.Add(Tile(open, x, y));
                }
            }
            Assert.That(ScorchEvents(open.Log).Single().Tiles, Is.EqualTo(nine), "nine tiles, ascending");
            HookShots(s, (ids[1], ids[0]));
            // The five tiles left: (9,10) (10,10) (11,10) (9,11) (10,11).
            List<int> five = new List<int> { Tile(s, 9, 10), Tile(s, 10, 10), Tile(s, 11, 10), Tile(s, 9, 11), Tile(s, 10, 11) };
            Assert.That(ScorchEvents(s.Log).Single().Tiles, Is.EqualTo(five));
            Assert.That(s.Mech.ScorchedTileCount, Is.EqualTo(5));
        }

        /// <summary>S-4: a Magma Mortar shell a Shellback dome absorbs in full scorches nothing; with a pool of 10 it is absorbed in part and scorches the target's tile.</summary>
        [Test]
        public void S4_DomeAbsorbedShellScorchesNothingPartlyAbsorbedScorches()
        {
            // Mortar outside the dome (x 17.5), Windrunner and Shellback inside it; the mortar shoots the nearer armed unit, the Shellback.
            (string, PlayerId, string, string)[] units =
            {
                ("skai.windrunner", Enemy, "10.5", "10.5"), ("water.shellback", Water, "11.5", "10.5"), ("fire.magma_mortar", Fire, "17.5", "10.5"),
            };
            Scene full = NewScene(water: true);
            List<EntityId> a = Spawn(full, units);
            StepToShot(full, a[2]);
            Assert.That(full.Mech.ScorchedTileCount, Is.EqualTo(0), "absorbed in full: nothing");
            Scene part = NewScene(Edited(("units/water/shellback.json", "\"pool\": 150", "\"pool\": 10")), water: true);
            List<EntityId> b = Spawn(part, units);
            int t = StepToShot(part, b[2]);
            ShotFiredEvent shot = part.Log.OfType<ShotFiredEvent>().First(e => e.Attacker == b[2]);
            Assert.That(part.Mech.ScorchedTileCount, Is.EqualTo(1), "absorbed in part: the target's tile");
            Assert.That(part.Mech.TryGetScorch(part.Sim.Terrain.TileOf(U(part, shot.Target).Position), out TeamId team, out int expiry), Is.True);
            Assert.That((team, expiry), Is.EqualTo((new TeamId(0), t + DurationTicks)));
        }

        /// <summary>S-5: a scorching weapon that can hit air: a shot at an airborne Roc Rider scorches nothing; at a grounded one it scorches the Roc's tile.</summary>
        [Test]
        public void S5_AirborneTargetsAreNotScorched()
        {
            DataSet data = Edited(("units/fire/slagfist.json", "\"can_target\": [\"ground\", \"water\"]", "\"can_target\": [\"ground\", \"water\", \"air\"]"));
            Scene air = NewScene(data);
            EntityId roc = Spawn(air, ("skai.roc_rider", Enemy, "10.5", "10.5")).Single();
            EntityId fist = Spawn(air, ("fire.slagfist", Fire, "9.5", "10.5")).Single();
            StepToShot(air, fist);
            Assert.That(U(air, roc).EffectiveLayer, Is.EqualTo(MovementLayer.Air));
            Assert.That(air.Mech.ScorchedTileCount, Is.EqualTo(0), "airborne: nothing");
            Scene ground = NewScene(data);
            EntityId grounded = Spawn(ground, ("skai.roc_rider", Enemy, "10.5", "10.5")).Single();
            // Hold the Roc on the ground before the shooter exists, as the F1 tests do.
            U(ground, grounded).Statuses.SetGrounded(ground.Sim.Clock.Tick + 1000, "t.test");
            U(ground, grounded).SetLayerOverride(MovementLayer.Ground);
            EntityId fist2 = Spawn(ground, ("fire.slagfist", Fire, "9.5", "10.5")).Single();
            int t = StepToShot(ground, fist2);
            Assert.That(ground.Mech.TryGetScorch(ground.Sim.Terrain.TileOf(U(ground, grounded).Position), out TeamId team, out int expiry), Is.True, "grounded: the flyer's tile");
            Assert.That((team, expiry), Is.EqualTo((new TeamId(0), t + DurationTicks)));
        }

        /// <summary>S-6: a scorch is present at the end of T + 159 and gone at T + 160 with one scorch_faded; a second hit on the tile at T + 100 moves the fade to T + 260.</summary>
        [Test]
        public void S6_FadeAndRefresh()
        {
            // The Slagfist's cooldown is raised to 60 s so one blow is all it fires inside the test.
            DataSet data = Edited(("units/fire/slagfist.json", "\"cooldown_seconds\": 1.2", "\"cooldown_seconds\": 60"));
            Scene s = NewScene(data);
            int spawnTick = s.Sim.Clock.Tick;
            List<EntityId> ids = Spawn(s, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.slagfist", Fire, "9.5", "10.5"));
            int t = StepToShot(s, ids[1]);
            int tile = Tile(s, 10, 10);
            s.StepTo(t + 159);
            Assert.That(s.Mech.TryGetScorch(tile, out _, out _), Is.True, "present at the end of T + 159");
            s.Step();
            Assert.That(s.Mech.TryGetScorch(tile, out _, out _), Is.False, "gone at T + 160");
            List<ScorchFadedEvent> faded = s.Log.OfType<ScorchFadedEvent>().ToList();
            Assert.That(faded.Count, Is.EqualTo(1));
            Assert.That((faded[0].Tick, faded[0].Tiles), Is.EqualTo((t + 160, (IReadOnlyList<int>)new List<int> { tile })));
            // Second scene: a second Slagfist's first blow lands on the tile at T + 100 (it fires on the tick after its spawn tick by the same delay as the first did).
            Scene r = NewScene(data);
            List<EntityId> first = Spawn(r, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.slagfist", Fire, "9.5", "10.5"));
            int t0 = StepToShot(r, first[1]);
            int delay = t0 - spawnTick;
            r.StepTo(t0 + 100 - delay - 1);
            EntityId second = Spawn(r, ("fire.slagfist", Fire, "11.5", "10.5")).Single();
            int t2 = StepToShot(r, second);
            Assert.That(t2, Is.EqualTo(t0 + 100), "second blow at T + 100");
            Assert.That(r.Mech.TryGetScorch(tile, out _, out int expiry), Is.True);
            Assert.That(expiry, Is.EqualTo(t0 + 100 + DurationTicks), "fade moved to T + 260");
            r.StepTo(t0 + 160);
            Assert.That(r.Mech.TryGetScorch(tile, out _, out _), Is.True, "still scorched at T + 160");
            r.StepTo(t0 + 260);
            Assert.That(r.Mech.TryGetScorch(tile, out _, out _), Is.False);
        }

        /// <summary>S-7: two Fire players of different teams hit one Skai unit on one tick: the tile belongs to the team of the attacker with the higher ID; swapping the IDs gives it to the other team.</summary>
        [Test]
        public void S7_HigherAttackerIdWinsTheTile()
        {
            // Spawn order decides the IDs: 2 then 3 for the two Slagfists (the target is ID 1).
            Scene a = NewScene(mirror: true);
            List<EntityId> first = Spawn(a, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.slagfist", Fire, "9.4", "10.5"), ("fire.slagfist", FireB, "11.6", "10.5"));
            StepToShot(a, first[2]);
            Assert.That(a.Log.OfType<ShotFiredEvent>().Select(e => e.Tick).Distinct().Count(), Is.EqualTo(1), "both blows land on one tick");
            Assert.That(a.Mech.TryGetScorch(Tile(a, 10, 10), out TeamId winner, out _), Is.True);
            Assert.That(winner, Is.EqualTo(new TeamId(2)), "FireB's Slagfist has the higher ID");
            Scene b = NewScene(mirror: true);
            List<EntityId> swapped = Spawn(b, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.slagfist", FireB, "11.6", "10.5"), ("fire.slagfist", Fire, "9.4", "10.5"));
            StepToShot(b, swapped[2]);
            Assert.That(b.Log.OfType<ShotFiredEvent>().Select(e => e.Tick).Distinct().Count(), Is.EqualTo(1));
            Assert.That(b.Mech.TryGetScorch(Tile(b, 10, 10), out TeamId other, out _), Is.True);
            Assert.That(other, Is.EqualTo(new TeamId(0)), "swapped: Fire's Slagfist now has the higher ID");
        }

        /// <summary>The speed the movement system must give the unit with the scorch factor replaced by <paramref name="scorch"/>: the same left-to-right fold as MovementSystem.StepLength.</summary>
        internal static Fix64 Folded(Simulation sim, Unit unit, Fix64 scorch)
        {
            // Tile and team under the unit, as StepLength reads them.
            int tile = sim.Terrain.TileOf(unit.Position);
            TeamId team = sim.Players.TeamOf(unit.Owner);
            // Speed in tiles per second, folded left to right. Unit: tiles per second.
            Fix64 speed = unit.Definition.SpeedTilesPerSecond * sim.Terrain.SpeedMultiplier(tile, unit.EffectiveLayer, team) * unit.StatusSpeedMultiplier;
            // modifier: one registered speed modifier in ascending Id order. Range: every modifier.
            foreach (ISpeedModifier modifier in sim.SpeedModifiers)
            {
                speed = speed * (modifier.Id == ScorchingMechanic.MechanicId ? scorch : modifier.SpeedMultiplier(sim, unit));
            }
            return sim.Clock.PerSecondToPerTick(speed);
        }

        /// <summary>S-8: an enemy ground unit on a team-0 scorched tile moves at 0.8 x its speed; an own unit, an airborne enemy flyer and an enemy on an unscorched tile at full speed; a grounded enemy flyer and an enemy water unit on a scorched shallow tile at 0.8 x.</summary>
        [Test]
        public void S8_Slow()
        {
            Scene s = NewScene(water: true);
            List<EntityId> ids = Spawn(s, ("skai.windrunner", Enemy, "5.5", "5.5"), ("fire.slagfist", Fire, "5.5", "15.5"), ("skai.roc_rider", Enemy, "5.5", "25.5"),
                ("skai.roc_rider", Enemy, "15.5", "5.5"), ("water.reef_runner", Water, "15.5", "15.5"), ("skai.windrunner", Enemy, "25.5", "5.5"));
            Unit enemy = U(s, ids[0]);
            Unit own = U(s, ids[1]);
            Unit airborne = U(s, ids[2]);
            Unit grounded = U(s, ids[3]);
            Unit swimmer = U(s, ids[4]);
            Unit away = U(s, ids[5]);
            grounded.Statuses.SetGrounded(s.Sim.Clock.Tick + 1000, "t.test");
            grounded.SetLayerOverride(MovementLayer.Ground);
            Do(s, sim => sim.Terrain.SetWater(sim, Tile(s, 15, 15), F("0.25"), new TeamId(1)));
            // Every unit but the one at (25, 5) stands on a team-0 scorched tile.
            foreach (Unit unit in new[] { enemy, own, airborne, grounded, swimmer })
            {
                Scorch(s, s.Sim.Terrain.TileOf(unit.Position), 0);
            }
            Fix64 slow = F("0.8");
            Assert.That(MovementSystem.StepLength(s.Sim, enemy, s.Sim.Terrain.TileOf(enemy.Position), enemy.EffectiveLayer), Is.EqualTo(Folded(s.Sim, enemy, slow)));
            Assert.That(Folded(s.Sim, enemy, slow), Is.LessThan(Folded(s.Sim, enemy, Fix64.One)), "the slow changes the step");
            Assert.That(MovementSystem.StepLength(s.Sim, grounded, s.Sim.Terrain.TileOf(grounded.Position), grounded.EffectiveLayer), Is.EqualTo(Folded(s.Sim, grounded, slow)), "grounded flyer");
            Assert.That(MovementSystem.StepLength(s.Sim, swimmer, s.Sim.Terrain.TileOf(swimmer.Position), swimmer.EffectiveLayer), Is.EqualTo(Folded(s.Sim, swimmer, slow)), "water unit on scorched shallow water");
            Assert.That(swimmer.EffectiveLayer, Is.EqualTo(MovementLayer.Water));
            Assert.That(MovementSystem.StepLength(s.Sim, own, s.Sim.Terrain.TileOf(own.Position), own.EffectiveLayer), Is.EqualTo(Folded(s.Sim, own, Fix64.One)), "own unit");
            Assert.That(MovementSystem.StepLength(s.Sim, airborne, s.Sim.Terrain.TileOf(airborne.Position), airborne.EffectiveLayer), Is.EqualTo(Folded(s.Sim, airborne, Fix64.One)), "airborne flyer");
            Assert.That(MovementSystem.StepLength(s.Sim, away, s.Sim.Terrain.TileOf(away.Position), away.EffectiveLayer), Is.EqualTo(Folded(s.Sim, away, Fix64.One)), "unscorched tile");
        }

        /// <summary>S-9: an enemy light unit on a team-0 tile loses 1 health on each tick with tick % 20 == 0, each with an attacker-less UnitDamagedEvent, and stops at 1; a structure, a Rooted and an Uprooted HQ, a unit under construction, an invulnerable HQ, an own unit and an airborne flyer are untouched; an enemy worker is burned.</summary>
        [Test]
        public void S9_Burn()
        {
            Scene s = NewScene();
            // Far apart so no unit shoots another: enemies in three columns, the only Fire unit in a corner.
            List<EntityId> ids = Spawn(s, ("skai.windrunner", Enemy, "4.5", "4.5"), ("skai.fledgling", Enemy, "4.5", "12.5"), ("skai.wind_baffle", Enemy, "4.5", "20.5"),
                ("skai.great_aerie", Enemy, "14.5", "4.5"), ("skai.great_aerie", Enemy, "14.5", "12.5"), ("skai.great_aerie", Enemy, "14.5", "20.5"),
                ("skai.windrunner", Enemy, "24.5", "4.5"), ("fire.slagfist", Fire, "28.5", "28.5"), ("skai.roc_rider", Enemy, "24.5", "20.5"));
            Unit light = U(s, ids[0]);
            Unit worker = U(s, ids[1]);
            Unit structure = U(s, ids[2]);
            Unit rooted = U(s, ids[3]);
            Unit uprooted = U(s, ids[4]);
            Unit invulnerable = U(s, ids[5]);
            Unit building = U(s, ids[6]);
            Unit own = U(s, ids[7]);
            Unit flyer = U(s, ids[8]);
            rooted.SetHqState(HqState.Rooted, 0);
            uprooted.SetHqState(HqState.Uprooted, 0);
            invulnerable.StartLastStand(100000);
            building.SetConstructionTicks(100000);
            Unit[] all = { light, worker, structure, rooted, uprooted, invulnerable, building, own, flyer };
            foreach (Unit unit in all)
            {
                unit.SetHealth(unit == structure || unit == rooted || unit == uprooted || unit == invulnerable ? unit.Health : F("6"));
                Scorch(s, s.Sim.Terrain.TileOf(unit.Position), 0);
            }
            s.StepTo(120);
            Assert.That(light.Health, Is.EqualTo(Fix64.One), "stops at 1");
            Assert.That(worker.Health, Is.EqualTo(Fix64.One), "an enemy worker is burned");
            // Ticks of the attacker-less damage events of the first unit, and every damage event's attacker.
            List<UnitDamagedEvent> burns = s.Log.OfType<UnitDamagedEvent>().Where(e => e.Target == light.Id).ToList();
            Assert.That(burns.Select(e => e.Tick), Is.EqualTo(new[] { 20, 40, 60 }));
            Assert.That(burns.All(e => e.Attacker == EntityId.None), Is.True);
            // Burn damage is 2 per application (P-010; data/tuning/fire.json): 6 to 4 to 2, then the floor of 1 holds, so the third event removes only 1.
            Assert.That(burns.Select(e => e.Damage), Is.EqualTo(new[] { F("2"), F("2"), F("1") }));
            Assert.That(burns.Select(e => e.RemainingHealth), Is.EqualTo(new[] { F("4"), F("2"), F("1") }));
            foreach (Unit untouched in new[] { structure, rooted, uprooted, invulnerable, building, own, flyer })
            {
                // A unit under construction gains health as it is built, so "untouched" is read from the events: nothing damaged it.
                Assert.That(s.Log.OfType<UnitDamagedEvent>().Any(e => e.Target == untouched.Id), Is.False, untouched.Definition.Id);
            }
        }

        /// <summary>S-10: an Earth unit burned ten times has no Attunement entry.</summary>
        [Test]
        public void S10_BurnNeverAttunes()
        {
            Scene s = NewScene(enemyFaction: "earth");
            EntityId lancer = Spawn(s, ("earth.lancer", Enemy, "10.5", "10.5")).Single();
            Scorch(s, Tile(s, 10, 10), 0);
            s.StepTo(205);
            Assert.That(s.Log.OfType<UnitDamagedEvent>().Count(e => e.Target == lancer), Is.EqualTo(10));
            TailoringMechanic tailoring = (TailoringMechanic)s.Sim.Mechanics[TailoringMechanic.MechanicId];
            Assert.That(tailoring.TryGetAttunement(lancer, out _), Is.False);
            Assert.That(tailoring.AttunementCount, Is.EqualTo(0));
        }

        /// <summary>S-11: boil. A shallow tile (0.25, team 1) scorched becomes 0 with team None; a deep tile (0.75) becomes 0.21875 with team 1; two requests on one deep tile in one tick leave it dry; with scorch_boils_water false nothing changes.</summary>
        [Test]
        public void S11_Boil()
        {
            Scene s = NewScene();
            List<EntityId> ids = Spawn(s, ("fire.slagfist", Fire, "25.5", "25.5"), ("skai.windrunner", Enemy, "5.5", "5.5"), ("skai.windrunner", Enemy, "10.5", "5.5"), ("skai.windrunner", Enemy, "15.5", "5.5"));
            int shallow = Tile(s, 5, 5);
            int deep = Tile(s, 10, 5);
            int twice = Tile(s, 15, 5);
            Do(s, sim =>
            {
                sim.Terrain.SetWater(sim, shallow, F("0.25"), new TeamId(1));
                sim.Terrain.SetWater(sim, deep, F("0.75"), new TeamId(1));
                sim.Terrain.SetWater(sim, twice, F("0.75"), new TeamId(1));
            });
            HookShots(s, (ids[0], ids[1]), (ids[0], ids[2]), (ids[0], ids[3]), (ids[0], ids[3]));
            Assert.That((s.Sim.Terrain[shallow].WaterDepth, s.Sim.Terrain[shallow].WaterTeam), Is.EqualTo((Fix64.Zero, TeamId.None)));
            Assert.That((s.Sim.Terrain[deep].WaterDepth, s.Sim.Terrain[deep].WaterTeam), Is.EqualTo((F("0.21875"), new TeamId(1))));
            Assert.That(s.Sim.Terrain[twice].WaterDepth, Is.EqualTo(Fix64.Zero), "deep to shallow to dry in one tick");
            Assert.That(s.Mech.ScorchedTileCount, Is.EqualTo(3));
            // With boiling off, the same set-up changes no water.
            Scene dry = NewScene(Edited(("tuning/fire.json", "\"scorch_boils_water\": true", "\"scorch_boils_water\": false")));
            List<EntityId> d = Spawn(dry, ("fire.slagfist", Fire, "25.5", "25.5"), ("skai.windrunner", Enemy, "5.5", "5.5"), ("skai.windrunner", Enemy, "10.5", "5.5"));
            Do(dry, sim =>
            {
                sim.Terrain.SetWater(sim, shallow, F("0.25"), new TeamId(1));
                sim.Terrain.SetWater(sim, deep, F("0.75"), new TeamId(1));
            });
            HookShots(dry, (d[0], d[1]), (d[0], d[2]));
            Assert.That(dry.Sim.Terrain[shallow].WaterDepth, Is.EqualTo(F("0.25")));
            Assert.That(dry.Sim.Terrain[deep].WaterDepth, Is.EqualTo(F("0.75")));
            Assert.That(dry.Mech.ScorchedTileCount, Is.EqualTo(2), "still scorched");
        }

        /// <summary>S-12: scorching a dry tile leaves TerrainGrid.Version unchanged; boiling a shallow tile dry advances it once.</summary>
        [Test]
        public void S12_PathingVersion()
        {
            Scene s = NewScene();
            List<EntityId> ids = Spawn(s, ("fire.slagfist", Fire, "25.5", "25.5"), ("skai.windrunner", Enemy, "5.5", "5.5"), ("skai.windrunner", Enemy, "10.5", "5.5"));
            Do(s, sim => sim.Terrain.SetWater(sim, Tile(s, 10, 5), F("0.25"), new TeamId(1)));
            int version = s.Sim.Terrain.Version;
            HookShots(s, (ids[0], ids[1]));
            Assert.That(s.Mech.ScorchedTileCount, Is.EqualTo(1));
            Assert.That(s.Sim.Terrain.Version, Is.EqualTo(version), "a dry tile: no version change");
            HookShots(s, (ids[0], ids[2]));
            Assert.That(s.Sim.Terrain.Version, Is.EqualTo(version + 1), "a boiled shallow tile: one change");
        }

        /// <summary>S-12 (information): flow-field builds in a 60 s fire_smoke run with Scorching on and with scorch_units emptied, four goals requested every tick; the counts go to the test output and the run must stay deterministic.</summary>
        [Test]
        public void S12_FlowFieldRebuildsInformation()
        {
            // Builds counted by the pathing cache over 1200 ticks. Unit: flow-field builds.
            long Builds(DataSet data)
            {
                CommandScript script = CommandScript.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(TestData.FindDataDirectory(), "scripts", "fire_smoke.json")), "scripts/fire_smoke.json", BuiltInMechanics.ScriptParsers);
                Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(script.Seed), data.Content, script.Players, BuiltInMechanics.CreateRegistry(), data.Tuning, data.RequireMap(script.MapId!)));
                sim.Start();
                foreach (Command command in script.Commands)
                {
                    sim.Submit(command);
                }
                // Four goals: the map corners inset by 4 tiles. Unit: tile indices.
                int[] goals =
                {
                    sim.Terrain.IndexOf(4, 4), sim.Terrain.IndexOf(sim.Terrain.Width - 5, 4), sim.Terrain.IndexOf(4, sim.Terrain.Height - 5), sim.Terrain.IndexOf(sim.Terrain.Width - 5, sim.Terrain.Height - 5),
                };
                long start = sim.Pathing.BuildCount;
                while (sim.Clock.Tick < 1200)
                {
                    sim.Step();
                    // goal: one requested goal tile. Range: the four goals.
                    foreach (int goal in goals)
                    {
                        sim.Pathing.Get(MovementLayer.Ground, goal);
                    }
                }
                return sim.Pathing.BuildCount - start;
            }
            long on = Builds(TestData.LoadAll());
            long off = Builds(Edited(("tuning/fire.json", "\"scorch_units\": [\"fire.magma_mortar\", \"fire.pyroclast\", \"fire.slagfist\"]", "\"scorch_units\": []")));
            TestContext.WriteLine("flow-field builds in 60 s of fire_smoke with four goals: Scorching on " + on + ", scorch_units empty " + off + ", extra " + (on - off));
            Assert.That(on, Is.GreaterThanOrEqualTo(off));
            Assert.That(Builds(TestData.LoadAll()), Is.EqualTo(on), "the count is deterministic");
        }

        /// <summary>The state hash after every tick up to tick 120 of a Slagfist-against-Windrunner scene whose pair is spawned after <paramref name="delay"/> idle ticks.</summary>
        internal static List<ulong> HashesWith(int delay)
        {
            Scene s = NewScene();
            // Hashes, one per tick. Range: 120 entries.
            List<ulong> hashes = new List<ulong>();
            for (int i = 0; i < delay; i++)
            {
                s.Step();
                hashes.Add(s.Sim.ComputeStateHash());
            }
            Spawn(s, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.slagfist", Fire, "9.5", "10.5"));
            hashes.Add(s.Sim.ComputeStateHash());
            while (s.Sim.Clock.Tick < 120)
            {
                s.Step();
                hashes.Add(s.Sim.ComputeStateHash());
            }
            return hashes;
        }

        /// <summary>S-13: two runs are equal at every hash tick; a Slagfist blow one tick later changes the next hash.</summary>
        [Test]
        public void S13_Determinism()
        {
            Assert.That(HashesWith(0), Is.EqualTo(HashesWith(0)));
            Assert.That(HashesWith(1).Last(), Is.Not.EqualTo(HashesWith(0).Last()));
            Assert.That(HashesWith(1)[1], Is.Not.EqualTo(HashesWith(0)[1]), "the one-tick-later run differs from the first tick it is spawned in");
        }

        /// <summary>S-14: each hashed field of the scorched set alone changes the state hash and restores it when undone: the tile count, one tile's index, team and expiry.</summary>
        [Test]
        public void S14_EachScorchedFieldChangesTheHash()
        {
            Scene s = NewScene();
            List<EntityId> ids = Spawn(s, ("skai.windrunner", Enemy, "10.5", "10.5"), ("fire.slagfist", Fire, "25.5", "25.5"));
            HookShots(s, (ids[1], ids[0]));
            ulong baseline = s.Sim.ComputeStateHash();
            int key = Tile(s, 10, 10);
            ScorchedTile tile = s.Mech.ScorchedTiles[key];
            tile.Expiry += 1;
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one expiry");
            tile.Expiry -= 1;
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            tile.Team = new TeamId(5);
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one team");
            tile.Team = new TeamId(0);
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            int free = Tile(s, 20, 20);
            s.Mech.ScorchedTiles.Remove(key);
            s.Mech.ScorchedTiles.Add(free, tile);
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "one tile index");
            s.Mech.ScorchedTiles.Remove(free);
            s.Mech.ScorchedTiles.Add(key, tile);
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            s.Mech.ScorchedTiles.Remove(key);
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "tile count");
            s.Mech.ScorchedTiles.Add(key, tile);
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
        }

        /// <summary>S-2 (accepted case): an attacker killed earlier in the same tick (health 0, removed only in step 6d) still fires and still scorches; no health guard.</summary>
        [Test]
        public void S2_AttackerKilledEarlierInTheTickStillScorches()
        {
            Scene s = NewScene();
            List<EntityId> ids = Spawn(s, ("fire.slagfist", Fire, "25.5", "25.5"), ("skai.windrunner", Enemy, "10.5", "10.5"));
            U(s, ids[0]).SetHealth(Fix64.Zero);
            HookShots(s, (ids[0], ids[1]));
            Assert.That(s.Mech.TryGetScorch(Tile(s, 10, 10), out TeamId team, out _), Is.True);
            Assert.That(team, Is.EqualTo(new TeamId(0)));
        }

        /// <summary>S-15: the shot hook and the speed modifier exist only in matches with a Fire player (Skai and Water pins are unchanged because nothing is registered for them).</summary>
        [Test]
        public void S15_HookAndModifierOnlyWithAFirePlayer()
        {
            Scene s = NewScene();
            Assert.That(s.Sim.ShotFiredHooks.Select(h => h.Id), Is.EqualTo(new[] { "scorching" }));
            Assert.That(s.Sim.SpeedModifiers.Select(m => m.Id), Does.Contain("scorching"));
            DataSet data = TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(Fire, new TeamId(0), "skai", "Skai"), new PlayerSetup(Enemy, new TeamId(1), "water", "Water"),
            };
            Simulation plain = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, FlatMap()));
            plain.Start();
            Assert.That(plain.ShotFiredHooks, Is.Empty);
            Assert.That(plain.SpeedModifiers.Select(m => m.Id), Does.Not.Contain("scorching"));
        }
    }
}
