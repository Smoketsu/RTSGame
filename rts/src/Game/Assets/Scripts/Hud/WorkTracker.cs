// Owner-only readout. The three rows and world progress marks share the same job samples.
using System.Collections.Generic;
using Rts.Sim;
using Rts.Sim.Core;
using Rts.Sim.Economy;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    internal enum WorkStage { Walking, Placing, Building, Training, Research, Paused, Waiting }

    internal readonly struct WorkItem
    {
        internal readonly Unit Actor;
        internal readonly string Id;
        internal readonly WorkStage Stage;
        internal readonly int Remaining, Count;
        internal readonly float Progress;

        internal WorkItem(Simulation sim, Unit actor)
        {
            Actor = actor;
            int total;
            if (actor.IsUnderConstruction)
            {
                Id = actor.Definition.Id;
                Remaining = actor.ConstructionTicksRemaining;
                total = EconomyRules.BuildTicks(sim,actor.Definition);
                Stage = WorkStage.Building;
                Count = 1;
            }
            else if (actor.BuildState != BuildOrderState.None)
            {
                Id = actor.BuildDefinitionId;
                Stage = actor.BuildState == BuildOrderState.ToSite ? WorkStage.Walking : WorkStage.Placing;
                total = sim.Tuning.Economy.WorkerPlacementTicks(sim.Clock);
                Remaining = Stage == WorkStage.Walking ? total : actor.BuildTicksRemaining;
                Count = 1+actor.BuildQueue.Count;
            }
            else
            {
                Id = actor.ProductionQueue[0];
                Remaining = actor.ProductionTicksRemaining;
                total = actor.ProductionEntries[0].Ticks;
                Stage = actor.Definition.Hq != null && actor.HqState != HqState.Rooted ? WorkStage.Paused :
                    Remaining == 0 ? WorkStage.Waiting : sim.Content.Researches.ContainsKey(Id) ? WorkStage.Research : WorkStage.Training;
                Count = actor.ProductionQueue.Count;
            }
            Progress = Stage == WorkStage.Walking ? 0 : Mathf.Clamp01(1f-Remaining/(float)Mathf.Max(1,total));
        }

        internal bool Site => Stage == WorkStage.Walking || Stage == WorkStage.Placing;
        internal bool Stopped => Stage == WorkStage.Paused || Stage == WorkStage.Waiting;
        internal Color Tint => Stopped ? MenuArt.Coral : Site || Stage == WorkStage.Building ? MenuArt.Gold : MenuArt.Mint;
        internal string Label
        {
            get
            {
                switch (Stage)
                {
                    case WorkStage.Walking: return "Builder en route";
                    case WorkStage.Placing: return "Preparing site";
                    case WorkStage.Building: return "Building";
                    case WorkStage.Training: return "Training";
                    case WorkStage.Research: return "Researching";
                    case WorkStage.Paused: return "Paused";
                    default: return "Exit blocked";
                }
            }
        }
    }

    internal sealed class WorkTracker
    {
        internal readonly List<WorkItem> Jobs = new List<WorkItem>();
        private sealed class Row
        {
            internal Image Back, Fill;
            internal RawImage Portrait;
            internal Text Title, Note, Time;
            internal string Id;
            internal int Seconds = -1, Count;
            internal WorkStage Stage;
        }
        private readonly Row[] _rows = new Row[3];
        private readonly Image _header;
        private readonly Text _count;
        private int _lastCount = -1;
        private readonly int[] _picks = new int[3];

        internal WorkTracker(Transform root)
        {
            _header = HudBuild.Image(root,"Base activity",MenuArt.Top,new Vector2(18,-18),new Vector2(334,34),HudBuild.PanelColor);
            MenuArt.Label(_header.transform,"BASE ACTIVITY",12,0,196,34,17,MenuArt.Gold);
            _count = MenuArt.Label(_header.transform,"",195,0,126,34,16,MenuArt.Light,TextAnchor.MiddleRight);
            for (int i = 0; i < _rows.Length; i++)
            {
                Image back = HudBuild.Image(root,"Active job",MenuArt.Top,new Vector2(18,-56-68*i),new Vector2(334,64),HudBuild.PanelColor);
                Transform p = back.transform;
                MenuArt.Box(p,66,53,255,5,MenuArt.Tile);
                _rows[i] = new Row {
                    Back=back, Portrait=MenuArt.Art(p,null,6,6,52,52,Color.white),
                    Title=MenuArt.Label(p,"",66,2,190,28,18,MenuArt.Light),
                    Note=MenuArt.Label(p,"",66,27,249,23,15,MenuArt.Soft),
                    Time=MenuArt.Label(p,"",253,2,68,28,17,MenuArt.Light,TextAnchor.MiddleRight),
                    Fill=MenuArt.Box(p,66,53,255,5,MenuArt.Mint)
                };
            }
            Hide();
        }

        internal void Hide()
        {
            _header.gameObject.SetActive(false);
            foreach (Row row in _rows) row.Back.gameObject.SetActive(false);
        }

        internal void Add(Simulation sim, Unit actor)
        {
            if (actor.IsUnderConstruction || actor.BuildState != BuildOrderState.None || actor.ProductionQueue.Count > 0)
                Jobs.Add(new WorkItem(sim,actor));
        }

        internal void Show(Simulation sim)
        {
            if (Jobs.Count == 0) { Hide(); return; }
            _header.gameObject.SetActive(true);
            if (_lastCount != Jobs.Count) _count.text = Jobs.Count + (Jobs.Count == 1 ? " active site" : " active sites");
            _lastCount = Jobs.Count;
            int used = 0;
            // Stalled production first, then construction, then ordinary queues. Keep stable order within each.
            for (int tier = 0; tier < 3 && used < _rows.Length; tier++)
                for (int j = 0; j < Jobs.Count && used < _rows.Length; j++)
                {
                    WorkItem job = Jobs[j];
                    int priority = job.Stopped ? 0 : job.Site || job.Stage == WorkStage.Building ? 1 : 2;
                    if (priority == tier) _picks[used++] = j;
                }
            int rate = sim.Clock.TicksPerSecond;
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                row.Back.gameObject.SetActive(i < used);
                if (i >= used) continue;
                WorkItem job = Jobs[_picks[i]];
                int seconds = (job.Remaining+rate-1)/rate;
                if (row.Id != job.Id || row.Stage != job.Stage || row.Count != job.Count || row.Seconds != seconds)
                {
                    if (row.Id != job.Id) RosterArt.Bind(row.Portrait,job.Id);
                    row.Id = job.Id;
                    row.Stage = job.Stage;
                    row.Count = job.Count;
                    row.Seconds = seconds;
                    row.Title.text = HudBuild.NameOf(sim,job.Id);
                    row.Time.text = job.Stage == WorkStage.Walking || job.Stopped ? "" : seconds+" s";
                    row.Note.text = job.Label + (job.Count > 1 ? "   /   +" + (job.Count-1)+" queued" : "");
                    row.Fill.color = row.Note.color = job.Tint;
                }
                row.Fill.rectTransform.sizeDelta = new Vector2(255*job.Progress,5);
            }
        }
    }
}
