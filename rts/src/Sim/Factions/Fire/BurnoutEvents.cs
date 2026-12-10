// rts/src/Sim/Factions/Fire/BurnoutEvents.cs
// The events of Burnout: a unit started its burst, a burst was doused or ended (spec: rts/docs/specs/fire_faction.md 2b.8). The health cost is also reported as a UnitDamagedEvent with no attacker.
// They live in the Rts.Sim.Events namespace like every other event so hosts find them in one place. Part of Rts.Sim.Factions.Fire.
using Rts.Sim.Core;

namespace Rts.Sim.Events
{
    /// <summary>A Fire unit paid health and started its Burnout burst. Emitted in step 2 by the burnout command, after the UnitDamagedEvent for the cost.</summary>
    public sealed class BurnoutStartedEvent : SimEvent
    {
        /// <summary>The unit that cast. Range: any EntityId.</summary>
        public EntityId Unit { get; }

        /// <summary>The unit's owner at the cast. Range: a valid PlayerId.</summary>
        public PlayerId Owner { get; }

        /// <summary>Health the cast cost. Unit: health points. Range: above 0.</summary>
        public Fix64 HealthCost { get; }

        /// <summary>First tick on which the burst no longer applies. Unit: ticks. Range: the event's tick + 1 upward.</summary>
        public int EndTick { get; }

        /// <summary>First tick on which another cast is accepted. Unit: ticks. Range: <see cref="EndTick"/> upward.</summary>
        public int ReadyTick { get; }

        /// <summary>Builds the event from its fields.</summary>
        public BurnoutStartedEvent(int tick, EntityId unit, PlayerId owner, Fix64 healthCost, int endTick, int readyTick) : base(tick)
        {
            Unit = unit;
            Owner = owner;
            HealthCost = healthCost;
            EndTick = endTick;
            ReadyTick = readyTick;
        }

        /// <summary>Machine-readable kind name: "burnout_started".</summary>
        public override string Kind => "burnout_started";

        /// <summary>One-line description for logs.</summary>
        public override string Describe() => Unit + " started Burnout for " + HealthCost + " health until tick " + EndTick + ".";
    }

    /// <summary>A burning Fire unit took a hit of the burnout_doused_by_damage_type and its burst was ended early (step 8.5); a <see cref="BurnoutEndedEvent"/> for the same unit and tick follows.</summary>
    public sealed class BurnoutDousedEvent : SimEvent
    {
        /// <summary>The unit whose burst was doused. Range: any EntityId.</summary>
        public EntityId Unit { get; }

        /// <summary>Builds the event from its fields.</summary>
        public BurnoutDousedEvent(int tick, EntityId unit) : base(tick)
        {
            Unit = unit;
        }

        /// <summary>Machine-readable kind name: "burnout_doused".</summary>
        public override string Kind => "burnout_doused";

        /// <summary>One-line description for logs.</summary>
        public override string Describe() => Unit + " Burnout doused.";
    }

    /// <summary>A Burnout burst ended (step 8.5). Not reported for a unit that left the world first.</summary>
    public sealed class BurnoutEndedEvent : SimEvent
    {
        /// <summary>The unit whose burst ended. Range: any EntityId.</summary>
        public EntityId Unit { get; }

        /// <summary>Builds the event from its fields.</summary>
        public BurnoutEndedEvent(int tick, EntityId unit) : base(tick)
        {
            Unit = unit;
        }

        /// <summary>Machine-readable kind name: "burnout_ended".</summary>
        public override string Kind => "burnout_ended";

        /// <summary>One-line description for logs.</summary>
        public override string Describe() => Unit + " Burnout ended.";
    }
}
