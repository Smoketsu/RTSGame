// rts/tools/BalanceHarness/RaidObservation.cs
// Opt-in raid observation of the response mode (--raid-observe; plan: rts/docs/reports/skirmish_cpu/CLAUDE_IMPLEMENTATION_PLAN.md section 1). The legacy raid check only asks whether a static
// defence in ANY state stood near the drop-off closest to the spawn point at defence_by_seconds. This file records, per wave and per ORIGINAL threatened depot (the entity ID resolved from the
// threatened workers' nearest complete drop-off at first exposure, the sim's own drop-off rule), the timeline from the AI's first sight of the raiders to the first resumed deposit, the
// completed-defence coverage, and the worker counts, and it writes a separate "completed coverage" verdict beside the legacy proximity result (it never replaces it).
// Pure and engine-free: the observer reads plain <see cref="RaidFrame"/> snapshots (built from the simulation by RaidObserverAdapter, or by hand in tests) and the AI's commands
// (<see cref="RaidCommandView"/>); it never submits, steps or writes to a simulation, so a run's final state hash is the same with it on or off. Harness-only: doubles are used (tiles, seconds)
// because nothing feeds back into a simulation. An opportunity that never arose is written as {"unavailable":"<reason>"}, never as 0 seconds. Part of Rts.Tools.BalanceHarness.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Rts.Tools.BalanceHarness
{
    /// <summary>One own worker after a step.</summary>
    public sealed class RaidWorkerView
    {
        /// <summary>Entity ID. Range: above 0.</summary>
        public int Id;

        /// <summary>Column position. Unit: tiles. Range: on the map.</summary>
        public double X;

        /// <summary>Row position. Unit: tiles. Range: on the map.</summary>
        public double Y;

        /// <summary>Body radius. Unit: tiles. Range: above 0.</summary>
        public double Radius;

        /// <summary>Index of the resource field the worker is assigned to, or -1 for none. Range: -1 upward.</summary>
        public int Field;

        /// <summary>True when the worker has no gather order and no build order.</summary>
        public bool Idle;

        /// <summary>True when the worker has a build order (walking to a site or placing).</summary>
        public bool Building;
    }

    /// <summary>One enemy army unit after a step.</summary>
    public sealed class RaidEnemyView
    {
        /// <summary>Entity ID. Range: above 0.</summary>
        public int Id;

        /// <summary>Column position. Unit: tiles. Range: on the map.</summary>
        public double X;

        /// <summary>Row position. Unit: tiles. Range: on the map.</summary>
        public double Y;

        /// <summary>Body radius. Unit: tiles. Range: above 0.</summary>
        public double Radius;

        /// <summary>Weapon reach edge to edge; 0 when unarmed. Unit: tiles. Range: 0 upward.</summary>
        public double Range;

        /// <summary>Movement layer (MovementLayer value: 0 ground, 1 water, 2 air). Range: 0 to 2.</summary>
        public int Layer;

        /// <summary>True when the unit has a weapon.</summary>
        public bool Armed;

        /// <summary>True when the AI's own team vision shows the unit now (what the AI could see).</summary>
        public bool Visible;
    }

    /// <summary>One own static defence after a step (any state).</summary>
    public sealed class RaidDefenceView
    {
        /// <summary>Entity ID. Range: above 0.</summary>
        public int Id;

        /// <summary>Column position. Unit: tiles. Range: on the map.</summary>
        public double X;

        /// <summary>Row position. Unit: tiles. Range: on the map.</summary>
        public double Y;

        /// <summary>Body radius. Unit: tiles. Range: above 0.</summary>
        public double Radius;

        /// <summary>Weapon reach edge to edge; 0 when unarmed. Unit: tiles. Range: 0 upward.</summary>
        public double Range;

        /// <summary>True when construction has finished.</summary>
        public bool Complete;

        /// <summary>True when the definition has a weapon.</summary>
        public bool Armed;

        /// <summary>Bit mask of the movement layers the weapon can target (bit n set for MovementLayer value n). Range: 0 to 7.</summary>
        public int TargetLayers;
    }

    /// <summary>One own complete drop-off after a step.</summary>
    public sealed class RaidDropOffView
    {
        /// <summary>Entity ID. Range: above 0.</summary>
        public int Id;

        /// <summary>Column position. Unit: tiles. Range: on the map.</summary>
        public double X;

        /// <summary>Row position. Unit: tiles. Range: on the map.</summary>
        public double Y;
    }

    /// <summary>An attacker and a target (a hit or a shot) of one step.</summary>
    public readonly struct RaidPair
    {
        /// <summary>Entity ID of the attacker. Range: above 0.</summary>
        public int Attacker { get; }

        /// <summary>Entity ID of the target. Range: above 0.</summary>
        public int Target { get; }

        /// <summary>Bundles the values.</summary>
        public RaidPair(int attacker, int target)
        {
            Attacker = attacker;
            Target = target;
        }
    }

    /// <summary>A common-resource deposit of one step.</summary>
    public readonly struct RaidDeposit
    {
        /// <summary>Entity ID of the depositing worker. Range: above 0.</summary>
        public int Worker { get; }

        /// <summary>Entity ID of the drop-off. Range: above 0.</summary>
        public int DropOff { get; }

        /// <summary>Amount deposited. Unit: common resource. Range: 1 upward.</summary>
        public int Amount { get; }

        /// <summary>Tick of the deposit. Unit: ticks. Range: 0 upward.</summary>
        public int Tick { get; }

        /// <summary>Bundles the values.</summary>
        public RaidDeposit(int tick, int worker, int dropOff, int amount)
        {
            Tick = tick;
            Worker = worker;
            DropOff = dropOff;
            Amount = amount;
        }
    }

    /// <summary>Everything the observer reads about one stepped tick.</summary>
    public sealed class RaidFrame
    {
        /// <summary>The tick that was just stepped. Unit: ticks. Range: 0 upward.</summary>
        public int Tick;

        /// <summary>Own workers alive after the step, ascending ID.</summary>
        public List<RaidWorkerView> Workers = new List<RaidWorkerView>();

        /// <summary>Enemy army units alive after the step, ascending ID.</summary>
        public List<RaidEnemyView> Enemies = new List<RaidEnemyView>();

        /// <summary>Own static defences in any state after the step, ascending ID.</summary>
        public List<RaidDefenceView> Defences = new List<RaidDefenceView>();

        /// <summary>Own complete drop-offs after the step, ascending ID.</summary>
        public List<RaidDropOffView> DropOffs = new List<RaidDropOffView>();

        /// <summary>Entity IDs of own units that died or were removed this step.</summary>
        public List<int> Gone = new List<int>();

        /// <summary>Hits on own workers this step (attacker, target).</summary>
        public List<RaidPair> Hits = new List<RaidPair>();

        /// <summary>Shots fired this step by any unit (attacker, target); only own defences' shots are used.</summary>
        public List<RaidPair> Shots = new List<RaidPair>();

        /// <summary>Own common deposits this step.</summary>
        public List<RaidDeposit> Deposits = new List<RaidDeposit>();
    }

    /// <summary>Kinds of AI order the observer cares about.</summary>
    public enum RaidCommandKind
    {
        /// <summary>An order to build a static defence at a tile.</summary>
        BuildDefence = 0,

        /// <summary>A move order to a worker.</summary>
        Move = 1,

        /// <summary>A gather order to a worker (a different field than its current one counts as an evacuation).</summary>
        Gather = 2,
    }

    /// <summary>One command the AI submitted, reduced to what the observer needs.</summary>
    public sealed class RaidCommandView
    {
        /// <summary>The think tick (the tick of the step that follows). Unit: ticks. Range: 0 upward.</summary>
        public int Tick;

        /// <summary>Kind of order.</summary>
        public RaidCommandKind Kind;

        /// <summary>Entity ID of the ordered worker. Range: above 0.</summary>
        public int Worker;

        /// <summary>Field index of a Gather order. Range: 0 upward; -1 for other kinds.</summary>
        public int Field = -1;

        /// <summary>Target tile column of a BuildDefence order. Unit: tiles. Range: on the map.</summary>
        public double X;

        /// <summary>Target tile row of a BuildDefence order. Unit: tiles. Range: on the map.</summary>
        public double Y;
    }

    /// <summary>The completed-coverage verdict, beside the legacy proximity result.</summary>
    public sealed class CoverageVerdict
    {
        /// <summary>True when passed, false when failed, null when unavailable (no exposure, or the depot could not be resolved).</summary>
        public bool? Passed { get; }

        /// <summary>Why the verdict is what it is: "covered", "not_covered", "no_exposure" or "depot_unresolved".</summary>
        public string Reason { get; }

        /// <summary>Bundles the values.</summary>
        public CoverageVerdict(bool? passed, string reason)
        {
            Passed = passed;
            Reason = reason;
        }
    }

    /// <summary>Records the raid observation of one run from <see cref="RaidFrame"/>s.</summary>
    public sealed class RaidObserver
    {
        /// <summary>Key text of a record whose depot could not be told apart (two nearest drop-offs at the same distance).</summary>
        public const string Ambiguous = "ambiguous";

        /// <summary>Key text of a record whose workers had no gather assignment or the AI owned no complete drop-off.</summary>
        public const string NoAssignment = "no_assignment";

        /// <summary>One defence as tracked over the run.</summary>
        private sealed class DefTrack
        {
            /// <summary>Entity ID. Range: above 0.</summary>
            public int Id;

            /// <summary>Position. Unit: tiles.</summary>
            public double X;

            /// <summary>Position. Unit: tiles.</summary>
            public double Y;

            /// <summary>Radius. Unit: tiles.</summary>
            public double Radius;

            /// <summary>Reach. Unit: tiles.</summary>
            public double Range;

            /// <summary>Armed flag.</summary>
            public bool Armed;

            /// <summary>Target layer bit mask.</summary>
            public int Layers;

            /// <summary>First tick the defence was seen (the foundation). Unit: ticks.</summary>
            public int FoundationTick;

            /// <summary>First tick it was seen complete, or -1. Unit: ticks.</summary>
            public int CompleteTick = -1;
        }

        /// <summary>One (wave, depot) record.</summary>
        private sealed class Rec
        {
            /// <summary>Wave index. Range: 0 upward.</summary>
            public int Wave;

            /// <summary>Depot key: the entity ID as text, <see cref="Ambiguous"/> or <see cref="NoAssignment"/>.</summary>
            public string Key = string.Empty;

            /// <summary>Original depot entity ID, or -1 when the key is not an ID.</summary>
            public int Depot = -1;

            /// <summary>Depot position, fixed at first exposure. Unit: tiles.</summary>
            public double X;

            /// <summary>Depot position, fixed at first exposure. Unit: tiles.</summary>
            public double Y;

            /// <summary>Tick of the first exposure of any worker of this record. Unit: ticks.</summary>
            public int Exposure = -1;

            /// <summary>Workers exposed (ID to tick of their first exposure).</summary>
            public SortedDictionary<int, int> Exposed = new SortedDictionary<int, int>();

            /// <summary>Exposed workers that died in the wave period.</summary>
            public SortedSet<int> Killed = new SortedSet<int>();

            /// <summary>Ticks at which the record's exposed workers died, in order. Unit: ticks.</summary>
            public List<int> DeathTicks = new List<int>();

            /// <summary>Exposed workers that received an evacuation order, with the think tick of the first such order. Unit: ticks.</summary>
            public SortedDictionary<int, int> Evacuated = new SortedDictionary<int, int>();

            /// <summary>Exposed workers that were building at first exposure.</summary>
            public int Building;

            /// <summary>Exposed workers that were idle at first exposure.</summary>
            public int Idle;

            /// <summary>Exposed workers whose depot came from their last gather assignment because they had none at first exposure (the AI had already re-tasked them). Unit: workers.</summary>
            public int FromHistory;

            /// <summary>Exposed workers that were doing something else (gathering or carrying) at first exposure.</summary>
            public int Busy;

            /// <summary>Idle worker-ticks of the record's exposed workers in [Exposure, Exposure + window]. Unit: worker-ticks.</summary>
            public long IdleWorkerTicks;

            /// <summary>True when, at the record's first exposure, the AI's team saw an armed raider within reach of an exposed worker (what the AI could know when the exposure began).</summary>
            public bool SeenAtExposure;

            /// <summary>Tick of the first evacuation order, or -1. Unit: ticks.</summary>
            public int FirstEvac = -1;
        }

        /// <summary>Wave start ticks. Unit: ticks. Range: ascending, above 0.</summary>
        private readonly List<int> _waves;

        /// <summary>Wave window of the legacy loss count. Unit: ticks. Range: above 0.</summary>
        private readonly int _window;

        /// <summary>Coverage radius around a depot (the check's defence_radius_tiles). Unit: tiles. Range: 1 to 64.</summary>
        private readonly double _radius;

        /// <summary>Tick by which the legacy check wants a defence (defence_by_seconds times the tick rate). Unit: ticks. Range: above 0.</summary>
        private readonly int _deadline;

        /// <summary>Length of each income window. Unit: ticks. Range: above 0.</summary>
        private readonly int _income;

        /// <summary>Tick rate. Unit: ticks per second. Range: 1 to 1000.</summary>
        private readonly int _tps;

        /// <summary>Records in creation order.</summary>
        private readonly List<Rec> _records = new List<Rec>();

        /// <summary>Record lookup by "wave|key".</summary>
        private readonly SortedDictionary<string, Rec> _byKey = new SortedDictionary<string, Rec>(StringComparer.Ordinal);

        /// <summary>The latest record each worker was exposed in.</summary>
        private readonly SortedDictionary<int, Rec> _workerRec = new SortedDictionary<int, Rec>();

        /// <summary>Defences by ID.</summary>
        private readonly SortedDictionary<int, DefTrack> _defs = new SortedDictionary<int, DefTrack>();

        /// <summary>Position of every drop-off ever seen (ID to x, y), kept after it dies.</summary>
        private readonly SortedDictionary<int, KeyValuePair<double, double>> _depots = new SortedDictionary<int, KeyValuePair<double, double>>();

        /// <summary>Tick each depot was lost, by ID.</summary>
        private readonly SortedDictionary<int, int> _lost = new SortedDictionary<int, int>();

        /// <summary>First tick a defence had an eligible target, by "wave|defenceId".</summary>
        private readonly SortedDictionary<string, int> _eligible = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>First tick a defence fired at an enemy, by "wave|defenceId".</summary>
        private readonly SortedDictionary<string, int> _shot = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>First tick the AI's team saw an armed raider within the radius of a depot, by "wave|depotId".</summary>
        private readonly SortedDictionary<string, int> _visible = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>First tick the AI's team saw any armed enemy army unit anywhere, by wave index.</summary>
        private readonly SortedDictionary<int, int> _visibleAnywhere = new SortedDictionary<int, int>();

        /// <summary>Bit mask of the layers of armed enemies seen in a wave, by wave index.</summary>
        private readonly SortedDictionary<int, int> _waveLayers = new SortedDictionary<int, int>();

        /// <summary>Build orders of the AI (think tick, x, y), ascending tick.</summary>
        private readonly List<RaidCommandView> _builds = new List<RaidCommandView>();

        /// <summary>All own common deposits.</summary>
        private readonly List<RaidDeposit> _deposits = new List<RaidDeposit>();

        /// <summary>Where each worker last had a gather assignment (position when its Field was 0 or more), by ID. Unit: tiles.</summary>
        private readonly SortedDictionary<int, KeyValuePair<double, double>> _lastGather = new SortedDictionary<int, KeyValuePair<double, double>>();

        /// <summary>Own workers of the previous frame by ID.</summary>
        private SortedDictionary<int, RaidWorkerView> _prevWorkers = new SortedDictionary<int, RaidWorkerView>();

        /// <summary>Own drop-offs of the previous frame.</summary>
        private List<RaidDropOffView> _prevDropOffs = new List<RaidDropOffView>();

        /// <summary>Legacy count of worker deaths in each wave window, by wave index.</summary>
        private readonly SortedDictionary<int, int> _windowKills = new SortedDictionary<int, int>();

        /// <summary>Last tick observed. Unit: ticks. Range: -1 before the first frame, then 0 upward.</summary>
        private int _last = -1;

        /// <summary>Creates the observer.</summary>
        /// <param name="waveStarts">Wave start ticks, ascending. Unit: ticks. Range: 1 to 8 entries above 0.</param>
        /// <param name="windowTicks">Wave window of the legacy loss count. Unit: ticks. Range: above 0.</param>
        /// <param name="radiusTiles">Coverage radius around a depot. Unit: tiles. Range: 1 to 64.</param>
        /// <param name="deadlineTick">Tick by which the legacy check wants a defence. Unit: ticks. Range: above 0.</param>
        /// <param name="incomeTicks">Length of each income window. Unit: ticks. Range: above 0.</param>
        /// <param name="ticksPerSecond">Tick rate. Unit: ticks per second. Range: 1 to 1000.</param>
        public RaidObserver(IReadOnlyList<int> waveStarts, int windowTicks, double radiusTiles, int deadlineTick, int incomeTicks, int ticksPerSecond)
        {
            _waves = new List<int>(waveStarts);
            _window = windowTicks;
            _radius = radiusTiles;
            _deadline = deadlineTick;
            _income = incomeTicks;
            _tps = ticksPerSecond;
        }

        /// <summary>Index of the wave a tick belongs to (the last wave that started at or before it), or -1 before the first.</summary>
        private int WaveOf(int tick)
        {
            // Result. Range: -1 to wave count - 1.
            int found = -1;
            for (int i = 0; i < _waves.Count; i++)
            {
                if (_waves[i] <= tick)
                {
                    found = i;
                }
            }
            return found;
        }

        /// <summary>End of a wave's period: the next wave's start, or past the last observed tick for the last wave. Unit: ticks.</summary>
        private int PeriodEnd(int wave)
        {
            return wave + 1 < _waves.Count ? _waves[wave + 1] : int.MaxValue;
        }

        /// <summary>Squared centre distance between two points. Unit: tiles squared.</summary>
        private static double Dist2(double ax, double ay, double bx, double by)
        {
            return (ax - bx) * (ax - bx) + (ay - by) * (ay - by);
        }

        /// <summary>Tells the observer one command the AI submitted in the think before the next step.</summary>
        /// <param name="command">The reduced command; Tick is the think tick.</param>
        public void OnCommand(RaidCommandView command)
        {
            if (command.Kind == RaidCommandKind.BuildDefence)
            {
                _builds.Add(command);
                return;
            }
            // Worker's last known assignment and its record, when it is an exposed worker.
            if (!_workerRec.TryGetValue(command.Worker, out Rec? record) || !record.Exposed.TryGetValue(command.Worker, out int exposedAt) || command.Tick < exposedAt)
            {
                return;
            }
            // True when the order sends the worker away: any move, or a gather order for another field than the one it had.
            bool away = command.Kind == RaidCommandKind.Move
                || (_prevWorkers.TryGetValue(command.Worker, out RaidWorkerView? before) && command.Field != before.Field);
            if (away)
            {
                if (!record.Evacuated.ContainsKey(command.Worker))
                {
                    record.Evacuated[command.Worker] = command.Tick;
                }
                record.FirstEvac = record.FirstEvac < 0 ? command.Tick : Math.Min(record.FirstEvac, command.Tick);
            }
        }

        /// <summary>Takes one stepped tick.</summary>
        /// <param name="frame">The state and events after the step.</param>
        public void Observe(RaidFrame frame)
        {
            // Tick just stepped and its wave.
            int tick = frame.Tick;
            _last = tick;
            int wave = WaveOf(tick);
            foreach (RaidDropOffView depot in frame.DropOffs)
            {
                _depots[depot.Id] = new KeyValuePair<double, double>(depot.X, depot.Y);
            }
            foreach (RaidDefenceView view in frame.Defences)
            {
                if (!_defs.TryGetValue(view.Id, out DefTrack? track))
                {
                    track = new DefTrack { Id = view.Id, X = view.X, Y = view.Y, Radius = view.Radius, Range = view.Range, Armed = view.Armed, Layers = view.TargetLayers, FoundationTick = tick };
                    _defs[view.Id] = track;
                }
                if (view.Complete && track.CompleteTick < 0)
                {
                    track.CompleteTick = tick;
                }
            }
            foreach (RaidDeposit deposit in frame.Deposits)
            {
                _deposits.Add(deposit);
            }
            // Workers that died this step, and depots lost this step.
            SortedSet<int> dead = new SortedSet<int>(frame.Gone);
            foreach (int id in dead)
            {
                if (_depots.ContainsKey(id) && !_lost.ContainsKey(id))
                {
                    _lost[id] = tick;
                }
                if (_prevWorkers.ContainsKey(id) && wave >= 0 && tick <= _waves[wave] + _window)
                {
                    _windowKills[wave] = (_windowKills.TryGetValue(wave, out int kills) ? kills : 0) + 1;
                }
            }
            if (wave >= 0)
            {
                Expose(frame, wave, dead);
                Watch(frame, wave);
            }
            foreach (int id in dead)
            {
                // A worker that died in its record's wave period counts as killed (credited after Expose, so a worker exposed and killed in one step counts).
                if (_workerRec.TryGetValue(id, out Rec? owner) && tick < PeriodEnd(owner.Wave))
                {
                    if (owner.Killed.Add(id))
                    {
                        owner.DeathTicks.Add(tick);
                    }
                }
            }
            _prevWorkers = new SortedDictionary<int, RaidWorkerView>();
            foreach (RaidWorkerView worker in frame.Workers)
            {
                _prevWorkers[worker.Id] = worker;
                if (worker.Field >= 0)
                {
                    _lastGather[worker.Id] = new KeyValuePair<double, double>(worker.X, worker.Y);
                }
            }
            _prevDropOffs = frame.DropOffs;
        }

        /// <summary>Finds newly exposed workers, resolves their depot and files them in their (wave, depot) record.</summary>
        private void Expose(RaidFrame frame, int wave, SortedSet<int> dead)
        {
            // Workers to test: the living ones, and workers hit this step (a worker killed this step is only in the previous frame).
            SortedDictionary<int, RaidWorkerView> candidates = new SortedDictionary<int, RaidWorkerView>();
            foreach (RaidWorkerView worker in frame.Workers)
            {
                candidates[worker.Id] = worker;
            }
            // Workers hit this step.
            SortedSet<int> hit = new SortedSet<int>();
            foreach (RaidPair pair in frame.Hits)
            {
                hit.Add(pair.Target);
                if (!candidates.ContainsKey(pair.Target) && _prevWorkers.TryGetValue(pair.Target, out RaidWorkerView? gone))
                {
                    candidates[pair.Target] = gone;
                }
            }
            foreach (KeyValuePair<int, RaidWorkerView> pair in candidates)
            {
                RaidWorkerView worker = pair.Value;
                if (_workerRec.TryGetValue(worker.Id, out Rec? known) && known.Wave == wave)
                {
                    continue;
                }
                // True when the worker stands inside an armed enemy's reach, or was hit this step.
                bool exposed = hit.Contains(worker.Id);
                // True when an armed enemy in reach of the worker is visible to the AI's team.
                bool seen = false;
                foreach (RaidEnemyView enemy in frame.Enemies)
                {
                    // Reach from the enemy's centre to the worker's centre. Unit: tiles.
                    double reach = enemy.Range + enemy.Radius + worker.Radius;
                    bool inReach = enemy.Armed && Dist2(enemy.X, enemy.Y, worker.X, worker.Y) <= reach * reach;
                    exposed |= inReach;
                    seen |= inReach && enemy.Visible;
                }
                if (!exposed)
                {
                    continue;
                }
                // Candidate depots: complete drop-offs now, and the ones that fell this very step.
                List<RaidDropOffView> depots = new List<RaidDropOffView>(frame.DropOffs);
                foreach (RaidDropOffView old in _prevDropOffs)
                {
                    if (dead.Contains(old.Id))
                    {
                        depots.Add(old);
                    }
                }
                // A worker the AI already re-tasked (no field now) is resolved from where it last had one.
                bool fromHistory = worker.Field < 0 && _lastGather.ContainsKey(worker.Id);
                RaidWorkerView basis = worker;
                if (fromHistory)
                {
                    basis = new RaidWorkerView { Id = worker.Id, X = _lastGather[worker.Id].Key, Y = _lastGather[worker.Id].Value, Radius = worker.Radius, Field = 0 };
                }
                Rec record = FileRecord(wave, Resolve(basis, depots, out int depotId), depotId, frame.Tick);
                if (record.Exposed.Count == 0)
                {
                    record.SeenAtExposure = seen;
                }
                record.Exposed[worker.Id] = frame.Tick;
                _workerRec[worker.Id] = record;
                record.FromHistory += fromHistory && record.Depot >= 0 ? 1 : 0;
                if (worker.Building)
                {
                    record.Building++;
                }
                else if (worker.Idle)
                {
                    record.Idle++;
                }
                else
                {
                    record.Busy++;
                }
            }
            foreach (Rec record in _records)
            {
                if (record.Exposure >= 0 && frame.Tick >= record.Exposure && frame.Tick <= record.Exposure + _window)
                {
                    foreach (RaidWorkerView worker in frame.Workers)
                    {
                        record.IdleWorkerTicks += worker.Idle && record.Exposed.ContainsKey(worker.Id) ? 1 : 0;
                    }
                }
            }
        }

        /// <summary>The record for a wave and key, created on first use at <paramref name="tick"/>.</summary>
        private Rec FileRecord(int wave, string key, int depotId, int tick)
        {
            string lookup = wave.ToString(CultureInfo.InvariantCulture) + "|" + key;
            if (!_byKey.TryGetValue(lookup, out Rec? record))
            {
                record = new Rec { Wave = wave, Key = key, Depot = depotId, Exposure = tick };
                if (depotId >= 0)
                {
                    record.X = _depots[depotId].Key;
                    record.Y = _depots[depotId].Value;
                }
                _byKey[lookup] = record;
                _records.Add(record);
            }
            return record;
        }

        /// <summary>
        /// The key of a worker's depot: the entity ID of the complete drop-off nearest to it (the simulation's own rule, ties to the lowest ID) when the worker has a field assignment
        /// (the caller passes the position of its last assignment for a worker the AI has already re-tasked); <see cref="NoAssignment"/> when it has none or there is no drop-off; <see cref="Ambiguous"/> when the two nearest are at the same distance.
        /// </summary>
        private static string Resolve(RaidWorkerView worker, List<RaidDropOffView> depots, out int depotId)
        {
            depotId = -1;
            if (worker.Field < 0 || depots.Count == 0)
            {
                return NoAssignment;
            }
            // Nearest and second nearest squared distance. Unit: tiles squared.
            double best = double.MaxValue;
            double second = double.MaxValue;
            foreach (RaidDropOffView depot in depots)
            {
                double d = Dist2(depot.X, depot.Y, worker.X, worker.Y);
                if (d < best)
                {
                    second = best;
                    best = d;
                    depotId = depot.Id;
                }
                else if (d < second)
                {
                    second = d;
                }
            }
            if (second - best <= 1e-9)
            {
                depotId = -1;
                return Ambiguous;
            }
            return depotId.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Per-step watches that are keyed by wave: raider layers, first sight of raiders near a depot, defence eligibility and shots.</summary>
        private void Watch(RaidFrame frame, int wave)
        {
            // Layers of armed enemies in this wave.
            int layers = _waveLayers.TryGetValue(wave, out int seen) ? seen : 0;
            foreach (RaidEnemyView enemy in frame.Enemies)
            {
                layers |= enemy.Armed ? 1 << enemy.Layer : 0;
            }
            _waveLayers[wave] = layers;
            if (!_visibleAnywhere.ContainsKey(wave))
            {
                foreach (RaidEnemyView enemy in frame.Enemies)
                {
                    if (enemy.Armed && enemy.Visible)
                    {
                        _visibleAnywhere[wave] = frame.Tick;
                        break;
                    }
                }
            }
            foreach (RaidDropOffView depot in frame.DropOffs)
            {
                string key = wave.ToString(CultureInfo.InvariantCulture) + "|" + depot.Id.ToString(CultureInfo.InvariantCulture);
                if (_visible.ContainsKey(key))
                {
                    continue;
                }
                foreach (RaidEnemyView enemy in frame.Enemies)
                {
                    if (enemy.Armed && enemy.Visible && Dist2(enemy.X, enemy.Y, depot.X, depot.Y) <= _radius * _radius)
                    {
                        _visible[key] = frame.Tick;
                        break;
                    }
                }
            }
            foreach (RaidDefenceView view in frame.Defences)
            {
                string key = wave.ToString(CultureInfo.InvariantCulture) + "|" + view.Id.ToString(CultureInfo.InvariantCulture);
                if (!view.Complete || !view.Armed)
                {
                    continue;
                }
                if (!_eligible.ContainsKey(key))
                {
                    foreach (RaidEnemyView enemy in frame.Enemies)
                    {
                        // Reach from the defence's centre to the enemy's centre. Unit: tiles.
                        double reach = view.Range + view.Radius + enemy.Radius;
                        if ((view.TargetLayers & (1 << enemy.Layer)) != 0 && Dist2(view.X, view.Y, enemy.X, enemy.Y) <= reach * reach)
                        {
                            _eligible[key] = frame.Tick;
                            break;
                        }
                    }
                }
                if (!_shot.ContainsKey(key))
                {
                    foreach (RaidPair shot in frame.Shots)
                    {
                        if (shot.Attacker == view.Id)
                        {
                            _shot[key] = frame.Tick;
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>True when the defence stands within the radius of the record's depot (never true for an unresolved depot).</summary>
        private bool Covers(Rec record, DefTrack defence)
        {
            return record.Depot >= 0 && Dist2(defence.X, defence.Y, record.X, record.Y) <= _radius * _radius;
        }

        /// <summary>True when <paramref name="tick"/> is at or before the loss of the record's depot (always true while it stands).</summary>
        private bool BeforeLoss(Rec record, int tick)
        {
            return !_lost.TryGetValue(record.Depot, out int lost) || tick <= lost;
        }

        /// <summary>Number of the record's covering defences completed by <paramref name="tick"/> and before the depot's loss; with <paramref name="engaging"/> only those that can target a layer the wave's raiders used.</summary>
        private int CompletedBy(Rec record, int tick, bool engaging)
        {
            // Count. Unit: defences. Range: 0 upward.
            int count = 0;
            int layers = _waveLayers.TryGetValue(record.Wave, out int seen) ? seen : 0;
            foreach (DefTrack defence in _defs.Values)
            {
                if (!Covers(record, defence) || defence.CompleteTick < 0 || defence.CompleteTick > tick || !BeforeLoss(record, defence.CompleteTick))
                {
                    continue;
                }
                count += !engaging || (defence.Armed && (defence.Layers & layers) != 0) ? 1 : 0;
            }
            return count;
        }

        /// <summary>
        /// The completed-coverage verdict: the record with the earliest first exposure among those whose depot could be resolved (the original threatened depot) had a completed defence that can
        /// target the raiders' layers by the check's deadline and before the depot's loss. Records with no resolved depot (builders and idle workers have no drop-off assignment) are skipped and
        /// counted in <see cref="SkippedUnresolved"/>; with none resolved at all the verdict is unavailable ("depot_unresolved"), with no exposure at all "no_exposure".
        /// </summary>
        public CoverageVerdict Coverage()
        {
            // The earliest resolved record (ties: created first), and the unresolved records that were skipped.
            Rec? first = null;
            SkippedUnresolved = 0;
            foreach (Rec record in _records)
            {
                if (record.Depot < 0)
                {
                    SkippedUnresolved++;
                }
                else if (first == null || record.Exposure < first.Exposure)
                {
                    first = record;
                }
            }
            if (_records.Count == 0)
            {
                return new CoverageVerdict(null, "no_exposure");
            }
            if (first == null)
            {
                return new CoverageVerdict(null, "depot_unresolved");
            }
            bool covered = CompletedBy(first, Math.Min(_deadline, _last), true) > 0;
            return new CoverageVerdict(covered, covered ? "covered" : "not_covered");
        }

        /// <summary>Records skipped by the last <see cref="Coverage"/> call because their depot was ambiguous or unassigned. Unit: records. Range: 0 upward.</summary>
        public int SkippedUnresolved { get; private set; }

        /// <summary>Seconds with two decimals.</summary>
        private string Sec(int ticks)
        {
            return ((double)ticks / _tps).ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>A time member: {tick, s, after_exposure_s} or {"unavailable": reason} when the tick is negative.</summary>
        private string Occasion(int tick, int exposure, string reason)
        {
            if (tick < 0)
            {
                return "{\"unavailable\":\"" + reason + "\"}";
            }
            return "{\"tick\":" + tick.ToString(CultureInfo.InvariantCulture) + ",\"s\":" + Sec(tick) + ",\"after_exposure_s\":" + Sec(tick - exposure) + "}";
        }

        /// <summary>Common deposited in [from, to). Unit: common resource.</summary>
        private int Income(int from, int to)
        {
            int sum = 0;
            foreach (RaidDeposit deposit in _deposits)
            {
                sum += deposit.Tick >= from && deposit.Tick < to ? deposit.Amount : 0;
            }
            return sum;
        }

        /// <summary>An integer in invariant culture.</summary>
        private static string I(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The finished observation as one JSON object (no newline).</summary>
        public string ToJson()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"version\":1,\"depot_rule\":\"nearest complete own drop-off to a worker with a field assignment at first exposure, else to where it last had one\",\"last_tick\":").Append(I(_last));
            CoverageVerdict verdict = Coverage();
            sb.Append(",\"completed_coverage\":{\"passed\":").Append(verdict.Passed == null ? "null" : verdict.Passed.Value ? "true" : "false")
                .Append(",\"reason\":\"").Append(verdict.Reason).Append("\",\"unresolved_records_skipped\":").Append(I(SkippedUnresolved)).Append(",\"by_tick\":").Append(I(_deadline)).Append(",\"radius_tiles\":").Append(_radius.ToString("0.##", CultureInfo.InvariantCulture)).Append("}");
            sb.Append(",\"waves\":[");
            for (int w = 0; w < _waves.Count; w++)
            {
                int start = _waves[w];
                sb.Append(w == 0 ? "" : ",").Append("{\"wave\":").Append(I(w)).Append(",\"start_tick\":").Append(I(start))
                    .Append(",\"workers_killed_in_window\":").Append(I(_windowKills.TryGetValue(w, out int kills) ? kills : 0))
                    .Append(",\"income_before\":").Append(I(Income(start - _income, start))).Append(",\"income_window\":").Append(I(Income(start, start + _income)))
                    .Append(",\"income_after\":").Append(I(Income(start + _income, start + 2 * _income)))
                    .Append(",\"income_after_covered_s\":").Append(Sec(Math.Max(0, Math.Min(_income, _last + 1 - (start + _income))))).Append('}');
            }
            sb.Append("],\"raids\":[");
            for (int r = 0; r < _records.Count; r++)
            {
                sb.Append(r == 0 ? "" : ",");
                AppendRecord(sb, _records[r]);
            }
            return sb.Append("]}").ToString();
        }

        /// <summary>Writes one record.</summary>
        private void AppendRecord(StringBuilder sb, Rec record)
        {
            // Exposure tick, end of the wave's period, and the wave|depot lookup keys.
            int exposure = record.Exposure;
            int end = Math.Min(PeriodEnd(record.Wave), _last + 1);
            string depotKey = I(record.Wave) + "|" + I(record.Depot);
            bool resolved = record.Depot >= 0;
            int lostTick = resolved && _lost.TryGetValue(record.Depot, out int lostAt) ? lostAt : -1;
            sb.Append("{\"wave\":").Append(I(record.Wave)).Append(",\"depot\":\"").Append(record.Key).Append("\",\"depot_id\":").Append(resolved ? I(record.Depot) : "null")
                .Append(",\"depot_status\":\"").Append(resolved ? "resolved" : record.Key).Append("\",\"depot_x\":").Append(resolved ? record.X.ToString("0.00", CultureInfo.InvariantCulture) : "null")
                .Append(",\"depot_y\":").Append(resolved ? record.Y.ToString("0.00", CultureInfo.InvariantCulture) : "null")
                .Append(",\"first_exposure\":{\"tick\":").Append(I(exposure)).Append(",\"s\":").Append(Sec(exposure)).Append('}');
            sb.Append(",\"depot_lost\":").Append(Occasion(lostTick, exposure, resolved ? "depot_stood" : "depot_unresolved"));
            sb.Append(",\"visible_to_ai_at_exposure\":").Append(record.SeenAtExposure ? "true" : "false");
            sb.Append(",\"first_visible_anywhere\":").Append(Occasion(_visibleAnywhere.TryGetValue(record.Wave, out int anywhere) ? anywhere : -1, exposure, "never_visible"));
            sb.Append(",\"first_visible\":").Append(Occasion(resolved && _visible.TryGetValue(depotKey, out int vis) ? vis : -1, exposure, resolved ? "never_visible" : "depot_unresolved"));
            // Covering defences and the first build order for them.
            int firstOrder = -1;
            int firstFoundation = -1;
            int firstCompletion = -1;
            int firstEligible = -1;
            int firstShot = -1;
            StringBuilder defences = new StringBuilder();
            // Think ticks of every build order for a defence within the radius, before the depot's loss.
            List<int> orders = new List<int>();
            if (resolved)
            {
                foreach (RaidCommandView build in _builds)
                {
                    if (Dist2(build.X, build.Y, record.X, record.Y) <= _radius * _radius && BeforeLoss(record, build.Tick))
                    {
                        orders.Add(build.Tick);
                        firstOrder = firstOrder < 0 ? build.Tick : Math.Min(firstOrder, build.Tick);
                    }
                }
                int layers = _waveLayers.TryGetValue(record.Wave, out int seen) ? seen : 0;
                foreach (DefTrack defence in _defs.Values)
                {
                    if (!Covers(record, defence) || !BeforeLoss(record, defence.FoundationTick))
                    {
                        continue;
                    }
                    firstFoundation = firstFoundation < 0 ? defence.FoundationTick : Math.Min(firstFoundation, defence.FoundationTick);
                    bool counted = defence.CompleteTick >= 0 && BeforeLoss(record, defence.CompleteTick);
                    if (counted)
                    {
                        firstCompletion = firstCompletion < 0 ? defence.CompleteTick : Math.Min(firstCompletion, defence.CompleteTick);
                        string key = I(record.Wave) + "|" + I(defence.Id);
                        if (_eligible.TryGetValue(key, out int eligible) && eligible < end && BeforeLoss(record, eligible))
                        {
                            firstEligible = firstEligible < 0 ? eligible : Math.Min(firstEligible, eligible);
                        }
                        if (_shot.TryGetValue(key, out int shot) && shot < end && BeforeLoss(record, shot))
                        {
                            firstShot = firstShot < 0 ? shot : Math.Min(firstShot, shot);
                        }
                    }
                    defences.Append(defences.Length == 0 ? "" : ",").Append("{\"id\":").Append(I(defence.Id)).Append(",\"foundation_tick\":").Append(I(defence.FoundationTick))
                        .Append(",\"completed_tick\":").Append(counted ? I(defence.CompleteTick) : "null").Append(",\"can_engage\":").Append(defence.Armed && (defence.Layers & layers) != 0 ? "true" : "false").Append('}');
                }
            }
            string none = resolved ? "none_placed" : "depot_unresolved";
            sb.Append(",\"first_build_order\":").Append(Occasion(firstOrder, exposure, none));
            sb.Append(",\"build_order_ticks\":[").Append(string.Join(",", orders.Select(I))).Append(']');
            sb.Append(",\"first_foundation\":").Append(Occasion(firstFoundation, exposure, none));
            sb.Append(",\"first_completion\":").Append(Occasion(firstCompletion, exposure, resolved ? (firstFoundation >= 0 ? "never_completed" : "none_placed") : "depot_unresolved"));
            sb.Append(",\"first_eligible_target\":").Append(Occasion(firstEligible, exposure, resolved ? (firstCompletion >= 0 ? "no_target_arose" : "no_completed_defence") : "depot_unresolved"));
            sb.Append(",\"first_defensive_shot\":").Append(Occasion(firstShot, exposure, resolved ? (firstCompletion >= 0 ? "no_shot_fired" : "no_completed_defence") : "depot_unresolved"));
            sb.Append(",\"first_evacuation_order\":").Append(Occasion(record.FirstEvac, exposure, "none_ordered"));
            // Deposits at the depot after the exposure: the first, and the longest gap from exposure to the period's end.
            int firstDeposit = -1;
            int previous = exposure;
            int gap = 0;
            if (resolved)
            {
                foreach (RaidDeposit deposit in _deposits)
                {
                    if (deposit.DropOff != record.Depot || deposit.Tick <= exposure || deposit.Tick >= end)
                    {
                        continue;
                    }
                    firstDeposit = firstDeposit < 0 ? deposit.Tick : firstDeposit;
                    gap = Math.Max(gap, deposit.Tick - previous);
                    previous = deposit.Tick;
                }
                gap = Math.Max(gap, end - previous);
            }
            // First deposit (any drop-off) by a worker of this record after its own evacuation order: the time from "ordered away" to "carrying money home again".
            int afterEvac = -1;
            foreach (RaidDeposit deposit in _deposits)
            {
                if (record.Evacuated.TryGetValue(deposit.Worker, out int ordered) && deposit.Tick > ordered && (afterEvac < 0 || deposit.Tick < afterEvac))
                {
                    afterEvac = deposit.Tick;
                }
            }
            sb.Append(",\"first_deposit_by_evacuated_worker\":").Append(Occasion(afterEvac, exposure, record.Evacuated.Count == 0 ? "no_worker_evacuated" : "none_deposited"));
            sb.Append(",\"first_resumed_deposit\":").Append(Occasion(firstDeposit, exposure, resolved ? (lostTick >= 0 ? "depot_lost" : "no_deposit_in_period") : "depot_unresolved"));
            sb.Append(",\"longest_deposit_gap_s\":");
            sb.Append(resolved ? Sec(gap) : "\"depot_unresolved\"");
            sb.Append(",\"workers\":{\"exposed\":").Append(I(record.Exposed.Count)).Append(",\"killed\":").Append(I(record.Killed.Count)).Append(",\"killed_ticks\":[").Append(string.Join(",", record.DeathTicks.Select(I))).Append(']').Append(",\"building\":").Append(I(record.Building))
                .Append(",\"assignment_from_history\":").Append(I(record.FromHistory)).Append(",\"idle\":").Append(I(record.Idle)).Append(",\"gathering_or_carrying\":").Append(I(record.Busy)).Append(",\"evacuated\":").Append(I(record.Evacuated.Count))
                .Append(",\"idle_worker_seconds_in_window\":").Append(Sec((int)record.IdleWorkerTicks)).Append('}');
            sb.Append(",\"coverage\":");
            if (resolved)
            {
                sb.Append("{\"completed_in_radius_at_exposure\":").Append(I(CompletedBy(record, exposure, false))).Append(",\"completed_engaging_at_exposure\":").Append(I(CompletedBy(record, exposure, true)))
                    .Append(",\"completed_in_radius_at_deadline\":").Append(I(CompletedBy(record, Math.Min(_deadline, _last), false))).Append(",\"completed_engaging_at_deadline\":").Append(I(CompletedBy(record, Math.Min(_deadline, _last), true)))
                    .Append(",\"completed_engaging_at_period_end\":").Append(I(CompletedBy(record, end - 1, true))).Append(",\"defences\":[").Append(defences).Append("]}");
            }
            else
            {
                sb.Append("{\"unavailable\":\"depot_unresolved\"}");
            }
            sb.Append('}');
        }
    }
}
