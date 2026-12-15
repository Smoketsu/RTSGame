using Rts.Game.Bootstrap;
using Rts.Game.UnitSelection;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Units;
using UnityEngine;

namespace Rts.Game.Hud
{
    // The minimap and the field show the same bounded set of confirmed destinations.
    internal sealed class RallyTargets
    {
        internal const int Limit = 8;
        internal readonly FixVec2[] Points = new FixVec2[Limit];
        internal int Count { get; private set; }

        internal void Collect(Simulation sim, PlayerId viewer, SelectionController selection)
        {
            Count = 0;
            if (selection == null) return;
            var ids = selection.Selected;
            for (int i = 0; i < ids.Count && Count < Limit; i++)
            {
                if (!sim.Units.TryGet(ids[i], out Unit producer) || producer.Owner != viewer || !producer.HasRallyPoint) continue;
                int j = 0;
                while (j < Count && Points[j] != producer.RallyPoint) j++;
                if (j == Count) Points[Count++] = producer.RallyPoint;
            }
        }
    }

    internal sealed class FieldDirections
    {
        private readonly RallyTargets _rallies = new RallyTargets();
        private readonly Vector2[] _placed = new Vector2[BattleWatch.Limit + RallyTargets.Limit];
        private int _used;
        private float _left, _right, _bottom, _top, _trayLeft, _trayBottom;
        private Vector2 _centre;

        internal void Draw(BattlefieldInk ink, LocalCommands commands, SelectionController selection,
            MessageLine messages, Camera camera, Rect canvas)
        {
            float w = canvas.width, h = canvas.height;
            if (w < 500 || h < 430) return;
            _centre = new Vector2(w*.5f,h*.5f);
            _used = 0;
            _left = 53;
            _right = w-53;
            _top = h-Mathf.Min(255,h*.37f);
            _bottom = Mathf.Min(358,h*.43f);
            _trayLeft = w-480;
            _trayBottom = h-(messages == null ? 0 : messages.TrayBottom+54);
            BattleWatch watch = messages?.Watch;
            Simulation sim = commands.Host.Match;
            if (watch != null && watch.Current(commands))
            {
                for (int i = 0; i < BattleWatch.Limit; i++)
                {
                    if (!watch.Read(i, out BattleWatch.Site site)) continue;
                    bool arriving = watch.Arrival(out int focus, out BattleWatch.Site arrival) && i == focus;
                    if (arriving) site = arrival;
                    int x = Mathf.Clamp((int)site.Point.x,0,sim.Terrain.Width-1);
                    int y = Mathf.Clamp((int)site.Point.y,0,sim.Terrain.Height-1);
                    float altitude = sim.Terrain[y*sim.Terrain.Width+x].Height * commands.Host.LayerHeightWorldUnits;
                    Vector3 v = camera.WorldToViewportPoint(new Vector3(site.Point.x,altitude,site.Point.y));
                    if (!Inside(v)) Place(ink, v, i, site.Tint);
                    else if (arriving) ink.Arrival(new Vector2(v.x*w,v.y*h), i, site.Tint);
                }
            }
            _rallies.Collect(sim, commands.LocalPlayer, selection);
            for (int i = 0; i < _rallies.Count; i++)
            {
                FixVec2 p = _rallies.Points[i];
                float altitude = sim.Terrain[sim.Terrain.TileOf(p)].Height * commands.Host.LayerHeightWorldUnits;
                Vector3 v = camera.WorldToViewportPoint(new Vector3(p.X.ToFloatForPresentation(),altitude,p.Y.ToFloatForPresentation()));
                if (Inside(v)) ink.RallyFlag(new Vector2(v.x*w,v.y*h));
                else Place(ink, v, -1, MenuArt.Mint);
            }
        }

        private static bool Inside(Vector3 v) => v.z > 0 && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1;

        private void Place(BattlefieldInk ink, Vector3 viewport, int index, Color32 color)
        {
            Vector2 d = new Vector2((viewport.x-.5f)*_centre.x, (viewport.y-.5f)*_centre.y);
            if (viewport.z < 0) d = d * -1;
            if (d.magnitude < .001f) d = new Vector2(0,-1);
            d = d.normalized;
            float tx = Mathf.Abs(d.x) < .0001f ? float.MaxValue : ((d.x < 0 ? _left : _right)-_centre.x)/d.x;
            float ty = Mathf.Abs(d.y) < .0001f ? float.MaxValue : ((d.y < 0 ? _bottom : _top)-_centre.y)/d.y;
            Vector2 p = _centre + d*Mathf.Min(tx,ty);
            bool vertical = tx < ty;
            // Separate nearly parallel bearings along the same edge without changing their arrow directions.
            for (int k = 0; k < 3*(_placed.Length*2+1); k++)
            {
                int slot = k % (_placed.Length*2+1);
                float slide = ((slot+1)/2) * (slot%2 == 0 ? 78 : -78);
                float inset = 78 * (k / (_placed.Length*2+1));
                Vector2 q = p + (vertical ? new Vector2(d.x > 0 ? -inset : inset, slide) : new Vector2(slide, d.y > 0 ? -inset : inset));
                q.x = Mathf.Clamp(q.x,_left,_right);
                q.y = Mathf.Clamp(q.y,_bottom,_top);
                if (q.y > _trayBottom && q.x > _trayLeft) q.x = Mathf.Max(_left, _trayLeft);
                bool overlaps = false;
                for (int j = 0; j < _used; j++)
                    if ((_placed[j]-q).magnitude < 76) { overlaps = true; break; }
                if (overlaps) continue;
                _placed[_used++] = q;
                ink.Direction(q,d,index,color);
                return;
            }
        }
    }
}
