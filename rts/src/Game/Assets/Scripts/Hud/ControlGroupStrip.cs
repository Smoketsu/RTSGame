using Rts.Game.Bootstrap;
using Rts.Game.Controls;
using Rts.Game.UnitSelection;
using Rts.Sim.Units;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    // Keep empty groups off the field. Retain the original number even when gaps collapse.
    internal sealed class ControlGroupStrip
    {
        private sealed class Tile
        {
            internal Image Back, Line;
            internal Text Count;
            internal RawImage Art;
            internal int LastCount;
        }

        private readonly Tile[] _tiles = new Tile[10];
        private readonly RectTransform _row;
        private SelectionController _selection;
        private readonly Transform _hud;

        internal ControlGroupStrip(Transform hud)
        {
            _hud = hud;
            _row = HudBuild.Rect(hud, "Control groups", new Vector2(.5f, 0), new Vector2(-32, 250), new Vector2(780, 54));
        }

        private Tile Add(int group)
        {
            Image back = MenuArt.Box(_row, 0, 0, 74, 54, MenuArt.Ink);
            back.raycastTarget = true;
            Button button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            MenuArt.Style(button);
            button.onClick.AddListener(() => Recall(group));
            Transform p = back.transform;
            MenuArt.Label(p, group.ToString(), 48, 2, 22, 22, 19, MenuArt.Gold, TextAnchor.MiddleCenter);
            return new Tile
            {
                Back = back,
                Art = MenuArt.Art(p, null, 3, 3, 44, 44, Color.white),
                Count = MenuArt.Label(p, "", 46, 23, 27, 24, 16, MenuArt.Light, TextAnchor.MiddleCenter),
                Line = MenuArt.Box(p, 0, 50, 74, 4, MenuArt.Mint)
            };
        }

        private void Recall(int group)
        {
            if (_selection == null) return;
            var placement = _hud.GetComponent<BuildPlacement>();
            var ability = _hud.GetComponent<AbilityTargeting>();
            if (placement != null && placement.IsActive) placement.Cancel();
            if (ability != null && ability.IsActive) ability.Cancel();
            _selection.RecallFromHud(group, GameInput.GetKey(KeyCode.LeftShift) || GameInput.GetKey(KeyCode.RightShift));
        }

        internal bool Refresh(LocalCommands commands, SelectionController selection)
        {
            _selection = selection;
            bool visible = selection != null && commands != null && commands.IsReady && !commands.Host.IsPlayback;
            if (!visible) { _row.gameObject.SetActive(false); return false; }
            int shown = 0;
            for (int i = 1; i <= 10; i++)
            {
                int key = i % 10;
                var ids = selection.Group(key);
                int count = 0, selected = 0;
                Unit first = null;
                for (int j = 0; j < ids.Count; j++)
                {
                    if (!commands.Host.Match.Units.TryGet(ids[j], out Unit unit) || unit.Owner != commands.LocalPlayer) continue;
                    if (first == null) first = unit;
                    count++;
                    if (selection.ContainsSelection(unit.Id)) selected++;
                }
                Tile tile = _tiles[key];
                if (first == null)
                {
                    if (tile != null) tile.Back.gameObject.SetActive(false);
                    continue;
                }
                if (tile == null) tile = _tiles[key] = Add(key);
                tile.Back.gameObject.SetActive(true);
                tile.Back.rectTransform.anchoredPosition = new Vector2(78 * shown++, 0);
                RosterArt.Bind(tile.Art, first.Definition.Id);
                if (count != tile.LastCount) tile.Count.text = count > 99 ? "99+" : count.ToString();
                tile.LastCount = count;
                tile.Line.color = selected == count ? MenuArt.Mint : selected > 0 ? MenuArt.Gold : MenuArt.Line;
            }
            _row.gameObject.SetActive(shown > 0);
            return shown > 0;
        }
    }
}
