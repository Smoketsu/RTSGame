// rts/tests/Sim.Tests/Fire/BurnoutTests.cs
// Acceptance tests B-1 to B-14 of rts/docs/specs/fire_faction.md (package F3, Burnout), plus the edge cases the coordinator listed: cost exactly at the health threshold, cast while
// burning, cast on cooldown, a dead, enemy, non-listed and under-construction unit, a unit dying while burning, ownership change while burning, and the replay round trip (that one is in
// Rts.Replay.Tests). Part of Rts.Sim.Tests. Set-up as ScorchingTests (it shares that file's scene helpers): shipped data on a flat 32 x 32 map, player 0 Fire (team 0), player 1 the enemy,
// player 2 Water (team 1), player 3 a second Fire player (team 2); a Slagfist (135 health, cost 33.75) at (10.5, 10.5), cast by command on tick T. Burst 120 ticks, cooldown 600 ticks at 20 per second.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Commands.Codec;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Fire;
using Rts.Sim.Teams;
using Rts.Sim.Tests.Data;
using Rts.Sim.Units;
using S = Rts.Sim.Tests.Fire.ScorchingTests;

namespace Rts.Sim.Tests.Fire
{
    /// <summary>Burnout: cost, burst, rejections, speed, damage, splash, scorch on strikes, end, death, owner change, codec, script, determinism and hash coverage.</summary>
    [TestFixture]
    public sealed class BurnoutTests
    {
        /// <summary>Ticks a burst lasts at the shipped tuning (6 s at 20 ticks per second). Unit: ticks.</summary>
        private const int Burst = 120;

        /// <summary>Ticks from a cast to the next accepted cast at the shipped tuning (30 s at 20 ticks per second). Unit: ticks.</summary>
        private const int Cooldown = 600;

        /// <summary>Casts Burnout on the current tick as the given issuer (default Fire), steps that tick and returns its events.</summary>
        /// <param name="s">The scene.</param>
        /// <param name="unit">The casting unit.</param>
        /// <param name="issuer">The issuer, or null for the Fire player.</param>
        private static List<SimEvent> Cast(S.Scene s, EntityId unit, PlayerId? issuer = null)
        {
            s.Sim.Submit(new BurnoutCommand(s.Sim.Clock.Tick, issuer ?? S.Fire, S.Seq(), unit));
            // Events already in the log before this step.
            int before = s.Log.Count;
            s.Step();
            return s.Log.Skip(before).ToList();
        }

        /// <summary>The rejection reason in a list of events, or null when none was rejected.</summary>
        private static string? Reason(List<SimEvent> events)
        {
            return events.OfType<CommandRejectedEvent>().SingleOrDefault()?.Reason;
        }

        /// <summary>A scene with one Slagfist of player 0 at (10.5, 10.5), spawned on tick 0; the clock then reads 1.</summary>
        /// <param name="data">Data to use, or null for the shipped data.</param>
        /// <param name="id">The Slagfist's ID.</param>
        private static S.Scene FistScene(DataSet? data, out EntityId id)
        {
            S.Scene s = S.NewScene(data, water: true, mirror: true);
            id = S.Spawn(s, ("fire.slagfist", S.Fire, "10.5", "10.5")).Single();
            return s;
        }

        /// <summary>B-1: 120 and 600 ticks at 20 per second, 180 and 900 at 30; with a cooldown equal to the burst in the data, ReadyTick equals EndTick.</summary>
        [Test]
        public void B1_Conversions()
        {
            S.Scene at20 = S.NewScene();
            Assert.That((at20.Mech.BurnDurationTicks, at20.Mech.BurnCooldownTicks), Is.EqualTo((Burst, Cooldown)));
            S.Scene at30 = S.NewScene(ticksPerSecond: 30);
            Assert.That((at30.Mech.BurnDurationTicks, at30.Mech.BurnCooldownTicks), Is.EqualTo((180, 900)));
            S.Scene equal = FistScene(S.Edited(("tuning/fire.json", "\"burnout_cooldown_seconds\": 30", "\"burnout_cooldown_seconds\": 6")), out EntityId fist);
            int t = equal.Sim.Clock.Tick;
            Cast(equal, fist);
            Assert.That(equal.Mech.TryGetBurnout(fist, out int end, out int ready), Is.True);
            Assert.That((end, ready), Is.EqualTo((t + Burst, t + Burst)));
        }

        /// <summary>B-2: the cast is accepted; health goes from 135 to 101.25; the events are the attacker-less UnitDamagedEvent (33.75, 101.25) then BurnoutStartedEvent; TryGetBurnout gives (T + 120, T + 600).</summary>
        [Test]
        public void B2_Cast()
        {
            S.Scene s = FistScene(null, out EntityId fist);
            int t = s.Sim.Clock.Tick;
            List<SimEvent> events = Cast(s, fist);
            Assert.That(Reason(events), Is.Null);
            Assert.That(S.U(s, fist).Health, Is.EqualTo(S.F("135") - S.F("135") * S.F("0.25")));
            Assert.That(S.U(s, fist).Health, Is.EqualTo(S.F("101.25")));
            Assert.That(events.Select(e => e.Kind), Is.EqualTo(new[] { "unit_damaged", "burnout_started" }));
            UnitDamagedEvent damaged = (UnitDamagedEvent)events[0];
            Assert.That((damaged.Attacker, damaged.Target, damaged.Damage, damaged.RemainingHealth), Is.EqualTo((EntityId.None, fist, S.F("33.75"), S.F("101.25"))));
            BurnoutStartedEvent started = (BurnoutStartedEvent)events[1];
            Assert.That((started.Tick, started.Unit, started.Owner, started.HealthCost, started.EndTick, started.ReadyTick), Is.EqualTo((t, fist, S.Fire, S.F("33.75"), t + Burst, t + Cooldown)));
            Assert.That(s.Mech.TryGetBurnout(fist, out int end, out int ready), Is.True);
            Assert.That((end, ready), Is.EqualTo((t + Burst, t + Cooldown)));
            Assert.That(s.Mech.BurnoutHealthCost(S.U(s, fist)), Is.EqualTo(S.F("33.75")));
        }

        /// <summary>B-3: each rejection gives exactly its reason and changes no health, entry or event besides the rejection.</summary>
        [Test]
        public void B3_Rejections()
        {
            S.Scene s = S.NewScene(water: true, mirror: true);
            List<EntityId> ids = S.Spawn(s, ("fire.slagfist", S.Fire, "10.5", "10.5"), ("fire.stoker", S.Fire, "20.5", "10.5"), ("skai.windrunner", S.Enemy, "28.5", "4.5"),
                ("fire.brazier", S.Fire, "20.5", "20.5"), ("fire.ember_slinger", S.Fire, "4.5", "28.5"));
            EntityId fist = ids[0];
            Assert.That(Reason(Cast(s, new EntityId(9999))), Is.EqualTo("unknown_unit"));
            Assert.That(Reason(Cast(s, fist, S.Enemy)), Is.EqualTo("not_owner"), "an enemy player's order");
            Assert.That(Reason(Cast(s, ids[1])), Is.EqualTo("no_ability"), "a Stoker is not listed");
            Assert.That(Reason(Cast(s, ids[2], S.Enemy)), Is.EqualTo("no_ability"), "a Skai Windrunner issued by its owner");
            Assert.That(Reason(Cast(s, ids[3])), Is.EqualTo("no_ability"), "a Brazier is not listed");
            Assert.That(S.U(s, fist).Health, Is.EqualTo(S.F("135")), "rejections changed no health");
            Assert.That(s.Mech.BurnoutEntries.Count, Is.EqualTo(0), "and made no entry");
            // under construction: the check stays for order parity with raise_ground (no shipped listed unit is ever under construction).
            S.U(s, ids[4]).SetConstructionTicks(100);
            Assert.That(Reason(Cast(s, ids[4])), Is.EqualTo("under_construction"));
            S.U(s, ids[4]).SetConstructionTicks(0);
            // A script issuer (no valid player) skips the owner check.
            int t = s.Sim.Clock.Tick;
            Assert.That(Reason(Cast(s, fist, PlayerId.None)), Is.Null, "script issuer");
            // Cooldown: at T + 1 (also still burning) and T + 599 rejected with nothing else; at T + 600 accepted.
            Fix64 health = S.U(s, fist).Health;
            List<SimEvent> early = Cast(s, fist);
            Assert.That(Reason(early), Is.EqualTo("on_cooldown"));
            Assert.That(early.Count, Is.EqualTo(1), "only the rejection");
            Assert.That(S.U(s, fist).Health, Is.EqualTo(health));
            Assert.That(s.Mech.TryGetBurnout(fist, out int end, out int ready), Is.True);
            Assert.That((end, ready), Is.EqualTo((t + Burst, t + Cooldown)), "entry unchanged");
            s.StepTo(t + Cooldown - 2);
            Assert.That(Reason(Cast(s, fist)), Is.EqualTo("on_cooldown"), "at T + 599");
            Assert.That(Reason(Cast(s, fist)), Is.Null, "at T + 600");
            Assert.That(s.Mech.TryGetBurnout(fist, out end, out ready), Is.True);
            Assert.That((end, ready), Is.EqualTo((t + Cooldown + Burst, t + 2 * Cooldown)), "a new entry");
        }

        /// <summary>B-3 (more): a match without a Fire player gives no_ability; a dead unit gives unknown_unit; health exactly at the cost gives insufficient_health and one raw unit above it is accepted and leaves one raw unit.</summary>
        [Test]
        public void B3_NoFirePlayerDeadUnitAndHealthThreshold()
        {
            DataSet data = TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(S.Fire, new TeamId(0), "skai", "Skai"), new PlayerSetup(S.Enemy, new TeamId(1), "water", "Water"),
            };
            Simulation plain = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, S.FlatMap()));
            plain.Start();
            plain.Submit(new SpawnUnitCommand(0, PlayerId.None, S.Seq(), "skai.windrunner", S.Fire, FixVec2.FromInts(5, 5)));
            plain.Step();
            plain.Submit(new BurnoutCommand(1, S.Fire, S.Seq(), new EntityId(1)));
            plain.Step();
            Assert.That(plain.Events.Current.OfType<CommandRejectedEvent>().Single().Reason, Is.EqualTo("no_ability"));
            S.Scene s = FistScene(null, out EntityId fist);
            S.U(s, fist).SetHealth(Fix64.Zero);
            Assert.That(Reason(Cast(s, fist)), Is.EqualTo("unknown_unit"), "dead");
            S.U(s, fist).SetHealth(S.F("33.75"));
            Assert.That(Reason(Cast(s, fist)), Is.EqualTo("insufficient_health"), "health exactly at the cost");
            Assert.That(S.U(s, fist).Health, Is.EqualTo(S.F("33.75")));
            Assert.That(s.Mech.BurnoutEntries.Count, Is.EqualTo(0));
            S.U(s, fist).SetHealth(S.F("33.75") + Fix64.Epsilon);
            Assert.That(Reason(Cast(s, fist)), Is.Null, "one raw unit above the cost");
            Assert.That(S.U(s, fist).Health, Is.EqualTo(Fix64.Epsilon));
        }

        /// <summary>B-4: a burning Slagfist's step length is the fold with 1.3 last, and its real move on open ground is that long; from T + 120 base speed; in a Fire mirror, on enemy scorch, the fold takes 0.8 then 1.3 in one factor.</summary>
        [Test]
        public void B4_Speed()
        {
            S.Scene s = FistScene(null, out EntityId fist);
            Unit unit = S.U(s, fist);
            int t = s.Sim.Clock.Tick;
            Cast(s, fist);
            // The next step moves the unit along +x; its step length is read first (the burst is on at the clock's tick).
            Fix64 step = MovementSystem.StepLength(s.Sim, unit, s.Sim.Terrain.TileOf(unit.Position), unit.EffectiveLayer);
            Assert.That(step, Is.EqualTo(S.Folded(s.Sim, unit, S.F("1.3"))));
            Assert.That(step, Is.GreaterThan(S.Folded(s.Sim, unit, Fix64.One)));
            Fix64 x = unit.Position.X;
            s.Sim.Submit(new MoveUnitCommand(s.Sim.Clock.Tick, S.Fire, S.Seq(), fist, new FixVec2(S.F("25.5"), unit.Position.Y)));
            s.Step();
            Assert.That(unit.Position.X - x, Is.EqualTo(step), "the real move is the folded step");
            s.StepTo(t + Burst - 2);
            Assert.That(MovementSystem.StepLength(s.Sim, unit, s.Sim.Terrain.TileOf(unit.Position), unit.EffectiveLayer), Is.EqualTo(S.Folded(s.Sim, unit, S.F("1.3"))), "last burning tick");
            s.Step();
            Assert.That(MovementSystem.StepLength(s.Sim, unit, s.Sim.Terrain.TileOf(unit.Position), unit.EffectiveLayer), Is.EqualTo(S.Folded(s.Sim, unit, Fix64.One)), "from T + 120 base speed");
            // Mirror: the second Fire player's Slagfist burns on a tile team 0 scorched.
            S.Scene m = S.NewScene(mirror: true);
            EntityId other = S.Spawn(m, ("fire.slagfist", S.FireB, "10.5", "10.5")).Single();
            Cast(m, other, S.FireB);
            S.Scorch(m, S.Tile(m, 10, 10), 0);
            Unit mirror = S.U(m, other);
            Assert.That(MovementSystem.StepLength(m.Sim, mirror, S.Tile(m, 10, 10), mirror.EffectiveLayer), Is.EqualTo(S.Folded(m.Sim, mirror, S.F("0.8") * S.F("1.3"))));
            Assert.That(S.F("0.8") * S.F("1.3"), Is.Not.EqualTo(S.F("1.3")), "both factors apply");
        }

        /// <summary>B-5: a burning Slagfist's blow on an armoured Grasper removes the fold of 10 x 1.0 x 1.5 up to T + 119, and 10 from T + 120.</summary>
        [Test]
        public void B5_DamageOfABlow()
        {
            S.Scene s = S.NewScene(water: true);
            EntityId fist = S.Spawn(s, ("fire.slagfist", S.Fire, "9.5", "10.5")).Single();
            int t = s.Sim.Clock.Tick;
            Cast(s, fist);
            EntityId grasper = S.Spawn(s, ("water.grasper", S.Water, "10.5", "10.5")).Single();
            s.StepTo(t + 170);
            List<UnitDamagedEvent> blows = s.Log.OfType<UnitDamagedEvent>().Where(e => e.Attacker == fist && e.Target == grasper).ToList();
            Assert.That(blows.Count(b => b.Tick < t + Burst), Is.GreaterThanOrEqualTo(3));
            Assert.That(blows.Count(b => b.Tick >= t + Burst), Is.GreaterThanOrEqualTo(2));
            foreach (UnitDamagedEvent blow in blows)
            {
                Fix64 expected = blow.Tick < t + Burst ? S.F("10") * S.F("1.0") * S.F("1.5") : S.F("10") * S.F("1.0");
                Assert.That(blow.Damage, Is.EqualTo(expected), "blow on tick " + blow.Tick);
            }
            // The factor itself changes exactly at T + 120: the multiplier read at the clock's tick is the one a blow fired on that tick gets.
            S.Scene edge = FistScene(null, out EntityId f2);
            int t2 = edge.Sim.Clock.Tick;
            Cast(edge, f2);
            edge.StepTo(t2 + Burst - 2);
            Assert.That(edge.Mech.OutgoingDamageMultiplier(edge.Sim, S.U(edge, f2)), Is.EqualTo(S.F("1.5")), "tick T + 119");
            edge.Step();
            Assert.That(edge.Mech.OutgoingDamageMultiplier(edge.Sim, S.U(edge, f2)), Is.EqualTo(Fix64.One), "tick T + 120");
        }

        /// <summary>B-5: a burning Ember Slinger shot fired at T + 119 (hit delay 2) lands at T + 121 multiplied; one fired at T + 139 lands unmultiplied.</summary>
        [Test]
        public void B5_DelayedShotKeepsTheFactorOfItsFireTick()
        {
            S.Scene s = S.NewScene(water: true);
            List<EntityId> ids = S.Spawn(s, ("fire.ember_slinger", S.Fire, "6", "10.5"), ("water.grasper", S.Water, "10.5", "10.5"));
            int first = S.StepToShot(s, ids[0]);
            // The first shot is on tick first; the cast on tick first + 1 makes T + 119 = first + 120, a shot tick at the 20-tick cooldown.
            int t = s.Sim.Clock.Tick;
            Assert.That(t, Is.EqualTo(first + 1));
            Cast(s, ids[0]);
            s.StepTo(t + Burst + 25);
            List<int> shots = s.Log.OfType<ShotFiredEvent>().Where(e => e.Attacker == ids[0]).Select(e => e.Tick).ToList();
            Assert.That(shots, Does.Contain(t + Burst - 1), "a shot on T + 119");
            Assert.That(shots, Does.Contain(t + Burst + 19), "a shot on T + 139");
            List<UnitDamagedEvent> hits = s.Log.OfType<UnitDamagedEvent>().Where(e => e.Attacker == ids[0]).ToList();
            Assert.That(hits.Single(h => h.Tick == t + Burst + 1).Damage, Is.EqualTo(S.F("9") * S.F("0.75") * S.F("1.5")), "fired T + 119, landed T + 121, multiplied");
            Assert.That(hits.Single(h => h.Tick == t + Burst + 21).Damage, Is.EqualTo(S.F("9") * S.F("0.75")), "fired T + 139, not multiplied");
        }

        /// <summary>B-6: every victim of a burning Slagfist's blast takes the multiplied damage (splash base times 1.5, then the victim's armour).</summary>
        [Test]
        public void B6_SplashVictimsAreMultiplied()
        {
            S.Scene s = S.NewScene(water: true);
            EntityId fist = S.Spawn(s, ("fire.slagfist", S.Fire, "9.5", "10.5")).Single();
            int t = s.Sim.Clock.Tick;
            Cast(s, fist);
            List<EntityId> graspers = S.Spawn(s, ("water.grasper", S.Water, "10.5", "10.5"), ("water.grasper", S.Water, "10.5", "11.2"));
            int shot = S.StepToShot(s, fist);
            ShotFiredEvent fired = s.Log.OfType<ShotFiredEvent>().First(e => e.Attacker == fist);
            Assert.That(shot, Is.LessThan(t + Burst));
            List<UnitDamagedEvent> hits = s.Log.OfType<UnitDamagedEvent>().Where(e => e.Attacker == fist && e.Tick == shot).ToList();
            Assert.That(hits.Count, Is.EqualTo(2), "primary and one splash victim");
            // Splash base: the weapon's damage times the splash fraction, then the burst factor (the fire-time order), then the victim's armoured row (1.0).
            Fix64 splash = S.F("10") * s.Sim.Tuning.Combat.SplashDamageFraction * S.F("1.5") * S.F("1.0");
            // hit: one damage event of the blow; the primary target takes the multiplied full damage, the other victim the multiplied splash.
            foreach (UnitDamagedEvent hit in hits)
            {
                Assert.That(hit.Damage, Is.EqualTo(hit.Target == fired.Target ? S.F("10") * S.F("1.0") * S.F("1.5") : splash), "victim " + hit.Target);
            }
            Assert.That(graspers.Contains(fired.Target), Is.True);
        }

        /// <summary>B-7: a burning Ember Slinger's shot at a ground enemy scorches the target's tile for team 0; the same unit not burning scorches nothing; burning, at an airborne Roc Rider, nothing.</summary>
        [Test]
        public void B7_ScorchOnStrikes()
        {
            S.Scene burning = S.NewScene();
            EntityId slinger = S.Spawn(burning, ("fire.ember_slinger", S.Fire, "7.5", "10.5")).Single();
            Cast(burning, slinger);
            EntityId target = S.Spawn(burning, ("skai.windrunner", S.Enemy, "10.5", "10.5")).Single();
            int t = S.StepToShot(burning, slinger);
            Assert.That(burning.Mech.TryGetScorch(burning.Sim.Terrain.TileOf(S.U(burning, target).Position), out TeamId team, out int expiry), Is.True);
            Assert.That((team, expiry), Is.EqualTo((new TeamId(0), t + S.DurationTicks)));
            S.Scene calm = S.NewScene();
            List<EntityId> calmIds = S.Spawn(calm, ("fire.ember_slinger", S.Fire, "7.5", "10.5"), ("skai.windrunner", S.Enemy, "10.5", "10.5"));
            S.StepToShot(calm, calmIds[0]);
            Assert.That(calm.Mech.ScorchedTileCount, Is.EqualTo(0), "not burning: nothing");
            S.Scene air = S.NewScene();
            EntityId slinger2 = S.Spawn(air, ("fire.ember_slinger", S.Fire, "7.5", "10.5")).Single();
            Cast(air, slinger2);
            EntityId roc = S.Spawn(air, ("skai.roc_rider", S.Enemy, "10.5", "10.5")).Single();
            S.StepToShot(air, slinger2);
            Assert.That(S.U(air, roc).EffectiveLayer, Is.EqualTo(MovementLayer.Air));
            Assert.That(air.Mech.ScorchedTileCount, Is.EqualTo(0), "burning, at an airborne target: nothing");
        }

        /// <summary>B-8: exactly one burnout_ended at T + 120; the entry is there at the end of T + 599 and gone at the end of T + 600.</summary>
        [Test]
        public void B8_End()
        {
            S.Scene s = FistScene(null, out EntityId fist);
            int t = s.Sim.Clock.Tick;
            Cast(s, fist);
            s.StepTo(t + Cooldown - 1);
            Assert.That(s.Mech.TryGetBurnout(fist, out _, out _), Is.True, "end of T + 599");
            s.Step();
            Assert.That(s.Mech.TryGetBurnout(fist, out _, out _), Is.False, "end of T + 600");
            List<BurnoutEndedEvent> ended = s.Log.OfType<BurnoutEndedEvent>().ToList();
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That((ended[0].Tick, ended[0].Unit), Is.EqualTo((t + Burst, fist)));
        }

        /// <summary>B-8 (edge): with a cooldown equal to the burst the end is still reported once, on the tick the entry is removed.</summary>
        [Test]
        public void B8_EndAndReadyOnTheSameTick()
        {
            S.Scene s = FistScene(S.Edited(("tuning/fire.json", "\"burnout_cooldown_seconds\": 30", "\"burnout_cooldown_seconds\": 6")), out EntityId fist);
            int t = s.Sim.Clock.Tick;
            Cast(s, fist);
            s.StepTo(t + Burst - 1);
            Assert.That(s.Mech.TryGetBurnout(fist, out _, out _), Is.True);
            s.Step();
            Assert.That(s.Mech.TryGetBurnout(fist, out _, out _), Is.False);
            Assert.That(s.Log.OfType<BurnoutEndedEvent>().Count(), Is.EqualTo(1));
        }

        /// <summary>B-9: a Slagfist killed while burning: its entry is gone at the end of that tick and no burnout_ended is reported.</summary>
        [Test]
        public void B9_DeathDropsTheEntry()
        {
            S.Scene s = FistScene(null, out EntityId fist);
            int t = s.Sim.Clock.Tick;
            Cast(s, fist);
            S.U(s, fist).SetHealth(Fix64.One);
            S.Spawn(s, ("skai.windrunner", S.Enemy, "10.5", "11.5"));
            for (int i = 0; i < 60 && !s.Log.OfType<UnitKilledEvent>().Any(e => e.Victim == fist); i++)
            {
                s.Step();
            }
            UnitKilledEvent killed = s.Log.OfType<UnitKilledEvent>().Single(e => e.Victim == fist);
            Assert.That(killed.Tick, Is.LessThan(t + Burst), "killed inside the burst");
            Assert.That(s.Sim.Clock.Tick, Is.EqualTo(killed.Tick + 1), "read at the end of the tick of death");
            Assert.That(s.Mech.TryGetBurnout(fist, out _, out _), Is.False, "entry dropped");
            s.StepTo(t + Burst + 5);
            Assert.That(s.Log.OfType<BurnoutEndedEvent>(), Is.Empty);
        }

        /// <summary>
        /// B-10 (closest cover): no shipped hand-over policy moves a unit to another owner (the state-only policy leaves units with the leaver, and Unit.Owner is read-only), so the spec's
        /// "Fire player leaves and its units pass to a Water teammate" cannot be hosted. Covered two ways. (a) The Fire player surrenders on T + 50 with a burning Slagfist: the burst runs to T + 120
        /// and its end is reported. (b) A burning entry on a unit of a non-Fire owner (set directly, as a hand-over would leave it) keeps the speed and damage factors, does not scorch, and a
        /// burnout order from its owner is rejected no_ability.
        /// </summary>
        [Test]
        public void B10_OwnerChange()
        {
            S.Scene s = FistScene(null, out EntityId fist);
            int t = s.Sim.Clock.Tick;
            Cast(s, fist);
            s.StepTo(t + 49);
            s.Sim.Submit(new SurrenderCommand(s.Sim.Clock.Tick, S.Fire, S.Seq(), S.Fire));
            s.StepTo(t + Burst - 2);
            Assert.That(s.Mech.IsBurning(s.Sim, S.U(s, fist)), Is.True, "still burning on T + 119 (the clock reads T + 119)");
            s.Step();
            Assert.That(s.Mech.IsBurning(s.Sim, S.U(s, fist)), Is.False);
            s.Step();
            Assert.That(s.Log.OfType<BurnoutEndedEvent>().Single().Tick, Is.EqualTo(t + Burst), "the end is reported on tick T + 120");
            // (b) A Water unit with a burning entry, as a hand-over would leave it.
            S.Scene w = S.NewScene(water: true);
            List<EntityId> pair = S.Spawn(w, ("water.reef_runner", S.Water, "10.5", "10.5"), ("water.reef_runner", S.Water, "12.5", "10.5")).ToList();
            EntityId runner = pair[0];
            int t2 = w.Sim.Clock.Tick;
            w.Mech.BurnoutEntries[runner] = new BurnoutState(t2 + Burst, t2 + Cooldown);
            Unit unit = S.U(w, runner);
            Assert.That(w.Mech.CanBurnout(w.Sim, unit), Is.False);
            Assert.That(w.Mech.OutgoingDamageMultiplier(w.Sim, unit), Is.EqualTo(S.F("1.5")), "keeps the damage factor");
            Assert.That(MovementSystem.StepLength(w.Sim, unit, w.Sim.Terrain.TileOf(unit.Position), unit.EffectiveLayer), Is.EqualTo(S.Folded(w.Sim, unit, S.F("1.3"))), "keeps the speed factor");
            // Its shots do not scorch: the burning entry on a non-Fire unit adds no scorched tile.
            S.HookShots(w, (runner, pair[1]));
            Assert.That(w.Mech.ScorchedTileCount, Is.EqualTo(0), "a burning Water unit does not scorch");
            Assert.That(Reason(Cast(w, runner, S.Water)), Is.EqualTo("no_ability"), "cannot cast again");
        }

        /// <summary>B-11: a burnout command survives the codec; the core registry does not know it; the script reader builds it and rejects an unknown key and unit 0 naming the problem; the parsers stay sorted.</summary>
        [Test]
        public void B11_CodecAndScript()
        {
            CommandCodecRegistry registry = BuiltInMechanics.CreateCodecRegistry();
            BurnoutCommand original = new BurnoutCommand(12, S.Fire, 3, new EntityId(77));
            Assert.That(registry.Contains("burnout"), Is.True);
            byte[] payload = registry.EncodePayload(original);
            BurnoutCommand copy = (BurnoutCommand)registry.DecodePayload("burnout", 12, S.Fire, 3, payload);
            Assert.That((copy.Tick, copy.Issuer, copy.Sequence, copy.Unit), Is.EqualTo((12, S.Fire, 3u, new EntityId(77))));
            CommandCodecRegistry core = new CommandCodecRegistry();
            CoreCommandCodecs.RegisterAll(core);
            Assert.That(core.Contains("burnout"), Is.False, "the core names no faction");
            string good = "{ \"$schema_version\": 1, \"seed\": 1, \"ticks\": 10, \"map\": \"greybox_1v1\", \"players\": [ { \"id\": 0, \"team\": 0, \"faction\": \"fire\", \"name\": \"F\" } ], \"commands\": ["
                + " { \"tick\": 3, \"issuer\": 0, \"sequence\": 0, \"type\": \"burnout\", \"unit\": 2 } ] }";
            BurnoutCommand parsed = (BurnoutCommand)CommandScript.Parse(good, "test_script.json", BuiltInMechanics.ScriptParsers).Commands.Single();
            Assert.That((parsed.Tick, parsed.Issuer, parsed.Unit), Is.EqualTo((3, S.Fire, new EntityId(2))));
            DataValidationException unknown = Expect.Throws<DataValidationException>(() => CommandScript.Parse(good.Replace("\"unit\"", "\"target\": 1, \"unit\""), "test_script.json", BuiltInMechanics.ScriptParsers));
            Assert.That(unknown.Message, Does.Contain("target"));
            DataValidationException zero = Expect.Throws<DataValidationException>(() => CommandScript.Parse(good.Replace("\"unit\": 2", "\"unit\": 0"), "test_script.json", BuiltInMechanics.ScriptParsers));
            Assert.That(zero.Message, Does.Contain("unit"));
            Expect.Throws<DataValidationException>(() => CommandScript.Parse(good, "test_script.json"));
            Assert.That(BuiltInMechanics.ScriptParsers.Select(p => p.Type).ToList(), Is.EqualTo(new List<string> { "burnout", "cast_wave", "raise_ground", "recast_unit" }));
        }

        /// <summary>B-11: fire_smoke.json plays with its burnout line accepted: the first Slagfist (unit 12) casts on tick 1300, inside its fight, and its blows during the burst are multiplied.</summary>
        [Test]
        public void B11_FireSmokeCastsBurnoutInCombat()
        {
            DataSet data = TestData.LoadAll();
            CommandScript script = CommandScript.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(TestData.FindDataDirectory(), "scripts", "fire_smoke.json")), "scripts/fire_smoke.json", BuiltInMechanics.ScriptParsers);
            Simulation sim = new Simulation(new SimulationConfig(data.CreateMatchSettings(script.Seed), data.Content, script.Players, BuiltInMechanics.CreateRegistry(), data.Tuning, data.RequireMap(script.MapId!)));
            sim.Start();
            foreach (Command command in script.Commands)
            {
                sim.Submit(command);
            }
            List<SimEvent> log = new List<SimEvent>();
            for (int tick = 0; tick < script.Ticks; tick++)
            {
                sim.Step();
                log.AddRange(sim.Events.Current);
            }
            Assert.That(log.OfType<CommandRejectedEvent>(), Is.Empty);
            BurnoutStartedEvent started = log.OfType<BurnoutStartedEvent>().Single();
            Assert.That((started.Tick, started.Unit), Is.EqualTo((1300, new EntityId(12))));
            Assert.That(log.OfType<ShotFiredEvent>().Count(e => e.Attacker == new EntityId(12) && e.Tick >= 1300 && e.Tick < 1300 + Burst), Is.GreaterThanOrEqualTo(1), "a blow lands inside the burst");
            Assert.That(log.OfType<BurnoutEndedEvent>().Single().Tick, Is.EqualTo(1300 + Burst));
        }

        /// <summary>The state hash after every tick up to tick 150 of a Slagfist scene whose cast happens <paramref name="delay"/> ticks after the Slagfist appears.</summary>
        private static List<ulong> HashesWith(int delay)
        {
            S.Scene s = FistScene(null, out EntityId fist);
            // Hashes, one per tick. Range: 150 entries.
            List<ulong> hashes = new List<ulong> { s.Sim.ComputeStateHash() };
            for (int i = 0; i < delay; i++)
            {
                s.Step();
                hashes.Add(s.Sim.ComputeStateHash());
            }
            Cast(s, fist);
            hashes.Add(s.Sim.ComputeStateHash());
            while (s.Sim.Clock.Tick < 150)
            {
                s.Step();
                hashes.Add(s.Sim.ComputeStateHash());
            }
            return hashes;
        }

        /// <summary>B-12: two runs are equal at every hash tick; the cast one tick later changes the next hash.</summary>
        [Test]
        public void B12_Determinism()
        {
            Assert.That(HashesWith(0), Is.EqualTo(HashesWith(0)));
            Assert.That(HashesWith(1).Last(), Is.Not.EqualTo(HashesWith(0).Last()));
            Assert.That(HashesWith(1)[2], Is.Not.EqualTo(HashesWith(0)[2]));
        }

        /// <summary>B-13: each hashed Burnout field alone changes the state hash and restores it when undone: the entry count, an entry's unit ID, EndTick and ReadyTick.</summary>
        [Test]
        public void B13_EachBurnoutFieldChangesTheHash()
        {
            S.Scene s = FistScene(null, out EntityId fist);
            Cast(s, fist);
            ulong baseline = s.Sim.ComputeStateHash();
            BurnoutState entry = s.Mech.BurnoutEntries[fist];
            entry.EndTick += 1;
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "EndTick");
            entry.EndTick -= 1;
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            entry.ReadyTick += 1;
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "ReadyTick");
            entry.ReadyTick -= 1;
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
            s.Mech.BurnoutEntries.Remove(fist);
            s.Mech.BurnoutEntries.Add(new EntityId(500), entry);
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "unit ID");
            s.Mech.BurnoutEntries.Remove(new EntityId(500));
            Assert.That(s.Sim.ComputeStateHash(), Is.Not.EqualTo(baseline), "entry count");
            s.Mech.BurnoutEntries.Add(fist, entry);
            Assert.That(s.Sim.ComputeStateHash(), Is.EqualTo(baseline), "restored");
        }

        /// <summary>B-14: the damage modifier Id is in the hash of a Fire match and absent from one without a Fire player.</summary>
        [Test]
        public void B14_DamageModifierIsRegisteredOnlyWithAFirePlayer()
        {
            S.Scene s = S.NewScene();
            Assert.That(s.Sim.DamageModifiers.Select(m => m.Id), Does.Contain("scorching"));
            DataSet data = TestData.LoadAll();
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(S.Fire, new TeamId(0), "skai", "Skai"), new PlayerSetup(S.Enemy, new TeamId(1), "water", "Water"),
            };
            Simulation plain = new Simulation(new SimulationConfig(data.CreateMatchSettings(7), data.Content, players, BuiltInMechanics.CreateRegistry(), data.Tuning, S.FlatMap()));
            plain.Start();
            Assert.That(plain.DamageModifiers.Select(m => m.Id), Does.Not.Contain("scorching"));
        }

        /// <summary>
        /// Casts Burnout with a new Slagfist on the tick it appears, then adds one enemy shooter 3 tiles away and steps until 5 ticks before the burst would end (P-012 scenes).
        /// </summary>
        /// <param name="data">Data to use, or null for the shipped data.</param>
        /// <param name="shooter">Definition ID of the shooter. Range: a unit ID with a weapon.</param>
        /// <param name="owner">Owner of the shooter. Range: a player of the scene.</param>
        /// <param name="fist">The Slagfist's ID, out.</param>
        /// <param name="castTick">The tick of the cast, out. Unit: ticks. Range: 1 upward.</param>
        private static S.Scene DouseScene(DataSet? data, string shooter, PlayerId owner, out EntityId fist, out int castTick)
        {
            S.Scene s = FistScene(data, out fist);
            castTick = s.Sim.Clock.Tick;
            Cast(s, fist);
            S.Spawn(s, (shooter, owner, "10.5", "13.5"));
            s.StepTo(castTick + Burst - 5);
            return s;
        }

        /// <summary>P-012: a drench hit on a burning Slagfist ends the burst on that tick (doused then ended event), the ready tick stays at T + 600, and a new cast is still refused.</summary>
        [Test]
        public void P012_DrenchHitEndsTheBurstAndKeepsTheCooldown()
        {
            S.Scene s = DouseScene(null, "water.spoutling", S.Water, out EntityId fist, out int t);
            BurnoutDousedEvent doused = s.Log.OfType<BurnoutDousedEvent>().First();
            Assert.That(doused.Unit, Is.EqualTo(fist));
            Assert.That(doused.Tick, Is.LessThan(t + Burst), "inside the burst");
            Assert.That(doused.Tick, Is.EqualTo(s.Log.OfType<UnitDamagedEvent>().First(e => e.Target == fist && e.Attacker != EntityId.None).Tick), "the tick of the first Spoutling hit");
            Assert.That(s.Log.OfType<BurnoutEndedEvent>().Single().Tick, Is.EqualTo(doused.Tick), "ended on the same tick");
            Assert.That(s.Log.OfType<BurnoutDousedEvent>().Count(), Is.EqualTo(1), "one douse per burst");
            Assert.That(s.Mech.IsBurning(s.Sim, S.U(s, fist)), Is.False);
            Assert.That(s.Mech.TryGetBurnout(fist, out int end, out int ready), Is.True, "entry kept for the cooldown");
            Assert.That((end, ready), Is.EqualTo((doused.Tick, t + Cooldown)));
            Assert.That(Reason(Cast(s, fist)), Is.EqualTo("on_cooldown"));
        }

        /// <summary>P-012: a kinetic hit on a burning Slagfist does not douse: the burst keeps its end tick T + 120.</summary>
        [Test]
        public void P012_NonDrenchHitDoesNotDouse()
        {
            S.Scene s = DouseScene(null, "skai.windrunner", S.Enemy, out EntityId fist, out int t);
            Assert.That(s.Log.OfType<UnitDamagedEvent>().Any(e => e.Target == fist && e.Attacker != EntityId.None), Is.True, "a hit landed");
            Assert.That(s.Log.OfType<BurnoutDousedEvent>(), Is.Empty);
            Assert.That(s.Mech.TryGetBurnout(fist, out int end, out int ready), Is.True);
            Assert.That((end, ready), Is.EqualTo((t + Burst, t + Cooldown)));
        }

        /// <summary>P-012: a drench hit on a Slagfist that has not cast does nothing; an empty key switches dousing off even for a burning unit.</summary>
        [Test]
        public void P012_NoBurstAndEmptyKeyDoNothing()
        {
            S.Scene idle = FistScene(null, out EntityId fist);
            S.Spawn(idle, ("water.spoutling", S.Water, "10.5", "13.5"));
            idle.StepTo(idle.Sim.Clock.Tick + 60);
            Assert.That(idle.Log.OfType<UnitDamagedEvent>().Any(e => e.Target == fist && e.Attacker != EntityId.None), Is.True, "a drench hit landed");
            Assert.That(idle.Log.OfType<BurnoutDousedEvent>(), Is.Empty);
            Assert.That(idle.Mech.BurnoutEntries, Is.Empty);
            S.Scene off = DouseScene(S.Edited(("tuning/fire.json", "\"burnout_doused_by_damage_type\": \"drench\"", "\"burnout_doused_by_damage_type\": \"\"")),
                "water.spoutling", S.Water, out EntityId burning, out int t);
            Assert.That(off.Log.OfType<UnitDamagedEvent>().Any(e => e.Target == burning && e.Attacker != EntityId.None), Is.True, "a drench hit landed");
            Assert.That(off.Log.OfType<BurnoutDousedEvent>(), Is.Empty);
            Assert.That(off.Mech.TryGetBurnout(burning, out int end, out _), Is.True);
            Assert.That(end, Is.EqualTo(t + Burst));
        }

        /// <summary>P-012: two Spoutlings whose hits land on the burning Slagfist in the same tick give exactly one douse; the douse buffer is empty (hash count 0) after the step.</summary>
        [Test]
        public void P012_TwoHitsInOneTickGiveOneEventAndTheBufferIsEmpty()
        {
            S.Scene s = FistScene(null, out EntityId fist);
            Cast(s, fist);
            S.Spawn(s, ("water.spoutling", S.Water, "10.5", "13.5"), ("water.spoutling", S.Water, "9.5", "13.5"));
            s.StepTo(s.Sim.Clock.Tick + 60);
            // Tick of the first douse. Unit: ticks. Range: 1 upward.
            int douseTick = s.Log.OfType<BurnoutDousedEvent>().First().Tick;
            Assert.That(s.Log.OfType<UnitDamagedEvent>().Count(e => e.Target == fist && e.Attacker != EntityId.None && e.Tick == douseTick), Is.GreaterThanOrEqualTo(2), "two hits in the douse tick");
            Assert.That(s.Log.OfType<BurnoutDousedEvent>().Count(), Is.EqualTo(1));
            // The buffer is hashed (count written after the request count) and is drained in step 8.5.
            Assert.That(s.Mech.DouseBufferCount, Is.EqualTo(0));
        }

        /// <summary>P-012: a lethal drench hit on a burning Slagfist gives no burnout_doused and removes the Burnout entry.</summary>
        [Test]
        public void P012_LethalDrenchHitGivesNoDouseAndDropsTheEntry()
        {
            S.Scene s = FistScene(null, out EntityId fist);
            Cast(s, fist);
            S.U(s, fist).SetHealth(Fix64.One);
            S.Spawn(s, ("water.spoutling", S.Water, "10.5", "13.5"));
            s.StepTo(s.Sim.Clock.Tick + 60);
            Assert.That(s.Log.OfType<UnitKilledEvent>().Any(e => e.Victim == fist), Is.True, "the Spoutling killed it");
            Assert.That(s.Log.OfType<BurnoutDousedEvent>(), Is.Empty);
            Assert.That(s.Mech.TryGetBurnout(fist, out _, out _), Is.False);
        }

        /// <summary>The state hash after each of 100 ticks of the drench scene (a Slagfist casting Burnout next to a Spoutling). Range: 100 entries.</summary>
        private static List<ulong> DouseHashes()
        {
            S.Scene s = FistScene(null, out EntityId fist);
            Cast(s, fist);
            S.Spawn(s, ("water.spoutling", S.Water, "10.5", "13.5"));
            // Hashes, one per tick. Range: 100 entries.
            List<ulong> hashes = new List<ulong>();
            for (int i = 0; i < 100; i++)
            {
                s.Step();
                hashes.Add(s.Sim.ComputeStateHash());
            }
            return hashes;
        }

        /// <summary>P-012: the drench scene played twice gives the same hash at every tick.</summary>
        [Test]
        public void P012_Determinism()
        {
            Assert.That(DouseHashes(), Is.EqualTo(DouseHashes()));
        }
    }
}
