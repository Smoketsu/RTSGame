// rts/src/Game/Assets/Scripts/Hud/MapPreview.cs
// North-up skirmish relief map. A single texture is regenerated only on map changes.
using Rts.Sim.Data;
using UnityEngine;

namespace Rts.Game.Hud
{
    /// <summary>Turns the selected map's immutable terrain into a menu illustration.</summary>
    internal static class MapPreview
    {
        /// <summary>Square preview resolution in texels.</summary>
        internal const int Side = 416;

        /// <summary>Write terrain, resources and the Core into an existing menu texture.</summary>
        internal static void Paint(Texture2D target, MapDefinition map)
        {
            // Uniform scale and offsets keep non-square maps in proportion.
            float zoom = (float)Side / Mathf.Max(map.WidthTiles, map.HeightTiles);
            float left = (Side - map.WidthTiles * zoom) / 2;
            float bottom = (Side - map.HeightTiles * zoom) / 2;
            // One buffer in left-to-right, south-to-north order.
            Color32[] pixels = new Color32[Side * Side];
            for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x++)
            {
                // North is positive Y in both map coordinates and texture storage.
                int tx = Mathf.FloorToInt((x - left) / zoom);
                int ty = Mathf.FloorToInt((y - bottom) / zoom);
                if (tx < 0 || tx >= map.WidthTiles || ty < 0 || ty >= map.HeightTiles) continue;
                // Authored slope and height. Rim light faces northwest.
                int index = ty * map.WidthTiles + tx;
                int level = map.HeightAt(index);
                Color fill = Color.Lerp(new Color32(24, 55, 78, 255), new Color32(134, 196, 166, 255), level / 3f);
                if (map.IsRampAt(index)) fill = new Color32(190, 200, 154, 255);
                else if ((tx > 0 && map.HeightAt(index - 1) < level) || (ty + 1 < map.HeightTiles && map.HeightAt(index + map.WidthTiles) < level))
                    fill = Color.Lerp(fill, Color.white, 0.28f);
                else if ((tx + 1 < map.WidthTiles && map.HeightAt(index + 1) > level) || (ty > 0 && map.HeightAt(index - map.WidthTiles) > level))
                    fill = Color.Lerp(fill, MenuArt.Ink, 0.62f);
                if (x % 52 == 0 || y % 52 == 0) fill = Color.Lerp(fill, Color.white, 0.09f);
                pixels[y * Side + x] = fill;
            }
            foreach (ResourceField field in map.ResourceFields)
            {
                Mark(pixels, left + (field.X + 0.5f) * zoom, bottom + (field.Y + 0.5f) * zoom, 6,
                    field.Kind == ResourceKind.Common ? MenuArt.Mint : MenuArt.Gold);
            }
            if (map.Core != null)
            {
                // Concentric diamonds distinguish the Core from resource fields.
                float x = left + map.Core.Centre.X.ToFloatForPresentation() * zoom;
                float y = bottom + map.Core.Centre.Y.ToFloatForPresentation() * zoom;
                Mark(pixels, x, y, 19, MenuArt.Light);
                Mark(pixels, x, y, 12, MenuArt.Gold);
            }
            target.SetPixels32(pixels);
            target.Apply(false);
        }

        /// <summary>Outlined diamond in preview pixels, clipped at the map edges.</summary>
        private static void Mark(Color32[] pixels, float cx, float cy, int radius, Color color)
        {
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                // Offset from the centre in texels.
                int d = Mathf.Abs(x) + Mathf.Abs(y);
                int u = Mathf.RoundToInt(cx) + x;
                int v = Mathf.RoundToInt(cy) + y;
                if (d <= radius && u >= 0 && u < Side && v >= 0 && v < Side)
                    pixels[v * Side + u] = d > radius - 2 ? MenuArt.Ink : color;
            }
        }
    }
}
