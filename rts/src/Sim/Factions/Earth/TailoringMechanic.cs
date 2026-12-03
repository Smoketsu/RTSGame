// rts/src/Sim/Factions/Earth/TailoringMechanic.cs
// Earth signature mechanic: Tailoring (spec: rts/docs/specs/earth_faction.md section 2). Attunement (E2): a unit of a Tailoring faction gains resistance
// to a damage type for each hit of that type that lands on it, up to a cap, and the resistance fades while it is not hit. Recasting (E3) is RecastUnitCommand,
// which keeps no state here: the station queue holds it. Raised ground (E5, 2.4): RaiseGroundCommand calls Raise, which turns the dry, open tiles around a point
// into Surface Raised for a while (step 2) and starts the caster's cooldown; step 8.4 lowers expired tiles; the mechanic is also an ISpeedModifier that slows
// enemy ground and water units standing on a tile raised by the other team; the Water mechanic treats a Raised tile as a footprint (W1) so flood water leaves it.
// Part of Rts.Sim.Factions.Earth.
// Attunement runs through the IIncomingHitHook: at landing CombatSystem asks IncomingDamageMultiplier (read-only) and then calls OnHitLanded, which only
// counts the hit in this mechanic's own buffer. Resistance changes only in OnTick (step 8: apply the buffer, fade, clean up, empty the buffer), so every hit of
// one tick sees the same value and the hook changes nothing outside the mechanic.
// Tailoring unit: a unit whose owner's faction has mechanic_id equal to <see cref="MechanicId"/>; the core never names Earth, it compares IDs.
// Every number comes from rts/data/tuning/earth.json. Determinism: SortedDictionary state visited in ascending ID and ordinal type order, Fix64 only, no random
// numbers, no clock.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Rts.Sim.Combat;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Units;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>The Earth faction's Tailoring mechanic plug-in (E2: Attunement; E3: Recasting lives in RecastUnitCommand; E5: raised ground and the enemy slow on it).</summary>
    public sealed class TailoringMechanic : IFactionMechanic, IIncomingHitHook, ISpeedModifier
    {
        /// <summary>The mechanic ID that faction data names in mechanic_id. Range: fixed text "tailoring".</summary>
        public const string MechanicId = "tailoring";

        /// <summary>Attunement entries, one per unit holding any resistance, in ascending unit ID. Range: 0 or more entries.</summary>
        private readonly SortedDictionary<EntityId, AttunementState> _attunement = new SortedDictionary<EntityId, AttunementState>();

        /// <summary>Hits landed this tick on eligible units: victim, damage type (ordinal), count. Filled in step 6, emptied at the end of step 8, empty at hash time. Unit: hits.</summary>
        private readonly SortedDictionary<EntityId, SortedDictionary<string, int>> _hitBuffer = new SortedDictionary<EntityId, SortedDictionary<string, int>>();

        /// <summary>Faction IDs whose mechanic_id is Tailoring, filled at match start. Membership test only.</summary>
        private readonly SortedSet<string> _tailoringFactions = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>Resistance gained per landed hit. Unit: fraction of damage. Range: 0 to 0.1. Set at match start from attunement_gain_per_hit.</summary>
        private Fix64 _gainPerHit;

        /// <summary>Highest resistance per damage type. Unit: fraction of damage. Range: 0 to 1. Set at match start from attunement_cap.</summary>
        private Fix64 _cap;

        /// <summary>Resistance lost per fade step. Unit: fraction of damage. Range: 0 to 0.3. Set at match start from attunement_fade_fraction.</summary>
        private Fix64 _fadeFraction;

        /// <summary>Ticks between fade steps. Unit: ticks. Range: 1 or more. Set at match start from attunement_fade_interval_seconds.</summary>
        private int _fadeIntervalTicks = 1;

        /// <summary>True when structures also gain and use Attunement. Set at match start from attunement_applies_to_structures.</summary>
        private bool _appliesToStructures;

        /// <summary>Raised tiles by tile index, ascending. Range: 0 or more entries; every key is a tile whose Surface is Raised.</summary>
        private readonly SortedDictionary<int, RaisedTile> _raised = new SortedDictionary<int, RaisedTile>();

        /// <summary>First tick on which each raiser may raise again, by unit ID, ascending. Unit: ticks. Range: 1 upward; removed when the unit dies.</summary>
        private readonly SortedDictionary<EntityId, int> _raiseReadyTick = new SortedDictionary<EntityId, int>();

        /// <summary>Unit definition IDs that may raise ground (ordinal), copied from raise_ground_units at match start. Membership test only.</summary>
        private readonly SortedSet<string> _raiseUnits = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>Ticks a raised tile stays raised. Unit: ticks. Range: 1 or more. Set at match start from raise_duration_seconds.</summary>
        private int _raiseDurationTicks = 1;

        /// <summary>Ticks before a raiser may raise again. Unit: ticks. Range: 1 or more. Set at match start from raise_cooldown_seconds.</summary>
        private int _raiseCooldownTicks = 1;

        /// <summary>Chebyshev radius of a raised patch. Unit: tiles. Range: 0 to 4. Set at match start from raise_radius_tiles.</summary>
        private int _raiseRadius;

        /// <summary>Speed multiplier of an enemy ground or water unit on a raised tile. Unit: multiplier of speed. Range: 0.1 to 1. Set at match start from raised_enemy_speed_multiplier.</summary>
        private Fix64 _enemySlow = Fix64.One;

        /// <summary>Stable mechanic ID, equal to <see cref="MechanicId"/>.</summary>
        public string Id => MechanicId;

        /// <summary>Number of units that currently hold Attunement. Range: 0 upward.</summary>
        public int AttunementCount => _attunement.Count;

        /// <summary>The Attunement entries themselves, for the hash-coverage tests only (the test assembly sees internals); production code never writes them outside <see cref="OnTick"/>.</summary>
        internal SortedDictionary<EntityId, AttunementState> Entries => _attunement;

        /// <summary>Reads the tuning, finds the Tailoring factions and registers this object as the incoming-hit hook (its Id is also "tailoring").</summary>
        /// <param name="sim">The simulation being started.</param>
        public void OnMatchStart(Simulation sim)
        {
            // The Earth tuning file, read once. Unit: tuning values (see EarthTuning). Range: validated by the loader.
            EarthTuning earth = sim.Tuning.Earth;
            _gainPerHit = earth.AttunementGainPerHit;
            _cap = earth.AttunementCap;
            _fadeFraction = earth.AttunementFadeFraction;
            _fadeIntervalTicks = Math.Max(1, earth.AttunementFadeIntervalTicks(sim.Clock));
            _appliesToStructures = earth.AttunementAppliesToStructures;
            _raiseUnits.Clear();
            // id: one unit definition ID of raise_ground_units. Range: every listed ID.
            foreach (string id in earth.RaiseGroundUnits)
            {
                _raiseUnits.Add(id);
            }
            _raiseDurationTicks = earth.RaiseDurationTicks(sim.Clock);
            _raiseCooldownTicks = earth.RaiseCooldownTicks(sim.Clock);
            _raiseRadius = earth.RaiseRadiusTiles;
            _enemySlow = earth.RaisedEnemySpeedMultiplier;
            _tailoringFactions.Clear();
            // pair: one faction of the catalog, visited in ascending ID order. Range: every faction of the match's content.
            foreach (KeyValuePair<string, FactionDefinition> pair in sim.Content.Factions)
            {
                if (string.Equals(pair.Value.MechanicId, MechanicId, StringComparison.Ordinal))
                {
                    _tailoringFactions.Add(pair.Key);
                }
            }
            sim.RegisterIncomingHitHook(this);
            sim.RegisterSpeedModifier(this);
        }

        /// <summary>Step 8 of Attunement (earth_faction.md 2.2): 8.1 apply the buffered hits, 8.2 fade, 8.3 drop dead units and empty entries, then empty the buffer.</summary>
        /// <param name="sim">The stepping simulation.</param>
        public void OnTick(Simulation sim)
        {
            if (!sim.IsStepping)
            {
                throw new InvalidOperationException("TailoringMechanic.OnTick can only run inside Simulation.Step.");
            }
            // Current tick. Unit: ticks. Range: 0 upward.
            int tick = sim.Clock.Tick;
            // 8.1: victims ascending, types ordinal. A victim that is no longer alive gains nothing.
            // victim: one buffered victim (key: unit ID, value: hits per damage type), ascending ID. Range: 1 or more victims, or none.
            foreach (KeyValuePair<EntityId, SortedDictionary<string, int>> victim in _hitBuffer)
            {
                if (!IsLive(sim, victim.Key))
                {
                    continue;
                }
                // state: the victim's Attunement entry; null until it gains its first resistance. Range: null or an entry with at least one type.
                AttunementState? state = null;
                _attunement.TryGetValue(victim.Key, out state);
                // hits: one damage type (ordinal order) and the number of hits of it that landed this tick. Unit: hits. Range: 1 or more.
                foreach (KeyValuePair<string, int> hits in victim.Value)
                {
                    // Resistance held against this type before the gain. Unit: fraction. Range: 0 to the cap.
                    Fix64 before = Fix64.Zero;
                    if (state != null)
                    {
                        state.Resistance.TryGetValue(hits.Key, out before);
                    }
                    // Resistance after the gain, held at the cap. Unit: fraction. Range: 0 to the cap.
                    Fix64 after = Fix64.Min(_cap, before + _gainPerHit * hits.Value);
                    if (after <= Fix64.Zero)
                    {
                        continue;
                    }
                    if (state == null)
                    {
                        state = new AttunementState();
                        _attunement.Add(victim.Key, state);
                    }
                    state.Resistance[hits.Key] = after;
                }
                if (state != null)
                {
                    state.LastHitTick = tick;
                }
            }
            // 8.2: fade every entry that was not hit this tick, once each full interval since its last hit.
            // entry: one unit's Attunement entry (unit ID, state), ascending ID. Range: every entry.
            foreach (KeyValuePair<EntityId, AttunementState> entry in _attunement)
            {
                // Ticks since this unit was last hit. Unit: ticks. Range: 0 upward.
                int elapsed = tick - entry.Value.LastHitTick;
                if (elapsed <= 0 || elapsed < _fadeIntervalTicks || elapsed % _fadeIntervalTicks != 0)
                {
                    continue;
                }
                // Damage types of the entry, copied so the dictionary can change while they are visited, ordinal order.
                List<string> types = new List<string>(entry.Value.Resistance.Keys);
                // type: one damage type name of the entry. Range: non-empty text, ordinal order.
                foreach (string type in types)
                {
                    // Resistance after one fade step, never below 0. Unit: fraction. Range: 0 to the cap.
                    Fix64 faded = Fix64.Max(Fix64.Zero, entry.Value.Resistance[type] - _fadeFraction);
                    if (faded == Fix64.Zero)
                    {
                        entry.Value.Resistance.Remove(type);
                    }
                    else
                    {
                        entry.Value.Resistance[type] = faded;
                    }
                }
            }
            // 8.3: units that are gone or hold no resistance lose their entry, ascending.
            // drop: IDs of the entries to remove, ascending. Range: 0 or more IDs of existing entries.
            List<EntityId> drop = new List<EntityId>();
            // entry: one unit's Attunement entry (unit ID, state), ascending ID. Range: every entry.
            foreach (KeyValuePair<EntityId, AttunementState> entry in _attunement)
            {
                if (entry.Value.Resistance.Count == 0 || !IsLive(sim, entry.Key))
                {
                    drop.Add(entry.Key);
                }
            }
            // id: one unit ID to drop. Range: a key of the Attunement entries.
            foreach (EntityId id in drop)
            {
                _attunement.Remove(id);
            }
            _hitBuffer.Clear();
            // Raise cooldowns of casters that are gone are dropped, ascending (8.3).
            // gone: IDs of the cooldown entries to remove, ascending. Range: 0 or more IDs of existing entries.
            List<EntityId> gone = new List<EntityId>();
            // ready: one caster's cooldown entry (unit ID, ready tick), ascending ID. Range: every entry.
            foreach (KeyValuePair<EntityId, int> ready in _raiseReadyTick)
            {
                if (!IsLive(sim, ready.Key))
                {
                    gone.Add(ready.Key);
                }
            }
            // id: one caster ID to drop. Range: a key of the cooldown entries.
            foreach (EntityId id in gone)
            {
                _raiseReadyTick.Remove(id);
            }
            // 8.4: raised tiles whose expiry has come are lowered, ascending tile index; one event for the tick.
            // lower: tile indices to lower, ascending. Range: 0 or more keys of the raised tiles.
            List<int> lower = new List<int>();
            // tile: one raised tile (index, state), ascending index. Range: every raised tile.
            foreach (KeyValuePair<int, RaisedTile> tile in _raised)
            {
                if (tile.Value.Expiry <= tick)
                {
                    lower.Add(tile.Key);
                }
            }
            // index: one tile index to lower. Range: a key of the raised tiles.
            foreach (int index in lower)
            {
                sim.Terrain.SetSurface(sim, index, SurfaceState.Dry);
                _raised.Remove(index);
            }
            if (lower.Count > 0)
            {
                sim.Events.Add(new GroundLoweredEvent(tick, lower.Count));
            }
        }

        /// <summary>True when the unit is a Tailoring unit whose definition is listed in raise_ground_units.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">Any live unit.</param>
        public bool CanRaise(Simulation sim, Unit unit)
        {
            return _raiseUnits.Contains(unit.Definition.Id) && IsTailoringUnit(sim, unit);
        }

        /// <summary>
        /// Applies a validated raise (earth_faction.md 2.4): every on-map tile within the Chebyshev radius of the target's tile, ascending index, that is Dry, has no blockers and
        /// holds no resource field becomes Raised with the caster's team and expiry tick + duration; Raised tiles are skipped. Then the caster's ready tick is tick + cooldown
        /// (also when nothing qualified) and one <see cref="GroundRaisedEvent"/> is reported. Called by <see cref="RaiseGroundCommand"/> in step 2 only.
        /// </summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="caster">The raising unit, already validated.</param>
        /// <param name="target">The aimed point. Unit: tiles. Range: inside the world bounds.</param>
        internal void Raise(Simulation sim, Unit caster, FixVec2 target)
        {
            // Current tick. Unit: ticks. Range: 0 upward.
            int tick = sim.Clock.Tick;
            // The live terrain grid that receives the new surface.
            TerrainGrid terrain = sim.Terrain;
            // Team of the caster's owner, stored on every raised tile.
            TeamId team = sim.Players.TryGet(caster.Owner, out Player? owner) ? owner.Team : TeamId.None;
            // Centre tile of the patch. Unit: tile index. Range: 0 to TileCount - 1.
            int centre = terrain.TileOf(target);
            // Tiles raised by this call. Unit: tiles. Range: 0 to 81.
            int raised = 0;
            // Row of the tile being tested, ascending. Unit: tiles. Range: centre row minus radius to plus radius, on the map.
            for (int y = terrain.YOf(centre) - _raiseRadius; y <= terrain.YOf(centre) + _raiseRadius; y++)
            {
                // Column of the tile being tested, ascending. Unit: tiles. Range: centre column minus radius to plus radius, on the map.
                for (int x = terrain.XOf(centre) - _raiseRadius; x <= terrain.XOf(centre) + _raiseRadius; x++)
                {
                    if (!terrain.Contains(x, y))
                    {
                        continue;
                    }
                    // Index of the tile being tested. Unit: tile index. Range: 0 to TileCount - 1.
                    int index = terrain.IndexOf(x, y);
                    // The tile being tested. Unit: one tile.
                    TerrainTile tile = terrain[index];
                    if (tile.Surface != SurfaceState.Dry || tile.Blockers != TileBlockers.None || HasResourceField(sim, x, y))
                    {
                        continue;
                    }
                    terrain.SetSurface(sim, index, SurfaceState.Raised);
                    _raised.Add(index, new RaisedTile(tick + _raiseDurationTicks, team));
                    raised++;
                }
            }
            _raiseReadyTick[caster.Id] = tick + _raiseCooldownTicks;
            sim.Events.Add(new GroundRaisedEvent(tick, caster.Id, caster.Owner, target, raised));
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
        /// Speed modifier (earth_faction.md 2.4): <c>raised_enemy_speed_multiplier</c> when the unit's effective layer is Ground or Water, its owner has a team, and the tile under its
        /// centre is raised by a different team; otherwise one. Read-only; own units and flyers are unaffected.
        /// </summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">The moving unit.</param>
        public Fix64 SpeedMultiplier(Simulation sim, Unit unit)
        {
            if (_raised.Count == 0 || unit.EffectiveLayer == MovementLayer.Air
                || !sim.Players.TryGet(unit.Owner, out Player? owner) || !owner.Team.IsValid)
            {
                return Fix64.One;
            }
            return _raised.TryGetValue(sim.Terrain.TileOf(unit.Position), out RaisedTile? tile) && tile.Team != owner.Team ? _enemySlow : Fix64.One;
        }

        /// <summary>Tick on which a raiser may raise again, or false when it has no cooldown entry (never raised, or gone). Unit: ticks. For the UI and tests.</summary>
        /// <param name="id">The unit's ID.</param>
        /// <param name="readyTick">The first tick on which another raise is accepted, when found. Range: 1 upward.</param>
        public bool TryGetRaiseReadyTick(EntityId id, out int readyTick)
        {
            return _raiseReadyTick.TryGetValue(id, out readyTick);
        }

        /// <summary>Number of tiles that are raised now. Range: 0 upward. For the UI and tests.</summary>
        public int RaisedTileCount => _raised.Count;

        /// <summary>The raised tiles and their state, for the hash-coverage tests only (the test assembly sees internals); production code never writes them outside this class.</summary>
        internal SortedDictionary<int, RaisedTile> RaisedTiles => _raised;

        /// <summary>The raise cooldown entries, for the hash-coverage tests only (the test assembly sees internals).</summary>
        internal SortedDictionary<EntityId, int> RaiseReadyTicks => _raiseReadyTick;

        /// <summary>
        /// Writes the hash layout of earth_faction.md 2.6: Attunement entry count, then per entry ascending ID, last-hit tick, type count and per type (ordinal) name and
        /// resistance; the hit-buffer count (0 at hash time); then the raised-tile count and per tile ascending index, expiry and team; then the raise-cooldown count and per caster ascending ID and ready tick.
        /// </summary>
        /// <param name="hasher">The state hasher of the running hash.</param>
        public void WriteHash(StateHasher hasher)
        {
            hasher.Write(_attunement.Count);
            foreach (KeyValuePair<EntityId, AttunementState> entry in _attunement)
            {
                hasher.Write(entry.Key);
                hasher.Write(entry.Value.LastHitTick);
                hasher.Write(entry.Value.Resistance.Count);
                foreach (KeyValuePair<string, Fix64> type in entry.Value.Resistance)
                {
                    hasher.Write(type.Key);
                    hasher.Write(type.Value);
                }
            }
            hasher.Write(_hitBuffer.Count);
            hasher.Write(_raised.Count);
            foreach (KeyValuePair<int, RaisedTile> tile in _raised)
            {
                hasher.Write(tile.Key);
                hasher.Write(tile.Value.Expiry);
                hasher.Write(tile.Value.Team);
            }
            hasher.Write(_raiseReadyTick.Count);
            foreach (KeyValuePair<EntityId, int> ready in _raiseReadyTick)
            {
                hasher.Write(ready.Key);
                hasher.Write(ready.Value);
            }
        }

        /// <summary>Hook: the share of one hit's damage that gets through, <c>1 - resistance</c> for an eligible target holding resistance to the type, else 1. Read-only.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="target">The unit being hit.</param>
        /// <param name="damageType">Damage type name of the weapon. Range: non-empty.</param>
        public Fix64 IncomingDamageMultiplier(Simulation sim, Unit target, string damageType)
        {
            if (_attunement.TryGetValue(target.Id, out AttunementState? state)
                && state.Resistance.TryGetValue(damageType, out Fix64 resistance)
                && IsEligible(sim, target))
            {
                return Fix64.One - resistance;
            }
            return Fix64.One;
        }

        /// <summary>Hook: counts one landed hit for (target, type) in this mechanic's buffer when the target is eligible. Changes nothing else.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="target">The unit that was hit.</param>
        /// <param name="damageType">Damage type name of the weapon. Range: non-empty.</param>
        public void OnHitLanded(Simulation sim, Unit target, string damageType)
        {
            if (!sim.IsStepping)
            {
                throw new InvalidOperationException("TailoringMechanic.OnHitLanded can only run inside Simulation.Step.");
            }
            if (!IsEligible(sim, target))
            {
                return;
            }
            if (!_hitBuffer.TryGetValue(target.Id, out SortedDictionary<string, int>? counts))
            {
                counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
                _hitBuffer.Add(target.Id, counts);
            }
            counts.TryGetValue(damageType, out int count);
            counts[damageType] = count + 1;
        }

        /// <summary>
        /// Attunement of a unit for the UI and tests: resistance per damage type (ordinal order), or false when the unit holds none. The view is live (it follows later steps) but read-only.
        /// </summary>
        /// <param name="id">The unit's ID.</param>
        /// <param name="resistance">A read-only view of the fraction of each type's damage removed, each in (0, the cap], when found; it cannot be cast back to the hashed state.</param>
        public bool TryGetAttunement(EntityId id, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out IReadOnlyDictionary<string, Fix64> resistance)
        {
            if (_attunement.TryGetValue(id, out AttunementState? state))
            {
                resistance = new ReadOnlyDictionary<string, Fix64>(state.Resistance);
                return true;
            }
            resistance = null;
            return false;
        }

        /// <summary>Tick of the last hit that raised a unit's resistance, or false when it has no entry. Unit: ticks. For tests and the UI.</summary>
        /// <param name="id">The unit's ID.</param>
        /// <param name="lastHitTick">The tick when found. Range: 0 upward.</param>
        public bool TryGetLastHitTick(EntityId id, out int lastHitTick)
        {
            if (_attunement.TryGetValue(id, out AttunementState? state))
            {
                lastHitTick = state.LastHitTick;
                return true;
            }
            lastHitTick = 0;
            return false;
        }

        /// <summary>True when the unit's owner is a player of a Tailoring faction (earth_faction.md 2: "Tailoring unit"). Read-only; used by <see cref="RecastUnitCommand"/>.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">Any live unit.</param>
        public bool IsTailoringUnit(Simulation sim, Unit unit)
        {
            return sim.Players.TryGet(unit.Owner, out Player? owner) && _tailoringFactions.Contains(owner.FactionId);
        }

        /// <summary>True when the unit is still in the world with health above 0.</summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="id">The unit's ID. Range: any ID.</param>
        private static bool IsLive(Simulation sim, EntityId id)
        {
            return sim.Units.TryGet(id, out Unit? unit) && unit.Health > Fix64.Zero;
        }

        /// <summary>
        /// Rule 1 of earth_faction.md 2.2: a Tailoring unit that is not a structure target (footprint above 0, or an HQ in state Rooted), or any Tailoring unit when
        /// attunement_applies_to_structures is true.
        /// </summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="unit">The unit that is hit; alive.</param>
        private bool IsEligible(Simulation sim, Unit unit)
        {
            return sim.Players.TryGet(unit.Owner, out Player? owner)
                && _tailoringFactions.Contains(owner.FactionId)
                && (_appliesToStructures || !CombatSystem.IsStructureTarget(unit));
        }
    }
}
