// Presentation data for a single placement or a wall drag. Command validation stays in the simulation.
using System.Collections.Generic;
using Rts.Game.Presentation;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Economy;
using Rts.Sim.Teams;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    internal enum SiteState { Valid, Blocked, Uncertain, Short }

    internal sealed class BuildGuide
    {
        internal readonly struct Stamp
        {
            internal readonly int Tile;
            internal readonly SiteState State;
            internal Stamp(int tile, SiteState state) { Tile = tile; State = state; }
        }

        internal readonly List<Stamp> Marks = new List<Stamp>();
        internal int LinkTile { get; private set; } = -1;
        internal int Frame { get; private set; } = -1;
        private readonly Image _panel, _edge, _trim;
        private readonly RawImage _portrait;
        private readonly Text _name, _status, _common, _rare, _duration, _detail;
        private string _id;
        private (int, int, int, int, int, int, string, string) _last;
        private int _distance;
        private string _context;

        internal BuildGuide(Transform parent)
        {
            _panel = HudBuild.Image(parent, "Construction preview", new Vector2(1,0), new Vector2(-20,227),
                new Vector2(540,156), HudBuild.PanelColor);
            Transform p = _panel.transform;
            _trim = HudSkin.Trim(p,8,32);
            _edge = MenuArt.Box(p,0,0,5,156,MenuArt.Mint);
            _portrait = MenuArt.Art(p,null,15,12,70,70,Color.white);
            _name = MenuArt.Label(p,"",98,6,295,37,25,MenuArt.Light);
            MenuArt.Label(p,"Esc  Cancel",406,8,118,30,15,MenuArt.Soft,TextAnchor.MiddleRight);
            _status = MenuArt.Label(p,"",98,42,424,37,20,MenuArt.Mint);
            MenuArt.Box(p,15,87,509,1,MenuArt.Line);
            _common = Metric(p,HudSkin.Common,15);
            _rare = Metric(p,HudSkin.Rare,187);
            _duration = Metric(p,HudSkin.Timepiece,342);
            _detail = MenuArt.Label(p,"",16,123,508,27,16,MenuArt.Soft,TextAnchor.MiddleLeft,false);
            Hide();
        }

        private static Text Metric(Transform parent, int icon, float x)
        {
            HudSkin.Icon(parent,icon,x,93,26);
            return MenuArt.Label(parent,"",x+32,89,138,34,17,MenuArt.Light);
        }

        // Keep the tile under the pointer visible. The opposite dock clears the minimap.
        internal void Dock(float fromRight, float fromBottom, float width)
        {
            bool obscured = fromRight < 628 && fromBottom > 145 && fromBottom < 472;
            _panel.rectTransform.anchoredPosition = obscured ? new Vector2(560-width,340) : new Vector2(-20,227);
        }

        internal void Hide()
        {
            if (_panel.gameObject.activeSelf) _panel.gameObject.SetActive(false);
            Marks.Clear();
            Frame = LinkTile = -1;
        }

        internal static Color Tint(SiteState state) => state == SiteState.Valid ? MenuArt.Mint :
            state == SiteState.Uncertain ? MenuArt.Gold : MenuArt.Coral;

        internal static int Capacity(Simulation sim, Player player, UnitDefinition wall)
        {
            if (EconomyRules.FirstMissingRequirement(sim,player.Id,wall) != null) return 0;
            int supply = EconomyRules.SupplyOf(sim,wall);
            if (player.SupplyUsed > player.SupplyCap) return 0;
            int room = supply > 0 ? (player.SupplyCap-player.SupplyUsed)/supply : int.MaxValue;
            if (wall.CostCommon > 0) room = Mathf.Min(room,player.Common/wall.CostCommon);
            if (wall.CostRare > 0) room = Mathf.Min(room,player.Rare/wall.CostRare);
            return room;
        }

        // Only visible, non-depleted deposits can supply an economic hint. Distances are centre-to-centre.
        private void FindLink(Simulation sim, PlayerId owner, UnitDefinition def, int tile)
        {
            LinkTile = -1;
            _distance = -1;
            _context = null;
            if (tile < 0) return;
            FixVec2 centre = sim.Terrain.CentreOf(tile);
            TeamId team = sim.Players.TeamOf(owner);
            if (def.Economy.IsDropOff)
            {
                _context = "No visible deposits";
                Fix64 best = Fix64.Zero;
                foreach (var field in sim.Resources.All)
                {
                    if (!sim.Vision.IsTileVisible(team,field.X,field.Y) || field.IsDepleted) continue;
                    int index = sim.Terrain.IndexOf(field.X,field.Y);
                    Fix64 d = (sim.Terrain.CentreOf(index)-centre).LengthSquared();
                    if (LinkTile >= 0 && d >= best) continue;
                    LinkTile = index;
                    best = d;
                    _context = field.Kind == ResourceKind.Common ? "Nearest visible common" : "Nearest visible rare";
                }
                if (LinkTile >= 0) _distance = Mathf.RoundToInt(Mathf.Sqrt(best.ToFloatForPresentation())*10);
            }
            else if (def.Economy.IsStaticDefence)
            {
                Unit drop = EconomyRules.NearestDropOff(sim,owner,centre);
                if (drop == null) { _context = "A completed drop-off is required"; return; }
                LinkTile = sim.Terrain.TileOf(drop.Position);
                _distance = Mathf.RoundToInt(Mathf.Sqrt((drop.Position-centre).LengthSquared().ToFloatForPresentation())*10);
                _context = drop.Definition.DisplayName;
            }
        }

        internal SiteState Single(Simulation sim, Player owner, UnitDefinition def, int x, int y)
        {
            Marks.Clear();
            string reason = EconomyRules.PlacementProblem(sim,owner.Id,def.Id,x,y);
            int tile = sim.Terrain.Contains(x,y) ? sim.Terrain.IndexOf(x,y) : -1;
            bool hidden = tile >= 0 && !sim.Vision.IsTileVisible(sim.Players.TeamOf(owner.Id),x,y);
            SiteState state = reason == "insufficient_resources" ? SiteState.Short :
                reason != null ? SiteState.Blocked : hidden ? SiteState.Uncertain : SiteState.Valid;
            if (tile >= 0) Marks.Add(new Stamp(tile,state));
            FindLink(sim,owner.Id,def,tile);
            Show(sim,owner,def,state,reason,1,1,0);
            return state;
        }

        internal void Line(Simulation sim, Player owner, Unit worker, UnitDefinition def,
            List<(int X, int Y)> line, List<(int X, int Y)> orders)
        {
            int affordable = Capacity(sim,owner,def), eligible = 0, uncertain = 0;
            string reason = null;
            TeamId team = sim.Players.TeamOf(owner.Id);
            Marks.Clear();
            orders.Clear();
            foreach (var (x,y) in line)
            {
                string problem = EconomyRules.WallLineTileProblem(sim,worker,x,y);
                if (problem == null) orders.Add((x,y));
                // Preserve the existing command tiles. Never infer the visible count from that list.
                int tile = sim.Terrain.Contains(x,y) ? sim.Terrain.IndexOf(x,y) : -1;
                bool unknown = tile >= 0 && sim.Vision.IsTileExplored(team,x,y) && !sim.Vision.IsTileVisible(team,x,y);
                if (unknown)
                {
                    // Only repeat fog-safe reasons known from the map or our own orders.
                    string known = EconomyRules.PlacementProblem(sim,owner.Id,def.Id,x,y);
                    problem = known == "tile_blocked" || known == "on_resource_field" || known == "site_pending" ? known : null;
                }
                SiteState mark = SiteState.Blocked;
                if (problem == null)
                {
                    bool occupied = unknown || Occupied(sim,team,tile);
                    if (occupied) uncertain++;
                    mark = eligible++ >= affordable ? SiteState.Short : occupied ? SiteState.Uncertain : SiteState.Valid;
                }
                else if (reason == null) reason = problem;
                Marks.Add(new Stamp(tile,mark));
            }
            int funded = Mathf.Min(eligible,affordable);
            LinkTile = _distance = -1;
            _context = null;
            SiteState state = eligible == 0 ? SiteState.Blocked : funded < eligible ? SiteState.Short :
                uncertain > 0 || eligible < Marks.Count ? SiteState.Uncertain : SiteState.Valid;
            Show(sim,owner,def,state,reason,eligible,funded,uncertain);
        }

        private static bool Occupied(Simulation sim, TeamId team, int tile)
        {
            foreach (Unit unit in sim.Units.All)
                if (unit.EffectiveLayer != MovementLayer.Air && sim.Terrain.TileOf(unit.Position) == tile &&
                    FogView.CanSee(sim,team,unit)) return true;
            return false;
        }

        private void Show(Simulation sim, Player owner, UnitDefinition def, SiteState state,
            string reason, int eligible, int funded, int uncertain)
        {
            Frame = Time.frameCount;
            if (!_panel.gameObject.activeSelf) _panel.gameObject.SetActive(true);
            int common = def.CostCommon * eligible, rare = def.CostRare * eligible;
            int shortC = Mathf.Max(0,common-owner.Common), shortR = Mathf.Max(0,rare-owner.Rare);
            string missing = EconomyRules.FirstMissingRequirement(sim,owner.Id,def);
            var key = (eligible, funded, Marks.Count, uncertain, _distance, (int)state, reason, _context);
            if (_id == def.Id && _last.Equals(key) && _shortC == shortC && _shortR == shortR && _missing == missing) return;
            _id = def.Id;
            _last = key;
            _shortC = shortC;
            _shortR = shortR;
            _missing = missing;
            RosterArt.Bind(_portrait,def.Id);
            HudSkin.Paint(_trim,def.FactionId);
            _name.text = def.DisplayName;
            _edge.color = _status.color = Tint(state);
            _common.color = shortC > 0 ? MenuArt.Coral : MenuArt.Light;
            _rare.color = shortR > 0 ? MenuArt.Coral : MenuArt.Light;
            _common.text = common + " common";
            _rare.text = rare + " rare";
            _duration.text = HudBuild.Seconds(EconomyRules.BuildTicks(sim,def),sim.Clock.TicksPerSecond)
                + (def.Economy.IsWall ? " each" : " build");
            string lack = shortC > 0 || shortR > 0 ? "Need " + (shortC > 0 ? shortC+" more common" : "") +
                (shortC > 0 && shortR > 0 ? " and " : "") + (shortR > 0 ? shortR+" more rare" : "") : "Supply limit reached";
            if (missing != null) _status.text = "Requires " + HudBuild.NameOf(sim,missing);
            else if (def.Economy.IsWall && eligible > 0)
                _status.text = funded + " of " + Marks.Count + " affordable" +
                    (Marks.Count > eligible ? "   /   " + (Marks.Count-eligible) + " blocked" : "");
            else if (state == SiteState.Short) _status.text = lack;
            else if (reason != null) _status.text = RejectionTexts.For(reason) ?? "Cannot build here";
            else _status.text = state == SiteState.Uncertain ? "Out of sight   /   Site unconfirmed" : "Ready to place";
            if (def.Economy.IsWall)
                _detail.text = funded < eligible && missing == null ? lack + " for the full line" :
                    uncertain > 0 ? "Amber sites depend on visibility or units moving clear" :
                    "Drag to plan a line. Release to send the order.";
            else if (_distance >= 0)
                _detail.text = _context + "   /   " + (_distance/10f).ToString("0.0") + " tiles" +
                    (def.Economy.IsStaticDefence ? "   /   Limit " + sim.Tuning.Economy.BaseRadiusTiles.ToFloatForPresentation().ToString("0.#") : "");
            else _detail.text = _context ?? "Click to order. Hold Shift to keep placing.";
        }

        private int _shortC, _shortR;
        private string _missing;
    }
}
