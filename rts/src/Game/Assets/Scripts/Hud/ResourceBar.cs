// rts/src/Game/Assets/Scripts/Hud/ResourceBar.cs
// Viewer-specific stock, supply and time. Income counts delivered resources only, never refunds.
using System.Collections.Generic;
using Rts.Game.Bootstrap;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Data;
using Rts.Sim.Events;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Deposits in the last minute of simulation time. Each viewer gets their own totals.</summary>
    [DisallowMultipleComponent]
    public sealed class ResourceBar : MonoBehaviour
    {
        [SerializeField, Range(12, 40)] private int fontSize = 22;
        private readonly Text[] _values = new Text[4];
        private readonly Text[] _notes = new Text[3];
        private readonly Queue<ResourceDepositedEvent> _window = new Queue<ResourceDepositedEvent>();
        private readonly int[,] _totals = new int[256, 2];
        private Image _trim;
        private LocalCommands _commands;
        private SimulationHost _source;
        private Simulation _match;
        private int _tick = -1;
        private PlayerId _viewer = PlayerId.None;

        private void Awake()
        {
            Image panel = HudBuild.Image(transform, "Resource Bar", Vector2.one, new Vector2(-21, -20),
                new Vector2(493, 82), MenuArt.Ink);
            panel.raycastTarget = true;
            Transform p = panel.transform;
            _trim = HudSkin.Trim(p, 10, 31);
            string[] names = { "COMMON", "RARE", "SUPPLY", "TIME" };
            Color[] tones = { MenuArt.Mint, MenuArt.Gold, MenuArt.Soft, MenuArt.Soft };
            for (int i = 0; i < 4; i++)
            {
                float x = i * 126 + 5;
                if (i > 0) MenuArt.Box(p, x - 6, 12, 1, 58, MenuArt.Line);
                HudSkin.Icon(p, i, x, 24, 34);
                MenuArt.Label(p, names[i], x + 39, 2, 78, 21, 15, tones[i]);
                _values[i] = MenuArt.Label(p, "", x + 38, 22, i == 3 ? 65 : 79, 33, fontSize, MenuArt.Light);
                if (i < 3) _notes[i] = MenuArt.Label(p, "", x + 38, 53, 79, 22, 15, tones[i]);
            }
            MenuArt.Label(p, "MATCH", 422, 53, 65, 22, 14, MenuArt.Soft);
        }

        private void ResetWindow(Simulation match)
        {
            _match = match;
            _tick = -1;
            _window.Clear();
            System.Array.Clear(_totals, 0, _totals.Length);
        }

        private void OnEvent(SimEvent e)
        {
            if (!(e is ResourceDepositedEvent deposit) || _source == null || _source.Match == null) return;
            if (_match != _source.Match || deposit.Tick < _tick) ResetWindow(_source.Match);
            _window.Enqueue(deposit);
            _totals[deposit.Owner.Value, deposit.Resource == ResourceKind.Common ? 0 : 1] += deposit.Amount;
        }

        private void OnDestroy()
        {
            if (_source != null) _source.EventRaised -= OnEvent;
        }

        private void Update()
        {
            if (_commands == null) _commands = FindAnyObjectByType<LocalCommands>();
            if (_commands != null && _source != _commands.Host)
            {
                if (_source != null) _source.EventRaised -= OnEvent;
                _source = _commands.Host;
                if (_source != null) _source.EventRaised += OnEvent;
            }
            if (_commands == null || !_commands.IsReady)
            {
                if (_match != null) ResetWindow(null);
                foreach (Text value in _values) value.text = "";
                foreach (Text note in _notes) note.text = "";
                return;
            }
            Simulation sim = _commands.Host.Match;
            PlayerId viewer = _commands.LocalPlayer;
            int tick = sim.Clock.Tick;
            if (_match != sim || tick < _tick) ResetWindow(sim);
            if (tick == _tick && viewer == _viewer) return;
            if (!sim.Players.TryGet(viewer, out var player))
            {
                foreach (Text value in _values) value.text = "";
                foreach (Text note in _notes) note.text = "";
                return;
            }
            _tick = tick;
            _viewer = viewer;
            HudSkin.Paint(_trim, player.FactionId);
            int rate = sim.Clock.TicksPerSecond;
            while (_window.Count > 0 && _window.Peek().Tick <= tick - rate * 60)
            {
                ResourceDepositedEvent old = _window.Dequeue();
                _totals[old.Owner.Value, old.Resource == ResourceKind.Common ? 0 : 1] -= old.Amount;
            }
            for (int i = 0; i < 2; i++) _notes[i].text = "+" + _totals[viewer.Value, i] + "/min";
            _values[0].text = player.Common.ToString();
            _values[1].text = player.Rare.ToString();
            int free = player.SupplyCap - player.SupplyUsed;
            _values[2].text = player.SupplyUsed + "/" + player.SupplyCap;
            _notes[2].text = free < 0 ? "OVER CAP" : free == 0 ? "FULL" : free + " free";
            _notes[2].color = _values[2].color = free <= 0 ? MenuArt.Coral : free <= 3 ? MenuArt.Gold : MenuArt.Light;
            int seconds = tick / rate;
            _values[3].text = seconds / 60 + ":" + (seconds % 60).ToString("00");
        }
    }
}
