// rts/tests/Sim.Tests/Ai/AiFireAbilityTests.cs
// Acceptance tests BU-1 to BU-12 of rts/docs/specs/fire_faction.md F4.4 (rule BU, the AI casts Burnout, on the generic ability path of ai_earth_abilities.md): real greybox_1v1 simulations (flat at height 1
// for x 14 to 33, y 15 to 19) with P0 Fire and P1 Water unless stated, units spawned by script, AiBrain.Decide on the built view, profile aggressive_s5 with the F4 Fire plan. The spec's "Pummeler" is the
// two-supply Grasper (the roster name was changed after the spec was written). The spec's BU-11 reads an "Abilities" list in the view; A1 built per-faction fields, so the view carries BurnoutHealthCost and
// BurnoutReadyTick instead (reported as a deviation). Part of Rts.Sim.Tests.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Rts.Ai;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using Rts.Sim.Factions;
using Rts.Sim.Factions.Fire;
using Rts.Sim.Teams;
using Rts.Sim.Tests.Data;
using Rts.Sim.Units;

namespace Rts.Sim.Tests.Ai
{
    /// <summary>Package F4: rule BU.</summary>
    [TestFixture]
    public class AiFireAbilityTests
    {
        /// <summary>Player slot 0 (the Fire AI under test). Range: player 0.</summary>
        private static readonly PlayerId P0 = new PlayerId(0);

        /// <summary>Player slot 1 (the enemy). Range: player 1.</summary>
        private static readonly PlayerId P1 = new PlayerId(1);

        /// <summary>The shipped data, loaded once.</summary>
        private static DataSet? _data;

        /// <summary>The shipped data set.</summary>
        private static DataSet Data => _data ??= TestData.LoadAll();

        /// <summary>Next script sequence number for spawns and orders. Unit: counter. Range: 0 upward.</summary>
        private uint _sequence;

        /// <summary>The aggressive_s5 text with the replacements applied to the fire plan only (each old text must occur there), parsed.</summary>
        /// <param name="oldNewPairs">Old text, new text, old text, new text and so on.</param>
        private static AiProfile Edited(params string[] oldNewPairs)
        {
            string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", "aggressive_s5.json")).Replace("\r\n", "\n");
            // Start of the fire plan. Range: an index in the text.
            int fire = text.IndexOf("    \"fire\": {", StringComparison.Ordinal);
            string head = text.Substring(0, fire);
            string tail = text.Substring(fire);
            // Index of the old text of the pair being applied. Range: even numbers from 0.
            for (int i = 0; i < oldNewPairs.Length; i += 2)
            {
                Assert.That(tail, Does.Contain(oldNewPairs[i]));
                tail = tail.Replace(oldNewPairs[i], oldNewPairs[i + 1]);
            }
            return AiProfile.Parse(head + tail, "ai/aggressive_s5.json", Data.Content);
        }

        /// <summary>The shipped aggressive_s5.</summary>
        private static AiProfile Shipped => AiProfile.FromDataSet(Data, "aggressive_s5");

        /// <summary>aggressive_s5 with the fire plan's abilities member removed.</summary>
        private static AiProfile WithoutAbilities()
        {
            string text = File.ReadAllText(Path.Combine(TestData.FindDataDirectory(), "ai", "aggressive_s5.json")).Replace("\r\n", "\n");
            int fire = text.IndexOf("    \"fire\": {", StringComparison.Ordinal);
            int start = text.IndexOf("\"abilities\": {", fire, StringComparison.Ordinal);
            int i = text.IndexOf('{', start);
            int depth = 0;
            for (; i < text.Length; i++)
            {
                if (text[i] == '{') { depth++; }
                else if (text[i] == '}') { depth--; if (depth == 0) { break; } }
            }
            int end = i + 1;
            if (text[end] == ',') { end++; }
            return AiProfile.Parse(text.Substring(0, start) + text.Substring(end), "ai/aggressive_s5.json", Data.Content);
        }

        /// <summary>A started greybox_1v1 simulation with the given factions in slots 0 and 1, the map explored.</summary>
        private static Simulation Greybox(string faction0, string faction1)
        {
            List<PlayerSetup> players = new List<PlayerSetup>
            {
                new PlayerSetup(P0, new TeamId(0), faction0, "A"),
                new PlayerSetup(P1, new TeamId(1), faction1, "B"),
            };
            Simulation sim = new Simulation(new SimulationConfig(Data.CreateMatchSettings(1234), Data.Content, players,
                BuiltInMechanics.CreateRegistry(), Data.Tuning, Data.RequireMap("greybox_1v1")));
            sim.Start();
            ExploreKit.ExploreAll(sim);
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

        /// <summary>
        /// The scene: P0's Caldera at (7, 7) and one <paramref name="casterDefinition"/> per point of <paramref name="casters"/>, P1's Grand Shell (or Great Aerie for Skai) far away at (57, 57) so the enemy
        /// stays alive, and <paramref name="foes"/> of P1's units as "definition,x,y". Returns the simulation and the caster IDs in spawn order.
        /// </summary>
        private (Simulation Sim, List<EntityId> Casters) Scene(string[] casters, string[] foes, string casterDefinition = "fire.slagfist", string enemy = "water")
        {
            Simulation sim = Greybox("fire", enemy);
            Spawn(sim, "fire.caldera", P0, "7", "7");
            Spawn(sim, enemy == "water" ? "water.grand_shell" : "skai.great_aerie", P1, "57", "57");
            List<EntityId> ids = new List<EntityId>();
            foreach (string point in casters)
            {
                ids.Add(Spawn(sim, casterDefinition, P0, point.Split(',')[0], point.Split(',')[1]));
            }
            foreach (string foe in foes)
            {
                string[] parts = foe.Split(',');
                Spawn(sim, parts[0], P1, parts[1], parts[2]);
            }
            return (sim, ids);
        }

        /// <summary>The BU-1 scene: a Slagfist at (18.5, 17.5), Graspers at (19.5, 17.5) and (20.5, 17.5).</summary>
        private (Simulation Sim, List<EntityId> Casters) Bu1()
        {
            return Scene(new[] { "18.5,17.5" }, new[] { "water.grasper,19.5,17.5", "water.grasper,20.5,17.5" });
        }

        /// <summary>Decides for P0 on a fresh view.</summary>
        private static List<AiIntent> Decide(Simulation sim, AiProfile profile, AiMemory? memory = null)
        {
            memory ??= new AiMemory { AttackThreshold = 8 };
            return AiBrain.Decide(AiWorldView.Build(sim, P0, memory.KnownFieldRemaining), profile, profile.RequireFaction("fire"), memory, new DeterministicRandom(1));
        }

        /// <summary>The Burnout intents of a decision, in order.</summary>
        private static List<AiIntent> Casts(List<AiIntent> intents)
        {
            return intents.FindAll(i => i.Kind == AiIntentKind.Burnout);
        }

        /// <summary>Intent kinds and units as text, in order, without the Burnout intents.</summary>
        private static List<string> WithoutCasts(List<AiIntent> intents)
        {
            return intents.FindAll(i => i.Kind != AiIntentKind.Burnout).ConvertAll(i => i.Kind + ":" + i.Unit.Value + ":" + i.DefinitionId);
        }

        /// <summary>BU-1: the Slagfist casts; submitted, the step reports BurnoutStartedEvent for it and no rejection.</summary>
        [Test]
        public void BU1_Casts()
        {
            var scene = Bu1();
            List<AiIntent> casts = Casts(Decide(scene.Sim, Shipped));
            Assert.That(casts.Count, Is.EqualTo(1));
            Assert.That(casts[0].Unit, Is.EqualTo(scene.Casters[0]));
            scene.Sim.Submit(casts[0].ToCommand(scene.Sim.Clock.Tick, P0, 1));
            scene.Sim.Step();
            Assert.That(scene.Sim.Events.Current.OfType<CommandRejectedEvent>(), Is.Empty);
            Assert.That(scene.Sim.Events.Current.OfType<BurnoutStartedEvent>().Single().Unit, Is.EqualTo(scene.Casters[0]));
        }

        /// <summary>BU-2: one Grasper (2 supply) is below the bar of 4.</summary>
        [Test]
        public void BU2_BelowTheBar()
        {
            var scene = Scene(new[] { "18.5,17.5" }, new[] { "water.grasper,19.5,17.5" });
            Assert.That(Casts(Decide(scene.Sim, Shipped)), Is.Empty);
        }

        /// <summary>BU-3: Graspers 3 and 4 tiles away are outside the reach of 2.5.</summary>
        [Test]
        public void BU3_OutOfReach()
        {
            var scene = Scene(new[] { "18.5,17.5" }, new[] { "water.grasper,21.5,17.5", "water.grasper,22.5,17.5" });
            Assert.That(Casts(Decide(scene.Sim, Shipped)), Is.Empty);
        }

        /// <summary>BU-4: never suicidal: at 80 health (46.25 left, below 0.35 x 135) no cast; at 82 a cast, and the cast is accepted.</summary>
        [Test]
        public void BU4_NeverSuicidal()
        {
            var low = Bu1();
            Assert.That(low.Sim.Units.TryGet(low.Casters[0], out Unit? weak), Is.True);
            weak!.SetHealth(Fix64.FromInt(80));
            Assert.That(Casts(Decide(low.Sim, Shipped)), Is.Empty, "80 health");
            var high = Bu1();
            Assert.That(high.Sim.Units.TryGet(high.Casters[0], out Unit? strong), Is.True);
            strong!.SetHealth(Fix64.FromInt(82));
            List<AiIntent> casts = Casts(Decide(high.Sim, Shipped));
            Assert.That(casts.Count, Is.EqualTo(1), "82 health");
            high.Sim.Submit(casts[0].ToCommand(high.Sim.Clock.Tick, P0, 1));
            high.Sim.Step();
            Assert.That(high.Sim.Events.Current.OfType<CommandRejectedEvent>(), Is.Empty);
        }

        /// <summary>BU-5: after the cast the next think emits no cast and the view's ready tick is the cast tick + 600.</summary>
        [Test]
        public void BU5_Cooldown()
        {
            var scene = Bu1();
            int castTick = scene.Sim.Clock.Tick;
            AiIntent cast = Casts(Decide(scene.Sim, Shipped)).Single();
            scene.Sim.Submit(cast.ToCommand(castTick, P0, 1));
            scene.Sim.Step();
            Assert.That(Casts(Decide(scene.Sim, Shipped)), Is.Empty);
            AiUnitView view = AiWorldView.Build(scene.Sim, P0).OwnUnits.First(u => u.Id == scene.Casters[0]);
            Assert.That(view.BurnoutReadyTick, Is.EqualTo(castTick + 600));
        }

        /// <summary>BU-6: two airborne Roc Riders adjacent (6 supply a Slagfist cannot target) give no cast; a Skyburner with the Roc Riders at 7 tiles (reach 8.5) casts.</summary>
        [Test]
        public void BU6_Layer()
        {
            var fist = Scene(new[] { "18.5,17.5" }, new[] { "skai.roc_rider,19.5,17.5", "skai.roc_rider,19.5,18.5" }, enemy: "skai");
            Assert.That(Casts(Decide(fist.Sim, Shipped)), Is.Empty, "Slagfist");
            var burner = Scene(new[] { "18.5,17.5" }, new[] { "skai.roc_rider,25.5,17.5", "skai.roc_rider,25.5,18.5" }, "fire.skyburner", "skai");
            Assert.That(Casts(Decide(burner.Sim, Shipped)).Count, Is.EqualTo(1), "Skyburner");
        }

        /// <summary>BU-7: Graspers beyond the Slagfist's sight are not in the view and give no cast.</summary>
        [Test]
        public void BU7_Fog()
        {
            var scene = Scene(new[] { "14.5,17.5" }, new[] { "water.grasper,32.5,17.5", "water.grasper,33.5,17.5" });
            Assert.That(AiWorldView.Build(scene.Sim, P0).VisibleEnemies.Any(e => e.Definition.Id == "water.grasper"), Is.False);
            Assert.That(Casts(Decide(scene.Sim, Shipped)), Is.Empty);
        }

        /// <summary>BU-8: a Slagfist in FallenBack does not cast.</summary>
        [Test]
        public void BU8_FallingBack()
        {
            var scene = Bu1();
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            memory.FallenBack.Add(scene.Casters[0]);
            memory.FallenBackSince[scene.Casters[0]] = scene.Sim.Clock.Tick;
            Assert.That(Casts(Decide(scene.Sim, Shipped, memory)), Is.Empty);
        }

        /// <summary>BU-9: six ready Slagfists in BU-1's situation with max_commands_per_think 4: four casts, the four lowest IDs.</summary>
        [Test]
        public void BU9_Cap()
        {
            var scene = Scene(new[] { "18.5,15.5", "18.5,16.5", "18.5,17.5", "18.5,18.5", "17.5,17.5", "17.5,16.5" },
                new[] { "water.grasper,19.5,17.5", "water.grasper,19.5,16.5", "water.grasper,19.5,18.5" });
            List<AiIntent> casts = Casts(Decide(scene.Sim, Shipped));
            Assert.That(casts.Select(c => c.Unit), Is.EqualTo(scene.Casters.Take(4)));
        }

        /// <summary>BU-10: without the abilities block no Burnout intent and the other intents are those of the shipped plan minus its casts; a Skai or Water plan never casts.</summary>
        [Test]
        public void BU10_Off()
        {
            var scene = Bu1();
            List<AiIntent> with = Decide(scene.Sim, Shipped);
            List<AiIntent> without = Decide(scene.Sim, WithoutAbilities());
            Assert.That(Casts(with), Is.Not.Empty);
            Assert.That(Casts(without), Is.Empty);
            Assert.That(WithoutCasts(without), Is.EqualTo(WithoutCasts(with)));
            // A Skai plan on the same kind of scene.
            Simulation sim = Greybox("skai", "water");
            Spawn(sim, "skai.great_aerie", P0, "7", "7");
            Spawn(sim, "water.grand_shell", P1, "57", "57");
            Spawn(sim, "skai.talon_archer", P0, "18.5", "17.5");
            Spawn(sim, "water.grasper", P1, "19.5", "17.5");
            Spawn(sim, "water.grasper", P1, "20.5", "17.5");
            AiMemory memory = new AiMemory { AttackThreshold = 8 };
            List<AiIntent> skai = AiBrain.Decide(AiWorldView.Build(sim, P0, memory.KnownFieldRemaining), Shipped, Shipped.RequireFaction("skai"), memory, new DeterministicRandom(1));
            Assert.That(Casts(skai), Is.Empty);
        }

        /// <summary>BU-11: an own Slagfist's view shows cost 33.75 and ready tick 0; an own Stoker and every enemy show 0; after a cast the ready tick is set.</summary>
        [Test]
        public void BU11_View()
        {
            var scene = Bu1();
            Spawn(scene.Sim, "fire.stoker", P0, "10.5", "10.5");
            AiWorldView view = AiWorldView.Build(scene.Sim, P0);
            AiUnitView fist = view.OwnUnits.First(u => u.Id == scene.Casters[0]);
            Assert.That(fist.BurnoutHealthCost, Is.EqualTo(Fix64.Parse("33.75")));
            Assert.That(fist.BurnoutReadyTick, Is.EqualTo(0));
            Assert.That(view.OwnUnits.First(u => u.Definition.Id == "fire.stoker").BurnoutHealthCost, Is.EqualTo(Fix64.Zero));
            Assert.That(view.VisibleEnemies.All(e => e.BurnoutHealthCost == Fix64.Zero && e.BurnoutReadyTick == 0), Is.True);
            int castTick = scene.Sim.Clock.Tick;
            scene.Sim.Submit(new BurnoutCommand(castTick, P0, 1, scene.Casters[0]));
            scene.Sim.Step();
            Assert.That(AiWorldView.Build(scene.Sim, P0).OwnUnits.First(u => u.Id == scene.Casters[0]).BurnoutReadyTick, Is.EqualTo(castTick + 600));
        }

        /// <summary>BU-12: an unknown kind under abilities, an unknown key under burnout and each range bound plus and minus one step are rejected naming the key; the bounds are accepted; BU-1 twice gives equal intents.</summary>
        [Test]
        public void BU12_ParseAndDeterminism()
        {
            DataValidationException kind = Expect.Throws<DataValidationException>(() => Edited("\"burnout\": {", "\"smolder\": { \"x\": 1 }, \"burnout\": {"));
            Assert.That(kind.Message, Does.Contain("smolder"));
            DataValidationException key = Expect.Throws<DataValidationException>(() => Edited("\"engage_extra_tiles\": 1.5,", "\"engage_extra_tiles\": 1.5, \"extra\": 1,"));
            Assert.That(key.Message, Does.Contain("extra"));
            // Key, old value, then the rejected and accepted values at each end of the range.
            string[][] ranges =
            {
                new[] { "min_enemy_supply", "4", "0", "201", "1", "200" },
                new[] { "engage_extra_tiles", "1.5", "-0.01", "10.01", "0", "10" },
                new[] { "min_health_after_fraction", "0.35", "0.09", "0.96", "0.1", "0.95" },
                new[] { "max_commands_per_think", "4", "-1", "41", "0", "40" },
            };
            foreach (string[] row in ranges)
            {
                // The member as written in the file, and with a value.
                Func<string, string> member = v => "\"" + row[0] + "\": " + v;
                for (int i = 2; i < 4; i++)
                {
                    DataValidationException error = Expect.Throws<DataValidationException>(() => Edited(member(row[1]) + (row[0] == "max_commands_per_think" ? "\n" : ","), member(row[i]) + (row[0] == "max_commands_per_think" ? "\n" : ",")));
                    Assert.That(error.Message, Does.Contain(row[0]), row[0] + " " + row[i]);
                }
                for (int i = 4; i < 6; i++)
                {
                    Assert.DoesNotThrow(() => Edited(member(row[1]) + (row[0] == "max_commands_per_think" ? "\n" : ","), member(row[i]) + (row[0] == "max_commands_per_think" ? "\n" : ",")), row[0] + " " + row[i]);
                }
            }
            // The same scene decided twice from scratch.
            List<string> first = Decide(Bu1().Sim, Shipped).ConvertAll(i => i.Kind + ":" + i.Unit.Value + ":" + i.DefinitionId);
            List<string> second = Decide(new AiFireAbilityTests().Bu1().Sim, Shipped).ConvertAll(i => i.Kind + ":" + i.Unit.Value + ":" + i.DefinitionId);
            Assert.That(second, Is.EqualTo(first));
        }
    }
}
