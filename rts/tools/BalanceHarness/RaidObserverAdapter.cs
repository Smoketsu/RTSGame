// rts/tools/BalanceHarness/RaidObserverAdapter.cs
// Connects the raid observation (RaidObservation.cs, --raid-observe) to a running simulation: <see cref="Capture"/> turns the state and events after one Simulation.Step into a
// <see cref="RaidFrame"/>, and <see cref="ObservingController"/> wraps the AI's controller so every command it submits is shown to the observer and then forwarded unchanged.
// Read only: nothing here submits, steps or writes to the simulation, so the final state hash is the same with the observation on or off. Harness-only (doubles are tiles).
// Part of Rts.Tools.BalanceHarness.
using System.Collections.Generic;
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
    /// <summary>Builds observer frames from a simulation and reduces commands.</summary>
    public static class RaidObserverAdapter
    {
        /// <summary>Slot of the AI under test. Range: 0.</summary>
        private const int UnderTestSlot = 0;

        /// <summary>Creates the observer of a raid scenario from its check parameters and raid_trace.json's income window (the same windows RaidTrace uses).</summary>
        /// <param name="test">A "raid" scenario entry.</param>
        /// <param name="dataDirectory">The data folder holding scripts/ai_eval/raid_trace.json.</param>
        /// <param name="ticksPerSecond">Tick rate of the simulation. Unit: ticks per second. Range: 1 to 1000.</param>
        public static RaidObserver Create(ResponseTest test, string dataDirectory, int ticksPerSecond)
        {
            // Settings file of the raid trace; only its income window is read here.
            string path = System.IO.Path.Combine(dataDirectory, ResponseRunner.ScriptFolder, "raid_trace.json");
            if (!System.IO.File.Exists(path))
            {
                throw new HarnessException("raid trace settings not found: " + path);
            }
            // Income window of each of the three windows around a wave. Unit: seconds. Range: 1 to 600.
            int incomeSeconds = JsonReader.Parse(System.IO.File.ReadAllText(path), "scripts/ai_eval/raid_trace.json").RequireInt("income_window_seconds", 1, 600);
            // Wave start ticks. Unit: ticks.
            List<int> waves = new List<int>();
            foreach (int second in test.Waves)
            {
                waves.Add(second * ticksPerSecond);
            }
            return new RaidObserver(waves, (int)test.Number("window_seconds") * ticksPerSecond, test.Number("defence_radius_tiles"), (int)test.Number("defence_by_seconds") * ticksPerSecond,
                incomeSeconds * ticksPerSecond, ticksPerSecond);
        }

        /// <summary>The frame of the tick that was just stepped (call right after Simulation.Step).</summary>
        /// <param name="sim">The simulation after the step.</param>
        /// <param name="team">Team of the AI under test; its vision decides what counts as visible.</param>
        public static RaidFrame Capture(Simulation sim, TeamId team)
        {
            // The frame being filled; the stepped tick is the clock minus one.
            RaidFrame frame = new RaidFrame { Tick = sim.Clock.Tick - 1 };
            foreach (Unit unit in sim.Units.All)
            {
                // Position of the unit. Unit: tiles.
                double x = HarnessStats.ToDouble(unit.Position.X);
                double y = HarnessStats.ToDouble(unit.Position.Y);
                // Body radius of the unit. Unit: tiles.
                double radius = HarnessStats.ToDouble(unit.Definition.Radius);
                // Weapon reach, 0 when unarmed. Unit: tiles.
                double range = unit.Definition.Weapon == null ? 0 : HarnessStats.ToDouble(unit.Definition.Weapon.RangeTiles);
                if (unit.Owner.IsValid && unit.Owner.Value == UnderTestSlot)
                {
                    if (EconomyRules.IsDropOff(unit))
                    {
                        frame.DropOffs.Add(new RaidDropOffView { Id = (int)unit.Id.Value, X = x, Y = y });
                    }
                    if (unit.Definition.Economy.IsStaticDefence)
                    {
                        // Bit mask of the layers the weapon can target.
                        int layers = 0;
                        if (unit.Definition.Weapon != null)
                        {
                            foreach (MovementLayer layer in new[] { MovementLayer.Ground, MovementLayer.Water, MovementLayer.Air })
                            {
                                layers |= unit.Definition.Weapon.CanTarget(layer) ? 1 << (int)layer : 0;
                            }
                        }
                        frame.Defences.Add(new RaidDefenceView
                        {
                            Id = (int)unit.Id.Value, X = x, Y = y, Radius = radius, Range = range, Complete = !unit.IsUnderConstruction,
                            Armed = unit.Definition.Weapon != null, TargetLayers = layers,
                        });
                    }
                    else if (unit.Definition.Economy.CanGather && unit.Definition.Hq == null)
                    {
                        frame.Workers.Add(new RaidWorkerView
                        {
                            Id = (int)unit.Id.Value, X = x, Y = y, Radius = radius, Field = unit.GatherFieldIndex,
                            Idle = unit.GatherState == GatherState.Idle && unit.BuildState == BuildOrderState.None,
                            Building = unit.BuildState != BuildOrderState.None,
                        });
                    }
                }
                else if (unit.Owner.IsValid && sim.Players.TeamOf(unit.Owner) != team && FightSettings.IsArmy(unit.Definition))
                {
                    frame.Enemies.Add(new RaidEnemyView
                    {
                        Id = (int)unit.Id.Value, X = x, Y = y, Radius = radius, Range = range, Layer = (int)unit.EffectiveLayer, Armed = unit.Definition.Weapon != null,
                        Visible = sim.Vision.IsUnitVisibleTo(team, unit),
                    });
                }
            }
            foreach (SimEvent simEvent in sim.Events.Current)
            {
                if (simEvent is UnitKilledEvent killed)
                {
                    frame.Gone.Add((int)killed.Victim.Value);
                }
                else if (simEvent is UnitRemovedEvent removed)
                {
                    frame.Gone.Add((int)removed.Unit.Value);
                }
                else if (simEvent is UnitDamagedEvent damaged)
                {
                    frame.Hits.Add(new RaidPair((int)damaged.Attacker.Value, (int)damaged.Target.Value));
                }
                else if (simEvent is ShotFiredEvent shot)
                {
                    frame.Shots.Add(new RaidPair((int)shot.Attacker.Value, (int)shot.Target.Value));
                }
                else if (simEvent is ResourceDepositedEvent deposit && deposit.Owner.Value == UnderTestSlot && deposit.Resource == ResourceKind.Common)
                {
                    frame.Deposits.Add(new RaidDeposit(deposit.Tick, (int)deposit.Worker.Value, (int)deposit.DropOff.Value, deposit.Amount));
                }
            }
            return frame;
        }

        /// <summary>Reduces a command to the observer's view, or null when the observer does not care about it.</summary>
        /// <param name="command">The command the AI submitted.</param>
        /// <param name="thinkTick">The tick of the step that follows the think. Unit: ticks.</param>
        /// <param name="data">The data set (to tell a static defence from another structure).</param>
        public static RaidCommandView? Reduce(Command command, int thinkTick, DataSet data)
        {
            if (command is MoveUnitCommand move)
            {
                return new RaidCommandView { Tick = thinkTick, Kind = RaidCommandKind.Move, Worker = (int)move.Unit.Value };
            }
            if (command is GatherCommand gather)
            {
                return new RaidCommandView { Tick = thinkTick, Kind = RaidCommandKind.Gather, Worker = (int)gather.Unit.Value, Field = gather.FieldIndex };
            }
            if (command is BuildStructureCommand build && data.Content.Units.TryGetValue(build.DefinitionId, out UnitDefinition? definition) && definition.Economy.IsStaticDefence)
            {
                // The tile's centre is close enough to the structure's centre for a radius test of several tiles.
                return new RaidCommandView { Tick = thinkTick, Kind = RaidCommandKind.BuildDefence, Worker = (int)build.Worker.Value, X = build.TileX + 0.5, Y = build.TileY + 0.5 };
            }
            return null;
        }
    }

    /// <summary>Wraps a controller so every command it submits is also shown to a <see cref="RaidObserver"/>; the command itself goes on unchanged.</summary>
    public sealed class ObservingController : IPlayerController
    {
        /// <summary>The controller that does the thinking.</summary>
        private readonly IPlayerController _inner;

        /// <summary>The observer told about each command.</summary>
        private readonly RaidObserver _observer;

        /// <summary>The data set used to classify build orders.</summary>
        private readonly DataSet _data;

        /// <summary>Last tick the host stepped, set by <see cref="TickStepped"/>. Unit: ticks. Range: -1 before the first step.</summary>
        private int _lastTick = -1;

        /// <summary>Wraps <paramref name="inner"/>.</summary>
        /// <param name="inner">The controller to wrap. Range: not null.</param>
        /// <param name="observer">The observer to tell. Range: not null.</param>
        /// <param name="data">The loaded data set. Range: not null.</param>
        public ObservingController(IPlayerController inner, RaidObserver observer, DataSet data)
        {
            _inner = inner;
            _observer = observer;
            _data = data;
        }

        /// <summary>The player slot the wrapped controller plays.</summary>
        public PlayerId Player => _inner.Player;

        /// <summary>Records the tick the host just stepped, so a command in the next think is stamped with the tick after it.</summary>
        /// <param name="tick">The stepped tick. Unit: ticks. Range: 0 upward.</param>
        public void TickStepped(int tick)
        {
            _lastTick = tick;
        }

        /// <summary>Forwards to the wrapped controller.</summary>
        /// <param name="sim">The started simulation.</param>
        public void OnMatchStart(Simulation sim)
        {
            _inner.OnMatchStart(sim);
        }

        /// <summary>Lets the wrapped controller think, with a sink that shows each command to the observer and then forwards it.</summary>
        /// <param name="sim">The simulation between steps.</param>
        /// <param name="sink">The host's sink, which still receives every command.</param>
        public void Think(Simulation sim, ICommandSink sink)
        {
            _inner.Think(sim, new Sink(sink, this));
        }

        /// <summary>A sink that forwards to another sink and shows each command to the observer.</summary>
        private sealed class Sink : ICommandSink
        {
            /// <summary>The host's sink that submits to the simulation.</summary>
            private readonly ICommandSink _forward;

            /// <summary>The owning controller.</summary>
            private readonly ObservingController _owner;

            /// <summary>Creates the sink.</summary>
            /// <param name="forward">Sink that actually submits. Range: not null.</param>
            /// <param name="owner">Controller that holds the observer. Range: not null.</param>
            public Sink(ICommandSink forward, ObservingController owner)
            {
                _forward = forward;
                _owner = owner;
            }

            /// <summary>Tick the controller must schedule for, as reported by the host's sink. Unit: ticks.</summary>
            public int ScheduleTick => _forward.ScheduleTick;

            /// <summary>Shows the command to the observer, then submits it through the host's sink.</summary>
            /// <param name="command">The command; not null.</param>
            public void Submit(Command command)
            {
                RaidCommandView? view = RaidObserverAdapter.Reduce(command, _owner._lastTick + 1, _owner._data);
                if (view != null)
                {
                    _owner._observer.OnCommand(view);
                }
                _forward.Submit(command);
            }
        }
    }
}
