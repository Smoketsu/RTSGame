// rts/src/Sim/Factions/Fire/ScorchRequest.cs
// One buffered request to scorch the ground around a struck tile, appended at fire time (step 6c) and applied in step 8.1 (spec: rts/docs/specs/fire_faction.md 2.2).
// Part of Rts.Sim.Factions.Fire. Plain value; the buffer holding it is emptied in step 8.4 and so is always empty at hash time.
using Rts.Sim.Core;

namespace Rts.Sim.Factions.Fire
{
    /// <summary>A scorch request: the team and owner of the striking unit and the tile under the target at fire time.</summary>
    public readonly struct ScorchRequest
    {
        /// <summary>Team that will own the scorch. Range: a valid team.</summary>
        public TeamId Team { get; }

        /// <summary>Owner of the striking unit. Range: a valid player.</summary>
        public PlayerId Owner { get; }

        /// <summary>Tile index under the target when the shot was fired. Unit: tile index. Range: 0 to tile count - 1.</summary>
        public int Tile { get; }

        /// <summary>Builds the request.</summary>
        /// <param name="team">Team that will own the scorch. Range: a valid team.</param>
        /// <param name="owner">Owner of the striking unit. Range: a valid player.</param>
        /// <param name="tile">Tile index under the target. Unit: tile index. Range: 0 to tile count - 1.</param>
        public ScorchRequest(TeamId team, PlayerId owner, int tile)
        {
            Team = team;
            Owner = owner;
            Tile = tile;
        }
    }
}
