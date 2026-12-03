// rts/src/Ai/AiBrainAbilities.cs
// Rule AB of the skirmish AI (rts/docs/specs/ai_earth_abilities.md 1.1, 1.4, 1.8): one ability-use path driven by the optional per-faction plan object
// "abilities". A part of the Turn partial class (as AiBrainRaids.cs), called from rule 6 (Army) after unit control and the profile casts, before wall breach,
// the support trail and the stance orders, only when the plan has abilities. It calls each present decision rule in ordinal order of its rule ID
// (burnout, grounding, raise_ground, recast); package F4 of fire_faction.md added rule BU (burnout), which sorts first. Package A1 built the empty path; package A2 added the grounding rule; package A3 added rule RG (Raise Ground); package A4 adds rule RC (the layer-gap hysteresis, the station step and the walk-and-recast rule).
// Reads only the view, the plan entry and AiMemory. No random draw. Integers and Fix64 only; own units walked in ascending ID order.
using System;
using System.Collections.Generic;
using Rts.Sim.Core;
using Rts.Sim.Terrain;
using Rts.Sim.Units;

namespace Rts.Ai
{
    public static partial class AiBrain
    {
        private sealed partial class Turn
        {
            /// <summary>
            /// Rule AB: runs the decision rules the plan's <c>abilities</c> object carries, in ordinal order of rule ID. Called only when <see cref="AiFactionPlan.Abilities"/> is not null.
            /// </summary>
            /// <param name="armyAll">The own army units this think, ascending ID (not the active scout). Read by rule RC (package A4).</param>
            private void Abilities(List<AiUnitView> armyAll)
            {
                // The plan's abilities. Range: not null (the caller checks).
                AiAbilityPlan abilities = _plan.Abilities ?? throw new InvalidOperationException("Abilities called for a plan without abilities.");
                if (abilities.Burnout != null)
                {
                    BurnoutRule(abilities.Burnout);
                }
                if (abilities.Grounding != null && !_profile.UseCasts)
                {
                    // Rule CG already ran this think with use_casts, so the plan entry is used only without it (CG runs at most once per think).
                    CastGrounding(abilities.Grounding.MinAirSupply, abilities.Grounding.MaxCommandsPerThink);
                }
                if (abilities.RaiseGround != null)
                {
                    RaiseGroundRule(abilities.RaiseGround);
                }
                if (abilities.Recast != null)
                {
                    RecastRule(abilities, abilities.Recast, armyAll);
                }
            }

            /// <summary>
            /// Rule BU (fire_faction.md F4.3): each own unit with a ready Burnout, ascending ID, not falling back, casts when <see cref="AiAbilities.ChooseBurnout"/> holds, up to
            /// <c>max_commands_per_think</c> casts. A cast does not take control of the unit. Draws no random number.
            /// </summary>
            /// <param name="entry">The plan's <c>abilities.burnout</c> keys.</param>
            private void BurnoutRule(AiBurnoutUse entry)
            {
                // Casts emitted this think. Unit: commands. Range: 0 to max_commands_per_think.
                int emitted = 0;
                // One own unit, ascending ID.
                foreach (AiUnitView caster in _view.OwnUnits)
                {
                    if (emitted >= entry.MaxCommandsPerThink)
                    {
                        return;
                    }
                    if (caster.BurnoutHealthCost <= Fix64.Zero || _memory.FallenBack.Contains(caster.Id) || !AbilityReady(caster.BurnoutReadyTick))
                    {
                        continue;
                    }
                    if (AiAbilities.ChooseBurnout(_view, caster, entry) && Emit(AiIntent.Burnout(caster.Id)))
                    {
                        emitted++;
                    }
                }
            }

            /// <summary>
            /// Rule RG (ai_earth_abilities.md 3.2): each own raise caster with a ready ability, ascending ID, raises the patch of visible enemy ground and water army units that
            /// <see cref="AiAbilities.ChooseRaise"/> scores highest, when the score reaches <c>min_enemy_supply</c>. Enemies in a patch raised this think are not counted again, and enemies standing
            /// on an own raise still active weigh 0. Does not take control of the caster. Draws no random number.
            /// </summary>
            /// <param name="entry">The plan's <c>abilities.raise_ground</c> keys.</param>
            private void RaiseGroundRule(AiRaiseUse entry)
            {
                // Own raises that ended by this tick, ascending key. Range: keys of OwnRaises.
                List<int> expired = new List<int>();
                // One own raise: centre tile index to expiry tick.
                foreach (KeyValuePair<int, int> raise in _memory.OwnRaises)
                {
                    if (raise.Value <= _view.Tick)
                    {
                        expired.Add(raise.Key);
                    }
                }
                // One expired raise: its centre tile index. Range: a key of OwnRaises.
                // One expired raise: its centre tile index. Range: a key of OwnRaises.
                foreach (int key in expired)
                {
                    _memory.OwnRaises.Remove(key);
                }
                // Positions of the own HQ and complete drop-off structures, for the home weight. Unit: tiles.
                List<FixVec2> homes = new List<FixVec2> { _hq.Position };
                // One own unit, ascending ID.
                foreach (AiUnitView unit in _view.OwnUnits)
                {
                    if (unit.IsStructure && unit.Definition.Economy.IsDropOff && !unit.IsUnderConstruction)
                    {
                        homes.Add(unit.Position);
                    }
                }
                // Enemies inside a patch raised this think.
                SortedSet<EntityId> covered = new SortedSet<EntityId>();
                // Raise intents emitted this think. Unit: commands. Range: 0 to max_commands_per_think.
                int emitted = 0;
                // One own unit, ascending ID.
                foreach (AiUnitView caster in _view.OwnUnits)
                {
                    if (emitted >= entry.MaxCommandsPerThink)
                    {
                        return;
                    }
                    if (!Contains(_view.RaiseUnitIds, caster.Definition.Id) || caster.IsUnderConstruction || !AbilityReady(caster.RaiseReadyTick))
                    {
                        continue;
                    }
                    // Weighted enemy supply of the best patch, and its centre. Unit: supply; tiles.
                    Fix64 score = AiAbilities.ChooseRaise(_view, caster, covered, _memory.OwnRaises, entry, homes, out FixVec2 target);
                    if (score < entry.MinEnemySupply || !Emit(AiIntent.RaiseGround(caster.Id, target)))
                    {
                        continue;
                    }
                    emitted++;
                    // Centre tile of the patch. Unit: tiles. Range: on the map.
                    int tileX = target.X.FloorToInt();
                    int tileY = target.Y.FloorToInt();
                    // One visible enemy, ascending ID; those inside the new patch are marked covered.
                    foreach (AiUnitView foe in _view.VisibleEnemies)
                    {
                        if (AiAbilities.IsRaiseCounted(_view, foe) && System.Math.Max(System.Math.Abs(foe.TileX - tileX), System.Math.Abs(foe.TileY - tileY)) <= _view.RaiseRadiusTiles)
                        {
                            covered.Add(foe.Id);
                        }
                    }
                    _memory.OwnRaises[_view.IndexOf(tileX, tileY)] = _view.Tick + _memory.CommandDelayTicks + _view.RaiseDurationTicks;
                }
            }

            /// <summary>The three layers in the order rule RC tests them (ties go to the earlier). Range: Air, Ground, Water.</summary>
            private static readonly MovementLayer[] RecastLayers = { MovementLayer.Air, MovementLayer.Ground, MovementLayer.Water };

            /// <summary>Share of the enemy model's army supply on <paramref name="layer"/> (ai_earth_abilities.md 4.1, e_L). Unit: fraction. Range: 0 to 1; 0 when the model is empty.</summary>
            /// <param name="layer">The layer. Range: Air, Ground or Water.</param>
            private Fix64 EnemyLayerShare(MovementLayer layer)
            {
                // Supply of the model on the layer, and in total. Unit: supply. Range: 0 upward.
                Fix64 onLayer = Fix64.Zero;
                Fix64 total = Fix64.Zero;
                // One model type: unit ID to expected count.
                foreach (KeyValuePair<string, Fix64> pair in _model)
                {
                    // definition (out variable of the next line): the unit type of this entry. Range: a unit definition when found, otherwise null.
                    if (!_view.Content.Units.TryGetValue(pair.Key, out UnitDefinition? definition))
                    {
                        continue;
                    }
                    // Supply this type adds. Unit: supply. Range: 0 upward.
                    Fix64 supply = pair.Value * Fix64.FromInt(_view.SupplyOf(definition));
                    total += supply;
                    if (definition.Layer == layer)
                    {
                        onLayer += supply;
                    }
                }
                return total > Fix64.Zero ? onLayer / total : Fix64.Zero;
            }

            /// <summary>Share of the mix weight in force this think on units whose weapon can target <paramref name="layer"/> (m_L). Unit: fraction. Range: 0 to 1.</summary>
            /// <param name="layer">The layer. Range: Air, Ground or Water.</param>
            private Fix64 MixLayerShare(MovementLayer layer)
            {
                // Mix weight on units that hit the layer, and in total. Unit: weight. Range: 0 upward.
                int hitting = 0;
                int total = 0;
                // One mix entry: unit ID to weight.
                foreach (KeyValuePair<string, int> pair in _composition)
                {
                    // definition (out variable of the next line): the unit type of this entry. Range: a unit definition when found, otherwise null.
                    if (!_view.Content.Units.TryGetValue(pair.Key, out UnitDefinition? definition))
                    {
                        continue;
                    }
                    total += pair.Value;
                    if (definition.Weapon != null && definition.Weapon.CanTarget(layer))
                    {
                        hitting += pair.Value;
                    }
                }
                return total > 0 ? Fix64.FromInt(hitting) / Fix64.FromInt(total) : Fix64.Zero;
            }

            /// <summary>Share, by count, of the own complete army units whose weapon can target <paramref name="layer"/> (a_L). Unit: fraction. Range: 0 to 1; 0 for an empty army.</summary>
            /// <param name="layer">The layer. Range: Air, Ground or Water.</param>
            /// <param name="armyAll">The own army units, ascending ID.</param>
            private static Fix64 ArmyLayerShare(MovementLayer layer, List<AiUnitView> armyAll)
            {
                // Complete army units, and those that hit the layer. Unit: units. Range: 0 upward.
                int complete = 0;
                int hitting = 0;
                // One own army unit.
                foreach (AiUnitView unit in armyAll)
                {
                    if (unit.IsUnderConstruction)
                    {
                        continue;
                    }
                    complete++;
                    if (unit.Definition.Weapon != null && unit.Definition.Weapon.CanTarget(layer))
                    {
                        hitting++;
                    }
                }
                return complete > 0 ? Fix64.FromInt(hitting) / Fix64.FromInt(complete) : Fix64.Zero;
            }

            /// <summary>True when a visible enemy army unit stands within the squared radius of <paramref name="point"/>.</summary>
            /// <param name="point">Centre of the test. Unit: tiles.</param>
            /// <param name="radiusSquared">Squared radius. Unit: squared tiles. Range: 4 to 1600.</param>
            private bool EnemyArmyNear(FixVec2 point, Fix64 radiusSquared)
            {
                // One visible enemy, ascending ID.
                foreach (AiUnitView foe in _view.VisibleEnemies)
                {
                    if (foe.IsArmy && (foe.Position - point).LengthSquared() <= radiusSquared)
                    {
                        return true;
                    }
                }
                return false;
            }

            /// <summary>True when a unit of the faction is a mobile combatant: not a structure, HQ or worker, with speed above 0 (the Sim's recast test).</summary>
            /// <param name="definition">Any unit definition.</param>
            private static bool IsMobileCombatant(UnitDefinition definition)
            {
                return definition.Economy.FootprintTiles <= 0 && definition.Hq == null && !definition.Economy.CanGather && definition.SpeedTilesPerSecond > Fix64.Zero;
            }

            /// <summary>
            /// Rule RC (ai_earth_abilities.md 4): updates the layer-gap hysteresis, builds the station when it is wanted, then walks units to the station and recasts them. Draws no random number.
            /// </summary>
            /// <param name="abilities">The plan's abilities (casters are never source or target).</param>
            /// <param name="entry">The plan's <c>abilities.recast</c> keys.</param>
            /// <param name="armyAll">The own army units this think, ascending ID.</param>
            private void RecastRule(AiAbilityPlan abilities, AiRecastUse entry, List<AiUnitView> armyAll)
            {
                // Hysteresis (4.1).
                if (!_memory.RecastActive)
                {
                    // Layer with the largest gap that qualifies, and that gap. Unit: layer; fraction.
                    MovementLayer? best = null;
                    Fix64 bestGap = Fix64.Zero;
                    // One layer in the order Air, Ground, Water.
                    foreach (MovementLayer layer in RecastLayers)
                    {
                        // Gap between the mix share and the army share on the layer. Unit: fraction. Range: -1 to 1.
                        Fix64 gap = MixLayerShare(layer) - ArmyLayerShare(layer, armyAll);
                        if (EnemyLayerShare(layer) >= entry.MinEnemyLayerShare && gap >= entry.StartGap && (best == null || gap > bestGap))
                        {
                            best = layer;
                            bestGap = gap;
                        }
                    }
                    if (best != null)
                    {
                        _memory.RecastActive = true;
                        _memory.RecastLayer = best.Value;
                    }
                }
                else if (EnemyLayerShare(_memory.RecastLayer) < entry.MinEnemyLayerShare || MixLayerShare(_memory.RecastLayer) - ArmyLayerShare(_memory.RecastLayer, armyAll) < entry.StopGap)
                {
                    _memory.RecastActive = false;
                }
                // Squared safe radius. Unit: squared tiles. Range: 4 to 1600.
                Fix64 safeSquared = entry.SafeRadiusTiles * entry.SafeRadiusTiles;
                // Own army supply. Unit: supply. Range: 0 upward.
                int armySupply = 0;
                // One own army unit, ascending ID.
                foreach (AiUnitView unit in armyAll)
                {
                    armySupply += _view.SupplyOf(unit.Definition);
                }
                StationStep(entry, armySupply, safeSquared);
                RecastWalksAndStarts(abilities, entry, armyAll, armySupply, safeSquared);
            }

            /// <summary>Station step (4.2): builds one recasting station when the rule is active, none stands or is planned up to station_max, the army is large enough, the stance is not Defend, the HQ is safe and the cost can be paid now.</summary>
            /// <param name="entry">The recast keys.</param>
            /// <param name="armySupply">Own army supply. Unit: supply. Range: 0 upward.</param>
            /// <param name="safeSquared">Squared safe radius. Unit: squared tiles. Range: 4 to 1600.</param>
            private void StationStep(AiRecastUse entry, int armySupply, Fix64 safeSquared)
            {
                if (!_memory.RecastActive || armySupply < entry.MinArmySupply || _memory.Stance == AiStance.Defend || EnemyArmyNear(_hq.Position, safeSquared))
                {
                    return;
                }
                // Stations complete, under construction or ordered (rule 3's count over the planned units). Unit: structures. Range: 0 upward.
                int stations = 0;
                // One planned unit.
                foreach (AiUnitView unit in _planned)
                {
                    if (Contains(_view.RecastStationIds, unit.Definition.Id))
                    {
                        stations++;
                    }
                }
                if (stations >= entry.StationMax)
                {
                    return;
                }
                // One station ID of the Sim's list, ordinal.
                foreach (string id in _view.RecastStationIds)
                {
                    // definition (out variable of the next line): the structure type of this station ID. Range: a unit definition when found, otherwise null.
                    if (!_view.Content.Units.TryGetValue(id, out UnitDefinition? definition) || !string.Equals(definition.FactionId, _plan.FactionId, StringComparison.Ordinal) || !RequirementsMet(definition))
                    {
                        continue;
                    }
                    // Only a station payable now is tried: TryBuild would otherwise reserve its cost or record a want, and the station must never delay the earlier rules' purchases.
                    bool payable = _bq
                        ? !BqBlocked(AiBudget.Production) && BqCanPay(AiBudget.Production, definition)
                        : CanPay(definition);
                    if (payable)
                    {
                        TryBuild(definition, null, false, AiBudget.Production);
                    }
                    return;
                }
            }

            /// <summary>
            /// The pre-checks against every recast_unit rejection that do not depend on position (4.4): both units belong to the plan's faction and are mobile combatants, the station is an own complete station, the target differs and
            /// has its requirements met, the station queue has room, the price can be paid from the ledger and the supply cap holds. Position is checked by the caller.
            /// </summary>
            /// <param name="source">The unit to recast, an own live unit.</param>
            /// <param name="station">The station, an own live unit.</param>
            /// <param name="into">The target definition.</param>
            /// <param name="emittedAt">Recasts emitted at each station this think. Unit: recasts. Range: 0 upward.</param>
            /// <param name="payCommon">Receives the common price. Unit: resource units. Range: 0 upward.</param>
            /// <param name="payRare">Receives the rare price. Unit: resource units. Range: 0 upward.</param>
            private bool RecastAllowed(AiUnitView source, AiUnitView station, UnitDefinition into, SortedDictionary<EntityId, int> emittedAt, out int payCommon, out int payRare)
            {
                payCommon = AiAbilities.RecastPrice(into.CostCommon, source.Definition.CostCommon, _view.RecastCostFraction, _view.RecastPaysCostDifference);
                payRare = AiAbilities.RecastPrice(into.CostRare, source.Definition.CostRare, _view.RecastCostFraction, _view.RecastPaysCostDifference);
                if (!source.IsArmy || !IsMobileCombatant(source.Definition) || !IsMobileCombatant(into)
                    || !string.Equals(source.Definition.FactionId, _plan.FactionId, StringComparison.Ordinal) || !string.Equals(into.FactionId, _plan.FactionId, StringComparison.Ordinal)
                    || string.Equals(source.Definition.Id, into.Id, StringComparison.Ordinal))
                {
                    return false;
                }
                if (station.IsUnderConstruction || !Contains(_view.RecastStationIds, station.Definition.Id) || !RequirementsMet(into))
                {
                    return false;
                }
                // Recasts already emitted at this station this think. Unit: recasts. Range: 0 upward.
                emittedAt.TryGetValue(station.Id, out int already);
                if (station.Queue.Count + already >= _view.MaxQueueLength)
                {
                    return false;
                }
                // True when the ledger can pay the price (free money only, with budget queues).
                bool payable = _bq ? FreeCommon() >= payCommon && FreeRare() >= payRare : _common - _reserveCommon >= payCommon && _rare - _reserveRare >= payRare;
                return payable && _supplyUsed - _view.SupplyOf(source.Definition) + _view.SupplyOf(into) <= _view.SupplyCap;
            }

            /// <summary>The centre of the first of the station tile's eight neighbours that is on the map, not blocked and nearest the unit, or null when none qualifies (4.3 step 1).</summary>
            /// <param name="unit">The walking unit.</param>
            /// <param name="station">The station.</param>
            private FixVec2? StandPoint(AiUnitView unit, AiUnitView station)
            {
                // Best neighbour centre so far and its squared distance. Unit: tiles; squared tiles.
                FixVec2? best = null;
                Fix64 bestSquared = Fix64.Zero;
                // Neighbour index in TerrainGrid order.
                for (int d = 0; d < TerrainGrid.NeighbourDx.Length; d++)
                {
                    // Neighbour tile. Unit: tiles.
                    int x = station.TileX + TerrainGrid.NeighbourDx[d];
                    int y = station.TileY + TerrainGrid.NeighbourDy[d];
                    if (!_view.Contains(x, y) || _view.IsBlocked(x, y))
                    {
                        continue;
                    }
                    // Centre of the neighbour and its squared distance from the unit. Unit: tiles; squared tiles.
                    FixVec2 centre = _view.CentreOf(x, y);
                    Fix64 distance = (centre - unit.Position).LengthSquared();
                    if (best == null || distance < bestSquared)
                    {
                        best = centre;
                        bestSquared = distance;
                    }
                }
                return best;
            }

            /// <summary>Walks to the stations, then at most one new walk (4.3).</summary>
            /// <param name="abilities">The plan's abilities.</param>
            /// <param name="entry">The recast keys.</param>
            /// <param name="armyAll">The own army units this think, ascending ID.</param>
            /// <param name="armySupply">Own army supply. Unit: supply. Range: 0 upward.</param>
            /// <param name="safeSquared">Squared safe radius. Unit: squared tiles. Range: 4 to 1600.</param>
            private void RecastWalksAndStarts(AiAbilityPlan abilities, AiRecastUse entry, List<AiUnitView> armyAll, int armySupply, Fix64 safeSquared)
            {
                // Own units by ID, and the complete stations (ascending ID).
                SortedDictionary<EntityId, AiUnitView> own = new SortedDictionary<EntityId, AiUnitView>();
                List<AiUnitView> stations = new List<AiUnitView>();
                // One own unit, ascending ID.
                foreach (AiUnitView unit in _view.OwnUnits)
                {
                    own[unit.Id] = unit;
                    if (!unit.IsUnderConstruction && Contains(_view.RecastStationIds, unit.Definition.Id))
                    {
                        stations.Add(unit);
                    }
                }
                // Recasts emitted at each station this think. Unit: recasts. Range: 0 upward.
                SortedDictionary<EntityId, int> emittedAt = new SortedDictionary<EntityId, int>();
                // Intents of rule RC emitted this think. Unit: commands. Range: 0 to max_commands_per_think.
                int used = 0;
                // Walk time limit. Unit: ticks. Range: 100 to 6000.
                int timeoutTicks = _view.SecondsToTicks(entry.WalkTimeoutSeconds);
                // Recast reach before the unit and station radii are added: the range minus the margin, a plain distance (not squared). Unit: tiles. Range: 0 to 16.
                Fix64 reachBase = _view.RecastRangeTiles - entry.RangeMarginTiles;
                // Unit IDs of the walks, ascending (a copy: walks are removed while it is walked).
                List<EntityId> walkers = new List<EntityId>(_memory.RecastWalks.Keys);
                // One walking unit's ID, ascending.
                foreach (EntityId id in walkers)
                {
                    AiRecastWalk walk = _memory.RecastWalks[id];
                    // unit, station, into (out variables of the next statement): the walker, its station and the target type of the walk. Range: found views and definition, otherwise null; the walk is dropped when any is missing.
                    if (!own.TryGetValue(id, out AiUnitView? unit) || !own.TryGetValue(walk.Station, out AiUnitView? station) || station.IsUnderConstruction
                        || _memory.Stance == AiStance.Defend || _memory.Stance == AiStance.Retreat || !_memory.RecastActive || _view.Tick - walk.StartTick > timeoutTicks
                        || EnemyArmyNear(unit.Position, safeSquared) || EnemyArmyNear(station.Position, safeSquared)
                        || !_view.Content.Units.TryGetValue(walk.Into, out UnitDefinition? into))
                    {
                        _memory.RecastWalks.Remove(id);
                        continue;
                    }
                    // Largest centre distance of the recast with the radii. Unit: tiles. Range: 0 to 20.
                    Fix64 reach = reachBase + unit.Definition.Radius + station.Definition.Radius;
                    if ((unit.Position - station.Position).LengthSquared() <= reach * reach)
                    {
                        // payCommon, payRare (out variables): the price of this recast. Unit: resource units. Range: 0 upward.
                        if (!RecastAllowed(unit, station, into, emittedAt, out int payCommon, out int payRare))
                        {
                            _memory.RecastWalks.Remove(id);
                            continue;
                        }
                        _controlled.Add(id);
                        if (used < entry.MaxCommandsPerThink && Emit(AiIntent.RecastUnit(id, station.Id, walk.Into)))
                        {
                            used++;
                            BookRecast(unit, station, into, payCommon, payRare, emittedAt);
                            _memory.RecastWalks.Remove(id);
                        }
                        continue;
                    }
                    _controlled.Add(id);
                    FixVec2? stand = StandPoint(unit, station);
                    if (stand == null)
                    {
                        _memory.RecastWalks.Remove(id);
                        _controlled.Remove(id);
                        continue;
                    }
                    if (!(unit.HasMoveTarget && (unit.MoveTarget - stand.Value).LengthSquared() <= SameGoalSquared) && used < entry.MaxCommandsPerThink && Emit(AiIntent.Move(id, stand.Value)))
                    {
                        used++;
                    }
                }
                TryStartWalk(abilities, entry, armyAll, armySupply, safeSquared, stations, emittedAt, ref used);
            }

            /// <summary>Takes the price of an emitted recast out of the think's ledger and counts it at its station.</summary>
            /// <param name="source">The recast unit.</param>
            /// <param name="station">The station.</param>
            /// <param name="into">The target definition.</param>
            /// <param name="payCommon">Common price. Unit: resource units. Range: 0 upward.</param>
            /// <param name="payRare">Rare price. Unit: resource units. Range: 0 upward.</param>
            /// <param name="emittedAt">Recasts emitted per station this think; updated.</param>
            private void BookRecast(AiUnitView source, AiUnitView station, UnitDefinition into, int payCommon, int payRare, SortedDictionary<EntityId, int> emittedAt)
            {
                _common -= payCommon;
                _rare -= payRare;
                _supplyUsed += _view.SupplyOf(into) - _view.SupplyOf(source.Definition);
                emittedAt.TryGetValue(station.Id, out int already);
                emittedAt[station.Id] = already + 1;
            }

            /// <summary>The value of a unit for rule RC: common cost plus counter_rare_cost_weight times rare cost. Unit: resource units (weighted). Range: 0 upward.</summary>
            /// <param name="definition">A unit definition.</param>
            private Fix64 RecastValue(UnitDefinition definition)
            {
                return Fix64.FromInt(definition.CostCommon) + _profile.CounterRareCostWeight * Fix64.FromInt(definition.CostRare);
            }

            /// <summary>New walk (4.3 step 2): at most one, when every condition holds.</summary>
            /// <param name="abilities">The plan's abilities (casters are never source or target).</param>
            /// <param name="entry">The recast keys.</param>
            /// <param name="armyAll">The own army units this think, ascending ID.</param>
            /// <param name="armySupply">Own army supply. Unit: supply. Range: 0 upward.</param>
            /// <param name="safeSquared">Squared safe radius. Unit: squared tiles. Range: 4 to 1600.</param>
            /// <param name="stations">The own complete recasting stations, ascending ID.</param>
            /// <param name="emittedAt">Recasts emitted per station this think; updated when a recast is emitted.</param>
            /// <param name="used">Intents of rule RC emitted this think; incremented when a walk or recast starts. Unit: commands. Range: 0 to max_commands_per_think.</param>
            private void TryStartWalk(AiAbilityPlan abilities, AiRecastUse entry, List<AiUnitView> armyAll, int armySupply, Fix64 safeSquared, List<AiUnitView> stations,
                SortedDictionary<EntityId, int> emittedAt, ref int used)
            {
                if (!_memory.RecastActive || stations.Count == 0 || _memory.Stance != AiStance.Massing || armySupply < entry.MinArmySupply || used >= entry.MaxCommandsPerThink
                    || (_memory.LastRecastOrderTick >= 0 && _view.Tick - _memory.LastRecastOrderTick < _view.SecondsToTicks(entry.OrderIntervalSeconds)))
                {
                    return;
                }
                // Walks plus queued entries at each station (ascending station order), and in total. Unit: units. Range: 0 upward.
                int[] load = new int[stations.Count];
                int inFlight = _memory.RecastWalks.Count;
                for (int s = 0; s < stations.Count; s++)
                {
                    load[s] = stations[s].Queue.Count;
                    inFlight += load[s];
                    // One walk in progress; it counts as load on its station.
                    foreach (AiRecastWalk walk in _memory.RecastWalks.Values)
                    {
                        load[s] += walk.Station == stations[s].Id ? 1 : 0;
                    }
                }
                if (inFlight >= entry.MaxInFlight)
                {
                    return;
                }
                // Target: the heaviest mix unit that hits the layer, is a mobile combatant of the plan's faction, is no caster and has its requirements met; ties to the lower ID.
                UnitDefinition? into = null;
                int intoWeight = 0;
                // One mix entry: unit ID to weight.
                foreach (KeyValuePair<string, int> pair in _composition)
                {
                    // candidate (out variable of the next statement): the definition of this mix unit. Range: a unit definition when found, otherwise null.
                    if (pair.Value <= 0 || abilities.Casters.ContainsKey(pair.Key) || !_view.Content.Units.TryGetValue(pair.Key, out UnitDefinition? candidate)
                        || candidate.Weapon == null || !candidate.Weapon.CanTarget(_memory.RecastLayer) || !IsMobileCombatant(candidate)
                        || !string.Equals(candidate.FactionId, _plan.FactionId, StringComparison.Ordinal) || !RequirementsMet(candidate))
                    {
                        continue;
                    }
                    if (into == null || pair.Value > intoWeight || (pair.Value == intoWeight && string.CompareOrdinal(candidate.Id, into.Id) < 0))
                    {
                        into = candidate;
                        intoWeight = pair.Value;
                    }
                }
                if (into == null)
                {
                    return;
                }
                // The station with the least load; ties to the lower ID (the list is ascending).
                int pick = 0;
                for (int s = 1; s < stations.Count; s++)
                {
                    if (load[s] < load[pick])
                    {
                        pick = s;
                    }
                }
                AiUnitView station = stations[pick];
                if (EnemyArmyNear(station.Position, safeSquared))
                {
                    // A walk to an unsafe station would be dropped next think (4.3 step 1), so none is started (A4-5).
                    return;
                }
                // The value limit: nothing worth more than the target is thrown away. Unit: resource units (weighted).
                Fix64 limit = RecastValue(into);
                // Source: nearest to the station among the eligible, ties to the lower ID.
                AiUnitView? source = null;
                Fix64 sourceSquared = Fix64.Zero;
                // One own army unit, ascending ID.
                foreach (AiUnitView unit in armyAll)
                {
                    if (unit.IsUnderConstruction || _controlled.Contains(unit.Id) || _memory.AttackGroup.Contains(unit.Id) || InPackageDRole(unit.Id) || _memory.RecastWalks.ContainsKey(unit.Id)
                        || unit.Definition.Weapon == null || unit.Definition.Weapon.CanTarget(_memory.RecastLayer) || abilities.Casters.ContainsKey(unit.Definition.Id)
                        || RecastValue(unit.Definition) > limit || EnemyArmyNear(unit.Position, safeSquared))
                    {
                        continue;
                    }
                    // Squared distance to the station. Unit: squared tiles.
                    Fix64 distance = (unit.Position - station.Position).LengthSquared();
                    if (source == null || distance < sourceSquared)
                    {
                        source = unit;
                        sourceSquared = distance;
                    }
                }
                // payCommon, payRare (out variables): the price of this recast. Unit: resource units. Range: 0 upward.
                if (source == null || !RecastAllowed(source, station, into, emittedAt, out int payCommon, out int payRare))
                {
                    return;
                }
                // Largest centre distance of the recast with the radii. Unit: tiles. Range: 0 to 20.
                Fix64 reach = _view.RecastRangeTiles - entry.RangeMarginTiles + source.Definition.Radius + station.Definition.Radius;
                if (sourceSquared <= reach * reach)
                {
                    if (!Emit(AiIntent.RecastUnit(source.Id, station.Id, into.Id)))
                    {
                        return;
                    }
                    BookRecast(source, station, into, payCommon, payRare, emittedAt);
                }
                else
                {
                    FixVec2? stand = StandPoint(source, station);
                    if (stand == null || !Emit(AiIntent.Move(source.Id, stand.Value)))
                    {
                        return;
                    }
                    _memory.RecastWalks[source.Id] = new AiRecastWalk(station.Id, into.Id, _view.Tick);
                }
                used++;
                _memory.LastRecastOrderTick = _view.Tick;
                _controlled.Add(source.Id);
            }
        }
    }
}
