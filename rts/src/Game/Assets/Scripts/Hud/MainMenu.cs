// rts/src/Game/Assets/Scripts/Hud/MainMenu.cs
// The main menu (player_interface_2.md UI-13, UI-15), shown while the host is idle and neither the setup screen nor the replay list is
// open: Skirmish opens the setup screen, Tutorial plays the first mission file in <campaign>/missions (ordinal file name order,
// player_interface_3.md UI-16), Replays opens the replay list, Quit stops Play Mode in the editor and quits a player. A start that
// failed (StartError, for example a mission that does not parse) shows under the menu.
// Built from code under the menu canvas. Part of Rts.Game (presentation only).
using System.Collections.Generic;
using System.IO;
using Rts.Game.Bootstrap;
using UnityEngine.UI;
using UnityEngine;

namespace Rts.Game.Hud
{
    /// <summary>The first screen: Skirmish, Tutorial, Replays and Quit.</summary>
    [DisallowMultipleComponent]
    public sealed class MainMenu : MonoBehaviour
    {
        /// <summary>The menu column. Range: non-null after Awake.</summary>
        private GameObject _panel;

        /// <summary>Painting shared by the idle screens, hidden during matches.</summary>
        private RawImage _horizon;

        /// <summary>The setup screen on the same canvas. Range: null until found.</summary>
        private SkirmishSetup _setup;

        /// <summary>The last start error, under the menu. Range: non-null after Awake.</summary>
        private Text _status;

        /// <summary>The replay list on the same canvas. Range: null until found.</summary>
        private ReplayList _replays;

        /// <summary>The host. Range: null until found.</summary>
        private SimulationHost _host;

        /// <summary>Builds the column with its title and buttons.</summary>
        private void Awake()
        {
            _horizon = MenuArt.Horizon(transform);
            // The cliff on the left frames the actions at the reference aspect ratio.
            RectTransform root = HudBuild.Rect(transform, "Main Menu", new Vector2(0, 0.5f), new Vector2(122, 0), new Vector2(600, 770));
            _panel = root.gameObject;
            MenuArt.Art(root, "Solstice", 0, 61, 570, 100, Color.white);
            MenuArt.Box(root, 4, 218, 456, 1, MenuArt.Line);
            MenuArt.Box(root, 4, 217, 78, 3, MenuArt.Gold);
            MenuArt.Action(root, "Skirmish", 4, 276, 456, 86, "Skirmish", OpenSetup, "Battle", true, size: 31);
            MenuArt.Art(root, "Arrow", 406, 306, 26, 26, MenuArt.Ink);
            MenuArt.Action(root, "Tutorial", 4, 378, 456, 80, "Tutorial", StartTutorial, "Book", size: 29);
            MenuArt.Action(root, "Replays", 4, 474, 456, 80, "Replays", OpenReplays, "Replay", size: 29);
#if !UNITY_WEBGL || UNITY_EDITOR
            MenuArt.Action(root, "Quit", 4, 607, 456, 68, "Quit", MatchLauncher.Quit, "Exit", size: 25);
#endif
            _status = MenuArt.Label(root, "", 4, 688, 520, 94, 19, MenuArt.Coral);
            _panel.SetActive(false);
        }

        /// <summary>Shows the column while the host is idle and the setup screen is closed.</summary>
        private void Update()
        {
            if (_host == null)
            {
                _host = FindAnyObjectByType<SimulationHost>();
            }
            if (_setup == null)
            {
                _setup = GetComponent<SkirmishSetup>();
            }
            if (_replays == null)
            {
                _replays = GetComponent<ReplayList>();
            }
            _horizon.gameObject.SetActive(_host != null && _host.IsIdle);
            _panel.SetActive(_host != null && _host.IsIdle && (_setup == null || !_setup.Open) && (_replays == null || !_replays.Open));
            if (_host != null && _host.StartError != null)
            {
                _status.text = _host.StartError;
            }
        }

        /// <summary>Starts the first mission in the campaign's missions folder (open question 1: the first file, no list yet).</summary>
        private void StartTutorial()
        {
            if (_host == null)
            {
                return;
            }
            string folder = Path.Combine(_host.CampaignDirectory, "missions");
            // Mission files in ordinal order, from disk or the build's data pack.
            List<string> files = GameFiles.JsonFiles(folder, false);
            if (files.Count == 0)
            {
                _status.text = "No mission files in " + folder;
                return;
            }
            MatchLauncher.Load(new MatchRequest { Kind = MatchKind.Mission, MissionId = Path.GetFileNameWithoutExtension(files[0]) });
        }

        /// <summary>Opens the replay list (it reads the folder again).</summary>
        private void OpenReplays()
        {
            if (_replays != null)
            {
                _replays.Open = true;
            }
        }

        /// <summary>Opens the setup screen.</summary>
        private void OpenSetup()
        {
            if (_setup != null)
            {
                _setup.Open = true;
            }
        }
    }
}
