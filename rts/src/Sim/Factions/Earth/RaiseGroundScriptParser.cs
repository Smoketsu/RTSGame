// rts/src/Sim/Factions/Earth/RaiseGroundScriptParser.cs
// Reads the raise_ground command from a command script. Part of Rts.Sim.Factions.Earth.
// Registered through BuiltInMechanics.ScriptParsers so rts/src/Sim/Data/CommandScript.cs does not name the Earth faction.
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>Script reader for <c>{ "type": "raise_ground", "unit": id, "x": ..., "y": ... }</c>.</summary>
    public sealed class RaiseGroundScriptParser : IScriptCommandParser
    {
        /// <summary>The script type handled: "raise_ground".</summary>
        public string Type => RaiseGroundCommand.KindName;

        /// <summary>Builds a <see cref="RaiseGroundCommand"/>; unknown keys and bad fields throw <see cref="DataValidationException"/>.</summary>
        public Command Parse(JsonValue node, int tick, PlayerId issuer, uint sequence, string sourceName)
        {
            node.RejectUnknownKeys("type", "tick", "issuer", "sequence", "unit", "x", "y");
            return new RaiseGroundCommand(tick, issuer, sequence, new EntityId((uint)node.RequireInt("unit", 1, int.MaxValue)), CommandScript.ReadPoint(node));
        }
    }
}
