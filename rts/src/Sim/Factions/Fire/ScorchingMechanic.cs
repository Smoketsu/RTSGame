// rts/src/Sim/Factions/Fire/ScorchingMechanic.cs
// Fire signature mechanic: Scorching and Burnout (spec: rts/docs/specs/fire_faction.md section 2 and 2b). Part of Rts.Sim.Factions.Fire.
// Scorching (F2): a strike by a listed Fire unit marks the ground under its target as scorched for a while. At fire time (step 6c) the mechanic is an IShotFiredHook that only
// appends a ScorchRequest to its own buffer; in step 8 OnTick applies the buffer (8.1: scorch tiles, boil shallow and deep water), fades expired tiles (8.2), burns enemy units standing
// on scorched ground once per interval (8.3, never to death) and empties the buffer (8.4). The mechanic is also an ISpeedModifier that slows enemy ground and water units on scorched
// tiles. Scorch lives here, not in TerrainTile.Surface, so scorching never invalidates a flow field (spec 2).
// Burnout (F3, spec 2b): BurnoutCommand (step 2) calls StartBurnout, which pays health and opens a burst; while a unit is burning (tick below its EndTick) the mechanic multiplies its speed
// (ISpeedModifier, after the scorch slow) and its outgoing damage (IDamageModifier, at fire time), and the unit's shots scorch like a scorch_units shot. Step 8.5 first ends doused bursts (P-012: an IIncomingHitHook buffers hits of burnout_doused_by_damage_type on burning units), then reports the end of a burst and
// drops entries that are ready again or whose unit is gone. The hash writes the Burnout entries after the request-buffer count (spec 2.5, 2b.5).
// Fire unit: a unit whose owner's faction has mechanic_id equal to <see cref="MechanicId"/>; the core never names Fire, it compares IDs.
// Every tuning number comes from rts/data/tuning/fire.json (<see cref="Rts.Sim.Data.FireTuning"/>); the only fixed number is the drop (1/256 depth unit), taken from the core class WaterDrops. Fire names no other faction: whether a struck unit is an active flood source is asked through the core's IFloodSourceQuery (Simulation.FloodSources).
// Source rule (developer's decision 15 Dec 2026): a request that strikes an active flood source also boils scorch_source_boil_depth_per_hit off the wet, unblocked, same-Height, non-raised, resource-field-free cardinal neighbours of the struck tile, at EVERY scorch radius, after the standard radius loop of the same request (so a source hit takes at most the cap more off a neighbour than an ordinary hit). Determinism: SortedDictionary state visited in ascending key order, the request buffer in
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
    /// <summary>The Fire faction's Scorching mechanic plug-in (F2: Scorching; F3: Burnout).</summary>
    public sealed class ScorchingMechanic : IFactionMechanic, IShotFiredHook, ISpeedModifier, IDamageModifier, IIncomingHitHook
    {
        /// <summary>The mechanic ID that faction data names in mechanic_id. Range: fixed text "scorching".</summary>
        public const string MechanicId = "scorching";

        /// <summary>Scorched tiles by tile index, ascending. Range: 0 or more entries; every key is a tile on the map.</summary>
        private readonly SortedDictionary<int, ScorchedTile> _scorched = new SortedDictionary<int, ScorchedTile>();

        /// <summary>
        /// Scorch requests appended at fire time this tick, in call order. Filled in step 6c, emptied in step 8.4, empty at hash time (only the count is hashed). Unit: requests.
        /// Fields: Request is the team, shooter and struck tile; Source is true when the struck unit was an active flood source at fire time; Delay is the weapon's hit delay,
        /// copied into <see cref="WaterBoiledEvent"/> for presentation only (unit: ticks, range 0 upward; no decision reads it).
        /// </summary>
        private readonly List<(ScorchRequest Request, bool Source, int Delay)> _requests = new List<(ScorchRequest Request, bool Source, int Delay)>();

        /// <summary>Faction IDs whose mechanic_id is Scorching, filled at match start. Membership test only.</summary>
        private readonly SortedSet<string> _fireFactions = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>Unit definition IDs that scorch with every shot (ordinal), copied from scorch_units at match start. Membership test only.</summary>
        private readonly SortedSet<string> _scorchUnits = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>Burnout entries by unit ID, ascending: one per unit that has cast and whose cooldown has not yet run out. Range: 0 or more entries; removed when the unit leaves the world or is ready again.</summary>
        private readonly SortedDictionary<EntityId, BurnoutState> _burnout = new SortedDictionary<EntityId, BurnoutState>();

        /// <summary>Unit definition IDs that may cast Burnout (ordinal), copied from burnout_units at match start. Membership test only.</summary>
        private readonly SortedSet<string> _burnoutUnits = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>Damage type that douses a burning unit, copied from burnout_doused_by_damage_type at match start. Range: empty (off) or a damage type name.</summary>
        private string _dousedBy = "";

        /// <summary>IDs of burning Fire units hit by the dousing damage type this tick, in hit order (duplicates allowed). Filled in step 6 by OnHitLanded, emptied in step 8.5, empty at hash time. Unit: unit IDs.</summary>
        private readonly List<EntityId> _douse = new List<EntityId>();

        /// <summary>Ticks a burst lasts. Unit: ticks. Range: 1 or more. Set at match start from burnout_duration_seconds.</summary>
        private int _burnDurationTicks = 1;

        /// <summary>Ticks from a cast to the next accepted cast. Unit: ticks. Range: the burst length or more. Set at match start from burnout_cooldown_seconds.</summary>
        private int _burnCooldownTicks = 1;

        /// <summary>Share of maximum health a cast costs. Unit: fraction. Range: 0.05 to 0.9. Set at match start from burnout_health_cost_fraction.</summary>
        private Fix64 _burnoutCostFraction;

        /// <summary>Speed multiplier of a burning unit. Unit: multiplier of speed. Range: 1 to 3. Set at match start from burnout_speed_multiplier.</summary>
        private Fix64 _burnoutSpeed = Fix64.One;

        /// <summary>Outgoing damage multiplier of a burning unit. Unit: multiplier of damage. Range: 1 to 4. Set at match start from burnout_damage_multiplier.</summary>
        private Fix64 _burnoutDamage = Fix64.One;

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

        /// <summary>Drops boiled off each eligible neighbour of a struck flood source. Unit: drops (1/256 depth unit). Range: 0 to 256 (0 = source rule off). Set at match start from scorch_source_boil_depth_per_hit.</summary>
        private int _sourceBoilDrops;

        /// <summary>Stable mechanic ID, equal to <see cref="MechanicId"/>. Also the Id of the shot hook, the speed modifier and the damage modifier.</summary>
        public string Id => MechanicId;

        /// <summary>Number of tiles that are scorched now. Unit: tiles. Range: 0 upward. For the UI and tests.</summary>
        public int ScorchedTileCount => _scorched.Count;

        /// <summary>The Burnout entries, for the hash-coverage tests only (the test assembly sees internals); production code never writes them outside this class.</summary>
        internal SortedDictionary<EntityId, BurnoutState> BurnoutEntries => _burnout;

        /// <summary>Entries in the douse buffer, for tests. Unit: hits. Range: 0 upward; 0 after every step.</summary>
        internal int DouseBufferCount => _douse.Count;

        /// <summary>Derived burst length, for tests. Unit: ticks. Range: 1 or more.</summary>
        internal int BurnDurationTicks => _burnDurationTicks;

        /// <summary>Derived cooldown length, for tests. Unit: ticks. Range: burst length or more.</summary>
        internal int BurnCooldownTicks => _burnCooldownTicks;

        /// <summary>Derived scorch duration, for tests. Unit: ticks. Range: 1 or more.</summary>
        internal int DurationTicks => _durationTicks;

        /// <summary>Derived burn interval, for tests. Unit: ticks. Range: 1 or more.</summary>
        internal int BurnIntervalTicks => _burnIntervalTicks;

        /// <summary>The scorched tiles and their state, for the hash-coverage tests only (the test assembly sees internals); production code never writes them outside this class.</summary>
        internal SortedDictionary<int, ScorchedTile> ScorchedTiles => _scorched;

        /// <summary>Reads the tuning, finds the Fire factions and registers this object as the shot-fired hook, the speed modifier and the damage modifier.</summary>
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
            _sourceBoilDrops = WaterDrops.RoundToDrops(fire.ScorchSourceBoilDepthPerHit);
            _burnDurationTicks = Math.Max(1, sim.Clock.SecondsToTicks(fire.BurnoutDurationSeconds));
            _burnCooldownTicks = Math.Max(_burnDurationTicks, sim.Clock.SecondsToTicks(fire.BurnoutCooldownSeconds));
            _burnoutCostFraction = fire.BurnoutHealthCostFraction;
            _burnoutSpeed = fire.BurnoutSpeedMultiplier;
            _burnoutDamage = fire.BurnoutDamageMultiplier;
            _dousedBy = fire.BurnoutDousedByDamageType;
            _burnoutUnits.Clear();
            // id: one unit definition ID of burnout_units. Range: every listed ID.
            foreach (string id in fire.BurnoutUnits)
            {
                _burnoutUnits.Add(id);
            }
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
            sim.RegisterDamageModifier(this);
            sim.RegisterIncomingHitHook(this);
        }

        /// <summary>Incoming-hit hook (P-012): never changes damage. Unit: fraction. Range: always 1.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="target">The unit being hit.</param>
        /// <param name="damageType">Damage type of the weapon. Not used.</param>
        public Fix64 IncomingDamageMultiplier(Simulation sim, Unit target, string damageType)
        {
            return Fix64.One;
        }

        /// <summary>Incoming-hit hook (P-012): a hit of the dousing damage type on a burning unit buffers its ID; step 8.5 ends the burst. Writes only this mechanic's own buffer.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="target">The unit that was hit.</param>
        /// <param name="damageType">Damage type of the weapon. Range: non-empty (the core skips hooks for "").</param>
        public void OnHitLanded(Simulation sim, Unit target, string damageType)
        {
            if (!sim.IsStepping)
            {
                throw new InvalidOperationException("ScorchingMechanic.OnHitLanded can only run inside Simulation.Step.");
            }
            if (string.Equals(damageType, _dousedBy, StringComparison.Ordinal) && IsBurning(sim, target))
            {
                _douse.Add(target.Id);
            }
        }

        /// <summary>True when the unit's owner is a player of a Scorching faction (spec 2: "Fire unit"). Read-only.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">Any live unit.</param>
        public bool IsFireUnit(Simulation sim, Unit unit)
        {
            return sim.Players.TryGet(unit.Owner, out Player? owner) && _fireFactions.Contains(owner.FactionId);
        }

        /// <summary>
        /// Shot hook (spec 2.2, step 6c): appends a <see cref="ScorchRequest"/> when the attacker is a Fire unit that is listed in scorch_units or burning (2b.3), its owner has a valid team and
        /// the target is not airborne. Writes only this mechanic's own request buffer.
        /// </summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="attacker">The unit that fired.</param>
        /// <param name="target">The unit aimed at, at its fire-time position.</param>
        /// <param name="weapon">The weapon that fired, for visual timing.</param>
        public void OnShotFired(Simulation sim, Unit attacker, Unit target, WeaponDefinition weapon)
        {
            if (!sim.IsStepping)
            {
                throw new InvalidOperationException("ScorchingMechanic.OnShotFired can only run inside Simulation.Step.");
            }
            if (!(_scorchUnits.Contains(attacker.Definition.Id) || IsBurning(sim, attacker)) || target.EffectiveLayer == MovementLayer.Air
                || !sim.Players.TryGet(attacker.Owner, out Player? owner) || !_fireFactions.Contains(owner.FactionId) || !owner.Team.IsValid)
            {
                return;
            }
            // True when the target is an active flood source now: the one shared rule of the flooding mechanic (false when no flooding mechanic runs).
            bool source = sim.FloodSources != null && sim.FloodSources.IsActiveFloodSource(sim, target);
            _requests.Add((new ScorchRequest(owner.Team, attacker.Owner, sim.Terrain.TileOf(target.Position)), source, weapon.HitDelayTicks));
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
            BurnoutBookkeeping(sim, tick);
        }

        /// <summary>8.5 (spec 2b.4): per entry in ascending unit ID, drop it when the unit is gone; else report the end of the burst on its end tick, then drop it once the cooldown has run out.</summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="tick">Current tick. Unit: ticks. Range: 0 upward.</param>
        private void BurnoutBookkeeping(Simulation sim, int tick)
        {
            if (_burnout.Count == 0)
            {
                _douse.Clear();
                return;
            }
            // Doused burst first (P-012): end each buffered, still burning unit's burst now (ready tick unchanged), once, ascending ID; the ended event follows in the walk below.
            if (_douse.Count > 0)
            {
                _douse.Sort();
                // id: one buffered unit ID, ascending, duplicates adjacent. Range: every buffered ID.
                foreach (EntityId id in _douse)
                {
                    if (_burnout.TryGetValue(id, out BurnoutState? state) && tick < state.EndTick && sim.Units.TryGet(id, out Unit? doused) && doused.Health > Fix64.Zero)
                    {
                        state.EndTick = tick;
                        sim.Events.Add(new BurnoutDousedEvent(tick, id));
                    }
                }
                _douse.Clear();
            }
            // IDs of the entries to remove, ascending; applied after the walk. Range: 0 or more keys of the entries.
            List<EntityId> remove = new List<EntityId>();
            // entry: one Burnout entry (unit ID, state), ascending ID. Range: every entry.
            foreach (KeyValuePair<EntityId, BurnoutState> entry in _burnout)
            {
                if (!sim.Units.TryGet(entry.Key, out Unit? unit) || unit.Health <= Fix64.Zero)
                {
                    remove.Add(entry.Key);
                    continue;
                }
                if (tick == entry.Value.EndTick)
                {
                    sim.Events.Add(new BurnoutEndedEvent(tick, entry.Key));
                }
                if (tick >= entry.Value.ReadyTick)
                {
                    remove.Add(entry.Key);
                }
            }
            // id: one entry ID to remove. Range: a key of the entries.
            foreach (EntityId id in remove)
            {
                _burnout.Remove(id);
            }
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
            // entry: one buffered request with its source flag and delay, in call order. Range: every request of the tick.
            foreach ((ScorchRequest Request, bool Source, int Delay) entry in _requests)
            {
                // The request's team, shooter and struck tile.
                ScorchRequest request = entry.Request;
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
                            // Water on the tile before boiling. Unit: drops. Range: 0 to the per-tile cap.
                            int before = WaterDrops.ToDrops(terrain[index].WaterDepth);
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
                            // Drops this scorch actually took off the tile. Unit: drops. Range: 0 to the water there before.
                            int removed = before - WaterDrops.ToDrops(terrain[index].WaterDepth);
                            if (removed > 0)
                            {
                                sim.Events.Add(new WaterBoiledEvent(tick, index, removed, entry.Delay));
                            }
                        }
                    }
                }
                // Source rule (developer's decision 15 Dec 2026): runs after the standard loop, at every scorch radius, only when boiling is on and the cap is above 0. After, so that a hit on a source costs each neighbour at most the cap more than an ordinary hit (run first, it could push a deep tile under the deep threshold and the standard loop would then dry it).
                if (_boilsWater && entry.Source && _sourceBoilDrops > 0)
                {
                    // Direction counter in the order N, E, S, W.
                    for (int direction = 0; direction < 4; direction++)
                    {
                        // Cardinal neighbour of the struck tile, -1 off the map. Unit: tile index.
                        int neighbour = terrain.Neighbour(request.Tile, direction);
                        if (neighbour < 0 || terrain[neighbour].Height != terrain[request.Tile].Height
                            || terrain[neighbour].Blockers != TileBlockers.None || terrain[neighbour].Surface == SurfaceState.Raised
                            || HasResourceField(sim, terrain.XOf(neighbour), terrain.YOf(neighbour)))
                        {
                            continue;
                        }
                        // Water on the neighbour now, and the drops this hit takes: at most the cap, at most what is there. Unit: drops.
                        int wet = WaterDrops.ToDrops(terrain[neighbour].WaterDepth);
                        int boiled = Math.Min(wet, _sourceBoilDrops);
                        if (boiled <= 0)
                        {
                            continue;
                        }
                        if (boiled == wet)
                        {
                            terrain.SetWater(sim, neighbour, Fix64.Zero, TeamId.None);
                        }
                        else
                        {
                            terrain.SetWaterDepth(sim, neighbour, WaterDrops.ToDepth(wet - boiled));
                        }
                        sim.Events.Add(new WaterBoiledEvent(tick, neighbour, boiled, entry.Delay));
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
            // Scorch slow first (one when none applies), then the burst factor, one multiplication each (spec 2b.3).
            Fix64 speed = _scorched.Count > 0 && unit.EffectiveLayer != MovementLayer.Air && IsOnEnemyScorch(sim, unit) ? _enemySlow : Fix64.One;
            return IsBurning(sim, unit) ? speed * _burnoutSpeed : speed;
        }

        /// <summary>Damage modifier (spec 2b.3): burnout_damage_multiplier while the attacker is burning, else one. Read-only; applied by the core at fire time.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="attacker">The unit that is hitting.</param>
        public Fix64 OutgoingDamageMultiplier(Simulation sim, Unit attacker)
        {
            return IsBurning(sim, attacker) ? _burnoutDamage : Fix64.One;
        }

        /// <summary>True when the unit has a Burnout entry and the current tick is before its end tick (spec 2b.1). Read-only.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">Any unit.</param>
        internal bool IsBurning(Simulation sim, Unit unit)
        {
            return _burnout.Count > 0 && _burnout.TryGetValue(unit.Id, out BurnoutState? state) && sim.Clock.Tick < state.EndTick;
        }

        /// <summary>True when the unit is a live unit of a Fire owner whose definition is listed in burnout_units (spec 2b.1). Read-only; the AI view and Unity read it.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">Any unit.</param>
        public bool CanBurnout(Simulation sim, Unit unit)
        {
            return unit.Health > Fix64.Zero && _burnoutUnits.Contains(unit.Definition.Id) && IsFireUnit(sim, unit);
        }

        /// <summary>Health a cast costs this unit: maximum health times burnout_health_cost_fraction (one multiplication). Unit: health points. Read-only.</summary>
        /// <param name="unit">Any unit.</param>
        public Fix64 BurnoutHealthCost(Unit unit)
        {
            return unit.Definition.MaxHealth * _burnoutCostFraction;
        }

        /// <summary>The Burnout entry of a unit, or false when it has none (never cast, or dropped). Unit: ticks. For the UI and tests.</summary>
        /// <param name="id">The unit's ID.</param>
        /// <param name="endTick">First tick on which the burst no longer applies, when found. Range: 1 upward.</param>
        /// <param name="readyTick">First tick on which another cast is accepted, when found. Range: <paramref name="endTick"/> upward.</param>
        public bool TryGetBurnout(EntityId id, out int endTick, out int readyTick)
        {
            if (_burnout.TryGetValue(id, out BurnoutState? state))
            {
                endTick = state.EndTick;
                readyTick = state.ReadyTick;
                return true;
            }
            endTick = 0;
            readyTick = 0;
            return false;
        }

        /// <summary>
        /// Starts a validated Burnout (spec 2b.2), at the current tick T: the unit pays its health cost (reported as a UnitDamagedEvent with no attacker), the entry is set to
        /// (T + burst, T + cooldown) and one <see cref="BurnoutStartedEvent"/> follows. Called by <see cref="BurnoutCommand"/> in step 2 only.
        /// </summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="unit">The casting unit, already validated: live, listed, off cooldown, health above the cost.</param>
        internal void StartBurnout(Simulation sim, Unit unit)
        {
            // Current tick T. Unit: ticks. Range: 0 upward.
            int tick = sim.Clock.Tick;
            // Health the cast costs. Unit: health points. Range: above 0, below the unit's health.
            Fix64 cost = BurnoutHealthCost(unit);
            unit.SetHealth(unit.Health - cost);
            sim.Events.Add(new UnitDamagedEvent(tick, EntityId.None, unit.Id, cost, unit.Health));
            _burnout[unit.Id] = new BurnoutState(tick + _burnDurationTicks, tick + _burnCooldownTicks);
            sim.Events.Add(new BurnoutStartedEvent(tick, unit.Id, unit.Owner, cost, tick + _burnDurationTicks, tick + _burnCooldownTicks));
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
        /// Writes the hash layout of spec 2.5 and 2b.5: scorched-tile count and per tile ascending index, team and expiry; the request-buffer count and the douse-buffer count (both 0 at hash time); then the Burnout entry
        /// count and per entry ascending unit ID, end tick and ready tick.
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
            hasher.Write(_douse.Count);
            hasher.Write(_burnout.Count);
            // entry: one Burnout entry (unit ID, state), ascending ID. Range: every entry.
            foreach (KeyValuePair<EntityId, BurnoutState> entry in _burnout)
            {
                hasher.Write(entry.Key);
                hasher.Write(entry.Value.EndTick);
                hasher.Write(entry.Value.ReadyTick);
            }
        }
    }
}
