// rts/src/Sim/Factions/Fire/BurnoutCodec.cs
// Codec for the Fire faction's burnout command (BurnoutCommand.cs). Part of Rts.Sim.Factions.Fire (ADR-008, ADR-009). Registered only by
// BuiltInMechanics.CreateCodecRegistry, so the core codec set and the Net and Replay assemblies name no faction. The payload is the unit ID alone.
using Rts.Sim.Commands;
using Rts.Sim.Commands.Codec;
using Rts.Sim.Core;

namespace Rts.Sim.Factions.Fire
{
    /// <summary>Codec for <see cref="BurnoutCommand"/>: the unit.</summary>
    public sealed class BurnoutCodec : CommandCodec<BurnoutCommand>
    {
        /// <summary>"burnout".</summary>
        public override string Kind => BurnoutCommand.KindName;

        /// <summary>Writes the unit.</summary>
        protected override void Write(BurnoutCommand command, CommandWriter writer)
        {
            writer.WriteEntityId(command.Unit);
        }

        /// <summary>Reads the unit.</summary>
        protected override BurnoutCommand Read(CommandReader reader, int tick, PlayerId issuer, uint sequence)
        {
            // Field in wire order.
            EntityId unit = reader.ReadEntityId();
            return new BurnoutCommand(tick, issuer, sequence, unit);
        }
    }
}
