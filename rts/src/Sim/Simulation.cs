// rts/src/Sim/Simulation.cs
// The match: owns the clock, RNG, IDs, command queue, event log, players, units and mechanics, and runs
// one deterministic step per tick. Part of Rts.Sim (root). This is the only entry point hosts use:
// build a SimulationConfig, Start, then Submit commands and Step. Everything inside is engine-free and
// follows the determinism rules in docs/decisions and CLAUDE.md.
//
// Step order (fixed, documented here and in rts/src/Sim/README.md):
//   1. clear the event log
//   2. apply this tick's commands in (issuer, sequence) order (cancel_production removes a queued entry and refunds it in full; train and build orders need the definition's requires buildings, standing and complete, and research items finished; train orders may also queue a research item listed in the producer's researches, once per player; build_wall_line pays for a whole line and queues its tiles on the worker; cast_grounding grounds the enemy flyers around its point at once, StatusSystem.CastGrounding; burnout pays health and opens the caster's burst, ScorchingMechanic.StartBurnout; an accepted move, attack, stop, gather or build order cancels a
//      worker's pending build order and refunds it)
//   3. statuses (StatusSystem.BeginTick: Grounded and slow expiry, drench counter reset; units in ascending ID order)
//   4. HQ timers (HqSystem: Rooting and Uprooting countdowns, Last Stand countdown; HQs in ascending ID order)
//   5. movement (ground and water flow fields are per team while any gate stands: a gate tile is passable only for its team, walls_and_tech.md G.1), then separation (UnitSeparation: touching units pushed apart from a position snapshot, keep-right sidestep, crowd arrival)
//   6. combat (CombatSystem), in this order: 6a dome regen (units with a shield_dome, ascending ID; also collects the active domes);
//      6b land due hits (PendingHits.TakeDue, in (land tick, sequence) order; a hit whose target is gone is dropped); 6c the unit loop
//      (cooldown, target with armed-first acquisition, fire: damage fixed at fire time with the uphill multiplier, dome absorption,
//      then each shot-fired hook in ascending Id order (IShotFiredHook, fire_faction.md FC-1; after the dome block, so a shell absorbed in full calls none), then land at once or queue for hit_delay_ticks; ascending ID order; a landing hit of a weapon with splash_radius_tiles also blasts the enemy units around its target, victims in ascending ID order; damage against a structure is also multiplied by the weapon's structure_damage_multiplier, and damage against a target whose effective layer is Air by its air_damage_multiplier (earth_faction.md C3); at landing the damage left after domes is multiplied by each incoming-hit hook in ascending Id order (IIncomingHitHook, C2) before the Last Stand check, and each hook then sees the landed hit; a weapon with can_target_air_on_water also targets flyers while its unit stands on a flooded tile, checked whenever a target is chosen or kept); 6d deaths (sorted by victim, then killer; a dead worker's
//      pending build order is cancelled through the RemoveUnit hook)
//   7. economy (EconomySystem: 7a gather slots (AssignGatherSlots: waiting workers take free field slots in (queue tick, slot grants, ID) order), 7b the unit loop: worker gather loops, build orders (walk to the site, placement, structure spawn; a worker with queued tiles takes the next one when a structure is placed or its tile fails), production queues (a trained unit is sent to its producer's rally point; a finished research item sets its owner's research flag, ResearchCompletedEvent),
//      construction, supply; units in ascending ID order)
//   8. faction mechanics in ascending mechanic ID order
//   9. cycles and Core (CycleSystem.Step: holder or capturer that left the match, who stands in the Core, the capture state machine,
//      hold accrual, the cumulative Core win, lock of the next Planetary Cycle, shift and quake paths, quake damage to static defences and walls; planetary_cycles.md
//      section 4). Reads positions after movement, combat deaths, economy spawns and wave pushes. A cycle that shifts on tick S is
//      read by movement and combat from tick S + 1; quake damage and path toggles happen on tick S itself.
//  10. vision recompute (VisionSystem.Recompute: per-team visible and explored grids; fog_of_war.md step 7)
//  11. state hash every StateHashIntervalTicks (reported as StateHashedEvent)
//  12. advance the clock
// Start also runs one vision recompute after the mechanics' OnMatchStart, so tick 0 has vision. Combat reads the vision of the
// previous tick's end (a one-tick delay) plus the sight of units spawned this tick (SpawnUnit stamps them at once, so a new unit
// can fight on its spawn tick); the hash reads the end of this tick.
// Spawn and removal hooks (SpawnUnit, RemoveUnit) also run the HQ and economy bookkeeping: a new HQ picks Rooted or Uprooted, a
// structure's footprint, wall or gate blocker is added and removed, and removing an HQ defeats its owner (cause hq_destroyed).
using System;
using System.Collections.Generic;
using Rts.Sim.Combat;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Cycles;
using Rts.Sim.Data;
using Rts.Sim.Economy;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Pathing;
using Rts.Sim.Statuses;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Units;
using Rts.Sim.Vision;

namespace Rts.Sim
{
    /// <summary>One match in progress. Not thread-safe; a host steps it from one thread.</summary>
    public sealed class Simulation
    {
        /// <summary>Seed, tick rate and hash interval for this match.</summary>
        public MatchSettings Settings { get; }

        /// <summary>Unit and faction definitions. Read-only during the match.</summary>
        public ContentCatalog Content { get; }

        /// <summary>The match clock. Its tick is the current tick during a step and the next tick between steps.</summary>
        public MatchClock Clock { get; }

        /// <summary>The one random number generator. Only commands, systems and mechanics may draw from it, and only inside a step.</summary>
        public DeterministicRandom Rng { get; }

        /// <summary>Entity ID allocator; IDs are never reused.</summary>
        public EntityIdAllocator EntityIds { get; }

        /// <summary>Commands waiting for their tick.</summary>
        public CommandQueue Commands { get; }

        /// <summary>Events of the most recently stepped tick.</summary>
        public EventLog Events { get; }

        /// <summary>Players and teams.</summary>
        public PlayerRegistry Players { get; }

        /// <summary>Live units.</summary>
        public UnitRegistry Units { get; }

        /// <summary>Every tuning file. Systems read the part they own.</summary>
        public Tuning Tuning { get; }

        /// <summary>The map being played (spawns, resource fields, Core). Static for the match.</summary>
        public MapDefinition Map { get; }

        /// <summary>Live terrain: heights, water, surfaces, blockers (ADR-006). Hashed every tile.</summary>
        public TerrainGrid Terrain { get; }

        /// <summary>Per-team fog of war: visible-now and explored-ever grids and the query API (fog_of_war.md). Recomputed at step 9; both grids are hashed after the terrain.</summary>
        public VisionSystem Vision { get; }

        /// <summary>Live resource fields: what each field of the map still holds. Hashed (remaining amounts, ascending field index).</summary>
        public ResourceFields Resources { get; }

        /// <summary>Planetary Cycles, quake paths and Core capture (planetary_cycles.md). Runs as step 9; hashed after the resource fields.</summary>
        public CycleSystem Cycles { get; }

        /// <summary>Flow-field cache for ground and water movement (ADR-007). Not hashed: a pure function of terrain.</summary>
        public FlowFieldCache Pathing { get; }

        /// <summary>
        /// Speed modifiers registered by mechanics at <see cref="IFactionMechanic.OnMatchStart"/>, kept sorted by
        /// <see cref="ISpeedModifier.Id"/> (ordinal). <see cref="MovementSystem"/> multiplies a unit's speed by each in this order.
        /// </summary>
        public IReadOnlyList<ISpeedModifier> SpeedModifiers => _speedModifiers;

        /// <summary>Backing store for <see cref="SpeedModifiers"/>, kept sorted by Id.</summary>
        private readonly List<ISpeedModifier> _speedModifiers = new List<ISpeedModifier>();

        /// <summary>Mechanic instances active in this match, keyed by mechanic ID in ordinal order. Filled by <see cref="Start"/>.</summary>
        public IReadOnlyDictionary<string, IFactionMechanic> Mechanics => _mechanics;

        /// <summary>True after <see cref="Start"/> has run.</summary>
        public bool IsStarted { get; private set; }

        /// <summary>True while <see cref="Step"/> is running; mutation methods require it.</summary>
        public bool IsStepping { get; private set; }

        /// <summary>The most recent hash reported by a <see cref="StateHashedEvent"/>, or 0 before the first. For hosts that only want the latest value. Range: any ulong; 0 before the first report.</summary>
        public ulong LastReportedHash { get; private set; }

        /// <summary>
        /// What happens to a player's units and resources when they leave the match or disconnect. Called by
        /// <see cref="PlayerTransitions"/>. Defaults to <see cref="StateOnlyHandOverPolicy"/> (Phase 0: state change and
        /// event only); change it with <see cref="SetHandOverPolicy"/> before <see cref="Start"/>.
        /// </summary>
        public IHandOverPolicy HandOverPolicy { get; private set; } = StateOnlyHandOverPolicy.Instance;

        /// <summary>
        /// Largest absolute X or Y coordinate (in tiles) a command may name. Positions beyond this are rejected as
        /// out_of_bounds so squared distances never saturate Fix64 (2 × 16384² is far below the 2^31 limit). This is a
        /// validation bound, not a tuning value; Phase 1 maps are at most a few hundred tiles across.
        /// </summary>
        public static readonly Fix64 WorldBoundTiles = Fix64.FromInt(16384);

        /// <summary>
        /// FNV-1a digest of every unit and faction definition, computed once by <see cref="Start"/> and written into the
        /// state hash, so two peers with different data files diverge at tick 0 instead of mid-match. 0 before Start. Range: any ulong.
        /// </summary>
        public ulong ContentDigest { get; private set; }

        /// <summary>
        /// Damage modifiers registered by mechanics at <see cref="IFactionMechanic.OnMatchStart"/>, in ascending
        /// <see cref="IDamageModifier.Id"/> (ordinal) order. <see cref="CombatSystem"/> multiplies a hit's damage by each in this order.
        /// </summary>
        public IReadOnlyList<IDamageModifier> DamageModifiers => _damageModifiers;

        /// <summary>Backing store for <see cref="DamageModifiers"/>, kept sorted by Id.</summary>
        private readonly List<IDamageModifier> _damageModifiers = new List<IDamageModifier>();

        /// <summary>
        /// Incoming-hit hooks registered by mechanics at <see cref="IFactionMechanic.OnMatchStart"/>, in ascending
        /// <see cref="IIncomingHitHook.Id"/> (ordinal) order. <see cref="CombatSystem"/> multiplies the damage left after domes by each in this order.
        /// </summary>
        public IReadOnlyList<IIncomingHitHook> IncomingHitHooks => _incomingHitHooks;

        /// <summary>Backing store for <see cref="IncomingHitHooks"/>, kept sorted by Id.</summary>
        private readonly List<IIncomingHitHook> _incomingHitHooks = new List<IIncomingHitHook>();

        /// <summary>
        /// Shot-fired hooks registered by mechanics at <see cref="IFactionMechanic.OnMatchStart"/>, in ascending
        /// <see cref="IShotFiredHook.Id"/> (ordinal) order. <see cref="CombatSystem"/> calls each once per shot, in this order (fire_faction.md FC-1).
        /// </summary>
        public IReadOnlyList<IShotFiredHook> ShotFiredHooks => _shotFiredHooks;

        /// <summary>Backing store for <see cref="ShotFiredHooks"/>, kept sorted by Id.</summary>
        private readonly List<IShotFiredHook> _shotFiredHooks = new List<IShotFiredHook>();

        /// <summary>
        /// The shared "is this unit an active flood source" query, registered by the flooding mechanic at <see cref="IFactionMechanic.OnMatchStart"/>;
        /// null when no flooding mechanic runs in this match (then no unit is a flood source). Read by the Flooding and Scorching mechanics.
        /// </summary>
        public IFloodSourceQuery? FloodSources { get; private set; }

        /// <summary>True only while mechanics run <see cref="IFactionMechanic.OnMatchStart"/>, the one time modifiers may be registered.</summary>
        private bool _modifierRegistrationOpen;

        /// <summary>Backing store for <see cref="Mechanics"/>.</summary>
        private readonly SortedDictionary<string, IFactionMechanic> _mechanics = new SortedDictionary<string, IFactionMechanic>(StringComparer.Ordinal);

        /// <summary>Registry the mechanics are created from.</summary>
        private readonly FactionMechanicRegistry _mechanicRegistry;

        /// <summary>Ranged hits fired but not yet landed (P-003 row 4). Written by CombatSystem only; hashed right after the units.</summary>
        internal PendingHitQueue PendingHits { get; } = new PendingHitQueue();

        /// <summary>Number of ranged hits in flight. Unit: hits. Range: 0 upward. For hosts and tests.</summary>
        public int PendingHitCount => PendingHits.Count;

        /// <summary>Reused hasher so hashing allocates nothing per tick.</summary>
        private readonly StateHasher _hasher = new StateHasher();

        /// <summary>Builds the match objects from <paramref name="config"/>. Nothing runs until <see cref="Start"/>.</summary>
        public Simulation(SimulationConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            Settings = config.Settings;
            Content = config.Content;
            Clock = new MatchClock(Settings.TicksPerSecond);
            Rng = new DeterministicRandom(Settings.Seed);
            // Draws are only legal inside a step; Start and Step unlock the generator while they run.
            Rng.SetLocked(true);
            EntityIds = new EntityIdAllocator();
            Commands = new CommandQueue();
            Events = new EventLog();
            Players = new PlayerRegistry(config.Players);
            Units = new UnitRegistry();
            Tuning = config.Tuning;
            Map = config.Map;
            Terrain = new TerrainGrid(Map, Tuning.Terrain, Tuning.Flood);
            Vision = new VisionSystem(Terrain, Players, Units);
            Resources = new ResourceFields(Map);
            Cycles = new CycleSystem(Map, config.Cycles, Clock, Players, Tuning.Match);
            Pathing = new FlowFieldCache(Terrain, Tuning.Terrain.MaxCachedFlowFields);
            _mechanicRegistry = config.Mechanics;
        }

        /// <summary>
        /// Validates content and players, instantiates one mechanic per faction present, lets mechanics initialise,
        /// and emits <see cref="MatchStartedEvent"/>. Call exactly once before the first <see cref="Step"/>.
        /// </summary>
        public void Start()
        {
            if (IsStarted)
            {
                throw new InvalidOperationException("Simulation already started.");
            }
            string? contentProblem = Content.Validate();
            if (contentProblem != null)
            {
                throw new InvalidOperationException("Content invalid: " + contentProblem);
            }
            // Every status duration must convert to at least one tick at this match's tick rate; failing here names the
            // tuning key at start instead of throwing from inside a step.
            StatusRates.Validate(Tuning.Status, this);
            // Every dome's refill rate must stay above 0 per tick, else a down dome could never come back; units in ordinal ID order.
            foreach (UnitDefinition definition in Content.Units.Values)
            {
                if (definition.ShieldDome != null && Clock.PerSecondToPerTick(definition.ShieldDome.RegenPerSecond) <= Fix64.Zero)
                {
                    throw new InvalidOperationException("Unit '" + definition.Id + "' has shield_dome.regen_per_second so small that it is 0 per tick at this tick rate.");
                }
                if (definition.GroundingAbility != null && Clock.SecondsToTicks(definition.GroundingAbility.CooldownSeconds) < 1)
                {
                    throw new InvalidOperationException("Unit '" + definition.Id + "' has grounding_ability.cooldown_seconds so small that it is 0 ticks at this tick rate.");
                }
            }
            // No definition may change once the match is running; the digest below would otherwise go stale.
            Content.Freeze();
            // Content digest covers definitions, the tuning texts, the map and the cycle definitions, so mismatched data shows at tick 0.
            StateHasher digestHasher = new StateHasher();
            digestHasher.Write(Content.ComputeDigest());
            digestHasher.Write(Tuning.SourceDigest);
            Map.WriteHash(digestHasher);
            // Cycle definitions after the map: the count, then each definition in ascending ID order.
            digestHasher.Write(Cycles.Definitions.Count);
            foreach (CycleDefinition cycle in Cycles.Definitions)
            {
                cycle.WriteHash(digestHasher);
            }
            ContentDigest = digestHasher.Hash;
            // Mechanic IDs needed, collected in ordinal order so creation order is deterministic.
            SortedSet<string> mechanicIds = new SortedSet<string>(StringComparer.Ordinal);
            foreach (Player player in Players.All)
            {
                if (!Content.Factions.TryGetValue(player.FactionId, out FactionDefinition? faction))
                {
                    throw new InvalidOperationException("Player " + player.Id + " uses unknown faction '" + player.FactionId + "'.");
                }
                mechanicIds.Add(faction.MechanicId);
            }
            foreach (string mechanicId in mechanicIds)
            {
                _mechanics.Add(mechanicId, _mechanicRegistry.Create(mechanicId));
            }
            IsStarted = true;
            Events.Clear();
            Events.Add(new MatchStartedEvent(Clock.Tick, Players.Count, Settings.Seed));
            IsStepping = true;
            Rng.SetLocked(false);
            _modifierRegistrationOpen = true;
            try
            {
                foreach (IFactionMechanic mechanic in _mechanics.Values)
                {
                    mechanic.OnMatchStart(this);
                }
                // Economy: starting stock, first supply figures and the carrying speed modifier.
                EconomySystem.RegisterModifiers(this);
                EconomySystem.OnMatchStart(this);
                // Planetary Cycles: the cycle speed and damage modifiers (always registered), the tick values and the starting quake paths.
                Cycles.RegisterModifiers(this);
                Cycles.OnMatchStart(this);
                // Tick 0 vision: units placed by mechanics at match start already see their surroundings.
                Vision.Recompute();
            }
            finally
            {
                _modifierRegistrationOpen = false;
                Rng.SetLocked(true);
                IsStepping = false;
            }
        }

        /// <summary>Registers the shared flood-source query (developer's decision 15 Dec 2026, D3). Only from <see cref="IFactionMechanic.OnMatchStart"/>; a second registration throws.</summary>
        /// <param name="query">The query; not null.</param>
        public void RegisterFloodSourceQuery(IFloodSourceQuery query)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }
            if (!_modifierRegistrationOpen)
            {
                throw new InvalidOperationException("The flood-source query can only be registered from IFactionMechanic.OnMatchStart.");
            }
            if (FloodSources != null)
            {
                throw new InvalidOperationException("A flood-source query is already registered.");
            }
            FloodSources = query;
        }

        /// <summary>
        /// Adds a speed modifier. Same rules as <see cref="RegisterDamageModifier"/>: only from
        /// <see cref="IFactionMechanic.OnMatchStart"/>, sorted by Id, duplicate Ids throw.
        /// </summary>
        /// <param name="modifier">The modifier; its Id must be non-empty.</param>
        public void RegisterSpeedModifier(ISpeedModifier modifier)
        {
            if (modifier == null)
            {
                throw new ArgumentNullException(nameof(modifier));
            }
            if (!_modifierRegistrationOpen)
            {
                throw new InvalidOperationException("Speed modifiers can only be registered from IFactionMechanic.OnMatchStart.");
            }
            if (string.IsNullOrEmpty(modifier.Id))
            {
                throw new ArgumentException("A speed modifier needs a non-empty Id.", nameof(modifier));
            }
            // Insertion index keeping the list sorted by Id. Unit: list position. Range: 0 to Count.
            int index = 0;
            while (index < _speedModifiers.Count)
            {
                // Comparison of the existing Id with the new one: negative when the existing one sorts first.
                int order = string.CompareOrdinal(_speedModifiers[index].Id, modifier.Id);
                if (order == 0)
                {
                    throw new InvalidOperationException("A speed modifier with id '" + modifier.Id + "' is already registered.");
                }
                if (order > 0)
                {
                    break;
                }
                index++;
            }
            _speedModifiers.Insert(index, modifier);
        }

        /// <summary>
        /// Adds a damage modifier. Only allowed from <see cref="IFactionMechanic.OnMatchStart"/>; the list is kept sorted by
        /// <see cref="IDamageModifier.Id"/> (ordinal) so the multiplication order never depends on mechanic creation order.
        /// A second modifier with the same Id throws.
        /// </summary>
        /// <param name="modifier">The modifier; its Id must be non-empty.</param>
        public void RegisterDamageModifier(IDamageModifier modifier)
        {
            if (modifier == null)
            {
                throw new ArgumentNullException(nameof(modifier));
            }
            if (!_modifierRegistrationOpen)
            {
                throw new InvalidOperationException("Damage modifiers can only be registered from IFactionMechanic.OnMatchStart.");
            }
            if (string.IsNullOrEmpty(modifier.Id))
            {
                throw new ArgumentException("A damage modifier needs a non-empty Id.", nameof(modifier));
            }
            // Insertion index keeping the list sorted by Id. Unit: list position. Range: 0 to Count.
            int index = 0;
            while (index < _damageModifiers.Count)
            {
                // Comparison of the existing Id with the new one: negative when the existing one sorts first.
                int order = string.CompareOrdinal(_damageModifiers[index].Id, modifier.Id);
                if (order == 0)
                {
                    throw new InvalidOperationException("A damage modifier with id '" + modifier.Id + "' is already registered.");
                }
                if (order > 0)
                {
                    break;
                }
                index++;
            }
            _damageModifiers.Insert(index, modifier);
        }

        /// <summary>
        /// Adds an incoming-hit hook (the victim-side twin of a damage modifier, specs/earth_faction.md C2). Only allowed from
        /// <see cref="IFactionMechanic.OnMatchStart"/>; the list is kept sorted by <see cref="IIncomingHitHook.Id"/> (ordinal).
        /// A second hook with the same Id throws.
        /// </summary>
        /// <param name="hook">The hook; its Id must be non-empty.</param>
        public void RegisterIncomingHitHook(IIncomingHitHook hook)
        {
            if (hook == null)
            {
                throw new ArgumentNullException(nameof(hook));
            }
            if (!_modifierRegistrationOpen)
            {
                throw new InvalidOperationException("Incoming-hit hooks can only be registered from IFactionMechanic.OnMatchStart.");
            }
            if (string.IsNullOrEmpty(hook.Id))
            {
                throw new ArgumentException("An incoming-hit hook needs a non-empty Id.", nameof(hook));
            }
            // Insertion index keeping the list sorted by Id. Unit: list position. Range: 0 to Count.
            int index = 0;
            while (index < _incomingHitHooks.Count)
            {
                // Comparison of the existing Id with the new one: negative when the existing one sorts first.
                int order = string.CompareOrdinal(_incomingHitHooks[index].Id, hook.Id);
                if (order == 0)
                {
                    throw new InvalidOperationException("An incoming-hit hook with id '" + hook.Id + "' is already registered.");
                }
                if (order > 0)
                {
                    break;
                }
                index++;
            }
            _incomingHitHooks.Insert(index, hook);
        }

        /// <summary>
        /// Adds a shot-fired hook (the attacker-side, fire-time twin of an incoming-hit hook, specs/fire_faction.md FC-1). Only allowed from
        /// <see cref="IFactionMechanic.OnMatchStart"/>; the list is kept sorted by <see cref="IShotFiredHook.Id"/> (ordinal).
        /// A second hook with the same Id throws.
        /// </summary>
        /// <param name="hook">The hook; its Id must be non-empty.</param>
        public void RegisterShotFiredHook(IShotFiredHook hook)
        {
            if (hook == null)
            {
                throw new ArgumentNullException(nameof(hook));
            }
            if (!_modifierRegistrationOpen)
            {
                throw new InvalidOperationException("Shot-fired hooks can only be registered from IFactionMechanic.OnMatchStart.");
            }
            if (string.IsNullOrEmpty(hook.Id))
            {
                throw new ArgumentException("A shot-fired hook needs a non-empty Id.", nameof(hook));
            }
            // Insertion index keeping the list sorted by Id. Unit: list position. Range: 0 to Count.
            int index = 0;
            while (index < _shotFiredHooks.Count)
            {
                // Comparison of the existing Id with the new one: negative when the existing one sorts first.
                int order = string.CompareOrdinal(_shotFiredHooks[index].Id, hook.Id);
                if (order == 0)
                {
                    throw new InvalidOperationException("A shot-fired hook with id '" + hook.Id + "' is already registered.");
                }
                if (order > 0)
                {
                    break;
                }
                index++;
            }
            _shotFiredHooks.Insert(index, hook);
        }

        /// <summary>Replaces the <see cref="HandOverPolicy"/>. Only allowed before <see cref="Start"/>, so one policy rules the whole match.</summary>
        /// <param name="policy">The policy for this match; not null.</param>
        public void SetHandOverPolicy(IHandOverPolicy policy)
        {
            if (IsStarted)
            {
                throw new InvalidOperationException("The hand-over policy must be set before Start.");
            }
            HandOverPolicy = policy ?? throw new ArgumentNullException(nameof(policy));
        }

        /// <summary>
        /// Queues a command for its tick. The tick must be the current tick or later; an earlier tick is a host bug
        /// and throws. Gameplay rejections (unknown unit, wrong owner) happen during the step as events.
        /// </summary>
        public void Submit(Command command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }
            if (IsStepping)
            {
                throw new InvalidOperationException("Submit cannot be called from inside a step; schedule from the host loop.");
            }
            if (command.Tick < Clock.Tick)
            {
                throw new InvalidOperationException("Command " + command + " is scheduled before the current tick " + Clock.Tick + ".");
            }
            Commands.Enqueue(command);
        }

        /// <summary>Runs one tick: commands, statuses, HQ timers, movement, combat, economy, mechanics, cycles and Core, vision, hash, then advances the clock.</summary>
        public void Step()
        {
            if (!IsStarted)
            {
                throw new InvalidOperationException("Call Start before Step.");
            }
            if (IsStepping)
            {
                throw new InvalidOperationException("Step is not re-entrant.");
            }
            IsStepping = true;
            Rng.SetLocked(false);
            try
            {
                // Current tick being simulated. Unit: ticks. Range: 0 up to the match length.
                int tick = Clock.Tick;
                Events.Clear();
                ApplyCommands(tick);
                StatusSystem.BeginTick(this);
                HqSystem.Step(this);
                MovementSystem.Step(this);
                CombatSystem.Step(this);
                EconomySystem.Step(this);
                foreach (IFactionMechanic mechanic in _mechanics.Values)
                {
                    mechanic.OnTick(this);
                }
                Cycles.Step(this);
                Vision.Recompute();
                if (tick % Settings.StateHashIntervalTicks == 0)
                {
                    // State hash of the whole simulation at this tick. Unit: 64-bit hash value. Range: any ulong except 0.
                    ulong hash = ComputeStateHash();
                    LastReportedHash = hash;
                    Events.Add(new StateHashedEvent(tick, hash));
                }
                Clock.Advance();
            }
            finally
            {
                Rng.SetLocked(true);
                IsStepping = false;
            }
        }

        /// <summary>Runs <paramref name="count"/> ticks. Events from only the last tick remain readable afterwards.</summary>
        public void Step(int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            // Loop counter over the ticks to run. Unit: ticks. Range: 0 to count - 1.
            for (int i = 0; i < count; i++)
            {
                Step();
            }
        }

        /// <summary>
        /// Applies every command scheduled for <paramref name="tick"/> in (issuer, sequence) order. When two or more
        /// commands share an (issuer, sequence) key, every one of them is rejected as duplicate_sequence, so the outcome
        /// never depends on which arrived first (a key is unique per issuer by contract; a collision is an issuer bug).
        /// </summary>
        private void ApplyCommands(int tick)
        {
            // Commands due at this tick, sorted by (issuer, sequence, kind). Range: zero or more commands.
            List<Command> commands = Commands.TakeForTick(tick);
            // Number of commands per (issuer, sequence) key; the key packs the issuer slot above the 32-bit sequence.
            SortedDictionary<ulong, int> keyCounts = new SortedDictionary<ulong, int>();
            foreach (Command command in commands)
            {
                // Packed (issuer, sequence) key: issuer slot in bits 32 to 39, sequence in bits 0 to 31.
                ulong key = ((ulong)command.Issuer.Value << 32) | command.Sequence;
                // Commands already counted under this key. Unit: commands. Range: 0 up; 0 when first seen.
                keyCounts.TryGetValue(key, out int count);
                keyCounts[key] = count + 1;
            }
            foreach (Command command in commands)
            {
                // Key of this command, as built above.
                ulong key = ((ulong)command.Issuer.Value << 32) | command.Sequence;
                if (keyCounts[key] > 1)
                {
                    Events.Add(new CommandRejectedEvent(tick, command, "duplicate_sequence"));
                    continue;
                }
                if (command.Issuer.IsValid && !Players.Contains(command.Issuer))
                {
                    Events.Add(new CommandRejectedEvent(tick, command, "unknown_issuer"));
                    continue;
                }
                // Outcome of applying this command: accepted flag and optional rejection reason.
                CommandResult result = command.Apply(this);
                if (!result.Accepted)
                {
                    Events.Add(new CommandRejectedEvent(tick, command, result.Reason ?? "rejected"));
                }
            }
        }

        /// <summary>
        /// Hashes the whole simulation state in a fixed order: content digest, clock, RNG, ID allocator, players, units,
        /// pending hits (count, next sequence, entries in landing order),
        /// terrain, vision, resource fields, cycles and Core, mechanics, damage modifier IDs, speed modifier IDs, incoming-hit hook IDs, shot-fired hook count and IDs (only when one is registered), hand-over policy. Safe to call between steps; the result is never 0.
        /// </summary>
        public ulong ComputeStateHash()
        {
            _hasher.Reset();
            _hasher.Write(ContentDigest);
            Clock.WriteHash(_hasher);
            Rng.WriteHash(_hasher);
            EntityIds.WriteHash(_hasher);
            Players.WriteHash(_hasher);
            Units.WriteHash(_hasher);
            PendingHits.WriteHash(_hasher);
            Terrain.WriteHash(_hasher);
            Vision.WriteHash(_hasher);
            Resources.WriteHash(_hasher);
            Cycles.WriteHash(_hasher);
            _hasher.Write(_mechanics.Count);
            foreach (KeyValuePair<string, IFactionMechanic> pair in _mechanics)
            {
                _hasher.Write(pair.Key);
                pair.Value.WriteHash(_hasher);
            }
            _hasher.Write(_damageModifiers.Count);
            foreach (IDamageModifier modifier in _damageModifiers)
            {
                _hasher.Write(modifier.Id);
            }
            _hasher.Write(_speedModifiers.Count);
            foreach (ISpeedModifier modifier in _speedModifiers)
            {
                _hasher.Write(modifier.Id);
            }
            _hasher.Write(_incomingHitHooks.Count);
            foreach (IIncomingHitHook hook in _incomingHitHooks)
            {
                _hasher.Write(hook.Id);
            }
            if (_shotFiredHooks.Count > 0)
            {
                // Written only when a shot hook exists, so matches without one keep their hash (fire_faction.md FC-1). Safe to omit: the hook set follows from the mechanics and content hashed earlier; do not turn this into an always-written count, that moves every pin.
                _hasher.Write(_shotFiredHooks.Count);
                foreach (IShotFiredHook hook in _shotFiredHooks)
                {
                    _hasher.Write(hook.Id);
                }
            }
            _hasher.Write(HandOverPolicy.Id);
            HandOverPolicy.WriteHash(_hasher);
            // Raw hash of all state written so far. Unit: 64-bit hash value. Range: any ulong; 0 is remapped below.
            ulong hash = _hasher.Hash;
            // Reserve 0 for "no hash" in network messages and host code.
            return hash == 0 ? 1UL : hash;
        }

        /// <summary>Creates a unit. Only valid inside a step (from a command, system or mechanic).</summary>
        /// <param name="definition">Unit type.</param>
        /// <param name="owner">Owning player or None.</param>
        /// <param name="position">Spawn position in tiles.</param>
        public Unit SpawnUnit(UnitDefinition definition, PlayerId owner, FixVec2 position)
        {
            RequireStepping();
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }
            // The unit just created, with its ID allocated here. Range: ID from 1 up.
            Unit unit = new Unit(EntityIds.Allocate(), owner, definition, position, Clock.Tick);
            Units.Add(unit);
            // The new unit sees at once (not only after the step's vision recompute), so it can fight on its spawn tick.
            Vision.OnUnitSpawned(unit);
            Events.Add(new UnitSpawnedEvent(Clock.Tick, unit.Id, owner, definition.Id, position));
            HqSystem.OnUnitSpawned(this, unit);
            EconomySystem.OnUnitSpawned(this, unit);
            return unit;
        }

        /// <summary>Removes a unit and reports it. Only valid inside a step. Returns false when the ID is not live.</summary>
        /// <param name="id">Unit to remove.</param>
        /// <param name="reason">Short reason for the event, such as "killed".</param>
        public bool RemoveUnit(EntityId id, string reason)
        {
            RequireStepping();
            if (!Units.TryGet(id, out Unit? removed))
            {
                return false;
            }
            Units.Remove(id);
            Events.Add(new UnitRemovedEvent(Clock.Tick, id, reason));
            EconomySystem.OnUnitRemoved(this, removed);
            HqSystem.OnUnitRemoved(this, removed);
            return true;
        }

        /// <summary>True when both components of <paramref name="position"/> lie within ±<see cref="WorldBoundTiles"/>.</summary>
        /// <param name="position">Position in tiles.</param>
        public static bool IsWithinWorldBounds(FixVec2 position)
        {
            return position.X.Abs() <= WorldBoundTiles && position.Y.Abs() <= WorldBoundTiles;
        }

        /// <summary>Throws unless called from inside a step, so listeners can never mutate state (rule 8).</summary>
        private void RequireStepping()
        {
            if (!IsStepping)
            {
                throw new InvalidOperationException("Simulation state can only change inside Step (through commands, systems or mechanics).");
            }
        }
    }
}
