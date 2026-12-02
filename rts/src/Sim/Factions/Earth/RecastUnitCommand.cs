// rts/src/Sim/Factions/Earth/RecastUnitCommand.cs
// The recast command of the Earth faction: recast_unit (spec: rts/docs/specs/earth_faction.md 2.3). Part of Rts.Sim.Factions.Earth.
// It lives with the mechanic so the core (Commands, Data) never names a faction; its codec is RecastUnitCodec and its script reader RecastUnitScriptParser,
// both registered in BuiltInMechanics. Every number (fee fraction, length, range, stations, switches) is read from rts/data/tuning/earth.json.
using System;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Economy;
using Rts.Sim.Events;
using Rts.Sim.Teams;
using Rts.Sim.Units;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>
    /// A Tailoring unit next to a Shaping Structure becomes another unit of its faction: the unit is removed (reason "recast", no kill) and the station queues the new
    /// unit with the old unit's health fraction. Script name <c>recast_unit</c>. Rejections, in this order: unknown_unit (the unit is not live), not_owner (the issuer is
    /// a valid player other than the owner), not_recastable (not a Tailoring unit, a structure, an HQ, a worker or immobile), no_station (the station is not live, not the
    /// owner's, or not in recast_station_units), under_construction (the station), cannot_recast_into (the target is not in the owner's faction, equals the unit's own
    /// ID, or is a structure, HQ, worker or immobile), missing_prerequisite, out_of_range (edge distance above recast_range_tiles), queue_full, insufficient_resources,
    /// supply_cap. The last three follow train_unit's order.
    /// </summary>
    public sealed class RecastUnitCommand : Command
    {
        /// <summary>Script and log name of the command kind.</summary>
        public const string KindName = "recast_unit";

        /// <summary>The unit to recast. Must be live and belong to the issuer.</summary>
        public EntityId Unit { get; }

        /// <summary>The Shaping Structure that does the work. Must be a live, complete station of the unit's owner.</summary>
        public EntityId Station { get; }

        /// <summary>Definition ID of the unit to become. Range: a mobile combat unit of the owner's faction other than the unit's own ID; null is stored as empty.</summary>
        public string Into { get; }

        /// <summary>Builds the command from its scheduling fields and parameters.</summary>
        public RecastUnitCommand(int tick, PlayerId issuer, uint sequence, EntityId unit, EntityId station, string into) : base(tick, issuer, sequence)
        {
            Unit = unit;
            Station = station;
            Into = into ?? string.Empty;
        }

        /// <summary>Machine-readable kind name: "recast_unit".</summary>
        public override string Kind => KindName;

        /// <summary>True for a definition that may be recast or recast into: mobile, not a structure, not an HQ and not a worker.</summary>
        /// <param name="definition">Any unit definition.</param>
        private static bool IsMobileCombatant(UnitDefinition definition)
        {
            return definition.Economy.FootprintTiles <= 0 && definition.Hq == null && !definition.Economy.CanGather && definition.SpeedTilesPerSecond > Fix64.Zero;
        }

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
            // The mechanic that knows which factions are Tailoring; absent when the match has no Earth player.
            TailoringMechanic? mechanic = null;
            if (sim.Mechanics.TryGetValue(TailoringMechanic.MechanicId, out IFactionMechanic? found))
            {
                mechanic = found as TailoringMechanic;
            }
            if (mechanic == null || !mechanic.IsTailoringUnit(sim, unit) || !IsMobileCombatant(unit.Definition) || !sim.Players.TryGet(unit.Owner, out Player? owner))
            {
                return CommandResult.Reject("not_recastable");
            }
            // Earth tuning: stations, range, fee fraction, length and the two cost and time switches.
            EarthTuning earth = sim.Tuning.Earth;
            if (!sim.Units.TryGet(Station, out Unit? station) || station.Health <= Fix64.Zero || station.Owner != unit.Owner || !Listed(earth, station.Definition.Id))
            {
                return CommandResult.Reject("no_station");
            }
            if (station.IsUnderConstruction)
            {
                return CommandResult.Reject("under_construction");
            }
            // True when the target ID is one of the owner's faction units.
            bool inFaction = false;
            if (sim.Content.Factions.TryGetValue(owner.FactionId, out FactionDefinition? faction))
            {
                // id: one unit ID of the faction. Range: every ID the faction lists.
                foreach (string id in faction.UnitIds)
                {
                    inFaction |= string.Equals(id, Into, StringComparison.Ordinal);
                }
            }
            if (!inFaction || string.Equals(Into, unit.Definition.Id, StringComparison.Ordinal)
                || !sim.Content.Units.TryGetValue(Into, out UnitDefinition? into) || !IsMobileCombatant(into))
            {
                return CommandResult.Reject("cannot_recast_into");
            }
            if (EconomyRules.FirstMissingRequirement(sim, unit.Owner, into) != null)
            {
                return CommandResult.Reject("missing_prerequisite");
            }
            // Largest allowed centre distance: the range plus both radii. Unit: tiles. Range: above 0.
            Fix64 reach = earth.RecastRangeTiles + unit.Definition.Radius + station.Definition.Radius;
            if ((unit.Position - station.Position).LengthSquared() > reach * reach)
            {
                return CommandResult.Reject("out_of_range");
            }
            if (station.ProductionQueue.Count >= sim.Tuning.Economy.MaxQueueLength)
            {
                return CommandResult.Reject("queue_full");
            }
            // Price per resource: the fee share of the target's cost, plus the upward cost difference when the switch is on. Unit: resource units. Range: 0 to 100000.
            int payCommon = Pay(earth, into.CostCommon, unit.Definition.CostCommon);
            int payRare = Pay(earth, into.CostRare, unit.Definition.CostRare);
            if (!owner.CanAfford(payCommon, payRare))
            {
                return CommandResult.Reject("insufficient_resources");
            }
            EconomySystem.RecomputeSupply(sim);
            if (owner.SupplyUsed - EconomyRules.SupplyOf(sim, unit.Definition) + EconomyRules.SupplyOf(sim, into) > owner.SupplyCap)
            {
                return CommandResult.Reject("supply_cap");
            }
            // Length in ticks: the recasting time plus the upward build-time difference when the switch is on. Unit: ticks. Range: 1 upward.
            int length = Math.Max(1, earth.RecastingTicks(sim.Clock));
            if (earth.RecastPaysTimeDifference)
            {
                length += Math.Max(0, EconomyRules.BuildTicks(sim, into) - EconomyRules.BuildTicks(sim, unit.Definition));
            }
            // Share of maximum health the unit has now, read before removal. Unit: fraction. Range: above 0 up to 1.
            Fix64 fraction = Fix64.Min(Fix64.One, unit.Health / unit.Definition.MaxHealth);
            owner.Spend(payCommon, payRare);
            sim.Events.Add(new UnitRecastEvent(sim.Clock.Tick, unit.Id, station.Id, unit.Owner, unit.Definition.Id, Into, payCommon, payRare, fraction));
            sim.RemoveUnit(unit.Id, "recast");
            station.EnqueueProduction(Into, length, payCommon, payRare, fraction, TailoringMechanic.MechanicId);
            EconomySystem.RecomputeSupply(sim);
            return CommandResult.Ok;
        }

        /// <summary>True when the definition ID is one of the tuning's recast stations.</summary>
        /// <param name="earth">The Earth tuning.</param>
        /// <param name="definitionId">A unit definition ID.</param>
        private static bool Listed(EarthTuning earth, string definitionId)
        {
            // id: one listed station ID. Range: every entry of recast_station_units.
            foreach (string id in earth.RecastStationUnits)
            {
                if (string.Equals(id, definitionId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Price of one resource: floor of the target's cost times the fee fraction, plus the upward cost difference when the switch is on (earth_faction.md 2.3).</summary>
        /// <param name="earth">The Earth tuning.</param>
        /// <param name="intoCost">Cost of the target unit in this resource. Unit: resource units. Range: 0 to 100000.</param>
        /// <param name="fromCost">Cost of the old unit in this resource. Unit: resource units. Range: 0 to 100000.</param>
        private static int Pay(EarthTuning earth, int intoCost, int fromCost)
        {
            // Fee share of the target's cost. Unit: resource units. Range: 0 to intoCost.
            int fee = (Fix64.FromInt(intoCost) * earth.RecastingCostFraction).FloorToInt();
            return fee + (earth.RecastPaysCostDifference ? Math.Max(0, intoCost - fromCost) : 0);
        }

        /// <summary>Feeds the command's parameters into a hash in a fixed order.</summary>
        public override void WriteHash(StateHasher hasher)
        {
            hasher.Write(Kind);
            hasher.Write(Unit);
            hasher.Write(Station);
            hasher.Write(Into);
        }
    }
}
