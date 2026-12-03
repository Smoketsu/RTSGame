// rts/src/Ai/AiBrainAbilities.cs
// Rule AB of the skirmish AI (rts/docs/specs/ai_earth_abilities.md 1.1, 1.4, 1.8): one ability-use path driven by the optional per-faction plan object
// "abilities". A part of the Turn partial class (as AiBrainRaids.cs), called from rule 6 (Army) after unit control and the profile casts, before wall breach,
// the support trail and the stance orders, only when the plan has abilities. It calls each present decision rule in ordinal order of its rule ID
// (grounding, raise_ground, recast); a future burnout rule would sort first. Package A1 built the empty path; package A2 adds the grounding rule.
// Reads only the view, the plan entry and AiMemory. No random draw. Integers and Fix64 only; own units walked in ascending ID order.
using System;
using System.Collections.Generic;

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
            }
        }
    }
}
