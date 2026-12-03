// rts/src/Sim/Factions/Earth/RaiseGroundCommand.cs
// The raise-ground command of the Earth faction: raise_ground (spec: rts/docs/specs/earth_faction.md 2.4). Part of Rts.Sim.Factions.Earth.
// It lives with the mechanic so the core (Commands, Data) never names a faction; its codec is RaiseGroundCodec and its script reader RaiseGroundScriptParser,
// both registered in BuiltInMechanics. It only validates, then asks TailoringMechanic to raise the tiles. Every number is read from rts/data/tuning/earth.json.
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Units;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>
    /// A listed Tailoring unit (raise_ground_units) raises the dry, open tiles around a target point for a while. Script name <c>raise_ground</c>. Rejections, in this
    /// order: unknown_unit (the caster is not live), not_owner (the issuer is a valid player other than the owner), no_ability (not a Tailoring unit or not listed),
    /// under_construction, out_of_bounds (the target is beyond <see cref="Simulation.WorldBoundTiles"/>), out_of_range (centre distance above raise_range_tiles),
    /// on_cooldown (the tick is before the caster's ready tick).
    /// </summary>
    public sealed class RaiseGroundCommand : Command
    {
        /// <summary>Script and log name of the command kind.</summary>
        public const string KindName = "raise_ground";

        /// <summary>The raising unit. Must be live, belong to the issuer and be listed in raise_ground_units.</summary>
        public EntityId Caster { get; }

        /// <summary>Point whose tile is the centre of the patch. Unit: tiles. Range: each component within the world bounds, else rejected; within raise_range_tiles of the caster.</summary>
        public FixVec2 Target { get; }

        /// <summary>Builds the command from its scheduling fields and parameters.</summary>
        public RaiseGroundCommand(int tick, PlayerId issuer, uint sequence, EntityId caster, FixVec2 target) : base(tick, issuer, sequence)
        {
            Caster = caster;
            Target = target;
        }

        /// <summary>Machine-readable kind name: "raise_ground".</summary>
        public override string Kind => KindName;

        /// <summary>Applies the command; see the class summary for the rejections.</summary>
        public override CommandResult Apply(Simulation sim)
        {
            if (!sim.Units.TryGet(Caster, out Unit? caster) || caster.Health <= Fix64.Zero)
            {
                return CommandResult.Reject("unknown_unit");
            }
            if (Issuer.IsValid && caster.Owner != Issuer)
            {
                return CommandResult.Reject("not_owner");
            }
            // The mechanic that knows the Tailoring factions; absent when the match has no Earth player.
            TailoringMechanic? mechanic = null;
            if (sim.Mechanics.TryGetValue(TailoringMechanic.MechanicId, out IFactionMechanic? found))
            {
                mechanic = found as TailoringMechanic;
            }
            if (mechanic == null || !mechanic.CanRaise(sim, caster))
            {
                return CommandResult.Reject("no_ability");
            }
            if (caster.IsUnderConstruction)
            {
                return CommandResult.Reject("under_construction");
            }
            if (!Simulation.IsWithinWorldBounds(Target))
            {
                return CommandResult.Reject("out_of_bounds");
            }
            // Largest allowed centre distance. Unit: tiles. Range: 1 to 16.
            Fix64 range = sim.Tuning.Earth.RaiseRangeTiles;
            if ((Target - caster.Position).LengthSquared() > range * range)
            {
                return CommandResult.Reject("out_of_range");
            }
            if (mechanic.TryGetRaiseReadyTick(caster.Id, out int readyTick) && sim.Clock.Tick < readyTick)
            {
                return CommandResult.Reject("on_cooldown");
            }
            mechanic.Raise(sim, caster, Target);
            return CommandResult.Ok;
        }

        /// <summary>Feeds the command's parameters into a hash in a fixed order.</summary>
        public override void WriteHash(StateHasher hasher)
        {
            hasher.Write(Kind);
            hasher.Write(Caster);
            hasher.Write(Target);
        }
    }
}
