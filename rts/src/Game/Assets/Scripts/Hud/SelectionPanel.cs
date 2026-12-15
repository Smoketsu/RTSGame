// rts/src/Game/Assets/Scripts/Hud/SelectionPanel.cs
// The HUD selected-unit panel, bottom centre (player_interface.md UI-1). One unit selected: its name, a health bar and the
// state lines that apply to it (shield dome, HQ state and transition countdown, Last Stand, construction progress, gather state
// and cargo, statuses, Momentum stacks). Several selected: one icon per unit with a health bar, grouped by definition, groups in
// the order of their lowest EntityId and units in EntityId order. Reads the selection from SelectionController and every value
// from the simulation each frame; never writes to either. Built from code under the HUD canvas. Part of Rts.Game (presentation only).
using System.Collections.Generic;
using System.Text;
using Rts.Game.Bootstrap;
using Rts.Game.UnitSelection;
using Rts.Sim;
using Rts.Sim.Economy;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.UI;
using EntityId = Rts.Sim.Core.EntityId;

namespace Rts.Game.Hud
{
    /// <summary>Shows the selected unit's details, or icons with health bars for a multiple selection.</summary>
    [DisallowMultipleComponent]
    public sealed class SelectionPanel : MonoBehaviour
    {
        /// <summary>One pooled icon of the multiple-selection view.</summary>
        private sealed class Icon
        {
            /// <summary>The icon's root (background square). Range: non-null.</summary>
            public Image Background;

            /// <summary>Portrait shown on the icon. Range: non-null.</summary>
            public RawImage Art;
            public HudHint Hint;

            /// <summary>Health bar fill; its width is the health fraction of the bar width. Range: non-null.</summary>
            public RectTransform HealthFill;
        }

        /// <summary>Panel width. Unit: reference pixels. Range: 400 to 1200; default 780.</summary>
        [SerializeField, Range(400f, 1200f)] private float panelWidth = 780f;

        /// <summary>Panel height. Unit: reference pixels. Range: 100 to 300; default 212.</summary>
        [SerializeField, Range(100f, 300f)] private float panelHeight = 212f;

        /// <summary>Icons per row in the multiple-selection view. Unit: icons. Range: 4 to 20; default 12.</summary>
        [SerializeField, Range(4, 20)] private int iconsPerRow = 12;

        /// <summary>Rows of icons in the multiple-selection view; further units are counted in a "+N" label. Unit: rows. Range: 1 to 4; default 2.</summary>
        [SerializeField, Range(1, 4)] private int iconRows = 2;

        /// <summary>Health bar colour. Unit: RGBA, each channel 0 to 1; green.</summary>
        [SerializeField] private Color healthColor = new Color(0.3f, 0.9f, 0.35f, 1f);

        /// <summary>Edge length of one icon. Unit: reference pixels.</summary>
        private const float IconSize = 56f;

        /// <summary>Gap between icons. Unit: reference pixels.</summary>
        private const float IconGap = 6f;

        /// <summary>Height of a health bar. Unit: reference pixels.</summary>
        private const float BarHeight = 8f;

        /// <summary>Width of the single-unit health bar. Unit: reference pixels.</summary>
        private const float SingleBarWidth = 326f;

        /// <summary>The panel background; hidden while nothing is selected. Range: non-null after Awake.</summary>
        private Image _panel;
        private Image _frame, _trim;
        private Image _attributes;
        private readonly RawImage[] _effects = new RawImage[3];
        private readonly Text[] _stats = new Text[4];
        private RawImage _portrait;
        private FactionMeter _meter;
        private HudHint _hint;
        private HintPanel _guide;
        private Text _role;

        /// <summary>Single-unit title (display name). Range: non-null after Awake.</summary>
        private Text _title;

        /// <summary>Single-unit health bar background. Range: non-null after Awake.</summary>
        private Image _healthBack;

        /// <summary>Single-unit health bar fill. Range: non-null after Awake.</summary>
        private RectTransform _healthFill, _damageTrail;
        private Unit _focus;
        private int _seenTick;
        private float _lastHealth, _trail, _lastHit = -10;
        private readonly List<Unit> _previous = new List<Unit>();
        private readonly Dictionary<string, int> _rank = new Dictionary<string, int>();
        private System.Comparison<Unit> _byGroup;

        /// <summary>Single-unit lines: health numbers and every state that applies. Range: non-null after Awake.</summary>
        private Text _details;

        /// <summary>"+N" count of selected units beyond the icons shown. Range: non-null after Awake.</summary>
        private Text _overflow;

        /// <summary>Icons created so far, reused frame to frame. Range: 0 to iconsPerRow x iconRows.</summary>
        private readonly List<Icon> _icons = new List<Icon>();

        /// <summary>Selected living units, sorted for display each frame. Presentation scratch list.</summary>
        private readonly List<Unit> _units = new List<Unit>();

        /// <summary>Reused builder for the detail lines. Presentation only.</summary>
        private readonly StringBuilder _builder = new StringBuilder();

        /// <summary>The local command path, for the match. Range: null until found.</summary>
        private LocalCommands _commands;

        /// <summary>The selection source. Range: null until found.</summary>
        private SelectionController _selection;

        /// <summary>Builds the panel background, the single-unit widgets and the overflow label.</summary>
        private ControlGroupStrip _groups;
        private BattlefieldOverlay _field;
        private Image _report;
        private readonly Text[] _counts = new Text[4];
        private readonly int[] _lastCounts = { -1, -1, -1, -1 };
        private Image _summary, _summaryFill;
        private Text _size, _condition, _critical;
        private int _lastSize = -1, _lastPercent = -1, _lastCritical = -1;

        private void Awake()
        {
            _field = BattlefieldOverlay.Create(transform);
            _groups = new ControlGroupStrip(transform);
            _panel = HudBuild.Image(transform, "Selection Panel", new Vector2(0.5f, 0f), new Vector2(-32f, 19f), new Vector2(panelWidth, Mathf.Max(212f, panelHeight)), HudBuild.PanelColor);
            // The panel blocks clicks so they do not select or order through it.
            _panel.raycastTarget = true;
            Transform panel = _panel.transform;
            _guide = new HintPanel(transform, false);
            _trim = HudSkin.Trim(panel, 11, 42);
            _frame = MenuArt.Box(panel, 14, 17, 178, 178, MenuArt.Gold);
            _portrait = MenuArt.Art(_frame.transform, null, 2, 2, 174, 174, Color.white);
            _hint = HudHint.Attach(_portrait, _guide);
            _effects[0] = MenuArt.Art(_frame.transform, null, 7, 139, 32, 32, Color.white);
            RosterArt.Bind(_effects[0], "#grounding");
            _effects[1] = HudSkin.Icon(_frame.transform, HudSkin.Timepiece, 43, 139, 32);
            _effects[2] = MenuArt.Art(_frame.transform, "TidalWave", 79, 139, 32, 32, Color.white);
            _meter = new FactionMeter(panel);
            _title = MenuArt.Label(panel, "", 208, 8, 326, 38, 29, MenuArt.Light);
            _role = MenuArt.Label(panel, "", 208, 45, 326, 22, 15, MenuArt.Gold);
            _healthBack = MenuArt.Box(panel, 208, 72, SingleBarWidth, 9, MenuArt.Tile);
            _damageTrail = MenuArt.Box(_healthBack.transform, 0, 0, 0, 9, MenuArt.Coral).rectTransform;
            _healthFill = MenuArt.Box(_healthBack.transform, 0, 0, SingleBarWidth, 9, MenuArt.Mint).rectTransform;
            _details = MenuArt.Label(panel, "", 208, 87, 326, 65, 17, MenuArt.Soft, TextAnchor.UpperLeft, false);
            _details.resizeTextMinSize = 11;
            _attributes = MenuArt.Box(panel, 207, 157, 329, 42, MenuArt.Ink);
            int[] cells = { HudSkin.Damage, HudSkin.Armour, HudSkin.Speed, HudSkin.Vision };
            for (int i = 0; i < cells.Length; i++)
            {
                float x = i == 0 ? 5 : i == 1 ? 72 : i == 2 ? 182 : 261;
                HudSkin.Icon(_attributes.transform, cells[i], x, 7, 28);
                _stats[i] = MenuArt.Label(_attributes.transform, "", x + 31, 2, i == 1 ? 75 : i == 2 ? 44 : 34, 38, 16, MenuArt.Light);
                _stats[i].resizeTextMinSize = 11;
            }
            _summary = MenuArt.Box(panel, 16, 90, 748, 69, MenuArt.Ink);
            Transform strip = _summary.transform;
            _size = MenuArt.Label(strip, "", 16, 7, 200, 40, 23, MenuArt.Light);
            _condition = MenuArt.Label(strip, "", 223, 7, 282, 40, 19, MenuArt.Mint, TextAnchor.MiddleCenter);
            _critical = MenuArt.Label(strip, "", 512, 7, 218, 40, 19, MenuArt.Soft, TextAnchor.MiddleRight);
            MenuArt.Box(strip, 16, 53, 716, 9, MenuArt.Tile);
            _summaryFill = MenuArt.Box(strip, 16, 53, 716, 9, MenuArt.Mint);
            _report = MenuArt.Box(panel, 16, 163, 625, 34, MenuArt.Ink);
            for (int i = 0; i < 4; i++)
            {
                float x = 3 + 156*i;
                if (i == 0) HudSkin.Icon(_report.transform, HudSkin.Damage, x, 3, 28);
                else if (i == 1) RosterArt.Bind(MenuArt.Art(_report.transform,null,x,3,28,28,Color.white), "#grounding");
                else if (i == 2) HudSkin.Icon(_report.transform, HudSkin.Timepiece, x, 3, 28);
                else MenuArt.Art(_report.transform,"TidalWave",x,3,28,28,Color.white);
                _counts[i] = MenuArt.Label(_report.transform,"",x+34,0,118,34,17,MenuArt.Soft);
            }
            _overflow = HudBuild.Text(panel, "Overflow", new Vector2(1f, 0f), new Vector2(-12f, 8f), new Vector2(120f, 28f), 20, TextAnchor.LowerRight);
            _panel.gameObject.SetActive(false);
        }

        /// <summary>Refreshes the panel from the selection and the simulation.</summary>
        private void Update()
        {
            if (_commands == null)
            {
                _commands = FindAnyObjectByType<LocalCommands>();
            }
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
            _field.Hovered = EntityId.None;
            bool hasGroups = _groups.Refresh(_commands, _selection);
            _guide.AboveGroups(hasGroups);
            // Keep the display order while the same living units remain selected.
            int count = 0;
            bool changed = false;
            if (_commands != null && _selection != null && _commands.IsReady)
            {
                var ids = _selection.Selected;
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!_commands.Host.Match.Units.TryGet(ids[i], out Unit unit)) continue;
                    if (count == _previous.Count) { _previous.Add(unit); changed = true; }
                    else if (_previous[count] != unit) { _previous[count] = unit; changed = true; }
                    count++;
                }
            }
            if (count < _previous.Count)
            {
                _previous.RemoveRange(count, _previous.Count - count);
                changed = true;
            }
            if (changed)
            {
                bool removed = _units.Count > count;
                _units.Clear();
                _units.AddRange(_previous);
                if (count > 1) SortForIcons(_units);
                if (count != 1) _focus = null;
                if (count > 0 && !removed && !_commands.Host.IsPlayback)
                    GetComponent<HudFeedback>()?.Play(HudFeedback.Selection(_units[0].Definition.FactionId));
            }
            _panel.gameObject.SetActive(_units.Count > 0);
            if (_units.Count == 0)
            {
                return;
            }
            bool single = _units.Count == 1;
            string faction = _units[0].Definition.FactionId;
            _panel.color = RosterArt.Panel(faction);
            HudSkin.Paint(_trim, faction);
            _attributes.gameObject.SetActive(single);
            _role.color = RosterArt.Accent(faction);
            _frame.gameObject.SetActive(single);
            _meter.Visible(single);
            _role.gameObject.SetActive(single);
            _title.gameObject.SetActive(single);
            _healthBack.gameObject.SetActive(single);
            _details.gameObject.SetActive(single);
            if (single)
            {
                ShowSingle(_commands.Host.Match, _units[0]);
                ShowIcons(0);
                _overflow.text = "";
            }
            else
            {
                ShowIcons(_units.Count);
            }
        }

        /// <summary>Fills the single-unit title, health bar and state lines.</summary>
        /// <param name="sim">The running match.</param>
        /// <param name="unit">The one selected unit.</param>
        private void ShowSingle(Simulation sim, Unit unit)
        {
            UnitDefinition definition = unit.Definition;
            // Tick rate for every countdown. Unit: ticks per second. Range: 10 to 60.
            int rate = sim.Clock.TicksPerSecond;
            _title.text = definition.DisplayName;
            RosterArt.Bind(_portrait, definition.Id);
            string role = definition.Hq != null ? "HEADQUARTERS" : definition.Economy.CanGather ? "WORKER" :
                definition.Economy.FootprintTiles > 0 ? "STRUCTURE" : unit.EffectiveLayer.ToString().ToUpperInvariant() + " UNIT";
            _role.text = (definition.FactionId == "skai" ? "SKAI RIDERS" : definition.FactionId.ToUpperInvariant()) + "   /   " + role;
            _meter.Refresh(sim, unit);
            if (_hint.Active) _guide.Selected(sim, unit);
            Health(sim, unit);
            _stats[0].text = definition.Weapon == null ? "-" : definition.Weapon.Damage.ToFloatForPresentation().ToString("0.#");
            _stats[1].text = unit.ArmourType;
            _stats[2].text = definition.SpeedTilesPerSecond.ToFloatForPresentation().ToString("0.#");
            _stats[3].text = definition.SightRangeTiles.ToFloatForPresentation().ToString("0.#");

            _builder.Clear();
            _builder.Append("Health ").Append(HudBuild.Whole(unit.Health)).Append(" / ").Append(HudBuild.Whole(definition.MaxHealth));
            if (definition.ShieldDome != null)
            {
                _builder.Append("    Shield ").Append(HudBuild.Whole(unit.ShieldPool)).Append(" / ").Append(HudBuild.Whole(definition.ShieldDome.Pool));
                if (unit.ShieldDown)
                {
                    _builder.Append(" (down)");
                }
            }
            if (definition.Hq != null)
            {
                _builder.Append("\nHQ: ").Append(unit.HqState);
                if (unit.HqTransitionTicksRemaining > 0)
                {
                    _builder.Append(", ").Append(HudBuild.Seconds(unit.HqTransitionTicksRemaining, rate)).Append(" left");
                }
            }
            if (unit.IsInvulnerable)
            {
                _builder.Append("\nLast Stand: invulnerable for ").Append(HudBuild.Seconds(unit.LastStandTicksRemaining, rate));
            }
            if (unit.IsUnderConstruction)
            {
                // Total build time of this definition. Unit: ticks. Range: 1 upward.
                int total = Mathf.Max(1, EconomyRules.BuildTicks(sim, definition));
                _builder.Append("\nUnder construction: ").Append(Mathf.FloorToInt(100f * (1f - unit.ConstructionTicksRemaining / (float)total))).Append('%');
            }
            if (definition.Economy.CanGather)
            {
                if (unit.BuildState == BuildOrderState.None)
                    _builder.Append("\nWorker: ").Append(unit.GatherState);
                else
                {
                    WorkItem site = new WorkItem(sim, unit);
                    _builder.Append("\n").Append(site.Label).Append("  /  ").Append(HudBuild.NameOf(sim, site.Id));
                }
                if (unit.CarriedAmount > 0)
                {
                    _builder.Append(", carrying ").Append(unit.CarriedAmount).Append(' ').Append(unit.CarriedKind);
                }
            }
            if (definition.Hq == null && !unit.IsUnderConstruction && definition.Weapon != null)
            {
                var attack = definition.Weapon;
                _builder.Append("\nBase ").Append(attack.Damage.ToFloatForPresentation().ToString("0.#"))
                    .Append(' ').Append(attack.DamageType).Append("    Range ").Append(attack.RangeTiles.ToFloatForPresentation().ToString("0.#"))
                    .Append("    ").Append(attack.CooldownSeconds.ToFloatForPresentation().ToString("0.##")).Append(" s");
            }
            else if (definition.Economy.ProvidesSupply > 0 && definition.Hq == null)
                _builder.Append("\nProvides ").Append(definition.Economy.ProvidesSupply).Append(" supply");
            AppendStatuses(sim, unit, rate);
            _details.text = _builder.ToString();
        }

        // The front edge is authoritative. A short red trail explains lost health, never healing.
        private void Health(Simulation sim, Unit unit)
        {
            float hp = HealthFraction(unit);
            int tick = sim.Clock.Tick;
            if (_focus != unit || tick < _seenTick || hp > _lastHealth || HudFeedback.Reduced)
            {
                _trail = hp;
                _lastHit = -10;
            }
            else if (hp < _lastHealth)
            {
                _trail = Mathf.Max(_lastHealth, _damageTrail.sizeDelta.x / SingleBarWidth);
                _lastHit = Time.unscaledTime;
            }
            _focus = unit;
            _lastHealth = hp;
            _seenTick = tick;
            _healthFill.GetComponent<Image>().color = hp <= .25f ? MenuArt.Coral : MenuArt.Mint;
            _damageTrail.GetComponent<Image>().color = hp <= .25f ? MenuArt.Gold : MenuArt.Coral;
            SetFill(_healthFill, SingleBarWidth, hp);
            SetFill(_damageTrail, SingleBarWidth, hp + (_trail - hp) * HudFeedback.Fade(_lastHit + .10f, .52f));
            _frame.color = Color.Lerp(_role.color, MenuArt.Coral, HudFeedback.Fade(_lastHit, .34f));
        }

        /// <summary>Adds a line for the statuses the unit has, if any.</summary>
        /// <param name="sim">The running match.</param>
        /// <param name="unit">The selected unit.</param>
        /// <param name="rate">Ticks per second.</param>
        private void AppendStatuses(Simulation sim, Unit unit, int rate)
        {
            // Length of the builder before the status line, to tell whether anything was added.
            _effects[0].gameObject.SetActive(unit.Statuses.IsGrounded);
            _effects[1].gameObject.SetActive(unit.Statuses.IsSlowed);
            _effects[2].gameObject.SetActive(unit.Statuses.DrenchHits > 0);
            int start = _builder.Length;
            if (unit.Statuses.IsGrounded)
            {
                _builder.Append("Grounded ").Append(HudBuild.Seconds(Mathf.Max(0, unit.Statuses.GroundedUntilTick - sim.Clock.Tick), rate)).Append("   ");
            }
            if (unit.Statuses.IsSlowed)
            {
                _builder.Append("Slowed   ");
            }
            if (unit.Statuses.DrenchHits > 0)
            {
                _builder.Append("Drenched x").Append(unit.Statuses.DrenchHits).Append("   ");
            }
            if (_builder.Length > start)
            {
                _builder.Insert(start, "\n");
            }
        }

        /// <summary>Shows the first icons for the sorted selection and hides the rest; sets the "+N" label.</summary>
        /// <param name="count">Units to show. Range: 0 upward; more than fit are counted in the label.</param>
        private void ShowIcons(int count)
        {
            // Icons that fit in the panel. Unit: icons.
            int capacity = iconsPerRow * iconRows;
            int shown = Mathf.Min(count, capacity);
            bool summary = count > 1 && count <= iconsPerRow && panelWidth >= 780;
            _summary.gameObject.SetActive(summary);
            float available = 0, capacityHp = 0;
            int critical = 0;
            for (int i = 0; i < shown; i++)
            {
                Icon icon = i < _icons.Count ? _icons[i] : CreateIcon(i);
                Unit unit = _units[i];
                icon.Background.gameObject.SetActive(true);
                RosterArt.Bind(icon.Art, unit.Definition.Id);
                if (icon.Hint.Active)
                {
                    _field.Hovered = unit.Id;
                    _guide.Selected(_commands.Host.Match, unit);
                }
                float hp = HealthFraction(unit);
                SetFill(icon.HealthFill, IconSize - 8f, hp);
                icon.HealthFill.GetComponent<Image>().color = hp <= .25f ? MenuArt.Coral : hp <= .5f ? MenuArt.Gold : healthColor;
                if (!summary) continue;
                if (hp <= .25f) critical++;
                available += unit.Health.ToFloatForPresentation();
                capacityHp += unit.Definition.MaxHealth.ToFloatForPresentation();
            }
            if (summary)
            {
                float fraction = capacityHp > 0 ? Mathf.Clamp01(available / capacityHp) : 0;
                int percent = Mathf.RoundToInt(fraction * 100);
                if (_lastSize != count) _size.text = count + " selected";
                if (_lastPercent != percent) _condition.text = "Group health   " + percent + "%";
                if (_lastCritical != critical) _critical.text = critical == 0 ? "No critical units" : critical + " at 25% HP or less";
                _critical.color = critical == 0 ? MenuArt.Soft : MenuArt.Coral;
                _condition.color = _summaryFill.color = fraction <= .25f ? MenuArt.Coral : fraction <= .5f ? MenuArt.Gold : MenuArt.Mint;
                SetFill(_summaryFill.rectTransform, 716, fraction);
                _lastSize = count;
                _lastPercent = percent;
                _lastCritical = critical;
            }
            for (int i = shown; i < _icons.Count; i++)
            {
                _icons[i].Background.gameObject.SetActive(false);
            }
            ShowReport(count);
            _overflow.text = count > capacity ? "+" + (count - capacity) : "";
        }

        private void ShowReport(int count)
        {
            bool show = count > 1 && panelWidth >= 780 && (count <= iconsPerRow * 2 || iconRows <= 2) &&
                !_commands.Host.IsPlayback;
            _report.gameObject.SetActive(show);
            if (!show) return;
            int hit = 0, ground = 0, slow = 0, wet = 0;
            int tick = _commands.Host.Match.Clock.Tick;
            // Include selected members beyond the visible portrait slots.
            for (int i = 0; i < count; i++)
            {
                Unit unit = _units[i];
                if (unit.Owner != _commands.LocalPlayer) continue;
                if (_field.Signals.Read(unit.Id).HitUntil > tick) hit++;
                if (unit.Statuses.IsGrounded) ground++;
                if (unit.Statuses.IsSlowed) slow++;
                if (unit.Statuses.DrenchHits > 0) wet++;
            }
            SetCount(0, hit, " hit", MenuArt.Coral);
            SetCount(1, ground, " grounded", MenuArt.Gold);
            SetCount(2, slow, " slowed", MenuArt.Light);
            SetCount(3, wet, " drenched", MenuArt.Mint);
        }

        private void SetCount(int index, int count, string label, Color tint)
        {
            if (_lastCounts[index] == count) return;
            _lastCounts[index] = count;
            _counts[index].text = count + label;
            _counts[index].color = count == 0 ? MenuArt.Soft : tint;
        }

        /// <summary>Creates the icon for slot <paramref name="index"/> (row-major from the top left) and adds it to the pool.</summary>
        /// <param name="index">Slot index. Range: 0 to iconsPerRow x iconRows - 1; must equal the pool size.</param>
        private Icon CreateIcon(int index)
        {
            // Slot position from the panel's top-left corner. Unit: reference pixels.
            Vector2 position = new Vector2(16f + (index % iconsPerRow) * (IconSize + IconGap), -28f - (index / iconsPerRow) * (IconSize + IconGap));
            Image background = HudBuild.Image(_panel.transform, "Icon " + index, new Vector2(0f, 1f), position, new Vector2(IconSize, IconSize), MenuArt.Tile);
            RawImage art = MenuArt.Art(background.transform, null, 1, 1, 54, 54, Color.white);
            Image back = HudBuild.Image(background.transform, "Health Back", new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(IconSize - 8f, BarHeight), new Color(0f, 0f, 0f, 0.6f));
            RectTransform fill = HudBuild.Image(back.transform, "Health Fill", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(IconSize - 8f, BarHeight), healthColor).rectTransform;
            Icon icon = new Icon { Background = background, Art = art, Hint = HudHint.Attach(art, _guide), HealthFill = fill };
            _icons.Add(icon);
            return icon;
        }

        /// <summary>Health as a fraction of maximum health. Unit: fraction. Range: 0 to 1.</summary>
        /// <param name="unit">A living unit.</param>
        private static float HealthFraction(Unit unit)
        {
            float max = unit.Definition.MaxHealth.ToFloatForPresentation();
            return max > 0f ? Mathf.Clamp01(unit.Health.ToFloatForPresentation() / max) : 0f;
        }

        /// <summary>Sets a left-anchored bar fill to a fraction of the full width.</summary>
        /// <param name="fill">The fill rect (anchored and pivoted at its left middle).</param>
        /// <param name="fullWidth">Width at 100 percent. Unit: reference pixels.</param>
        /// <param name="fraction">Filled part. Unit: fraction. Range: 0 to 1.</param>
        private static void SetFill(RectTransform fill, float fullWidth, float fraction)
        {
            fill.sizeDelta = new Vector2(fullWidth * fraction, fill.sizeDelta.y);
        }

        /// <summary>Orders units by EntityId, then groups them by definition with groups in the order of their lowest EntityId (stable).</summary>
        /// <param name="units">The selected living units; reordered in place.</param>
        private void SortForIcons(List<Unit> units)
        {
            units.Sort((a, b) => a.Id.CompareTo(b.Id));
            // Group rank per definition ID: the position of its first (lowest-ID) unit. Presentation scratch.
            _rank.Clear();
            for (int i = 0; i < units.Count; i++)
            {
                if (!_rank.ContainsKey(units[i].Definition.Id))
                {
                    _rank.Add(units[i].Definition.Id, i);
                }
            }
            _byGroup ??= CompareGroup;
            units.Sort(_byGroup);
        }

        private int CompareGroup(Unit a, Unit b)
        {
            int byGroup = _rank[a.Definition.Id].CompareTo(_rank[b.Definition.Id]);
            return byGroup != 0 ? byGroup : a.Id.CompareTo(b.Id);
        }
    }
}
