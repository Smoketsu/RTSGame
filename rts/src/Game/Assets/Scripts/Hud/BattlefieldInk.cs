using UnityEngine;
using UnityEngine.UI;
using Rts.Sim.Statuses;

namespace Rts.Game.Hud
{
    internal enum FieldOrder { Move, Rally, Gather, AttackMove, Attack, Cast }

    /// <summary>All coordinates are in reference canvas units, with the origin at bottom left.</summary>
    internal sealed class BattlefieldInk
    {
        private static readonly Color32 Dark = new Color32(5, 14, 27, 229);
        private static readonly Color32 Mint = new Color32(96, 255, 207, 255);
        private static readonly Color32 Gold = new Color32(255, 216, 94, 255);
        private static readonly Color32 Red = new Color32(255, 98, 77, 255);
        private static readonly Color32 Ice = new Color32(139, 203, 255, 255);
        private static readonly Color32 White = new Color32(255, 252, 217, 255);
        private static readonly Vector2[] Circle = MakeCircle();
        private readonly Rect[] _taken = new Rect[384];
        private int _used;
        private Rect _timeline, _core;
        private float _height;
        private VertexHelper _v;

        private static Vector2[] MakeCircle()
        {
            var table = new Vector2[49];
            for (int i = 0; i <= 48; i++)
            {
                float a = i * Mathf.PI / 24f;
                table[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }
            return table;
        }

        internal void Begin(VertexHelper vertices)
        {
            vertices.Clear();
            _v = vertices;
            _used = 0;
            _height = float.MaxValue;
        }

        // Preserve room for one order marker and the aim reticle below uGUI's 65k vertex limit.
        internal void Layout(Rect canvas, RectTransform timeline, RectTransform core)
        {
            _height = canvas.height;
            _timeline = TopPanel(canvas, timeline);
            _core = TopPanel(canvas, core);
        }

        private static Rect TopPanel(Rect canvas, RectTransform panel)
        {
            if (panel == null) return default;
            Vector2 size = panel.sizeDelta;
            return new Rect((canvas.width - size.x)*.5f - 12, canvas.height + panel.anchoredPosition.y - size.y - 10,
                size.x + 24, size.y + 20);
        }

        internal bool Full => _v.currentVertCount > 62600 || _used == _taken.Length;

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            int n = _v.currentVertCount;
            _v.AddVert(a, color, Vector2.zero);
            _v.AddVert(b, color, Vector2.zero);
            _v.AddVert(c, color, Vector2.zero);
            _v.AddVert(d, color, Vector2.zero);
            _v.AddTriangle(n, n + 1, n + 2);
            _v.AddTriangle(n, n + 2, n + 3);
        }

        private void Box(float x, float y, float w, float h, Color32 color)
        {
            if (w <= 0) return;
            Quad(new Vector2(x,y), new Vector2(x,y+h), new Vector2(x+w,y+h), new Vector2(x+w,y), color);
        }

        private void Diamond(Vector2 p, float r, Color32 color)
        {
            Quad(p + new Vector2(-r,0), p + new Vector2(0,r), p + new Vector2(r,0), p + new Vector2(0,-r), color);
        }

        private void Stroke(Vector2 a, Vector2 b, float width, Color32 color)
        {
            Vector2 d = (b-a).normalized;
            Vector2 side = new Vector2(-d.y, d.x) * (.5f * width);
            Quad(a-side, a+side, b+side, b-side, color);
        }

        internal void Link(Vector2 from, Vector2 to)
        {
            Vector2 delta = to-from;
            float distance = delta.magnitude;
            if (distance < 25) return;
            Vector2 direction = delta.normalized;
            float spacing = Mathf.Max(17, distance/42);
            for (float d = 18; d < distance-16; d += spacing)
            {
                Vector2 p = from + direction*d;
                Stroke(p,p+direction*8,5,Dark);
                Stroke(p,p+direction*8,2.5f,Gold);
            }
            Diamond(to,13,Dark);
            Diamond(to,9,Gold);
            Diamond(to,5,Dark);
        }

        internal void Footprint(Vector2 centre, Vector2 a, Vector2 b, SiteState state)
        {
            Color32 tone = state == SiteState.Valid ? Mint : state == SiteState.Uncertain ? Gold : Red;
            // Project both map axes so corners stay attached as the camera turns.
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector2 p = centre + a*i + b*j;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        float w = pass == 0 ? 6 : 3;
                        Color32 color = pass == 0 ? Dark : tone;
                        Stroke(p,p-a*(i*.36f),w,color);
                        Stroke(p,p-b*(j*.36f),w,color);
                    }
                }
            float size = Mathf.Min(1, Mathf.Max(.45f, (a.magnitude + b.magnitude)/56));
            Vector2 badge = centre - new Vector2(0, (Mathf.Abs(a.y)+Mathf.Abs(b.y))*.82f);
            Diamond(badge,21*size,Dark);
            Diamond(badge,17*size,tone);
            Diamond(badge,14*size,Dark);
            if (state == SiteState.Valid)
            {
                Vector2 low = badge+new Vector2(-2,-4)*size;
                Stroke(badge+new Vector2(-7,1)*size,low,3*size,tone);
                Stroke(low,badge+new Vector2(7,6)*size,3*size,tone);
            }
            else if (state == SiteState.Blocked)
            {
                Vector2 d = new Vector2(5,5)*size;
                Stroke(badge-d,badge+d,3*size,tone);
                d = new Vector2(-5,5)*size;
                Stroke(badge-d,badge+d,3*size,tone);
            }
            else if (state == SiteState.Short)
                Stroke(badge-new Vector2(7,0)*size,badge+new Vector2(7,0)*size,3*size,tone);
            else
            {
                Box(badge.x-1.6f*size,badge.y-size,3.2f*size,9*size,tone);
                Diamond(badge-new Vector2(0,5)*size,2*size,tone);
            }
        }

        internal void WorkBar(Vector2 p, WorkItem job)
        {
            for (int lane = 0; lane < 4; lane++, p.y += 17)
            {
                Rect area = new Rect(p.x-58,p.y,108,16);
                if (p.y+16 > _height || area.Overlaps(_timeline) || area.Overlaps(_core)) return;
                bool conflict = false;
                for (int i = 0; i < _used; i++)
                    if (_taken[i].Overlaps(area)) { conflict = true; break; }
                if (conflict) continue;
                _taken[_used++] = area;
                Color32 tone = job.Stopped ? Red : job.Site || job.Stage == WorkStage.Building ? Gold : Mint;
                Box(p.x-47,p.y+2,94,12,Dark);
                Box(p.x-42,p.y+5,86,6,new Color32(63,73,90,255));
                Box(p.x-42,p.y+5,86*job.Progress,6,tone);
                Vector2 icon = p + new Vector2(-48,8);
                Diamond(icon,11,Dark);
                if (job.Stopped)
                {
                    for (int i = 0; i < 8; i++)
                        Stroke(p+new Vector2(-39+i*10,5),p+new Vector2(-35+i*10,11),3,Dark);
                    Box(icon.x-4,icon.y-4,3,8,tone);
                    Box(icon.x+1,icon.y-4,3,8,tone);
                }
                else if (job.Site || job.Stage == WorkStage.Building)
                {
                    Box(icon.x-5,icon.y-1.5f,10,3,tone);
                    Box(icon.x-1.5f,icon.y-5,3,10,tone);
                }
                else Diamond(icon,5,tone);
                return;
            }
        }

        // The far arc is quieter, keeping the unit's feet and owner colour visible.
        private void Arc(Vector2 p, float r, float ratio, float width, int step, Color32 tone)
        {
            for (int i = 0; i < 48; i += step)
            {
                Vector2 a = Circle[i], b = Circle[i+step];
                a.y *= ratio;
                b.y *= ratio;
                Color32 tint = tone;
                if (i < 24) tint.a = (byte)(tone.a * .52f);
                Quad(p + a * (r-width), p + a*r, p + b*r, p + b*(r-width), tint);
            }
        }

        internal void Ring(Vector2 p, float r, float ratio, Color32 accent, bool compact)
        {
            int step = compact ? 4 : r < 30 ? 2 : 1;
            Arc(p, r+1.5f, ratio, 5f, step, Dark);
            Arc(p, r, ratio, 2.3f, step, accent);
            if (compact) return;
            Vector2 front = p - new Vector2(0, (r-1)*ratio);
            Diamond(front, 7, Dark);
            Diamond(front, 4.7f, White);
        }

        internal void Focus(Vector2 centre, float radius)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 tip = centre + new Vector2(radius*i,0);
                Vector2 end = tip + new Vector2(11*i,0);
                if (_used < _taken.Length - 1) _taken[_used++] = new Rect(tip.x + (i < 0 ? -15 : -4), tip.y-14, 19, 28);
                for (int pass = 0; pass < 2; pass++)
                {
                    Color32 tone = pass == 0 ? Dark : White;
                    float width = pass == 0 ? 8 : 4;
                    Stroke(tip, end+new Vector2(0,10), width, tone);
                    Stroke(tip, end-new Vector2(0,10), width, tone);
                }
            }
        }

        internal void Health(Vector2 top, float diameter, float hp, float shield, bool ally, bool selected,
            CombatSignal signal = default, int tick = 0, UnitStatusSet status = null)
        {
            float w = Mathf.Round(Mathf.Clamp(diameter * .65f, 38, 88));
            float x = Mathf.Round(top.x - w * .5f);
            float y = Mathf.Round(top.y);
            float h = shield >= 0 ? 16 : 12;
            // Three lanes maximum. Keep the bar near its owner when the formation is packed.
            bool grounded = status != null && status.IsGrounded;
            bool slowed = status != null && status.IsSlowed;
            int drops = status == null ? 0 : Mathf.Min(3, status.DrenchHits);
            bool incoming = signal.Landing > tick;
            int badges = (grounded ? 1 : 0) + (slowed ? 1 : 0) + (drops > 0 ? 1 : 0) + (incoming ? 1 : 0);
            float right = x + w + 3;
            float row = badges == 0 ? h+5 : 22;
            float width = w+19+badges*19;
            float ceiling = _height;
            if (_timeline.width > 0 && x-14 < _timeline.x+_timeline.width && x-14+width > _timeline.x)
                ceiling = Mathf.Min(ceiling, _timeline.y);
            if (_core.width > 0 && x-14 < _core.x+_core.width && x-14+width > _core.x)
                ceiling = Mathf.Min(ceiling, _core.y);
            // Keep a label close to its owner. Never pin a hidden unit to a distant HUD edge.
            if (y > ceiling + 52) return;
            bool down = y + row*3 > ceiling;
            y = Mathf.Min(y, ceiling - row);
            for (int lane = 0; lane < 3; lane++)
            {
                Rect candidate = new Rect(x-14, y-3, width, row);
                bool conflict = false;
                for (int i = 0; i < _used; i++)
                    if (_taken[i].Overlaps(candidate)) { conflict = true; break; }
                if (!conflict) { _taken[_used++] = candidate; break; }
                if (lane == 2) return;
                y += down ? -row : row;
                if (y < top.y-74) return;
            }
            Box(x-2, y, w+4, h, Dark);
            Box(x, y+3, w, 6, new Color32(55,64,77,255));
            if (signal.HitUntil > tick && signal.Before > hp)
                Box(x + w*hp, y+3, w*(signal.Before-hp), 6, White);
            if (signal.ShieldUntil > tick) Box(x-2, y+h, w+4, 2, Ice);
            Color32 fill = hp <= .25f ? Red : hp <= .5f ? Gold : Mint;
            Box(x, y+3, w * Mathf.Clamp01(hp), 6, fill);
            for (int i = 1; i < 4; i++) Box(x + Mathf.Round(w*i*.25f), y+3, 1, 6, Dark);
            if (shield >= 0) Box(x, y+11, w * Mathf.Clamp01(shield), 3, Ice);
            if (!ally)
            {
                Diamond(new Vector2(x-6, y+6), 8, Dark);
                Diamond(new Vector2(x-6, y+6), 5.6f, Red);
            }
            else
            {
                Box(x-7, y, 6, 12, Dark);
                Box(x-5, y+2, 3, 8, selected ? White : Ice);
            }
            if (incoming)
            {
                Vector2 p = Badge(ref right, y);
                Box(p.x-1.5f, p.y-1, 3, 7, Red);
                Diamond(p-new Vector2(0,4.5f), 2.2f, White);
            }
            if (grounded)
            {
                Vector2 p = Badge(ref right, y);
                Stroke(p+new Vector2(-5,5), p-new Vector2(0,1), 2.6f, Gold);
                Stroke(p+new Vector2(5,5), p-new Vector2(0,1), 2.6f, Gold);
                Box(p.x-6,p.y-5,12,2.5f,Gold);
            }
            if (slowed)
            {
                Vector2 p = Badge(ref right, y);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 a = p + new Vector2(i*3-2,0);
                    Stroke(a, a+new Vector2(4,5), 2.6f, White);
                    Stroke(a, a+new Vector2(4,-5), 2.6f, White);
                }
            }
            if (drops > 0)
            {
                Vector2 p = Badge(ref right, y);
                for (int i = 0; i < drops; i++)
                    Diamond(p + new Vector2((i-(drops-1)*.5f)*5, 0), drops == 1 ? 4 : 2.5f, Ice);
            }
        }

        private Vector2 Badge(ref float right, float y)
        {
            Box(right,y-2,18,18,Dark);
            right += 19;
            return new Vector2(right-10, y+7);
        }

        internal void Direction(Vector2 p, Vector2 direction, int index, Color32 tone)
        {
            // Filled badge and high-contrast arrowhead. No screen-edge hit target over the terrain.
            Vector2 d = direction.normalized;
            Vector2 side = new Vector2(-d.y, d.x);
            for (int pass = 0; pass < 2; pass++)
            {
                Color32 c = pass == 0 ? Dark : tone;
                float w = pass == 0 ? 12 : 6;
                Stroke(p+d*26+side*13, p+d*37, w, c);
                Stroke(p+d*26-side*13, p+d*37, w, c);
            }
            BadgeLetter(p, index, tone);
        }

        internal void Arrival(Vector2 p, int index, Color32 tone)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                Color32 c = pass == 0 ? Dark : tone;
                float w = pass == 0 ? 8 : 4;
                for (int i = 0; i < 48; i += 12)
                    for (int j = i; j < i+6; j++)
                    {
                        Vector2 a = Circle[j], b = Circle[j+1];
                        a.y *= .7f;
                        b.y *= .7f;
                        Quad(p+a*(66-w*.5f),p+a*(66+w*.5f),p+b*(66+w*.5f),p+b*(66-w*.5f),c);
                    }
            }
            BadgeLetter(p+new Vector2(0,-54),index,tone);
        }

        private void BadgeLetter(Vector2 p, int index, Color32 tone)
        {
            Diamond(p, 26, Dark);
            Diamond(p, 23, tone);
            Diamond(p, 19, Dark);
            if (index < 0)
            {
                Box(p.x-5,p.y-8,2.5f,16,White);
                Box(p.x-3,p.y+1,10,7,tone);
                return;
            }
            for (int x = -1; x <= 1; x++)
                for (int y = -2; y <= 2; y++)
                    if (BattleWatch.Ink(index,x,y)) Box(p.x+4*x-2,p.y+3.5f*y-1.8f,4.1f,3.6f,White);
        }

        internal void RallyFlag(Vector2 p)
        {
            Diamond(p,8,Dark);
            Diamond(p,5,Mint);
            Box(p.x-3,p.y+4,6,36,Dark);
            Box(p.x-1.5f,p.y+4,3,34,White);
            Box(p.x,p.y+18,26,21,Dark);
            Box(p.x+2,p.y+21,21,15,Mint);
            Box(p.x+3,p.y+31,19,3,White);
        }

        internal void Aim(Vector2 p, AimState state)
        {
            if (state == AimState.Ready) { Marker(p, FieldOrder.Cast, 0, true); return; }
            for (int pass = 0; pass < 2; pass++)
            {
                Color32 tone = pass == 0 ? Dark : state == AimState.Cooling ? Gold : Red;
                float width = pass == 0 ? 7 : 3;
                Arc(p, 17+width*.5f, 1, width, 2, tone);
                if (state == AimState.Cooling)
                {
                    Stroke(p, p+new Vector2(0,10), width, tone);
                    Stroke(p, p+new Vector2(8,-4), width, tone);
                }
                else Stroke(p-new Vector2(12,12),p+new Vector2(12,12),width,tone);
            }
        }

        internal void Marker(Vector2 p, FieldOrder order, float age, bool reduced)
        {
            bool attack = order == FieldOrder.Attack || order == FieldOrder.AttackMove;
            Color32 color = attack ? Red : order == FieldOrder.Cast ? Ice :
                order == FieldOrder.Move ? Mint : Gold;
            float grow = reduced ? 0 : 7 * (1 - Mathf.Clamp01(age * 3));
            for (int pass = 0; pass < 2; pass++)
            {
                Color32 tone = pass == 0 ? Dark : color;
                tone.a = (byte)(tone.a * Mathf.Clamp01((1-age)*4));
                float width = pass == 0 ? 7 : 3.5f;
                if (order == FieldOrder.Rally)
                {
                    Stroke(p, p+new Vector2(0,36), width, tone);
                    Stroke(p+new Vector2(0,34), p+new Vector2(20,28), width, tone);
                    Stroke(p+new Vector2(20,28), p+new Vector2(0,21), width, tone);
                }
                else if (order == FieldOrder.Gather)
                {
                    for (int i=0; i<48; i+=12)
                        Stroke(p+Circle[i]*(15+grow), p+Circle[i+12]*(15+grow), width, tone);
                }
                else
                {
                    for (int i=0; i<48; i+=12)
                    {
                        Vector2 d = Circle[i], side = Circle[i+12];
                        Vector2 a = p + d * (9+grow);
                        Vector2 b = p + d * (18+grow);
                        if (order == FieldOrder.Cast || order == FieldOrder.Attack)
                            Stroke(a, b+d*5, width, tone);
                        else
                        {
                            Stroke(b+side*8, a, width, tone);
                            Stroke(b-side*8, a, width, tone);
                        }
                    }
                }
                if (attack || order == FieldOrder.Cast)
                    Arc(p, 16+grow+width*.5f, 1, width, 2, tone);
                Diamond(p, pass == 0 ? 5.5f : 3, tone);
            }
        }
    }
}
