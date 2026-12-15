// rts/src/Game/Assets/Scripts/Hud/GameMenu.cs
// The game menu and match end screen (player_interface.md UI-10, player_interface_2.md UI-13). F10 opens a centred menu with
// Surrender, Restart, Main Menu and Resume; Restart reloads the same request (a new seed when its Random switch was on) and Main Menu
// returns to the main menu, both through MatchLauncher (the replay of the match so far is written when the host is destroyed). Surrender asks
// to confirm, and Yes sends SurrenderCommand(local, local) through LocalCommands. When the match is decided (SimulationHost.Outcome,
// set after the deciding step, when stepping stops and the replay is written) the screen shows Victory if the local team won, Draw
// when nobody is left, else Defeat, with the cause of the last player who left the match, and Restart, Main Menu and Quit. If the
// local player is out but the match goes on, it shows "Defeated" with Keep Watching (hides the screen; orders are then refused by the
// simulation) and Main Menu. Quit stops Play Mode in the editor and quits a player. In a campaign mission (player_interface_3.md UI-16
// section 6) the screen follows host.Mission instead: "Mission complete" when won; when lost, "Out of time", or "Mission failed" with
// the HQ loss, the failed objective's text or the raw reason on the cause line; always with Restart, Main Menu and Quit. A local
// player who is out while the mission still runs (a surrender, when defeat_when does not match it) gets the "Defeated" screen.
// Part of Rts.Game (presentation only).
using Rts.Campaign;
using Rts.Game.Bootstrap;
using Rts.Sim;
using Rts.Sim.Commands;
using Rts.Sim.Events;
using Rts.Sim.Teams;
using Rts.Game.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>F10 menu with surrender, and the victory, defeat or draw screen.</summary>
    [DisallowMultipleComponent]
    public sealed class GameMenu : MonoBehaviour
    {
        /// <summary>Key that opens and closes the menu (player_interface.md key table, placeholder).</summary>
        private const KeyCode MenuKey = KeyCode.F10;

        internal bool BlocksCameraJump => _menu.activeSelf || _confirm.activeSelf || _end.activeSelf;

        /// <summary>The menu panel (Surrender, Resume). Range: non-null after Awake.</summary>
        private GameObject _menu;

        /// <summary>The surrender confirmation panel (Yes, No). Range: non-null after Awake.</summary>
        private GameObject _confirm;

        /// <summary>The end screen panel. Range: non-null after Awake.</summary>
        private GameObject _end;

        /// <summary>End screen title: Victory, Defeat, Draw or Defeated. Range: non-null after Awake.</summary>
        private Text _endTitle;

        /// <summary>Result emblem and accent track the match or mission outcome.</summary>
        private RawImage _sun;

        /// <summary>Victory and defeat use distinct emblems as well as colour.</summary>
        private RawImage _crown, _flag;

        /// <summary>Result seals, shared between match and mission endings.</summary>
        private Texture2D _plainSun, _wreath;
        /// <summary>Match duration, from the simulation clock.</summary>
        private Text _time;

        /// <summary>End screen cause line. Range: non-null after Awake.</summary>
        private Text _endCause;

        /// <summary>Keep Watching button, shown only while the match goes on. Range: non-null after Awake.</summary>
        private Button _keepWatching;

        /// <summary>End screen Restart button (decided matches only). Range: non-null after Awake.</summary>
        private Button _restart;

        /// <summary>End screen Main Menu button. Range: non-null after Awake.</summary>
        private Button _mainMenu;

        /// <summary>End screen Quit button (decided matches only). Range: non-null after Awake.</summary>
        private Button _quit;

        /// <summary>True after Keep Watching, so the "Defeated" screen stays hidden while the match goes on. Unit: on/off.</summary>
        private bool _watching;

        /// <summary>Cause of the last player who left the match ("surrender", "hq_destroyed", ...), or empty. Shown on the end screen.</summary>
        private string _lastCause = "";

        /// <summary>The local command path. Range: null until found.</summary>
        private LocalCommands _commands;

        /// <summary>True once subscribed to the host's events. Unit: on/off.</summary>
        private bool _subscribed;

        /// <summary>Builds the three panels, hidden.</summary>
        private void Awake()
        {
            // Live menu. Opening it does not stop the match clock.
            RectTransform menu = MenuArt.Modal(transform, "Game Menu", 550, 706);
            _menu = menu.gameObject;
            MenuArt.Art(menu, "Sun", 226, 30, 98, 98, MenuArt.Gold);
            MenuArt.Label(menu, "Match menu", 25, 132, 500, 68, 49, MenuArt.Light, TextAnchor.MiddleCenter);
            MenuArt.Label(menu, "The match is still running", 25, 198, 500, 36, 21, MenuArt.Mint, TextAnchor.MiddleCenter, false);
            MenuArt.Action(menu, "Resume", 54, 266, 442, 72, "Resume", () => Show(null), "Play", true, size: 26);
            MenuArt.Action(menu, "Restart", 54, 350, 442, 68, "Restart", Restart, "Replay");
            MenuArt.Action(menu, "Main Menu", 54, 430, 442, 68, "Main menu", () => MatchLauncher.Load(null), "Home");
            HudFeedback feedback = GetComponent<HudFeedback>();
            if (feedback == null) feedback = gameObject.AddComponent<HudFeedback>();
            feedback.AddSettings(menu);
            MenuArt.Action(menu, "Surrender", 54, 604, 442, 64, "Surrender", () => Show(_confirm), "Flag", danger: true);

            // Give both options explicit labels; the safe choice comes first.
            RectTransform confirm = MenuArt.Modal(transform, "Surrender Confirm", 680, 392);
            _confirm = confirm.gameObject;
            MenuArt.Art(confirm, "Flag", 310, 46, 60, 60, MenuArt.Coral);
            MenuArt.Label(confirm, "Surrender?", 40, 118, 600, 68, 51, MenuArt.Light, TextAnchor.MiddleCenter);
            MenuArt.Label(confirm, "You will lose this match.", 40, 189, 600, 44, 24, MenuArt.Soft, TextAnchor.MiddleCenter, false);
            MenuArt.Action(confirm, "No", 54, 272, 276, 70, "Keep playing", () => Show(null));
            MenuArt.Action(confirm, "Yes", 350, 272, 276, 70, "Surrender", Surrender, danger: true);

            // One responsive action row serves the observer, browser and desktop variants.
            RectTransform end = MenuArt.Modal(transform, "Match End", 860, 554);
            _end = end.gameObject;
            _sun = MenuArt.Art(end, "Sun", 337, 32, 186, 186, MenuArt.Gold);
            _plainSun = (Texture2D)_sun.texture;
            _wreath = Resources.Load<Texture2D>("Solstice/Wreath");
            _crown = MenuArt.Art(end, "Crown", 391, 86, 78, 78, MenuArt.Gold);
            _flag = MenuArt.Art(end, "Flag", 392, 87, 76, 76, MenuArt.Coral);
            _endTitle = MenuArt.Label(end, "", 36, 213, 788, 96, 72, MenuArt.Light, TextAnchor.MiddleCenter);
            _endCause = MenuArt.Label(end, "", 50, 308, 760, 62, 24, MenuArt.Soft, TextAnchor.MiddleCenter, false);
            _time = MenuArt.Label(end, "", 50, 376, 760, 40, 21, MenuArt.Gold, TextAnchor.MiddleCenter);
            _keepWatching = MenuArt.Action(end, "Keep Watching", 183, 444, 238, 66, "Keep watching", () => _watching = true, primary: true);
            _restart = MenuArt.Action(end, "Restart", 55, 444, 238, 66, "Restart", Restart, primary: true);
            _mainMenu = MenuArt.Action(end, "Main Menu", 311, 444, 238, 66, "Main menu", () => MatchLauncher.Load(null));
            _quit = MenuArt.Action(end, "Quit", 567, 444, 238, 66, "Quit", MatchLauncher.Quit);

            Show(null);
            _end.SetActive(false);
        }

        /// <summary>Handles F10 and keeps the end screen in step with the match.</summary>
        private void Update()
        {
            if (_commands == null)
            {
                _commands = FindAnyObjectByType<LocalCommands>();
            }
            if (_commands == null || !_commands.IsReady || _commands.Host.IsPlayback)
            {
                // A replay has its own playback bar (Main Menu) and no surrender or end screen.
                return;
            }
            if (!_subscribed)
            {
                _commands.Host.EventRaised += OnSimEvent;
                _subscribed = true;
            }
            Simulation sim = _commands.Host.Match;
            MatchOutcome outcome = _commands.Host.Outcome;
            // The mission, if one runs; its own status ends the match (outcome stays null in a mission).
            MissionRunner mission = _commands.Host.Mission;
            bool missionOver = mission != null && mission.Status != MissionStatus.Running;
            bool localOut = sim.Players.TryGet(_commands.LocalPlayer, out Player player) && !player.IsInMatch;
            // Out but the match (or mission) goes on: "Defeated". A surrender does not end tutorial_01, whose defeat_when asks for "defeated".
            bool showEnd = outcome != null || missionOver || (localOut && !_watching);
            _end.SetActive(showEnd);
            if (showEnd)
            {
                _end.transform.SetAsLastSibling();
                Show(null);
                if (missionOver)
                {
                    ShowMissionEnd(mission);
                }
                else if (outcome != null)
                {
                    _endTitle.text = outcome.IsDraw ? "Draw" : outcome.Winner == sim.Players.TeamOf(_commands.LocalPlayer) ? "Victory" : "Defeat";
                }
                else
                {
                    _endTitle.text = "Defeated";
                }
                if (!missionOver)
                {
                    _endCause.text = outcome == null ? "The match is still in progress." :
                        _lastCause == "hq_destroyed" ? "Headquarters destroyed" : _lastCause == "surrender" ? "Surrender" : _lastCause.Replace('_', ' ');
                }
                // Decided: Restart, Main Menu, Quit. Out but the match goes on: Keep Watching, Main Menu.
                bool decided = outcome != null || missionOver;
                _keepWatching.gameObject.SetActive(!decided);
                _restart.gameObject.SetActive(decided);
                // Keep Watching and browser matches have two actions instead of three.
                bool three = decided && Application.platform != RuntimePlatform.WebGLPlayer;
                _quit.gameObject.SetActive(three);
                ((RectTransform)_restart.transform).anchoredPosition = new Vector2(three ? 55 : 183, -444);
                ((RectTransform)_mainMenu.transform).anchoredPosition = new Vector2(three ? 311 : 439, -444);
                bool won = missionOver ? mission.Status == MissionStatus.Won :
                    outcome != null && !outcome.IsDraw && outcome.Winner == sim.Players.TeamOf(_commands.LocalPlayer);
                // Emblems are separate textures so each loads once at menu construction.
                bool draw = !missionOver && outcome != null && outcome.IsDraw;
                _sun.texture = draw ? _plainSun : _wreath;
                _crown.gameObject.SetActive(won);
                _flag.gameObject.SetActive(!won && !draw);
                _sun.color = won ? MenuArt.Gold : draw ? MenuArt.Soft : MenuArt.Coral;
                _time.color = _sun.color;
                _time.text = "MATCH TIME    " + PlaybackBar.Clock(sim.Clock.Tick, sim.Clock.TicksPerSecond);
                return;
            }
            if (GameInput.GetKeyDown(MenuKey))
            {
                Show(_menu.activeSelf || _confirm.activeSelf ? null : _menu);
            }
        }

        /// <summary>Fills the end screen for a finished mission from its status and end reason (player_interface_3.md section 6).</summary>
        /// <param name="mission">A mission that is won or lost.</param>
        private void ShowMissionEnd(MissionRunner mission)
        {
            // Prefix of the end reason when an objective's fail condition ended the mission; the objective ID follows it.
            const string objectiveFailed = "objective_failed:";
            string reason = mission.EndReason;
            // Index of the failed objective for an objective_failed reason, else -1.
            int failed = reason.StartsWith(objectiveFailed) ? mission.Mission.IndexOfObjective(reason.Substring(objectiveFailed.Length)) : -1;
            _endCause.text = "";
            if (mission.Status == MissionStatus.Won)
            {
                _endTitle.text = "Mission complete";
            }
            else if (reason == "timeout")
            {
                _endTitle.text = "Out of time";
            }
            else
            {
                // The title stays short at its large size; the detail goes on the cause line.
                _endTitle.text = "Mission failed";
                _endCause.text = reason == "defeat" ? "Your HQ was lost" : failed >= 0 ? mission.Mission.Objectives[failed].Text : "(" + reason + ")";
            }
        }

        /// <summary>Unsubscribes from the host.</summary>
        private void OnDestroy()
        {
            if (_subscribed && _commands != null && _commands.Host != null)
            {
                _commands.Host.EventRaised -= OnSimEvent;
            }
        }

        /// <summary>Remembers the cause of each player who leaves the match, for the end screen.</summary>
        /// <param name="simEvent">An event of the tick that just ran.</param>
        private void OnSimEvent(SimEvent simEvent)
        {
            if (simEvent is PlayerStateChangedEvent changed && !PlayerStateRules.IsInMatch(changed.Current))
            {
                _lastCause = changed.Cause;
            }
        }

        /// <summary>Shows one of the menu panels (or none).</summary>
        /// <param name="panel">The menu or the confirmation panel, or null to close both.</param>
        private void Show(GameObject panel)
        {
            if (panel != null) panel.transform.SetAsLastSibling();
            _menu.SetActive(panel == _menu);
            _confirm.SetActive(panel == _confirm);
        }

        /// <summary>Sends the local player's surrender and closes the menu.</summary>
        private void Surrender()
        {
            Show(null);
            if (_commands != null && _commands.IsReady)
            {
                _commands.Submit(new SurrenderCommand(_commands.Tick, _commands.LocalPlayer, _commands.NextSequence(), _commands.LocalPlayer));
            }
        }

        /// <summary>Restarts the match from the same request (a new seed when its Random switch was on); the scene reloads.</summary>
        private void Restart()
        {
            if (_commands != null && _commands.Host != null && _commands.Host.CurrentRequest != null)
            {
                MatchLauncher.Load(MatchLauncher.RestartOf(_commands.Host.CurrentRequest));
            }
        }
    }
}
