// rts/src/Sim/Combat/IIncomingHitHook.cs
// Hook that lets a faction mechanic scale the damage its units receive and learn about each hit that lands on them: the
// victim-side twin of IDamageModifier. Part of Rts.Sim.Combat. The core combat system never names a faction (architecture
// rule 4); a mechanic registers its hook at OnMatchStart. Hooks are applied in ascending Id order (ordinal), so the result
// never depends on registration order. specs/earth_faction.md C2.
using Rts.Sim.Core;
using Rts.Sim.Units;

namespace Rts.Sim.Combat
{
    /// <summary>
    /// Scales the damage a unit takes and is told about each landed hit. Registered with
    /// <see cref="Simulation.RegisterIncomingHitHook"/> during <c>OnMatchStart</c>. CombatSystem calls
    /// <see cref="IncomingDamageMultiplier"/> after dome absorption and before the Last Stand check, then
    /// <see cref="OnHitLanded"/> once per UnitDamagedEvent it emits (a hit on an invulnerable target included).
    /// </summary>
    public interface IIncomingHitHook
    {
        /// <summary>Stable ID, unique among incoming-hit hooks; decides application order (ordinal). Range: non-empty text such as "tailoring".</summary>
        string Id { get; }

        /// <summary>
        /// Multiplier on the damage one hit does to <paramref name="target"/>. Unit: fraction (1 means unchanged).
        /// Range: any; CombatSystem clamps a negative answer to 0. Must be deterministic and must not change any state.
        /// </summary>
        /// <param name="sim">The running simulation, for read-only queries.</param>
        /// <param name="target">The unit being hit; alive.</param>
        /// <param name="damageType">Damage type name of the weapon, a key of the combat damage table. Range: non-empty.</param>
        Fix64 IncomingDamageMultiplier(Simulation sim, Unit target, string damageType);

        /// <summary>
        /// Called after the hit's UnitDamagedEvent was emitted, once per hook in ascending Id order. May write only the hook owner's own
        /// (hashed) buffer; must not change units, players or terrain.
        /// </summary>
        /// <param name="sim">The running simulation.</param>
        /// <param name="target">The unit that was hit (its health is already reduced and it may be at 0).</param>
        /// <param name="damageType">Damage type name of the weapon. Range: non-empty.</param>
        void OnHitLanded(Simulation sim, Unit target, string damageType);
    }
}
