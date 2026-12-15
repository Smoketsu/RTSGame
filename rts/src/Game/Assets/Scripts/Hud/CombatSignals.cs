// Short-lived presentation data. A shot is a warning only, never a prediction of lost HP.
using System.Collections.Generic;
using Rts.Game.Presentation;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Events;
using Rts.Sim.Units;
using UnityEngine;
using EntityId = Rts.Sim.Core.EntityId;

namespace Rts.Game.Hud
{
    internal struct CombatSignal
    {
        internal int Landing, HitUntil, ShieldUntil;
        internal float Before;
        internal bool Active(int tick) => Landing > tick || HitUntil > tick || ShieldUntil > tick;
    }

    internal sealed class CombatSignals
    {
        private readonly Dictionary<EntityId, CombatSignal> _active = new Dictionary<EntityId, CombatSignal>();
        private readonly List<EntityId> _expired = new List<EntityId>();
        internal Dictionary<EntityId, CombatSignal>.KeyCollection Targets => _active.Keys;
        internal void Clear() => _active.Clear();
        internal CombatSignal Read(EntityId id) => _active.TryGetValue(id, out var s) ? s : default;

        internal void Record(Simulation sim, PlayerId viewer, SimEvent e)
        {
            EntityId id;
            switch (e)
            {
                case UnitKilledEvent death: _active.Remove(death.Victim); return;
                case ShotFiredEvent shot when !shot.IsMelee && shot.LandTick > shot.Tick: id = shot.Target; break;
                case UnitDamagedEvent damage when damage.Damage > Fix64.Zero: id = damage.Target; break;
                case ShieldDomeHitEvent hit: id = hit.Dome; break;
                default: return;
            }
            TeamId team = sim.Players.TeamOf(viewer);
            if (!sim.Units.TryGet(id, out Unit unit) || !FogView.CanSee(sim, team, unit)) return;
            CombatSignal s = Read(id);
            int until = e.Tick + Mathf.Max(1, sim.Clock.TicksPerSecond * 3 / 4);
            if (e is ShotFiredEvent incoming)
            {
                if (unit.Owner != viewer || !sim.Units.TryGet(incoming.Attacker, out Unit source) ||
                    !FogView.CanSee(sim, team, source)) return;
                s.Landing = Mathf.Max(s.Landing, incoming.LandTick);
            }
            else if (e is UnitDamagedEvent hit)
            {
                float max = unit.Definition.MaxHealth.ToFloatForPresentation();
                if (max <= 0) return;
                float before = (hit.RemainingHealth.ToFloatForPresentation() + hit.Damage.ToFloatForPresentation()) / max;
                // Combine a volley into one strip, with a fixed lifetime even under sustained fire.
                if (s.HitUntil <= e.Tick)
                {
                    s.Before = Mathf.Clamp01(before);
                    s.HitUntil = until;
                }
                else s.Before = Mathf.Max(s.Before, Mathf.Clamp01(before));
            }
            else s.ShieldUntil = until;
            _active[id] = s;
        }

        internal void Prune(Simulation sim, PlayerId viewer)
        {
            _expired.Clear();
            TeamId team = sim.Players.TeamOf(viewer);
            foreach (var pair in _active)
                if (!pair.Value.Active(sim.Clock.Tick) || !sim.Units.TryGet(pair.Key, out Unit unit) ||
                    !FogView.CanSee(sim, team, unit)) _expired.Add(pair.Key);
            foreach (EntityId id in _expired) _active.Remove(id);
        }
    }
}
