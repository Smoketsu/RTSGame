// rts/src/Sim/Factions/Earth/RaiseGroundCodec.cs
// Codec for the Earth faction's raise_ground command (RaiseGroundCommand.cs). Part of Rts.Sim.Factions.Earth (ADR-008, ADR-009). Registered only by
// BuiltInMechanics.CreateCodecRegistry, so the core codec set and the Net and Replay assemblies name no faction. Same wire shape as CastWaveCodec.
using Rts.Sim.Commands;
using Rts.Sim.Commands.Codec;
using Rts.Sim.Core;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>Codec for <see cref="RaiseGroundCommand"/>: caster, target.</summary>
    public sealed class RaiseGroundCodec : CommandCodec<RaiseGroundCommand>
    {
        /// <summary>"raise_ground".</summary>
        public override string Kind => RaiseGroundCommand.KindName;

        /// <summary>Writes caster and target.</summary>
        protected override void Write(RaiseGroundCommand command, CommandWriter writer)
        {
            writer.WriteEntityId(command.Caster);
            writer.WriteFixVec2(command.Target);
        }

        /// <summary>Reads caster and target.</summary>
        protected override RaiseGroundCommand Read(CommandReader reader, int tick, PlayerId issuer, uint sequence)
        {
            // Fields in wire order.
            EntityId caster = reader.ReadEntityId();
            FixVec2 target = reader.ReadFixVec2();
            return new RaiseGroundCommand(tick, issuer, sequence, caster, target);
        }
    }
}
