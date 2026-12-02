// rts/src/Sim/Factions/Earth/TailoringMechanic.cs
// Earth signature mechanic: Tailoring (spec: rts/docs/specs/earth_faction.md section 2). E2 builds Attunement (E3 adds Recasting as RecastUnitCommand, which keeps no state here: the station queue holds it): a unit of a Tailoring faction gains resistance
// to a damage type for each hit of that type that lands on it, up to a cap, and the resistance fades while it is not hit. Recasting (E3) and raised ground (E5)
// are not built yet; their two hash counts are written as zero. Part of Rts.Sim.Factions.Earth.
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
using Rts.Sim.Teams;
using Rts.Sim.Units;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>The Earth faction's Tailoring mechanic plug-in (E2: Attunement; Recasting and raised ground follow in later packages).</summary>
    public sealed class TailoringMechanic : IFactionMechanic, IIncomingHitHook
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
        }

        /// <summary>
        /// Writes the hash layout of earth_faction.md 2.6: Attunement entry count, then per entry ascending ID, last-hit tick, type count and per type (ordinal) name and
        /// resistance; the hit-buffer count (0 at hash time); then the raised-tile count and raise-cooldown count, both zero until E5.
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
            hasher.Write(0);
            hasher.Write(0);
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
