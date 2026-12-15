using Rts.Sim;
using Rts.Sim.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    // The chart shares the minimap's pointer handler, so picking and issuing orders stay identical.
    internal sealed class MapPanel
    {
        private readonly Image _panel, _frame, _launcher, _seen, _known;
        private readonly Image[] _tabs = new Image[3];
        private readonly Text[] _names = new Text[3];
        private readonly Text _title, _stats, _legend, _focus, _core, _button;
        private readonly Text[] _key = new Text[2], _value = new Text[2];
        private readonly RawImage[] _icon = new RawImage[2];
        private readonly RawImage _sigil;
        private int _tile = -2, _tick = -1;
        private bool _showAll;
        private string _faction;
        private (long,long,int,int) _totals;
        private (int,int) _coverage;
        private string _state;
        internal bool Open { get; private set; }
        internal MapLayer Layer { get; private set; }

        internal MapPanel(Transform parent)
        {
            _launcher = HudBuild.Image(parent,"Strategic map",Vector2.zero,new Vector2(329,210),new Vector2(182,46),MenuArt.Ink);
            ButtonFor(_launcher, Toggle);
            HudSkin.Icon(_launcher.transform,HudSkin.Vision,7,6,34);
            _button = MenuArt.Label(_launcher.transform,"M    Map",46,0,131,46,19,MenuArt.Gold);
            _panel = HudBuild.Image(parent,"Strategic overview",Vector2.one*.5f,new Vector2(0,55),new Vector2(960,560),MenuArt.Ink);
            _panel.raycastTarget = true;
            Transform p = _panel.transform;
            _frame = HudSkin.Trim(p,12,48);
            MenuArt.Box(p,14,14,532,532,MenuArt.Line);
            MenuArt.Box(p,16,16,528,528,MenuArt.Ink);
            _sigil = MenuArt.Art(p,null,565,20,64,64,Color.white);
            MenuArt.Label(p,"STRATEGIC MAP",640,17,210,24,15,MenuArt.Gold);
            _title = MenuArt.Label(p,"",640,40,236,46,29,MenuArt.Light);
            MenuArt.Action(p,"Close map",871,28,68,43,"Close",Toggle,size:16);
            string[] names = { "Forces", "Economy", "Bases" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Image back = _tabs[i] = MenuArt.Box(p,566+i*126,99,120,44,MenuArt.Tile);
                ButtonFor(back,()=>Select((MapLayer)index));
                _names[i] = MenuArt.Label(back.transform,names[i],0,0,120,44,18,MenuArt.Light,TextAnchor.MiddleCenter);
            }
            _stats = MenuArt.Label(p,"",566,155,372,34,17,MenuArt.Soft);
            MenuArt.Box(p,566,192,372,7,MenuArt.Tile);
            _known = MenuArt.Box(p,566,192,372,7,new Color32(90,127,167,255));
            _seen = MenuArt.Box(p,566,192,372,7,MenuArt.Mint);
            for (int i = 0; i < 2; i++)
            {
                var row = MenuArt.Box(p,566,216+53*i,372,49,new Color32(20,39,62,255)).transform;
                _icon[i] = HudSkin.Icon(row,HudSkin.Vision,7,5,39);
                _key[i] = MenuArt.Label(row,"",52,0,180,49,18,MenuArt.Light);
                _value[i] = MenuArt.Label(row,"",219,0,140,49,21,MenuArt.Light,TextAnchor.MiddleRight);
            }
            HudSkin.Icon(p,HudSkin.Core,568,329,35);
            _core = MenuArt.Label(p,"",615,328,322,37,18,MenuArt.Gold);
            _legend = MenuArt.Label(p,"",566,371,372,66,17,MenuArt.Soft,TextAnchor.MiddleLeft,false);
            MenuArt.Box(p,566,447,372,1,MenuArt.Line);
            _focus = MenuArt.Label(p,"",566,456,372,35,18,MenuArt.Mint);
            MenuArt.Label(p,"Drag to pan    /    M to return",566,495,372,37,17,MenuArt.Soft);
            Reset();
            Visible(false,329);
        }

        private static void ButtonFor(Image image, UnityEngine.Events.UnityAction action)
        {
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            MenuArt.Style(button);
            button.onClick.AddListener(action);
        }

        internal void Visible(bool show, float left)
        {
            _launcher.rectTransform.anchoredPosition = new Vector2(left,210);
            _launcher.gameObject.SetActive(show);
            _panel.gameObject.SetActive(show && Open);
        }

        internal void Toggle()
        {
            Open = !Open;
            _button.text = Open ? "M    Return" : "M    Map";
            _tick = -1;
        }

        internal void Reset()
        {
            if (Open) Toggle();
            _panel.gameObject.SetActive(false);
            _coverage = (-1,-1);
            _state = null;
            Select(MapLayer.Forces);
        }

        internal void Select(MapLayer layer)
        {
            Layer = layer;
            _tick = -1;
            _totals = (-1,-1,-1,-1);
            for (int i = 0; i < 3; i++)
            {
                _tabs[i].color = i == (int)layer ? MenuArt.Gold : MenuArt.Tile;
                _names[i].color = i == (int)layer ? MenuArt.Ink : MenuArt.Light;
            }
            bool economy = layer == MapLayer.Economy, bases = layer == MapLayer.Bases;
            HudSkin.SetIcon(_icon[0],economy ? HudSkin.Common : bases ? HudSkin.Worker : HudSkin.Population);
            HudSkin.SetIcon(_icon[1],economy ? HudSkin.Rare : bases ? HudSkin.Armour : HudSkin.Alert);
            _key[0].text = economy ? "Common" : bases ? "Drop-offs" : "Units & structures";
            _key[1].text = economy ? "Rare" : bases ? "Active defences" : "Enemies in sight";
            _value[0].color = MenuArt.Mint;
            _value[1].color = economy || bases ? MenuArt.Gold : MenuArt.Coral;
            _legend.text = economy ? "Mint circles mark common deposits. Gold diamonds mark rare ones. Bars show remaining stock." :
                bases ? "Blue marks your base radius around completed drop-offs. Placement still checks terrain and limits." :
                "Circles show your team. Diamonds show rivals. Squares mark structures and crests mark headquarters.";
        }

        internal void Refresh(Simulation sim, StrategicMap map, string faction, int tile)
        {
            if (_faction != faction)
            {
                _faction = faction;
                HudSkin.Paint(_frame,faction);
                _sigil.texture = Resources.Load<Texture2D>("Solstice/Sigil_"+faction);
                _sigil.color = RosterArt.Accent(faction);
            }
            _title.text = sim.Map.DisplayName;
            bool economy = Layer == MapLayer.Economy, bases = Layer == MapLayer.Bases;
            long a = economy ? map.CommonStock : bases ? map.Homes : map.Friends;
            long b = economy ? map.RareStock : bases ? map.Defences : map.Contacts;
            var totals = (a,b,map.Common,map.Rare);
            if (!_totals.Equals(totals))
            {
                _totals = totals;
                if (economy)
                {
                    _key[0].text = "Common  ("+map.Common+")";
                    _key[1].text = "Rare  ("+map.Rare+")";
                }
                _value[0].text = economy ? a.ToString("N0") : a.ToString();
                _value[1].text = economy ? b.ToString("N0") : b.ToString();
            }
            int area = sim.Terrain.Width*sim.Terrain.Height;
            var coverage = (map.Seen,map.Explored);
            if (!_coverage.Equals(coverage))
            {
                _coverage = coverage;
                _stats.text = map.Seen*100/area+"% visible       /       "+map.Explored*100/area+"% explored";
                _seen.rectTransform.sizeDelta = new Vector2(372f*map.Seen/area,7);
                _known.rectTransform.sizeDelta = new Vector2(372f*map.Explored/area,7);
            }
            string state = sim.Map.Core == null ? "No Core on this map" : sim.Cycles.IsContested ? "Core contested" :
                !sim.Cycles.Holder.IsValid ? "Core neutral" : sim.Cycles.Holder == sim.Players.TeamOf(map.Viewer) ?
                "Your team holds the Core" : "Opponent holds the Core";
            if (_state != state)
            {
                _core.text = _state = state;
                _core.color = sim.Cycles.IsContested ? MenuArt.Coral : MenuArt.Gold;
            }
            if (_tile != tile || _tick != sim.Clock.Tick || _showAll != map.Revealed)
            {
                _tile = tile;
                _tick = sim.Clock.Tick;
                _showAll = map.Revealed;
                _focus.text = map.Inspect(sim,tile);
            }
        }
    }
}
