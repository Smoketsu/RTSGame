// rts/src/Sim/Factions/Earth/RecastUnitCodec.cs
// Codec for the Earth faction's recast_unit command (RecastUnitCommand.cs). Part of Rts.Sim.Factions.Earth (ADR-008, ADR-009). Registered only by
// BuiltInMechanics.CreateCodecRegistry, so the core codec set and the Net and Replay assemblies name no faction.
using Rts.Sim.Commands;
using Rts.Sim.Commands.Codec;
using Rts.Sim.Core;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>Codec for <see cref="RecastUnitCommand"/>: unit, station, target definition ID.</summary>
    public sealed class RecastUnitCodec : CommandCodec<RecastUnitCommand>
    {
        /// <summary>"recast_unit".</summary>
        public override string Kind => RecastUnitCommand.KindName;

        /// <summary>Writes unit, station and the target definition ID (a string, as train_unit writes its definition).</summary>
        protected override void Write(RecastUnitCommand command, CommandWriter writer)
        {
            writer.WriteEntityId(command.Unit);
            writer.WriteEntityId(command.Station);
            writer.WriteString(command.Into);
        }

        /// <summary>Reads unit, station and the target definition ID.</summary>
        protected override RecastUnitCommand Read(CommandReader reader, int tick, PlayerId issuer, uint sequence)
        {
            // Fields in wire order.
            EntityId unit = reader.ReadEntityId();
            EntityId station = reader.ReadEntityId();
            string into = reader.ReadString();
            return new RecastUnitCommand(tick, issuer, sequence, unit, station, into);
        }
    }
}
