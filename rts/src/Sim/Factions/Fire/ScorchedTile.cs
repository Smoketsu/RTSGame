// rts/src/Sim/Factions/Fire/ScorchedTile.cs
// The state of one scorched tile: when it fades and which team scorched it. Part of Rts.Sim.Factions.Fire (spec: rts/docs/specs/fire_faction.md 2.2).
// Owned by ScorchingMechanic, which is the only writer and hashes it (2.5).
using Rts.Sim.Core;

namespace Rts.Sim.Factions.Fire
{
    /// <summary>One tile scorched by a Fire unit's strike. Only <see cref="ScorchingMechanic"/> creates and removes it.</summary>
    public sealed class ScorchedTile
    {
        /// <summary>First tick on which the tile fades (at step 8.2 of that tick). Unit: ticks. Range: 1 upward (scorch tick plus scorch_duration_seconds in ticks).</summary>
        public int Expiry { get; internal set; }

        /// <summary>Team of the unit whose strike scorched the tile; units of other teams are slowed and burned on it. Range: a valid team.</summary>
        public TeamId Team { get; internal set; }

        /// <summary>Builds the entry.</summary>
        /// <param name="expiry">First tick on which the tile fades. Unit: ticks. Range: 1 upward.</param>
        /// <param name="team">Team of the scorching unit's owner. Range: a valid team.</param>
        public ScorchedTile(int expiry, TeamId team)
        {
            Expiry = expiry;
            Team = team;
        }
    }
}
