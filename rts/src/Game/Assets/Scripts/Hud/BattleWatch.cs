// Three short-lived locations shared by the HUD, world overlay and minimap.
// Record the local victim's position at the event. Never resolve an attacker or follow a moving target.
using Rts.Game.Bootstrap;
using Rts.Game.CameraRig;
using Rts.Game.Controls;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.UI;
using EntityId = Rts.Sim.Core.EntityId;

namespace Rts.Game.Hud
{
    internal sealed class BattleWatch
    {
        internal const int Limit = 3;
        private const int Lifetime = 9;
        private const float Radius = 7f;
        internal struct Site
        {
            internal EntityId Victim;
            internal Vector2 Point;
            internal int Tick, Until, Rank;
            internal UnitDefinition Definition;
            internal bool Lost;
            internal Color Tint => Rank >= 2 ? MenuArt.Coral : MenuArt.Gold;
        }
        private sealed class Card
        {
            internal Image Back, Letter, Timer;
            internal Text Name, Reason;
            internal RawImage Portrait;
            internal UnitDefinition Definition;
            internal int Rank = -1;
            internal bool Lost;
        }
        private readonly Site[] _sites = new Site[Limit];
        private readonly Card[] _cards = new Card[Limit];
        private readonly Transform _root;
        private readonly Image _header, _back;
        private readonly Text _next;
        private LocalCommands _commands;
        private Simulation _match;
        private PlayerId _viewer = PlayerId.None;
        private RtsCameraController _camera;
        private GameMenu _menu;
        private bool _playback;
        private int _tick, _returnUntil, _last = -1;
        private Vector2 _origin;
        private Site _arrival;
        private int _arrivalUntil;

        internal bool Arrival(out int index, out Site site)
        {
            index = _last;
            site = _arrival;
            return index >= 0 && _match != null && _match.Clock.Tick < _arrivalUntil &&
                _sites[index].Until > _match.Clock.Tick;
        }

        internal BattleWatch(Transform root)
        {
            _root = root;
            _header = Surface("Battle alerts", 394, 34);
            MenuArt.Label(_header.transform, "UNDER ATTACK", 12, 0, 194, 34, 17, MenuArt.Coral);
            _next = MenuArt.Label(_header.transform, "", 206, 0, 174, 34, 16, MenuArt.Light, TextAnchor.MiddleRight);
            Click(_header, () => Jump(Next()));
            _back = Surface("Previous view", 235, 38);
            MenuArt.Label(_back.transform, "Return view    Shift + J", 6, 0, 223, 38, 16, MenuArt.Mint, TextAnchor.MiddleCenter);
            Click(_back, Return);
            for (int i = 0; i < Limit; i++) _cards[i] = MakeCard(i);
        }

        private Image Surface(string name, float width, float height)
        {
            Image box = HudBuild.Image(_root, name, Vector2.one, new Vector2(-18,-124),
                new Vector2(width,height), HudBuild.PanelColor);
            box.gameObject.SetActive(false);
            return box;
        }

        private static void Click(Image image, UnityEngine.Events.UnityAction action)
        {
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            MenuArt.Style(button);
            button.onClick.AddListener(action);
        }

        private Card MakeCard(int index)
        {
            Image box = Surface("Battle " + Letter(index), 394, 65);
            Click(box, () => Jump(index));
            Transform p = box.transform;
            Image badge = MenuArt.Box(p, 10, 14, 33, 33, MenuArt.Coral);
            MenuArt.Label(badge.transform, Letter(index), 0, 0, 33, 33, 23, MenuArt.Ink, TextAnchor.MiddleCenter);
            MenuArt.Label(p, "View", 323, 11, 58, 40, 17, MenuArt.Soft, TextAnchor.MiddleRight);
            return new Card {
                Back = box, Letter = badge,
                Portrait = MenuArt.Art(p, null, 54, 5, 52, 52, Color.white),
                Name = MenuArt.Label(p, "", 117, 3, 204, 31, 20, MenuArt.Light),
                Reason = MenuArt.Label(p, "", 117, 31, 204, 26, 16, MenuArt.Soft),
                Timer = MenuArt.Box(p, 0, 62, 394, 3, MenuArt.Coral)
            };
        }

        private static string Letter(int i) => i == 0 ? "A" : i == 1 ? "B" : "C";

        // Matching three-by-five letters on the minimap and directional markers.
        internal static bool Ink(int index, int x, int y)
        {
            if (x < -1 || x > 1 || y < -2 || y > 2) return false;
            int mask = index == 0 ? 0b010_101_111_101_101 : index == 1 ? 0b110_101_110_101_110 : 0b111_100_100_100_111;
            return (mask & (1 << ((y+2)*3 + 1-x))) != 0;
        }

        internal void Sync(LocalCommands commands)
        {
            _commands = commands;
            Simulation sim = commands.Host.Match;
            if (_match != sim || _viewer != commands.LocalPlayer || sim.Clock.Tick < _tick ||
                _playback != commands.Host.IsPlayback)
            {
                System.Array.Clear(_sites, 0, Limit);
                _last = -1;
                _returnUntil = 0;
                _match = sim;
                _viewer = commands.LocalPlayer;
                _playback = commands.Host.IsPlayback;
            }
            _tick = sim.Clock.Tick;
            if (_last >= 0 && _sites[_last].Until <= _tick) _last = -1;
        }

        internal bool Current(LocalCommands commands) => commands != null && commands.IsReady &&
            commands.Host.Match == _match && commands.LocalPlayer == _viewer && _tick <= _match.Clock.Tick &&
            !commands.Host.IsPlayback && !_playback;

        internal bool Read(int i, out Site site)
        {
            site = _sites[i];
            return _match != null && !_playback && site.Until > _match.Clock.Tick;
        }

        internal void Hit(Unit target)
        {
            if (_playback || target.Owner != _viewer) return;
            Vector2 point = new Vector2(target.Position.X.ToFloatForPresentation(), target.Position.Y.ToFloatForPresentation());
            int rank = target.Definition.Hq != null ? 3 : target.Health*4 <= target.Definition.MaxHealth ? 2 : 1;
            Record(target.Id, target.Definition, point, rank, false);
        }

        internal void Lost(EntityId victim, PlayerId owner)
        {
            if (_playback || owner != _viewer) return;
            for (int i = 0; i < Limit; i++)
            {
                if (!Read(i, out Site site) || site.Victim != victim) continue;
                _sites[i].Lost = true;
                _sites[i].Until = _tick + Lifetime * _match.Clock.TicksPerSecond;
                _sites[i].Tick = _tick;
                return;
            }
            // A lethal first hit can remove the sim unit before the event is dispatched.
            if (_commands.Host.TryGetLabelPose(victim, out Vector3 foot, out _))
                Record(victim, null, new Vector2(foot.x, foot.z), 1, true);
        }

        private void Record(EntityId id, UnitDefinition definition, Vector2 point, int rank, bool lost)
        {
            int free = -1, nearby = -1, weakest = -1;
            float best = Radius*Radius;
            int rate = _match.Clock.TicksPerSecond;
            for (int i = 0; i < Limit; i++)
            {
                if (!Read(i, out Site site)) { if (free < 0) free = i; continue; }
                Vector2 d = site.Point - point;
                float distance = d.x*d.x + d.y*d.y;
                if (site.Victim == id) { nearby = i; break; }
                if (distance <= best) { nearby = i; best = distance; }
                if (weakest < 0 || site.Rank < _sites[weakest].Rank ||
                    (site.Rank == _sites[weakest].Rank && site.Until < _sites[weakest].Until)) weakest = i;
            }
            int slot = nearby >= 0 ? nearby : free >= 0 ? free : weakest;
            Site old = _sites[slot];
            if (nearby >= 0 && old.Victim != id && rank <= old.Rank && _tick - old.Tick < 2*rate)
            {
                _sites[slot].Until = _tick + Lifetime*rate;
                return;
            }
            // Don't churn three active cards when a fourth formation trades hits.
            if (nearby < 0 && free < 0 && rank <= old.Rank && old.Until > _tick + 5*rate) return;
            if (nearby < 0 && _last == slot) _last = -1;
            _sites[slot] = new Site { Victim = id, Point = point, Definition = definition, Lost = lost,
                Tick = _tick, Until = _tick + Lifetime*rate, Rank = rank };
        }

        // Start at the highest priority location, then visit each remaining letter once per cycle.
        internal int Next()
        {
            int pick = -1;
            for (int step = 1; step <= Limit; step++)
            {
                int i = (_last + step) % Limit;
                if (!Read(i, out Site site)) continue;
                if (_last >= 0) return i;
                if (pick < 0 || site.Rank > _sites[pick].Rank ||
                    (site.Rank == _sites[pick].Rank && site.Tick > _sites[pick].Tick)) pick = i;
            }
            return pick;
        }

        private bool CanMove()
        {
            if (!Current(_commands) || PointerCapture.IsCaptured) return false;
            if (_menu == null) _menu = _root.GetComponent<GameMenu>();
            if (_menu != null && _menu.BlocksCameraJump) return false;
            if (_camera == null) _camera = Object.FindAnyObjectByType<RtsCameraController>();
            return _camera != null;
        }

        internal void Jump(int i)
        {
            if (i < 0 || i >= Limit || !CanMove() || !Read(i, out Site site)) return;
            if (_returnUntil <= _match.Clock.Tick) _origin = _camera.FocusTiles;
            _returnUntil = _match.Clock.Tick + 15*_match.Clock.TicksPerSecond;
            _last = i;
            _arrival = site;
            _arrivalUntil = _match.Clock.Tick + _match.Clock.TicksPerSecond * 5 / 4;
            _camera.CentreOn(site.Point.x, site.Point.y);
        }

        internal void Return()
        {
            if (!CanMove() || _returnUntil <= _match.Clock.Tick) return;
            _camera.CentreOn(_origin.x, _origin.y);
            _returnUntil = 0;
            _last = -1;
        }

        internal int Refresh()
        {
            bool live = Current(_commands);
            if (live && GameInput.GetKeyDown(KeyCode.J) && !GameInput.GetMouseButton(0) &&
                !GameInput.GetMouseButton(1) && !GameInput.GetMouseButton(2))
            {
                if (GameInput.GetKey(KeyCode.LeftShift) || GameInput.GetKey(KeyCode.RightShift)) Return();
                else Jump(Next());
            }
            int next = live ? Next() : -1;
            _header.gameObject.SetActive(next >= 0);
            if (next >= 0) _next.text = next == 0 ? "J   /   View A" : next == 1 ? "J   /   View B" : "J   /   View C";
            int offset = next < 0 ? 0 : 38;
            for (int i = 0; i < Limit; i++)
            {
                Card card = _cards[i];
                bool active = Read(i, out Site site) && live;
                card.Back.gameObject.SetActive(active);
                if (!active) continue;
                card.Back.rectTransform.anchoredPosition = new Vector2(-18, -124-offset);
                offset += 69;
                if (card.Definition != site.Definition || card.Rank != site.Rank || card.Lost != site.Lost)
                {
                    card.Rank = site.Rank;
                    card.Definition = site.Definition;
                    card.Lost = site.Lost;
                    if (site.Definition == null) HudSkin.SetIcon(card.Portrait, HudSkin.Alert);
                    else RosterArt.Bind(card.Portrait, site.Definition.Id);
                    card.Name.text = site.Definition?.DisplayName ?? "Friendly unit";
                    card.Reason.text = site.Lost ? "Unit lost" : site.Rank == 3 ? "Headquarters hit" :
                        site.Rank == 2 ? "Hit at low health" : "Damage reported";
                    card.Timer.color = card.Letter.color = card.Reason.color = site.Tint;
                }
                float remaining = (site.Until-_tick)/(float)(Lifetime*_match.Clock.TicksPerSecond);
                card.Timer.rectTransform.sizeDelta = new Vector2(394 * (HudFeedback.Reduced ? 1 : remaining), 3);
            }
            bool back = live && _returnUntil > _tick;
            _back.gameObject.SetActive(back);
            if (back) _back.rectTransform.anchoredPosition = new Vector2(-18, -124-offset);
            return offset + (back ? 43 : 0);
        }
    }
}
