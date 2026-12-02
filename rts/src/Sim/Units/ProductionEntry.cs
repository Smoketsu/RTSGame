// rts/src/Sim/Units/ProductionEntry.cs
// One entry of a producer's production queue: how long it takes, what was paid for it, the health fraction the new unit
// starts with and which mechanic enqueued it. Part of Rts.Sim.Units. Kept by Unit in a list parallel to ProductionQueue,
// hashed by Unit.WriteHash, and read by hosts and tools through Unit.ProductionEntries (specs/earth_faction.md C1).
using Rts.Sim.Core;

namespace Rts.Sim.Units
{
    /// <summary>Immutable data of one queued production entry (a unit or a research item). Created by <see cref="Unit.EnqueueProduction"/>.</summary>
    public readonly struct ProductionEntry
    {
        /// <summary>Full length of this entry. Unit: ticks. Range: 1 or more. The head's countdown is <see cref="Unit.ProductionTicksRemaining"/>; this is the length it started from.</summary>
        public int Ticks { get; }

        /// <summary>Common resource paid for this entry, refunded in full by cancel_production. Unit: resource units. Range: 0 to 100000.</summary>
        public int PaidCommon { get; }

        /// <summary>Rare resource paid for this entry, refunded in full by cancel_production. Unit: resource units. Range: 0 to 100000.</summary>
        public int PaidRare { get; }

        /// <summary>Share of its maximum health the produced unit starts with. Unit: fraction (Fix64). Range: greater than 0 up to 1; 1 for a normal unit (and for research).</summary>
        public Fix64 HealthFraction { get; }

        /// <summary>ID of the mechanic that enqueued the entry, or empty for train_unit and research. Range: empty, or a registered mechanic ID.</summary>
        public string Origin { get; }

        /// <summary>Builds an entry; <see cref="Unit.EnqueueProduction"/> validates the ranges.</summary>
        /// <param name="ticks">Entry length. Unit: ticks. Range: 1 or more.</param>
        /// <param name="paidCommon">Common resource paid. Unit: resource units. Range: 0 to 100000.</param>
        /// <param name="paidRare">Rare resource paid. Unit: resource units. Range: 0 to 100000.</param>
        /// <param name="healthFraction">Starting health share. Unit: fraction. Range: above 0 up to 1.</param>
        /// <param name="origin">Enqueuing mechanic ID or empty. Range: non-null.</param>
        public ProductionEntry(int ticks, int paidCommon, int paidRare, Fix64 healthFraction, string origin)
        {
            Ticks = ticks;
            PaidCommon = paidCommon;
            PaidRare = paidRare;
            HealthFraction = healthFraction;
            Origin = origin;
        }
    }
}
