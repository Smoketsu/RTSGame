// rts/src/Game/Assets/Scripts/Hud/ReplayList.cs
// The replay list (player_interface_2.md UI-15), opened from the main menu: every replay in ReplayFiles.Folder, newest first, read
// when the list opens, eight per page. Each row shows the timestamp or custom file name, map, player names and length (m:ss at the data's tick rate); a
// file that cannot be read shows why and is disabled. Picking a row first builds a ReplayPlayback from it, so a replay recorded with
// other data (content digest), on a map this data lacks or with another hash interval is refused here with the reason, before the
// scene reloads; otherwise MatchLauncher loads a Replay request. Esc or Back closes the list. Part of Rts.Game (presentation only).
using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Text;
using Rts.Game.Bootstrap;
using Rts.Game.Controls;
using Rts.Replay;
using Rts.Sim.Data;
using Rts.Sim.Factions;
using Rts.Sim.Teams;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Lists the replay files and starts playing one.</summary>
    [DisallowMultipleComponent]
    public sealed class ReplayList : MonoBehaviour
    {
        /// <summary>Rows per page.</summary>
        private const int RowsPerPage = 8;

        /// <summary>Filename, map, players and time, from left to right.</summary>
        private readonly Text[,] _cells = new Text[RowsPerPage, 4];
        /// <summary>Icons distinguish playable recordings from errors.</summary>
        private readonly RawImage[] _icons = new RawImage[RowsPerPage];
        /// <summary>Empty-folder explanation, with storage location.</summary>
        private Text _empty;
        /// <summary>Column labels, hidden for an empty folder.</summary>
        private RectTransform _headers;
        /// <summary>Navigation disables itself at the boundaries.</summary>
        private Button _prev, _next;

        /// <summary>One readable or unreadable replay file.</summary>
        private sealed class Entry
        {
            /// <summary>Absolute file path.</summary>
            public string Path;

            /// <summary>Filename, map or error, player list and length.</summary>
            public readonly string[] Cells = new string[4];

            /// <summary>True when the file could be read. Unit: on/off.</summary>
            public bool Readable;
        }

        /// <summary>The panel. Range: non-null after Awake.</summary>
        private GameObject _panel;

        /// <summary>The row buttons, RowsPerPage of them. Range: non-null after Awake.</summary>
        private readonly List<Button> _rows = new List<Button>();

        /// <summary>Page line ("Page 1 / 3") or the empty-folder note. Range: non-null after Awake.</summary>
        private Text _page;

        /// <summary>Status line: a refusal or read error of the picked file. Range: non-null after Awake.</summary>
        private Text _status;

        /// <summary>The files read when the list opened.</summary>
        private readonly List<Entry> _entries = new List<Entry>();

        /// <summary>The page shown. Range: 0 to page count - 1.</summary>
        private int _pageIndex;

        /// <summary>The host (for its data). Range: null until found.</summary>
        private SimulationHost _host;

        /// <summary>True while the list shows; setting it to true reads the folder again. Unit: on/off.</summary>
        public bool Open
        {
            get => _panel != null && _panel.activeSelf;
            set
            {
                if (value)
                {
                    Refresh();
                }
                _panel.SetActive(value);
            }
        }

        /// <summary>Builds the panel, hidden.</summary>
        private void Awake()
        {
            // Same footprint as the skirmish page.
            RectTransform root = MenuArt.Page(transform, "Replay List", "Replays", "Replay");
            _panel = root.gameObject;
            _headers = HudBuild.Rect(root, "Columns", MenuArt.Top, new Vector2(48, -153), new Vector2(1504, 34));
            // These offsets also define the body columns.
            int[] x = { 78, 435, 800, 1320 };
            int[] w = { 330, 338, 490, 156 };
            string[] names = { "RECORDING", "BATTLEFIELD", "PLAYERS", "DURATION" };
            for (int col = 0; col < 4; col++)
                MenuArt.Label(_headers, names[col], x[col], 0, w[col], 34, 18, MenuArt.Gold,
                    col == 3 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            for (int i = 0; i < RowsPerPage; i++)
            {
                // The captured index always addresses a row on the current page.
                int row = i;
                Button button = MenuArt.Action(root, "Row " + i, 48, 200 + i * 70, 1504, 60, "", () => Pick(row));
                _icons[i] = MenuArt.Art(button.transform, "Play", 26, 18, 24, 24, MenuArt.Mint);
                for (int col = 0; col < 4; col++)
                    _cells[i, col] = MenuArt.Label(button.transform, "", x[col], 0, w[col], 60, 22,
                        col == 2 ? MenuArt.Soft : MenuArt.Light, col == 3 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, col != 2);
                _rows.Add(button);
            }
            _empty = MenuArt.Label(root, "", 210, 308, 1180, 260, 27, MenuArt.Soft, TextAnchor.MiddleCenter);
            _page = MenuArt.Label(root, "", 1272, 803, 130, 70, 21, MenuArt.Soft, TextAnchor.MiddleCenter);
            _status = MenuArt.Label(root, "", 270, 793, 835, 92, 19, MenuArt.Coral);
            _prev = MenuArt.Action(root, "Previous", 1120, 804, 144, 68, "Previous", () => Turn(-1), size: 21);
            _next = MenuArt.Action(root, "Next", 1408, 804, 144, 68, "Next", () => Turn(1), size: 21);
            MenuArt.Action(root, "Back", 48, 804, 196, 68, "Back", () => Open = false, "Back");
            _panel.SetActive(false);
        }

        /// <summary>Esc closes the list; it also closes when a match runs.</summary>
        private void Update()
        {
            if (_host == null)
            {
                _host = FindAnyObjectByType<SimulationHost>();
            }
            if (!Open)
            {
                return;
            }
            if (GameInput.GetKeyDown(KeyCode.Escape) || _host == null || !_host.IsIdle)
            {
                Open = false;
            }
        }

        /// <summary>Reads every replay file's header data for its row, and shows the first page.</summary>
        private void Refresh()
        {
            if (_host == null)
            {
                _host = FindAnyObjectByType<SimulationHost>();
            }
            _entries.Clear();
            _pageIndex = 0;
            _status.text = "";
            foreach (string path in ReplayFiles.NewestFirst())
            {
                Entry entry = new Entry { Path = path };
                // Show local recording timestamps in a readable form and keep custom names intact.
                string stem = Path.GetFileNameWithoutExtension(path);
                entry.Cells[0] = DateTime.TryParseExact(stem, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime stamp) ? stamp.ToString("dd MMM yyyy    HH:mm:ss", CultureInfo.InvariantCulture) : stem;
                try
                {
                    ReplayData replay = ReplayReader.Read(File.ReadAllBytes(path), BuiltInMechanics.CreateCodecRegistry());
                    entry.Cells[1] = _host != null && _host.Data != null && _host.Data.Maps.TryGetValue(replay.MapId, out MapDefinition map)
                        ? map.DisplayName : replay.MapId;
                    entry.Cells[2] = Names(replay);
                    entry.Cells[3] = Length(replay);
                    entry.Readable = true;
                }
                catch (Exception exception) when (exception is ReplayException || exception is IOException)
                {
                    entry.Cells[1] = "Unreadable";
                    entry.Cells[2] = exception.Message;
                }
                _entries.Add(entry);
            }
            ShowPage();
        }

        /// <summary>Fills the rows of the current page.</summary>
        private void ShowPage()
        {
            // Pages for the files; at least 1 so an empty folder shows "Page 1 / 1". Range: 1 upward.
            int pages = Math.Max(1, (_entries.Count + RowsPerPage - 1) / RowsPerPage);
            _pageIndex = Mathf.Clamp(_pageIndex, 0, pages - 1);
            for (int i = 0; i < RowsPerPage; i++)
            {
                // Index of this row's file. Range: 0 upward; past the end hides the row.
                int index = _pageIndex * RowsPerPage + i;
                bool used = index < _entries.Count;
                _rows[i].gameObject.SetActive(used);
                if (used)
                {
                    // Refresh every cell so errors do not leak across pages.
                    Entry entry = _entries[index];
                    for (int col = 0; col < 4; col++) _cells[i, col].text = entry.Cells[col] ?? "";
                    _cells[i, 1].color = entry.Readable ? MenuArt.Light : MenuArt.Coral;
                    _icons[i].gameObject.SetActive(entry.Readable);
                    _rows[i].interactable = entry.Readable;
                }
            }
            _prev.interactable = _pageIndex > 0;
            _next.interactable = _pageIndex + 1 < pages;
            _headers.gameObject.SetActive(_entries.Count > 0);
            _page.text = _entries.Count == 0 ? "" : (_pageIndex + 1) + " / " + pages;
            _empty.text = _entries.Count == 0 ? "No replays yet\n\nFinish a match to see it here. Recordings are saved in\n" + ReplayFiles.Folder : "";
            _status.text = _entries.Count == 0 ? "" : "Select a recording to watch it.";
            _status.color = MenuArt.Soft;
        }

        /// <summary>Turns the page.</summary>
        /// <param name="direction">-1 previous, +1 next.</param>
        private void Turn(int direction)
        {
            _pageIndex += direction;
            ShowPage();
        }

        /// <summary>Checks the picked replay against the loaded data and plays it, or shows why it cannot be played.</summary>
        /// <param name="row">Row position in the page. Range: 0 to RowsPerPage - 1.</param>
        private void Pick(int row)
        {
            // Index of the picked file. Range: 0 to file count - 1.
            int index = _pageIndex * RowsPerPage + row;
            if (index >= _entries.Count || _host == null || _host.Data == null)
            {
                return;
            }
            string path = _entries[index].Path;
            try
            {
                ReplayData replay = ReplayReader.Read(File.ReadAllBytes(path), BuiltInMechanics.CreateCodecRegistry());
                // Built only to check the replay against this data; the host builds its own after the reload.
                new ReplayPlayback(replay, _host.Data);
            }
            catch (Exception exception) when (exception is ReplayException || exception is IOException || exception is InvalidOperationException || exception is DataValidationException)
            {
                _status.color = MenuArt.Coral;
                _status.text = "Cannot play: " + exception.Message;
                return;
            }
            MatchLauncher.Load(new MatchRequest { Kind = MatchKind.Replay, ReplayPath = path });
        }

        /// <summary>The replay's player names, comma separated.</summary>
        /// <param name="replay">A read replay.</param>
        private static string Names(ReplayData replay)
        {
            StringBuilder names = new StringBuilder();
            foreach (PlayerSetup player in replay.Players)
            {
                names.Append(names.Length > 0 ? ", " : "").Append(player.DisplayName);
            }
            return names.ToString();
        }

        /// <summary>The replay's length as m:ss at the loaded data's tick rate, or its tick count without data.</summary>
        /// <param name="replay">A read replay.</param>
        private string Length(ReplayData replay)
        {
            if (_host == null || _host.Data == null)
            {
                return replay.TickCount + " ticks";
            }
            return PlaybackBar.Clock(replay.TickCount, _host.Data.CreateMatchSettings(replay.Seed).TicksPerSecond);
        }
    }
}
