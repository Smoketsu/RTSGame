// rts/src/Game/Assets/Scripts/Hud/CommandRail.cs
// Map-side selection shortcuts. Only local units can be focused, and no orders are issued.
using Rts.Game.Bootstrap;
using Rts.Game.CameraRig;
using Rts.Game.UnitSelection;
using Rts.Sim;
using Rts.Sim.Core;
using EntityId = Rts.Sim.Core.EntityId;
using Rts.Sim.Economy;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Cycle idle workers in entity order or return to headquarters.</summary>
    internal sealed class CommandRail
    {
        private readonly Image _panel, _trim;
        private readonly Button _workers, _home;
        private readonly RawImage _workerArt, _homeArt, _sigil;
        private readonly Text _title, _idle, _hq;
        private string _faction;
        private EntityId _last;
        private LocalCommands _commands;
        private SelectionController _selection;
        private RtsCameraController _camera;
        private Simulation _match;
        private PlayerId _viewer = PlayerId.None;
        private int _lastScan = -1;

        internal CommandRail(Transform root)
        {
            _panel = HudBuild.Image(root, "Command shortcuts", Vector2.zero, new Vector2(329, 20), new Vector2(182, 170), MenuArt.Ink);
            Transform p = _panel.transform;
            _trim = HudSkin.Trim(p, 10, 30);
            _sigil = MenuArt.Art(p, null, 8, 6, 31, 31, Color.white);
            _title = MenuArt.Label(p, "", 45, 5, 133, 32, 18, MenuArt.Light);
            _workers = MakeButton(p, 44, "Idle workers", out _workerArt, out _idle);
            _home = MakeButton(p, 108, "Headquarters", out _homeArt, out _hq);
            _workers.onClick.AddListener(() => Focus(false));
            _home.onClick.AddListener(() => Focus(true));
            Visible(false);
        }

        private static Button MakeButton(Transform parent, float y, string label, out RawImage art, out Text note)
        {
            Image tile = MenuArt.Box(parent, 4, y, 174, 57, MenuArt.Tile);
            tile.raycastTarget = true;
            Button button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = tile;
            MenuArt.Style(button);
            art = MenuArt.Art(tile.transform, null, 4, 4, 49, 49, Color.white);
            MenuArt.Label(tile.transform, label, 60, 4, 110, 23, 16, MenuArt.Light);
            note = MenuArt.Label(tile.transform, "", 60, 26, 108, 26, 18, MenuArt.Soft);
            return button;
        }

        internal void Visible(bool show) => _panel.gameObject.SetActive(show);

        private static bool IsIdle(Unit u) => u.Definition.Economy.CanGather && !u.IsUnderConstruction &&
            u.GatherState == GatherState.Idle && u.BuildState == BuildOrderState.None && u.BuildQueue.Count == 0 &&
            !u.HasMoveTarget && !u.AttackTarget.IsValid && !u.IsAttackMoving;

        /// <summary>Scan once every half second. Revalidate every target again at click time.</summary>
        internal void Refresh(LocalCommands commands, float left)
        {
            _commands = commands;
            Simulation sim = commands.Host.Match;
            int tick = sim.Clock.Tick;
            bool changed = _match != sim || _viewer != commands.LocalPlayer;
            if (!changed && tick >= _lastScan && tick - _lastScan < sim.Clock.TicksPerSecond / 2) return;
            if (changed) _last = EntityId.None;
            _viewer = commands.LocalPlayer;
            _match = sim;
            _lastScan = tick;
            _panel.rectTransform.anchoredPosition = new Vector2(left, 20);
            string faction = HudSkin.Faction(sim, _viewer);
            if (_faction != faction)
            {
                _faction = faction;
                HudSkin.Paint(_trim, faction);
                _sigil.texture = Resources.Load<Texture2D>("Solstice/Sigil_" + faction);
                _title.color = _sigil.color = RosterArt.Accent(faction);
                _title.text = faction == "skai" ? "SKAI RIDERS" : faction.ToUpperInvariant();
                if (sim.Content.Factions.TryGetValue(faction, out var data))
                    foreach (string id in data.UnitIds)
                        if (sim.Content.Units.TryGetValue(id, out var def))
                        {
                            if (def.Hq != null) RosterArt.Bind(_homeArt, id);
                            if (def.Economy.CanGather) RosterArt.Bind(_workerArt, id);
                        }
            }
            int idle = 0;
            Unit hq = null;
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.Owner != _viewer) continue;
                if (IsIdle(unit)) idle++;
                if (unit.Definition.Hq != null) hq = unit;
            }
            _idle.text = idle == 0 ? "None" : idle + " idle";
            _idle.color = idle > 0 ? MenuArt.Gold : MenuArt.Soft;
            _hq.text = hq == null ? "Lost" : hq.HqState.ToString();
            _hq.color = hq == null ? MenuArt.Coral : MenuArt.Mint;
            _workers.interactable = idle > 0 && !commands.Host.IsPlayback;
            _home.interactable = hq != null && !commands.Host.IsPlayback;
        }

        private void Focus(bool home)
        {
            if (_commands == null || !_commands.IsReady || _commands.Host.IsPlayback ||
                _match != _commands.Host.Match || _viewer != _commands.LocalPlayer) return;
            Unit next = null, first = null;
            foreach (Unit unit in _match.Units.All)
            {
                if (unit.Owner != _viewer || (home ? unit.Definition.Hq == null : !IsIdle(unit))) continue;
                if (first == null || unit.Id.Value < first.Id.Value) first = unit;
                if (unit.Id.Value > _last.Value && (next == null || unit.Id.Value < next.Id.Value)) next = unit;
            }
            Unit target = home ? first : next ?? first;
            if (target == null) return;
            if (_selection == null) _selection = Object.FindAnyObjectByType<SelectionController>();
            if (_camera == null) _camera = Object.FindAnyObjectByType<RtsCameraController>();
            if (_selection == null || !_selection.SelectFromHud(target.Id)) return;
            if (!home) _last = target.Id;
            if (_commands.Host != null)
            {
                BuildPlacement placement = _panel.transform.parent.GetComponent<BuildPlacement>();
                AbilityTargeting targeting = _panel.transform.parent.GetComponent<AbilityTargeting>();
                if (placement != null && placement.IsActive) placement.Cancel();
                if (targeting != null && targeting.IsActive) targeting.Cancel();
            }
            if (_camera != null) _camera.CentreOn(target.Position.X.ToFloatForPresentation(), target.Position.Y.ToFloatForPresentation());
        }
    }
}
