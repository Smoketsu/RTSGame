// rts/tools/BalanceHarness/BatchOptions.cs
// Command-line options of the batch modes of the harness: --batch (coordinator) and --worker (one process of the pool), spec
// rts/docs/specs/balance_harness.md section 5. HarnessOptions routes to this class when the arguments contain --batch or --worker; every
// single-run option (--script, --ticks, --ai, --record) is then an error. Any problem is a HarnessException (exit code 1). Part of Rts.Tools.BalanceHarness.
using System;
using System.Collections.Generic;
using System.Globalization;
using Rts.Sim.Core;

namespace Rts.Tools.BalanceHarness
{
    /// <summary>Parsed batch or worker command line.</summary>
    public sealed class BatchOptions
    {
        /// <summary>Usage text printed with command-line errors.</summary>
        public const string Usage = "usage: Rts.Tools.BalanceHarness --data <data folder> --batch [--ci | --games N] [--jobs J] [--maps a,b] [--matchups x_vs_y,...] "
            + "[--seed S] [--max-game-seconds T] [--verify K] [--out <dir>] [--report-only]"
            + " | --data <data folder> --ladder --profile-a <baseline id> --profile-b <candidate id> [--games N] [--maps a,b] [--matchups x,y] [--jobs J] [--seed S] [--max-game-seconds T] [--out <dir>] [--non-regression | --paired]"
            + " | --data <data folder> --response --profile <id> [--only <script file name> [--raid-trace <out.jsonl>]] [--raid-observe] [--seeds N [--seed B] [--jobs J] [--out <file>]]"
            + " | --data <data folder> --response-guard --from-a <baseline.jsonl> --from-b <candidate.jsonl>"
            + " | --data <data folder> --fights [--fight-settings <fights.json>] [--jobs J] [--seed S] [--only <fight id>] [--out <dir>] [--strict]"
            + " | --data <data folder> --predict-fights [--from <fights.jsonl>] [--fight-settings <fights.json>] [--profile <id>] [--baseline-profile <id>] [--predict-kite-factor <0 to 1>] [--jobs J] [--seed S] [--out <dir>]"
            + " | --data <data folder> --pool --profile-b <candidate id> [--stage 1|2|all] [--pairs N] [--matchups x,y] [--maps a,b] [--jobs J] [--seed S] [--max-game-seconds T] [--out <dir>]"
            + " | --data <data folder> --behaviour --profile-a <baseline id> --profile-b <candidate id> [--checks id,id] [--paired-faction <faction id>] [--candidate-faction <faction id>] [--wave-observe] [--games N] [--maps a,b] [--matchups x,y] [--jobs J] [--seed S] [--max-game-seconds T] [--out <dir>]"
            + " | --data <data folder> --balance [--profile <id>] [--games N] [--maps a,b] [--matchups x,y] [--jobs J] [--seed S] [--max-game-seconds T] [--out <dir>] [--from <balance.jsonl>] [--fights-from <fights.jsonl>] [--strict]"
            + " | --data <data folder> --trace --map <id> --matchup <a_vs_b> [--seed S] [--game N] [--max-game-seconds T] [--out <file>] [--threat-grid]";

        /// <summary>Fault switch value that makes a re-run (verification) worker perturb the seed of its first game. Test use only.</summary>
        public const string FaultPerturb = "perturb";

        /// <summary>Fault switch value that makes every worker exit 1. Test use only.</summary>
        public const string FaultWorkerExit = "worker-exit";

        /// <summary>Data folder. Required.</summary>
        public string DataDirectory { get; private set; } = string.Empty;

        /// <summary>True for the worker mode, false for the coordinator (--batch).</summary>
        public bool IsWorker { get; private set; }

        /// <summary>True when --ci was given.</summary>
        public bool Ci { get; private set; }

        /// <summary>Games per cell from --games, or null. Unit: games. Range: 1 to 5000.</summary>
        public int? Games { get; private set; }

        /// <summary>Worker processes at once from --jobs, or null for the processor count. Unit: processes. Range: 1 to 64.</summary>
        public int? Jobs { get; private set; }

        /// <summary>Maps from --maps, or null to use the data. Unit: map IDs.</summary>
        public IReadOnlyList<string>? Maps { get; private set; }

        /// <summary>Matchups from --matchups, or null to use the data. Unit: matchup IDs.</summary>
        public IReadOnlyList<string>? Matchups { get; private set; }

        /// <summary>Base seed from --seed, or null to use the data. Range: any ulong.</summary>
        public ulong? Seed { get; private set; }

        /// <summary>Game length limit from --max-game-seconds, or null to use the data. Unit: seconds. Range: 1 to 7200.</summary>
        public int? MaxGameSeconds { get; private set; }

        /// <summary>Determinism re-runs per cell from --verify, or null to use the data. Unit: games. Range: 0 to 10.</summary>
        public int? Verify { get; private set; }

        /// <summary>Output folder from --out. Range: any writable folder path.</summary>
        public string OutDirectory { get; private set; } = DefaultOutDirectory;

        /// <summary>Output folder used when --out is omitted. Range: fixed path (git-ignored build output).</summary>
        public const string DefaultOutDirectory = "rts/build/harness";

        /// <summary>True when --report-only was given: a failed hard limit still exits 0.</summary>
        public bool ReportOnly { get; private set; }

        /// <summary>True when --ladder was given: play profile A against profile B (see <see cref="LadderRunner"/>).</summary>
        public bool Ladder { get; private set; }

        /// <summary>True when --response-guard was given: compare two response run files (see <see cref="ResponseGuard"/>).</summary>
        public bool ResponseGuard { get; private set; }

        /// <summary>Games per scenario from --seeds, or null for the single-game response mode. Unit: games per scenario. Range: 1 to 64.</summary>
        public int? Seeds { get; private set; }

        /// <summary>Baseline response records from --from-a. Range: file path, or empty.</summary>
        public string FromA { get; private set; } = string.Empty;

        /// <summary>Candidate response records from --from-b. Range: file path, or empty.</summary>
        public string FromB { get; private set; } = string.Empty;

        /// <summary>True when --out was given (the response mode writes its JSON Lines file only then).</summary>
        public bool OutGiven { get; private set; }

        /// <summary>True when --response was given: run the scripted-opponent scenarios (see <see cref="ResponseRunner"/>).</summary>
        public bool Response { get; private set; }

        /// <summary>True when --fights was given: play the equal-value fight sweep (see <see cref="FightCoordinator"/>); with --worker, play a chunk of its fights.</summary>
        public bool Fights { get; private set; }

        /// <summary>True when --predict-fights was given: score the fight predictor against measured fights (see <see cref="PredictRunner"/>).</summary>
        public bool PredictFights { get; private set; }

        /// <summary>Path from --from (--predict-fights: a fights.jsonl to evaluate instead of running the sweep), or empty. Range: any readable file path.</summary>
        public string From { get; private set; } = string.Empty;

        /// <summary>True when --pool was given: play the candidate (--profile-b) against the opponent pool (see <see cref="PoolRunner"/>).</summary>
        public bool Pool { get; private set; }

        /// <summary>True when --behaviour was given: play paired games with the summary observer and evaluate the behaviour checks (see <see cref="BehaviourRunner"/>).</summary>
        public bool Behaviour { get; private set; }

        /// <summary>True when --balance was given: self-play with the summary observer and write the balance report (see <see cref="BalanceRunner"/>).</summary>
        public bool Balance { get; private set; }

        /// <summary>True when --summary was given (workers): attach the read-only summary observer and write its per-slot summary to the record.</summary>
        public bool Summary { get; private set; }

        /// <summary>Pool member ID from --pool-member (pool workers), or empty. Range: a member ID of pool.json.</summary>
        public string PoolMember { get; private set; } = string.Empty;

        /// <summary>Pool stage from --stage: "1", "2" or "all"; empty means "1". Range: those three values.</summary>
        public string Stage { get; private set; } = string.Empty;

        /// <summary>Pairs per cell from --pairs (pool), or null for the stage's value from pool.json. Unit: pairs. Range: 2 to 1000, even.</summary>
        public int? Pairs { get; private set; }

        /// <summary>Check IDs from --checks (behaviour), or null for every enabled check. Unit: check IDs.</summary>
        public IReadOnlyList<string>? Checks { get; private set; }

        /// <summary>Faction ID from --paired-faction (behaviour only): the paired test judges only the slot-games whose slot plays this faction (rts/docs/specs/ai_reef_runner_defence.md 4.1), or empty for no filter. Range: a faction of the data set (checked by the runner).</summary>
        public string PairedFaction { get; private set; } = string.Empty;

        /// <summary>Faction ID from --candidate-faction (behaviour, and the workers and --trace --paired it starts): the candidate profile plays only the seat of this faction, the other seat plays the baseline (ai_water_wave.md 3.1), or empty for the plain paired layout. Range: a faction of the data set (checked by the runner).</summary>
        public string CandidateFaction { get; private set; } = string.Empty;

        /// <summary>True when --wave-observe was given (behaviour, and the workers and --trace it starts): attach the wave metric collector, which adds a "wave" member to each slot summary (ai_water_wave.md 3.2).</summary>
        public bool WaveObserve { get; private set; }

        /// <summary>Path from --fights-from (balance: a fights.jsonl to read the predictor accuracy from instead of running the sweep), or empty. Range: any readable file path.</summary>
        public string FightsFrom { get; private set; } = string.Empty;

        /// <summary>Path from --fight-settings (--fights, --predict-fights and fight workers): the fight settings file to use instead of scripts/fights/fights.json inside --data, or empty. Range: any readable file path.</summary>
        public string FightSettingsPath { get; private set; } = string.Empty;

        /// <summary>Profile ID from --baseline-profile (--predict-fights): the profile whose predictions the bars compare with, or empty. Range: a file name under rts/data/ai without .json.</summary>
        public string BaselineProfile { get; private set; } = string.Empty;

        /// <summary>Kite factor from --predict-kite-factor (--predict-fights only): the predictor's share of damage per second against an enemy that kites the unit, or null when the flag is absent. Unit: fraction. Range: 0 to 1.</summary>
        public Fix64? PredictKiteFactor { get; private set; }

        /// <summary>The text of --predict-kite-factor as typed, for the PREDICT line; empty when the flag is absent. Range: decimal text of 0 to 1.</summary>
        public string PredictKiteFactorText { get; private set; } = string.Empty;

        /// <summary>True when --strict was given: a failed fight check exits 2.</summary>
        public bool Strict { get; private set; }

        /// <summary>True when --paired was given (ladder, ladder workers and --trace with --profile-a/--profile-b): the paired layout of balance_measurement.md M.1.2.</summary>
        public bool Paired { get; private set; }

        /// <summary>True when --non-regression was given: the ladder bar is ladder_non_regression_fraction_min instead of ladder_candidate_win_fraction_min.</summary>
        public bool NonRegression { get; private set; }

        /// <summary>Baseline profile ID from --profile-a (ladder and ladder workers), or empty. Range: a file name under rts/data/ai without .json.</summary>
        public string ProfileA { get; private set; } = string.Empty;

        /// <summary>Candidate profile ID from --profile-b (ladder and ladder workers), or empty. Range: a file name under rts/data/ai without .json.</summary>
        public string ProfileB { get; private set; } = string.Empty;

        /// <summary>Profile of the AI under test from --profile (response mode), or empty. Range: a file name under rts/data/ai without .json.</summary>
        public string Profile { get; private set; } = string.Empty;

        /// <summary>Only scenario script file name from --only (response mode), or empty for every scenario.</summary>
        public string Only { get; private set; } = string.Empty;

        /// <summary>Path from --raid-trace (response mode with --only naming a raid scenario): where to write the worker-raid trace, or empty for none. Range: any writable file path.</summary>
        public string RaidTrace { get; private set; } = string.Empty;

        /// <summary>True when --raid-observe was given (response mode): also record the raid observation (RaidObservation.cs) of each raid scenario. Opt-in, read only, off by default.</summary>
        public bool RaidObserve { get; private set; }

        /// <summary>True when --trace was given: play one game and write its timeline (see <see cref="GameTrace"/>); needs --map and --matchup.</summary>
        public bool Trace { get; private set; }

        /// <summary>True when --threat-grid was given: a trace also prints both threat layers at each sample for every player whose profile has use_threat_map (ai_threat_map.md 3.5). Unit: boolean.</summary>
        public bool ThreatGrid { get; private set; }

        /// <summary>Trace: game index within the cell from --game; 0 is the game a batch plays first. Unit: games. Range: 0 upward.</summary>
        public int TraceGame { get; private set; }

        /// <summary>Worker: map ID of the cell.</summary>
        public string WorkerMap { get; private set; } = string.Empty;

        /// <summary>Worker: matchup ID of the cell.</summary>
        public string WorkerMatchup { get; private set; } = string.Empty;

        /// <summary>Worker: first game index. Unit: games. Range: 0 upward.</summary>
        public int WorkerFirst { get; private set; }

        /// <summary>Worker: number of games. Unit: games. Range: 1 upward.</summary>
        public int WorkerCount { get; private set; }

        /// <summary>Worker: the HQ floor trial "&lt;attacker faction&gt;:&lt;unit&gt;:&lt;defender faction&gt;:&lt;rooted|uprooted&gt;", or empty for a game worker.</summary>
        public string WorkerHqFloor { get; private set; } = string.Empty;

        /// <summary>Hidden test switch (--test-fault), or empty. See <see cref="FaultPerturb"/> and <see cref="FaultWorkerExit"/>.</summary>
        public string TestFault { get; private set; } = string.Empty;

        /// <summary>Worker: true when this call is a determinism re-run (--rerun), which the perturb fault acts on.</summary>
        public bool WorkerIsRerun { get; private set; }

        /// <summary>True when the argument list asks for a batch or worker run.</summary>
        /// <param name="args">Command-line arguments.</param>
        public static bool IsBatchMode(string[] args)
        {
            return Array.IndexOf(args, "--batch") >= 0 || Array.IndexOf(args, "--worker") >= 0 || Array.IndexOf(args, "--trace") >= 0
                || Array.IndexOf(args, "--ladder") >= 0 || Array.IndexOf(args, "--response") >= 0 || Array.IndexOf(args, "--fights") >= 0
                || Array.IndexOf(args, "--predict-fights") >= 0 || Array.IndexOf(args, "--pool") >= 0 || Array.IndexOf(args, "--behaviour") >= 0
                || Array.IndexOf(args, "--balance") >= 0 || Array.IndexOf(args, "--response-guard") >= 0;
        }

        /// <summary>Parses the arguments; throws <see cref="HarnessException"/> on anything unexpected.</summary>
        /// <param name="args">The arguments after the program name.</param>
        public static BatchOptions Parse(string[] args)
        {
            BatchOptions options = new BatchOptions();
            options.IsWorker = Array.IndexOf(args, "--worker") >= 0;
            if (options.IsWorker && Array.IndexOf(args, "--batch") >= 0)
            {
                throw new HarnessException("--batch and --worker cannot be combined. " + Usage);
            }
            for (int i = 0; i < args.Length; i++)
            {
                // Flag being read.
                string flag = args[i];
                switch (flag)
                {
                    case "--batch":
                    case "--worker":
                        continue;
                    case "--trace":
                        options.Trace = true;
                        continue;
                    case "--threat-grid":
                        options.ThreatGrid = true;
                        continue;
                    case "--ladder":
                        options.Ladder = true;
                        continue;
                    case "--response":
                        options.Response = true;
                        continue;
                    case "--response-guard":
                        options.ResponseGuard = true;
                        continue;
                    case "--fights":
                        options.Fights = true;
                        continue;
                    case "--predict-fights":
                        options.PredictFights = true;
                        continue;
                    case "--strict":
                        options.Strict = true;
                        continue;
                    case "--pool":
                        options.Pool = true;
                        continue;
                    case "--behaviour":
                        options.Behaviour = true;
                        continue;
                    case "--balance":
                        options.Balance = true;
                        continue;
                    case "--summary":
                        options.Summary = true;
                        continue;
                    case "--wave-observe":
                        options.WaveObserve = true;
                        continue;
                    case "--non-regression":
                        options.NonRegression = true;
                        continue;
                    case "--paired":
                        options.Paired = true;
                        continue;
                    case "--ci":
                        options.Ci = true;
                        continue;
                    case "--report-only":
                        options.ReportOnly = true;
                        continue;
                    case "--raid-observe":
                        options.RaidObserve = true;
                        continue;
                    case "--rerun":
                        options.WorkerIsRerun = true;
                        continue;
                    case "--data":
                    case "--games":
                    case "--jobs":
                    case "--maps":
                    case "--matchups":
                    case "--seed":
                    case "--max-game-seconds":
                    case "--verify":
                    case "--out":
                    case "--map":
                    case "--matchup":
                    case "--first":
                    case "--game":
                    case "--count":
                    case "--hq-floor":
                    case "--test-fault":
                    case "--profile-a":
                    case "--profile-b":
                    case "--profile":
                    case "--only":
                    case "--raid-trace":
                    case "--from":
                    case "--seeds":
                    case "--from-a":
                    case "--from-b":
                    case "--pool-member":
                    case "--stage":
                    case "--pairs":
                    case "--checks":
                    case "--paired-faction":
                    case "--candidate-faction":
                    case "--fights-from":
                    case "--fight-settings":
                    case "--baseline-profile":
                    case "--predict-kite-factor":
                        break;
                    default:
                        throw new HarnessException("unknown argument '" + flag + "' in batch mode. " + Usage);
                }
                if (i + 1 >= args.Length)
                {
                    throw new HarnessException(flag + " needs a value. " + Usage);
                }
                // The flag's value.
                string value = args[++i];
                switch (flag)
                {
                    case "--data":
                        options.DataDirectory = value;
                        break;
                    case "--games":
                        options.Games = ParseInt(flag, value, 1, 5000);
                        break;
                    case "--jobs":
                        options.Jobs = ParseInt(flag, value, 1, 64);
                        break;
                    case "--maps":
                        options.Maps = SplitList(value);
                        break;
                    case "--matchups":
                        options.Matchups = SplitList(value);
                        break;
                    case "--seed":
                        if (!ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
                        {
                            throw new HarnessException("--seed must be a whole number from 0 to 18446744073709551615 (found '" + value + "')");
                        }
                        options.Seed = seed;
                        break;
                    case "--max-game-seconds":
                        options.MaxGameSeconds = ParseInt(flag, value, 1, 7200);
                        break;
                    case "--verify":
                        options.Verify = ParseInt(flag, value, 0, 10);
                        break;
                    case "--out":
                        options.OutDirectory = value;
                        options.OutGiven = true;
                        break;
                    case "--seeds":
                        options.Seeds = ParseInt(flag, value, 1, 64);
                        break;
                    case "--from-a":
                        options.FromA = value;
                        break;
                    case "--from-b":
                        options.FromB = value;
                        break;
                    case "--map":
                        options.WorkerMap = value;
                        break;
                    case "--matchup":
                        options.WorkerMatchup = value;
                        break;
                    case "--game":
                        options.TraceGame = ParseInt(flag, value, 0, int.MaxValue);
                        break;
                    case "--first":
                        options.WorkerFirst = ParseInt(flag, value, 0, int.MaxValue);
                        break;
                    case "--count":
                        options.WorkerCount = ParseInt(flag, value, 1, int.MaxValue);
                        break;
                    case "--hq-floor":
                        options.WorkerHqFloor = value;
                        break;
                    case "--profile-a":
                        options.ProfileA = value;
                        break;
                    case "--profile-b":
                        options.ProfileB = value;
                        break;
                    case "--profile":
                        options.Profile = value;
                        break;
                    case "--only":
                        options.Only = value;
                        break;
                    case "--raid-trace":
                        options.RaidTrace = value;
                        break;
                    case "--from":
                        options.From = value;
                        break;
                    case "--pool-member":
                        options.PoolMember = value;
                        break;
                    case "--stage":
                        if (value != "1" && value != "2" && value != "all")
                        {
                            throw new HarnessException("--stage must be 1, 2 or all (found '" + value + "')");
                        }
                        options.Stage = value;
                        break;
                    case "--pairs":
                        options.Pairs = ParseInt(flag, value, 2, 1000);
                        if (options.Pairs % 2 != 0)
                        {
                            throw new HarnessException("--pairs must be even (found '" + value + "')");
                        }
                        break;
                    case "--checks":
                        options.Checks = SplitList(value);
                        break;
                    case "--paired-faction":
                        options.PairedFaction = value;
                        break;
                    case "--candidate-faction":
                        options.CandidateFaction = value;
                        break;
                    case "--fights-from":
                        options.FightsFrom = value;
                        break;
                    case "--fight-settings":
                        options.FightSettingsPath = value;
                        break;
                    case "--baseline-profile":
                        options.BaselineProfile = value;
                        break;
                    case "--predict-kite-factor":
                        options.PredictKiteFactor = ParseUnitFraction(flag, value);
                        options.PredictKiteFactorText = value;
                        break;
                    default:
                        options.TestFault = value;
                        break;
                }
            }
            if (options.DataDirectory.Length == 0)
            {
                throw new HarnessException("--data is required. " + Usage);
            }
            if (options.Ci && options.Games != null)
            {
                throw new HarnessException("--ci and --games cannot be combined. " + Usage);
            }
            if (options.Ladder && (options.ProfileA.Length == 0 || options.ProfileB.Length == 0))
            {
                throw new HarnessException("--ladder needs --profile-a and --profile-b. " + Usage);
            }
            if (options.Paired && options.ProfileA.Length == 0)
            {
                throw new HarnessException("--paired needs --ladder (or --trace or a ladder worker) with --profile-a and --profile-b. " + Usage);
            }
            if (options.Paired && options.NonRegression)
            {
                throw new HarnessException("--paired and --non-regression cannot be combined: the pool gate is the non-regression test in paired mode. " + Usage);
            }
            if (options.Pool && options.ProfileB.Length == 0)
            {
                throw new HarnessException("--pool needs --profile-b (the candidate). " + Usage);
            }
            if (options.Behaviour && (options.ProfileA.Length == 0 || options.ProfileB.Length == 0))
            {
                throw new HarnessException("--behaviour needs --profile-a and --profile-b. " + Usage);
            }
            if (options.PredictKiteFactor != null && !options.PredictFights)
            {
                throw new HarnessException("--predict-kite-factor is allowed only with --predict-fights. " + Usage);
            }
            if (options.PairedFaction.Length > 0 && !options.Behaviour)
            {
                throw new HarnessException("--paired-faction is allowed only with --behaviour. " + Usage);
            }
            if (options.CandidateFaction.Length > 0 && !options.Behaviour && !options.IsWorker && !options.Trace)
            {
                throw new HarnessException("--candidate-faction is allowed only with --behaviour. " + Usage);
            }
            if (options.CandidateFaction.Length > 0 && options.Behaviour && options.PairedFaction != options.CandidateFaction)
            {
                throw new HarnessException("--candidate-faction needs --paired-faction naming the same faction (found --paired-faction '" + options.PairedFaction + "'). " + Usage);
            }
            if (options.WaveObserve && !options.Behaviour && !options.IsWorker)
            {
                throw new HarnessException("--wave-observe is allowed only with --behaviour. " + Usage);
            }
            if (options.Response && options.Profile.Length == 0)
            {
                throw new HarnessException("--response needs --profile. " + Usage);
            }
            if (options.ResponseGuard && (options.FromA.Length == 0 || options.FromB.Length == 0))
            {
                throw new HarnessException("--response-guard needs --from-a and --from-b. " + Usage);
            }
            if (options.RaidTrace.Length > 0 && (!options.Response || options.Only.Length == 0 || options.Seeds != null))
            {
                throw new HarnessException("--raid-trace needs --response with --only and no --seeds. " + Usage);
            }
            if (options.RaidObserve && !options.Response)
            {
                throw new HarnessException("--raid-observe is allowed only with --response. " + Usage);
            }
            if (options.Seeds != null && !options.Response)
            {
                throw new HarnessException("--seeds is allowed only with --response. " + Usage);
            }
            if (options.ProfileA.Length > 0 != (options.ProfileB.Length > 0) && !options.Pool)
            {
                throw new HarnessException("--profile-a and --profile-b go together. " + Usage);
            }
            if (options.Trace && (options.WorkerMap.Length == 0 || options.WorkerMatchup.Length == 0))
            {
                throw new HarnessException("--trace needs --map and --matchup. " + Usage);
            }
            if (options.IsWorker && options.Fights && options.WorkerHqFloor.Length == 0 && options.WorkerCount == 0)
            {
                throw new HarnessException("a fight worker needs --first and --count, or --hq-floor. " + Usage);
            }
            if (options.IsWorker && !options.Fights && !options.Response && options.WorkerHqFloor.Length == 0 && (options.WorkerMap.Length == 0 || options.WorkerMatchup.Length == 0 || options.WorkerCount == 0))
            {
                throw new HarnessException("a game worker needs --map, --matchup and --count. " + Usage);
            }
            return options;
        }

        /// <summary>Parses a whole number in [min, max] or throws a HarnessException naming the flag.</summary>
        private static int ParseInt(string flag, string value, int min, int max)
        {
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number < min || number > max)
            {
                throw new HarnessException(flag + " must be a whole number from " + min.ToString(CultureInfo.InvariantCulture) + " to "
                    + max.ToString(CultureInfo.InvariantCulture) + " (found '" + value + "')");
            }
            return number;
        }

        /// <summary>Parses decimal text of a fraction from 0 to 1 (Fix64.Parse) or throws a HarnessException naming the flag.</summary>
        private static Fix64 ParseUnitFraction(string flag, string value)
        {
            // The parsed value. Unit: fraction. Range: 0 to 1 when accepted.
            Fix64 parsed;
            try
            {
                parsed = Fix64.Parse(value);
            }
            catch (FormatException)
            {
                throw new HarnessException(flag + " must be a decimal number from 0 to 1 (found '" + value + "')");
            }
            if (parsed < Fix64.Zero || parsed > Fix64.One)
            {
                throw new HarnessException(flag + " must be a decimal number from 0 to 1 (found '" + value + "')");
            }
            return parsed;
        }

        /// <summary>Splits a comma list into non-empty trimmed entries.</summary>
        private static List<string> SplitList(string value)
        {
            // Entries in the order given.
            List<string> list = new List<string>();
            foreach (string part in value.Split(','))
            {
                if (part.Trim().Length > 0)
                {
                    list.Add(part.Trim());
                }
            }
            return list;
        }
    }
}
