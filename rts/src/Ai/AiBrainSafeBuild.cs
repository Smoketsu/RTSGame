// rts/src/Ai/AiBrainSafeBuild.cs
// Safe defence pairs (skirmish_cpu CLAUDE plan work item 2, only with use_safe_defence_pairs): the exempt order of rule SD (a raided drop-off with no own static defence near it) chooses a (site, builder) pair that the AI can see is not under fire, instead of sending the one nearest worker to the one preferred tile. Part of Rts.Ai (a partial of AiBrain's Turn).
// Candidates: up to 4 sites (the preferred tile of TryFindDefenceSite first, then the other legal tiles in its own ranking that lie within the defence's weapon range of the drop-off and nearer the threat than the drop-off is; the limits are the constants below, fixed by the work item) and up to 3 free workers per site (PickBuilder's order).
// A pair is safe when Exposed(site centre) == 0 and PathExposed(builder position, site centre) == 0 (rule RX's visible-threat functions; hidden units are never read). The first safe pair in site rank, then builder distance, then builder ID order is ordered through TryBuild (so the retry, supply, money, explored-tile and command-limit checks are the existing ones). No safe pair: nothing is ordered, nothing is reserved, the retry timer is untouched, refusal "no_safe_pair"; nothing is remembered, the next think recomputes from state.
// Integers and Fix64 only; sites in scan order then a stable insertion sort, workers in view order (ascending ID).
using System.Collections.Generic;
using Rts.Sim.Core;
using Rts.Sim.Units;

namespace Rts.Ai
{
    public static partial class AiBrain
    {
        private sealed partial class Turn
        {
            /// <summary>Most defence sites examined for one raided drop-off (the preferred tile and up to 3 alternates). Fixed by the work item's specification, not a tuning value. Unit: sites. Range: 4.</summary>
            private const int SafePairSites = 4;

            /// <summary>Most free workers examined per site. Fixed by the work item's specification, not a tuning value. Unit: workers. Range: 3.</summary>
            private const int SafePairBuilders = 3;

            /// <summary>Observation only (read by no decision): "" or the suffix the note of the last safe-pair order gets: "_alt_site" when the site was not the preferred one, "_alt_builder" when the builder was not the nearest free worker to its site, both together "_alt_site_builder". Unit: text.</summary>
            private string _pairSuffix = string.Empty;

            /// <summary>
            /// The exempt order of rule SD with safe pairs: sets <c>_buildRefusal</c> to "no_safe_pair" when no candidate pair is safe, otherwise orders the first safe pair through <see cref="TryBuild"/> (its code is then the usual one).
            /// With no free worker at all the old single-pair path runs, so the code is the usual "no_builder".
            /// </summary>
            /// <param name="origin">The raided drop-off's position. Unit: tiles.</param>
            /// <param name="toward">Where the raid was seen (the placement's "threatened side" point). Unit: tiles.</param>
            private void BuildSafeDefence(FixVec2 origin, FixVec2 toward)
            {
                // The defence to build, or null when none fits.
                UnitDefinition? defence = PickDefence(new List<MovementLayer>());
                if (defence == null)
                {
                    _buildRefusal = "no_defence_fits";
                    return;
                }
                // Legal sites in scan order, then stably ranked by squared distance to the threat (lowest first), so the first is what TryFindDefenceSite returns.
                List<(int X, int Y, Fix64 Squared)> ranked = new List<(int X, int Y, Fix64 Squared)>();
                foreach ((int X, int Y, Fix64 Squared) site in DefenceSites(origin, toward))
                {
                    // Insertion index: after every entry with a squared distance not above this one's (stable). Unit: list index. Range: 0 to ranked.Count.
                    int at = ranked.Count;
                    while (at > 0 && ranked[at - 1].Squared > site.Squared)
                    {
                        at--;
                    }
                    ranked.Insert(at, site);
                }
                if (ranked.Count == 0)
                {
                    _buildRefusal = "no_defence_site";
                    return;
                }
                // Squared reach of the defence's weapon around the drop-off, and the drop-off's own squared distance to the threat. Unit: squared tiles. Range: 0 upward.
                Fix64 reach = defence.Weapon == null ? Fix64.Zero : defence.Weapon.RangeTiles;
                Fix64 reachSquared = reach * reach;
                Fix64 originSquared = (origin - toward).LengthSquared();
                // The candidate sites, preferred first. Unit: tiles.
                List<(int X, int Y)> sites = new List<(int X, int Y)> { (ranked[0].X, ranked[0].Y) };
                for (int i = 1; i < ranked.Count && sites.Count < SafePairSites; i++)
                {
                    if (defence.Weapon != null && ranked[i].Squared < originSquared && (_view.CentreOf(ranked[i].X, ranked[i].Y) - origin).LengthSquared() <= reachSquared)
                    {
                        sites.Add((ranked[i].X, ranked[i].Y));
                    }
                }
                // True once any site has a free worker. Unit: boolean.
                bool anyBuilder = false;
                _pairSuffix = string.Empty;
                // Rank of the site being examined (0 is the preferred one). Unit: sites. Range: 0 to 3.
                int siteRank = -1;
                foreach ((int x, int y) in sites)
                {
                    siteRank++;
                    // Centre of the site. Unit: tiles.
                    FixVec2 centre = _view.CentreOf(x, y);
                    List<AiUnitView> builders = NearestFreeBuilders(centre, SafePairBuilders);
                    anyBuilder |= builders.Count > 0;
                    if (Exposed(centre) > 0)
                    {
                        continue;
                    }
                    // Rank of the worker being examined at this site (0 is the nearest). Unit: workers. Range: 0 to 2.
                    int builderRank = -1;
                    foreach (AiUnitView builder in builders)
                    {
                        builderRank++;
                        if (PathExposed(builder.Position, centre) == 0)
                        {
                            _pairSuffix = (siteRank > 0 ? "_alt_site" : string.Empty) + (builderRank > 0 ? "_alt_builder" : string.Empty);
                            _forcedBuilder = builder;
                            try
                            {
                                _defenceOrdered |= TryBuild(defence, (x, y), false, AiBudget.Defence);
                            }
                            finally
                            {
                                _forcedBuilder = null;
                            }
                            return;
                        }
                    }
                }
                if (!anyBuilder)
                {
                    // No free worker: the old path gives its usual refusal ("no_builder").
                    _defenceOrdered |= TryBuild(defence, (sites[0].X, sites[0].Y), false, AiBudget.Defence);
                    return;
                }
                Refuse("no_safe_pair");
            }

            /// <summary>The up to <paramref name="count"/> own workers without a build order (and not picked this think) nearest <paramref name="site"/>, in PickBuilder's order: squared distance, ties to the lowest ID.</summary>
            /// <param name="site">Centre of the building site. Unit: tiles.</param>
            /// <param name="count">Most workers returned. Unit: workers. Range: 1 upward.</param>
            private List<AiUnitView> NearestFreeBuilders(FixVec2 site, int count)
            {
                // The workers found, nearest first, and their squared distances. Unit: workers, squared tiles.
                List<AiUnitView> found = new List<AiUnitView>();
                List<Fix64> distances = new List<Fix64>();
                foreach (AiUnitView unit in _view.OwnUnits)
                {
                    if (!unit.IsWorker || unit.HasBuildOrder || _pickedBuilders.Contains(unit.Id))
                    {
                        continue;
                    }
                    // Squared distance of this worker to the site. Unit: squared tiles. Range: 0 upward.
                    Fix64 squared = (unit.Position - site).LengthSquared();
                    // Insertion index after every entry not farther than this one (OwnUnits is ascending ID, so ties keep the lowest ID first). Unit: list index.
                    int at = found.Count;
                    while (at > 0 && distances[at - 1] > squared)
                    {
                        at--;
                    }
                    found.Insert(at, unit);
                    distances.Insert(at, squared);
                }
                if (found.Count > count)
                {
                    found.RemoveRange(count, found.Count - count);
                }
                return found;
            }
        }
    }
}
