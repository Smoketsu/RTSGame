// rts/src/Game/Assets/Scripts/Hud/MessageLine.cs
// The HUD message line, upper right (player_interface.md UI-0): the last few refusals of the local player's commands and the
// notices of each package, each shown for a few seconds. Reads SimulationHost.EventRaised: CommandRejectedEvent whose command the
// local player issued (worded by RejectionTexts), and the notice events of each package (UI-1: own HQ state changes and Last
// Stand, depletion of a field an own worker gathers from; UI-2: units trained by own producers, own research completed; UI-3:
// own build orders cancelled with their refund, own structures placed and completed; UI-4: own wall tiles skipped; UI-5: own
// Downdraft casts with the number of units grounded; I4: own queue entries cancelled with their refund; UI-10: player state changes (surrender, defeat); UI-9: Core capture started, reset, captured, lost, contested and won; UI-8: the local team's cycle pick, cycle warnings and starts; UI-7: the tide turning, own flood water removed, quake paths
// closing or opening, own units relocated). Other HUD code may post with Show. Builds its own uGUI Text under the
// HUD canvas (AutoBootstrap.EnsureHud). Never writes to the simulation. Part of Rts.Game (presentation only).
using System.Collections.Generic;

using Rts.Game.Bootstrap;
using Rts.Sim;
using Rts.Sim.Economy;
using Rts.Sim.Events;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Shows recent local rejections and notices at the upper right of the screen.</summary>
    [DisallowMultipleComponent]
    public sealed class MessageLine : MonoBehaviour
    {
        /// <summary>One line on screen and when it goes away.</summary>
        private struct Entry
        {
            /// <summary>Text shown. Range: non-empty.</summary>
            public string Text;
            public int Icon;
            public float Created;
            public string Portrait;

            /// <summary>Real time at which the line is removed. Unit: seconds of Time.unscaledTime.</summary>
            public float ExpiresAt;
        }

        /// <summary>How long each line stays. Unit: seconds (real time). Range: 0.5 to 20; default 4.</summary>
        [SerializeField, Range(0.5f, 20f)] private float secondsPerMessage = 4f;

        /// <summary>Most lines shown at once; the oldest is dropped first. Unit: lines. Range: 1 to 5; default 4.</summary>
        [SerializeField, Range(1, 5)] private int maxLines = 4;

        /// <summary>Font size of the lines. Unit: reference pixels. Range: 10 to 48; default 22.</summary>
        [SerializeField, Range(10, 48)] private int fontSize = 22;

        /// <summary>Lines currently shown, oldest first. Range: 0 to maxLines entries.</summary>
        private readonly List<Entry> _entries = new List<Entry>();

        private readonly List<(Image Panel, RawImage Icon, Text Label, Image Stripe)> _rows =
            new List<(Image, RawImage, Text, Image)>();
        internal BattleWatch Watch { get; private set; }
        internal int TrayBottom => 124 + _offset + _entries.Count*62;
        private int _offset;
        private bool _playback;
        private int _nextAttack;
        private Rts.Sim.Core.PlayerId _viewer = Rts.Sim.Core.PlayerId.None;
        private Simulation _match;
        private int _lastTick;

        /// <summary>The local command path, for the local player and the host's events. Range: null until found.</summary>
        private LocalCommands _commands;

        /// <summary>True once subscribed to the host's events. Unit: on/off.</summary>
        private bool _subscribed;

        /// <summary>True when the lines changed since the text was last rebuilt. Unit: on/off.</summary>
        private bool _dirty;

        /// <summary>Adds a line, dropping the oldest when the block is full.</summary>
        /// <param name="message">Text to show; null or empty is ignored.</param>
        public void Show(string message) => Notice(message, HudSkin.Alert);

        private void Notice(string message, int icon, string portrait = null)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }
            if (_entries.Count >= maxLines)
            {
                _entries.RemoveAt(0);
            }
            _entries.Add(new Entry { Created = Time.unscaledTime, Text = message, Icon = icon, Portrait = portrait, ExpiresAt = Time.unscaledTime + secondsPerMessage });
            _dirty = true;
        }

        /// <summary>Builds the Text child, anchored upper right.</summary>
        private void Awake()
        {
            Watch = new BattleWatch(transform);
            maxLines = Mathf.Clamp(maxLines, 1, 5);
            for (int i = 0; i < maxLines; i++)
            {
                Image row = HudBuild.Image(transform, "Notification", Vector2.one, new Vector2(-18, -124 - i * 62),
                    new Vector2(394, 56), new Color32(8, 18, 35, 235));
                Image stripe = MenuArt.Box(row.transform, 0, 0, 4, 56, MenuArt.Mint);
                RawImage icon = HudSkin.Icon(row.transform, HudSkin.Alert, 10, 6, 44);
                Text label = MenuArt.Label(row.transform, "", 65, 3, 319, 50, Mathf.Min(fontSize, 19), MenuArt.Light);
                label.resizeTextMinSize = 12;
                _rows.Add((row, icon, label, stripe));
                row.gameObject.SetActive(false);
            }
        }

        /// <summary>Don't carry private alerts through a replay viewer change or rewind.</summary>
        private void RefreshViewer()
        {
            if (_commands == null || !_commands.IsReady) return;
            Simulation sim = _commands.Host.Match;
            Watch.Sync(_commands);
            if (_match != sim || _playback != _commands.Host.IsPlayback || _viewer != _commands.LocalPlayer || sim.Clock.Tick < _lastTick)
            {
                if (_match != null) _entries.Clear();
                _playback = _commands.Host.IsPlayback;
                _match = sim;
                _viewer = _commands.LocalPlayer;
                _nextAttack = 0;
                _dirty = true;
            }
            _lastTick = sim.Clock.Tick;
        }

        // Sound is shared across engagements. A quiet period must never suppress a new location.
        private void AttackSound(int tick, Simulation sim)
        {
            if (tick < _nextAttack) return;
            _nextAttack = tick + sim.Clock.TicksPerSecond * 5;
            Sound(HudCue.Attack);
        }

        private void Sound(HudCue cue)
        {
            if (!_commands.Host.IsPlayback) GetComponent<HudFeedback>()?.Play(cue);
        }

        private void Update()
        {
            if (!_subscribed)
            {
                if (_commands == null)
                {
                    _commands = FindAnyObjectByType<LocalCommands>();
                }
                if (_commands != null && _commands.Host != null)
                {
                    _commands.Host.EventRaised += OnSimEvent;
                    _subscribed = true;
                }
            }
            // Real time now. Unit: seconds.
            RefreshViewer();
            int offset = Watch.Refresh();
            if (offset != _offset) { _dirty = true; _offset = offset; }
            float now = Time.unscaledTime;
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].ExpiresAt <= now)
                {
                    _entries.RemoveAt(i);
                    _dirty = true;
                }
            }
            // Existing rows move with their own timestamps when messages stack.
            for (int i = 0; i < _entries.Count; i++)
            {
                float ease = HudFeedback.Fade(_entries[_entries.Count - 1 - i].Created, .19f);
                if (_dirty || _rows[i].Panel.rectTransform.anchoredPosition.x != -18)
                    _rows[i].Panel.rectTransform.anchoredPosition = new Vector2(-18 - 14 * ease, -124 - _offset - i * 62);
            }
            if (_dirty)
            {
                _dirty = false;
                for (int i = 0; i < _rows.Count; i++)
                {
                    var row = _rows[i];
                    row.Panel.gameObject.SetActive(i < _entries.Count);
                    if (i >= _entries.Count) continue;
                    Entry item = _entries[_entries.Count - 1 - i];
                    row.Label.text = item.Text;
                    if (item.Portrait != null) RosterArt.Bind(row.Icon, item.Portrait);
                    else HudSkin.SetIcon(row.Icon, item.Icon);
                    row.Stripe.color = item.Icon == HudSkin.Alert ? MenuArt.Coral :
                        item.Icon == HudSkin.Core ? MenuArt.Gold : MenuArt.Mint;
                }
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

        /// <summary>Shows refusals of the local player's own commands and the local player's notices; everything else is ignored.</summary>
        /// <param name="simEvent">An event of the tick that just ran.</param>
        private void OnSimEvent(SimEvent simEvent)
        {
            if (!_commands.IsReady)
            {
                return;
            }
            Simulation sim = _commands.Host.Match;
            RefreshViewer();
            if (simEvent is UnitDamagedEvent hit)
            {
                if (hit.Damage <= Rts.Sim.Core.Fix64.Zero || !TryGetOwn(sim, hit.Target, out Unit target)) return;
                if (_playback)
                {
                    if (hit.Tick >= _nextAttack)
                    {
                        _nextAttack = hit.Tick + sim.Clock.TicksPerSecond * 5;
                        Notice(target.Definition.DisplayName + " under attack", HudSkin.Alert);
                    }
                    return;
                }
                Watch.Hit(target);
                AttackSound(hit.Tick, sim);
            }
            else if (simEvent is UnitKilledEvent killed && !_playback && killed.VictimOwner == _viewer)
            {
                Watch.Lost(killed.Victim, killed.VictimOwner);
                AttackSound(killed.Tick, sim);
            }
            else if (simEvent is CommandRejectedEvent rejected)
            {
                if (rejected.Command.Issuer == _commands.LocalPlayer)
                {
                    Sound(HudCue.Denied);
                    Show(RejectionTexts.For(sim, rejected));
                }
            }
            else if (simEvent is HqStateChangedEvent hqChanged)
            {
                if (TryGetOwn(sim, hqChanged.Unit, out Unit hq))
                {
                    Show(hq.Definition.DisplayName + ": " + hqChanged.To);
                }
            }
            else if (simEvent is HqLastStandEvent lastStand)
            {
                if (TryGetOwn(sim, lastStand.Unit, out Unit hq))
                {
                    Show(hq.Definition.DisplayName + ": Last Stand (" + HudBuild.Seconds(lastStand.InvulnerableTicks, sim.Clock.TicksPerSecond) + ")");
                }
            }
            else if (simEvent is UnitTrainedEvent trained)
            {
                if (TryGetOwn(sim, trained.Producer, out Unit _))
                {
                    Sound(HudCue.Complete);
                    Notice(HudBuild.NameOf(sim, trained.DefinitionId) + " ready", HudSkin.Complete, trained.DefinitionId);
                }
            }
            else if (simEvent is ProductionCancelledEvent productionCancelled)
            {
                if (productionCancelled.Owner == _commands.LocalPlayer)
                {
                    Show(HudBuild.NameOf(sim, productionCancelled.DefinitionId) + " cancelled" + RefundText(productionCancelled.RefundCommon, productionCancelled.RefundRare));
                }
            }
            else if (simEvent is ResearchCompletedEvent research)
            {
                // Only the local player's own research is ever shown (research_and_unlocks.md decision 6).
                if (research.Owner == _commands.LocalPlayer)
                {
                    Sound(HudCue.Research);
                    Notice("Research complete: " + HudBuild.NameOf(sim, research.ResearchId), HudSkin.Study);
                }
            }
            else if (simEvent is BuildOrderCancelledEvent cancelled)
            {
                // A replaced order (new_order, also what Stop gives) names no reason, but its refund is still shown: the spec's table calls
                // new_order silent while its UI-3 check expects a refund notice on Stop; showing only the refund satisfies both.
                string reason = RejectionTexts.For(cancelled.Reason);
                string refund = RefundText(cancelled.RefundCommon, cancelled.RefundRare);
                if (cancelled.Owner == _commands.LocalPlayer && (reason != null || refund.Length > 0))
                {
                    Show(HudBuild.NameOf(sim, cancelled.DefinitionId) + " cancelled" + (reason != null ? ": " + reason : "") + refund);
                }
            }
            else if (simEvent is BuildLineTileSkippedEvent skipped)
            {
                // A tile dropped because the worker got a new order is the player's own doing and stays silent.
                string reason = RejectionTexts.For(skipped.Reason);
                if (skipped.Owner == _commands.LocalPlayer && reason != null)
                {
                    Show(HudBuild.NameOf(sim, skipped.DefinitionId) + " tile skipped: " + reason + RefundText(skipped.RefundCommon, skipped.RefundRare));
                }
            }
            else if (simEvent is StructurePlacedEvent placed)
            {
                if (TryGetOwn(sim, placed.Structure, out Unit _))
                {
                    Notice(HudBuild.NameOf(sim, placed.DefinitionId) + " placed", HudSkin.Complete);
                }
            }
            else if (simEvent is StructureCompletedEvent completed)
            {
                if (TryGetOwn(sim, completed.Structure, out Unit _))
                {
                    Sound(HudCue.Complete);
                    Notice(HudBuild.NameOf(sim, completed.DefinitionId) + " complete", HudSkin.Complete, completed.DefinitionId);
                }
            }
            else if (simEvent is GroundingCastEvent grounding)
            {
                if (grounding.Owner == _commands.LocalPlayer)
                {
                    bool gravity = HudSkin.Faction(sim, _commands.LocalPlayer) == "earth";
                    Notice((gravity ? "Gravity Pull: " : "Downdraft: ") + grounding.UnitsGrounded + " grounded",
                        HudSkin.Wind, gravity ? "#gravity" : "#grounding");
                }
            }
            else if (simEvent is PlayerStateChangedEvent playerChanged)
            {
                string name = sim.Players.TryGet(playerChanged.Player, out Rts.Sim.Teams.Player who) ? who.DisplayName : playerChanged.Player.ToString();
                Show(name + ": " + playerChanged.Current + " (" + playerChanged.Cause + ")");
            }
            else if (simEvent is CoreCaptureStartedEvent captureStarted)
            {
                Notice(Capitalised(HudBuild.TeamLabel(sim, LocalTeam(sim), captureStarted.Team)) + " started capturing the Core", HudSkin.Core);
            }
            else if (simEvent is CoreCaptureResetEvent captureReset)
            {
                Notice("Core capture by " + HudBuild.TeamLabel(sim, LocalTeam(sim), captureReset.Team) + " reset (" + captureReset.Reason + ")", HudSkin.Core);
            }
            else if (simEvent is CoreCapturedEvent captured)
            {
                Sound(HudCue.Core);
                Notice(Capitalised(HudBuild.TeamLabel(sim, LocalTeam(sim), captured.Team)) + " captured the Core", HudSkin.Core);
            }
            else if (simEvent is CoreLostEvent coreLost)
            {
                Sound(HudCue.Core);
                Notice(Capitalised(HudBuild.TeamLabel(sim, LocalTeam(sim), coreLost.Team)) + " lost the Core (" + coreLost.Reason + ")", HudSkin.Core);
            }
            else if (simEvent is CoreContestedChangedEvent contested)
            {
                Notice(contested.IsContested ? "The Core is contested" : "The Core is no longer contested", HudSkin.Core);
            }
            else if (simEvent is CoreWinEvent coreWin)
            {
                Notice(Capitalised(HudBuild.TeamLabel(sim, LocalTeam(sim), coreWin.Team)) + " held the Core long enough to win", HudSkin.Core);
            }
            else if (simEvent is CyclePickedEvent picked)
            {
                // Only the local team's pick is shown; an enemy pick stays hidden until the lock (spec section 5, question 5).
                if (picked.Team == sim.Players.TeamOf(_commands.LocalPlayer))
                {
                    Notice("Your team picked " + CycleName(sim, picked.CycleId), HudSkin.Weather(picked.CycleId));
                }
            }
            else if (simEvent is CycleWarningEvent warning)
            {
                Notice("Next cycle: " + CycleName(sim, warning.CycleId) + " in " + HudBuild.Seconds(warning.ShiftTick - sim.Clock.Tick, sim.Clock.TicksPerSecond), HudSkin.Weather(warning.CycleId));
            }
            else if (simEvent is CycleStartedEvent started)
            {
                Sound(HudCue.Cycle);
                Notice("Cycle started: " + CycleName(sim, started.CycleId), HudSkin.Weather(started.CycleId));
            }
            else if (simEvent is TideTurnedEvent tide)
            {
                Notice("The tide turns: " + tide.Phase, HudSkin.Wind);
            }
            else if (simEvent is FloodWaterRemovedEvent floodRemoved)
            {
                if (floodRemoved.Team == sim.Players.TeamOf(_commands.LocalPlayer))
                {
                    Show("Flood water removed (" + floodRemoved.Reason + ")");
                }
            }
            else if (simEvent is QuakePathChangedEvent quake)
            {
                Notice("Quake path " + quake.PathId + (quake.Closed ? " closed" : " opened"), HudSkin.Quake);
            }
            else if (simEvent is UnitRelocatedEvent relocated)
            {
                if (TryGetOwn(sim, relocated.Unit, out Unit moved))
                {
                    Show(moved.Definition.DisplayName + " relocated (" + relocated.Reason + ")");
                }
            }
            else if (simEvent is FieldDepletedEvent depleted)
            {
                if (OwnWorkerGathersFrom(sim, depleted.FieldIndex))
                {
                    Notice("A " + depleted.Resource + " field ran out", HudSkin.Worker);
                }
            }
        }

        /// <summary>" (refund 50c 0r)" for a refund, or empty when nothing was refunded.</summary>
        /// <param name="common">Common refunded. Unit: resource units. Range: 0 upward.</param>
        /// <param name="rare">Rare refunded. Unit: resource units. Range: 0 upward.</param>
        private static string RefundText(int common, int rare)
        {
            return common > 0 || rare > 0 ? " (refund " + common + "c " + rare + "r)" : "";
        }

        /// <summary>The local player's team.</summary>
        /// <param name="sim">The running match.</param>
        private Rts.Sim.Core.TeamId LocalTeam(Simulation sim)
        {
            return sim.Players.TeamOf(_commands.LocalPlayer);
        }

        /// <summary>The text with its first letter in upper case (team labels start sentences).</summary>
        /// <param name="text">Non-empty text.</param>
        private static string Capitalised(string text)
        {
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        /// <summary>The display name of a cycle ID, or the ID when the match has no such cycle.</summary>
        /// <param name="sim">The running match.</param>
        /// <param name="cycleId">A cycle ID.</param>
        private static string CycleName(Simulation sim, string cycleId)
        {
            foreach (Rts.Sim.Data.CycleDefinition cycle in sim.Cycles.Definitions)
            {
                if (cycle.Id == cycleId)
                {
                    return cycle.DisplayName;
                }
            }
            return cycleId;
        }

        /// <summary>Finds a living unit of the local player.</summary>
        /// <param name="sim">The running match.</param>
        /// <param name="id">The unit.</param>
        /// <param name="unit">The unit when it lives and is the local player's; otherwise null.</param>
        private bool TryGetOwn(Simulation sim, Rts.Sim.Core.EntityId id, out Unit unit)
        {
            return sim.Units.TryGet(id, out unit) && unit.Owner == _commands.LocalPlayer;
        }

        /// <summary>
        /// True when a worker of the local player is assigned to the field. shortcut: reads the assignment after the depleting tick, so a
        /// worker the simulation already moved off the field that same tick is missed; upgrade when the event names the gatherers.
        /// </summary>
        /// <param name="sim">The running match.</param>
        /// <param name="fieldIndex">Index of the depleted field. Range: 0 upward.</param>
        private bool OwnWorkerGathersFrom(Simulation sim, int fieldIndex)
        {
            foreach (Unit unit in sim.Units.All)
            {
                if (unit.Owner == _commands.LocalPlayer && unit.GatherState != GatherState.Idle && unit.GatherFieldIndex == fieldIndex)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
