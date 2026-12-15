// rts/src/Sim/Factions/IFloodSourceQuery.cs
// The one shared question "is this unit an active flood source right now?", asked by the Flooding mechanic (to release water) and by
// the Scorching mechanic (to boil the water next to a struck source). Part of Rts.Sim.Factions. The flooding mechanic implements it and
// registers it with Simulation.RegisterFloodSourceQuery at OnMatchStart; the core and Fire only see this interface, so neither names a
// faction (architecture rule 4; developer's decision 15 Dec 2026, D3). It is a pure read of unit and player state and keeps no state.
using Rts.Sim.Units;

namespace Rts.Sim.Factions
{
    /// <summary>Answers whether a unit currently releases flood water.</summary>
    public interface IFloodSourceQuery
    {
        /// <summary>
        /// True when the unit releases water now: its definition has a flood source output, it has a valid owner, it is complete (not under
        /// construction), an HQ only while Rooted, and its owner's faction runs the flooding mechanic. Read-only.
        /// </summary>
        /// <param name="sim">The simulation, for the owner's faction.</param>
        /// <param name="unit">Any live unit.</param>
        bool IsActiveFloodSource(Simulation sim, Unit unit);
    }
}
