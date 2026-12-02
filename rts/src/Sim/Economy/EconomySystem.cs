// rts/src/Sim/Economy/EconomySystem.cs
// The Phase 1 economy: the worker gather loop, production queues, structure construction, footprints and supply. Part of
// Rts.Sim.Economy. Runs once per tick inside Simulation.Step after combat (step order in Simulation.cs). All work walks units in
// ascending entity ID order over a snapshot of the IDs, so units spawned this tick (trained units) first act next tick.
//
// Worker loop (GatherState): ToField -> Waiting (queue for a slot) -> Gathering (holds a slot) -> ToDropOff -> deposit -> ToField ... until the field is empty.
//   * ToField: the worker walks to the field's tile centre. It counts as arrived within interact_range_tiles (never less than
//     the movement arrival radius). A worker that stops short of the field (no move target left and not in range: unreachable)
//     gives up and goes Idle.
//   * Waiting (field_saturation.md): every arrival queues here on the arrival tick (GatherQueuedTick). Each tick AssignGatherSlots
//     (7a) gives free slots to waiting workers in (queue tick, slot grants, ID) order; a field has gather_slots_per_common_field (rare: gather_slots_per_rare_field)
//     slots, shared by every player. A Waiting worker whose field is depleted goes Idle; one pushed out of range walks back and queues again.
//   * Gathering: holds a slot and waits gather_seconds_per_trip, then takes min(gather_amount_per_trip, remaining) from the field
//     and leaves the slot. If that empties the field, FieldDepletedEvent is emitted.
//   * ToDropOff: walks to the owner's nearest drop-off (a Rooted HQ or a complete is_drop_off structure; re-evaluated every tick,
//     ties to the lowest ID) and deposits when within interact_range_tiles of its edge; ResourceDepositedEvent follows. With no
//     drop-off the worker goes Idle and keeps its load. After the deposit the worker returns to the field, or goes Idle when
//     the field is empty.
//   * Moves, attack orders and stop cancel the loop (the load stays carried; a later gather order deposits it first).
// Production: each producer has one queue, head first. The head counts down build_seconds (in ticks) while the producer is
//   complete (and, for an HQ, Rooted); at 0 the unit appears on the first free tile next to the producer (EconomyRules.
//   TryFindSpawnPosition) and UnitTrainedEvent is emitted; with no free tile it waits and retries next tick. A queued unit
//   reserves its supply and its cost is paid when queued; cancel_production refunds an entry in full; a lost producer refunds nothing.
//   A producer with a rally point (set_rally_point) sends each unit it trains there with a plain move order, when the unit can move and is not movement-locked (a Rooted HQ).
//   A research item (research_and_unlocks.md) sits in the same queue: it counts down research_seconds, needs no spawn tile, and at 0 adds its ID
//   to the owner's research set and emits ResearchCompletedEvent; the next entry then starts with its own stored length (Unit.ProductionEntries; each entry also stores its price, health fraction and origin, specs/earth_faction.md C1; a finished entry with a health fraction below 1 spawns its unit at that share of maximum health, at least 1).
// Build orders (BuildOrderState; specs/worker_construction.md): BuildStructureCommand pays the cost, records the order on the
//   worker and sends it to the site (ToSite). StepBuild runs after StepGather and before StepProduction, when the worker has
//   BuildState != None.
//   * ToSite: within reach (interact range plus the structure's radius, to the site centre) the worker stops, the site is
//     checked (blocked by a structure, or a non-air unit stands on the tile) and the placement countdown of
//     worker_placement_seconds starts (BuildOrderStartedEvent). A site failure cancels the order (site_blocked or
//     site_occupied); a walk that ends short cancels it (unreachable). Both refund the cost and send the worker back to the
//     gather field it left.
//   * Placing: counts down one tick per step; at 0 the site is checked again and the structure is spawned under construction
//     (StructurePlacedEvent). The worker is free again at once. A countdown set on arrival tick A ends on tick A + P.
//   * The structure starts at construction_start_health_fraction of its health and gains the rest evenly over build_seconds
//     (StepConstruction). Its countdown first runs on the tick AFTER it is placed, because the spawned unit is not in this
//     step's snapshot, so it completes on A + P + build_ticks, one tick later than the old rule (a structure placed by command
//     on tick T completed on T + build_ticks - 1). While under construction it is no drop-off, producer or supply source and
//     its weapon is off. StructureCompletedEvent is emitted at the end.
//   * Wall lines (BuildWallLineCommand, walls_and_tech.md D): the command pays for every kept tile at once, makes the first tile the
//     order and keeps the rest on the worker as BuildQueue (tile indices). When a structure is placed, or the active tile is cancelled
//     with resume (site_blocked, site_occupied, unreachable), AdvanceBuildQueue takes the next tile (a tile that is blocked by then is
//     dropped with a refund, BuildLineTileSkippedEvent site_blocked) and the order is accepted again with cost 0; with the queue empty
//     the worker resumes its gather field as for a single order. CancelBuild without resume (new orders, worker removal) refunds the
//     active tile and then one tile's cost per queued tile and clears the queue. Each queued tile reserves its supply in RecomputeSupply.
//   * CancelBuild refunds the definition's cost and emits BuildOrderCancelledEvent. Accepted move, attack, stop, gather and build
//     orders cancel with new_order; a removed worker cancels with worker_lost (OnUnitRemoved, so deaths in step 6d).
// Footprint: a unit whose definition has footprint 1 adds a Footprint blocker to its tile at spawn and removes it when it
//   is removed (OnUnitRemoved), unless another footprint unit shares the tile. A wall (is_wall) writes BuiltWall instead of Footprint
//   (flood water stays on it) and only another unit writing the same flag on the tile keeps it (walls_and_tech.md W.1). A gate
//   (is_gate) writes Gate and sets the tile's GateTeam to its owner's team; stacked gates keep the first team, and removal hands
//   the tile to the lowest-ID remaining gate's team (walls_and_tech.md G.1 rule 2).
// Supply: RecomputeSupply sums, per player, the supply of every living unit plus every queued unit plus every pending build
//   order (replaced by the structure itself when it appears), and the supply cap. It
//   scans all units, O(n) per call; it runs at the end of every economy step and before each train or build command (so two
//   commands in one tick see each other). Cheap at Phase 1 sizes; the planned replacement is incremental counters once unit
//   counts need it.
using System;
using System.Collections.Generic;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Units;

namespace Rts.Sim.Economy
{
    /// <summary>Gathering, production, construction and supply for every player.</summary>
    public static class EconomySystem
    {
        /// <summary>Slows a worker that carries resources by worker_speed_multiplier_while_carrying (tuning/economy.json). Registered with the simulation at match start.</summary>
        private sealed class CarryingSpeedModifier : ISpeedModifier
        {
            /// <summary>Stable modifier ID; fixes the multiplication order. Range: fixed text "economy.carrying".</summary>
            public string Id => "economy.carrying";

            /// <summary>The tuning multiplier while the unit carries anything, else 1. Unit: multiplier of base speed. Range: 0.1 to 2.</summary>
            public Fix64 SpeedMultiplier(Simulation sim, Unit unit)
            {
                return unit.CarriedAmount > 0 ? sim.Tuning.Economy.WorkerSpeedMultiplierWhileCarrying : Fix64.One;
            }
        }

        /// <summary>Gives every player the starting stock and works out the first supply figures. Internal: <see cref="Simulation.Start"/> only.</summary>
        internal static void OnMatchStart(Simulation sim)
        {
            foreach (Player player in sim.Players.All)
            {
                player.SetStock(sim.Tuning.Economy.StartingCommon, sim.Tuning.Economy.StartingRare);
            }
            RecomputeSupply(sim);
        }

        /// <summary>Registers the carrying speed modifier. Internal: <see cref="Simulation.Start"/> only, inside the window where modifiers may be registered.</summary>
        internal static void RegisterModifiers(Simulation sim)
        {
            sim.RegisterSpeedModifier(new CarryingSpeedModifier());
        }

        /// <summary>Adds the footprint blocker of a new structure. Internal: <see cref="Simulation.SpawnUnit"/> only.</summary>
        internal static void OnUnitSpawned(Simulation sim, Unit unit)
        {
            if (unit.Definition.Economy.FootprintTiles <= 0)
            {
                return;
            }
            // Tile the structure covers. Unit: tile index. Range: 0 to tile count - 1.
            int tile = sim.Terrain.TileOf(unit.Position);
            if (BlockerOf(unit.Definition) != TileBlockers.Gate)
            {
                sim.Terrain.AddBlockers(sim, tile, BlockerOf(unit.Definition));
            }
            else if ((sim.Terrain[tile].Blockers & TileBlockers.Gate) == 0)
            {
                // A second gate on a gate tile (script only) leaves the flag and the first gate's team alone.
                sim.Terrain.SetGate(sim, tile, sim.Players.TeamOf(unit.Owner));
            }
        }

        /// <summary>The blocker flag a structure writes on its tile: Gate for a gate, BuiltWall for another wall, Footprint otherwise.</summary>
        private static TileBlockers BlockerOf(UnitDefinition definition)
        {
            if (definition.Economy.IsGate)
            {
                return TileBlockers.Gate;
            }
            return definition.Economy.IsWall ? TileBlockers.BuiltWall : TileBlockers.Footprint;
        }

        /// <summary>Removes the footprint blocker of a removed structure unless another footprint unit of the same wall kind shares its tile. Internal: <see cref="Simulation.RemoveUnit"/> only.</summary>
        internal static void OnUnitRemoved(Simulation sim, Unit removed)
        {
            // A removed worker's pending build order is refunded; the unit is gone, so there is nothing to resume.
            CancelBuild(sim, removed, "worker_lost", false);
            if (removed.Definition.Economy.FootprintTiles <= 0)
            {
                return;
            }
            // Tile the structure covered.
            int tile = sim.Terrain.TileOf(removed.Position);
            // The flag this structure wrote on the tile.
            TileBlockers flag = BlockerOf(removed.Definition);
            foreach (Unit other in sim.Units.All)
            {
                if (other.Definition.Economy.FootprintTiles > 0 && BlockerOf(other.Definition) == flag && sim.Terrain.TileOf(other.Position) == tile)
                {
                    if (flag == TileBlockers.Gate)
                    {
                        // The lowest-ID remaining gate (first in ascending order) decides who may cross; the grid ignores a no-change write.
                        TeamId remaining = sim.Players.TeamOf(other.Owner);
                        if (sim.Terrain[tile].GateTeam != remaining)
                        {
                            sim.Terrain.SetGate(sim, tile, remaining);
                        }
                    }
                    return;
                }
            }
            sim.Terrain.RemoveBlockers(sim, tile, flag);
        }

        /// <summary>
        /// Recomputes every player's supply used and cap from the units that exist and the queues. A unit owned by nobody or by an
        /// unknown player counts for nobody. Unit: supply. See the file header for the cost.
        /// </summary>
        internal static void RecomputeSupply(Simulation sim)
        {
            if (!sim.IsStepping)
            {
                throw new InvalidOperationException("EconomySystem.RecomputeSupply can only run inside Simulation.Start or Simulation.Step.");
            }
            // Supply used and supply provided per player, in ascending player ID order.
            SortedDictionary<PlayerId, int> used = new SortedDictionary<PlayerId, int>();
            SortedDictionary<PlayerId, int> provided = new SortedDictionary<PlayerId, int>();
            foreach (Player player in sim.Players.All)
            {
                used[player.Id] = 0;
                provided[player.Id] = 0;
            }
            foreach (Unit unit in sim.Units.All)
            {
                if (!used.ContainsKey(unit.Owner))
                {
                    continue;
                }
                used[unit.Owner] += EconomyRules.SupplyOf(sim, unit.Definition);
                // Definition of the structure a pending build order will place; the out value is unused when the unit has no order.
                if (unit.BuildState != BuildOrderState.None && sim.Content.Units.TryGetValue(unit.BuildDefinitionId, out UnitDefinition? pendingDefinition))
                {
                    // The active order plus every queued wall-line tile reserves the structure's supply once each.
                    used[unit.Owner] += EconomyRules.SupplyOf(sim, pendingDefinition) * (1 + unit.BuildQueue.Count);
                }
                foreach (string queued in unit.ProductionQueue)
                {
                    if (sim.Content.Units.TryGetValue(queued, out UnitDefinition? queuedDefinition))
                    {
                        used[unit.Owner] += EconomyRules.SupplyOf(sim, queuedDefinition);
                    }
                }
                if (!unit.IsUnderConstruction)
                {
                    provided[unit.Owner] += unit.Definition.Economy.ProvidesSupply;
                }
            }
            foreach (Player player in sim.Players.All)
            {
                // Cap before the global limit. Unit: supply.
                int cap = sim.Tuning.Economy.BaseSupply + provided[player.Id];
                player.SetSupply(used[player.Id], Math.Min(sim.Tuning.Supply.SupplyCap, cap));
            }
        }

        /// <summary>Runs one tick of gathering, production and construction, then refreshes supply. Internal: only <see cref="Simulation.Step"/> calls it.</summary>
        internal static void Step(Simulation sim)
        {
            if (!sim.IsStepping)
            {
                throw new InvalidOperationException("EconomySystem.Step can only run inside Simulation.Step.");
            }
            // 7a: waiting workers take free field slots; 7b: the unit loop below.
            AssignGatherSlots(sim);
            // Snapshot of live unit IDs in ascending order; units spawned during the loop are not visited this tick.
            List<EntityId> ids = sim.Units.IdsSnapshot();
            foreach (EntityId id in ids)
            {
                if (!sim.Units.TryGet(id, out Unit? unit))
                {
                    continue;
                }
                if (unit.IsUnderConstruction)
                {
                    StepConstruction(sim, unit);
                }
                if (unit.GatherState != GatherState.Idle)
                {
                    StepGather(sim, unit);
                }
                if (unit.BuildState != BuildOrderState.None)
                {
                    StepBuild(sim, unit);
                }
                if (unit.ProductionQueue.Count > 0)
                {
                    StepProduction(sim, unit);
                }
            }
            RecomputeSupply(sim);
        }

        /// <summary>Step 7a: counts the Gathering workers per field, then gives each free slot to the first Waiting worker in (GatherQueuedTick, GatherSlotGrants, ID) order. Skips depleted fields and workers out of interact range (StepGather deals with them).</summary>
        private static void AssignGatherSlots(Simulation sim)
        {
            // Waiting workers collected in ascending ID order. Unit: workers. Range: 0 to the unit count.
            List<Unit> waiting = new List<Unit>();
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.GatherState == GatherState.Waiting && unit.GatherFieldIndex >= 0 && unit.GatherFieldIndex < sim.Resources.Count)
                {
                    waiting.Add(unit);
                }
            }
            if (waiting.Count == 0)
            {
                return;
            }
            // Gathering workers per field, by field index. Unit: workers. Range: 0 upward.
            int[] occupied = new int[sim.Resources.Count];
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.GatherState == GatherState.Gathering && unit.GatherFieldIndex >= 0 && unit.GatherFieldIndex < occupied.Length)
                {
                    occupied[unit.GatherFieldIndex]++;
                }
            }
            // Total order (queue tick, slot grants, ID): the worker with the fewest grants so far goes first, so lockstep groups rotate fairly
            // and the unstable List.Sort is still deterministic.
            waiting.Sort((a, b) =>
            {
                // Comparison of the queue ticks, then the grant counts. Unit: sign (-1, 0, 1).
                int byTick = a.GatherQueuedTick.CompareTo(b.GatherQueuedTick);
                if (byTick == 0)
                {
                    byTick = a.GatherSlotGrants.CompareTo(b.GatherSlotGrants);
                }
                return byTick != 0 ? byTick : a.Id.CompareTo(b.Id);
            });
            // Reach for the interact test. Unit: tiles. Range: 0.5 to 4.
            Fix64 reach = InteractRange(sim);
            foreach (Unit worker in waiting)
            {
                // The field the worker waits at.
                ResourceFieldState field = sim.Resources[worker.GatherFieldIndex];
                // Centre of the field's tile. Unit: tiles.
                FixVec2 fieldPoint = sim.Terrain.CentreOf(sim.Terrain.IndexOf(field.X, field.Y));
                if (field.IsDepleted || !Within(worker.Position, fieldPoint, reach))
                {
                    continue;
                }
                if (occupied[field.Index] < sim.Tuning.Economy.GatherSlots(field.Kind))
                {
                    worker.SetGather(GatherState.Gathering, field.Index, sim.Tuning.Economy.GatherTicksPerTrip(sim.Clock));
                    worker.AddGatherSlotGrant();
                    occupied[field.Index]++;
                }
            }
        }

        /// <summary>Distance a worker must come within to gather or deposit: interact_range_tiles, never less than the movement arrival radius. Unit: tiles. Range: 0.5 to 4.</summary>
        private static Fix64 InteractRange(Simulation sim)
        {
            return Fix64.Max(sim.Tuning.Economy.InteractRangeTiles, sim.Tuning.Terrain.ArrivalRadiusTiles);
        }

        /// <summary>True when the centre distance from <paramref name="a"/> to <paramref name="b"/> is at most <paramref name="reach"/> (compared squared).</summary>
        private static bool Within(FixVec2 a, FixVec2 b, Fix64 reach)
        {
            // Offset between the points. Unit: tiles.
            FixVec2 delta = b - a;
            return delta.LengthSquared() <= reach * reach;
        }

        /// <summary>
        /// Puts a worker onto a gather loop toward a field, as the gather command does after its checks. The unit stays Idle when the
        /// field index is out of range or the field is depleted, or when it carries a load and the owner has no drop-off (the load is kept).
        /// Internal: the gather command and the build order code only.
        /// </summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="unit">The worker.</param>
        /// <param name="fieldIndex">Field to work. Unit: field index. Range: 0 to field count - 1, else the unit stays Idle.</param>
        internal static void StartGatherLoop(Simulation sim, Unit unit, int fieldIndex)
        {
            if (fieldIndex < 0 || fieldIndex >= sim.Resources.Count || sim.Resources[fieldIndex].IsDepleted)
            {
                return;
            }
            // The chosen field.
            ResourceFieldState field = sim.Resources[fieldIndex];
            if (unit.CarriedAmount > 0)
            {
                // Nearest drop-off for the load the worker still carries.
                Unit? dropOff = EconomyRules.NearestDropOff(sim, unit.Owner, unit.Position);
                if (dropOff == null)
                {
                    return;
                }
                unit.SetGather(GatherState.ToDropOff, fieldIndex, 0);
                unit.SetMoveTarget(EconomyRules.StandablePointNear(sim, dropOff.Position, unit.EffectiveLayer));
                return;
            }
            unit.SetGather(GatherState.ToField, fieldIndex, 0);
            unit.SetMoveTarget(EconomyRules.StandablePointNear(sim, sim.Terrain.CentreOf(sim.Terrain.IndexOf(field.X, field.Y)), unit.EffectiveLayer));
        }

        /// <summary>
        /// Ends a worker's build order with a refund of the structure's cost and a BuildOrderCancelledEvent. Does nothing when the
        /// worker has no order. Does not recompute supply: the callers do (command path before its supply check, economy step at its end).
        /// Internal: commands, the removal hook and the economy step.
        /// </summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="worker">The worker (it may already have left the registry).</param>
        /// <param name="reason">One of new_order, worker_lost, site_blocked, site_occupied, unreachable.</param>
        /// <param name="resume">True to send the worker back to the gather field it left, when there is one.</param>
        internal static void CancelBuild(Simulation sim, Unit worker, string reason, bool resume)
        {
            if (worker.BuildState == BuildOrderState.None)
            {
                return;
            }
            // Refund amounts. Unit: resource units. Range: 0 upward.
            int refundCommon = 0;
            int refundRare = 0;
            // Definition of the structure whose cost is refunded; null when the ID is unknown (nothing to refund).
            if (sim.Content.Units.TryGetValue(worker.BuildDefinitionId, out UnitDefinition? definition))
            {
                refundCommon = definition.CostCommon;
                refundRare = definition.CostRare;
            }
            // The player who gets the refund; absent when the owner left the registry.
            if (sim.Players.TryGet(worker.Owner, out Player? owner))
            {
                owner.AddResource(ResourceKind.Common, refundCommon);
                owner.AddResource(ResourceKind.Rare, refundRare);
            }
            sim.Events.Add(new BuildOrderCancelledEvent(sim.Clock.Tick, worker.Id, worker.Owner, worker.BuildDefinitionId, worker.BuildTileX, worker.BuildTileY, reason, refundCommon, refundRare));
            // Gather field to go back to. Unit: field index. Range: -1 or more.
            int resumeField = worker.BuildResumeFieldIndex;
            if (resume)
            {
                // Takes the next queued wall tile, or clears the order and resumes the gather field when none is left.
                AdvanceBuildQueue(sim, worker, resumeField);
                return;
            }
            // Queued wall-line tiles are refunded one tile's cost each, in queue order (walls_and_tech.md D.2 rule 7).
            // Queued tile index being refunded. Unit: tile index. Range: 0 to tile count - 1.
            foreach (int queued in worker.BuildQueue)
            {
                if (sim.Players.TryGet(worker.Owner, out Player? queuedOwner))
                {
                    queuedOwner.AddResource(ResourceKind.Common, refundCommon);
                    queuedOwner.AddResource(ResourceKind.Rare, refundRare);
                }
                sim.Events.Add(new BuildLineTileSkippedEvent(sim.Clock.Tick, worker.Id, worker.Owner, worker.BuildDefinitionId, sim.Terrain.XOf(queued), sim.Terrain.YOf(queued), reason, refundCommon, refundRare));
            }
            worker.ClearBuildQueue();
            worker.ClearBuildOrder();
        }

        /// <summary>
        /// Moves a worker on after its active build order ended (placed, or cancelled with resume): drops queued wall-line tiles that are
        /// now blocked (BuildLineTileSkippedEvent site_blocked, one tile's cost refunded), makes the first other tile the order (cost 0, it
        /// was paid with the line) and sends the worker to it; with none left it clears the order and resumes the gather field
        /// (walls_and_tech.md D.2 rule 5). Internal: this class only. The worker's BuildDefinitionId must still be set.
        /// </summary>
        /// <param name="sim">The stepping simulation.</param>
        /// <param name="worker">The worker.</param>
        /// <param name="resumeField">Gather field to resume when the queue runs out. Unit: field index. Range: -1 (none) or 0 to field count - 1.</param>
        private static void AdvanceBuildQueue(Simulation sim, Unit worker, int resumeField)
        {
            // Definition of the queued structures, or null when its ID is unknown (nothing to refund).
            sim.Content.Units.TryGetValue(worker.BuildDefinitionId, out UnitDefinition? definition);
            // Definition ID kept before SetBuildOrder or ClearBuildOrder overwrite it.
            string definitionId = worker.BuildDefinitionId;
            while (worker.BuildQueue.Count > 0)
            {
                // Next queued tile and its coordinates. Unit: tile index; tiles.
                int tile = worker.PopBuildQueueHead();
                int x = sim.Terrain.XOf(tile);
                int y = sim.Terrain.YOf(tile);
                if (sim.Terrain[tile].IsBlocked)
                {
                    // Refund of one tile's cost. Unit: resource units. Range: 0 upward.
                    int refundCommon = definition?.CostCommon ?? 0;
                    int refundRare = definition?.CostRare ?? 0;
                    if (sim.Players.TryGet(worker.Owner, out Player? owner))
                    {
                        owner.AddResource(ResourceKind.Common, refundCommon);
                        owner.AddResource(ResourceKind.Rare, refundRare);
                    }
                    sim.Events.Add(new BuildLineTileSkippedEvent(sim.Clock.Tick, worker.Id, worker.Owner, definitionId, x, y, "site_blocked", refundCommon, refundRare));
                    continue;
                }
                worker.SetBuildOrder(definitionId, x, y, resumeField);
                worker.SetMoveTarget(sim.Terrain.CentreOf(tile));
                sim.Events.Add(new BuildOrderAcceptedEvent(sim.Clock.Tick, worker.Id, worker.Owner, definitionId, x, y, 0, 0));
                return;
            }
            worker.ClearBuildOrder();
            if (resumeField >= 0)
            {
                StartGatherLoop(sim, worker, resumeField);
            }
        }

        /// <summary>
        /// Site check for a build order: "site_blocked" when the tile is blocked, "site_occupied" when a non-air unit stands on it
        /// (the builder included), else null.
        /// </summary>
        private static string? SiteProblem(Simulation sim, int tile)
        {
            if (sim.Terrain[tile].IsBlocked)
            {
                return "site_blocked";
            }
            foreach (Unit other in sim.Units.All)
            {
                if (other.EffectiveLayer != MovementLayer.Air && sim.Terrain.TileOf(other.Position) == tile)
                {
                    return "site_occupied";
                }
            }
            return null;
        }

        /// <summary>Advances one worker's build order by one tick (specs/worker_construction.md section 3.2).</summary>
        private static void StepBuild(Simulation sim, Unit worker)
        {
            // Definition of the structure being built; a missing one drops the order.
            if (!sim.Content.Units.TryGetValue(worker.BuildDefinitionId, out UnitDefinition? definition))
            {
                worker.ClearBuildQueue();
                worker.ClearBuildOrder();
                return;
            }
            // Site tile index and centre. Unit: tile index; tiles.
            int tile = sim.Terrain.IndexOf(worker.BuildTileX, worker.BuildTileY);
            FixVec2 siteCentre = sim.Terrain.CentreOf(tile);
            if (worker.BuildState == BuildOrderState.ToSite)
            {
                // Reach to the site centre: interact range plus the structure's radius. Unit: tiles.
                Fix64 reach = InteractRange(sim) + definition.Radius;
                if (Within(worker.Position, siteCentre, reach))
                {
                    worker.ClearMoveTarget();
                    // Result of the site check; null means the site is free.
                    string? problem = SiteProblem(sim, tile);
                    if (problem != null)
                    {
                        CancelBuild(sim, worker, problem, true);
                        return;
                    }
                    // Placement time. Unit: ticks. Range: 1 upward.
                    int placementTicks = sim.Tuning.Economy.WorkerPlacementTicks(sim.Clock);
                    worker.StartPlacing(placementTicks);
                    sim.Events.Add(new BuildOrderStartedEvent(sim.Clock.Tick, worker.Id, definition.Id, worker.BuildTileX, worker.BuildTileY, placementTicks));
                }
                else if (!worker.HasMoveTarget)
                {
                    // Movement gave up or something cleared the order. A blocked or occupied site is approached from the side and the
                    // worker can stop just outside reach, so name that reason first; otherwise the site cannot be reached.
                    string? stopProblem = SiteProblem(sim, tile);
                    CancelBuild(sim, worker, stopProblem ?? "unreachable", true);
                }
                return;
            }
            worker.TickPlacing();
            if (worker.BuildTicksRemaining > 0)
            {
                return;
            }
            // Result of the second site check, on the tick the structure would appear.
            string? lateProblem = SiteProblem(sim, tile);
            if (lateProblem != null)
            {
                CancelBuild(sim, worker, lateProblem, true);
                return;
            }
            // The new structure; the footprint blocker is added by the spawn path. It is not in this step's snapshot, so its
            // construction countdown first runs next tick.
            Unit structure = sim.SpawnUnit(definition, worker.Owner, siteCentre);
            structure.SetHealth(definition.MaxHealth * sim.Tuning.Economy.ConstructionStartHealthFraction);
            structure.SetConstructionTicks(EconomyRules.BuildTicks(sim, definition));
            sim.Events.Add(new StructurePlacedEvent(sim.Clock.Tick, worker.Id, structure.Id, definition.Id, worker.BuildTileX, worker.BuildTileY));
            // Next queued wall tile, or the gather field the worker left (walls_and_tech.md D.2 rule 5).
            AdvanceBuildQueue(sim, worker, worker.BuildResumeFieldIndex);
        }

        /// <summary>Counts a structure's construction down, adds its health share, and completes it at 0.</summary>
        private static void StepConstruction(Simulation sim, Unit unit)
        {
            // Total construction time of this structure. Unit: ticks. Range: 1 upward.
            int total = EconomyRules.BuildTicks(sim, unit.Definition);
            // Health gained over the whole build. Unit: health points. Range: 0 to the definition's max health.
            Fix64 span = unit.Definition.MaxHealth - unit.Definition.MaxHealth * sim.Tuning.Economy.ConstructionStartHealthFraction;
            // Health gained this tick: an even share, truncated.
            Fix64 gain = span / total;
            unit.SetHealth(unit.Health + gain);
            unit.TickConstruction();
            if (unit.ConstructionTicksRemaining > 0)
            {
                return;
            }
            // Rounding left over by the truncated shares; added once at the end so an undamaged structure finishes at full health.
            Fix64 residue = span - gain * total;
            unit.SetHealth(unit.Health + residue);
            sim.Events.Add(new StructureCompletedEvent(sim.Clock.Tick, unit.Id, unit.Definition.Id));
        }

        /// <summary>Advances one worker's gather loop by one tick.</summary>
        private static void StepGather(Simulation sim, Unit worker)
        {
            if (worker.GatherFieldIndex < 0 || worker.GatherFieldIndex >= sim.Resources.Count)
            {
                worker.ClearGather();
                return;
            }
            // The field being worked.
            ResourceFieldState field = sim.Resources[worker.GatherFieldIndex];
            // Centre of the field's tile, where the worker stands to gather. Unit: tiles.
            FixVec2 fieldPoint = sim.Terrain.CentreOf(sim.Terrain.IndexOf(field.X, field.Y));
            switch (worker.GatherState)
            {
                case GatherState.ToField:
                    if (field.IsDepleted)
                    {
                        EndOrReturn(sim, worker);
                    }
                    else if (Within(worker.Position, fieldPoint, InteractRange(sim)))
                    {
                        worker.ClearMoveTarget();
                        worker.SetGatherWaiting(field.Index, sim.Clock.Tick);
                    }
                    else if (!worker.HasMoveTarget)
                    {
                        // Stopped short of the field: it cannot be reached.
                        worker.ClearGather();
                    }
                    break;
                case GatherState.Waiting:
                    if (field.IsDepleted)
                    {
                        worker.ClearGather();
                        worker.ClearMoveTarget();
                    }
                    else if (!Within(worker.Position, fieldPoint, InteractRange(sim)))
                    {
                        // Pushed away (flood wave): walk back and queue again with a new tick.
                        worker.SetGather(GatherState.ToField, field.Index, 0);
                        worker.SetMoveTarget(EconomyRules.StandablePointNear(sim, fieldPoint, worker.EffectiveLayer));
                    }
                    break;
                case GatherState.Gathering:
                    if (field.IsDepleted)
                    {
                        worker.ClearGather();
                        break;
                    }
                    if (worker.GatherTicksRemaining > 0)
                    {
                        worker.SetGather(GatherState.Gathering, field.Index, worker.GatherTicksRemaining - 1);
                    }
                    if (worker.GatherTicksRemaining == 0)
                    {
                        // Load taken from the field. Unit: resource units. Range: 0 to gather_amount_per_trip.
                        int taken = field.Take(sim.Tuning.Economy.GatherAmountPerTrip);
                        if (taken > 0)
                        {
                            worker.SetCarried(field.Kind, taken);
                        }
                        if (taken > 0 && field.IsDepleted)
                        {
                            sim.Events.Add(new FieldDepletedEvent(sim.Clock.Tick, field.Index, field.Kind));
                        }
                        EndOrReturn(sim, worker);
                    }
                    break;
                case GatherState.ToDropOff:
                    StepToDropOff(sim, worker, field);
                    break;
            }
        }

        /// <summary>After a load is taken (or the field is found empty): head for a drop-off if carrying, else stop.</summary>
        private static void EndOrReturn(Simulation sim, Unit worker)
        {
            if (worker.CarriedAmount <= 0)
            {
                worker.ClearGather();
                worker.ClearMoveTarget();
                return;
            }
            // Nearest drop-off of the owner, or null.
            Unit? dropOff = EconomyRules.NearestDropOff(sim, worker.Owner, worker.Position);
            if (dropOff == null)
            {
                worker.ClearGather();
                worker.ClearMoveTarget();
                return;
            }
            worker.SetGather(GatherState.ToDropOff, worker.GatherFieldIndex, 0);
            worker.SetMoveTarget(EconomyRules.StandablePointNear(sim, dropOff.Position, worker.EffectiveLayer));
        }

        /// <summary>Walks a loaded worker to its nearest drop-off and deposits there.</summary>
        private static void StepToDropOff(Simulation sim, Unit worker, ResourceFieldState field)
        {
            // Nearest drop-off of the owner now, or null when the last one is gone.
            Unit? dropOff = EconomyRules.NearestDropOff(sim, worker.Owner, worker.Position);
            if (dropOff == null)
            {
                worker.ClearGather();
                worker.ClearMoveTarget();
                return;
            }
            // Reach for depositing: interact range from the drop-off's edge. Unit: tiles.
            Fix64 reach = InteractRange(sim) + dropOff.Definition.Radius;
            if (Within(worker.Position, dropOff.Position, reach))
            {
                // Player who receives the load.
                Player owner = sim.Players.TryGet(worker.Owner, out Player? found) ? found : throw new InvalidOperationException("Worker owner is not a player.");
                // Amount and kind being deposited.
                int amount = worker.CarriedAmount;
                ResourceKind kind = worker.CarriedKind;
                owner.AddResource(kind, amount);
                worker.ClearCarried();
                sim.Events.Add(new ResourceDepositedEvent(sim.Clock.Tick, worker.Id, dropOff.Id, worker.Owner, kind, amount));
                if (field.IsDepleted)
                {
                    worker.ClearGather();
                    worker.ClearMoveTarget();
                }
                else
                {
                    worker.SetGather(GatherState.ToField, field.Index, 0);
                    worker.SetMoveTarget(EconomyRules.StandablePointNear(sim, sim.Terrain.CentreOf(sim.Terrain.IndexOf(field.X, field.Y)), worker.EffectiveLayer));
                }
                return;
            }
            // Where to walk: the drop-off, or a free tile beside it when its own tile is blocked.
            FixVec2 approach = EconomyRules.StandablePointNear(sim, dropOff.Position, worker.EffectiveLayer);
            if (!worker.HasMoveTarget)
            {
                // Stopped short of the drop-off: it cannot be reached.
                worker.ClearGather();
                return;
            }
            if (worker.MoveTarget != approach)
            {
                // The nearest drop-off changed (for example an HQ rooted): head for the new one.
                worker.SetMoveTarget(approach);
            }
        }

        /// <summary>Counts a producer's head-of-queue time down and releases the unit when it is done; a finished research item sets the owner's research flag instead (ResearchCompletedEvent).</summary>
        private static void StepProduction(Simulation sim, Unit producer)
        {
            if (producer.IsUnderConstruction || (producer.Definition.Hq != null && producer.HqState != HqState.Rooted))
            {
                return;
            }
            producer.TickProduction();
            if (producer.ProductionTicksRemaining > 0)
            {
                return;
            }
            // Definition ID at the head of the queue and its definition.
            string headId = producer.ProductionQueue[0];
            // Stored data of the head entry: its health fraction (unit: fraction; range: above 0 up to 1) and origin mechanic ID (empty unless a mechanic enqueued it).
            ProductionEntry headEntry = producer.ProductionEntries[0];
            if (sim.Content.Researches.ContainsKey(headId))
            {
                if (sim.Players.TryGet(producer.Owner, out Player? researcher))
                {
                    researcher.AddResearch(headId);
                }
                sim.Events.Add(new ResearchCompletedEvent(sim.Clock.Tick, producer.Id, producer.Owner, headId));
                producer.FinishProductionHead();
                return;
            }
            if (!sim.Content.Units.TryGetValue(headId, out UnitDefinition? definition))
            {
                producer.FinishProductionHead();
                return;
            }
            if (!EconomyRules.TryFindSpawnPosition(sim, producer.Position, definition.Layer, out FixVec2 position))
            {
                // No free tile around the producer: wait and retry next tick.
                return;
            }
            // The new unit, owned by the producer's owner.
            Unit created = sim.SpawnUnit(definition, producer.Owner, position);
            if (headEntry.HealthFraction < Fix64.One)
            {
                // A recast-style entry: start at the stored share of maximum health, never below 1 (health points).
                created.SetHealth(Fix64.Max(Fix64.One, headEntry.HealthFraction * definition.MaxHealth));
            }
            sim.Events.Add(new UnitTrainedEvent(sim.Clock.Tick, producer.Id, created.Id, definition.Id, headEntry.Origin));
            if (producer.HasRallyPoint && definition.SpeedTilesPerSecond > Fix64.Zero && !HqSystem.IsMovementLocked(created))
            {
                // The same plain move order move_unit gives a new unit (it has no build, combat or gather order to clear).
                created.SetMoveTarget(producer.RallyPoint);
            }
            producer.FinishProductionHead();
        }
    }
}
