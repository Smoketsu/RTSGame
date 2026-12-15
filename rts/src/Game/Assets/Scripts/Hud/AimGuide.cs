// Presentation only. Use the same fixed-point target as the command and never count unseen units.
using System.Collections.Generic;
using Rts.Game.Presentation;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Factions.Water;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    internal enum AimState { Ready, Cooling, Range, Direction, Unavailable }

    internal sealed class AimGuide
    {
        internal readonly List<int> Area = new List<int>();
        internal readonly List<int> Floods = new List<int>();
        private Simulation _match;
        private Unit _caster;
        private PlayerId _viewer;
        private int _origin, _direction, _refresh;
        private string _problem;
        private Image _panel, _line;
        private RawImage _art;
        private Text _name, _reason;
        private int _lastNumber = -1;
        private string _lastId;
        internal AimState State { get; private set; }

        internal void Hide()
        {
            if (_panel != null && _panel.gameObject.activeSelf) _panel.gameObject.SetActive(false);
            _match = null;
            _caster = null;
        }

        private void Build(Transform parent)
        {
            _panel = HudBuild.Image(parent, "Ability preview", new Vector2(1,0), new Vector2(-20,228),
                new Vector2(500,76), HudBuild.PanelColor);
            Transform root = _panel.transform;
            _line = MenuArt.Box(root,0,0,4,76,MenuArt.Mint);
            _art = MenuArt.Art(root,null,12,8,60,60,Color.white);
            _name = MenuArt.Label(root,"",86,5,300,32,23,MenuArt.Light);
            _reason = MenuArt.Label(root,"",86,36,402,33,19,MenuArt.Mint);
            MenuArt.Label(root,"Esc  Cancel",382,6,104,30,15,MenuArt.Soft,TextAnchor.MiddleRight);
        }

        internal void Show(Transform parent, Simulation sim, PlayerId viewer, Unit caster,
            AbilityKind kind, FixVec2 target, FloodingMechanic water)
        {
            bool wave = kind == AbilityKind.Wave;
            int cooldown = AbilityTargeting.CooldownTicks(sim, caster, kind);
            int number = 0;
            AimState state;
            if (!Simulation.IsWithinWorldBounds(target) || viewer != caster.Owner ||
                !AbilityTargeting.Has(caster.Definition, kind) || (wave ? water == null : caster.IsUnderConstruction))
            {
                Area.Clear();
                Floods.Clear();
                _match = null;
                state = AimState.Unavailable;
            }
            else if (wave)
            {
                RefreshWave(sim, viewer, caster, target, water);
                state = cooldown > 0 ? AimState.Cooling : _problem == "no_direction" ? AimState.Direction :
                    _problem != null ? AimState.Unavailable : AimState.Ready;
                number = Floods.Count;
            }
            else
            {
                Fix64 range = caster.Definition.GroundingAbility.RangeTiles;
                state = (target - caster.Position).LengthSquared() > range*range ? AimState.Range :
                    cooldown > 0 ? AimState.Cooling : AimState.Ready;
                if (state == AimState.Ready) number = VisibleFlyers(sim, caster, target);
            }
            if (state == AimState.Cooling)
                number = (cooldown * 10 + sim.Clock.TicksPerSecond - 1) / sim.Clock.TicksPerSecond;
            if (_panel == null) Build(parent);
            if (!_panel.gameObject.activeSelf) _panel.gameObject.SetActive(true);
            string id = wave ? "#wave" : caster.Definition.FactionId == "earth" ? "#gravity" : "#grounding";
            if (_lastId == id && State == state && _lastNumber == number) return;
            State = state;
            _lastNumber = number;
            _lastId = id;
            RosterArt.Bind(_art, id);
            _name.text = wave ? caster.Definition.Flood.WaveDisplayName : caster.Definition.GroundingAbility.DisplayName;
            _line.color = _reason.color = state == AimState.Ready ? MenuArt.Mint :
                state == AimState.Cooling ? MenuArt.Gold : MenuArt.Coral;
            switch (state)
            {
                case AimState.Cooling: _reason.text = "Ready in " + HudBuild.Seconds(number, 10); break;
                case AimState.Range: _reason.text = "Out of range  /  Aim closer"; break;
                case AimState.Direction: _reason.text = "Choose a direction away from the caster"; break;
                case AimState.Unavailable: _reason.text = "Cast unavailable"; break;
                default:
                    _reason.text = wave ? "Ready  /  " + number + (number == 1 ? " visible tile gains water" : " visible tiles gain water") :
                        number == 0 ? "Ready  /  No visible enemy flyers" :
                        number + (number == 1 ? " visible enemy flyer in reach" : " visible enemy flyers in reach");
                    break;
            }
        }

        private static int VisibleFlyers(Simulation sim, Unit caster, FixVec2 target)
        {
            int count = 0;
            TeamId team = sim.Players.TeamOf(caster.Owner);
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.Definition.Layer != MovementLayer.Air || unit.Health <= Fix64.Zero || !unit.Owner.IsValid ||
                    !sim.Players.AreEnemies(caster.Owner, unit.Owner)) continue;
                Fix64 reach = caster.Definition.GroundingAbility.RadiusTiles + unit.Definition.Radius;
                FixVec2 delta = unit.Position - target;
                if (delta.X.Abs() <= reach && delta.Y.Abs() <= reach && delta.LengthSquared() <= reach*reach &&
                    FogView.CanSee(sim, team, unit)) count++;
            }
            return count;
        }

        private void RefreshWave(Simulation sim, PlayerId viewer, Unit caster, FixVec2 target, FloodingMechanic water)
        {
            int origin = sim.Terrain.TileOf(caster.Position);
            // Only the cache key mirrors WaveDirection. PreviewWave owns the actual result.
            FixVec2 d = target - caster.Position;
            int x = d.Y.Abs() > d.X.Abs()*2 ? 0 : d.X.Sign();
            int y = d.X.Abs() > d.Y.Abs()*2 ? 0 : d.Y.Sign();
            int direction = sim.Terrain.TileOf(target) == origin ? 0 : x + 3*y;
            int tick = sim.Clock.Tick;
            if (_match == sim && _viewer == viewer && _caster == caster && _origin == origin &&
                _direction == direction && tick >= _refresh && tick - _refresh < Mathf.Max(1, sim.Clock.TicksPerSecond / 4))
                return;
            _match = sim;
            _viewer = viewer;
            _caster = caster;
            _origin = origin;
            _direction = direction;
            _refresh = tick;
            _problem = water.PreviewWave(sim, viewer, caster, target, Area, Floods);
        }
    }
}
