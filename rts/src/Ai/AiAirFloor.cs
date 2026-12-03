// rts/src/Ai/AiAirFloor.cs
// Rule AI-1 of the skirmish AI (rts/docs/specs/fire_faction.md F4.2): the anti-air floor. Once the enemy model holds air army supply of at least the plan's
// anti_air_trigger_supply, the mix handed to the budget is raised so that the weight on units whose weapon can target air is at least min_anti_air_share of the total.
// The added weight is spread over the plan composition's anti-air units. Pure: reads the view, the plan, the mix and the model counts; no random draw; integers and
// Fix64 only; IDs in ordinal order. Part of Rts.Ai; called from the AiBrain constructor where the composition is set. A plan without min_anti_air_share (every plan
// except Fire's) is never changed.
using System;
using System.Collections.Generic;
using Rts.Sim.Core;
using Rts.Sim.Units;

namespace Rts.Ai
{
    /// <summary>The anti-air floor on a mix. Stateless.</summary>
    public static class AiAirFloor
    {
        /// <summary>True when the unit's weapon lists air in can_target.</summary>
        /// <param name="definition">A unit definition.</param>
        private static bool IsAntiAir(UnitDefinition definition)
        {
            return definition.Weapon != null && definition.Weapon.CanTargetAir;
        }

        /// <summary>
        /// Returns <paramref name="mix"/> unchanged (the same object) when the floor does not apply or is met; otherwise a new mix with the floor weight added (F4.2 steps 1 to 4).
        /// </summary>
        /// <param name="view">What the AI may know this think (unit catalogue, supply).</param>
        /// <param name="plan">The faction plan (share, trigger, composition P, faction for the pool fallback).</param>
        /// <param name="mix">The mix M before the budget. Unit: weight. Range: 0 upward each.</param>
        /// <param name="model">The enemy model counts. Unit: units. Range: 0 upward each.</param>
        public static IReadOnlyDictionary<string, int> Apply(AiWorldView view, AiFactionPlan plan, IReadOnlyDictionary<string, int> mix, SortedDictionary<string, Fix64> model)
        {
            // Share s. Unit: fraction. Range: 0 to 0.9.
            Fix64 share = plan.MinAntiAirShare;
            if (share <= Fix64.Zero)
            {
                return mix;
            }
            // Enemy air army supply E in the model. Unit: supply. Range: 0 upward.
            Fix64 enemyAir = AiIntel.LayerSupply(view, model, MovementLayer.Air);
            // Total weight T and anti-air weight A of the mix. Unit: weight. Range: 0 upward.
            int total = 0;
            int antiAir = 0;
            // One mix entry, ordinal ID order is not needed for sums.
            foreach (KeyValuePair<string, int> pair in mix)
            {
                total += pair.Value;
                if (view.Content.Units.TryGetValue(pair.Key, out UnitDefinition? definition) && IsAntiAir(definition))
                {
                    antiAir += pair.Value;
                }
            }
            if (enemyAir < Fix64.FromInt(plan.AntiAirTriggerSupply) || total == 0 || Fix64.FromInt(antiAir) >= share * Fix64.FromInt(total))
            {
                return mix;
            }
            // Weight D to add so that (A + D) / (T + D) is at least s. Unit: weight. Range: 1 upward.
            int add = ((share * Fix64.FromInt(total) - Fix64.FromInt(antiAir)) / (Fix64.One - share)).CeilingToInt();
            // Basis b_i by anti-air unit ID, ordinal order: the plan's positive anti-air weights, else 1 for each anti-air pool unit. Unit: weight. Range: 1 upward.
            SortedDictionary<string, int> basis = new SortedDictionary<string, int>(StringComparer.Ordinal);
            // One plan composition entry.
            foreach (KeyValuePair<string, int> pair in plan.Composition)
            {
                if (pair.Value > 0 && view.Content.Units.TryGetValue(pair.Key, out UnitDefinition? definition) && IsAntiAir(definition))
                {
                    basis[pair.Key] = pair.Value;
                }
            }
            if (basis.Count == 0)
            {
                // One pool unit of the faction.
                foreach (UnitDefinition unit in AiCounter.Pool(view, plan.FactionId))
                {
                    if (IsAntiAir(unit))
                    {
                        basis[unit.Id] = 1;
                    }
                }
            }
            if (basis.Count == 0)
            {
                return mix;
            }
            // Sum B of the basis. Unit: weight. Range: 1 upward.
            int basisTotal = 0;
            foreach (int weight in basis.Values)
            {
                basisTotal += weight;
            }
            // The new mix, a copy of the old one in ordinal ID order.
            SortedDictionary<string, int> result = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> pair in mix)
            {
                result[pair.Key] = pair.Value;
            }
            // Weight handed out so far, and the ID with the largest basis (ties to the lowest ordinal ID, which the ascending walk keeps). Unit: weight; unit ID.
            int given = 0;
            string largest = string.Empty;
            // One basis entry, ordinal ID order.
            foreach (KeyValuePair<string, int> pair in basis)
            {
                // Integer share floor(D x b_i / B). Unit: weight. Range: 0 to D.
                int part = (int)((long)add * pair.Value / basisTotal);
                result.TryGetValue(pair.Key, out int old);
                result[pair.Key] = old + part;
                given += part;
                if (largest.Length == 0 || pair.Value > basis[largest])
                {
                    largest = pair.Key;
                }
            }
            result[largest] += add - given;
            return result;
        }
    }
}
