// rts/src/Game/Assets/Scripts/Hud/FactionMeter.cs
// Read-only selection telemetry. No independent gameplay clock or command submission.
using Rts.Sim;
using Rts.Sim.Units;
using Rts.Sim.Factions.Skai;
using Rts.Sim.Factions.Earth;
using Rts.Sim.Factions.Fire;
using Rts.Sim.Factions.Water;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Single-selection faction status. Ineligible units show their basic attributes instead.</summary>
    internal sealed class FactionMeter
    {
        private readonly Image _root;
        private readonly RawImage _sigil;
        private readonly Text _label, _value, _note;
        private readonly Image _fill;
        private readonly Image[] _cuts = new Image[4];
        private string _faction;
        private readonly RawImage[] _accents = new RawImage[3];
        private int _lastFrame = -1;
        private bool _hidden;

        internal FactionMeter(Transform parent)
        {
            _root = MenuArt.Box(parent, 552, 17, 210, 178, MenuArt.Ink);
            Transform p = _root.transform;
            _sigil = MenuArt.Art(p, null, 12, 14, 38, 38, Color.white);
            for (int i = 0; i < _accents.Length; i++)
                _accents[i] = MenuArt.Art(p, "ElementGlints", 0, 0, 12, 12, Color.white);
            _label = MenuArt.Label(p, "", 55, 12, 147, 38, 18, MenuArt.Gold);
            _value = MenuArt.Label(p, "", 14, 57, 183, 39, 28, MenuArt.Light);
            MenuArt.Box(p, 14, 109, 183, 10, MenuArt.Tile);
            _fill = MenuArt.Box(p, 14, 109, 183, 10, MenuArt.Gold);
            for (int i = 0; i < _cuts.Length; i++)
                _cuts[i] = MenuArt.Box(p, 12 + 36.6f * (i + 1), 109, 4, 10, MenuArt.Ink);
            _note = MenuArt.Label(p, "", 14, 126, 183, 41, 16, MenuArt.Soft, TextAnchor.MiddleLeft, false);
        }

        internal void Visible(bool visible) => _root.gameObject.SetActive(visible);

        /// <summary>Use the same simulation tick as the corresponding status and cooldown readouts.</summary>
        internal void Refresh(Simulation sim, Unit unit)
        {
            UnitDefinition d = unit.Definition;
            if (_faction != d.FactionId)
            {
                _faction = d.FactionId;
                int shape = _faction switch { "water" => 1, "earth" => 2, "fire" => 3, _ => 0 };
                foreach (RawImage spark in _accents) spark.uvRect = new Rect(shape * .25f, 0, .25f, 1);
                _lastFrame = -1;
                _sigil.texture = Resources.Load<Texture2D>("Solstice/Sigil_" + _faction);
                _label.color = _sigil.color = _fill.color = RosterArt.Accent(_faction);
                _root.color = Color.Lerp(RosterArt.Panel(_faction), _fill.color, .09f);
            }
            int tick = sim.Clock.Tick;
            int rate = sim.Clock.TicksPerSecond;
            Animate(tick, rate);
            if (_faction == "skai" && sim.Mechanics.TryGetValue(MomentumMechanic.MechanicId, out var sky)
                && sky is MomentumMechanic m && m.TryGetState(unit.Id, out var stacks))
            {
                int max = Mathf.Max(1, m.Rates.MaxStacks);
                float part = stacks.GainTicks / (float)Mathf.Max(1, m.Rates.GainTicksPerStack);
                int speed = Mathf.RoundToInt(m.Rates.SpeedBonusPerStack.ToFloatForPresentation() * stacks.Stacks * 100);
                int damage = Mathf.RoundToInt(m.Rates.DamageBonusPerStack.ToFloatForPresentation() * stacks.Stacks * 100);
                Set("MOMENTUM", stacks.Stacks + " / " + max, (stacks.Stacks + part) / max,
                    stacks.Stacks == 0 ? "Move to gain stacks" : $"+{speed}% speed   +{damage}% dmg", max == 5);
                return;
            }
            if (_faction == "water" && sim.Mechanics.TryGetValue(FloodingMechanic.MechanicId, out var water)
                && water is FloodingMechanic flood)
            {
                float level = flood.TideLevel(sim, tick).ToFloatForPresentation();
                float next = flood.TideLevel(sim, tick + 1).ToFloatForPresentation();
                Set("TIDE", Mathf.RoundToInt(level * 100) + "%", level,
                    next > level ? "Rising water" : next < level ? "Receding water" : "Steady water");
                return;
            }
            if (_faction == "earth" && sim.Mechanics.TryGetValue(TailoringMechanic.MechanicId, out var earth)
                && earth is TailoringMechanic t && (sim.Tuning.Earth.AttunementAppliesToStructures ||
                    (d.Economy.FootprintTiles == 0 && (d.Hq == null || unit.HqState != HqState.Rooted))))
            {
                float peak = 0;
                string type = "";
                if (t.TryGetAttunement(unit.Id, out var resistances))
                    foreach (var pair in resistances)
                        if (pair.Value.ToFloatForPresentation() > peak)
                        {
                            peak = pair.Value.ToFloatForPresentation();
                            type = pair.Key;
                        }
                float cap = sim.Tuning.Earth.AttunementCap.ToFloatForPresentation();
                Set("RESISTANCE", Mathf.RoundToInt(peak * 100) + "%  " + type, cap > 0 ? peak / cap : 0,
                    peak > 0 ? "Strongest attunement" : "Adapts when hit");
                return;
            }
            if (_faction == "fire" && !unit.IsUnderConstruction && sim.Mechanics.TryGetValue(ScorchingMechanic.MechanicId, out var fire)
                && fire is ScorchingMechanic s && s.CanBurnout(sim, unit))
            {
                s.TryGetBurnout(unit.Id, out int end, out int ready);
                float duration = sim.Tuning.Fire.BurnoutDurationSeconds.ToFloatForPresentation() * rate;
                float cooldown = sim.Tuning.Fire.BurnoutCooldownSeconds.ToFloatForPresentation() * rate;
                if (end > tick)
                    Set("BURNOUT", HudBuild.Seconds(end - tick, rate), (end - tick) / Mathf.Max(1f, duration), "Active");
                else if (ready > tick)
                    Set("BURNOUT", HudBuild.Seconds(ready - tick, rate), 1 - (ready - tick) / Mathf.Max(1f, cooldown), "Cooling down");
                else
                    Set("BURNOUT", unit.Health > s.BurnoutHealthCost(unit) ? "Ready" : "Low health", 1,
                        "Costs " + s.BurnoutHealthCost(unit).ToFloatForPresentation().ToString("0.##") + " HP");
                return;
            }
            Set("ARMOUR", unit.ArmourType.ToUpperInvariant(), 1, $"Sight  {d.SightRangeTiles.ToFloatForPresentation():0.#} tiles");
        }

        /// <summary>Small motifs stay in the gap above the readout. Pause and replay speed follow the match.</summary>
        private void Animate(int tick, int rate)
        {
            if (_hidden != HudFeedback.Reduced)
            {
                _hidden = HudFeedback.Reduced;
                foreach (RawImage spark in _accents) spark.gameObject.SetActive(!_hidden);
                _lastFrame = -1;
            }
            if (_hidden || _lastFrame == tick) return;
            _lastFrame = tick;
            for (int i = 0; i < _accents.Length; i++)
            {
                RawImage spark = _accents[i];
                float t = (tick / (2f * rate) + i / 3f) % 1;
                float arc = Mathf.Sin(t * Mathf.PI);
                float x = 15 + 168 * t;
                float y = 95;
                if (_faction == "fire") { x = 31 + i * 61 + 5 * arc; y -= 11 * t; }
                if (_faction == "water") y += 3 * Mathf.Sin(t * 4 * Mathf.PI);
                if (_faction == "earth") x = 17 + i * 79;
                if (_faction == "skai") y += (i % 2) * 3 - 2;
                spark.rectTransform.anchoredPosition = new Vector2(x, -y);
                Color tone = _fill.color;
                tone.a = .85f * arc;
                spark.color = tone;
            }
        }

        private void Set(string label, string value, float fraction, string note, bool segmented = false)
        {
            _label.text = label;
            _value.text = value;
            _note.text = note;
            _fill.rectTransform.sizeDelta = new Vector2(183 * Mathf.Clamp01(fraction), label == "ARMOUR" ? 2 : 10);
            foreach (Image cut in _cuts) cut.gameObject.SetActive(segmented);
        }
    }
}
