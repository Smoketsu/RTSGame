// rts/src/Sim/Factions/Earth/RecastUnitScriptParser.cs
// Reads the recast_unit command from a command script. Part of Rts.Sim.Factions.Earth.
// Registered through BuiltInMechanics.ScriptParsers so rts/src/Sim/Data/CommandScript.cs does not name the Earth faction.
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>Script reader for <c>{ "type": "recast_unit", "unit": id, "station": id, "into": "earth.lancer" }</c>.</summary>
    public sealed class RecastUnitScriptParser : IScriptCommandParser
    {
        /// <summary>The script type handled: "recast_unit".</summary>
        public string Type => RecastUnitCommand.KindName;

        /// <summary>Builds a <see cref="RecastUnitCommand"/>; unknown keys and bad fields throw <see cref="DataValidationException"/>.</summary>
        public Command Parse(JsonValue node, int tick, PlayerId issuer, uint sequence, string sourceName)
        {
            node.RejectUnknownKeys("type", "tick", "issuer", "sequence", "unit", "station", "into");
            return new RecastUnitCommand(tick, issuer, sequence, new EntityId((uint)node.RequireInt("unit", 1, int.MaxValue)),
                new EntityId((uint)node.RequireInt("station", 1, int.MaxValue)), node.RequireString("into"));
        }
    }
}
