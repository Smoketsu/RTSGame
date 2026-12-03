// rts/src/Sim/Combat/IShotFiredHook.cs
// Hook that lets a faction mechanic learn about each shot at the moment it is fired: the attacker-side, fire-time twin of IIncomingHitHook. Part of
// Rts.Sim.Combat. The core combat system never names a faction (architecture rule 4); a mechanic registers its hook at OnMatchStart. Hooks are called in
// ascending Id order (ordinal), so the result never depends on registration order. specs/fire_faction.md FC-1.
using Rts.Sim.Units;

namespace Rts.Sim.Combat
{
    /// <summary>
    /// Told about each shot a unit fires. Registered with <see cref="Simulation.RegisterShotFiredHook"/> during <c>OnMatchStart</c>.
    /// CombatSystem.Fire calls <see cref="OnShotFired"/> once per shot after the dome block and before the hit lands or is queued, so a shell a dome
    /// absorbs in full (which returns early) calls nothing, while a partly absorbed shell, a melee hit, a 0-damage shot and a shot at an ownerless
    /// target call it once.
    /// </summary>
    public interface IShotFiredHook
    {
        /// <summary>Stable ID, unique among shot-fired hooks; decides call order (ordinal). Range: non-empty text such as "scorching".</summary>
        string Id { get; }

        /// <summary>
        /// Called once per shot, in ascending Id order across hooks. May write only the hook owner's own (hashed) buffer; must not change units,
        /// players, terrain or the random number generator, and must not add events.
        /// </summary>
        /// <param name="sim">The running simulation, for read-only queries.</param>
        /// <param name="attacker">The unit that fired; registered, but may already hold Health at or below 0 if it was killed earlier this tick (deaths are removed in step 6d).</param>
        /// <param name="target">The unit aimed at; alive, at its fire-time position.</param>
        /// <param name="weapon">The weapon that fired. Range: the attacker's own weapon definition.</param>
        void OnShotFired(Simulation sim, Unit attacker, Unit target, WeaponDefinition weapon);
    }
}
