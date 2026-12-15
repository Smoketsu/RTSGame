// rts/src/Game/Assets/Scripts/Hud/ResourceBar.cs
// The HUD resource, supply and clock bar, top right (player_interface.md UI-1): the local player's Common and Rare stock, supply
// used against the cap, and the match time as m:ss from the simulation clock. Read-only: every number is read from the simulation
// each frame, nothing is cached or computed here. Built from code under the HUD canvas (AutoBootstrap.EnsureHud).
// Part of Rts.Game (presentation only).
using Rts.Game.Bootstrap;
using Rts.Sim;
using Rts.Sim.Teams;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Shows the local player's resources, supply and the match time.</summary>
    [DisallowMultipleComponent]
    public sealed class ResourceBar : MonoBehaviour
    {
        /// <summary>Font size of the bar. Unit: reference pixels. Range: 12 to 40; default 22.</summary>
        [SerializeField, Range(12, 40)] private int fontSize = 22;

        /// <summary>The bar's text. Range: non-null after Awake.</summary>
        private readonly Text[] _values = new Text[4];

        /// <summary>The local command path, for the local player and the match. Range: null until found.</summary>
        private LocalCommands _commands;

        /// <summary>Builds the background and the text, anchored top right.</summary>
        private void Awake()
        {
            // Bar size and inset from the top-right corner. Unit: reference pixels.
            Image background = HudBuild.Image(transform, "Resource Bar", new Vector2(1, 1), new Vector2(-12, -10), new Vector2(500, 82), HudBuild.PanelColor);
            background.raycastTarget = true;
            // Same column order for every faction.
            string[] titles = { "COMMON", "RARE", "SUPPLY", "TIME" };
            Color[] tints = { MenuArt.Mint, MenuArt.Gold, MenuArt.Soft, MenuArt.Soft };
            for (int i = 0; i < 4; i++)
            {
                if (i > 0) MenuArt.Box(background.transform, i * 125, 16, 1, 50, MenuArt.Line);
                MenuArt.Label(background.transform, titles[i], i * 125, 9, 125, 23, 15, tints[i], TextAnchor.MiddleCenter);
                _values[i] = MenuArt.Label(background.transform, "", i * 125 + 4, 33, 117, 38, fontSize, MenuArt.Light, TextAnchor.MiddleCenter);
            }
        }

        /// <summary>Refreshes the text from the simulation.</summary>
        private void Update()
        {
            if (_commands == null)
            {
                _commands = FindAnyObjectByType<LocalCommands>();
            }
            if (_commands == null || !_commands.IsReady)
            {
                foreach (Text value in _values) value.text = "";
                return;
            }
            Simulation sim = _commands.Host.Match;
            if (!sim.Players.TryGet(_commands.LocalPlayer, out Player player))
            {
                foreach (Text value in _values) value.text = "";
                return;
            }
            // Whole seconds of match time. Unit: seconds. Range: 0 upward.
            int seconds = sim.Clock.Tick / sim.Clock.TicksPerSecond;
            _values[0].text = player.Common.ToString();
            _values[1].text = player.Rare.ToString();
            _values[2].text = player.SupplyUsed + "/" + player.SupplyCap;
            _values[3].text = (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }
    }
}
