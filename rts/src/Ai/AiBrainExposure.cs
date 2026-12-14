// rts/src/Ai/AiBrainExposure.cs
// Rule RX (skirmish_cpu PLAN step 2, second experiment, only with use_raid_exposure): exposure-scoped evacuation of own workers. Part of Rts.Ai (a partial of AiBrain's Turn).
// A threat is a visible enemy army unit with a weapon (team vision only, no memory); its reach is its weapon range plus raid_exposure_margin_tiles. exposed(p) counts the threats whose reach covers point p; pathExposed(a, b) counts
// the threats whose reach covers some point of the segment a to b. A field is closed exactly while exposed(field centre) is above 0 in this think. Exposed workers go to the destination with the lowest key
// (exposed(destination), pathExposed(position, destination), squared distance, kind, index or ID); "stay" is a candidate, so a worker never moves unless the move lowers its exposure.
// Reads only the view, the profile and the AI's own damage reports. No random draw. Integers and Fix64 only; threats, fields, structures and workers walked in ascending ID or index order.
using System.Collections.Generic;
using Rts.Sim.Core;
using Rts.Sim.Units;

namespace Rts.Ai
{
    public static partial class AiBrain
    {
        private sealed partial class Turn
        {
            /// <summary>The threats of this think (position in tiles, squared reach in squared tiles), ascending enemy ID; null until first needed, then fixed for the think.</summary>
            private List<(FixVec2 Position, Fix64 ReachSquared)>? _rxThreats;

            /// <summary>exposed(field centre) per field, by field index; null until first needed, then fixed for the think. Unit: threats. Range: 0 to the number of visible enemies.</summary>
            private int[]? _fieldExposure;

            /// <summary>The visible enemy army units with a weapon, as position and squared reach (weapon range plus raid_exposure_margin_tiles), ascending ID, computed once per think.</summary>
            private List<(FixVec2 Position, Fix64 ReachSquared)> RxThreats()
            {
                if (_rxThreats != null)
                {
                    return _rxThreats;
                }
                // The threats found. Unit: tiles and squared tiles.
                List<(FixVec2 Position, Fix64 ReachSquared)> threats = new List<(FixVec2 Position, Fix64 ReachSquared)>();
                foreach (AiUnitView enemy in _view.VisibleEnemies)
                {
                    if (enemy.IsArmy && enemy.Definition.Weapon != null)
                    {
                        // Reach of the enemy's weapon plus the margin. Unit: tiles. Range: 0 to about 60.
                        Fix64 reach = enemy.Definition.Weapon.RangeTiles + _profile.RaidExposureMarginTiles;
                        threats.Add((enemy.Position, reach * reach));
                    }
                }
                _rxThreats = threats;
                return threats;
            }

            /// <summary>exposed(point): the number of threats whose distance to <paramref name="point"/> is at most their reach. Unit: threats. Range: 0 upward.</summary>
            /// <param name="point">A point on the map. Unit: tiles.</param>
            private int Exposed(FixVec2 point)
            {
                // Threats whose reach covers the point. Unit: threats.
                int count = 0;
                foreach ((FixVec2 position, Fix64 reachSquared) in RxThreats())
                {
                    if ((position - point).LengthSquared() <= reachSquared)
                    {
                        count++;
                    }
                }
                return count;
            }

            /// <summary>
            /// pathExposed(a, b): the number of threats whose distance to the straight segment a to b is at most their reach. The nearest point of the segment is found as a + (b - a) x t with t = dot / length squared clamped to 0 to 1
            /// (a division, never a square root, and no product of squared lengths, which could overflow Fix64). A zero-length segment gives exposed(a). Unit: threats. Range: 0 upward.
            /// </summary>
            /// <param name="a">Segment start. Unit: tiles.</param>
            /// <param name="b">Segment end. Unit: tiles.</param>
            private int PathExposed(FixVec2 a, FixVec2 b)
            {
                // Segment vector. Unit: tiles.
                FixVec2 d = b - a;
                // Squared segment length. Unit: squared tiles. Range: 0 upward.
                Fix64 lengthSquared = d.LengthSquared();
                if (lengthSquared == Fix64.Zero)
                {
                    return Exposed(a);
                }
                // Threats whose reach covers some point of the segment. Unit: threats.
                int count = 0;
                foreach ((FixVec2 position, Fix64 reachSquared) in RxThreats())
                {
                    // Vector from the segment start to the threat. Unit: tiles.
                    FixVec2 w = position - a;
                    // Dot product of w and d. Unit: squared tiles. Range: any.
                    Fix64 dot = w.X * d.X + w.Y * d.Y;
                    // Fraction along the segment of the nearest point. Unit: fraction. Range: 0 to 1.
                    Fix64 t = dot <= Fix64.Zero ? Fix64.Zero : (dot >= lengthSquared ? Fix64.One : dot / lengthSquared);
                    // Nearest point of the segment to the threat. Unit: tiles.
                    FixVec2 nearest = a + d * t;
                    if ((position - nearest).LengthSquared() <= reachSquared)
                    {
                        count++;
                    }
                }
                return count;
            }

            /// <summary>Rule RX rule 1: true when exposed(field centre) is above 0 in this think (computed once per think and kept by field index). Unit: boolean.</summary>
            /// <param name="field">Any field.</param>
            private bool IsExposedField(AiFieldView field)
            {
                if (_fieldExposure == null)
                {
                    // Exposure of every field, by index. Unit: threats.
                    int[] exposure = new int[_view.Fields.Count];
                    foreach (AiFieldView candidate in _view.Fields)
                    {
                        exposure[candidate.Index] = Exposed(candidate.Centre);
                    }
                    _fieldExposure = exposure;
                }
                return _fieldExposure[field.Index] > 0;
            }

            /// <summary>
            /// Rule RX rule 4: true when the switch is on and a worker at <paramref name="from"/> may not be sent to <paramref name="field"/> now, because the straight way crosses a threat's reach. Unit: boolean.
            /// </summary>
            /// <param name="from">The worker's position. Unit: tiles.</param>
            /// <param name="field">The field it would be sent to.</param>
            private bool PathBlocked(FixVec2 from, AiFieldView field)
            {
                return _profile.UseRaidExposure && PathExposed(from, field.Centre) > 0;
            }

            /// <summary>
            /// Rule RX rules 2 and 3: orders own workers (no build order, gathering) that stand inside a threat's reach or on a closed field, at most raid_exposure_max_commands_per_think orders. Workers with a damage report newer than the last pass
            /// go first (ascending ID), then the others (ascending ID). "Continue" (the current gather order, no new order) has the key (exposed(centre of the current field), pathExposed(position, that centre)). The other candidates are each open served
            /// field below its cap except the worker's own (kind 1), each completed armed own structure or Rooted HQ (kind 2, a standable point at it) and home (kind 3); the best of them has the lowest key (exposed(destination), pathExposed(position, destination),
            /// squared distance, kind, index or ID) and replaces "continue" only when strictly better on the first two parts. Updates <paramref name="assigned"/> as EvacuateClosedFields does.
            /// </summary>
            /// <param name="assigned">Workers on each field by field index; updated for the orders given.</param>
            private void EvacuateExposed(int[] assigned)
            {
                // Tick of the previous pass; reports newer than this are hits since the last think. Unit: ticks. Range: -1, or 0 upward.
                int lastScan = _memory.ExposureScanTick;
                _memory.ExposureScanTick = _view.Tick;
                if (RxThreats().Count == 0)
                {
                    return;
                }
                // Exposed workers with a damage report newer than the last pass, ascending ID; the others are appended after them below. Unit: workers.
                List<AiUnitView> hit = new List<AiUnitView>();
                // Exposed workers without a new damage report, ascending ID. Unit: workers.
                List<AiUnitView> others = new List<AiUnitView>();
                foreach (AiUnitView worker in _view.OwnUnits)
                {
                    if (!worker.IsWorker || worker.HasBuildOrder || worker.GatherFieldIndex < 0 || worker.GatherFieldIndex >= assigned.Length)
                    {
                        continue;
                    }
                    if (Exposed(worker.Position) == 0 && !IsExposedField(_view.Fields[worker.GatherFieldIndex]))
                    {
                        continue;
                    }
                    if (_memory.RecentDamage.TryGetValue(worker.Id, out DamageReport? report) && report.Tick > lastScan)
                    {
                        hit.Add(worker);
                    }
                    else
                    {
                        others.Add(worker);
                    }
                }
                hit.AddRange(others);
                // Fixed destinations other than fields: standable point and kind (2 structure, 3 home) of each completed armed own structure (ascending ID), then home. Unit: tiles and kind number.
                List<(FixVec2 Point, int Kind)> places = new List<(FixVec2 Point, int Kind)>();
                foreach (AiUnitView unit in _view.OwnUnits)
                {
                    if ((unit.IsStructure || unit.IsHq) && !unit.IsUnderConstruction && unit.Definition.Weapon != null && (!unit.IsHq || unit.HqState == HqState.Rooted))
                    {
                        places.Add((Standable(unit.Position), 2));
                    }
                }
                places.Add((Standable(Home()), 3));
                // Orders still allowed this think. Unit: commands. Range: 0 to raid_exposure_max_commands_per_think.
                int budget = _profile.RaidExposureMaxCommandsPerThink;
                foreach (AiUnitView worker in hit)
                {
                    if (budget <= 0)
                    {
                        return;
                    }
                    // Centre of the worker's current gather field: where "continue" leads. Unit: tiles.
                    FixVec2 current = _view.Fields[worker.GatherFieldIndex].Centre;
                    // Destination of the best other candidate so far (none yet: kind 0). Unit: tiles.
                    FixVec2 bestPoint = worker.Position;
                    // Kind of the best other candidate: 0 none yet, 1 field, 2 structure, 3 home. Range: 0 to 3.
                    int bestKind = 0;
                    // Field index of the best other candidate when its kind is 1, else -1. Range: -1, or 0 to the field count minus 1.
                    int bestField = -1;
                    // exposed(destination) of the best other candidate (above any real count until one is found). Unit: threats.
                    int bestExposed = int.MaxValue;
                    // pathExposed(position, destination) of the best other candidate. Unit: threats.
                    int bestPath = int.MaxValue;
                    // Squared distance to the best other candidate's destination. Unit: squared tiles.
                    Fix64 bestSquared = Fix64.Zero;
                    foreach (AiFieldView field in _served)
                    {
                        // The worker's own field is "continue", not a separate candidate (so the worker is never counted against its own cap).
                        if (field.Index == worker.GatherFieldIndex || IsExposedField(field) || assigned[field.Index] >= CapOf(field))
                        {
                            continue;
                        }
                        Consider(worker, field.Centre, 1, field.Index, ref bestPoint, ref bestKind, ref bestField, ref bestExposed, ref bestPath, ref bestSquared);
                    }
                    foreach ((FixVec2 point, int kind) in places)
                    {
                        Consider(worker, point, kind, -1, ref bestPoint, ref bestKind, ref bestField, ref bestExposed, ref bestPath, ref bestSquared);
                    }
                    // Key of "continue": exposure of the current field's centre, then exposure of the way there. Unit: threats.
                    int continueExposed = Exposed(current);
                    int continuePath = PathExposed(worker.Position, current);
                    // Another candidate replaces "continue" only when strictly better on (exposed, path); distance, kind and index never decide this.
                    if (bestKind != 0 && !(bestExposed < continueExposed || (bestExposed == continueExposed && bestPath < continuePath)))
                    {
                        bestKind = 0;
                    }
                    if (bestKind == 0)
                    {
                        continue;
                    }
                    if (bestKind == 1)
                    {
                        if (Emit(AiIntent.Gather(worker.Id, bestField)))
                        {
                            assigned[worker.GatherFieldIndex]--;
                            assigned[bestField]++;
                            budget--;
                        }
                    }
                    else if (Emit(AiIntent.Move(worker.Id, bestPoint)))
                    {
                        assigned[worker.GatherFieldIndex]--;
                        budget--;
                    }
                }
            }

            /// <summary>
            /// Rule RX rule 3: replaces the best candidate when the candidate at <paramref name="point"/> has a lower key. Candidates arrive in ascending kind, then ascending index or ID, so a full tie keeps the earlier one.
            /// </summary>
            /// <param name="worker">The worker being ordered.</param>
            /// <param name="point">The candidate destination. Unit: tiles.</param>
            /// <param name="kind">Candidate kind: 1 field, 2 structure, 3 home.</param>
            /// <param name="field">Field index for kind 1, else -1.</param>
            /// <param name="bestPoint">Best destination so far; updated. Unit: tiles.</param>
            /// <param name="bestKind">Best kind so far (0 none yet); updated.</param>
            /// <param name="bestField">Best field index so far, or -1; updated.</param>
            /// <param name="bestExposed">exposed(best destination); updated. Unit: threats.</param>
            /// <param name="bestPath">pathExposed(position, best destination); updated. Unit: threats.</param>
            /// <param name="bestSquared">Squared distance to the best destination; updated. Unit: squared tiles.</param>
            private void Consider(AiUnitView worker, FixVec2 point, int kind, int field, ref FixVec2 bestPoint, ref int bestKind, ref int bestField, ref int bestExposed, ref int bestPath, ref Fix64 bestSquared)
            {
                // Key parts of this candidate: exposure at the destination, exposure along the way, squared distance. Unit: threats, threats, squared tiles.
                int exposed = Exposed(point);
                if (exposed > bestExposed)
                {
                    return;
                }
                int path = PathExposed(worker.Position, point);
                if (exposed == bestExposed && path > bestPath)
                {
                    return;
                }
                Fix64 squared = (point - worker.Position).LengthSquared();
                if (exposed == bestExposed && path == bestPath && squared >= bestSquared)
                {
                    return;
                }
                bestPoint = point;
                bestKind = kind;
                bestField = field;
                bestExposed = exposed;
                bestPath = path;
                bestSquared = squared;
            }
        }
    }
}
