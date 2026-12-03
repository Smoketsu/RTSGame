// rts/src/Sim/Factions/Fire/BurnoutState.cs
// The state of one Fire unit's Burnout: when the burst ends and when another cast is accepted (spec: rts/docs/specs/fire_faction.md 2b.1). Part of Rts.Sim.Factions.Fire.
// Owned by ScorchingMechanic, which is the only writer and hashes it (2b.5). Keyed by unit ID there; an entry is dropped when the unit leaves the world or its cooldown has run out.
namespace Rts.Sim.Factions.Fire
{
    /// <summary>One unit's Burnout entry. Only <see cref="ScorchingMechanic"/> creates, changes and removes it.</summary>
    public sealed class BurnoutState
    {
        /// <summary>First tick on which the burst no longer applies; the unit is burning while the tick is below it. Unit: ticks. Range: cast tick + 1 upward.</summary>
        public int EndTick { get; internal set; }

        /// <summary>First tick on which another cast is accepted. Unit: ticks. Range: <see cref="EndTick"/> upward.</summary>
        public int ReadyTick { get; internal set; }

        /// <summary>Builds the entry.</summary>
        /// <param name="endTick">First tick on which the burst no longer applies. Unit: ticks. Range: 1 upward.</param>
        /// <param name="readyTick">First tick on which another cast is accepted. Unit: ticks. Range: <paramref name="endTick"/> upward.</param>
        public BurnoutState(int endTick, int readyTick)
        {
            EndTick = endTick;
            ReadyTick = readyTick;
        }
    }
}
