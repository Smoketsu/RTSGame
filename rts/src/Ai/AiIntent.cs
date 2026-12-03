// rts/src/Ai/AiIntent.cs
// What the brain decided, before it becomes a command, and the writer that turns intents into commands (spec section 6:
// AiBrain -> intents -> AiCommandWriter). Part of Rts.Ai. The writer stamps each command with the sink's schedule tick, the AI's
// player as issuer and the next sequence number from AiMemory, in intent order, so (issuer, sequence) is unique for the match.
// ai_mechanic_use.md P1: this file constructs CastWaveCommand (Rts.Sim.Factions.Water), a plumbing exception to "the AI never names a faction type"
// (AiWorldView.cs is the other); the brain itself names no faction. ai_earth_abilities.md 1.6 adds RaiseGroundCommand and RecastUnitCommand
// (Rts.Sim.Factions.Earth): the exception now covers Earth in this file and in AiWorldView.cs.
// fire_faction.md F4.3 adds BurnoutCommand (Rts.Sim.Factions.Fire), the same exception for Fire.
using System;
using System.Collections.Generic;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Factions.Earth;
using Rts.Sim.Factions.Fire;
using Rts.Sim.Factions.Water;

namespace Rts.Ai
{
    /// <summary>Kinds of intent, one per command type the AI emits.</summary>
    public enum AiIntentKind : byte
    {
        /// <summary>GatherCommand(unit, field).</summary>
        Gather = 0,

        /// <summary>TrainUnitCommand(unit = producer, definition).</summary>
        Train = 1,

        /// <summary>BuildStructureCommand(unit = worker, definition, tile x, tile y).</summary>
        Build = 2,

        /// <summary>AttackMoveCommand(unit, point).</summary>
        AttackMove = 3,

        /// <summary>MoveUnitCommand(unit, point).</summary>
        Move = 4,

        /// <summary>RootHqCommand(unit).</summary>
        RootHq = 5,

        /// <summary>AttackUnitCommand(unit, target): only ever aimed at an enemy the team sees on this think.</summary>
        AttackUnit = 6,

        /// <summary>PickCycleCommand(cycle id): the AI's team holds the Core and chooses the next Planetary Cycle.</summary>
        PickCycle = 7,

        /// <summary>UprootHqCommand(unit = the HQ): a relocation begins (skirmish_ai_v2.md B.5 rule H).</summary>
        UprootHq = 8,

        /// <summary>CastWaveCommand(caster, target point): a Tidecaller's wave (ai_mechanic_use.md M2.3).</summary>
        CastWave = 9,

        /// <summary>CastGroundingCommand(caster, target point): a Stormcaller's Downdraft (ai_mechanic_use.md M1).</summary>
        CastGrounding = 10,

        /// <summary>BuildWallLineCommand(worker, wall definition, tiles): a line of walls (ai_mechanic_use.md M3.2, rule WL).</summary>
        BuildWallLine = 11,

        /// <summary>RaiseGroundCommand(caster, target point): a Guardian's Raise Ground (ai_earth_abilities.md 3).</summary>
        RaiseGround = 12,

        /// <summary>RecastUnitCommand(unit, station, into): a unit recast at a Shaping Structure (ai_earth_abilities.md 4).</summary>
        RecastUnit = 13,

        /// <summary>BurnoutCommand(unit): a Fire unit's Burnout (fire_faction.md F4.3, rule BU).</summary>
        Burnout = 14,
    }

    /// <summary>One decided action. Immutable.</summary>
    public sealed class AiIntent
    {
        /// <summary>Which command this becomes.</summary>
        public AiIntentKind Kind { get; }

        /// <summary>The ordered unit: worker, producer, army unit or HQ.</summary>
        public EntityId Unit { get; }

        /// <summary>Field index for Gather, else -1. Range: -1 to field count - 1.</summary>
        public int Field { get; }

        /// <summary>Definition ID for Train and Build, the cycle ID for PickCycle, the target unit ID (into) for RecastUnit, else empty.</summary>
        public string DefinitionId { get; }

        /// <summary>Site tile column for Build. Unit: tiles.</summary>
        public int TileX { get; }

        /// <summary>Site tile row for Build. Unit: tiles.</summary>
        public int TileY { get; }

        /// <summary>Destination for AttackMove and Move. Unit: tiles.</summary>
        public FixVec2 Point { get; }

        /// <summary>Enemy unit for AttackUnit (visible to the team when decided), own station for RecastUnit, else None.</summary>
        public EntityId Target { get; }

        /// <summary>Tiles of a BuildWallLine intent, in build order; empty for every other kind. Unit: tile coordinates (x, y). Range: 0 to wall_line_max_tiles entries.</summary>
        public IReadOnlyList<(int X, int Y)> Tiles { get; }

        /// <summary>Stores the intent; use the static helpers.</summary>
        private AiIntent(AiIntentKind kind, EntityId unit, int field, string definitionId, int tileX, int tileY, FixVec2 point)
            : this(kind, unit, field, definitionId, tileX, tileY, point, EntityId.None)
        {
        }

        /// <summary>Stores the intent with a target; use the static helpers.</summary>
        private AiIntent(AiIntentKind kind, EntityId unit, int field, string definitionId, int tileX, int tileY, FixVec2 point, EntityId target)
            : this(kind, unit, field, definitionId, tileX, tileY, point, target, Array.Empty<(int X, int Y)>())
        {
        }

        /// <summary>Stores the intent with a target and a tile list; use the static helpers.</summary>
        private AiIntent(AiIntentKind kind, EntityId unit, int field, string definitionId, int tileX, int tileY, FixVec2 point, EntityId target, IReadOnlyList<(int X, int Y)> tiles)
        {
            Tiles = tiles;
            Target = target;
            Kind = kind;
            Unit = unit;
            Field = field;
            DefinitionId = definitionId;
            TileX = tileX;
            TileY = tileY;
            Point = point;
        }

        /// <summary>Send a worker to a field.</summary>
        public static AiIntent Gather(EntityId worker, int field) => new AiIntent(AiIntentKind.Gather, worker, field, string.Empty, 0, 0, FixVec2.Zero);

        /// <summary>Queue a unit at a producer.</summary>
        public static AiIntent Train(EntityId producer, string definitionId) => new AiIntent(AiIntentKind.Train, producer, -1, definitionId, 0, 0, FixVec2.Zero);

        /// <summary>Place a structure on a tile.</summary>
        public static AiIntent Build(EntityId worker, string definitionId, int x, int y) => new AiIntent(AiIntentKind.Build, worker, -1, definitionId, x, y, FixVec2.Zero);

        /// <summary>Attack-move a unit to a point.</summary>
        public static AiIntent AttackMove(EntityId unit, FixVec2 point) => new AiIntent(AiIntentKind.AttackMove, unit, -1, string.Empty, 0, 0, point);

        /// <summary>Plain move (no stopping to fight) to a point.</summary>
        public static AiIntent Move(EntityId unit, FixVec2 point) => new AiIntent(AiIntentKind.Move, unit, -1, string.Empty, 0, 0, point);

        /// <summary>Pick the next Planetary Cycle (the AI's team holds the Core). The cycle ID travels in <see cref="DefinitionId"/>.</summary>
        public static AiIntent PickCycle(string cycleId) => new AiIntent(AiIntentKind.PickCycle, EntityId.None, -1, cycleId, 0, 0, FixVec2.Zero);

        /// <summary>Order a unit to attack one visible enemy unit.</summary>
        public static AiIntent AttackUnit(EntityId unit, EntityId target) => new AiIntent(AiIntentKind.AttackUnit, unit, -1, string.Empty, 0, 0, FixVec2.Zero, target);

        /// <summary>Root an Uprooted HQ.</summary>
        public static AiIntent RootHq(EntityId hq) => new AiIntent(AiIntentKind.RootHq, hq, -1, string.Empty, 0, 0, FixVec2.Zero);

        /// <summary>Uproot a Rooted HQ so it can move to a new field.</summary>
        public static AiIntent UprootHq(EntityId hq) => new AiIntent(AiIntentKind.UprootHq, hq, -1, string.Empty, 0, 0, FixVec2.Zero);

        /// <summary>Cast the wave from <paramref name="caster"/> towards a point (the point only gives the direction).</summary>
        /// <param name="caster">Own unit that can cast the wave. Range: a live own unit with a ready wave.</param>
        /// <param name="target">Point that only gives the direction (the Sim's WaveDirection maps it to one of eight). Unit: tiles. Range: inside the map, not the caster's own position.</param>
        public static AiIntent CastWave(EntityId caster, FixVec2 target) => new AiIntent(AiIntentKind.CastWave, caster, -1, string.Empty, 0, 0, target);

        /// <summary>Cast Downdraft from <paramref name="caster"/> centred on a point.</summary>
        /// <param name="caster">Own unit with a grounding ability. Range: a live own unit with a ready ability.</param>
        /// <param name="target">Centre of the pulse. Unit: tiles. Range: inside the map and within the ability's range of the caster.</param>
        public static AiIntent CastGrounding(EntityId caster, FixVec2 target) => new AiIntent(AiIntentKind.CastGrounding, caster, -1, string.Empty, 0, 0, target);

        /// <summary>Raise ground with <paramref name="caster"/> around a point.</summary>
        /// <param name="caster">Own unit that can raise ground. Range: a live own unit whose ID is in the raise_ground_units list, with a ready ability.</param>
        /// <param name="target">Centre of the patch. Unit: tiles. Range: inside the map and within the raise range of the caster.</param>
        public static AiIntent RaiseGround(EntityId caster, FixVec2 target) => new AiIntent(AiIntentKind.RaiseGround, caster, -1, string.Empty, 0, 0, target);

        /// <summary>Recast <paramref name="unit"/> into another unit at <paramref name="station"/>.</summary>
        /// <param name="unit">Own army unit to recast. Range: a live own mobile non-worker unit within recast range of the station.</param>
        /// <param name="station">Own complete recasting station. Range: a live own unit whose ID is in the recast_station_units list.</param>
        /// <param name="into">Definition ID of the unit to become. Range: a unit the station can recast into.</param>
        public static AiIntent RecastUnit(EntityId unit, EntityId station, string into) => new AiIntent(AiIntentKind.RecastUnit, unit, -1, into, 0, 0, FixVec2.Zero, station);

        /// <summary>Cast Burnout with <paramref name="unit"/>.</summary>
        /// <param name="unit">Own Fire unit listed in burnout_units. Range: a live own unit off cooldown, not under construction, with health above the cast cost.</param>
        public static AiIntent Burnout(EntityId unit) => new AiIntent(AiIntentKind.Burnout, unit, -1, string.Empty, 0, 0, FixVec2.Zero);

        /// <summary>Order a worker to build a line of walls on the given tiles.</summary>
        /// <param name="worker">Own worker. Range: a live own unit that can gather.</param>
        /// <param name="definitionId">Wall definition ID. Range: a definition with Economy.IsWall.</param>
        /// <param name="tiles">Tiles in build order (copied). Unit: tile coordinates. Range: 1 to wall_line_max_tiles entries.</param>
        public static AiIntent BuildWallLine(EntityId worker, string definitionId, IReadOnlyList<(int X, int Y)> tiles)
            => new AiIntent(AiIntentKind.BuildWallLine, worker, -1, definitionId, 0, 0, FixVec2.Zero, EntityId.None, new List<(int X, int Y)>(tiles));

        /// <summary>Builds the command for this intent.</summary>
        /// <param name="tick">Tick to schedule. Unit: ticks.</param>
        /// <param name="issuer">The AI's player.</param>
        /// <param name="sequence">The issuer's next sequence number.</param>
        public Command ToCommand(int tick, PlayerId issuer, uint sequence)
        {
            switch (Kind)
            {
                case AiIntentKind.Gather:
                    return new GatherCommand(tick, issuer, sequence, Unit, Field);
                case AiIntentKind.Train:
                    return new TrainUnitCommand(tick, issuer, sequence, Unit, DefinitionId);
                case AiIntentKind.Build:
                    return new BuildStructureCommand(tick, issuer, sequence, Unit, DefinitionId, TileX, TileY);
                case AiIntentKind.AttackMove:
                    return new AttackMoveCommand(tick, issuer, sequence, Unit, Point);
                case AiIntentKind.Move:
                    return new MoveUnitCommand(tick, issuer, sequence, Unit, Point);
                case AiIntentKind.RootHq:
                    return new RootHqCommand(tick, issuer, sequence, Unit);
                case AiIntentKind.UprootHq:
                    return new UprootHqCommand(tick, issuer, sequence, Unit);
                case AiIntentKind.AttackUnit:
                    return new AttackUnitCommand(tick, issuer, sequence, Unit, Target);
                case AiIntentKind.PickCycle:
                    return new PickCycleCommand(tick, issuer, sequence, DefinitionId);
                case AiIntentKind.CastWave:
                    return new CastWaveCommand(tick, issuer, sequence, Unit, Point);
                case AiIntentKind.CastGrounding:
                    return new CastGroundingCommand(tick, issuer, sequence, Unit, Point);
                case AiIntentKind.BuildWallLine:
                    return new BuildWallLineCommand(tick, issuer, sequence, Unit, DefinitionId, Tiles);
                case AiIntentKind.RaiseGround:
                    return new RaiseGroundCommand(tick, issuer, sequence, Unit, Point);
                case AiIntentKind.RecastUnit:
                    return new RecastUnitCommand(tick, issuer, sequence, Unit, Target, DefinitionId);
                case AiIntentKind.Burnout:
                    return new BurnoutCommand(tick, issuer, sequence, Unit);
                default:
                    throw new InvalidOperationException("Unknown intent kind " + Kind + ".");
            }
        }
    }

    /// <summary>Turns intents into commands for a sink.</summary>
    public static class AiCommandWriter
    {
        /// <summary>
        /// Submits one command per intent, in order, to <paramref name="sink"/>, scheduled at the sink's tick with issuer
        /// <paramref name="player"/> and sequence numbers taken from <paramref name="memory"/>. Returns the commands submitted.
        /// </summary>
        /// <param name="intents">Intents in decision order (already capped by the brain at max_commands_per_think).</param>
        /// <param name="player">The AI's player.</param>
        /// <param name="sink">Where the commands go.</param>
        /// <param name="memory">Holds the sequence counter.</param>
        public static List<Command> Write(IReadOnlyList<AiIntent> intents, PlayerId player, ICommandSink sink, AiMemory memory)
        {
            // Commands built, in submission order.
            List<Command> written = new List<Command>(intents.Count);
            foreach (AiIntent intent in intents)
            {
                // The command for this intent, with the next sequence number.
                Command command = intent.ToCommand(sink.ScheduleTick, player, memory.NextSequence);
                memory.NextSequence = unchecked(memory.NextSequence + 1);
                sink.Submit(command);
                written.Add(command);
            }
            return written;
        }
    }
}
