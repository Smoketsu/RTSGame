using Rts.Game.Bootstrap;
using Rts.Game.Presentation;
using Rts.Game.UnitSelection;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Core;
using Rts.Sim.Factions.Water;
using Rts.Sim.Events;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using EntityId = Rts.Sim.Core.EntityId;

namespace Rts.Game.Hud
{
    // One non-interactive mesh below the HUD. World positions are projected after interpolated model poses.
    public sealed class BattlefieldOverlay : Graphic
    {
        private readonly BattlefieldInk _ink = new BattlefieldInk();
        private LocalCommands _commands;
        private EventView _events;
        private SelectionController _selection;
        private BuildPlacement _placement;
        private AbilityTargeting _ability;
        private Camera _camera;
        private MessageLine _messages;
        private readonly FieldDirections _directions = new FieldDirections();
        private CoreWidget _core;
        private TimelineBar _timeline;
        private PlayerId _viewer = PlayerId.None;
        private Simulation _match;
        private int _tick;
        private float _scale;
        private float _started = -10;
        private int _orderFrame = -1;
        private Vector3 _point;
        private FieldOrder _order;

        internal readonly CombatSignals Signals = new CombatSignals();
        internal EntityId Hovered = EntityId.None;
        private readonly System.Collections.Generic.List<EntityId> _ordinary = new System.Collections.Generic.List<EntityId>();
        private SimulationHost _host;
        private bool _playback;

        private void OnEvent(SimEvent e)
        {
            if (_match != null && _commands != null && _commands.IsReady && _viewer == _commands.LocalPlayer &&
                _match == _host.Match && _match.Clock.Tick >= _tick) Signals.Record(_match, _viewer, e);
        }

        internal static BattlefieldOverlay Create(Transform parent)
        {
            RectTransform rt = HudBuild.Rect(parent, "Battlefield marks", Vector2.zero, Vector2.zero, Vector2.zero);
            rt.anchorMax = Vector2.one;
            var overlay = rt.gameObject.AddComponent<BattlefieldOverlay>();
            overlay.raycastTarget = false;
            rt.SetAsFirstSibling();
            return overlay;
        }

        protected override void OnDisable()
        {
            if (_commands != null) _commands.Submitted -= Submitted;
            if (_events != null) _events.ScreenBars = false;
            if (_host != null) _host.EventRaised -= OnEvent;
            _host = null;
            _match = null;
            Signals.Clear();
            _commands = null;
            _started = -10;
            base.OnDisable();
        }

        private void LateUpdate()
        {
            if (_commands == null)
            {
                _commands = FindAnyObjectByType<LocalCommands>();
                if (_commands != null)
                {
                    _commands.Submitted += Submitted;
                    _events = _commands.GetComponent<EventView>();
                }
            }
            if (_camera == null) _camera = Camera.main;
            if (_selection == null) _selection = FindAnyObjectByType<SelectionController>();
            if (_messages == null) _messages = transform.parent.GetComponent<MessageLine>();
            if (_core == null) _core = transform.parent.GetComponent<CoreWidget>();
            if (_timeline == null) _timeline = transform.parent.GetComponent<TimelineBar>();
            if (_placement == null) _placement = transform.parent.GetComponent<BuildPlacement>();
            if (_ability == null) _ability = transform.parent.GetComponent<AbilityTargeting>();
            if (_events != null) _events.ScreenBars = _camera != null;
            if (_commands != null && _commands.IsReady)
            {
                if (_host != _commands.Host)
                {
                    if (_host != null) _host.EventRaised -= OnEvent;
                    _host = _commands.Host;
                    _host.EventRaised += OnEvent;
                }
                Simulation sim = _host.Match;
                if (_match != sim || _viewer != _commands.LocalPlayer || sim.Clock.Tick < _tick || _playback != _host.IsPlayback)
                {
                    if (_match != null && _events != null) _events.RecentDamage.Clear();
                    _started = -10;
                    Signals.Clear();
                    _playback = _host.IsPlayback;
                    _match = sim;
                    _viewer = _commands.LocalPlayer;
                }
                Signals.Prune(sim, _viewer);
                _tick = sim.Clock.Tick;
            }
            // A minimap trim may have been inserted at index zero during bootstrap.
            if (transform.GetSiblingIndex() != 0) transform.SetAsFirstSibling();
            SetVerticesDirty();
        }

        private Vector2 ScreenPoint(Vector3 world)
        {
            Vector3 s = _camera.WorldToScreenPoint(world);
            return new Vector2(s.x * _scale, s.y * _scale);
        }

        private bool InView(Vector3 point)
        {
            Vector3 q = _camera.WorldToViewportPoint(point);
            return q.z > 0 && q.x >= 0 && q.x <= 1 && q.y >= 0 && q.y <= 1;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            _ink.Begin(vh);
            if (_commands == null || !_commands.IsReady || _camera == null || _match != _commands.Host.Match ||
                _viewer != _commands.LocalPlayer || Screen.width <= 0) return;
            _scale = rectTransform.rect.width / Screen.width;
            if (_scale <= 0) return;
            _ink.Layout(rectTransform.rect, _timeline == null ? null : _timeline.VisibleBounds,
                _core == null ? null : _core.VisibleBounds);
            TeamId team = _match.Players.TeamOf(_viewer);
            bool playback = _commands.Host.IsPlayback;
            bool selection = !playback && _selection != null && _selection.HasSelection;
            if (selection)
            {
                var ids = _selection.Selected;
                bool compact = ids.Count > 48;
                // Give the inspected portrait, endangered units and active effects first choice of label lanes.
                if (Hovered != EntityId.None && _selection.ContainsSelection(Hovered))
                    Mark(Hovered, team, true, compact);
                _ordinary.Clear();
                for (int i = 0; i < ids.Count && !_ink.Full; i++)
                {
                    EntityId id = ids[i];
                    if (id == Hovered || !_match.Units.TryGet(id, out Unit unit)) continue;
                    if (Signals.Read(id).Active(_tick) || unit.Statuses.IsGrounded || unit.Statuses.IsSlowed ||
                        unit.Statuses.DrenchHits > 0 || unit.Health * 4 <= unit.Definition.MaxHealth)
                        Mark(id, team, true, compact);
                    else _ordinary.Add(id);
                }
                for (int i = 0; i < _ordinary.Count && !_ink.Full; i++)
                    Mark(_ordinary[i], team, true, compact);
            }
            foreach (EntityId id in Signals.Targets)
            {
                if (_ink.Full) break;
                if (!selection || !_selection.ContainsSelection(id)) Mark(id, team, false, false);
            }
            if (_events != null)
            {
                foreach (var hit in _events.RecentDamage)
                {
                    if (_ink.Full) break;
                    if (hit.Value > Time.unscaledTime && !Signals.Read(hit.Key).Active(_tick) && (!selection || !_selection.ContainsSelection(hit.Key)))
                        Mark(hit.Key, team, false, false);
                }
            }
            if (playback) return;
            DrawWork();
            _directions.Draw(_ink, _commands, _selection, _messages, _camera, rectTransform.rect);
            float age = (Time.unscaledTime - _started) / .82f;
            if (age >= 0 && age < 1 && InView(_point))
                _ink.Marker(ScreenPoint(_point), _order, age, HudFeedback.Reduced);
            if (_ability != null && _ability.IsActive && _ability.PreviewFrame == Time.frameCount &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()) && InView(_ability.AimPoint))
                _ink.Aim(ScreenPoint(_ability.AimPoint), _ability.State);
        }

        private Vector3 SitePoint(int tile)
        {
            var centre = _match.Terrain.CentreOf(tile);
            return new Vector3(centre.X.ToFloatForPresentation(),
                _match.Terrain[tile].Height*_host.LayerHeightWorldUnits + .07f, centre.Y.ToFloatForPresentation());
        }

        private void DrawWork()
        {
            if (_placement == null || _placement.Work == null || _ink.Full) return;
            BuildGuide guide = _placement.Guide;
            if (guide.Frame == Time.frameCount)
            {
                foreach (var mark in guide.Marks)
                {
                    if (_ink.Full) return;
                    if (mark.Tile < 0) continue;
                    Vector3 foot = SitePoint(mark.Tile);
                    if (!InView(foot)) continue;
                    Vector2 centre = ScreenPoint(foot);
                    if (guide.LinkTile >= 0)
                    {
                        Vector3 target = SitePoint(guide.LinkTile);
                        if (InView(target)) _ink.Link(centre,ScreenPoint(target));
                    }
                    _ink.Footprint(centre, ScreenPoint(foot+new Vector3(.48f,0,0))-centre,
                        ScreenPoint(foot+new Vector3(0,0,.48f))-centre,mark.State);
                }
            }
            foreach (WorkItem job in _placement.Work.Jobs)
            {
                if (_ink.Full) return;
                Unit actor = job.Actor;
                if (actor.Owner != _viewer) continue;
                Vector3 at;
                if (job.Site)
                {
                    if (!_match.Terrain.Contains(actor.BuildTileX,actor.BuildTileY)) continue;
                    at = SitePoint(_match.Terrain.IndexOf(actor.BuildTileX,actor.BuildTileY));
                }
                else if (!_host.TryGetLabelPose(actor.Id,out _,out at)) continue;
                if (InView(at)) _ink.WorkBar(ScreenPoint(at)+new Vector2(0,job.Site ? 22 : 6),job);
            }
        }

        private void Mark(EntityId id, TeamId team, bool selected, bool compact)
        {
            if (!_match.Units.TryGet(id, out Unit unit) || (selected && unit.Owner != _viewer) ||
                !FogView.CanSee(_match, team, unit) ||
                !_commands.Host.TryGetLabelPose(id, out Vector3 foot, out Vector3 top) || !InView(foot)) return;
            float radius = Mathf.Max(unit.Definition.Economy.FootprintTiles * .5f, unit.Definition.Radius.ToFloatForPresentation());
            Vector2 centre = ScreenPoint(foot);
            float r = Mathf.Max(10, (ScreenPoint(foot + _camera.transform.right * radius) - centre).magnitude);
            if (selected)
            {
                float ratio = Mathf.Clamp(Mathf.Abs(_camera.transform.forward.y), .42f, .95f);
                _ink.Ring(centre, r*1.09f + 2, ratio, RosterArt.Accent(unit.Definition.FactionId), compact);
                if (id == Hovered) _ink.Focus(centre, r*1.09f+6);
            }
            float max = unit.Definition.MaxHealth.ToFloatForPresentation();
            float hp = max > 0 ? unit.Health.ToFloatForPresentation() / max : 0;
            float capacity = unit.Definition.ShieldDome?.Pool.ToFloatForPresentation() ?? 0;
            float shield = capacity > 0 ? unit.ShieldPool.ToFloatForPresentation() / capacity : -1;
            bool ally = unit.Owner.IsValid && _match.Players.TeamOf(unit.Owner) == team;
            _ink.Health(ScreenPoint(top) + new Vector2(0, 6), r*2, hp, shield, ally, selected, Signals.Read(id), _tick, unit.Statuses);
        }

        // Store the clicked position once. Never follow an enemy into fog after the click.
        private void Submitted(Command command)
        {
            if (_match == null || !_commands.IsReady || _match != _commands.Host.Match ||
                _viewer != _commands.LocalPlayer || command.Issuer != _viewer || _commands.Host.IsPlayback) return;
            FieldOrder kind;
            FixVec2 point;
            switch (command)
            {
                case MoveUnitCommand move: kind = FieldOrder.Move; point = move.Target; break;
                case AttackMoveCommand advance: kind = FieldOrder.AttackMove; point = advance.Goal; break;
                case AttackUnitCommand attack:
                    if (!_match.Units.TryGet(attack.Target, out Unit target) ||
                        !FogView.CanSee(_match, _match.Players.TeamOf(_viewer), target)) return;
                    kind = FieldOrder.Attack; point = target.Position; break;
                case SetRallyPointCommand rally when !rally.Clear: kind = FieldOrder.Rally; point = rally.Point; break;
                case GatherCommand gather:
                    if (gather.FieldIndex < 0 || gather.FieldIndex >= _match.Resources.All.Count) return;
                    var field = _match.Resources.All[gather.FieldIndex];
                    kind = FieldOrder.Gather;
                    point = FixVec2.FromInts(field.X, field.Y) + new FixVec2(Fix64.Half, Fix64.Half);
                    break;
                case CastGroundingCommand ground: kind = FieldOrder.Cast; point = ground.Target; break;
                case CastWaveCommand wave: kind = FieldOrder.Cast; point = wave.Target; break;
                default: return;
            }
            // A mixed group may submit both move and gather commands for a single gesture.
            if (_orderFrame == Time.frameCount && (int)kind <= (int)_order) return;
            int tile = _match.Terrain.TileOf(point);
            if (tile < 0 || tile >= _match.Terrain.Width * _match.Terrain.Height) return;
            _orderFrame = Time.frameCount;
            _order = kind;
            _started = Time.unscaledTime;
            _point = new Vector3(point.X.ToFloatForPresentation(), _match.Terrain[tile].Height *
                _commands.Host.LayerHeightWorldUnits, point.Y.ToFloatForPresentation());
        }
    }
}
