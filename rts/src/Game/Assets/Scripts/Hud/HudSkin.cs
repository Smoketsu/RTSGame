// rts/src/Game/Assets/Scripts/Hud/HudSkin.cs
// Shared atlas lookups and ornamental borders. Decorative graphics never receive pointer input.
using Rts.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Art for the existing runtime canvas. Nine-slicing keeps corners square at variable widths.</summary>
    internal static class HudSkin
    {
        internal const int Common = 0, Rare = 1, Population = 2, Timepiece = 3, Core = 4,
            Quake = 5, Wind = 6, Day = 7, Armour = 8, Speed = 9, Vision = 10, Damage = 11,
            Alert = 12, Study = 13, Worker = 14, Complete = 15;
        private static Texture2D _icons;
        private static Sprite _solid;

        // Unity's filled Image falls back to a plain quad without a source sprite.
        internal static Sprite Solid
        {
            get
            {
                if (_solid == null)
                    _solid = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1),
                        Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, new Vector4(0, 0, 0, 0));
                return _solid;
            }
        }

        private static readonly Sprite[] Frames = new Sprite[4];

        /// <summary>Faction of the current viewer, including changes of replay perspective.</summary>
        internal static string Faction(Simulation sim, Rts.Sim.Core.PlayerId viewer) =>
            sim.Players.TryGet(viewer, out var player) ? player.FactionId : "";

        internal static int Weather(string id) => id switch
        {
            "quake" => Quake, "windstorm" => Wind, "core_surge" => Core, _ => Day
        };

        internal static RawImage Icon(Transform parent, int cell, float x, float y, float size)
        {
            RawImage icon = MenuArt.Art(parent, null, x, y, size, size, Color.white);
            SetIcon(icon, cell);
            return icon;
        }

        internal static void SetIcon(RawImage icon, int cell)
        {
            if (_icons == null) _icons = Resources.Load<Texture2D>("Solstice/HudGlyphs");
            icon.texture = _icons;
            icon.uvRect = new Rect(cell % 4 * .25f + .004f, (3 - cell / 4) * .25f + .004f, .242f, .242f);
        }

        /// <summary>A single sliced mesh behind the content. Bleed and corner length are in canvas pixels.</summary>
        internal static Image Trim(Transform parent, float bleed, float corner)
        {
            Image image = HudBuild.Image(parent, "Faction trim", Vector2.one * .5f, Vector2.zero,
                Vector2.one * (2 * bleed), Color.white);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.transform.SetAsFirstSibling();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 176f / corner;
            Paint(image, "skai");
            return image;
        }

        /// <summary>Keep four reusable sprites for the lifetime of the loaded HUD atlas.</summary>
        internal static void Paint(Image trim, string faction)
        {
            int index = faction switch { "water" => 1, "earth" => 2, "fire" => 3, _ => 0 };
            if (Frames[index] == null)
            {
                Texture2D atlas = Resources.Load<Texture2D>("Solstice/HudFrames");
                if (atlas == null) { trim.color = RosterArt.Panel(faction); return; }
                float side = atlas.width / 2;
                float border = side * .28f;
                Rect rect = new Rect((index % 2) * side + 2, (1 - index / 2) * side + 2, side - 4, side - 4);
                Frames[index] = Sprite.Create(atlas, rect, Vector2.one * .5f, 100, 0,
                    SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            }
            trim.sprite = Frames[index];
        }
    }
}
