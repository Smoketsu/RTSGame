// rts/src/Sim/Factions/Fire/ScorchingEvents.cs
// The events of the Scorching mechanic: ground was scorched, scorch faded, water was boiled off a tile (spec: rts/docs/specs/fire_faction.md 2.6). Burnout events (F3) are in BurnoutEvents.cs.
// They live in the Rts.Sim.Events namespace like every other event so hosts find them in one place. Part of Rts.Sim.Factions.Fire.
using System.Collections.Generic;
using Rts.Sim.Core;

namespace Rts.Sim.Events
{
    /// <summary>Tiles were set or refreshed as scorched in step 8.1: one event per (tick, team) with at least one tile, teams ascending.</summary>
    public sealed class GroundScorchedEvent : SimEvent
    {
        /// <summary>The team that owns the scorch. Range: a valid team.</summary>
        public TeamId Team { get; }

        /// <summary>Tile indices set or refreshed this tick, ascending and unique. Unit: tile index. Range: 1 or more entries, each 0 to tile count - 1.</summary>
        public IReadOnlyList<int> Tiles { get; }

        /// <summary>Builds the event from its fields.</summary>
        public GroundScorchedEvent(int tick, TeamId team, IReadOnlyList<int> tiles) : base(tick)
        {
            Team = team;
            Tiles = tiles;
        }

        /// <summary>Machine-readable kind name: "ground_scorched".</summary>
        public override string Kind => "ground_scorched";

        /// <summary>One-line description for logs.</summary>
        public override string Describe() => "Team " + Team.Value + " scorched " + Tiles.Count + " tile(s).";
    }

    /// <summary>Scorched tiles faded in step 8.2: one event per tick that removed any.</summary>
    public sealed class ScorchFadedEvent : SimEvent
    {
        /// <summary>Tile indices that faded this tick, ascending. Unit: tile index. Range: 1 or more entries, each 0 to tile count - 1.</summary>
        public IReadOnlyList<int> Tiles { get; }

        /// <summary>Builds the event from its fields.</summary>
        public ScorchFadedEvent(int tick, IReadOnlyList<int> tiles) : base(tick)
        {
            Tiles = tiles;
        }

        /// <summary>Machine-readable kind name: "scorch_faded".</summary>
        public override string Kind => "scorch_faded";

        /// <summary>One-line description for logs.</summary>
        public override string Describe() => Tiles.Count + " scorched tile(s) faded.";
    }

    /// <summary>Water actually boiled off one tile by a scorch (the standard rule or the flood-source rule). One event per tile per request, only when the depth changed.</summary>
    public sealed class WaterBoiledEvent : SimEvent
    {
        /// <summary>Tile the water was boiled off. Unit: row-major tile index. Range: 0 to tile count - 1.</summary>
        public int Tile { get; }

        /// <summary>Water removed, equal to the tile's actual depth change. Unit: drops (1/256 depth unit). Range: 1 upward.</summary>
        public int Drops { get; }

        /// <summary>Ticks the striking weapon takes to land. Unit: ticks. Range: 0 upward. Presentation only: no simulation decision reads it and it is not hashed.</summary>
        public int Delay { get; }

        /// <summary>Builds the event from its fields; <paramref name="drops"/> is the water removed (a positive amount), not a change in volume.</summary>
        public WaterBoiledEvent(int tick, int tile, int drops, int delay) : base(tick)
        {
            Tile = tile;
            Drops = drops;
            Delay = delay;
        }

        /// <summary>Machine-readable kind name: "water_boiled".</summary>
        public override string Kind => "water_boiled";

        /// <summary>One-line description for logs.</summary>
        public override string Describe() => "Boiled " + Drops + " drops at " + Tile + ".";
    }
}
