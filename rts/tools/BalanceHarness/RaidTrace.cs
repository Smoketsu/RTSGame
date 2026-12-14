// rts/tools/BalanceHarness/RaidTrace.cs
// Worker-raid trace of the response mode (plan: rts/docs/reports/skirmish_cpu/PLAN.md step 2, observation only). For a "raid" scenario it records, per wave, when the AI under test (slot 0)
// first could see raiders near a drop-off, the first hit and every death of a worker (with the worker's order and its last seconds of positions), every order that sends workers elsewhere
// (with whether the straight line crosses the raiders' weapon reach), when a defender first reached a raider, when gathering recovered, idle worker time and income around the wave. Part B of raid_exposure_2 adds one "defence_refusal" line per own drop-off per think: the reason code rule SD recorded in AiMemory.DefenceRefusals (read only). The depot_defence experiment adds one "army" line per 10 game seconds (own complete army supply), read only.
// It only reads: events and state after each step, and the commands the AI submits (through <see cref="TracingController"/>, which forwards them unchanged). It never submits, steps or
// writes to the simulation, so a traced run ends in the same state hash as an untraced one. Harness-only: positions and distances are doubles (tiles) because nothing feeds back into a
// simulation. Visibility uses the AI's team vision (Simulation.Vision), never omniscient state, except for "raiders at the site" in the defender arrival, which is a fact about the
// world and not something the AI is told. Part of Rts.Tools.BalanceHarness; output is JSON Lines written by <see cref="ToText"/>.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Rts.Ai;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Economy;
using Rts.Sim.Events;
using Rts.Sim.Teams;
using Rts.Sim.Units;

namespace Rts.Tools.BalanceHarness
{
    /// <summary>Wraps a controller so every command it submits is also shown to a <see cref="RaidTrace"/>; the command itself goes on unchanged.</summary>
    public sealed class TracingController : IPlayerController
    {
        /// <summary>The controller that does the thinking.</summary>
        private readonly IPlayerController _inner;

        /// <summary>The trace that is told about each command.</summary>
        private readonly RaidTrace _trace;

        /// <summary>Wraps <paramref name="inner"/>.</summary>
        /// <param name="inner">The controller to wrap. Range: not null.</param>
        /// <param name="trace">The trace to tell. Range: not null.</param>
        public TracingController(IPlayerController inner, RaidTrace trace)
        {
            _inner = inner;
            _trace = trace;
        }

        /// <summary>The player slot the wrapped controller plays.</summary>
        public PlayerId Player => _inner.Player;

        /// <summary>Forwards to the wrapped controller.</summary>
        /// <param name="sim">The started simulation.</param>
        public void OnMatchStart(Simulation sim)
        {
            _inner.OnMatchStart(sim);
        }

        /// <summary>Lets the wrapped controller think, with a sink that tells the trace about each command and then forwards it.</summary>
        /// <param name="sim">The simulation between steps.</param>
        /// <param name="sink">The host's sink, which still receives every command.</param>
        public void Think(Simulation sim, ICommandSink sink)
        {
            _inner.Think(sim, new TracingSink(sink, _trace));
            if (_inner is SkirmishAiController controller)
            {
                // Read-only: the reasons rule SD gave at each drop-off in the think that just ran.
                _trace.OnThink(sim, controller.Memory);
            }
        }

        /// <summary>A sink that forwards to another sink and shows each command to the trace.</summary>
        private sealed class TracingSink : ICommandSink
        {
            /// <summary>The host's sink that submits to the simulation.</summary>
            private readonly ICommandSink _forward;

            /// <summary>The trace to tell about each command.</summary>
            private readonly RaidTrace _trace;

            /// <summary>Creates the sink.</summary>
            /// <param name="forward">Sink that actually submits. Range: not null.</param>
            /// <param name="trace">Trace to tell. Range: not null.</param>
            public TracingSink(ICommandSink forward, RaidTrace trace)
            {
                _forward = forward;
                _trace = trace;
            }

            /// <summary>Tick the controller must schedule for, as reported by the host's sink. Unit: ticks.</summary>
            public int ScheduleTick => _forward.ScheduleTick;

            /// <summary>Shows the command to the trace, then submits it through the host's sink.</summary>
            /// <param name="command">The command; not null.</param>
            public void Submit(Command command)
            {
                _trace.OnCommand(command, _forward.ScheduleTick);
                _forward.Submit(command);
            }
        }
    }

    /// <summary>Records the worker-raid trace of one response scenario run.</summary>
    public sealed class RaidTrace
    {
        /// <summary>Slot of the AI under test. Range: 0.</summary>
        private const int UnderTestSlot = 0;

        /// <summary>What is known of one own worker after the latest step.</summary>
        private sealed class WorkerSnap
        {
            /// <summary>Position. Unit: tiles. Range: on the map.</summary>
            public TilePoint At;

            /// <summary>Radius of the worker. Unit: tiles. Range: above 0.</summary>
            public double Radius;

            /// <summary>Gather state name ("Idle", "ToField", ...).</summary>
            public string Gather = string.Empty;

            /// <summary>Field index the worker is assigned to, or -1. Range: -1 upward.</summary>
            public int Field;

            /// <summary>True when the worker has a move target.</summary>
            public bool HasMove;

            /// <summary>Move target. Unit: tiles. Range: meaningful only when <see cref="HasMove"/>.</summary>
            public TilePoint Move;

            /// <summary>Build order state name ("None", "ToSite", "Placing").</summary>
            public string Build = string.Empty;

            /// <summary>True when the worker is not in the Idle gather state.</summary>
            public bool Gathering;

            /// <summary>True when the worker is idle with no build order (counted as idle worker time).</summary>
            public bool IdleFree;
        }

        /// <summary>One enemy army unit that could shoot, as seen after the latest step.</summary>
        private struct Raider
        {
            /// <summary>Entity ID.</summary>
            public EntityId Id;

            /// <summary>Position. Unit: tiles.</summary>
            public TilePoint At;

            /// <summary>Radius. Unit: tiles. Range: above 0.</summary>
            public double Radius;

            /// <summary>Weapon reach edge to edge; 0 for an unarmed unit. Unit: tiles. Range: 0 upward.</summary>
            public double Range;

            /// <summary>Definition ID.</summary>
            public string Definition;
        }

        /// <summary>One position sample of a worker.</summary>
        private struct PosSample
        {
            /// <summary>Tick of the sample. Unit: ticks.</summary>
            public int Tick;

            /// <summary>Position. Unit: tiles.</summary>
            public TilePoint At;

            /// <summary>Centre distance to the nearest visible raider, or -1 when none is visible. Unit: tiles. Range: -1 or 0 upward.</summary>
            public double Distance;

            /// <summary>Gap between the worker and that raider's weapon reach (edge distance minus weapon range), negative inside reach; 0 when none is visible. Unit: tiles.</summary>
            public double Margin;
        }

        /// <summary>One group of orders given in the same think to the same destination.</summary>
        private sealed class EvacGroup
        {
            /// <summary>Tick of the think (the tick before the step that applies it). Unit: ticks.</summary>
            public int Tick;

            /// <summary>Tick the commands are applied. Unit: ticks.</summary>
            public int ApplyTick;

            /// <summary>"gather_field" or "move".</summary>
            public string Kind = string.Empty;

            /// <summary>Destination. Unit: tiles.</summary>
            public TilePoint Dest;

            /// <summary>Visible raiders at the think. Unit: units.</summary>
            public int Raiders;

            /// <summary>Workers ordered, in order of the commands.</summary>
            public List<int> Ids = new List<int>();

            /// <summary>Workers whose straight line to the destination passes within a visible raider's weapon reach.</summary>
            public List<int> Crossing = new List<int>();

            /// <summary>Workers already inside a visible raider's weapon reach when ordered.</summary>
            public List<int> InReach = new List<int>();
        }

        /// <summary>The latest evacuation order of one worker.</summary>
        private struct LastEvac
        {
            /// <summary>Tick of the think. Unit: ticks.</summary>
            public int Tick;

            /// <summary>True when the line crossed raider reach.</summary>
            public bool Crossing;

            /// <summary>True when the worker was inside raider reach when ordered.</summary>
            public bool InReach;
        }

        /// <summary>Everything recorded for one wave.</summary>
        private sealed class WaveRecord
        {
            /// <summary>Wave start. Unit: ticks. Range: above 0.</summary>
            public int Start;

            /// <summary>Gathering workers just before the wave. Unit: workers. Range: -1 (not reached) or 0 upward.</summary>
            public int GatherBefore = -1;

            /// <summary>First tick the gathering count fell below the recovery fraction, or -1.</summary>
            public int DropTick = -1;

            /// <summary>First tick after the drop at which it was back at or above the fraction, or -1.</summary>
            public int BackTick = -1;

            /// <summary>Summed idle workers over the wave window, one per tick. Unit: worker-ticks.</summary>
            public long IdleWorkerTicks;

            /// <summary>First visible raider at a drop-off: tick (-1 none), entity, definition, site position and drop-off entity.</summary>
            public int VisTick = -1;

            /// <summary>See <see cref="VisTick"/>.</summary>
            public int VisUnit;

            /// <summary>See <see cref="VisTick"/>.</summary>
            public string VisDef = string.Empty;

            /// <summary>See <see cref="VisTick"/>.</summary>
            public TilePoint VisSite;

            /// <summary>See <see cref="VisTick"/>.</summary>
            public int VisDropOff;

            /// <summary>First hit on a worker: tick (-1 none), the worker and the attacker.</summary>
            public int HitTick = -1;

            /// <summary>See <see cref="HitTick"/>.</summary>
            public int HitWorker;

            /// <summary>See <see cref="HitTick"/>.</summary>
            public string HitAttacker = string.Empty;

            /// <summary>First defender in weapon range of a raider at the site: tick (-1 none), defender entity and definition, raider entity.</summary>
            public int DefTick = -1;

            /// <summary>See <see cref="DefTick"/>.</summary>
            public int DefUnit;

            /// <summary>See <see cref="DefTick"/>.</summary>
            public string DefDef = string.Empty;

            /// <summary>See <see cref="DefTick"/>.</summary>
            public int DefRaider;
        }

        /// <summary>One worker death.</summary>
        private sealed class DeathRecord
        {
            /// <summary>The finished JSON line.</summary>
            public string Line = string.Empty;

            /// <summary>Tick of the death. Unit: ticks.</summary>
            public int Tick;
        }

        /// <summary>Wave starts. Unit: ticks. Range: ascending, above 0.</summary>
        private readonly List<WaveRecord> _waves = new List<WaveRecord>();

        /// <summary>Raid radius around a drop-off. Unit: tiles. Range: 1 to 30 (ai_eval.json raid_radius_tiles).</summary>
        private readonly double _radius;

        /// <summary>Recovery fraction. Unit: fraction. Range: 0.1 to 1.</summary>
        private readonly double _recovery;

        /// <summary>Script name of the scenario, for the header line.</summary>
        private readonly string _script;

        /// <summary>Tick rate. Unit: ticks per second. Range: 1 to 1000.</summary>
        private int _tps = 20;

        /// <summary>Team of the AI under test.</summary>
        private TeamId _team;

        /// <summary>Definition and owner of every unit seen spawned, by entity ID.</summary>
        private readonly SortedDictionary<EntityId, KeyValuePair<UnitDefinition, PlayerId>> _defs = new SortedDictionary<EntityId, KeyValuePair<UnitDefinition, PlayerId>>();

        /// <summary>Own workers after the latest step, by entity ID.</summary>
        private SortedDictionary<EntityId, WorkerSnap> _workers = new SortedDictionary<EntityId, WorkerSnap>();

        /// <summary>Visible armed enemy army units after the latest step, ascending ID.</summary>
        private List<Raider> _visible = new List<Raider>();

        /// <summary>Position samples of each own worker inside the look-back.</summary>
        private readonly SortedDictionary<EntityId, List<PosSample>> _history = new SortedDictionary<EntityId, List<PosSample>>();

        /// <summary>Evacuation order groups in the order given.</summary>
        private readonly List<EvacGroup> _evacs = new List<EvacGroup>();

        /// <summary>Latest evacuation order of each worker.</summary>
        private readonly SortedDictionary<EntityId, LastEvac> _lastEvac = new SortedDictionary<EntityId, LastEvac>();

        /// <summary>Worker deaths in the order they happened.</summary>
        private readonly List<DeathRecord> _deaths = new List<DeathRecord>();

        /// <summary>Finished "defence_refusal" JSON lines, one per own drop-off per think, in the order they happened (part B of raid_exposure_2).</summary>
        private readonly List<string> _refusals = new List<string>();

        /// <summary>The own static defences and complete drop-offs as of the last "static_defences" line, as text; a new line is written when it changes.</summary>
        private string _defenceKey = string.Empty;

        /// <summary>Index of the last 10-second bucket for which an "army" line was written (depot_defence observation), so one line is written per 10 game seconds. Unit: buckets of 200 ticks. Range: -1 (none yet), then 0 upward.</summary>
        private int _armyBucket = -1;

        /// <summary>Common deposits of the AI under test as (tick, amount).</summary>
        private readonly List<KeyValuePair<int, int>> _deposits = new List<KeyValuePair<int, int>>();

        /// <summary>Last tick stepped. Unit: ticks.</summary>
        private int _lastTick;

        /// <summary>Reads the settings and the scenario's waves.</summary>
        /// <param name="dataDirectory">The data folder holding scripts/ai_eval/raid_trace.json and ai_eval.json.</param>
        /// <param name="test">A "raid" scenario entry.</param>
        public RaidTrace(string dataDirectory, ResponseTest test)
        {
            if (test.Check != "raid")
            {
                throw new HarnessException("--raid-trace needs a raid scenario; " + test.Script + " is a " + test.Check + " check");
            }
            string path = Path.Combine(dataDirectory, ResponseRunner.ScriptFolder, "raid_trace.json");
            if (!File.Exists(path))
            {
                throw new HarnessException("raid trace settings not found: " + path);
            }
            JsonValue root = JsonReader.Parse(File.ReadAllText(path), "scripts/ai_eval/raid_trace.json");
            root.RejectUnknownKeys("$schema_version", "$doc", "position_sample_seconds", "lookback_seconds", "recovery_fraction", "income_window_seconds");
            _script = test.Script;
            _radius = AiEvalSettings.Load(dataDirectory).RaidRadiusTiles;
            _sampleSeconds = HarnessStats.ToDouble(root.RequireFix64("position_sample_seconds", "0.05", "10"));
            _lookbackSeconds = HarnessStats.ToDouble(root.RequireFix64("lookback_seconds", "0.5", "60"));
            _recovery = HarnessStats.ToDouble(root.RequireFix64("recovery_fraction", "0.1", "1"));
            _incomeSeconds = root.RequireInt("income_window_seconds", 1, 600);
            _windowSeconds = (int)test.Number("window_seconds");
            _waveSeconds = new List<int>(test.Waves);
        }

        /// <summary>Position sample interval as read. Unit: seconds.</summary>
        private readonly double _sampleSeconds;

        /// <summary>Look-back as read. Unit: seconds.</summary>
        private readonly double _lookbackSeconds;

        /// <summary>Income window as read. Unit: seconds.</summary>
        private readonly int _incomeSeconds;

        /// <summary>Wave window as read. Unit: seconds.</summary>
        private readonly int _windowSeconds;

        /// <summary>Wave start times as read. Unit: seconds.</summary>
        private readonly List<int> _waveSeconds;

        /// <summary>Wave window length, set by <see cref="Attach"/>. Unit: ticks. Range: above 0.</summary>
        private int _windowTicksValue;

        /// <summary>Tick-based sample interval, set by <see cref="Attach"/>. Unit: ticks.</summary>
        private int _sampleTicksValue = 1;

        /// <summary>Tick-based look-back, set by <see cref="Attach"/>. Unit: ticks.</summary>
        private int _lookbackTicksValue = 1;

        /// <summary>Tick-based income window, set by <see cref="Attach"/>. Unit: ticks.</summary>
        private int _incomeTicksValue = 1;

        /// <summary>Learns the tick rate and the AI's team; call once after the simulation started and before the first step.</summary>
        /// <param name="sim">The started simulation.</param>
        public void Attach(Simulation sim)
        {
            _tps = sim.Clock.TicksPerSecond;
            _team = sim.Players.TeamOf(new PlayerId(UnderTestSlot));
            _windowTicksValue = _windowSeconds * _tps;
            _sampleTicksValue = Math.Max(1, (int)Math.Round(_sampleSeconds * _tps));
            _lookbackTicksValue = Math.Max(1, (int)Math.Round(_lookbackSeconds * _tps));
            _incomeTicksValue = _incomeSeconds * _tps;
            foreach (int second in _waveSeconds)
            {
                _waves.Add(new WaveRecord { Start = second * _tps });
            }
        }

        /// <summary>Index of the wave a tick belongs to (the last wave that started at or before it), or -1 before the first.</summary>
        private int WaveOf(int tick)
        {
            // Result. Unit: wave index. Range: -1 to wave count - 1.
            int found = -1;
            for (int i = 0; i < _waves.Count; i++)
            {
                if (_waves[i].Start <= tick)
                {
                    found = i;
                }
            }
            return found;
        }

        /// <summary>True when the tick lies in a wave window [start, start + window].</summary>
        private bool InWindow(int tick)
        {
            int wave = WaveOf(tick);
            return wave >= 0 && tick <= _waves[wave].Start + _windowTicksValue;
        }

        /// <summary>Squared distance from a point to a segment. Unit: tiles squared.</summary>
        private static double SegmentDistanceSquared(TilePoint a, TilePoint b, TilePoint p)
        {
            // Segment vector and its squared length. Unit: tiles, tiles squared.
            double dx = b.X - a.X;
            double dy = b.Y - a.Y;
            double length2 = dx * dx + dy * dy;
            // Position of the closest point along the segment. Unit: fraction. Range: 0 to 1.
            double t = length2 <= 0 ? 0 : Math.Max(0, Math.Min(1, ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / length2));
            return p.DistanceSquared(new TilePoint(a.X + t * dx, a.Y + t * dy));
        }

        /// <summary>
        /// Called by <see cref="TracingController"/> after each think: writes one line per own drop-off for which rule SD recorded a reason in this very think (AiMemory.DefenceRefusals), with the drop-off's position
        /// and the number of raids in its raid log, plus a "static_defences" line whenever the AI's own static defences (or one's state) or its complete drop-offs change. Reads only; the memory and the simulation are not changed.
        /// </summary>
        /// <param name="sim">The simulation between steps.</param>
        /// <param name="memory">The AI's memory, read only.</param>
        public void OnThink(Simulation sim, AiMemory memory)
        {
            // The AI's static defences now: "id:definition:x:y:state" parts (state c complete, u under construction), ascending ID.
            List<string> defences = new List<string>();
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.Owner.Value == UnderTestSlot && unit.Definition.Economy.IsStaticDefence)
                {
                    defences.Add(Int((int)unit.Id.Value) + ":" + unit.Definition.Id + ":" + Num(HarnessStats.ToDouble(unit.Position.X)) + ":" + Num(HarnessStats.ToDouble(unit.Position.Y)) + ":" + (unit.IsUnderConstruction ? "u" : "c"));
                }
            }
            // The AI's complete drop-offs (the harness's check uses the same test): "id:x:y" parts, ascending ID.
            List<string> dropOffs = new List<string>();
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.Owner.Value == UnderTestSlot && !unit.IsUnderConstruction && EconomyRules.IsDropOff(unit))
                {
                    dropOffs.Add(Int((int)unit.Id.Value) + ":" + Num(HarnessStats.ToDouble(unit.Position.X)) + ":" + Num(HarnessStats.ToDouble(unit.Position.Y)));
                }
            }
            // Own complete army units' supply now, written as an "army" line once per 10 game seconds (depot_defence: the cost side of a tower). Observation only. Unit: supply. Range: 0 upward.
            int armySupply = 0;
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.Owner.Value == UnderTestSlot && !unit.IsUnderConstruction && FightSettings.IsArmy(unit.Definition))
                {
                    armySupply += unit.Definition.Supply;
                }
            }
            if (sim.Clock.Tick / 200 > _armyBucket)
            {
                _armyBucket = sim.Clock.Tick / 200;
                _refusals.Add("{\"type\":\"army\"," + When(sim.Clock.Tick) + ",\"army_supply\":" + Int(armySupply) + "}");
            }
            // The text of the sets, to detect a change. Range: any text.
            string key = string.Join(",", defences) + "|" + string.Join(",", dropOffs);
            if (key != _defenceKey)
            {
                _defenceKey = key;
                _refusals.Add("{\"type\":\"static_defences\"," + When(sim.Clock.Tick) + ",\"list\":\"" + string.Join(",", defences) + "\",\"dropoffs\":\"" + string.Join(",", dropOffs) + "\"}");
            }
            foreach (KeyValuePair<EntityId, (int Tick, string Reason, string Step3)> note in memory.DefenceRefusals)
            {
                if (note.Value.Tick != sim.Clock.Tick || !sim.Units.TryGet(note.Key, out Unit? dropOff))
                {
                    continue;
                }
                // Raids in this drop-off's raid log (the log keeps the last few raid starts). Unit: raids. Range: 0 upward.
                int logged = memory.RaidLog.TryGetValue(note.Key, out List<int>? log) ? log.Count : 0;
                _refusals.Add("{\"type\":\"defence_refusal\"," + When(note.Value.Tick) + ",\"drop_off\":" + Int((int)note.Key.Value) + ",\"x\":" + Num(HarnessStats.ToDouble(dropOff.Position.X))
                    + ",\"y\":" + Num(HarnessStats.ToDouble(dropOff.Position.Y)) + ",\"reason\":\"" + note.Value.Reason + "\",\"step3\":\"" + note.Value.Step3 + "\",\"raid_log_entries\":" + Int(logged) + "}");
            }
        }

        /// <summary>Called by <see cref="TracingController"/> for each command the AI submits (state is the state after the previous step).</summary>
        /// <param name="command">The command.</param>
        /// <param name="applyTick">Tick at which it will be applied. Unit: ticks.</param>
        public void OnCommand(Command command, int applyTick)
        {
            // Think tick: the tick of the step that follows. Unit: ticks.
            int tick = _lastTick + 1;
            if (!InWindow(tick) || _visible.Count == 0)
            {
                return;
            }
            EntityId unit;
            string kind;
            TilePoint dest;
            if (command is MoveUnitCommand move)
            {
                unit = move.Unit;
                kind = "move";
                dest = new TilePoint(HarnessStats.ToDouble(move.Target.X), HarnessStats.ToDouble(move.Target.Y));
            }
            else if (command is GatherCommand gather && _workers.TryGetValue(gather.Unit, out WorkerSnap? current) && gather.FieldIndex != current.Field && _fields != null && gather.FieldIndex >= 0 && gather.FieldIndex < _fields.Count)
            {
                unit = gather.Unit;
                kind = "gather_field";
                dest = _fields[gather.FieldIndex];
            }
            else
            {
                return;
            }
            if (!_workers.TryGetValue(unit, out WorkerSnap? worker))
            {
                return;
            }
            // Group of this think, kind and destination (the latest one, because a think's orders are contiguous).
            EvacGroup? group = _evacs.Count > 0 ? _evacs[_evacs.Count - 1] : null;
            if (group == null || group.Tick != tick || group.Kind != kind || group.Dest.X != dest.X || group.Dest.Y != dest.Y)
            {
                group = new EvacGroup { Tick = tick, ApplyTick = applyTick, Kind = kind, Dest = dest, Raiders = _visible.Count };
                _evacs.Add(group);
            }
            // Whether the line crosses a visible raider's reach, and whether the worker already stands in it.
            bool crosses = false;
            bool inReach = false;
            foreach (Raider raider in _visible)
            {
                // Reach from the raider's centre to the worker's centre. Unit: tiles.
                double reach = raider.Range + raider.Radius + worker.Radius;
                crosses |= SegmentDistanceSquared(worker.At, dest, raider.At) <= reach * reach;
                inReach |= worker.At.DistanceSquared(raider.At) <= reach * reach;
            }
            group.Ids.Add((int)unit.Value);
            if (crosses)
            {
                group.Crossing.Add((int)unit.Value);
            }
            if (inReach)
            {
                group.InReach.Add((int)unit.Value);
            }
            _lastEvac[unit] = new LastEvac { Tick = tick, Crossing = crosses, InReach = inReach };
        }

        /// <summary>Centres of the resource fields by index. Unit: tiles. Null until the first step.</summary>
        private List<TilePoint>? _fields;

        /// <summary>Records one stepped tick; call right after Simulation.Step.</summary>
        /// <param name="sim">The simulation after the step.</param>
        public void AfterStep(Simulation sim)
        {
            // Tick that was just stepped. Unit: ticks.
            int tick = sim.Clock.Tick - 1;
            _lastTick = tick;
            if (_fields == null)
            {
                _fields = new List<TilePoint>();
                for (int i = 0; i < sim.Resources.Count; i++)
                {
                    _fields.Add(new TilePoint(sim.Resources[i].X + 0.5, sim.Resources[i].Y + 0.5));
                }
            }
            foreach (SimEvent simEvent in sim.Events.Current)
            {
                if (simEvent is UnitSpawnedEvent spawned && sim.Units.TryGet(spawned.Unit, out Unit? born))
                {
                    _defs[spawned.Unit] = new KeyValuePair<UnitDefinition, PlayerId>(born.Definition, spawned.Owner);
                }
                else if (simEvent is ResourceDepositedEvent deposit && deposit.Owner.Value == UnderTestSlot && deposit.Resource == ResourceKind.Common)
                {
                    _deposits.Add(new KeyValuePair<int, int>(deposit.Tick, deposit.Amount));
                }
                else if (simEvent is UnitDamagedEvent damaged && IsOwnWorker(damaged.Target))
                {
                    int wave = WaveOf(damaged.Tick);
                    if (wave >= 0 && _waves[wave].HitTick < 0 && !IsOwn(damaged.Attacker))
                    {
                        _waves[wave].HitTick = damaged.Tick;
                        _waves[wave].HitWorker = (int)damaged.Target.Value;
                        _waves[wave].HitAttacker = DefinitionOf(damaged.Attacker);
                    }
                }
                else if (simEvent is UnitKilledEvent killed && IsOwnWorker(killed.Victim))
                {
                    RecordDeath(killed);
                }
            }
            Refresh(sim, tick);
        }

        /// <summary>True when the entity is a worker (can gather, no HQ) of the AI under test.</summary>
        private bool IsOwnWorker(EntityId id)
        {
            return _defs.TryGetValue(id, out KeyValuePair<UnitDefinition, PlayerId> entry) && entry.Value.IsValid && entry.Value.Value == UnderTestSlot && entry.Key.Economy.CanGather && entry.Key.Hq == null;
        }

        /// <summary>True when the entity belongs to the AI under test.</summary>
        private bool IsOwn(EntityId id)
        {
            return _defs.TryGetValue(id, out KeyValuePair<UnitDefinition, PlayerId> entry) && entry.Value.IsValid && entry.Value.Value == UnderTestSlot;
        }

        /// <summary>Definition ID of an entity, or "?" when unknown.</summary>
        private string DefinitionOf(EntityId id)
        {
            return _defs.TryGetValue(id, out KeyValuePair<UnitDefinition, PlayerId> entry) ? entry.Key.Id : "?";
        }

        /// <summary>Builds the death line of a worker from what was known after the previous step.</summary>
        private void RecordDeath(UnitKilledEvent killed)
        {
            if (!_workers.TryGetValue(killed.Victim, out WorkerSnap? snap))
            {
                return;
            }
            // Wave of the death and the latest evacuation order of the worker.
            int wave = WaveOf(killed.Tick);
            bool ordered = _lastEvac.TryGetValue(killed.Victim, out LastEvac evac) && wave >= 0 && evac.Tick >= _waves[wave].Start;
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"type\":\"worker_death\",\"wave\":").Append(Int(wave)).Append(',').Append(When(killed.Tick)).Append(",\"worker\":").Append(Int((int)killed.Victim.Value))
                .Append(",\"x\":").Append(Num(snap.At.X)).Append(",\"y\":").Append(Num(snap.At.Y))
                .Append(",\"killer\":").Append(Int((int)killed.Killer.Value)).Append(",\"killer_type\":\"").Append(DefinitionOf(killed.Killer)).Append('"')
                .Append(",\"order\":{\"gather_state\":\"").Append(snap.Gather).Append("\",\"field\":").Append(Int(snap.Field)).Append(",\"build\":\"").Append(snap.Build).Append('"');
            if (snap.HasMove)
            {
                sb.Append(",\"move_x\":").Append(Num(snap.Move.X)).Append(",\"move_y\":").Append(Num(snap.Move.Y));
            }
            sb.Append("},\"evacuation_ordered\":").Append(ordered ? "true" : "false");
            if (ordered)
            {
                sb.Append(",\"evacuation_tick\":").Append(Int(evac.Tick)).Append(",\"evacuation_s\":").Append(Num((double)evac.Tick / _tps))
                    .Append(",\"evacuation_crossed_reach\":").Append(evac.Crossing ? "true" : "false").Append(",\"evacuation_in_reach_when_ordered\":").Append(evac.InReach ? "true" : "false");
            }
            sb.Append(",\"trace\":[");
            bool first = true;
            if (_history.TryGetValue(killed.Victim, out List<PosSample>? samples))
            {
                foreach (PosSample sample in samples)
                {
                    if (sample.Tick < killed.Tick - _lookbackTicksValue)
                    {
                        continue;
                    }
                    sb.Append(first ? "" : ",").Append("{\"s_before\":").Append(Num((double)(killed.Tick - sample.Tick) / _tps)).Append(",\"x\":").Append(Num(sample.At.X)).Append(",\"y\":").Append(Num(sample.At.Y))
                        .Append(",\"raider_distance\":").Append(sample.Distance < 0 ? "null" : Num(sample.Distance)).Append(",\"reach_margin\":").Append(sample.Distance < 0 ? "null" : Num(sample.Margin)).Append('}');
                    first = false;
                }
            }
            sb.Append("]}");
            _deaths.Add(new DeathRecord { Tick = killed.Tick, Line = sb.ToString() });
            _history.Remove(killed.Victim);
            _lastEvac.Remove(killed.Victim);
        }

        /// <summary>Re-reads the state after a step: workers, raiders, drop-offs, defenders; then updates the wave records and the position samples.</summary>
        private void Refresh(Simulation sim, int tick)
        {
            SortedDictionary<EntityId, WorkerSnap> workers = new SortedDictionary<EntityId, WorkerSnap>();
            List<Raider> visible = new List<Raider>();
            // Every enemy army unit (any vision), the own drop-offs (entity, position) and the own armed defenders, all ascending ID.
            List<Raider> everyEnemy = new List<Raider>();
            List<KeyValuePair<int, TilePoint>> dropOffs = new List<KeyValuePair<int, TilePoint>>();
            List<Unit> defenders = new List<Unit>();
            int gathering = 0;
            int idle = 0;
            foreach (Unit unit in sim.Units.All)
            {
                // Position of the unit. Unit: tiles.
                TilePoint at = new TilePoint(HarnessStats.ToDouble(unit.Position.X), HarnessStats.ToDouble(unit.Position.Y));
                if (unit.Owner.IsValid && unit.Owner.Value == UnderTestSlot)
                {
                    if (EconomyRules.IsDropOff(unit))
                    {
                        dropOffs.Add(new KeyValuePair<int, TilePoint>((int)unit.Id.Value, at));
                    }
                    if (unit.Definition.Economy.CanGather && unit.Definition.Hq == null)
                    {
                        WorkerSnap snap = new WorkerSnap
                        {
                            At = at,
                            Radius = HarnessStats.ToDouble(unit.Definition.Radius),
                            Gather = unit.GatherState.ToString(),
                            Field = unit.GatherFieldIndex,
                            HasMove = unit.HasMoveTarget,
                            Move = new TilePoint(HarnessStats.ToDouble(unit.MoveTarget.X), HarnessStats.ToDouble(unit.MoveTarget.Y)),
                            Build = unit.BuildState.ToString(),
                            Gathering = unit.GatherState != GatherState.Idle,
                            IdleFree = unit.GatherState == GatherState.Idle && unit.BuildState == BuildOrderState.None,
                        };
                        workers[unit.Id] = snap;
                        gathering += snap.Gathering ? 1 : 0;
                        idle += snap.IdleFree ? 1 : 0;
                    }
                    else if (!unit.IsUnderConstruction && unit.Definition.Hq == null && unit.Definition.Weapon != null)
                    {
                        defenders.Add(unit);
                    }
                }
                else if (unit.Owner.IsValid && sim.Players.TeamOf(unit.Owner) != _team && FightSettings.IsArmy(unit.Definition))
                {
                    Raider raider = new Raider
                    {
                        Id = unit.Id,
                        At = at,
                        Radius = HarnessStats.ToDouble(unit.Definition.Radius),
                        Range = unit.Definition.Weapon == null ? 0 : HarnessStats.ToDouble(unit.Definition.Weapon.RangeTiles),
                        Definition = unit.Definition.Id,
                    };
                    everyEnemy.Add(raider);
                    if (unit.Definition.Weapon != null && sim.Vision.IsUnitVisibleTo(_team, unit))
                    {
                        visible.Add(raider);
                    }
                }
            }
            _workers = workers;
            _visible = visible;
            // Wave bookkeeping for this tick.
            int wave = WaveOf(tick);
            if (wave >= 0)
            {
                WaveRecord record = _waves[wave];
                RecordWave(sim, record, tick, visible, everyEnemy, dropOffs, defenders, gathering, idle);
            }
            foreach (WaveRecord upcoming in _waves)
            {
                if (tick == upcoming.Start - 1)
                {
                    upcoming.GatherBefore = gathering;
                }
            }
            // Position samples: one per interval for each own worker, with the nearest visible raider.
            if (tick % _sampleTicksValue == 0)
            {
                foreach (KeyValuePair<EntityId, WorkerSnap> pair in workers)
                {
                    PosSample sample = new PosSample { Tick = tick, At = pair.Value.At, Distance = -1, Margin = 0 };
                    foreach (Raider raider in visible)
                    {
                        // Centre distance to this raider. Unit: tiles.
                        double distance = Math.Sqrt(pair.Value.At.DistanceSquared(raider.At));
                        if (sample.Distance < 0 || distance < sample.Distance)
                        {
                            sample.Distance = distance;
                            sample.Margin = distance - raider.Radius - pair.Value.Radius - raider.Range;
                        }
                    }
                    if (!_history.TryGetValue(pair.Key, out List<PosSample>? list))
                    {
                        list = new List<PosSample>();
                        _history[pair.Key] = list;
                    }
                    list.Add(sample);
                    while (list.Count > 0 && list[0].Tick < tick - _lookbackTicksValue)
                    {
                        list.RemoveAt(0);
                    }
                }
            }
        }

        /// <summary>Updates one wave's record with the state after tick <paramref name="tick"/>.</summary>
        private void RecordWave(Simulation sim, WaveRecord record, int tick, List<Raider> visible, List<Raider> everyEnemy, List<KeyValuePair<int, TilePoint>> dropOffs, List<Unit> defenders, int gathering, int idle)
        {
            if (tick <= record.Start + _windowTicksValue)
            {
                record.IdleWorkerTicks += idle;
            }
            if (record.GatherBefore >= 0)
            {
                // True when the gathering count is below the recovery fraction of the pre-wave count.
                bool below = gathering < record.GatherBefore * _recovery;
                if (record.DropTick < 0 && below)
                {
                    record.DropTick = tick;
                }
                else if (record.DropTick >= 0 && record.BackTick < 0 && !below)
                {
                    record.BackTick = tick;
                }
            }
            if (record.VisTick < 0)
            {
                foreach (Raider raider in visible)
                {
                    int site = NearestDropOff(raider.At, dropOffs, out double distance);
                    if (site >= 0 && distance <= _radius)
                    {
                        record.VisTick = tick;
                        record.VisUnit = (int)raider.Id.Value;
                        record.VisDef = raider.Definition;
                        record.VisDropOff = dropOffs[site].Key;
                        record.VisSite = dropOffs[site].Value;
                        break;
                    }
                }
            }
            if (record.DefTick < 0)
            {
                foreach (Raider raider in everyEnemy)
                {
                    // Skip raiders that are not at a drop-off.
                    NearestDropOff(raider.At, dropOffs, out double distance);
                    if (distance > _radius)
                    {
                        continue;
                    }
                    sim.Units.TryGet(raider.Id, out Unit? target);
                    foreach (Unit defender in defenders)
                    {
                        if (target == null || defender.Definition.Weapon == null || !defender.Definition.Weapon.CanTarget(target.EffectiveLayer))
                        {
                            continue;
                        }
                        // Distance between the centres and the reach from the defender's centre to the raider's. Unit: tiles.
                        double centres = Math.Sqrt(new TilePoint(HarnessStats.ToDouble(defender.Position.X), HarnessStats.ToDouble(defender.Position.Y)).DistanceSquared(raider.At));
                        if (centres <= HarnessStats.ToDouble(defender.Definition.Weapon.RangeTiles) + HarnessStats.ToDouble(defender.Definition.Radius) + raider.Radius)
                        {
                            record.DefTick = tick;
                            record.DefUnit = (int)defender.Id.Value;
                            record.DefDef = defender.Definition.Id;
                            record.DefRaider = (int)raider.Id.Value;
                            return;
                        }
                    }
                }
            }
        }

        /// <summary>Index of the drop-off nearest to a point (ties: lowest ID), or -1 when there is none; <paramref name="distance"/> is the centre distance (large when none). Unit: tiles.</summary>
        private static int NearestDropOff(TilePoint at, List<KeyValuePair<int, TilePoint>> dropOffs, out double distance)
        {
            int best = -1;
            distance = double.MaxValue;
            for (int i = 0; i < dropOffs.Count; i++)
            {
                // Centre distance. Unit: tiles.
                double d = Math.Sqrt(at.DistanceSquared(dropOffs[i].Value));
                if (d < distance)
                {
                    distance = d;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>Common deposited in [from, to). Unit: common.</summary>
        private int Income(int from, int to)
        {
            int sum = 0;
            foreach (KeyValuePair<int, int> deposit in _deposits)
            {
                sum += deposit.Key >= from && deposit.Key < to ? deposit.Value : 0;
            }
            return sum;
        }

        /// <summary>Formats an integer.</summary>
        private static string Int(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Formats a number with two decimals.</summary>
        private static string Num(double value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>Formats the "tick" and "s" members of a record.</summary>
        private string When(int tick)
        {
            return "\"tick\":" + Int(tick) + ",\"s\":" + Num((double)tick / _tps);
        }

        /// <summary>Formats a tick member as an object {tick, s} or null when the tick is -1.</summary>
        private string At(int tick)
        {
            return tick < 0 ? "null" : "{" + When(tick) + "}";
        }

        /// <summary>The finished trace as JSON Lines text (one record per line, "\n" line ends): a header, the waves, the evacuation orders, the worker deaths.</summary>
        public string ToText()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"type\":\"header\",\"script\":\"").Append(_script).Append("\",\"ticks_per_second\":").Append(Int(_tps)).Append(",\"raid_radius_tiles\":").Append(Num(_radius))
                .Append(",\"last_tick\":").Append(Int(_lastTick)).Append(",\"tower_decisions\":\"defence_refusal_lines\"}\n");
            for (int i = 0; i < _waves.Count; i++)
            {
                WaveRecord w = _waves[i];
                sb.Append("{\"type\":\"wave\",\"wave\":").Append(Int(i)).Append(',').Append(When(w.Start)).Append(",\"window_s\":").Append(Int(_windowSeconds))
                    .Append(",\"first_visible\":");
                sb.Append(w.VisTick < 0 ? "null" : "{" + When(w.VisTick) + ",\"unit\":" + Int(w.VisUnit) + ",\"type\":\"" + w.VisDef + "\",\"site_x\":" + Num(w.VisSite.X) + ",\"site_y\":" + Num(w.VisSite.Y) + ",\"drop_off\":" + Int(w.VisDropOff) + "}");
                sb.Append(",\"first_hit_on_worker\":");
                sb.Append(w.HitTick < 0 ? "null" : "{" + When(w.HitTick) + ",\"worker\":" + Int(w.HitWorker) + ",\"attacker_type\":\"" + w.HitAttacker + "\"}");
                sb.Append(",\"defender_arrival\":");
                sb.Append(w.DefTick < 0 ? "null" : "{" + When(w.DefTick) + ",\"defender\":" + Int(w.DefUnit) + ",\"defender_type\":\"" + w.DefDef + "\",\"raider\":" + Int(w.DefRaider) + "}");
                sb.Append(",\"gathering_before\":").Append(Int(w.GatherBefore)).Append(",\"gathering_fell_below_fraction\":").Append(At(w.DropTick)).Append(",\"gathering_back_at_fraction\":").Append(At(w.BackTick))
                    .Append(",\"idle_worker_seconds_in_window\":").Append(Num((double)w.IdleWorkerTicks / _tps))
                    .Append(",\"income_before\":").Append(Int(Income(w.Start - _incomeTicksValue, w.Start))).Append(",\"income_window\":").Append(Int(Income(w.Start, w.Start + _incomeTicksValue)))
                    .Append(",\"income_after\":").Append(Int(Income(w.Start + _incomeTicksValue, w.Start + 2 * _incomeTicksValue)))
                    .Append(",\"after_covered_s\":").Append(Num(Math.Max(0, Math.Min(_incomeTicksValue, _lastTick + 1 - (w.Start + _incomeTicksValue))) / (double)_tps))
                    .Append(",\"income_window_s\":").Append(Int(_incomeSeconds)).Append("}\n");
            }
            foreach (EvacGroup g in _evacs)
            {
                sb.Append("{\"type\":\"evacuation_order\",\"wave\":").Append(Int(WaveOf(g.Tick))).Append(',').Append(When(g.Tick)).Append(",\"apply_tick\":").Append(Int(g.ApplyTick))
                    .Append(",\"kind\":\"").Append(g.Kind).Append("\",\"workers\":").Append(Int(g.Ids.Count)).Append(",\"dest_x\":").Append(Num(g.Dest.X)).Append(",\"dest_y\":").Append(Num(g.Dest.Y))
                    .Append(",\"visible_raiders\":").Append(Int(g.Raiders)).Append(",\"line_crosses_reach\":").Append(g.Crossing.Count > 0 ? "true" : "false")
                    .Append(",\"crossing_workers\":").Append(Ids(g.Crossing)).Append(",\"in_reach_workers\":").Append(Ids(g.InReach)).Append(",\"worker_ids\":").Append(Ids(g.Ids)).Append("}\n");
            }
            foreach (DeathRecord death in _deaths)
            {
                sb.Append(death.Line).Append('\n');
            }
            foreach (string refusal in _refusals)
            {
                sb.Append(refusal).Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>Formats a list of IDs as a JSON array.</summary>
        private static string Ids(List<int> ids)
        {
            StringBuilder sb = new StringBuilder("[");
            for (int i = 0; i < ids.Count; i++)
            {
                sb.Append(i == 0 ? "" : ",").Append(Int(ids[i]));
            }
            return sb.Append(']').ToString();
        }
    }
}
