// rts/tools/BalanceHarness/WaveMetricsCollector.cs
// Collects the wave metrics (spec: rts/docs/specs/ai_water_wave.md section 3.2, --wave-observe) while a game runs: SummaryObserver calls Begin once, Observe after every step and Results at the end.
// Read-only, like ProductionMetricsCollector: it reads the events of a step and the simulation after it, and builds AiWorldView objects (a read of the simulation) once per game second for each slot that has a caster;
// it never submits a command or steps the simulation, so the state hash and play signature are the same with and without it. It sees every unit (the harness is omniscient), which never reaches a controller.
// A WaveCastEvent of step t is judged against the cache of the end of step t - 1 (commands apply before movement, so that cache is the state the simulation cast in). Tool-side only. Part of Rts.Tools.BalanceHarness.
using System;
using System.Collections.Generic;
using Rts.Ai;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Events;
using Rts.Sim.Factions.Water;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Units;

namespace Rts.Tools.BalanceHarness
{
    /// <summary>Gathers a <see cref="WaveMetrics"/> per player slot.</summary>
    public sealed class WaveMetricsCollector
    {
        /// <summary>What the cache keeps of one unit at the end of a step.</summary>
        private readonly struct Info
        {
            /// <summary>Tile index the unit stood on. Unit: tile index. Range: 0 to tile count - 1.</summary>
            public readonly int Tile;

            /// <summary>True when the tile held water of the unit's own team. Unit: boolean.</summary>
            public readonly bool Wet;

            /// <summary>Owning player. Range: a player of the match.</summary>
            public readonly PlayerId Owner;

            /// <summary>Team of the owner. Range: a team of the match.</summary>
            public readonly TeamId Team;

            /// <summary>True for an army unit (no footprint, no HQ, cannot gather, speed above 0). Unit: boolean.</summary>
            public readonly bool Army;

            /// <summary>True when the unit has a weapon. Unit: boolean.</summary>
            public readonly bool Armed;

            /// <summary>True when the unit moves on the air layer. Unit: boolean.</summary>
            public readonly bool Air;

            /// <summary>Supply of the unit. Unit: supply. Range: 0 upward.</summary>
            public readonly int Supply;

            /// <summary>Army value: common plus rare cost. Unit: resource units. Range: 0 upward.</summary>
            public readonly int Value;

            /// <summary>Bundles the values.</summary>
            public Info(int tile, bool wet, PlayerId owner, TeamId team, bool army, bool armed, bool air, int supply, int value)
            {
                Tile = tile;
                Wet = wet;
                Owner = owner;
                Team = team;
                Army = army;
                Armed = armed;
                Air = air;
                Supply = supply;
                Value = value;
            }
        }

        /// <summary>One cast being collected: its slot, caster, and the row that Results completes.</summary>
        private sealed class CastRecord
        {
            /// <summary>Player slot of the caster's owner. Range: 0 to 254.</summary>
            public byte Slot;

            /// <summary>The caster. Range: a unit of the match.</summary>
            public EntityId Caster;

            /// <summary>The row: tick, wet, strip_supply, strip_visible_supply, pushed_supply, survived, own_lost, enemy_lost; the last three are set by Results.</summary>
            public int[] Row = new int[WaveMetrics.CastColumns];
        }

        /// <summary>Everything accumulated for one slot.</summary>
        private sealed class SlotState
        {
            /// <summary>Opportunity seconds. Unit: seconds. Range: 0 upward.</summary>
            public int OpportunitySeconds;

            /// <summary>Opportunity seconds on own water. Unit: seconds. Range: 0 upward.</summary>
            public int OpportunitySecondsWet;

            /// <summary>Closed episodes. Unit: episodes. Range: 0 upward.</summary>
            public int Episodes;

            /// <summary>Closed episodes with a cast. Unit: episodes. Range: 0 upward.</summary>
            public int EpisodesWithCast;

            /// <summary>True while an episode is open. Unit: boolean.</summary>
            public bool InEpisode;

            /// <summary>Tick of the open episode's first sample. Unit: ticks. Range: 0 upward.</summary>
            public int EpisodeFirst;

            /// <summary>Tick of the open episode's latest sample. Unit: ticks. Range: 0 upward.</summary>
            public int EpisodeLast;

            /// <summary>Seconds with a caster alive. Unit: seconds. Range: 0 upward.</summary>
            public int CasterAliveSeconds;

            /// <summary>Contested seconds. Unit: seconds. Range: 0 upward.</summary>
            public int ContestedSeconds;

            /// <summary>Event ticks of the slot's casts, ascending. Unit: ticks. Range: 0 upward.</summary>
            public List<int> CastTicks { get; } = new List<int>();

            /// <summary>Rejected cast commands. Unit: commands. Range: 0 upward.</summary>
            public int Rejected;

            /// <summary>Damage dealt from own water. Unit: health points (Fix64).</summary>
            public Fix64 DamageOwnWater = Fix64.Zero;

            /// <summary>Damage dealt from dry ground. Unit: health points (Fix64).</summary>
            public Fix64 DamageDry = Fix64.Zero;

            /// <summary>Damage taken on own water. Unit: health points (Fix64).</summary>
            public Fix64 DamageTakenOwnWater = Fix64.Zero;

            /// <summary>Damage taken on dry ground. Unit: health points (Fix64).</summary>
            public Fix64 DamageTakenDry = Fix64.Zero;

            /// <summary>Army units lost as (tick, value) in event order. Unit: ticks, resource units.</summary>
            public List<KeyValuePair<int, int>> Losses { get; } = new List<KeyValuePair<int, int>>();
        }

        /// <summary>The settings of ai_eval.json.</summary>
        private readonly AiEvalSettings _settings;

        /// <summary>The slots by player number, ascending.</summary>
        private readonly SortedDictionary<byte, SlotState> _slots = new SortedDictionary<byte, SlotState>();

        /// <summary>Cache of the end of the step before the one being observed.</summary>
        private SortedDictionary<EntityId, Info> _prev = new SortedDictionary<EntityId, Info>();

        /// <summary>Cache of the end of the latest step.</summary>
        private SortedDictionary<EntityId, Info> _cur = new SortedDictionary<EntityId, Info>();

        /// <summary>Last known Info of every unit seen (kept after death so later events can be attributed).</summary>
        private readonly SortedDictionary<EntityId, Info> _known = new SortedDictionary<EntityId, Info>();

        /// <summary>The visible enemy units of each team at the end of the step before the one being observed (filled only while a caster lived). Index: team value.</summary>
        private HashSet<EntityId>[] _visiblePrev = Array.Empty<HashSet<EntityId>>();

        /// <summary>The visible enemy units of each team at the end of the latest step. Index: team value.</summary>
        private HashSet<EntityId>[] _visibleCur = Array.Empty<HashSet<EntityId>>();

        /// <summary>Death tick of every unit removed, by unit. Unit: ticks. Range: 0 upward.</summary>
        private readonly SortedDictionary<EntityId, int> _diedAt = new SortedDictionary<EntityId, int>();

        /// <summary>Every cast in event order.</summary>
        private readonly List<CastRecord> _casts = new List<CastRecord>();

        /// <summary>Ticks per second, set by <see cref="Begin"/>. Unit: ticks. Range: 1 upward.</summary>
        private int _tps = 1;

        /// <summary>Wave strip length and width, set by <see cref="Begin"/>. Unit: tiles. Range: 1 upward.</summary>
        private int _waveLength = 1;

        /// <summary>Wave strip width. Unit: tiles. Range: 1 to 9.</summary>
        private int _waveWidth = 1;

        /// <summary>Scratch list for the vision query.</summary>
        private readonly List<EntityId> _visibleScratch = new List<EntityId>();

        /// <summary>Creates a collector.</summary>
        /// <param name="settings">The parsed ai_eval.json.</param>
        public WaveMetricsCollector(AiEvalSettings settings)
        {
            _settings = settings;
        }

        /// <summary>Called once after the simulation started and before the first step.</summary>
        /// <param name="sim">The started simulation.</param>
        public void Begin(Simulation sim)
        {
            _tps = sim.Clock.SecondsToTicks(Fix64.One);
            _waveLength = sim.Tuning.Flood.WaveLengthTiles;
            _waveWidth = sim.Tuning.Flood.WaveWidthTiles;
            foreach (Player player in sim.Players.All)
            {
                _slots.Add(player.Id.Value, new SlotState());
            }
            Refresh(sim);
        }

        /// <summary>Called after every step with the state after it and the events it reported.</summary>
        /// <param name="sim">The simulation after the step.</param>
        /// <param name="steppedTick">Tick of the step just taken. Unit: ticks. Range: 0 upward.</param>
        /// <param name="events">The events of that step.</param>
        public void Observe(Simulation sim, int steppedTick, IReadOnlyList<SimEvent> events)
        {
            // The cache of the end of the step before this one becomes _prev, then the new state is read.
            SortedDictionary<EntityId, Info> older = _prev;
            _prev = _cur;
            _cur = older;
            HashSet<EntityId>[] olderVisible = _visiblePrev;
            _visiblePrev = _visibleCur;
            _visibleCur = olderVisible;
            Refresh(sim);
            foreach (SimEvent simEvent in events)
            {
                if (simEvent is WaveCastEvent cast)
                {
                    ReadCast(sim, cast, events);
                }
                else if (simEvent is CommandRejectedEvent rejected)
                {
                    if (rejected.Command is CastWaveCommand && _slots.TryGetValue(rejected.Command.Issuer.Value, out SlotState? issuer))
                    {
                        issuer.Rejected++;
                    }
                }
                else if (simEvent is UnitRemovedEvent removed)
                {
                    _diedAt.TryAdd(removed.Unit, removed.Tick);
                }
                else if (simEvent is UnitKilledEvent killed)
                {
                    if (Lookup(killed.Victim, out Info victim) && victim.Army && _slots.TryGetValue(victim.Owner.Value, out SlotState? loser))
                    {
                        loser.Losses.Add(new KeyValuePair<int, int>(killed.Tick, victim.Value));
                    }
                }
                else if (simEvent is UnitDamagedEvent damaged)
                {
                    ReadDamage(damaged);
                }
            }
            // Tick count after the step: the step's tick plus one. Unit: ticks.
            int after = steppedTick + 1;
            if (after % _tps == 0)
            {
                Sample(sim, after);
            }
        }

        /// <summary>Called once after the last step: closes the open episodes and returns one <see cref="WaveMetrics"/> per slot in ascending player order.</summary>
        /// <param name="lastTick">Last tick stepped. Unit: ticks. Range: 0 upward.</param>
        public WaveMetrics[] Results(int lastTick)
        {
            // Survival and trade window of a cast. Unit: ticks.
            int survival = _settings.WaveSurvivalSeconds * _tps;
            // Tick at which the trade window ends. Unit: ticks.
            int windowEnd = _settings.WaveTradeWindowSeconds * _tps;
            foreach (SlotState slot in _slots.Values)
            {
                CloseEpisode(slot);
            }
            foreach (CastRecord cast in _casts)
            {
                // Tick at which survival is judged. Unit: ticks.
                int judged = cast.Row[0] + survival;
                cast.Row[5] = _diedAt.TryGetValue(cast.Caster, out int died) && died <= judged ? 0 : lastTick >= judged ? 1 : -1;
                // Army value each side lost in the window after the cast.
                int own = 0;
                int enemy = 0;
                foreach (KeyValuePair<byte, SlotState> pair in _slots)
                {
                    foreach (KeyValuePair<int, int> loss in pair.Value.Losses)
                    {
                        if (loss.Key > cast.Row[0] && loss.Key <= judged)
                        {
                            if (pair.Key == cast.Slot)
                            {
                                own += loss.Value;
                            }
                            else
                            {
                                enemy += loss.Value;
                            }
                        }
                    }
                }
                cast.Row[6] = own;
                cast.Row[7] = enemy;
            }
            List<WaveMetrics> results = new List<WaveMetrics>();
            foreach (KeyValuePair<byte, SlotState> pair in _slots)
            {
                SlotState slot = pair.Value;
                List<int[]> rows = new List<int[]>();
                foreach (CastRecord cast in _casts)
                {
                    if (cast.Slot == pair.Key)
                    {
                        rows.Add(cast.Row);
                    }
                }
                // Army value lost over the game and inside the window. Unit: resource units.
                int lost = 0;
                int lostWindow = 0;
                foreach (KeyValuePair<int, int> loss in slot.Losses)
                {
                    lost += loss.Value;
                    lostWindow += loss.Key < windowEnd ? loss.Value : 0;
                }
                results.Add(new WaveMetrics(slot.OpportunitySeconds, slot.OpportunitySecondsWet, slot.Episodes, slot.EpisodesWithCast, slot.CasterAliveSeconds, slot.ContestedSeconds, rows, slot.Rejected,
                    slot.DamageOwnWater.FloorToInt(), slot.DamageDry.FloorToInt(), slot.DamageTakenOwnWater.FloorToInt(), slot.DamageTakenDry.FloorToInt(), lost, lostWindow));
            }
            return results.ToArray();
        }

        /// <summary>Reads every unit into the current cache and, while a caster lives, each team's visible enemy set.</summary>
        private void Refresh(Simulation sim)
        {
            _cur.Clear();
            TerrainGrid grid = sim.Terrain;
            // True while any unit can cast Wave.
            bool caster = false;
            foreach (Unit unit in sim.Units.All)
            {
                UnitDefinition definition = unit.Definition;
                // Tile the unit stands on and the team that owns it.
                int tile = grid.TileOf(unit.Position);
                TeamId team = sim.Players.TeamOf(unit.Owner);
                TerrainTile terrain = grid[tile];
                Info info = new Info(tile, terrain.IsFlooded && terrain.WaterTeam == team, unit.Owner, team,
                    definition.Economy.FootprintTiles == 0 && definition.Hq == null && !definition.Economy.CanGather && definition.SpeedTilesPerSecond > Fix64.Zero,
                    definition.Weapon != null, unit.EffectiveLayer == MovementLayer.Air, definition.Supply, definition.CostCommon + definition.CostRare);
                _cur[unit.Id] = info;
                _known[unit.Id] = info;
                caster |= definition.Flood.CanCastWave;
            }
            // Team numbers are small; size the sets for the highest team value seen.
            while (_visibleCur.Length < 8)
            {
                Array.Resize(ref _visibleCur, 8);
                Array.Resize(ref _visiblePrev, 8);
            }
            for (int i = 0; i < _visibleCur.Length; i++)
            {
                _visibleCur[i] ??= new HashSet<EntityId>();
                _visiblePrev[i] ??= new HashSet<EntityId>();
                _visibleCur[i].Clear();
            }
            if (!caster)
            {
                return;
            }
            foreach (Player player in sim.Players.All)
            {
                TeamId team = player.Team;
                if (team.Value < _visibleCur.Length && _visibleCur[team.Value].Count == 0)
                {
                    sim.Vision.CollectVisibleEnemies(team, _visibleScratch);
                    foreach (EntityId id in _visibleScratch)
                    {
                        _visibleCur[team.Value].Add(id);
                    }
                }
            }
        }

        /// <summary>The cached Info of a unit at the end of the previous step, else the last one known; false when the unit was never seen.</summary>
        private bool Lookup(EntityId id, out Info info)
        {
            return _prev.TryGetValue(id, out info) || _known.TryGetValue(id, out info);
        }

        /// <summary>Adds the row of one cast, judged against the previous step's cache.</summary>
        private void ReadCast(Simulation sim, WaveCastEvent cast, IReadOnlyList<SimEvent> events)
        {
            if (!Lookup(cast.Caster, out Info caster))
            {
                return;
            }
            TerrainGrid grid = sim.Terrain;
            SortedSet<int> strip = AiAbilities.WaveTiles(grid.XOf(caster.Tile), grid.YOf(caster.Tile), cast.DirX, cast.DirY, _waveLength, _waveWidth, grid.Width, grid.Height);
            // Supply of enemy armed non-air army units in the strip, and of those the caster's team saw.
            int stripSupply = 0;
            int visibleSupply = 0;
            foreach (KeyValuePair<EntityId, Info> pair in _prev)
            {
                Info other = pair.Value;
                if (other.Team != caster.Team && other.Army && other.Armed && !other.Air && strip.Contains(other.Tile))
                {
                    stripSupply += other.Supply;
                    visibleSupply += _visiblePrev[caster.Team.Value].Contains(pair.Key) ? other.Supply : 0;
                }
            }
            // Supply of enemy army units in the strip that this step's pushes name.
            int pushed = 0;
            foreach (SimEvent simEvent in events)
            {
                if (simEvent is UnitPushedEvent push && _prev.TryGetValue(push.Unit, out Info shoved) && shoved.Team != caster.Team && shoved.Army && strip.Contains(shoved.Tile))
                {
                    pushed += shoved.Supply;
                }
            }
            CastRecord record = new CastRecord { Slot = cast.Owner.Value, Caster = cast.Caster };
            record.Row[0] = cast.Tick;
            record.Row[1] = caster.Wet ? 1 : 0;
            record.Row[2] = stripSupply;
            record.Row[3] = visibleSupply;
            record.Row[4] = pushed;
            _casts.Add(record);
            if (_slots.TryGetValue(cast.Owner.Value, out SlotState? slot))
            {
                slot.CastTicks.Add(cast.Tick);
            }
        }

        /// <summary>Credits one hit to the attacker's damage dealt and the target's damage taken, by own water or dry.</summary>
        private void ReadDamage(UnitDamagedEvent hit)
        {
            if (!Lookup(hit.Attacker, out Info attacker) || !Lookup(hit.Target, out Info target) || attacker.Team == target.Team)
            {
                return;
            }
            if (attacker.Army && attacker.Armed && _slots.TryGetValue(attacker.Owner.Value, out SlotState? dealer))
            {
                if (attacker.Wet)
                {
                    dealer.DamageOwnWater += hit.Damage;
                }
                else
                {
                    dealer.DamageDry += hit.Damage;
                }
            }
            if (target.Army && target.Armed && _slots.TryGetValue(target.Owner.Value, out SlotState? taker))
            {
                if (target.Wet)
                {
                    taker.DamageTakenOwnWater += hit.Damage;
                }
                else
                {
                    taker.DamageTakenDry += hit.Damage;
                }
            }
        }

        /// <summary>The per-second sample: opportunities, episodes, caster seconds and contested seconds of each slot with a caster.</summary>
        /// <param name="sim">The simulation after the step.</param>
        /// <param name="tick">Tick count after the step (a multiple of the tick rate). Unit: ticks.</param>
        private void Sample(Simulation sim, int tick)
        {
            // Squared contest radius. Unit: tiles squared.
            Fix64 radius = Fix64.FromInt(_settings.WaveContestRadiusTiles);
            Fix64 radiusSquared = radius * radius;
            foreach (Player player in sim.Players.All)
            {
                SlotState slot = _slots[player.Id.Value];
                // The slot's complete casters in ascending ID order.
                List<AiUnitView> casters = new List<AiUnitView>();
                AiWorldView view = AiWorldView.Build(sim, player.Id);
                foreach (AiUnitView own in view.OwnUnits)
                {
                    if (own.Definition.Flood.CanCastWave && !own.IsUnderConstruction)
                    {
                        casters.Add(own);
                    }
                }
                if (casters.Count == 0)
                {
                    CloseEpisode(slot);
                    continue;
                }
                slot.CasterAliveSeconds++;
                // True when some ready caster has a strip at or above the minimum; and whether the lowest-ID one stands on own water.
                bool opportunity = false;
                bool wet = false;
                // True when some caster has a visible enemy and an own armed army unit near.
                bool contested = false;
                foreach (AiUnitView caster in casters)
                {
                    if (!opportunity && caster.WaveReadyTick <= tick && AiAbilities.ChooseWave(view, caster, false, Fix64.One, out _) >= _settings.WaveValidMinSupply)
                    {
                        opportunity = true;
                        wet = _cur.TryGetValue(caster.Id, out Info standing) && standing.Wet;
                    }
                    contested |= Contested(view, caster, radiusSquared);
                }
                slot.ContestedSeconds += contested ? 1 : 0;
                if (!opportunity)
                {
                    CloseEpisode(slot);
                    continue;
                }
                slot.OpportunitySeconds++;
                slot.OpportunitySecondsWet += wet ? 1 : 0;
                if (!slot.InEpisode)
                {
                    slot.InEpisode = true;
                    slot.EpisodeFirst = tick;
                }
                slot.EpisodeLast = tick;
            }
        }

        /// <summary>True when a visible enemy armed army unit and an own armed army unit both stand within the radius of the caster.</summary>
        private bool Contested(AiWorldView view, AiUnitView caster, Fix64 radiusSquared)
        {
            bool enemy = false;
            foreach (AiUnitView foe in view.VisibleEnemies)
            {
                enemy |= IsArmedArmy(foe.Id) && (foe.Position - caster.Position).LengthSquared() <= radiusSquared;
            }
            bool friend = false;
            foreach (AiUnitView own in view.OwnUnits)
            {
                friend |= own.Id != caster.Id && IsArmedArmy(own.Id) && (own.Position - caster.Position).LengthSquared() <= radiusSquared;
            }
            return enemy && friend;
        }

        /// <summary>True when the cached unit is an armed army unit.</summary>
        private bool IsArmedArmy(EntityId id)
        {
            return _cur.TryGetValue(id, out Info info) && info.Army && info.Armed;
        }

        /// <summary>Closes the slot's open episode: counts it, and counts it converted when a cast fell from its first sample to its last sample plus one second.</summary>
        private void CloseEpisode(SlotState slot)
        {
            if (!slot.InEpisode)
            {
                return;
            }
            slot.InEpisode = false;
            slot.Episodes++;
            foreach (int castTick in slot.CastTicks)
            {
                if (castTick >= slot.EpisodeFirst && castTick <= slot.EpisodeLast + _tps)
                {
                    slot.EpisodesWithCast++;
                    return;
                }
            }
        }
    }
}
