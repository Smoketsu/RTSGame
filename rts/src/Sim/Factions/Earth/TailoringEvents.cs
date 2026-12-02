// rts/src/Sim/Factions/Earth/TailoringEvents.cs
// The events of the Tailoring mechanic: a unit was recast at a Shaping Structure (spec: rts/docs/specs/earth_faction.md 2.7). Raised-ground events join in E5.
// They live in the Rts.Sim.Events namespace like every other event so hosts find them in one place. Part of Rts.Sim.Factions.Earth.
using Rts.Sim.Core;

namespace Rts.Sim.Events
{
    /// <summary>A unit was handed to a Shaping Structure to become another unit. Emitted just before the <see cref="UnitRemovedEvent"/> (reason "recast") of the old unit.</summary>
    public sealed class UnitRecastEvent : SimEvent
    {
        /// <summary>The unit that was recast; removed in the same step. Range: any EntityId.</summary>
        public EntityId Unit { get; }

        /// <summary>The Shaping Structure whose queue received the entry. Range: any EntityId.</summary>
        public EntityId Station { get; }

        /// <summary>The player who owns both. Range: a valid PlayerId.</summary>
        public PlayerId Owner { get; }

        /// <summary>Definition ID of the unit before the recast. Range: non-empty.</summary>
        public string FromId { get; }

        /// <summary>Definition ID of the unit the entry will produce. Range: non-empty.</summary>
        public string IntoId { get; }

        /// <summary>Common resource paid. Unit: resource units. Range: 0 to 100000.</summary>
        public int PaidCommon { get; }

        /// <summary>Rare resource paid. Unit: resource units. Range: 0 to 100000.</summary>
        public int PaidRare { get; }

        /// <summary>The share of maximum health the old unit had and the new one will start with. Unit: fraction. Range: above 0 up to 1.</summary>
        public Fix64 HealthFraction { get; }

        /// <summary>Builds the event from its fields.</summary>
        public UnitRecastEvent(int tick, EntityId unit, EntityId station, PlayerId owner, string fromId, string intoId, int paidCommon, int paidRare, Fix64 healthFraction) : base(tick)
        {
            Unit = unit;
            Station = station;
            Owner = owner;
            FromId = fromId;
            IntoId = intoId;
            PaidCommon = paidCommon;
            PaidRare = paidRare;
            HealthFraction = healthFraction;
        }

        /// <summary>Machine-readable kind name: "unit_recast".</summary>
        public override string Kind => "unit_recast";

        /// <summary>One-line description for logs.</summary>
        public override string Describe() => Unit + " recast from " + FromId + " into " + IntoId + " at " + Station + " for " + PaidCommon + "/" + PaidRare + ".";
    }
}
