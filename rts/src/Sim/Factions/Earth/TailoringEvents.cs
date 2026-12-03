// rts/src/Sim/Factions/Earth/TailoringEvents.cs
// The events of the Tailoring mechanic: a unit was recast at a Shaping Structure, ground was raised, ground was lowered (spec: rts/docs/specs/earth_faction.md 2.7). Raised-ground events (E5) are here too.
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

    /// <summary>A Tailoring unit raised ground. Emitted in step 2 by the raise_ground command, also when no tile qualified (then <see cref="TilesRaised"/> is 0 and the cooldown still starts).</summary>
    public sealed class GroundRaisedEvent : SimEvent
    {
        /// <summary>The unit that raised the ground. Range: any EntityId.</summary>
        public EntityId Caster { get; }

        /// <summary>The player who owns the caster. Range: a valid PlayerId.</summary>
        public PlayerId Owner { get; }

        /// <summary>The point that was aimed at. Unit: tiles. Range: inside the world bounds.</summary>
        public FixVec2 Target { get; }

        /// <summary>Number of tiles that became Raised. Unit: tiles. Range: 0 to (2 * raise_radius_tiles + 1) squared (81 at most).</summary>
        public int TilesRaised { get; }

        /// <summary>Builds the event from its fields.</summary>
        public GroundRaisedEvent(int tick, EntityId caster, PlayerId owner, FixVec2 target, int tilesRaised) : base(tick)
        {
            Caster = caster;
            Owner = owner;
            Target = target;
            TilesRaised = tilesRaised;
        }

        /// <summary>Machine-readable kind name: "ground_raised".</summary>
        public override string Kind => "ground_raised";

        /// <summary>One-line description for logs.</summary>
        public override string Describe() => Caster + " raised " + TilesRaised + " tiles around " + Target + ".";
    }

    /// <summary>Raised tiles reached their expiry and were lowered. At most one per tick, only when the count is above 0.</summary>
    public sealed class GroundLoweredEvent : SimEvent
    {
        /// <summary>Number of tiles that became Dry again this tick. Unit: tiles. Range: 1 upward.</summary>
        public int TilesLowered { get; }

        /// <summary>Builds the event from its fields.</summary>
        public GroundLoweredEvent(int tick, int tilesLowered) : base(tick)
        {
            TilesLowered = tilesLowered;
        }

        /// <summary>Machine-readable kind name: "ground_lowered".</summary>
        public override string Kind => "ground_lowered";

        /// <summary>One-line description for logs.</summary>
        public override string Describe() => TilesLowered + " raised tiles lowered.";
    }
}
