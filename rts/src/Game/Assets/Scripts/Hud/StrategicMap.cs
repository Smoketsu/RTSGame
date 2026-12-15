using Rts.Game.Bootstrap;
using Rts.Game.Presentation;
using Rts.Game.UnitSelection;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Economy;
using Rts.Sim.Terrain;
using Rts.Sim.Units;
using UnityEngine;

namespace Rts.Game.Hud
{
    internal enum MapLayer { Forces, Economy, Bases }

    // One reusable raster per scale. Charts use the same bottom-left tile coordinates as the camera.
    internal sealed class StrategicMap
    {
        internal readonly Texture2D Texture;
        internal readonly int Width, Height, Cell;
        internal readonly Color32[] Pixels;
        internal int Seen, Explored, Common, Rare, Homes, Friends, Contacts, Defences;
        internal long CommonStock, RareStock;
        private readonly Color32[] _land;
        private readonly byte[] _vision;
        private readonly bool[] _reach;
        private readonly int _w, _h;
        private readonly bool _large;
        private int _tick = -1;
        private bool _all;
        private PlayerId _viewer;
        internal PlayerId Viewer => _viewer;
        internal bool Revealed => _all;
        private MapLayer _layer;
        private static readonly Color32 Ink = new Color32(4,13,26,255);
        private static readonly Color32 Pale = new Color32(244,253,252,255);
        private static readonly Color32 Azure = new Color32(96,204,255,255);
        private static readonly Color32 Hostile = new Color32(255,104,91,255);
        private static readonly Color32 Mint = MenuArt.Mint;
        private static readonly Color32 Gold = MenuArt.Gold;

        internal StrategicMap(int width, int height, bool expanded)
        {
            _w = width;
            _h = height;
            _large = expanded;
            Cell = Mathf.Clamp(Mathf.RoundToInt((expanded ? 560f : 280f)/Mathf.Max(width,height)),1,16);
            Width = width*Cell;
            Height = height*Cell;
            Texture = new Texture2D(Width,Height,TextureFormat.RGBA32,false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Minimap" };
            Pixels = new Color32[Width*Height];
            _land = new Color32[Pixels.Length];
            _vision = new byte[width*height];
            _reach = new bool[width*height];
        }

        internal void Invalidate() => _tick = -1;

        private static Color32 Mix(Color32 a, Color32 b, int amount)
        {
            int keep = 256-amount;
            return new Color32((byte)((a.r*keep+b.r*amount)>>8),(byte)((a.g*keep+b.g*amount)>>8),
                (byte)((a.b*keep+b.b*amount)>>8),255);
        }

        // Only the original map relief is public once explored. Never sample a live flood,
        // scorch, new wall or footprint just because the tile was seen at some earlier time.
        private Color32 Ground(Simulation sim, int i, int x, int y, int dim)
        {
            byte sight = _vision[i];
            int grain = (x*37 + y*13 + x*y*7)&7;
            if (sight == 0) return new Color32((byte)(8+grain/3),(byte)(18+grain/3),(byte)(34+grain/2),255);
            bool live = sight == 2;
            int elevation = live ? sim.Terrain[i].Height : sim.Map.HeightAt(i);
            bool ramp = live ? sim.Terrain[i].IsRamp : sim.Map.IsRampAt(i);
            int h = Mathf.Min(5,elevation);
            Color32 c = new Color32((byte)(43+16*h+grain),(byte)(87+17*h+grain),(byte)(97+10*h+grain),255);
            if (ramp) c = new Color32(202,178,128,255);
            if (live)
            {
                TerrainTile tile = sim.Terrain[i];
                if ((tile.Blockers & TileBlockers.Wall) != 0) c = new Color32(33,40,60,255);
                else if (tile.IsFlooded) c = sim.Terrain.DepthClass(i) > 1 ?
                    new Color32(27,69,144,255) : new Color32(33,150,191,255);
                else if (tile.Surface == SurfaceState.Scorched) c = new Color32(172,79,48,255);
                else if (tile.Surface == SurfaceState.Raised) c = new Color32(171,143,102,255);
            }
            else c = Mix(new Color32(7,20,42,255),c,dim);
            if (_layer == MapLayer.Economy) c = Mix(c,Ink,65);
            if (_layer == MapLayer.Bases) c = _reach[i] ? Mix(c,Azure,100) : Mix(c,Ink,64);
            return c;
        }

        private void BaseRange(Simulation sim)
        {
            System.Array.Clear(_reach,0,_reach.Length);
            Fix64 radius = sim.Tuning.Economy.BaseRadiusTiles;
            int extent = Mathf.CeilToInt(radius.ToFloatForPresentation());
            foreach (Unit u in sim.Units.All)
            {
                if (u.Owner != _viewer || !EconomyRules.IsDropOff(u)) continue;
                int centre = sim.Terrain.TileOf(u.Position);
                int x = centre%_w, y = centre/_w;
                int xMax = Mathf.Min(x+extent,_w-1), yMax = Mathf.Min(y+extent,_h-1);
                for (int j = Mathf.Max(0,y-extent); j <= yMax; j++)
                    for (int k = Mathf.Max(0,x-extent); k <= xMax; k++)
                    {
                        int i = j*_w+k;
                        if (_vision[i] != 0 && !_reach[i] &&
                            (sim.Terrain.CentreOf(i)-u.Position).LengthSquared() <= radius*radius) _reach[i] = true;
                    }
            }
        }

        private void Terrain(Simulation sim, TeamId team, float brightness)
        {
            Seen = Explored = 0;
            int dim = Mathf.RoundToInt(256*Mathf.Clamp01(brightness));
            for (int i = 0; i < _vision.Length; i++)
            {
                int x = i%_w, y = i/_w;
                bool visible = _all || sim.Vision.IsTileVisible(team,x,y);
                bool known = visible || sim.Vision.IsTileExplored(team,x,y);
                _vision[i] = (byte)(visible ? 2 : known ? 1 : 0);
                if (visible) Seen++;
                if (known) Explored++;
            }
            if (_layer == MapLayer.Bases) BaseRange(sim);
            for (int i = 0; i < _vision.Length; i++)
            {
                int x = i%_w, y = i/_w;
                Color32 c = Ground(sim,i,x,y,dim);
                bool west = x > 0 && _vision[i-1] != _vision[i];
                bool south = y > 0 && _vision[i-_w] != _vision[i];
                bool zone = _layer == MapLayer.Bases && _reach[i] &&
                    (x == 0 || y == 0 || x == _w-1 || y == _h-1 || !_reach[i-1] || !_reach[i+1] || !_reach[i-_w] || !_reach[i+_w]);
                if (zone) c = Mix(c,Azure,166);
                Color32 edge = Mix(c,new Color32(130,182,214,255),74);
                Color32 grid = Mix(c,Pale,21);
                int start = (y*Width+x)*Cell;
                for (int b = 0; b < Cell; b++)
                    for (int a = 0; a < Cell; a++)
                        _land[start+b*Width+a] = Cell > 1 && ((west && a == 0) || (south && b == 0)) ? edge :
                            _large && ((x%12 == 0 && a == 0) || (y%12 == 0 && b == 0)) ? grid : c;
            }
        }

        internal void Draw(Simulation sim, PlayerId viewer, MapLayer layer, float brightness, SelectionController selection)
        {
            TeamId team = sim.Players.TeamOf(viewer);
            if (_tick != sim.Clock.Tick || _all != FogView.ShowAll || _viewer != viewer || _layer != layer)
            {
                _all = FogView.ShowAll;
                _tick = sim.Clock.Tick;
                _viewer = viewer;
                _layer = layer;
                Terrain(sim,team,brightness);
            }
            System.Array.Copy(_land,Pixels,Pixels.Length);
            Common = Rare = Homes = Friends = Contacts = Defences = 0;
            CommonStock = RareStock = 0;
            Core(sim);
            if (layer != MapLayer.Economy) Fields(sim);
            foreach (Unit u in sim.Units.All)
            {
                if (!FogView.CanSee(sim,team,u)) continue;
                bool ally = u.Owner.IsValid && sim.Players.TeamOf(u.Owner) == team;
                if (ally) Friends++;
                else if (u.Owner.IsValid) Contacts++;
                if (u.Owner == viewer)
                {
                    if (EconomyRules.IsDropOff(u)) Homes++;
                    if (u.Definition.Economy.IsStaticDefence && !u.IsUnderConstruction) Defences++;
                }
                if (u.Definition.Hq != null) continue;
                int tile = sim.Terrain.TileOf(u.Position);
                int x = Mid(tile%_w), y = Mid(tile/_w);
                bool selected = u.Owner == viewer && selection != null && selection.ContainsSelection(u.Id);
                bool structure = u.Definition.Economy.FootprintTiles > 0;
                Color32 owner = Mix(SimulationHost.ColorOf(u.Owner),Pale,42);
                int r = layer == MapLayer.Forces ? (_large ? 4 : 2) : (_large ? 2 : 1);
                if (structure && layer == MapLayer.Bases) r = 5;
                if (u.Definition.Economy.IsWall) r = Mathf.Max(1,Cell/2);
                if (selected) Square(x,y,r+3,Pale);
                if (structure) Square(x,y,r+1,Ink);
                else if (ally) Disc(x,y,r+1,Ink);
                else Gem(x,y,r+2,Ink);
                if (structure)
                {
                    Square(x,y,r,owner);
                    if (r >= 3) Square(x,y,r-2,Ink);
                    if (u.Definition.Economy.IsStaticDefence) Dot(x,y,Pale);
                }
                else if (ally) Disc(x,y,r,owner);
                else Gem(x,y,r,owner);
            }
            if (layer == MapLayer.Economy) Fields(sim);
            foreach (Unit u in sim.Units.All)
            {
                if (u.Definition.Hq == null || !FogView.CanSee(sim,team,u)) continue;
                int tile = sim.Terrain.TileOf(u.Position);
                Crest(Mid(tile%_w),Mid(tile/_w),u.Definition.FactionId,SimulationHost.ColorOf(u.Owner));
            }
        }

        private void Fields(Simulation sim)
        {
            foreach (var field in sim.Resources.All)
            {
                if (_vision[field.Y*_w+field.X] != 2 || field.IsDepleted) continue;
                int x = Mid(field.X), y = Mid(field.Y);
                bool rare = field.Kind == ResourceKind.Rare;
                if (rare) { Rare++; RareStock += field.Remaining; }
                else { Common++; CommonStock += field.Remaining; }
                int r = _large ? (_layer == MapLayer.Economy ? 8 : 5) : 3;
                if (rare)
                {
                    Gem(x,y,r+2,Ink);
                    Gem(x,y,r,Gold);
                    Gem(x,y,Mathf.Max(1,r/2),Ink);
                    Dot(x,y,Pale);
                }
                else
                {
                    Disc(x,y,r+1,Ink);
                    Disc(x,y,r,Mint);
                    if (r >= 4) Disc(x,y,r/2,Ink);
                }
                if (_layer == MapLayer.Economy && _large)
                {
                    int left = x-r, low = y-r-5;
                    Rect(left-1,low-1,2*r+2,4,Ink);
                    Rect(left,low,Mathf.Max(1,Mathf.RoundToInt(2f*r*field.Remaining/field.Initial)),2,rare ? Gold : Mint);
                }
            }
        }

        private void Core(Simulation sim)
        {
            var core = sim.Map.Core;
            if (core == null) return;
            int x = Mathf.FloorToInt(core.Centre.X.ToFloatForPresentation()*Cell);
            int y = Mathf.FloorToInt(core.Centre.Y.ToFloatForPresentation()*Cell);
            int r = Mathf.Max(3,Mathf.RoundToInt(core.RadiusTiles.ToFloatForPresentation()*Cell));
            Color32 tone = sim.Cycles.IsContested ? Hostile :
                sim.Cycles.Holder.IsValid ? (Color32)CoreView.TeamColor(sim,sim.Cycles.Holder) : Pale;
            int n = r*8;
            for (int i = 0; i < n; i++)
            {
                if (sim.Cycles.IsContested && i%(n/8) < r/4) continue;
                float angle = i*(Mathf.PI*2/n);
                int a = x+Mathf.RoundToInt(r*Mathf.Cos(angle)), b = y+Mathf.RoundToInt(r*Mathf.Sin(angle));
                Square(a,b,_large ? 1 : 0,tone);
            }
            int k = _large ? 10 : 6;
            Gem(x,y,k+2,Ink);
            Gem(x,y,k,tone);
            Gem(x,y,k-3,Ink);
            Gem(x,y,k/3,Pale);
        }

        // Four distinct central silhouettes on an owner-coloured medallion.
        private void Crest(int x, int y, string faction, Color32 owner)
        {
            int r = _large ? 14 : 8;
            Disc(x,y,r+2,Ink);
            Disc(x,y,r,Mix(owner,Pale,42));
            Disc(x,y,r-(_large ? 3 : 2),Ink);
            string glyph = faction switch
            {
                "earth" => "0001000"+"0011100"+"0110110"+"1100011"+"1111111",
                "fire" => "0001000"+"0011100"+"0111010"+"0110110"+"0011100",
                "water" => "0001000"+"0011100"+"0111110"+"0101110"+"0011100",
                _ => "1100011"+"0111110"+"0001000"+"0010100"+"0001000"
            };
            int s = _large ? 2 : 1;
            for (int j = 0; j < 35; j++)
                if (glyph[j] == '1') Rect(x+(j%7-3)*s,y+(2-j/7)*s,s,s,Pale);
        }

        internal int Mid(int tile) => tile*Cell+Cell/2;
        internal void Dot(int x, int y, Color32 c)
        {
            if (x >= 0 && x < Width && y >= 0 && y < Height) Pixels[y*Width+x] = c;
        }
        internal void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = 0; j < h; j++)
                for (int k = 0; k < w; k++) Dot(x+k,y+j,c);
        }
        internal void Square(int x, int y, int r, Color32 c) => Rect(x-r,y-r,r*2+1,r*2+1,c);
        private void Disc(int x, int y, int r, Color32 c)
        {
            for (int j = -r; j <= r; j++)
                for (int k = -r; k <= r; k++)
                    if (k*k+j*j <= r*r) Dot(x+k,y+j,c);
        }
        private void Gem(int x, int y, int r, Color32 c)
        {
            for (int j = -r; j <= r; j++)
                for (int k = Mathf.Abs(j)-r; k <= r-Mathf.Abs(j); k++) Dot(x+k,y+j,c);
        }

        internal string Inspect(Simulation sim, int tile)
        {
            if (tile < 0 || tile >= _vision.Length) return "Hover over a tile to inspect it";
            int x = tile%_w, y = tile/_w;
            string prefix = x + ", " + y + "    /    ";
            if (_vision[tile] == 0) return prefix+"Unexplored";
            if (_vision[tile] == 1) return prefix+"Explored   ·   Out of sight";
            foreach (var f in sim.Resources.All)
                if (f.X == x && f.Y == y && !f.IsDepleted)
                    return prefix+f.Remaining+(f.Kind == ResourceKind.Rare ? " rare" : " common")+" remaining";
            if (_layer == MapLayer.Bases) return prefix+(_reach[tile] ? "In base range" : "Outside base range");
            var t = sim.Terrain[tile];
            string ground = t.IsFlooded ? "Water" : t.IsRamp ? "Ramp" : t.Surface == SurfaceState.Scorched ?
                "Scorched" : t.Surface == SurfaceState.Raised ? "Raised" : "Ground";
            return prefix+ground+"   ·   Height "+t.Height;
        }
    }
}
