// rts/tests/Sim.Tests/Harness/WaterWaveHarnessTests.cs
// Acceptance tests H-1 to H-8 of rts/docs/specs/ai_water_wave.md section 4: the candidate-only seat (--candidate-faction: seat rule, option errors, records and play) and the wave observer (--wave-observe:
// WaveMetricsCollector's cast rows, opportunities, rejected casts, flooded damage and trades). The collector tests build a real greybox_1v1 simulation, spawn units by script and step it with the collector attached.
// Part of Rts.Sim.Tests.
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Water;
using Rts.Sim.Teams;
using Rts.Sim.Terrain;
using Rts.Sim.Tests.Data;
using Rts.Sim.Units;
using Rts.Tools.BalanceHarness;

namespace Rts.Sim.Tests.Harness
{
    /// <summary>Tests of --candidate-faction and --wave-observe.</summary>
    [TestFixture]
    public class WaterWaveHarnessTests
    {
        /// <summary>Player 0.</summary>
        private static readonly PlayerId P0 = new PlayerId(0);

        /// <summary>Player 1.</summary>
        private static readonly PlayerId P1 = new PlayerId(1);

        /// <summary>Loaded data, shared by the tests.</summary>
        private static DataSet? _data;

        /// <summary>The shipped data set.</summary>
        private static DataSet Data => _data ??= TestData.LoadAll();

        /// <summary>The shipped ai_eval.json.</summary>
        private static AiEvalSettings Settings => AiEvalSettings.Parse(File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "scripts", "ai_eval", "ai_eval.json")));

        /// <summary>Next sequence number of a script command. Unit: counter. Range: 0 upward.</summary>
        private uint _sequence;

        /// <summary>A started greybox_1v1 water-versus-water simulation with P0's HQ at (7, 7).</summary>
        private Simulation Scene()
        {
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(P0, new TeamId(0), "water", "A"),
                new PlayerSetup(P1, new TeamId(1), "water", "B"),
            };
            Simulation sim = new Simulation(new SimulationConfig(Data.CreateMatchSettings(1234), Data.Content, players, BuiltInMechanics.CreateRegistry(), Data.Tuning, Data.RequireMap("greybox_1v1")));
            sim.Start();
            Spawn(sim, "water.grand_shell", P0, "7", "7");
            return sim;
        }

        /// <summary>Spawns a unit with a script command, steps once and returns its ID.</summary>
        private EntityId Spawn(Simulation sim, string definition, PlayerId owner, string x, string y)
        {
            sim.Submit(new SpawnUnitCommand(sim.Clock.Tick, PlayerId.None, _sequence++, definition, owner, new FixVec2(Fix64.Parse(x), Fix64.Parse(y))));
            sim.Step();
            foreach (SimEvent evt in sim.Events.Current)
            {
                if (evt is UnitSpawnedEvent spawned)
                {
                    return spawned.Unit;
                }
            }
            throw new AssertionException("spawn of " + definition + " failed");
        }

        /// <summary>M2-2's scene: a Tidecaller for P0 at (18.5, 17.5) and three Pummelers and a Brinecaster for P1.</summary>
        private EntityId WaveScene(Simulation sim, int pummelers = 3)
        {
            EntityId caster = Spawn(sim, "water.tidecaller", P0, "18.5", "17.5");
            Spawn(sim, "water.grasper", P1, "21.5", "17.5");
            if (pummelers > 1)
            {
                Spawn(sim, "water.grasper", P1, "22.5", "17.5");
                Spawn(sim, "water.grasper", P1, "23.5", "18.5");
            }
            if (pummelers > 2)
            {
                Spawn(sim, "water.ink_lobber", P1, "18.5", "19.5");
            }
            return caster;
        }

        /// <summary>Removes every unit of P1 with script commands (one step), so the Tidecaller of a long scene is not killed by the scene's enemies.</summary>
        private void ClearEnemies(Simulation sim, WaveMetricsCollector collector)
        {
            // Units to remove, collected first because the step changes the collection.
            List<EntityId> doomed = new List<EntityId>();
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.Owner == P1)
                {
                    doomed.Add(unit.Id);
                }
            }
            foreach (EntityId id in doomed)
            {
                sim.Submit(new RemoveUnitCommand(sim.Clock.Tick, PlayerId.None, _sequence++, id));
            }
            Run(sim, collector, 1);
        }

        /// <summary>A collector begun on the scene.</summary>
        private static WaveMetricsCollector Begin(Simulation sim)
        {
            WaveMetricsCollector collector = new WaveMetricsCollector(Settings);
            collector.Begin(sim);
            return collector;
        }

        /// <summary>Steps the simulation <paramref name="steps"/> times with the collector attached.</summary>
        private static void Run(Simulation sim, WaveMetricsCollector collector, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                sim.Step();
                collector.Observe(sim, sim.Clock.Tick - 1, sim.Events.Current);
            }
        }

        /// <summary>Submits a Wave cast for P0 on the current tick and steps once with the collector attached.</summary>
        private void Cast(Simulation sim, WaveMetricsCollector collector, EntityId caster, string x, string y)
        {
            sim.Submit(new CastWaveCommand(sim.Clock.Tick, P0, _sequence++, caster, new FixVec2(Fix64.Parse(x), Fix64.Parse(y))));
            Run(sim, collector, 1);
        }

        /// <summary>H-1: the seat rule with a candidate faction: games 0 to 3 of skai_vs_water and 0 and 1 of water_vs_water, and the empty faction equals the old rule.</summary>
        [Test]
        public void CandidateFaction_SeatRule()
        {
            // Profiles of slot 0 and slot 1 of a game as "a/b" text for the candidate faction water.
            string Seats(string matchup, int game, string candidateFaction)
            {
                return GameRunner.PairedProfileInSlot(game, 0, "a", "b", GameRunner.FactionInSlot(matchup, game / 2, 0), candidateFaction) + "/"
                    + GameRunner.PairedProfileInSlot(game, 1, "a", "b", GameRunner.FactionInSlot(matchup, game / 2, 1), candidateFaction);
            }
            Assert.That(Seats("skai_vs_water", 0, "water"), Is.EqualTo("a/a"));
            Assert.That(Seats("skai_vs_water", 1, "water"), Is.EqualTo("a/b"));
            Assert.That(Seats("skai_vs_water", 2, "water"), Is.EqualTo("b/a"));
            Assert.That(Seats("skai_vs_water", 3, "water"), Is.EqualTo("a/a"));
            Assert.That(Seats("water_vs_water", 0, "water"), Is.EqualTo("b/a"));
            Assert.That(Seats("water_vs_water", 1, "water"), Is.EqualTo("a/b"));
            foreach (string matchup in new[] { "skai_vs_water", "water_vs_water" })
            {
                for (int game = 0; game < 4; game++)
                {
                    for (int slot = 0; slot < 2; slot++)
                    {
                        Assert.That(GameRunner.PairedProfileInSlot(game, slot, "a", "b", GameRunner.FactionInSlot(matchup, game / 2, slot), string.Empty), Is.EqualTo(GameRunner.PairedProfileInSlot(game, slot, "a", "b")));
                    }
                }
            }
        }

        /// <summary>H-2: --candidate-faction without --behaviour, without --paired-faction, with another --paired-faction, or with an unknown faction is an error naming the flag.</summary>
        [Test]
        public void CandidateFaction_Errors()
        {
            HarnessException ladder = Expect.Throws<HarnessException>(() => BatchOptions.Parse(new[] { "--data", "d", "--ladder", "--profile-a", "a", "--profile-b", "b", "--candidate-faction", "water" }));
            Assert.That(ladder.Message, Does.Contain("--candidate-faction"));
            HarnessException none = Expect.Throws<HarnessException>(() => BatchOptions.Parse(new[] { "--data", "d", "--behaviour", "--profile-a", "a", "--profile-b", "b", "--candidate-faction", "water" }));
            Assert.That(none.Message, Does.Contain("--candidate-faction"));
            HarnessException other = Expect.Throws<HarnessException>(() => BatchOptions.Parse(new[] { "--data", "d", "--behaviour", "--profile-a", "a", "--profile-b", "b", "--candidate-faction", "water", "--paired-faction", "skai" }));
            Assert.That(other.Message, Does.Contain("--candidate-faction"));
            BatchOptions ok = BatchOptions.Parse(new[] { "--data", "d", "--behaviour", "--profile-a", "a", "--profile-b", "b", "--candidate-faction", "water", "--paired-faction", "water", "--wave-observe" });
            Assert.That(ok.CandidateFaction, Is.EqualTo("water"));
            Assert.That(ok.WaveObserve, Is.True);
            HarnessException wave = Expect.Throws<HarnessException>(() => BatchOptions.Parse(new[] { "--data", "d", "--ladder", "--profile-a", "a", "--profile-b", "b", "--wave-observe" }));
            Assert.That(wave.Message, Does.Contain("--wave-observe"));
            string folder = Path.Combine(HarnessTestSupport.NewFolder(), "out");
            int exit = HarnessTestSupport.Run(new[] { "--data", TestData.FindDataDirectory(), "--behaviour", "--profile-a", "aggressive_s5", "--profile-b", "aggressive_s5", "--games", "4", "--matchups", "water_vs_water",
                "--max-game-seconds", "60", "--jobs", "1", "--paired-faction", "no_such_faction", "--candidate-faction", "no_such_faction", "--out", folder }, out string stdout, out string stderr);
            Assert.That(exit, Is.EqualTo(1), stdout);
            Assert.That(stderr, Does.Contain("--paired-faction").Or.Contain("--candidate-faction"));
            int exit2 = HarnessTestSupport.Run(new[] { "--data", TestData.FindDataDirectory(), "--behaviour", "--profile-a", "aggressive_s5", "--profile-b", "aggressive_s5", "--games", "4", "--matchups", "water_vs_water",
                "--max-game-seconds", "60", "--jobs", "1", "--paired-faction", "water", "--candidate-faction", "water", "--out", folder + "2" }, out string stdout2, out string stderr2);
            Assert.That(exit2 == 0 || exit2 == 2, Is.True, stdout2 + stderr2);
            int exit3 = HarnessTestSupport.Run(new[] { "--data", TestData.FindDataDirectory(), "--behaviour", "--profile-a", "aggressive_s5", "--profile-b", "aggressive_s5", "--games", "4", "--matchups", "water_vs_water",
                "--max-game-seconds", "60", "--jobs", "1", "--paired-faction", "skai", "--candidate-faction", "skai", "--out", folder + "3" }, out string stdout3, out string stderr3);
            Assert.That(exit3 == 0 || exit3 == 2, Is.True, stdout3 + stderr3);
        }

        /// <summary>H-3: skai_vs_water games 0 and 1 with the candidate only on Water: game 0 has the baseline in both seats and the hash of the all-baseline game and a "candidate_faction" key; game 1 has the candidate in slot 1.</summary>
        [Test]
        public void CandidateFaction_RecordsAndPlay()
        {
            GameRecord zero = GameRunner.PlayLadder(Data, "prototype_1v1", "skai_vs_water", 0, 20261117UL, "aggressive_s5_rxdd", "aggressive_s5_rxdd_tcw", 30, true, 0UL, null, null, "water");
            GameRecord same = GameRunner.PlayLadder(Data, "prototype_1v1", "skai_vs_water", 0, 20261117UL, "aggressive_s5_rxdd", "aggressive_s5_rxdd", 30, true);
            Assert.That(zero.Slot0Profile, Is.EqualTo("aggressive_s5_rxdd"));
            Assert.That(zero.Slot1Profile, Is.EqualTo("aggressive_s5_rxdd"));
            Assert.That(zero.StateHash, Is.EqualTo(same.StateHash));
            Assert.That(zero.ToJsonLine(), Does.Contain("\"candidate_slot\":0,\"candidate_faction\":\"water\""));
            Assert.That(same.ToJsonLine(), Does.Not.Contain("candidate_faction"));
            GameRecord one = GameRunner.PlayLadder(Data, "prototype_1v1", "skai_vs_water", 1, 20261117UL, "aggressive_s5_rxdd", "aggressive_s5_rxdd_tcw", 30, true, 0UL, null, null, "water");
            Assert.That(one.Slot0Profile, Is.EqualTo("aggressive_s5_rxdd"));
            Assert.That(one.Slot1Profile, Is.EqualTo("aggressive_s5_rxdd_tcw"));
            Assert.That(GameRecord.Parse(one.ToJsonLine()).CandidateFaction, Is.EqualTo("water"));
        }

        /// <summary>H-4: a 30 s paired game with and without the wave collector gives the same record once the "wave" members are removed, and the same state hash and play signature.</summary>
        [Test]
        public void WaveObserve_OffUnchanged()
        {
            AiEvalSettings settings = Settings;
            GameRecord off = GameRunner.PlayLadder(Data, "prototype_1v1", "skai_vs_water", 1, 20261117UL, "aggressive_s5_rxdd", "aggressive_s5_rxdd_tcw", 30, true, 0UL, null, settings.NewObserver(false), "water");
            GameRecord on = GameRunner.PlayLadder(Data, "prototype_1v1", "skai_vs_water", 1, 20261117UL, "aggressive_s5_rxdd", "aggressive_s5_rxdd_tcw", 30, true, 0UL, null, settings.NewObserver(true), "water");
            Assert.That(off.ToJsonLine(), Does.Not.Contain("\"wave\""));
            Assert.That(on.ToJsonLine(), Does.Contain("\"wave\":{\"opportunity_seconds\":"));
            Assert.That(Regex.Replace(on.ToJsonLine(), ",\"wave\":\\{[^{}]*\\}", string.Empty), Is.EqualTo(off.ToJsonLine()));
            Assert.That(on.StateHash, Is.EqualTo(off.StateHash));
            Assert.That(on.PlaySignature, Is.EqualTo(off.PlaySignature));
            Assert.That(GameRecord.Parse(on.ToJsonLine()).Summary1!.Wave, Is.Not.Null);
        }

        /// <summary>H-5: one cast of the melee ball gives the row [T, 0, 6, 6, 6, 1, 0, 0] (the scene's enemies are removed by script after the cast, because they kill the Tidecaller within 10 s otherwise); with the caster removed 100 ticks later survived is 0; observation that stops 100 ticks after the cast gives -1.</summary>
        [Test]
        public void WaveObserver_CastRow()
        {
            Simulation sim = Scene();
            EntityId caster = WaveScene(sim);
            WaveMetricsCollector collector = Begin(sim);
            // The tick of the cast. Unit: ticks.
            int castTick = sim.Clock.Tick;
            Cast(sim, collector, caster, "22.5", "17.5");
            ClearEnemies(sim, collector);
            Run(sim, collector, 199);
            WaveMetrics slot0 = collector.Results(sim.Clock.Tick - 1)[0];
            Assert.That(slot0.Casts.Count, Is.EqualTo(1));
            Assert.That(slot0.Casts[0], Is.EqualTo(new[] { castTick, 0, 6, 6, 6, 1, 0, 0 }));
            Assert.That(collector.Results(sim.Clock.Tick - 1)[1].Casts, Is.Empty);

            Simulation removed = Scene();
            EntityId caster2 = WaveScene(removed);
            WaveMetricsCollector collector2 = Begin(removed);
            Cast(removed, collector2, caster2, "22.5", "17.5");
            ClearEnemies(removed, collector2);
            Run(removed, collector2, 98);
            removed.Submit(new RemoveUnitCommand(removed.Clock.Tick, PlayerId.None, _sequence++, caster2));
            Run(removed, collector2, 101);
            Assert.That(collector2.Results(removed.Clock.Tick - 1)[0].Casts[0][5], Is.EqualTo(0));

            Simulation stopped = Scene();
            EntityId caster3 = WaveScene(stopped);
            WaveMetricsCollector collector3 = Begin(stopped);
            Cast(stopped, collector3, caster3, "22.5", "17.5");
            ClearEnemies(stopped, collector3);
            Run(stopped, collector3, 98);
            Assert.That(collector3.Results(stopped.Clock.Tick - 1)[0].Casts[0][5], Is.EqualTo(-1));
        }

        /// <summary>H-6: two Pummelers in the strip for three sampled seconds and then the cast give 3 opportunity seconds, 1 episode and 1 converted; one Pummeler gives all zero.</summary>
        [Test]
        public void WaveObserver_Opportunity()
        {
            Simulation sim = Scene();
            EntityId caster = Spawn(sim, "water.tidecaller", P0, "18.5", "17.5");
            Spawn(sim, "water.grasper", P1, "21.5", "17.5");
            Spawn(sim, "water.grasper", P1, "22.5", "17.5");
            WaveMetricsCollector collector = Begin(sim);
            // Samples fall on the multiples of 20 ticks: run to tick 60 (samples at 20, 40 and 60), then cast.
            Run(sim, collector, 60 - sim.Clock.Tick);
            Cast(sim, collector, caster, "22.5", "17.5");
            Run(sim, collector, 100);
            WaveMetrics slot0 = collector.Results(sim.Clock.Tick - 1)[0];
            Assert.That(slot0.OpportunitySeconds, Is.EqualTo(3));
            Assert.That(slot0.OpportunityEpisodes, Is.EqualTo(1));
            Assert.That(slot0.EpisodesWithCast, Is.EqualTo(1));

            Simulation single = Scene();
            Spawn(single, "water.tidecaller", P0, "18.5", "17.5");
            Spawn(single, "water.grasper", P1, "21.5", "17.5");
            WaveMetricsCollector collector2 = Begin(single);
            Run(single, collector2, 100);
            WaveMetrics alone = collector2.Results(single.Clock.Tick - 1)[0];
            Assert.That(alone.OpportunitySeconds, Is.EqualTo(0));
            Assert.That(alone.OpportunityEpisodes, Is.EqualTo(0));
            Assert.That(alone.EpisodesWithCast, Is.EqualTo(0));
        }

        /// <summary>H-7: a cast command for a caster on cooldown is rejected by the simulation and counted once.</summary>
        [Test]
        public void WaveObserver_RejectedCast()
        {
            Simulation sim = Scene();
            EntityId caster = WaveScene(sim);
            WaveMetricsCollector collector = Begin(sim);
            Cast(sim, collector, caster, "22.5", "17.5");
            Cast(sim, collector, caster, "22.5", "17.5");
            WaveMetrics slot0 = collector.Results(sim.Clock.Tick - 1)[0];
            Assert.That(slot0.RejectedCasts, Is.EqualTo(1));
            Assert.That(slot0.Casts.Count, Is.EqualTo(1));
        }

        /// <summary>H-8: hits from a Grasper on own water count as damage from own water (and as damage taken on dry ground for its enemy), the enemy's hits the other way; the dead Grasper's cost is its owner's army value lost, a killed Tender adds nothing.</summary>
        [Test]
        public void WaveObserver_FloodedDamageAndTrades()
        {
            Simulation sim = Scene();
            Spawn(sim, "water.tidepool", P0, "20.5", "17.5");
            TerrainGrid grid = sim.Terrain;
            // Tile found next to the Tidepool that holds P0's water, and its dry neighbour; -1 until found.
            int wetX = -1;
            int wetY = -1;
            int dryX = -1;
            int dryY = -1;
            for (int step = 0; step < 4000 && wetX < 0; step++)
            {
                sim.Step();
                for (int y = 12; y <= 23 && wetX < 0; y++)
                {
                    for (int x = 14; x <= 26 && wetX < 0; x++)
                    {
                        TerrainTile tile = grid.At(x, y);
                        TerrainTile east = grid.At(x + 1, y);
                        if (tile.IsFlooded && tile.WaterTeam.Value == 0 && tile.Blockers == TileBlockers.None && !east.IsFlooded && east.Blockers == TileBlockers.None)
                        {
                            wetX = x;
                            wetY = y;
                            dryX = x + 1;
                            dryY = y;
                        }
                    }
                }
            }
            Assert.That(wetX, Is.GreaterThanOrEqualTo(0), "own water appears next to the Tidepool");
            EntityId own = Spawn(sim, "water.grasper", P0, wetX + ".5", wetY + ".5");
            EntityId enemy = Spawn(sim, "water.grasper", P1, dryX + ".5", dryY + ".5");
            Assert.That(grid.At(wetX, wetY).IsFlooded, Is.True);
            EntityId tender = Spawn(sim, "water.tender", P0, "12.5", "12.5");
            WaveMetricsCollector collector = Begin(sim);
            // Ticks run until a Grasper dies.
            bool dead = false;
            for (int i = 0; i < 2000 && !dead; i++)
            {
                Run(sim, collector, 1);
                foreach (SimEvent evt in sim.Events.Current)
                {
                    dead |= evt is UnitKilledEvent killed && (killed.Victim == own || killed.Victim == enemy);
                }
            }
            Assert.That(dead, Is.True);
            collector.Observe(sim, sim.Clock.Tick - 1, new SimEvent[] { new UnitKilledEvent(sim.Clock.Tick, tender, enemy, P0, P1) });
            WaveMetrics[] results = collector.Results(sim.Clock.Tick - 1);
            // The Grasper's value as the harness counts it. Unit: resource units.
            int value = Data.Content.Units["water.grasper"].CostCommon + Data.Content.Units["water.grasper"].CostRare;
            Assert.That(results[0].DamageOwnWater, Is.GreaterThan(0));
            Assert.That(results[0].DamageDry, Is.EqualTo(0));
            Assert.That(results[1].DamageTakenDry, Is.EqualTo(results[0].DamageOwnWater));
            Assert.That(results[1].DamageDry, Is.GreaterThan(0));
            Assert.That(results[0].DamageTakenOwnWater, Is.EqualTo(results[1].DamageDry));
            Assert.That(results[0].ArmyValueLost + results[1].ArmyValueLost, Is.EqualTo(value));
            Assert.That(results[0].ArmyValueLostWindow + results[1].ArmyValueLostWindow, Is.EqualTo(value));
        }
    }
}
