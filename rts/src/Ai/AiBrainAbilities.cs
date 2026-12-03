// rts/src/Ai/AiBrainAbilities.cs
// Rule AB of the skirmish AI (rts/docs/specs/ai_earth_abilities.md 1.1, 1.4, 1.8): one ability-use path driven by the optional per-faction plan object
// "abilities". A part of the Turn partial class (as AiBrainRaids.cs), called from rule 6 (Army) after unit control and the profile casts, before wall breach,
// the support trail and the stance orders, only when the plan has abilities. It calls each present decision rule in ordinal order of its rule ID
// (grounding, raise_ground, recast); a future burnout rule would sort first. Package A1 built the empty path; package A2 added the grounding rule; package A3 adds rule RG (Raise Ground).
// Reads only the view, the plan entry and AiMemory. No random draw. Integers and Fix64 only; own units walked in ascending ID order.
using System;
using System.Collections.Generic;
using Rts.Sim.Core;

namespace Rts.Ai
{
    public static partial class AiBrain
    {
        private sealed partial class Turn
        {
            /// <summary>
            /// Rule AB: runs the decision rules the plan's <c>abilities</c> object carries, in ordinal order of rule ID. Called only when <see cref="AiFactionPlan.Abilities"/> is not null.
            /// </summary>
            /// <param name="armyAll">The own army units this think, ascending ID (not the active scout). Unused until the raise and recast rules (packages A3 and A4).</param>
            private void Abilities(List<AiUnitView> armyAll)
            {
                // The plan's abilities. Range: not null (the caller checks).
                AiAbilityPlan abilities = _plan.Abilities ?? throw new InvalidOperationException("Abilities called for a plan without abilities.");
                if (abilities.Grounding != null && !_profile.UseCasts)
                {
                    // Rule CG already ran this think with use_casts, so the plan entry is used only without it (CG runs at most once per think).
                    CastGrounding(abilities.Grounding.MinAirSupply, abilities.Grounding.MaxCommandsPerThink);
                }
                if (abilities.RaiseGround != null)
                {
                    RaiseGroundRule(abilities.RaiseGround);
                }
            }

            /// <summary>
            /// Rule RG (ai_earth_abilities.md 3.2): each own raise caster with a ready ability, ascending ID, raises the patch of visible enemy ground and water army units that
            /// <see cref="AiAbilities.ChooseRaise"/> scores highest, when the score reaches <c>min_enemy_supply</c>. Enemies in a patch raised this think are not counted again, and enemies standing
            /// on an own raise still active weigh 0. Does not take control of the caster. Draws no random number.
            /// </summary>
            /// <param name="entry">The plan's <c>abilities.raise_ground</c> keys.</param>
            private void RaiseGroundRule(AiRaiseUse entry)
            {
                // Own raises that ended by this tick, ascending key. Range: keys of OwnRaises.
                List<int> expired = new List<int>();
                // One own raise: centre tile index to expiry tick.
                foreach (KeyValuePair<int, int> raise in _memory.OwnRaises)
                {
                    if (raise.Value <= _view.Tick)
                    {
                        expired.Add(raise.Key);
                    }
                }
                foreach (int key in expired)
                {
                    _memory.OwnRaises.Remove(key);
                }
                // Positions of the own HQ and complete drop-off structures, for the home weight. Unit: tiles.
                List<FixVec2> homes = new List<FixVec2> { _hq.Position };
                // One own unit, ascending ID.
                foreach (AiUnitView unit in _view.OwnUnits)
                {
                    if (unit.IsStructure && unit.Definition.Economy.IsDropOff && !unit.IsUnderConstruction)
                    {
                        homes.Add(unit.Position);
                    }
                }
                // Enemies inside a patch raised this think.
                SortedSet<EntityId> covered = new SortedSet<EntityId>();
                // Raise intents emitted this think. Unit: commands. Range: 0 to max_commands_per_think.
                int emitted = 0;
                // One own unit, ascending ID.
                foreach (AiUnitView caster in _view.OwnUnits)
                {
                    if (emitted >= entry.MaxCommandsPerThink)
                    {
                        return;
                    }
                    if (!Contains(_view.RaiseUnitIds, caster.Definition.Id) || caster.IsUnderConstruction || !AbilityReady(caster.RaiseReadyTick))
                    {
                        continue;
                    }
                    // Weighted enemy supply of the best patch, and its centre. Unit: supply; tiles.
                    Fix64 score = AiAbilities.ChooseRaise(_view, caster, covered, _memory.OwnRaises, entry, homes, out FixVec2 target);
                    if (score < entry.MinEnemySupply || !Emit(AiIntent.RaiseGround(caster.Id, target)))
                    {
                        continue;
                    }
                    emitted++;
                    // Centre tile of the patch. Unit: tiles. Range: on the map.
                    int tileX = target.X.FloorToInt();
                    int tileY = target.Y.FloorToInt();
                    foreach (AiUnitView foe in _view.VisibleEnemies)
                    {
                        if (AiAbilities.IsRaiseCounted(_view, foe) && System.Math.Max(System.Math.Abs(foe.TileX - tileX), System.Math.Abs(foe.TileY - tileY)) <= _view.RaiseRadiusTiles)
                        {
                            covered.Add(foe.Id);
                        }
                    }
                    _memory.OwnRaises[_view.IndexOf(tileX, tileY)] = _view.Tick + _memory.CommandDelayTicks + _view.RaiseDurationTicks;
                }
            }
        }
    }
}
