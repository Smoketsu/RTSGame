// rts/src/Sim/Factions/Fire/ScorchingMechanic.cs
// Fire signature mechanic: Scorching and Burnout (spec: rts/docs/specs/fire_faction.md section 2 and 2b). Part of Rts.Sim.Factions.Fire.
// Scorching (F2): a strike by a listed Fire unit marks the ground under its target as scorched for a while. At fire time (step 6c) the mechanic is an IShotFiredHook that only
// appends a ScorchRequest to its own buffer; in step 8 OnTick applies the buffer (8.1: scorch tiles, boil shallow and deep water), fades expired tiles (8.2), burns enemy units standing
// on scorched ground once per interval (8.3, never to death) and empties the buffer (8.4). The mechanic is also an ISpeedModifier that slows enemy ground and water units on scorched
// tiles. Scorch lives here, not in TerrainTile.Surface, so scorching never invalidates a flow field (spec 2). Burnout (F3) fills the same hash layout (spec 2.5): the third count is its entries.
// Fire unit: a unit whose owner's faction has mechanic_id equal to <see cref="MechanicId"/>; the core never names Fire, it compares IDs.
// Every number comes from rts/data/tuning/fire.json (<see cref="Rts.Sim.Data.FireTuning"/>). Determinism: SortedDictionary state visited in ascending key order, the request buffer in
// call order (units fire in ascending ID), Fix64 and int only, no random numbers, no clock.
using System;
using System.Collections.Generic;
using Rts.Sim.Combat;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Units;

namespace Rts.Sim.Factions.Fire
{
    /// <summary>The Fire faction's Scorching mechanic plug-in (F2: Scorching; F3 adds Burnout).</summary>
    public sealed class ScorchingMechanic : IFactionMechanic, IShotFiredHook, ISpeedModifier
    {
        /// <summary>The mechanic ID that faction data names in mechanic_id. Range: fixed text "scorching".</summary>
        public const string MechanicId = "scorching";

        /// <summary>Scorched tiles by tile index, ascending. Range: 0 or more entries; every key is a tile on the map.</summary>
        private readonly SortedDictionary<int, ScorchedTile> _scorched = new SortedDictionary<int, ScorchedTile>();

        /// <summary>Scorch requests appended at fire time this tick, in call order. Filled in step 6c, emptied in step 8.4, empty at hash time. Unit: requests.</summary>
        private readonly List<ScorchRequest> _requests = new List<ScorchRequest>();

        /// <summary>Faction IDs whose mechanic_id is Scorching, filled at match start. Membership test only.</summary>
        private readonly SortedSet<string> _fireFactions = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>Unit definition IDs that scorch with every shot (ordinal), copied from scorch_units at match start. Membership test only.</summary>
        private readonly SortedSet<string> _scorchUnits = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>Chebyshev radius of one scorch patch. Unit: tiles. Range: 0 to 2. Set at match start from scorch_radius_tiles.</summary>
        private int _radius;

        /// <summary>Ticks a scorched tile stays scorched. Unit: ticks. Range: 1 or more. Set at match start from scorch_duration_seconds.</summary>
        private int _durationTicks = 1;

        /// <summary>Ticks between burn applications. Unit: ticks. Range: 1 or more. Set at match start from scorch_burn_interval_seconds.</summary>
        private int _burnIntervalTicks = 1;

        /// <summary>Speed multiplier of an enemy ground or water unit on a scorched tile. Unit: multiplier of speed. Range: 0.1 to 1. Set at match start from scorch_enemy_speed_multiplier.</summary>
        private Fix64 _enemySlow = Fix64.One;

        /// <summary>Health lost per burn application. Unit: health points. Range: 0 to 50. Set at match start from scorch_burn_damage.</summary>
        private Fix64 _burnDamage;

        /// <summary>Health burn never takes a unit below. Unit: health points. Range: 1 to 1000. Set at match start from scorch_burn_min_health.</summary>
        private Fix64 _burnMinHealth = Fix64.One;

        /// <summary>True when scorching boils water on the tile. Set at match start from scorch_boils_water.</summary>
        private bool _boilsWater;

        /// <summary>Depth a deep tile is left with when boiled. Unit: depth units. Range: above 0 and below the deep threshold, a multiple of 1/256. Set at match start from scorch_boil_deep_remaining_depth.</summary>
        private Fix64 _boilDeepRemaining;

        /// <summary>Stable mechanic ID, equal to <see cref="MechanicId"/>. Also the Id of the shot hook and the speed modifier.</summary>
        public string Id => MechanicId;

        /// <summary>Number of tiles that are scorched now. Unit: tiles. Range: 0 upward. For the UI and tests.</summary>
        public int ScorchedTileCount => _scorched.Count;

        /// <summary>Derived scorch duration, for tests. Unit: ticks. Range: 1 or more.</summary>
        internal int DurationTicks => _durationTicks;

        /// <summary>Derived burn interval, for tests. Unit: ticks. Range: 1 or more.</summary>
        internal int BurnIntervalTicks => _burnIntervalTicks;

        /// <summary>The scorched tiles and their state, for the hash-coverage tests only (the test assembly sees internals); production code never writes them outside this class.</summary>
        internal SortedDictionary<int, ScorchedTile> ScorchedTiles => _scorched;

        /// <summary>Reads the tuning, finds the Fire factions and registers this object as the shot-fired hook and the speed modifier.</summary>
        /// <param name="sim">The simulation being started.</param>
        public void OnMatchStart(Simulation sim)
        {
            // The Fire tuning file, read once. Unit: tuning values (see FireTuning). Range: validated by the loader.
            FireTuning fire = sim.Tuning.Fire;
            _radius = fire.ScorchRadiusTiles;
            _durationTicks = Math.Max(1, sim.Clock.SecondsToTicks(fire.ScorchDurationSeconds));
            _burnIntervalTicks = Math.Max(1, sim.Clock.SecondsToTicks(fire.ScorchBurnIntervalSeconds));
            _enemySlow = fire.ScorchEnemySpeedMultiplier;
            _burnDamage = fire.ScorchBurnDamage;
            _burnMinHealth = fire.ScorchBurnMinHealth;
            _boilsWater = fire.ScorchBoilsWater;
            _boilDeepRemaining = fire.ScorchBoilDeepRemainingDepth;
            _scorchUnits.Clear();
            // id: one unit definition ID of scorch_units. Range: every listed ID.
            foreach (string id in fire.ScorchUnits)
            {
                _scorchUnits.Add(id);
            }
            _fireFactions.Clear();
            // pair: one faction of the catalog, visited in ascending ID order. Range: every faction of the match's content.
            foreach (KeyValuePair<string, FactionDefinition> pair in sim.Content.Factions)
            {
                if (string.Equals(pair.Value.MechanicId, MechanicId, StringComparison.Ordinal))
                {
                    _fireFactions.Add(pair.Key);
                }
            }
            sim.RegisterShotFiredHook(this);
            sim.RegisterSpeedModifier(this);
        }

        /// <summary>True when the unit's owner is a player of a Scorching faction (spec 2: "Fire unit"). Read-only.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">Any live unit.</param>
        public bool IsFireUnit(Simulation sim, Unit unit)
        {
            return sim.Players.TryGet(unit.Owner, out Player? owner) && _fireFactions.Contains(owner.FactionId);
        }

        /// <summary>
        /// Shot hook (spec 2.2, step 6c): appends a <see cref="ScorchRequest"/> when the attacker is a Fire unit listed in scorch_units, its owner has a valid team and the target is not
        /// airborne. Writes only this mechanic's own request buffer.
        /// </summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="attacker">The unit that fired.</param>
        /// <param name="target">The unit aimed at, at its fire-time position.</param>
        /// <param name="weapon">The weapon that fired. Not used.</param>
        public void OnShotFired(Simulation sim, Unit attacker, Unit target, WeaponDefinition weapon)
        {
            if (!sim.IsStepping)
            {
                throw new InvalidOperationException("ScorchingMechanic.OnShotFired can only run inside Simulation.Step.");
            }
            if (!_scorchUnits.Contains(attacker.Definition.Id) || target.EffectiveLayer == MovementLayer.Air
                || !sim.Players.TryGet(attacker.Owner, out Player? owner) || !_fireFactions.Contains(owner.FactionId) || !owner.Team.IsValid)
            {
                return;
            }
            _requests.Add(new ScorchRequest(owner.Team, attacker.Owner, sim.Terrain.TileOf(target.Position)));
        }

        /// <summary>Step 8 (spec 2.1): 8.1 apply the buffered requests, 8.2 fade expired tiles, 8.3 burn, 8.4 empty the buffer.</summary>
        /// <param name="sim">The stepping simulation.</param>
        public void OnTick(Simulation sim)
        {
            if (!sim.IsStepping)
            {
                throw new InvalidOperationException("ScorchingMechanic.OnTick can only run inside Simulation.Step.");
            }
            // Current tick. Unit: ticks. Range: 0 upward.
            int tick = sim.Clock.Tick;
            ApplyRequests(sim, tick);
            Fade(sim, tick);
            if (tick % _burnIntervalTicks == 0 && _scorched.Count > 0)
            {
                Burn(sim, tick);
            }
            _requests.Clear();
        }

        /// <summary>8.1: scorches the tiles around each request in buffer order (ascending index inside a request) and boils water on them; one event per team.</summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="tick">Current tick. Unit: ticks. Range: 0 upward.</param>
        private void ApplyRequests(Simulation sim, int tick)
        {
            if (_requests.Count == 0)
            {
                return;
            }
            // The live terrain grid.
            TerrainGrid terrain = sim.Terrain;
            // Tiles set or refreshed this tick per team, ascending team and ascending tile. Range: 0 or more teams.
            SortedDictionary<TeamId, SortedSet<int>> touched = new SortedDictionary<TeamId, SortedSet<int>>();
            // request: one buffered request, in call order. Range: every request of the tick.
            foreach (ScorchRequest request in _requests)
            {
                // Rows and columns of the centre tile. Unit: tiles. Range: on the map.
                int cx = terrain.XOf(request.Tile);
                int cy = terrain.YOf(request.Tile);
                // Row being tested, ascending. Unit: tiles. Range: centre row minus radius to plus radius, on the map.
                for (int y = cy - _radius; y <= cy + _radius; y++)
                {
                    // Column being tested, ascending. Unit: tiles. Range: centre column minus radius to plus radius, on the map.
                    for (int x = cx - _radius; x <= cx + _radius; x++)
                    {
                        if (!terrain.Contains(x, y))
                        {
                            continue;
                        }
                        // Index of the tile being tested. Unit: tile index. Range: 0 to TileCount - 1.
                        int index = terrain.IndexOf(x, y);
                        if (terrain[index].Blockers != TileBlockers.None || HasResourceField(sim, x, y))
                        {
                            continue;
                        }
                        _scorched[index] = new ScorchedTile(tick + _durationTicks, request.Team);
                        if (!touched.TryGetValue(request.Team, out SortedSet<int>? tiles))
                        {
                            tiles = new SortedSet<int>();
                            touched.Add(request.Team, tiles);
                        }
                        tiles.Add(index);
                        if (_boilsWater)
                        {
                            // Depth class of the tile now: 0 dry, 1 shallow, 2 deep.
                            int depthClass = terrain.DepthClass(index);
                            if (depthClass == 1)
                            {
                                terrain.SetWater(sim, index, Fix64.Zero, TeamId.None);
                            }
                            else if (depthClass == 2)
                            {
                                terrain.SetWaterDepth(sim, index, _boilDeepRemaining);
                            }
                        }
                    }
                }
            }
            // pair: one team and the tiles it scorched this tick, teams ascending. Range: every team with a tile.
            foreach (KeyValuePair<TeamId, SortedSet<int>> pair in touched)
            {
                sim.Events.Add(new GroundScorchedEvent(tick, pair.Key, new List<int>(pair.Value).AsReadOnly()));
            }
        }

        /// <summary>8.2: removes every scorched tile whose expiry has come, ascending index; one event for the tick.</summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="tick">Current tick. Unit: ticks. Range: 0 upward.</param>
        private void Fade(Simulation sim, int tick)
        {
            // Tiles that fade this tick, ascending. Range: 0 or more keys of the scorched tiles.
            List<int> faded = new List<int>();
            // tile: one scorched tile (index, state), ascending index. Range: every scorched tile.
            foreach (KeyValuePair<int, ScorchedTile> tile in _scorched)
            {
                if (tile.Value.Expiry <= tick)
                {
                    faded.Add(tile.Key);
                }
            }
            // index: one tile index to remove. Range: a key of the scorched tiles.
            foreach (int index in faded)
            {
                _scorched.Remove(index);
            }
            if (faded.Count > 0)
            {
                sim.Events.Add(new ScorchFadedEvent(tick, faded.AsReadOnly()));
            }
        }

        /// <summary>8.3: every eligible enemy unit on a scorched tile, ascending ID, loses scorch_burn_damage health down to the floor; never kills (spec 2.4).</summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="tick">Current tick. Unit: ticks. Range: 0 upward.</param>
        private void Burn(Simulation sim, int tick)
        {
            if (_burnDamage <= Fix64.Zero)
            {
                return;
            }
            // unit: one live unit, ascending ID. Range: every unit.
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.Health <= _burnMinHealth || unit.EffectiveLayer == MovementLayer.Air || unit.Definition.Economy.FootprintTiles > 0
                    || unit.Definition.Hq != null || unit.IsUnderConstruction || unit.IsInvulnerable
                    || !IsOnEnemyScorch(sim, unit))
                {
                    continue;
                }
                // Health before this application, for the event's damage figure. Unit: health points. Range: above the floor to max health.
                Fix64 before = unit.Health;
                unit.SetHealth(Fix64.Max(_burnMinHealth, before - _burnDamage));
                sim.Events.Add(new UnitDamagedEvent(tick, EntityId.None, unit.Id, before - unit.Health, unit.Health));
            }
        }

        /// <summary>True when the unit's owner has a team and the tile under its centre is scorched by a different team.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">The unit to test.</param>
        private bool IsOnEnemyScorch(Simulation sim, Unit unit)
        {
            return sim.Players.TryGet(unit.Owner, out Player? owner) && owner.Team.IsValid
                && _scorched.TryGetValue(sim.Terrain.TileOf(unit.Position), out ScorchedTile? tile) && tile.Team != owner.Team;
        }

        /// <summary>True when the map has a resource field on tile (x, y).</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="x">Tile column. Unit: tiles. Range: on the map.</param>
        /// <param name="y">Tile row. Unit: tiles. Range: on the map.</param>
        private static bool HasResourceField(Simulation sim, int x, int y)
        {
            // field: one resource field of the map, in map order. Range: every field.
            foreach (ResourceField field in sim.Map.ResourceFields)
            {
                if (field.X == x && field.Y == y)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Speed modifier (spec 2.3): scorch_enemy_speed_multiplier when the unit's effective layer is Ground or Water, its owner has a team and the tile under its centre is scorched by a
        /// different team; otherwise one. Read-only; own units and flyers are unaffected.
        /// </summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">The moving unit.</param>
        public Fix64 SpeedMultiplier(Simulation sim, Unit unit)
        {
            if (_scorched.Count == 0 || unit.EffectiveLayer == MovementLayer.Air)
            {
                return Fix64.One;
            }
            return IsOnEnemyScorch(sim, unit) ? _enemySlow : Fix64.One;
        }

        /// <summary>Team and expiry tick of a scorched tile, or false when the tile is not scorched. For the UI and tests.</summary>
        /// <param name="tileIndex">Tile index. Unit: tile index. Range: 0 to tile count - 1.</param>
        /// <param name="team">The scorching team, when found.</param>
        /// <param name="expiryTick">First tick on which the tile fades, when found. Unit: ticks. Range: 1 upward.</param>
        public bool TryGetScorch(int tileIndex, out TeamId team, out int expiryTick)
        {
            if (_scorched.TryGetValue(tileIndex, out ScorchedTile? tile))
            {
                team = tile.Team;
                expiryTick = tile.Expiry;
                return true;
            }
            team = TeamId.None;
            expiryTick = 0;
            return false;
        }

        /// <summary>
        /// Writes the hash layout of spec 2.5: scorched-tile count and per tile ascending index, team and expiry; the request-buffer count (0 at hash time); then the Burnout entry count
        /// (0 until F3 fills it, with its per-entry fields).
        /// </summary>
        /// <param name="hasher">The hasher to write to.</param>
        public void WriteHash(Core.StateHasher hasher)
        {
            hasher.Write(_scorched.Count);
            // tile: one scorched tile (index, state), ascending index. Range: every scorched tile.
            foreach (KeyValuePair<int, ScorchedTile> tile in _scorched)
            {
                hasher.Write(tile.Key);
                hasher.Write(tile.Value.Team.Value);
                hasher.Write(tile.Value.Expiry);
            }
            hasher.Write(_requests.Count);
            // Number of Burnout entries held. Unit: entries. Range: 0 until F3.
            hasher.Write(0);
        }
    }
}
