// rts/src/Sim/Factions/Fire/BurnoutScriptParser.cs
// Reads the burnout command from a command script. Part of Rts.Sim.Factions.Fire.
// Registered through BuiltInMechanics.ScriptParsers so rts/src/Sim/Data/CommandScript.cs does not name the Fire faction.
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;

namespace Rts.Sim.Factions.Fire
{
    /// <summary>Script reader for <c>{ "type": "burnout", "unit": id }</c>.</summary>
    public sealed class BurnoutScriptParser : IScriptCommandParser
    {
        /// <summary>The script type handled: "burnout".</summary>
        public string Type => BurnoutCommand.KindName;

        /// <summary>Builds a <see cref="BurnoutCommand"/>; unknown keys and bad fields throw <see cref="DataValidationException"/>.</summary>
        public Command Parse(JsonValue node, int tick, PlayerId issuer, uint sequence, string sourceName)
        {
            node.RejectUnknownKeys("type", "tick", "issuer", "sequence", "unit");
            return new BurnoutCommand(tick, issuer, sequence, new EntityId((uint)node.RequireInt("unit", 1, int.MaxValue)));
        }
    }
}
