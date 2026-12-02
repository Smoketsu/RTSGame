// rts/src/Sim/Factions/Earth/RaisedTile.cs
// The state of one raised tile: when it is lowered again and which team raised it. Part of Rts.Sim.Factions.Earth (spec: rts/docs/specs/earth_faction.md 2.4).
// Owned by TailoringMechanic, which is the only writer and hashes it (2.6).
using Rts.Sim.Core;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>One tile raised by a Tailoring unit. Only <see cref="TailoringMechanic"/> creates and removes it.</summary>
    public sealed class RaisedTile
    {
        /// <summary>First tick on which the tile is lowered again (at step 8.4 of that tick). Unit: ticks. Range: 1 upward (raise tick plus raise_duration_seconds in ticks).</summary>
        public int Expiry { get; internal set; }

        /// <summary>Team of the unit that raised the tile; units of other teams are slowed on it. Range: any team, None allowed for a team-less caster.</summary>
        public TeamId Team { get; internal set; }

        /// <summary>Builds the entry.</summary>
        /// <param name="expiry">First tick on which the tile is lowered. Unit: ticks. Range: 1 upward.</param>
        /// <param name="team">Team of the raiser.</param>
        public RaisedTile(int expiry, TeamId team)
        {
            Expiry = expiry;
            Team = team;
        }
    }
}
