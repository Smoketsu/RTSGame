// rts/src/Game/Assets/Scripts/Hud/SkirmishSetup.cs
// The skirmish setup screen (player_interface_2.md UI-12), shown while the host is idle. The player picks a map, then per slot (one
// per map spawn): Human, AI or Closed, a team, a faction and, for AI slots, an AI profile; and a seed with a "Random" switch. Start
// checks the slots (exactly one Human, at least two open slots on at least two teams), checks the start with
// StandardMatchStart.Commands so its refusal shows here, draws the seed when Random is on (UnityEngine.Random: an input to the match,
// never simulation code) and calls MatchLauncher.Load, which reloads the scene; the host then starts the request. Lists come from
// data in ascending ID order: maps (dataSet.Maps), factions with an HQ, AI profiles that parse and have a plan for the slot's
// faction (listed by ID: gap G2's menu names are not being built). Choices cycle on click. Opened from the main menu; Back or Esc
// returns to it (UI-13). Built from code under the menu canvas.
// Part of Rts.Game (presentation only).
using System;
using System.Collections.Generic;
using Rts.Ai;
using Rts.Game.Bootstrap;
using Rts.Sim.Data;
using Rts.Sim.Factions;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Map, slots and seed for a skirmish against local AI.</summary>
    [DisallowMultipleComponent]
    public sealed class SkirmishSetup : MonoBehaviour
    {
        /// <summary>One slot row's controls.</summary>
        private sealed class Row
        {
            /// <summary>The row's root. Range: non-null.</summary>
            public GameObject Root;

            /// <summary>"Slot N" label. Range: non-null.</summary>
            public Text Label;

            /// <summary>Human / AI / Closed. Range: non-null.</summary>
            public Button Kind;

            /// <summary>Team 1 to the slot count. Range: non-null.</summary>
            public Button Team;

            /// <summary>Faction. Range: non-null.</summary>
            public Button Faction;

            /// <summary>AI profile (AI slots only). Range: non-null.</summary>
            public Button Profile;
        }

        /// <summary>Most slot rows. Unit: slots.</summary>
        private const int MaxSlots = 8;

        /// <summary>Height reserved by one roster row in reference pixels.</summary>
        private const int RowHeight = 64;

        /// <summary>Art atlas order, independent of loaded faction order.</summary>
        private static readonly string[] PortraitIds = { "earth", "fire", "skai", "water" };
        /// <summary>Clickable portraits for the human player.</summary>
        private readonly List<Button> _cards = new List<Button>();
        /// <summary>Numbered markers, one per supported player.</summary>
        private readonly List<Image> _markers = new List<Image>();
        /// <summary>Map overview texture, owned by this screen.</summary>
        private Texture2D _preview;
        /// <summary>Size and number of available starts.</summary>
        private Text _dimensions;
        /// <summary>Portrait strip, hidden for large rosters.</summary>
        private RectTransform _strip;
        /// <summary>Roster block moves up for six or more players.</summary>
        private RectTransform _roster;
        /// <summary>Launch errors remain visible until the next edit.</summary>
        private string _error;

        /// <summary>Rebuild the roster after a setting changes rather than every frame.</summary>
        private bool _dirty = true;
        /// <summary>Local faction introduction for short rosters.</summary>
        private RectTransform _brief;
        /// <summary>Signature mechanic and play tip for the selected faction.</summary>
        private Text _trait, _tip;

        /// <summary>Colour of refusal text. Unit: RGBA, each channel 0 to 1.</summary>
        private static readonly Color ErrorColor = new Color(1f, 0.45f, 0.4f, 1f);

        /// <summary>The panel. Range: non-null after Awake.</summary>
        private RectTransform _panel;

        /// <summary>The map button. Range: non-null after Awake.</summary>
        private Button _mapButton;

        /// <summary>Slot rows, one per possible slot. Range: MaxSlots after Awake.</summary>
        private readonly List<Row> _rows = new List<Row>();

        /// <summary>The seed field. Range: non-null after Awake.</summary>
        private InputField _seedField;

        /// <summary>The Random switch button. Range: non-null after Awake.</summary>
        private Button _randomButton;

        /// <summary>Why Start is disabled or why the last Start failed. Range: non-null after Awake.</summary>
        private Text _status;

        /// <summary>The Start button. Range: non-null after Awake.</summary>
        private Button _start;

        /// <summary>The host whose data the lists come from. Range: null until found.</summary>
        private SimulationHost _host;

        /// <summary>Maps in ascending ID order. Range: filled on first use.</summary>
        private readonly List<MapDefinition> _maps = new List<MapDefinition>();

        /// <summary>Factions with an HQ, ascending ID. Range: filled on first use.</summary>
        private readonly List<FactionDefinition> _factions = new List<FactionDefinition>();

        /// <summary>AI profiles that parsed, by ID in ascending order. Range: filled on first use.</summary>
        private readonly SortedDictionary<string, AiProfile> _profiles = new SortedDictionary<string, AiProfile>(StringComparer.Ordinal);

        /// <summary>Index of the chosen map in _maps. Range: 0 to the map count - 1.</summary>
        private int _mapIndex;

        /// <summary>The slots as chosen, one per spawn of the chosen map.</summary>
        private readonly List<MatchSlot> _slots = new List<MatchSlot>();

        /// <summary>True when a new seed is drawn at Start. Unit: on/off. Default on.</summary>
        private bool _randomSeed = true;

        /// <summary>True once the lists have been read from the data. Unit: on/off.</summary>
        private bool _loaded;

        /// <summary>True while the setup screen is open (opened from the main menu, closed by Back or Esc). Unit: on/off.</summary>
        public bool Open { get; set; }

        /// <summary>Builds the panel and its controls.</summary>
        private void Awake()
        {
            _panel = MenuArt.Page(transform, "Skirmish Setup", "Skirmish", "Battle");
            MenuArt.Label(_panel, "BATTLEFIELD", 48, 152, 190, 32, 18, MenuArt.Gold);
            _dimensions = MenuArt.Label(_panel, "", 225, 152, 239, 32, 18, MenuArt.Soft, TextAnchor.MiddleRight);
            _mapButton = MenuArt.Choice(_panel, "Map", 48, 196, 416, 56, CycleMap);
            _preview = new Texture2D(MapPreview.Side, MapPreview.Side, TextureFormat.RGBA32, false);
            _preview.wrapMode = TextureWrapMode.Clamp;
            MenuArt.Art(_panel, null, 48, 264, 416, 416, Color.white).texture = _preview;
            for (int i = 0; i < MaxSlots; i++)
            {
                // Dark marker with the same slot number as its roster row.
                Image marker = MenuArt.Box(_panel, 0, 0, 34, 34, MenuArt.Ink);
                MenuArt.Label(marker.transform, (i + 1).ToString(), 0, 0, 34, 34, 22, MenuArt.Light, TextAnchor.MiddleCenter);
                marker.gameObject.SetActive(false);
                _markers.Add(marker);
            }
            MenuArt.Label(_panel, "SEED", 48, 697, 64, 52, 17, MenuArt.Soft);
            _seedField = CreateSeedField(new Vector2(114, -697));
            _seedField.onValueChanged.AddListener(_ => Edited());
            _randomButton = MenuArt.Action(_panel, "Random Seed", 295, 697, 169, 52, "", ToggleRandom, size: 19);

            _strip = HudBuild.Rect(_panel, "Your Faction", MenuArt.Top, new Vector2(520, -152), new Vector2(1032, 246));
            MenuArt.Label(_strip, "YOUR FACTION", 0, 0, 400, 32, 18, MenuArt.Gold);
            _roster = HudBuild.Rect(_panel, "Players", MenuArt.Top, new Vector2(520, -408), new Vector2(1032, 548));
            // Identical left edges for the headings and the controls below.
            string[] headers = { "SLOT", "PLAYER", "TEAM", "FACTION", "AI PROFILE" };
            float[] columns = { 0, 71, 265, 441, 711 };
            for (int i = 0; i < headers.Length; i++)
                MenuArt.Label(_roster, headers[i], columns[i], 0, 180, 30, 17, MenuArt.Soft);
            for (int i = 0; i < MaxSlots; i++) _rows.Add(CreateRow(i, columns));
            _brief = HudBuild.Rect(_panel, "Faction brief", MenuArt.Top, new Vector2(520, -646), new Vector2(1032, 106));
            MenuArt.Box(_brief, 0, 0, 1032, 1, MenuArt.Line);
            MenuArt.Art(_brief, "Core", 0, 31, 48, 48, MenuArt.Mint);
            _trait = MenuArt.Label(_brief, "", 70, 14, 948, 41, 25, MenuArt.Mint);
            _tip = MenuArt.Label(_brief, "", 70, 55, 948, 48, 21, MenuArt.Soft, bold: false);
            _status = MenuArt.Label(_panel, "", 282, 801, 900, 72, 20, ErrorColor);
            _start = MenuArt.Action(_panel, "Start", 1248, 804, 304, 68, "Start match", StartMatch, "Play", true, size: 26);
            MenuArt.Action(_panel, "Back", 48, 804, 196, 68, "Back", () => Open = false, "Back");
        }

        /// <summary>Release the single native map texture on scene change.</summary>
        private void OnDestroy()
        {
            if (_preview != null) Destroy(_preview);
        }

        /// <summary>Create one selectable portrait for each known playable faction.</summary>
        private void BuildCards()
        {
            for (int i = 0; i < PortraitIds.Length; i++)
            {
                // Capture the stable ID rather than the sorted list position.
                string id = PortraitIds[i];
                if (!_factions.Exists(f => f.Id == id)) continue;
                // A gold margin and a text check distinguish the human faction.
                Button card = MenuArt.Action(_strip, id, 262 * _cards.Count, 44, 246, 196, "", () => PickFaction(id));
                RawImage art = MenuArt.Art(card.transform, "Factions", 4, 4, 238, 134, Color.white);
                art.uvRect = new Rect(0.002f + (i % 2) * 0.5f, 0.004f + (1 - i / 2) * 0.5f, 0.496f, 0.492f);
                MenuArt.Box(card.transform, 4, 138, 238, 54, MenuArt.Ink);
                MenuArt.Label(card.transform, FactionName(id), 18, 138, 182, 54, 23, MenuArt.Light);
                MenuArt.Art(card.transform, "Tick", 204, 153, 24, 24, MenuArt.Gold);
                _cards.Add(card);
            }
        }

        /// <summary>Apply a portrait choice only when there is one unambiguous human slot.</summary>
        private void PickFaction(string id)
        {
            // All AI choices and team assignments are independent.
            MatchSlot human = HumanSlot();
            if (human == null || human.FactionId == id) return;
            human.FactionId = id;
            human.ProfileId = FirstProfile(id);
            Edited();
        }

        /// <summary>The only local slot, or null while correcting the roster.</summary>
        private MatchSlot HumanSlot()
        {
            // A second human makes the target ambiguous.
            MatchSlot result = null;
            foreach (MatchSlot slot in _slots)
            {
                if (slot.Kind != SlotKind.Human) continue;
                if (result != null) return null;
                result = slot;
            }
            return result;
        }

        /// <summary>Keep the visible panel in sync with the current request.</summary>
        private void Update()
        {
            if (_host == null)
            {
                _host = FindAnyObjectByType<SimulationHost>();
            }
            bool visible = _host != null && _host.IsIdle && Open;
            _panel.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }
            if (Controls.GameInput.GetKeyDown(KeyCode.Escape))
            {
                Open = false;
                return;
            }
            if (!_loaded)
            {
                LoadLists();
            }
            if (_dirty)
            {
                Refresh();
                _dirty = false;
            }
        }

        /// <summary>Retire messages about the old configuration after a player edit.</summary>
        private void Edited()
        {
            _error = null;
            _dirty = true;
        }

        /// <summary>Give the player a practical tip based on the loaded faction mechanic.</summary>
        private void Explain(MatchSlot human)
        {
            // Four or five slots use the tip area. Larger rosters also replace the portraits.
            FactionDefinition faction = human == null ? null : _factions.Find(f => f.Id == human.FactionId);
            _brief.gameObject.SetActive(faction != null && _slots.Count <= 3);
            if (faction == null || _slots.Count > 3) return;
            switch (faction.MechanicId)
            {
                case "momentum":
                    _trait.text = "Momentum";
                    _tip.text = "Keep your riders moving to build speed and damage. Stopping lets the bonus fade.";
                    break;
                case "flooding":
                    _trait.text = "Flooding";
                    _tip.text = "Guide water downhill to open new routes. Your aquatic units heal in friendly water.";
                    break;
                case "tailoring":
                    _trait.text = "Tailoring";
                    _tip.text = "Raise ground to slow enemy advances. Your units resist repeated hits of the same type.";
                    break;
                case "scorching":
                    _trait.text = "Scorching";
                    _tip.text = "Scorch the ground to slow enemies and boil away floodwater.";
                    break;
                default:
                    _brief.gameObject.SetActive(false);
                    break;
            }
        }

        /// <summary>Fills the map, faction and profile lists from the data and makes the default slots.</summary>
        private void LoadLists()
        {
            _loaded = true;
            DataSet data = _host.Data;
            _maps.AddRange(data.Maps.Values);
            foreach (FactionDefinition faction in data.Content.Factions.Values)
            {
                if (faction.HqUnitId != null)
                {
                    _factions.Add(faction);
                }
            }
            _factions.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            foreach (string id in data.AiProfiles.Keys)
            {
                try
                {
                    _profiles.Add(id, AiProfile.FromDataSet(data, id));
                }
                catch (Exception exception)
                {
                    // A profile that does not parse is left out of the lists.
                    Debug.LogWarning("[SkirmishSetup] AI profile " + id + " left out: " + exception.Message);
                }
            }
            BuildCards();
            ResetSlots();
        }

        /// <summary>One slot per spawn of the chosen map: slot 0 Human, the rest AI; team = slot; factions in turn; the Standard-difficulty profile.</summary>
        private void ResetSlots()
        {
            _slots.Clear();
            if (_maps.Count == 0 || _factions.Count == 0)
            {
                return;
            }
            // Refresh the overview only when changing maps.
            MapDefinition map = _maps[_mapIndex];
            int count = Mathf.Min(MaxSlots, map.Spawns.Count);
            MapPreview.Paint(_preview, map);
            _dimensions.text = map.WidthTiles + " × " + map.HeightTiles + "    /    " + count + " slots";
            // Scale and centre the start labels using the same bounds as the relief.
            float zoom = (float)MapPreview.Side / Mathf.Max(map.WidthTiles, map.HeightTiles);
            for (int i = 0; i < _markers.Count; i++)
            {
                _markers[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                float x = (map.Spawns[i].X.ToFloatForPresentation() - map.WidthTiles / 2f) * zoom;
                float y = (map.Spawns[i].Y.ToFloatForPresentation() - map.HeightTiles / 2f) * zoom;
                _markers[i].rectTransform.anchoredPosition = new Vector2(239 + Mathf.Clamp(x, -191, 191), -455 + Mathf.Clamp(y, -191, 191));
            }
            // Eight rows fit above the footer without squeezing the type.
            bool portraits = count <= 5 && _cards.Count > 0;
            _strip.gameObject.SetActive(portraits);
            _roster.anchoredPosition = new Vector2(520, portraits ? -408 : -158);
            Edited();
            for (int i = 0; i < count; i++)
            {
                MatchSlot slot = new MatchSlot { Slot = i, Team = i, FactionId = _factions[i % _factions.Count].Id, Kind = i == 0 ? SlotKind.Human : SlotKind.Ai };
                slot.ProfileId = FirstProfile(slot.FactionId);
                _slots.Add(slot);
            }
        }

        /// <summary>The AI profile IDs with a plan for a faction, ascending ID.</summary>
        /// <param name="factionId">A faction ID.</param>
        private List<string> ProfilesFor(string factionId)
        {
            List<string> ids = new List<string>();
            foreach (KeyValuePair<string, AiProfile> pair in _profiles)
            {
                if (pair.Value.Factions.ContainsKey(factionId))
                {
                    ids.Add(pair.Key);
                }
            }
            return ids;
        }

        /// <summary>The Standard-difficulty AI profile ID for a faction (AiDifficulty, profile key skirmish_difficulty), or null when none has a plan for it; never the first profile by ID, which is a test profile (docs/reports/skirmish_cpu).</summary>
        /// <param name="factionId">A faction ID.</param>
        private string FirstProfile(string factionId)
        {
            return AiDifficulty.ProfileFor(_profiles.Values, AiDifficulty.Standard, factionId);
        }

        /// <summary>Writes every label and enables Start when the slots are valid (else names the reason).</summary>
        private void Refresh()
        {
            if (_maps.Count == 0 || _factions.Count == 0)
            {
                SetLabel(_mapButton, "-");
                _status.text = _host.StartError ?? "No maps or factions in the data.";
                _start.interactable = false;
                return;
            }
            SetLabel(_mapButton, _maps[_mapIndex].DisplayName);
            // Highlight the local player with both colour and a check.
            MatchSlot human = HumanSlot();
            Explain(human);
            foreach (Button card in _cards)
            {
                bool picked = human != null && card.gameObject.name == human.FactionId;
                card.interactable = human != null;
                card.image.color = picked ? MenuArt.Gold : MenuArt.Tile;
                card.transform.Find("Tick").gameObject.SetActive(picked);
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                bool used = i < _slots.Count;
                row.Root.SetActive(used);
                if (!used)
                {
                    continue;
                }
                MatchSlot slot = _slots[i];
                bool open = slot.Kind != SlotKind.Closed;
                row.Label.text = (slot.Slot + 1).ToString("00");
                row.Label.color = slot == human ? MenuArt.Gold : MenuArt.Soft;
                _markers[i].gameObject.SetActive(open);
                _markers[i].GetComponentInChildren<Text>(true).color = row.Label.color;
                SetLabel(row.Kind, slot.Kind == SlotKind.Ai ? "AI" : slot.Kind.ToString());
                row.Team.gameObject.SetActive(open);
                row.Faction.gameObject.SetActive(open);
                row.Profile.gameObject.SetActive(slot.Kind == SlotKind.Ai);
                SetLabel(row.Team, "Team " + (slot.Team + 1));
                SetLabel(row.Faction, FactionName(slot.FactionId));
                if (slot.Kind == SlotKind.Ai)
                {
                    // Keep all test profiles selectable while naming the shipped difficulty.
                    string profile = slot.ProfileId;
                    SetLabel(row.Profile, profile == null ? "Unavailable" :
                        _profiles.TryGetValue(profile, out AiProfile ai) && ai.SkirmishDifficulty == AiDifficulty.Standard ? "Standard" : profile);
                }
            }
            SetLabel(_randomButton, _randomSeed ? "Random: on" : "Random: off");
            _seedField.interactable = !_randomSeed;
            string problem = SlotProblem();
            if (!_randomSeed && (!int.TryParse(_seedField.text, out int value) || value < 0))
                problem = problem ?? "Enter a seed from 0 to 2147483647.";
            _start.interactable = problem == null;
            _status.color = problem == null && _error == null && _host.StartError == null ? MenuArt.Soft : ErrorColor;
            _status.text = problem ?? _error ?? _host.StartError ?? "Click a setting to cycle through its options.";
        }

        /// <summary>Why the slots cannot start, or null when they can.</summary>
        private string SlotProblem()
        {
            int humans = 0;
            int open = 0;
            HashSet<int> teams = new HashSet<int>();
            foreach (MatchSlot slot in _slots)
            {
                if (slot.Kind == SlotKind.Closed)
                {
                    continue;
                }
                open++;
                teams.Add(slot.Team);
                if (slot.Kind == SlotKind.Human)
                {
                    humans++;
                }
                else if (slot.ProfileId == null)
                {
                    return "Slot " + (slot.Slot + 1) + " has no AI profile for its faction.";
                }
            }
            if (humans != 1)
            {
                return "Choose exactly one Human slot.";
            }
            if (open < 2)
            {
                return "Open at least two slots.";
            }
            return teams.Count < 2 ? "Put the open slots on at least two teams." : null;
        }

        /// <summary>Checks the start, draws or reads the seed and loads the match (the scene reloads).</summary>
        private void StartMatch()
        {
            if (SlotProblem() != null)
            {
                return;
            }
            int seed;
            if (_randomSeed)
            {
                seed = UnityEngine.Random.Range(0, int.MaxValue);
                _seedField.text = seed.ToString();
            }
            else if (!int.TryParse(_seedField.text, out seed) || seed < 0)
            {
                _status.text = "The seed must be a whole number from 0 to 2147483647.";
                return;
            }
            MatchRequest request = new MatchRequest { Kind = MatchKind.Skirmish, MapId = _maps[_mapIndex].Id, Seed = seed, RandomSeed = _randomSeed };
            foreach (MatchSlot slot in _slots)
            {
                request.Slots.Add(new MatchSlot { Slot = slot.Slot, Team = slot.Team, FactionId = slot.FactionId, Kind = slot.Kind, ProfileId = slot.Kind == SlotKind.Ai ? slot.ProfileId : null });
            }
            try
            {
                // The same start the host will build; its refusal (no spawn, no HQ, too few worker tiles) blocks Start here.
                StandardMatchStart.Commands(_host.Data, _maps[_mapIndex], SimulationHost.SkirmishPlayers(request));
            }
            catch (InvalidOperationException exception)
            {
                _error = exception.Message;
                _dirty = true;
                Debug.LogWarning("[SkirmishSetup] Start refused: " + exception.Message);
                return;
            }
            MatchLauncher.Load(request);
        }

        /// <summary>Next map; the slots are made again for its spawn count.</summary>
        private void CycleMap()
        {
            if (_maps.Count == 0)
            {
                return;
            }
            _mapIndex = (_mapIndex + 1) % _maps.Count;
            ResetSlots();
        }

        /// <summary>Flips the Random seed switch.</summary>
        private void ToggleRandom()
        {
            Edited();
            _randomSeed = !_randomSeed;
        }

        /// <summary>Creates slot row <paramref name="index"/> with its cycling buttons.</summary>
        /// <param name="index">Row index. Range: 0 to MaxSlots - 1.</param>
        /// <param name="columns">Left edge of each column. Unit: reference pixels.</param>
        private Row CreateRow(int index, float[] columns)
        {
            // Coordinates relative to the right-hand column.
            RectTransform root = HudBuild.Rect(_roster, "Slot Row " + index, MenuArt.Top, new Vector2(0, -40 - index * RowHeight), new Vector2(1032, 54));
            Row row = new Row { Root = root.gameObject };
            row.Label = MenuArt.Label(root, "", columns[0], 0, 60, 54, 24, MenuArt.Gold);
            row.Kind = MenuArt.Choice(root, "Kind", columns[1], 0, 182, 54, () => CycleKind(index));
            row.Team = MenuArt.Choice(root, "Team", columns[2], 0, 164, 54, () => CycleTeam(index));
            row.Faction = MenuArt.Choice(root, "Faction", columns[3], 0, 258, 54, () => CycleFaction(index));
            row.Profile = MenuArt.Choice(root, "Profile", columns[4], 0, 321, 54, () => CycleProfile(index));
            row.Root.SetActive(false);
            return row;
        }

        /// <summary>Human, AI, Closed, Human, ...</summary>
        /// <param name="index">Slot index.</param>
        private void CycleKind(int index)
        {
            Edited();
            MatchSlot slot = _slots[index];
            slot.Kind = slot.Kind == SlotKind.Human ? SlotKind.Ai : slot.Kind == SlotKind.Ai ? SlotKind.Closed : SlotKind.Human;
        }

        /// <summary>Team 1, 2, ... up to the slot count, then 1 again.</summary>
        /// <param name="index">Slot index.</param>
        private void CycleTeam(int index)
        {
            Edited();
            _slots[index].Team = (_slots[index].Team + 1) % _slots.Count;
        }

        /// <summary>Next faction; the AI profile returns to the Standard-difficulty profile for it.</summary>
        /// <param name="index">Slot index.</param>
        private void CycleFaction(int index)
        {
            Edited();
            MatchSlot slot = _slots[index];
            int current = _factions.FindIndex(faction => faction.Id == slot.FactionId);
            slot.FactionId = _factions[(current + 1) % _factions.Count].Id;
            slot.ProfileId = FirstProfile(slot.FactionId);
        }

        /// <summary>Next AI profile with a plan for the slot's faction.</summary>
        /// <param name="index">Slot index.</param>
        private void CycleProfile(int index)
        {
            Edited();
            MatchSlot slot = _slots[index];
            List<string> ids = ProfilesFor(slot.FactionId);
            if (ids.Count == 0)
            {
                return;
            }
            slot.ProfileId = ids[(ids.IndexOf(slot.ProfileId) + 1) % ids.Count];
        }

        /// <summary>A faction's display name, or its ID when the catalog lacks it.</summary>
        /// <param name="factionId">A faction ID.</param>
        private string FactionName(string factionId)
        {
            FactionDefinition faction = _factions.Find(candidate => candidate.Id == factionId);
            return faction != null ? faction.DisplayName : factionId;
        }

        /// <summary>Creates the seed field: a whole-number InputField with a placeholder.</summary>
        /// <param name="position">Offset from the panel's top-left corner. Unit: reference pixels.</param>
        private InputField CreateSeedField(Vector2 position)
        {
            Image background = HudBuild.Image(_panel, "Seed", MenuArt.Top, position, new Vector2(169f, 52f), new Color(0f, 0f, 0f, 0.55f));
            background.raycastTarget = true;
            Text text = HudBuild.Text(background.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(153f, 36f), 20, TextAnchor.MiddleLeft);
            text.supportRichText = false;
            Text placeholder = HudBuild.Text(background.transform, "Placeholder", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(153f, 36f), 20, TextAnchor.MiddleLeft);
            placeholder.text = "0 to 2147483647";
            placeholder.color = new Color(1f, 1f, 1f, 0.35f);
            InputField field = background.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = placeholder;
            field.contentType = InputField.ContentType.IntegerNumber;
            field.characterLimit = 10;
            field.text = "1234";
            return field;
        }

        /// <summary>Sets a button's label text.</summary>
        /// <param name="button">A cycling menu button.</param>
        /// <param name="label">The text.</param>
        private static void SetLabel(Button button, string label)
        {
            button.GetComponentInChildren<Text>(true).text = label;
        }
    }
}
