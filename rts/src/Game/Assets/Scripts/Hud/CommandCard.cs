// rts/src/Game/Assets/Scripts/Hud/CommandCard.cs
// The HUD command card, bottom right, and the production queue strip above it (player_interface.md UI-2, research panel of
// research_and_unlocks.md R1.10). With an own producer selected it shows one button per entry, in data order: the HQ worker
// (Definition.Hq.WorkerUnitId) first when the producer is an HQ, then Definition.Economy.Trains, then Definition.Economy.Researches.
// A click or the slot key (Q W E T Z X C V) sends TrainUnitCommand(producer, id) through LocalCommands; a research item is the
// same order with a research ID. Several producers of the same definition selected: the order goes to the complete one with the
// shortest queue, ties lowest EntityId. Buttons grey out only for a missing prerequisite, a producer under construction, an HQ that
// is not Rooted, or research already done; anything else is sent and the simulation answers (message line). Every number is read
// from the simulation when drawn. Costs stay on the buttons. Hover or focus for details and prerequisites.
// Workers (UI-3): with own workers selected and no producer, the card shows one "Build" button (key B); B or the button opens the
// build menu, one button per structure of the local faction (faction UnitIds with a footprint that are not HQs, walls and gates
// included, in file order, same greying rules), and picking one starts BuildPlacement (a drag for walls and gates, UI-4).
// Abilities (UI-5): with own casters selected and no producer, one button per ability any of them has (Downdraft, then the wave),
// showing "Ready" or the shortest remaining cooldown; a click or its key starts AbilityTargeting. The buttons stay clickable on
// cooldown (the simulation answers "Not ready"). The button names come from the unit data (grounding_ability.display_name,
// wave_display_name; interface support I3) of the first selected caster.
// Queue (I4): clicking an icon of the queue strip sends CancelProductionCommand(producer, index, id) for that entry (full refund). Esc or B closes the menu. Part of Rts.Game (presentation only).
using System.Collections.Generic;
using Rts.Game.Bootstrap;
using Rts.Game.Controls;
using Rts.Game.UnitSelection;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Economy;
using Rts.Sim.Factions;
using Rts.Sim.Teams;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.UI;
using EntityId = Rts.Sim.Core.EntityId;

namespace Rts.Game.Hud
{
    /// <summary>Train and research buttons for the selected producer, and its production queue.</summary>
    [DisallowMultipleComponent]
    public sealed class CommandCard : MonoBehaviour
    {
        /// <summary>One button of the card.</summary>
        private sealed class Slot
        {
            /// <summary>The button. Range: non-null.</summary>
            public Button Button;

            /// <summary>Background image, tinted by entry kind. Range: non-null.</summary>
            public Image Background;

            /// <summary>First line with the entry name. Range: non-null.</summary>
            public Text Name;

            /// <summary>Keyboard shortcut for the current mode, one letter.</summary>
            public Text Key;

            /// <summary>Second line: cost, supply and time, or why the button is grey. Range: non-null.</summary>
            public Text Info;
            public Image Cooldown, Focus, Glow;
            public float Lit = -10;
            public string Entry;
            public Unit Cooling;
            public int Tick;
            public bool Ready;
            public RawImage Art;
            public Image Badge;
            public HudHint Hint;
        }

        /// <summary>One pooled icon of the queue strip.</summary>
        private sealed class QueueIcon
        {
            /// <summary>Icon background. Range: non-null.</summary>
            public Image Background;

            /// <summary>Portrait with a badge for queued research.</summary>
            public RawImage Art;
            public Image Badge;
            public HudHint Hint;

            /// <summary>Progress fill of the head entry (zero width for waiting entries). Range: non-null.</summary>
            public RectTransform Progress;
            public Text Cancel;

            /// <summary>Click target that cancels this entry. Range: non-null.</summary>
            public Button Button;
        }

        /// <summary>What the card shows this frame.</summary>
        private enum CardMode
        {
            /// <summary>Nothing selected that the card serves; card hidden.</summary>
            Hidden,

            /// <summary>Train and research buttons of the selected producer, with its queue.</summary>
            Producer,

            /// <summary>Workers selected, no producer: one "Build" button.</summary>
            Workers,

            /// <summary>The build menu: one button per structure of the local faction.</summary>
            BuildMenu,

            /// <summary>Casters selected, no producer: one button per ability.</summary>
            Abilities,
        }

        /// <summary>Entry placeholder of the Downdraft button (not a unit or research ID).</summary>
        private const string GroundingEntry = "#grounding";

        /// <summary>Entry placeholder of the wave button (not a unit or research ID).</summary>
        private const string Advance = "#advance";
        private const string Stop = "#stop";
        private bool _canMove;
        private const string WaveEntry = "#wave";

        /// <summary>Key that opens and closes the build menu (player_interface.md key table, placeholder).</summary>
        private const KeyCode BuildMenuKey = KeyCode.B;

        /// <summary>Keys of slots 1 to 8, in slot order (player_interface.md key table, placeholders). Range: 8 keys GameInput can map.</summary>
        private static readonly KeyCode[] SlotKeys = { KeyCode.Q, KeyCode.W, KeyCode.E, KeyCode.T, KeyCode.Z, KeyCode.X, KeyCode.C, KeyCode.V };

        /// <summary>Button columns of the card. Unit: buttons.</summary>
        private const int Columns = 4;

        /// <summary>Button width. Unit: reference pixels.</summary>
        private const float ButtonWidth = 128f;

        /// <summary>Button height. Unit: reference pixels.</summary>
        private const float ButtonHeight = 82f;

        /// <summary>Gap between buttons and the card's inner margin. Unit: reference pixels.</summary>
        private const float Gap = 8f;

        /// <summary>Edge length of a queue icon. Unit: reference pixels.</summary>
        private const float QueueIconSize = 48f;

        /// <summary>Tint of train buttons. Unit: RGBA, each channel 0 to 1.</summary>
        private static readonly Color TrainColor = MenuArt.Tile;

        /// <summary>Tint of research buttons. Unit: RGBA, each channel 0 to 1.</summary>
        private static readonly Color ResearchColor = new Color32(28, 76, 84, 255);

        /// <summary>Text colour of a cost the player cannot afford. Unit: RGBA, each channel 0 to 1.</summary>
        private static readonly Color UnaffordableColor = MenuArt.Coral;

        /// <summary>The card background; hidden while no producer is selected. Range: non-null after Awake.</summary>
        private Image _card;
        private HintPanel _guide;
        private Image _trim, _queueTrim;
        private Text _remaining;
        private Image _progress;
        private int _layoutColumns;
        private int _queueRows = 1;

        /// <summary>The queue strip background; hidden while no producer is selected. Range: non-null after Awake.</summary>
        private Image _queue;

        /// <summary>"Queue n/max" label of the strip. Range: non-null after Awake.</summary>
        private Text _queueLabel;

        /// <summary>The eight slots, in slot order. Range: 8 entries after Awake.</summary>
        private readonly List<Slot> _slots = new List<Slot>();

        /// <summary>Queue icons created so far, reused frame to frame. Range: 0 to the longest queue seen.</summary>
        private readonly List<QueueIcon> _queueIcons = new List<QueueIcon>();

        /// <summary>Entry IDs shown this frame, in slot order: worker, trains, then researches. Range: 0 to 8 entries.</summary>
        private readonly List<string> _entries = new List<string>();

        /// <summary>Selected own producers of the shown definition, ascending EntityId. Presentation scratch list.</summary>
        private readonly List<Unit> _producers = new List<Unit>();

        /// <summary>Selected own workers (CanGather), in selection order. Presentation scratch list.</summary>
        private readonly List<Unit> _workers = new List<Unit>();

        /// <summary>What the card shows this frame.</summary>
        private CardMode _mode;

        /// <summary>True while the player has the build menu open (B or the Build button). Unit: on/off.</summary>
        private bool _buildMenuOpen;

        /// <summary>The placement mode on the same HUD object. Range: null when the HUD has none.</summary>
        private BuildPlacement _placement;

        /// <summary>The ability targeting mode on the same HUD object. Range: null when the HUD has none.</summary>
        private AbilityTargeting _abilities;

        /// <summary>The local command path. Range: null until found.</summary>
        private LocalCommands _commands;

        /// <summary>The selection source. Range: null until found.</summary>
        private SelectionController _selection;

        /// <summary>Builds the card, its eight buttons and the queue strip, all hidden.</summary>
        private void Awake()
        {
            // Card size from the button grid. Unit: reference pixels.
            Vector2 cardSize = new Vector2(Columns * ButtonWidth + (Columns + 1) * Gap, 2 * ButtonHeight + 3 * Gap);
            _card = HudBuild.Image(transform, "Command Card", new Vector2(1f, 0f), new Vector2(-20f, 20f), cardSize, HudBuild.PanelColor);
            _card.raycastTarget = true;
            _guide = new HintPanel(transform, true);
            _trim = HudSkin.Trim(_card.transform, 9, 29);
            for (int i = 0; i < SlotKeys.Length; i++)
            {
                _slots.Add(CreateSlot(i));
            }
            _queue = HudBuild.Image(transform, "Queue Strip", new Vector2(1f, 0f), new Vector2(-20f, 45f + cardSize.y), new Vector2(cardSize.x, QueueIconSize + 2 * Gap), HudBuild.PanelColor);
            _queue.raycastTarget = true;
            _queueTrim = HudSkin.Trim(_queue.transform, 8, 24);
            _remaining = MenuArt.Label(_queue.transform, "", 405, 5, 130, 31, 17, MenuArt.Light, TextAnchor.MiddleRight);
            MenuArt.Box(_queue.transform, 404, 41, 130, 6, MenuArt.Tile);
            _progress = MenuArt.Box(_queue.transform, 404, 41, 130, 6, MenuArt.Mint);
            _queueLabel = HudBuild.Text(_queue.transform, "Queue Label", new Vector2(0f, 0.5f), new Vector2(Gap, 0f), new Vector2(110f, QueueIconSize), 18, TextAnchor.MiddleLeft);
            _card.gameObject.SetActive(false);
            _queue.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_selection != null) _selection.MobileHotkey -= OnMobileHotkey;
        }

        private void OnMobileHotkey(bool advance)
        {
            if (_mode == CardMode.Hidden || _commands == null || !_commands.IsReady || _commands.Host.IsPlayback) return;
            int index = _entries.IndexOf(advance ? Advance : Stop);
            if (index >= 0) Acknowledge(index);
        }

        private void Acknowledge(int index)
        {
            Slot selected = _slots[index];
            selected.Lit = Time.unscaledTime;
            selected.Ready = false;
            if (_mode == CardMode.Workers && _entries[index] == "") return; // Build plays when the grid opens.
            bool target = _entries[index] == Advance || _mode == CardMode.BuildMenu ||
                (_mode == CardMode.Abilities && _entries[index] != Stop);
            GetComponent<HudFeedback>()?.Play(target ? HudCue.Target : HudCue.Press);
        }

        /// <summary>Refreshes the card and the queue from the selection and the simulation, and handles the slot keys.</summary>
        private void Update()
        {
            if (_commands == null)
            {
                _commands = FindAnyObjectByType<LocalCommands>();
            }
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
                if (_selection != null) _selection.MobileHotkey += OnMobileHotkey;
            }
            if (_placement == null)
            {
                _placement = GetComponent<BuildPlacement>();
            }
            if (_abilities == null)
            {
                _abilities = GetComponent<AbilityTargeting>();
            }
            // No orders in a replay: the card is hidden while one plays (player_interface_2.md UI-15).
            Simulation sim = _commands != null && _selection != null && _commands.IsReady && !_commands.Host.IsPlayback ? _commands.Host.Match : null;
            CardMode previousMode = _mode;
            _mode = sim == null ? CardMode.Hidden : ChooseMode(sim);
            if (previousMode != _mode)
            {
                foreach (Slot slot in _slots)
                {
                    slot.Cooling = null;
                    slot.Lit = -10;
                }
                if (_mode == CardMode.BuildMenu) GetComponent<HudFeedback>()?.Play(HudCue.Build);
            }
            _card.gameObject.SetActive(_mode != CardMode.Hidden);
            _queue.gameObject.SetActive(_mode == CardMode.Producer);
            if (_mode == CardMode.Hidden)
            {
                return;
            }
            sim.Players.TryGet(_commands.LocalPlayer, out Player player);
            _card.color = _queue.color = RosterArt.Panel(player.FactionId);
            HudSkin.Paint(_trim, player.FactionId);
            HudSkin.Paint(_queueTrim, player.FactionId);
            _progress.color = _queueLabel.color = RosterArt.Accent(player.FactionId);
            ListEntries(sim, player);
            if (_canMove && (_mode == CardMode.Abilities || _mode == CardMode.Workers))
            {
                _entries.Add(Advance);
                _entries.Add(Stop);
            }
            FitCard(_entries.Count);
            for (int i = 0; i < _slots.Count; i++)
            {
                bool used = i < _entries.Count;
                _slots[i].Button.gameObject.SetActive(used);
                if (used)
                {
                    DrawSlot(sim, player, i);
                    // The Build button's key B is handled by ChooseMode, so it toggles once per press.
                    if (_mode != CardMode.Workers && _entries[i] != Advance && _entries[i] != Stop && _slots[i].Button.interactable && GameInput.GetKeyDown(SlotKeys[i]))
                    {
                        Click(i);
                    }
                }
            }
            if (_mode == CardMode.Producer)
            {
                DrawQueue(sim, _producers[0]);
            }
        }

        /// <summary>Keep small command sets compact and the production queue directly above them.</summary>
        private void FitCard(int count)
        {
            // Occupied grid size in reference pixels. Slots remain anchored at the upper left.
            int columns = Mathf.Clamp(count, 1, Columns);
            int rows = count > Columns ? 2 : 1;
            float height = Gap + rows * (ButtonHeight + Gap);
            float width = columns == 1 ? 242 : columns == 2 ? 232 : columns == 3 ? 172 : ButtonWidth;
            _card.rectTransform.sizeDelta = new Vector2(Gap + columns * (width + Gap), height);
            if (_mode == CardMode.Producer)
            {
                _queueRows = Mathf.Max(1, (_producers[0].ProductionQueue.Count + 4) / 5);
                _queue.rectTransform.sizeDelta = new Vector2(_queue.rectTransform.sizeDelta.x,
                    QueueIconSize + 2 * Gap + (_queueRows - 1) * (QueueIconSize + 6));
            }
            _queue.rectTransform.anchoredPosition = new Vector2(-20, 46 + height);
            _guide.PlaceAbove(54 + height + (_mode == CardMode.Producer ? QueueIconSize + 5 * Gap + (_queueRows - 1) * (QueueIconSize + 6) : 0));
            if (_layoutColumns == columns) return;
            _layoutColumns = columns;
            // Short rows can afford a larger portrait with both lines of text beside it.
            bool wide = columns <= 2;
            for (int i = 0; i < _slots.Count; i++)
            {
                Slot slot = _slots[i];
                RectTransform rect = slot.Background.rectTransform;
                rect.anchoredPosition = new Vector2(Gap + i % Columns * (width + Gap), rect.anchoredPosition.y);
                rect.sizeDelta = new Vector2(width, ButtonHeight);
                slot.Art.rectTransform.sizeDelta = wide ? new Vector2(74, 74) : new Vector2(50, 50);
                slot.Cooldown.rectTransform.sizeDelta = slot.Art.rectTransform.sizeDelta;
                slot.Focus.rectTransform.sizeDelta = new Vector2(width, 3);
                slot.Glow.rectTransform.sizeDelta = new Vector2(width, ButtonHeight);
                slot.Badge.rectTransform.anchoredPosition = wide ? new Vector2(55, -56) : new Vector2(31, -32);
                slot.Name.rectTransform.anchoredPosition = wide ? new Vector2(84, -2) : new Vector2(57, -1);
                slot.Name.rectTransform.sizeDelta = wide ? new Vector2(width - 88, 46) : new Vector2(width - 60, 52);
                slot.Info.rectTransform.anchoredPosition = wide ? new Vector2(84, -46) : new Vector2(2, -53);
                slot.Info.rectTransform.sizeDelta = wide ? new Vector2(width - 88, 27) : new Vector2(width - 4, 26);
                slot.Info.alignment = wide ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            }
        }

        /// <summary>Collects the selected workers and producers, applies B and Esc to the build menu, and picks what the card shows.</summary>
        /// <param name="sim">The running match.</param>
        private CardMode ChooseMode(Simulation sim)
        {
            _workers.Clear();
            _canMove = false;
            foreach (EntityId id in _selection.Selected)
            {
                if (sim.Units.TryGet(id, out Unit unit) && unit.Owner == _commands.LocalPlayer)
                {
                    if (unit.Definition.Economy.CanGather) _workers.Add(unit);
                    if (SelectionController.CanMove(unit)) _canMove = true;
                }
            }
            if (_workers.Count == 0)
            {
                _buildMenuOpen = false;
            }
            else if (GameInput.GetKeyDown(BuildMenuKey))
            {
                _buildMenuOpen = !_buildMenuOpen;
            }
            else if (GameInput.GetKeyDown(KeyCode.Escape))
            {
                _buildMenuOpen = false;
            }
            if (_buildMenuOpen)
            {
                return CardMode.BuildMenu;
            }
            if (FindProducers(sim))
            {
                return CardMode.Producer;
            }
            if (SelectedCaster(sim, AbilityKind.Grounding) || SelectedCaster(sim, AbilityKind.Wave))
            {
                return CardMode.Abilities;
            }
            return _workers.Count > 0 ? CardMode.Workers : _canMove ? CardMode.Abilities : CardMode.Hidden;
        }

        /// <summary>True when the selection holds an own unit with the ability.</summary>
        /// <param name="sim">The running match.</param>
        /// <param name="kind">The ability.</param>
        private bool SelectedCaster(Simulation sim, AbilityKind kind)
        {
            foreach (EntityId id in _selection.Selected)
            {
                if (sim.Units.TryGet(id, out Unit unit) && unit.Owner == _commands.LocalPlayer && AbilityTargeting.Has(unit.Definition, kind))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Fills _producers with the selected own units of one producing definition: the definition of the lowest-ID selected unit that
        /// can produce anything. Returns false when no selected unit can produce.
        /// </summary>
        /// <param name="sim">The running match.</param>
        private bool FindProducers(Simulation sim)
        {
            _producers.Clear();
            foreach (EntityId id in _selection.Selected)
            {
                if (sim.Units.TryGet(id, out Unit unit) && unit.Owner == _commands.LocalPlayer && CanProduce(unit.Definition))
                {
                    _producers.Add(unit);
                }
            }
            if (_producers.Count == 0)
            {
                return false;
            }
            _producers.Sort((a, b) => a.Id.CompareTo(b.Id));
            // The definition shown: the lowest-ID producer's. Other producing definitions in the selection are dropped.
            UnitDefinition shown = _producers[0].Definition;
            _producers.RemoveAll(unit => unit.Definition != shown);
            return true;
        }

        /// <summary>True when units of this definition can train or research anything.</summary>
        /// <param name="definition">A unit definition.</param>
        private static bool CanProduce(UnitDefinition definition)
        {
            return definition.Hq != null || definition.Economy.Trains.Count > 0 || definition.Economy.Researches.Count > 0;
        }

        /// <summary>
        /// Fills _entries for the mode, in data order, at most one per slot: the producer's worker, trains and researches; the local
        /// faction's structures for the build menu; one empty placeholder for the Build button.
        /// </summary>
        /// <param name="sim">The running match.</param>
        /// <param name="player">The local player (its faction).</param>
        private void ListEntries(Simulation sim, Player player)
        {
            _entries.Clear();
            if (_mode == CardMode.Workers)
            {
                _entries.Add("");
                return;
            }
            if (_mode == CardMode.Abilities)
            {
                if (SelectedCaster(sim, AbilityKind.Grounding))
                {
                    _entries.Add(GroundingEntry);
                }
                if (SelectedCaster(sim, AbilityKind.Wave))
                {
                    _entries.Add(WaveEntry);
                }
                return;
            }
            if (_mode == CardMode.BuildMenu)
            {
                if (sim.Content.Factions.TryGetValue(player.FactionId, out FactionDefinition faction))
                {
                    foreach (string id in faction.UnitIds)
                    {
                        if (sim.Content.Units.TryGetValue(id, out UnitDefinition structure) && structure.Economy.FootprintTiles > 0 && structure.Hq == null)
                        {
                            _entries.Add(id);
                        }
                    }
                }
            }
            else
            {
                UnitDefinition definition = _producers[0].Definition;
                if (definition.Hq != null)
                {
                    _entries.Add(definition.Hq.WorkerUnitId);
                }
                _entries.AddRange(definition.Economy.Trains);
                _entries.AddRange(definition.Economy.Researches);
            }
            if (_entries.Count > _slots.Count)
            {
                Debug.LogWarning("[CommandCard] " + _mode + " has " + _entries.Count + " entries; only " + _slots.Count + " slots are shown.");
                _entries.RemoveRange(_slots.Count, _entries.Count - _slots.Count);
            }
        }

        /// <summary>True when the producer can take an order now as far as the UI greys buttons: complete, and Rooted if it is an HQ.</summary>
        /// <param name="producer">A selected producer.</param>
        private static bool IsReadyProducer(Unit producer)
        {
            return !producer.IsUnderConstruction && (producer.Definition.Hq == null || producer.HqState == HqState.Rooted);
        }

        /// <summary>Sets one slot's labels, colours and greyed state from the simulation.</summary>
        /// <param name="sim">The running match.</param>
        /// <param name="player">The local player (stock, research).</param>
        /// <param name="index">Slot index. Range: 0 to the entry count - 1.</param>
        private void DrawSlot(Simulation sim, Player player, int index)
        {
            Slot slot = _slots[index];
            string id = _entries[index];
            if (slot.Entry != id)
            {
                slot.Cooling = null;
                slot.Lit = -10;
                slot.Entry = id;
            }
            float light = HudFeedback.Fade(slot.Lit, slot.Ready ? .52f : .23f);
            if (light > 0)
            {
                Color tint = slot.Ready ? MenuArt.Mint : RosterArt.Accent(player.FactionId);
                tint.a = light * .34f;
                slot.Glow.color = tint;
            }
            slot.Glow.gameObject.SetActive(light > 0);
            string imageId = id == GroundingEntry && player.FactionId == "earth" ? "#gravity" : id;
            bool mobile = id == Advance || id == Stop;
            if (mobile) HudSkin.SetIcon(slot.Art, id == Advance ? HudSkin.Damage : HudSkin.Armour);
            else RosterArt.Bind(slot.Art, imageId);
            slot.Badge.gameObject.SetActive(sim.Content.Researches.ContainsKey(id));
            slot.Focus.color = slot.Key.color = RosterArt.Accent(player.FactionId);
            slot.Focus.gameObject.SetActive(slot.Hint.Active);
            if (_mode != CardMode.Abilities || mobile) slot.Cooldown.fillAmount = 0;
            if (mobile)
            {
                bool advance = id == Advance;
                bool armed = advance && _selection.AttackMoveArmed;
                slot.Button.interactable = true;
                slot.Background.color = armed ? ResearchColor : TrainColor;
                slot.Key.text = advance ? "A" : "S";
                slot.Name.text = advance ? "Attack move" : "Stop";
                slot.Art.color = Color.white;
                slot.Info.color = armed ? MenuArt.Gold : MenuArt.Soft;
                slot.Info.text = advance ? (armed ? "Pick a destination" : "Target ground") : "Immediate";
                if (slot.Hint.Active) _guide.Show(player.FactionId, id, "ORDERS   /   " + slot.Key.text,
                    slot.Name.text, advance ? "Move to a point and engage enemies along the way. Unarmed units move to the destination."
                        : "Stop the selected mobile units at their current positions.",
                    advance ? "Left-click a destination. Esc cancels." : "Applies immediately");
                return;
            }
            // Tick rate for times. Unit: ticks per second. Range: 10 to 60.
            int rate = sim.Clock.TicksPerSecond;
            if (_mode == CardMode.Workers)
            {
                slot.Background.color = TrainColor;
                slot.Button.interactable = true;
                slot.Key.text = BuildMenuKey.ToString();
                slot.Name.text = "Build";
                slot.Art.color = Color.white;
                slot.Info.text = "Structures";
                if (slot.Hint.Active) _guide.Show(player.FactionId, "", "WORKER   /   B", "Build",
                    "Open the structure list. Pick a building and choose a location on the map.", "Esc closes the list");
                slot.Info.color = MenuArt.Soft;
                return;
            }
            if (_mode == CardMode.Abilities)
            {
                AbilityKind kind = id == GroundingEntry ? AbilityKind.Grounding : AbilityKind.Wave;
                // Shortest remaining cooldown among the selected casters of this ability. Unit: ticks. Range: 0 upward.
                int cooldown = int.MaxValue;
                // The ability's display name from the first selected caster's data.
                string abilityName = null;
                UnitDefinition source = null;
                Unit soleCaster = null;
                foreach (EntityId casterId in _selection.Selected)
                {
                    if (sim.Units.TryGet(casterId, out Unit caster) && caster.Owner == _commands.LocalPlayer && AbilityTargeting.Has(caster.Definition, kind))
                    {
                        cooldown = Mathf.Min(cooldown, AbilityTargeting.CooldownTicks(sim, caster, kind));
                        if (abilityName == null)
                        {
                            soleCaster = caster;
                            source = caster.Definition;
                            abilityName = kind == AbilityKind.Grounding ? caster.Definition.GroundingAbility.DisplayName : caster.Definition.Flood.WaveDisplayName;
                        }
                    }
                }
                slot.Background.color = ResearchColor;
                slot.Button.interactable = true;
                // A different selection or a seek must never look like a cooldown ending.
                if (_selection.Selected.Count != 1) soleCaster = null;
                if (soleCaster != null && slot.Cooling == soleCaster && cooldown == 0 && sim.Clock.Tick >= slot.Tick)
                {
                    slot.Ready = true;
                    slot.Lit = Time.unscaledTime;
                    GetComponent<HudFeedback>()?.Play(HudCue.Ready);
                }
                slot.Cooling = cooldown > 0 ? soleCaster : null;
                slot.Tick = sim.Clock.Tick;
                slot.Key.text = SlotKeys[index].ToString();
                slot.Name.text = abilityName;
                slot.Info.text = cooldown == 0 ? "Ready" : HudBuild.Seconds(cooldown, rate);
                int total = kind == AbilityKind.Wave ? sim.Tuning.Flood.WaveCooldownTicks(sim.Clock)
                    : source != null ? sim.Clock.SecondsToTicks(source.GroundingAbility.CooldownSeconds) : 0;
                slot.Cooldown.fillAmount = total > 0 ? Mathf.Clamp01(cooldown / (float)total) : 0;
                if (slot.Hint.Active && source != null) _guide.Ability(sim, source, imageId, abilityName, slot.Info.text);
                slot.Art.color = cooldown > 0 ? MenuArt.Soft : Color.white;
                slot.Info.color = cooldown > 0 ? MenuArt.Gold : MenuArt.Mint;
                return;
            }
            // True when a selected producer can take orders now (always true for the build menu, which has no producer).
            bool anyReady = _mode != CardMode.Producer || _producers.Exists(IsReadyProducer);
            // Why no selected producer can take orders, or null when one can.
            string blocker = anyReady ? null : _producers[0].IsUnderConstruction ? "Under construction" : "Root the HQ first";
            bool interactable;
            string info;
            bool affordable;
            if (sim.Content.Researches.TryGetValue(id, out ResearchDefinition research))
            {
                slot.Background.color = ResearchColor;
                bool done = player.HasResearched(id);
                affordable = player.CanAfford(research.CostCommon, research.CostRare);
                interactable = !done && anyReady;
                info = done ? "Done"
                    : blocker ?? (EconomyRules.IsResearchQueued(sim, _commands.LocalPlayer, id) ? "In progress"
                    : CostText(research.CostCommon, research.CostRare, -1, EconomyRules.QueueEntryTicks(sim, id), rate));
            }
            else if (sim.Content.Units.TryGetValue(id, out UnitDefinition unit))
            {
                slot.Background.color = TrainColor;
                string missing = EconomyRules.FirstMissingRequirement(sim, _commands.LocalPlayer, unit);
                affordable = player.CanAfford(unit.CostCommon, unit.CostRare);
                interactable = missing == null && anyReady;
                info = missing != null ? "Requires " + HudBuild.NameOf(sim, missing)
                    : blocker ?? CostText(unit.CostCommon, unit.CostRare, EconomyRules.SupplyOf(sim, unit), EconomyRules.BuildTicks(sim, unit), rate);
            }
            else
            {
                slot.Background.color = TrainColor;
                affordable = true;
                interactable = false;
                info = "Unknown";
            }
            slot.Button.interactable = interactable;
            slot.Key.text = SlotKeys[index].ToString();
            slot.Name.text = HudBuild.NameOf(sim, id);
            slot.Info.text = info.StartsWith("Requires ") ? "Locked" : info;
            slot.Art.color = !interactable ? new Color32(129, 145, 163, 255)
                : research != null ? new Color32(145, 241, 255, 255) : Color.white;
            if (slot.Hint.Active)
            {
                string action = _mode == CardMode.BuildMenu ? "BUILD" : research != null ? "RESEARCH" : "TRAIN";
                if (!affordable && interactable && info != "In progress") action += "   /   SHORT ON RESOURCES";
                _guide.Order(sim, player.FactionId, id, action, info, interactable, affordable);
            }
            slot.Info.color = interactable && !affordable && info != "In progress" ? UnaffordableColor : MenuArt.Soft;
        }

        /// <summary>The cost line of a button: "50c 1 pop 12s". Omit zero costs.</summary>
        /// <param name="common">Common cost. Unit: resource units. Range: 0 upward.</param>
        /// <param name="rare">Rare cost. Unit: resource units. Range: 0 upward.</param>
        /// <param name="supply">Supply used, or -1 for none. Unit: supply.</param>
        /// <param name="ticks">Time to produce. Unit: ticks. Range: 0 upward.</param>
        /// <param name="rate">Ticks per second.</param>
        private static string CostText(int common, int rare, int supply, int ticks, int rate)
        {
            return common + "c  " + (rare > 0 ? rare + "r  " : "") + (supply > 0 ? supply + " pop  " : "")
                + (ticks / (float)rate).ToString("0.#") + "s";
        }

        /// <summary>
        /// Acts on a slot: opens the build menu (Build button), starts placement (build menu), or sends the train order to the ready producer
        /// with the shortest queue (ties lowest EntityId), or the lowest-ID producer when none is ready.
        /// </summary>
        /// <param name="index">Slot index. Range: 0 to the entry count - 1.</param>
        public void Click(int index)
        {
            if (_commands == null || !_commands.IsReady || index < 0 || index >= _entries.Count)
            {
                return;
            }
            if (_mode == CardMode.Hidden || _commands.Host.IsPlayback) return;
            Acknowledge(index);
            if (_entries[index] == Advance || _entries[index] == Stop)
            {
                if (_placement != null && _placement.IsActive) _placement.Cancel();
                if (_abilities != null && _abilities.IsActive) _abilities.Cancel();
                _selection.MobileOrder(_entries[index] == Advance);
                return;
            }
            if (_mode == CardMode.Workers)
            {
                _buildMenuOpen = true;
                return;
            }
            if (_mode == CardMode.Abilities)
            {
                if (_abilities != null)
                {
                    _abilities.Begin(_entries[index] == GroundingEntry ? AbilityKind.Grounding : AbilityKind.Wave);
                }
                return;
            }
            if (_mode == CardMode.BuildMenu)
            {
                _buildMenuOpen = false;
                if (_placement != null)
                {
                    _placement.Begin(_entries[index]);
                }
                return;
            }
            if (_producers.Count == 0)
            {
                return;
            }
            Unit best = null;
            foreach (Unit producer in _producers)
            {
                // _producers is in ascending ID order, so a strict comparison keeps the lowest ID on a tie.
                if (IsReadyProducer(producer) && (best == null || producer.ProductionQueue.Count < best.ProductionQueue.Count))
                {
                    best = producer;
                }
            }
            if (best == null)
            {
                best = _producers[0];
            }
            _commands.Submit(new TrainUnitCommand(_commands.Tick, _commands.LocalPlayer, _commands.NextSequence(), best.Id, _entries[index]));
        }

        /// <summary>Draws the producer's queue: one icon per entry, the head with its progress, and "Queue n/max".</summary>
        /// <param name="sim">The running match.</param>
        /// <param name="producer">The producer whose queue is shown (the lowest-ID selected one).</param>
        private void DrawQueue(Simulation sim, Unit producer)
        {
            IReadOnlyList<string> queue = producer.ProductionQueue;
            _remaining.text = queue.Count == 0 ? "Empty" :
                HudBuild.Seconds(producer.ProductionTicksRemaining, sim.Clock.TicksPerSecond) + " left";
            if (queue.Count == 0) _progress.rectTransform.sizeDelta = new Vector2(0, 6);
            _queueLabel.text = "Queue " + queue.Count + "/" + sim.Tuning.Economy.MaxQueueLength + (_producers.Count > 1 ? "\n(" + _producers.Count + " selected)" : "");
            for (int i = 0; i < queue.Count; i++)
            {
                QueueIcon icon = i < _queueIcons.Count ? _queueIcons[i] : CreateQueueIcon(i);
                icon.Background.gameObject.SetActive(true);
                string name = HudBuild.NameOf(sim, queue[i]);
                RosterArt.Bind(icon.Art, queue[i]);
                icon.Badge.gameObject.SetActive(sim.Content.Researches.ContainsKey(queue[i]));
                icon.Cancel.gameObject.SetActive(icon.Hint.Active);
                if (icon.Hint.Active)
                {
                    string timing = i == 0 ? HudBuild.Seconds(producer.ProductionTicksRemaining, sim.Clock.TicksPerSecond) + " remaining" : "Waiting";
                    _guide.Show(producer.Definition.FactionId, queue[i], "QUEUE   /   " + (i + 1), name,
                        producer.Definition.DisplayName + "\n" + timing, "Click this entry to cancel");
                }
                // Head progress: 1 - remaining / total ticks of the head entry (unit or research). Unit: fraction. Range: 0 to 1.
                float progress = 0f;
                if (i == 0)
                {
                    int total = Mathf.Max(1, EconomyRules.QueueEntryTicks(sim, queue[0]));
                    progress = Mathf.Clamp01(1f - producer.ProductionTicksRemaining / (float)total);
                }
                if (i == 0) _progress.rectTransform.sizeDelta = new Vector2(progress * 130, 6);
                icon.Progress.sizeDelta = new Vector2((QueueIconSize - 6f) * progress, icon.Progress.sizeDelta.y);
            }
            for (int i = queue.Count; i < _queueIcons.Count; i++)
            {
                _queueIcons[i].Background.gameObject.SetActive(false);
            }
        }

        /// <summary>Creates button slot <paramref name="index"/> (row-major from the top left of the card) with its click handler.</summary>
        /// <param name="index">Slot index. Range: 0 to 7.</param>
        private Slot CreateSlot(int index)
        {
            // Button position from the card's top-left corner. Unit: reference pixels.
            Vector2 position = new Vector2(Gap + (index % Columns) * (ButtonWidth + Gap), -Gap - (index / Columns) * (ButtonHeight + Gap));
            Image background = HudBuild.Image(_card.transform, "Slot " + (index + 1), new Vector2(0f, 1f), position, new Vector2(ButtonWidth, ButtonHeight), TrainColor);
            background.raycastTarget = true;
            Button button = background.gameObject.AddComponent<Button>();
            MenuArt.Style(button);
            button.targetGraphic = background;
            // Captured copy of the index for the click handler.
            int captured = index;
            button.onClick.AddListener(() => Click(captured));
            // Keep the shortcut and the cost legible independently of long unit names.
            RawImage art = MenuArt.Art(background.transform, null, 3, 3, 50, 50, Color.white);
            Image shade = MenuArt.Box(background.transform, 3, 3, 50, 50, new Color(0, .03f, .08f, .76f));
            shade.sprite = HudSkin.Solid;
            shade.type = Image.Type.Filled;
            shade.fillMethod = Image.FillMethod.Radial360;
            shade.fillOrigin = (int)Image.Origin360.Top;
            shade.fillClockwise = false;
            shade.fillAmount = 0;
            Image focus = MenuArt.Box(background.transform, 0, ButtonHeight - 3, ButtonWidth, 3, MenuArt.Gold);
            Image badge = RosterArt.Badge(background.transform, 31, 32);
            MenuArt.Box(background.transform, 0, 0, 20, 21, MenuArt.Ink);
            Text key = MenuArt.Label(background.transform, "", 0, 0, 20, 21, 16, MenuArt.Gold, TextAnchor.MiddleCenter);
            Text name = MenuArt.Label(background.transform, "", 57, 1, 72, 52, 18, MenuArt.Light);
            name.resizeTextMinSize = 11;
            Text info = MenuArt.Label(background.transform, "", 2, 54, 128, 21, 15, MenuArt.Soft, TextAnchor.MiddleCenter, false);
            info.resizeTextMinSize = 10;
            background.gameObject.SetActive(false);
            Image glow = MenuArt.Box(background.transform, 0, 0, ButtonWidth, ButtonHeight, MenuArt.Gold);
            glow.gameObject.SetActive(false);
            return new Slot { Glow = glow, Art = art, Cooldown = shade, Focus = focus, Hint = HudHint.Attach(background, _guide), Badge = badge, Button = button, Background = background, Name = name, Key = key, Info = info };
        }

        /// <summary>Cancels the shown producer's queue entry at a position, naming the ID shown there so a shifted queue is refused, not mis-cancelled.</summary>
        /// <param name="index">Queue position. Range: 0 (head) to the queue length - 1.</param>
        public void CancelEntry(int index)
        {
            if (_commands == null || !_commands.IsReady || _mode != CardMode.Producer || _producers.Count == 0)
            {
                return;
            }
            Unit producer = _producers[0];
            if (_commands.Host.IsPlayback || index < 0 || index >= producer.ProductionQueue.Count)
            {
                return;
            }
            GetComponent<HudFeedback>()?.Play(HudCue.Cancel);
            _commands.Submit(new CancelProductionCommand(_commands.Tick, _commands.LocalPlayer, _commands.NextSequence(), producer.Id, index, producer.ProductionQueue[index]));
        }

        /// <summary>Creates queue icon <paramref name="index"/> to the right of the label and adds it to the pool.</summary>
        /// <param name="index">Queue position. Range: 0 upward; must equal the pool size.</param>
        private QueueIcon CreateQueueIcon(int index)
        {
            // Icon position from the strip's left middle. Unit: reference pixels.
            Vector2 position = new Vector2(120f + (index % 5) * (QueueIconSize + 6f), -Gap - (index / 5) * (QueueIconSize + 6f));
            Image background = HudBuild.Image(_queue.transform, "Queue " + index, MenuArt.Top, position, new Vector2(QueueIconSize, QueueIconSize), TrainColor);
            background.raycastTarget = true;
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            MenuArt.Style(button);
            // Captured copy of the queue position for the click handler.
            int captured = index;
            button.onClick.AddListener(() => CancelEntry(captured));
            RawImage art = MenuArt.Art(background.transform, null, 2, 2, 44, 44, Color.white);
            Image badge = RosterArt.Badge(background.transform, 0, 0);
            Image back = HudBuild.Image(background.transform, "Progress Back", new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(QueueIconSize - 6f, 6f), new Color(0f, 0f, 0f, 0.6f));
            RectTransform progress = HudBuild.Image(back.transform, "Progress", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 6f), new Color(0.95f, 0.8f, 0.3f, 1f)).rectTransform;
            Text cancel = MenuArt.Label(background.transform, "X", 24, 0, 24, 24, 21, MenuArt.Coral, TextAnchor.MiddleCenter);
            cancel.gameObject.AddComponent<Outline>().effectColor = MenuArt.Ink;
            QueueIcon icon = new QueueIcon { Cancel = cancel, Background = background, Art = art, Hint = HudHint.Attach(background, _guide), Badge = badge, Progress = progress, Button = button };
            _queueIcons.Add(icon);
            return icon;
        }
    }
}
