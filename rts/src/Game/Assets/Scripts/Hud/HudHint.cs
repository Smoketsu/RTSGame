// rts/src/Game/Assets/Scripts/Hud/HudHint.cs
// Hover and navigation hints share a nonblocking readout. Disabled buttons still explain their prerequisites.
using Rts.Sim;
using Rts.Sim.Units;
using Rts.Sim.Economy;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Attach to the existing hit target so the tooltip never intercepts a command.</summary>
    public sealed class HudHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private HintPanel _panel;
        internal bool Active => _panel != null && _panel.Source == this;

        internal static HudHint Attach(Graphic target, HintPanel panel)
        {
            target.raycastTarget = true;
            HudHint hint = target.gameObject.AddComponent<HudHint>();
            hint._panel = panel;
            return hint;
        }

        public void OnPointerEnter(PointerEventData data) => _panel.Focus(this);
        public void OnPointerExit(PointerEventData data) => Release();
        public void OnSelect(BaseEventData data)
        {
            if (!(data is PointerEventData)) _panel.Focus(this);
        }
        public void OnDeselect(BaseEventData data) => Release();
        private void OnDisable() => Release();
        private void Release()
        {
            if (Active) _panel.Focus(null);
        }
    }

    /// <summary>One reusable readout per region. Build the copy only for the focused target.</summary>
    internal sealed class HintPanel
    {
        private readonly Image _root, _edge, _trim;
        private readonly Text _kind, _title, _body, _footer;
        private readonly RawImage _art;
        private float _opened, _bottom;
        internal HudHint Source { get; private set; }

        internal HintPanel(Transform parent, bool right)
        {
            _root = HudBuild.Image(parent, "Field guide", new Vector2(right ? 1 : .5f, 0),
                right ? new Vector2(-12, 272) : new Vector2(-170, 257), new Vector2(440, 250), MenuArt.Ink);
            _bottom = _root.rectTransform.anchoredPosition.y;
            Transform p = _root.transform;
            _trim = HudSkin.Trim(p, 9, 30);
            _edge = MenuArt.Box(p, 108, 7, 81, 3, MenuArt.Gold);
            _art = MenuArt.Art(p, null, 16, 16, 76, 76, Color.white);
            _kind = MenuArt.Label(p, "", 108, 17, 317, 24, 16, MenuArt.Gold);
            _title = MenuArt.Label(p, "", 108, 39, 317, 48, 27, MenuArt.Light);
            _body = MenuArt.Label(p, "", 17, 103, 406, 100, 18, MenuArt.Light, TextAnchor.UpperLeft, false);
            _body.resizeTextMinSize = 12;
            MenuArt.Box(p, 16, 205, 408, 1, MenuArt.Line);
            _footer = MenuArt.Label(p, "", 16, 208, 408, 39, 17, MenuArt.Mint);
            _root.gameObject.SetActive(false);
        }

        /// <summary>Stay just above the current command rows and queue, even on an expanded canvas.</summary>
        internal void PlaceAbove(float bottom)
        {
            _bottom = bottom;
            _root.rectTransform.anchoredPosition = new Vector2(-22, bottom);
        }

        internal void AboveGroups(bool visible) => _bottom = visible ? 322 : 257;

        internal void Focus(HudHint source)
        {
            if (source != Source) _opened = Time.unscaledTime;
            Source = source;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        internal void Show(string faction, string id, string kind, string title, string body, string footer, bool warning = false)
        {
            if (id == "#advance" || id == "#stop") HudSkin.SetIcon(_art, id == "#advance" ? HudSkin.Damage : HudSkin.Armour);
            else RosterArt.Bind(_art, id);
            HudSkin.Paint(_trim, faction);
            _root.color = RosterArt.Panel(faction);
            _kind.color = _edge.color = RosterArt.Accent(faction);
            _kind.text = kind;
            _title.text = title;
            _body.text = body;
            _footer.text = footer;
            _footer.color = warning ? MenuArt.Coral : MenuArt.Mint;
            _root.rectTransform.anchoredPosition = new Vector2(_root.rectTransform.anchoredPosition.x,
                _bottom - 9f * HudFeedback.Fade(_opened, .14f));
            _root.gameObject.SetActive(true);
        }

        /// <summary>Base values. Target restrictions and armour factors are from the current match.</summary>
        private static string Profile(Simulation sim, UnitDefinition d, Unit current = null)
        {
            var w = d.Weapon;
            string summary = $"{HudBuild.Whole(d.MaxHealth)} HP    {current?.ArmourType ?? d.ArmourType}    {current?.EffectiveLayer ?? d.Layer}    Sight {d.SightRangeTiles.ToFloatForPresentation():0.#}";
            if (w != null)
            {
                string targets = (w.CanTargetGround ? "ground  " : "") + (w.CanTargetWater ? "water  " : "") +
                    (w.CanTargetAir ? "air" : w.CanTargetAirOnWater ? "air while standing in water" : "");
                string factors = "";
                foreach (string armour in sim.Tuning.Combat.ArmourTypes)
                {
                    float factor = sim.Tuning.Combat.GetMultiplier(w.DamageType, armour).ToFloatForPresentation();
                    if (armour == "structure") factor *= w.StructureDamageMultiplier.ToFloatForPresentation();
                    factors += $"{armour} {factor:0.##}x   ";
                }
                return summary + $"\n{w.Damage.ToFloatForPresentation():0.#} {w.DamageType} every {w.CooldownSeconds.ToFloatForPresentation():0.##} s    Range {w.RangeTiles.ToFloatForPresentation():0.#}" +
                    "\nTargets   " + targets.TrimEnd() + "\n" + factors.TrimEnd();
            }
            if (d.Economy.CanGather) summary += "\nCollects resources and builds structures.";
            if (d.Economy.IsDropOff) summary += "\nAccepts resource deliveries.";
            if (d.Economy.ProvidesSupply > 0) summary += "\nProvides " + d.Economy.ProvidesSupply + " supply.";
            if (d.Hq != null) summary += "\nTrains " + HudBuild.NameOf(sim, d.Hq.WorkerUnitId) + " while rooted.";
            for (int i = 0; i < d.Economy.Trains.Count; i++)
                summary += (i == 0 ? "\nTrains " : ", ") + HudBuild.NameOf(sim, d.Economy.Trains[i]);
            for (int i = 0; i < d.Economy.Researches.Count; i++)
                summary += (i == 0 ? "\nResearches " : ", ") + HudBuild.NameOf(sim, d.Economy.Researches[i]);
            if (d.Economy.IsGate) summary += "\nPassage for friendly units.";
            else if (d.Economy.IsWall) summary += "\nBlocks ground movement.";
            return summary;
        }

        internal void Selected(Simulation sim, Unit unit)
        {
            UnitDefinition d = unit.Definition;
            string note = d.GroundingAbility?.DisplayName ?? (d.Flood.CanCastWave ? d.Flood.WaveDisplayName : null);
            string footer = note != null ? "Ability    " + note :
                d.SpeedTilesPerSecond.ToFloatForPresentation() > 0 ? $"Base speed    {d.SpeedTilesPerSecond.ToFloatForPresentation():0.##} tiles/s" :
                $"Footprint    {d.Economy.FootprintTiles} x {d.Economy.FootprintTiles} tiles";
            Show(d.FactionId, d.Id, $"BASE STATS   /   {HudBuild.Whole(unit.Health)} HP LEFT", d.DisplayName, Profile(sim, d, unit), footer);
        }

        internal void Order(Simulation sim, string faction, string id, string kind, string info, bool enabled, bool affordable)
        {
            string body = "";
            string price = "";
            int rate = sim.Clock.TicksPerSecond;
            if (sim.Content.Units.TryGetValue(id, out var d))
            {
                body = Profile(sim, d);
                price = $"{d.CostCommon} common   {d.CostRare} rare   {EconomyRules.SupplyOf(sim, d)} supply   {HudBuild.Seconds(EconomyRules.BuildTicks(sim, d), rate)}";
            }
            else if (sim.Content.Researches.TryGetValue(id, out var research))
            {
                foreach (var target in sim.Content.Units.Values)
                    foreach (string requirement in target.Economy.Requires)
                        if (requirement == id) body += "Unlocks " + target.DisplayName + "\n" + Profile(sim, target);
                price = $"{research.CostCommon} common   {research.CostRare} rare   {HudBuild.Seconds(EconomyRules.QueueEntryTicks(sim, id), rate)}";
            }
            bool blocked = !enabled || info == "In progress";
            if (blocked) body = price + "\n" + body;
            Show(faction, id, kind, HudBuild.NameOf(sim, id), body, blocked ? info : price, !enabled || !affordable);
        }

        internal void Ability(Simulation sim, UnitDefinition caster, string id, string title, string status)
        {
            var g = caster.GroundingAbility;
            var wave = sim.Tuning.Flood;
            string text = id == "#wave" ? caster.Flood.WaveDescription +
                $"\nArea {wave.WaveLengthTiles} x {wave.WaveWidthTiles} tiles    Push {wave.WavePushTiles} tiles\nCooldown {wave.WaveCooldownSeconds.ToFloatForPresentation():0.#} s"
                : g.Description + $"\nRange {g.RangeTiles.ToFloatForPresentation():0.#}    Radius {g.RadiusTiles.ToFloatForPresentation():0.#}\nCooldown {g.CooldownSeconds.ToFloatForPresentation():0.#} s";
            Show(caster.FactionId, id, "ABILITY   /   " + caster.DisplayName, title, text, status, status != "Ready");
        }
    }
}
