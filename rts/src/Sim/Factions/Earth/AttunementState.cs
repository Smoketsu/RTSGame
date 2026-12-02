// rts/src/Sim/Factions/Earth/AttunementState.cs
// The Attunement state of one unit: the resistance it holds per damage type and the tick it was last hit. Part of Rts.Sim.Factions.Earth
// (spec: rts/docs/specs/earth_faction.md 2.2). Owned by TailoringMechanic, which is the only writer and hashes it (2.6).
using System.Collections.Generic;
using Rts.Sim.Core;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>Attunement progress of one unit. Only <see cref="TailoringMechanic"/> changes it; a unit holds an entry only while it has some resistance.</summary>
    public sealed class AttunementState
    {
        /// <summary>
        /// Resistance per damage type name, ordinal key order. Unit: fraction of that type's damage removed. Range per value: above 0 up to
        /// attunement_cap (a type that fades to 0 is removed); at least one entry while the unit has a state.
        /// </summary>
        public SortedDictionary<string, Fix64> Resistance { get; } = new SortedDictionary<string, Fix64>(System.StringComparer.Ordinal);

        /// <summary>Tick on which a landed hit last raised this unit's resistance; the fade clock counts from it. Unit: ticks. Range: 0 upward.</summary>
        public int LastHitTick { get; internal set; }
    }
}
