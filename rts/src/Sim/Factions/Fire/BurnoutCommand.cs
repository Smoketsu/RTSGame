// rts/src/Sim/Factions/Fire/BurnoutCommand.cs
// The Burnout command of the Fire faction: burnout (spec: rts/docs/specs/fire_faction.md 2b.2). Part of Rts.Sim.Factions.Fire.
// It lives with the mechanic so the core (Commands, Data) never names a faction; its codec is BurnoutCodec and its script reader BurnoutScriptParser, both registered in
// BuiltInMechanics. It only validates, then asks ScorchingMechanic to pay the health and open the burst. Every number is read from rts/data/tuning/fire.json.
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Units;

namespace Rts.Sim.Factions.Fire
{
    /// <summary>
    /// A listed Fire unit (burnout_units) pays a share of its maximum health to run hot for a few seconds. Script name <c>burnout</c>. Rejections, in this order: unknown_unit (the unit is
    /// not live), not_owner (the issuer is a valid player other than the owner), no_ability (the match has no Scorching mechanic, or the unit is not a listed Fire unit),
    /// under_construction, on_cooldown (the unit has an entry and the tick is before its ready tick; this also covers a unit that is still burning), insufficient_health
    /// (health at or below the cost: Burnout never kills its own unit).
    /// </summary>
    public sealed class BurnoutCommand : Command
    {
        /// <summary>Script and log name of the command kind.</summary>
        public const string KindName = "burnout";

        /// <summary>The casting unit. Must be live, belong to the issuer and be listed in burnout_units.</summary>
        public EntityId Unit { get; }

        /// <summary>Builds the command from its scheduling fields and parameters.</summary>
        public BurnoutCommand(int tick, PlayerId issuer, uint sequence, EntityId unit) : base(tick, issuer, sequence)
        {
            Unit = unit;
        }

        /// <summary>Machine-readable kind name: "burnout".</summary>
        public override string Kind => KindName;

        /// <summary>Applies the command; see the class summary for the rejections.</summary>
        public override CommandResult Apply(Simulation sim)
        {
            if (!sim.Units.TryGet(Unit, out Unit? unit) || unit.Health <= Fix64.Zero)
            {
                return CommandResult.Reject("unknown_unit");
            }
            if (Issuer.IsValid && unit.Owner != Issuer)
            {
                return CommandResult.Reject("not_owner");
            }
            // The mechanic that knows the Fire factions; absent when the match has no Fire player.
            ScorchingMechanic? mechanic = null;
            if (sim.Mechanics.TryGetValue(ScorchingMechanic.MechanicId, out IFactionMechanic? found))
            {
                mechanic = found as ScorchingMechanic;
            }
            if (mechanic == null || !mechanic.CanBurnout(sim, unit))
            {
                return CommandResult.Reject("no_ability");
            }
            if (unit.IsUnderConstruction)
            {
                return CommandResult.Reject("under_construction");
            }
            if (mechanic.TryGetBurnout(unit.Id, out _, out int readyTick) && sim.Clock.Tick < readyTick)
            {
                return CommandResult.Reject("on_cooldown");
            }
            if (unit.Health <= mechanic.BurnoutHealthCost(unit))
            {
                return CommandResult.Reject("insufficient_health");
            }
            mechanic.StartBurnout(sim, unit);
            return CommandResult.Ok;
        }

        /// <summary>Feeds the command's parameters into a hash in a fixed order.</summary>
        public override void WriteHash(StateHasher hasher)
        {
            hasher.Write(Kind);
            hasher.Write(Unit);
        }
    }
}
