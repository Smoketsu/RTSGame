// rts/src/Game/Assets/Scripts/Hud/RosterArt.cs
// Shared HUD portrait lookup. The art is independent of definition order in the catalog.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Maps stable IDs to inset cells on four lazy-loaded portrait sheets.</summary>
    internal static class RosterArt
    {
        private static readonly Dictionary<string, (string Sheet, int Cell)> Cells = new Dictionary<string, (string, int)>();
        private static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();

        static RosterArt()
        {
            Register("skai", "fledgling windrunner talon_archer stormcaller roc_rider thunderhead great_aerie roost windspire perch_tower perch_depot wind_baffle wind_gate storm_spire");
            Register("water", "tender reef_runner spoutling grasper shellback ink_lobber tidecaller leviathan grand_shell tidepool shell_forge coral_turret pearl_depot coral_wall coral_gate reef_workshop");
            Register("earth", "quarrier sentinel bruiser lancer guardian siege_beast titan quarry_hub column_cluster forge_ring shaping_structure resonance_vault gravity_spire stone_wall stone_gate");
            Register("fire", "stoker ember_slinger slagfist skyburner magma_mortar pyroclast caldera slag_pit vent_stack plasma_forge magma_crucible brazier obsidian_wall obsidian_gate");
            Cells["#grounding"] = ("Roster_skai", 14);
            Cells["#gravity"] = ("Roster_earth", 15);
            Cells["#wave"] = ("TidalWave", -1);
            Cells[""] = ("Roster_skai", 15);
        }

        /// <summary>Record the row-major layout once. Plans reuse their unlock portrait with a book badge.</summary>
        private static void Register(string faction, string names)
        {
            int index = 0;
            foreach (string name in names.Split(' '))
            {
                string id = faction + "." + name;
                Cells[id] = ("Roster_" + faction, index++);
                Cells[id + "_plans"] = Cells[id];
            }
        }

        /// <summary>Apply a cell without allocating a sprite or copying pixels. Keep custom content legible.</summary>
        internal static void Bind(RawImage art, string id)
        {
            if (!Cells.TryGetValue(id, out var entry)) entry = ("Book", -1);
            if (!Loaded.TryGetValue(entry.Sheet, out Texture2D sheet) || sheet == null)
            {
                sheet = Resources.Load<Texture2D>("Solstice/" + entry.Sheet);
                Loaded[entry.Sheet] = sheet;
            }
            int i = entry.Cell;
            art.texture = sheet;
            art.uvRect = i < 0 ? new Rect(0, 0, 1, 1)
                : new Rect(i % 4 * .25f + .006f, (3 - i / 4) * .25f + .006f, .238f, .238f);
        }

        /// <summary>Faction accents are paired with text and distinct symbols.</summary>
        internal static Color Accent(string faction) => faction switch
        {
            "skai" => new Color32(255, 214, 82, 255),
            "water" => new Color32(80, 238, 211, 255),
            "fire" => new Color32(255, 139, 76, 255),
            "earth" => new Color32(157, 197, 255, 255),
            _ => MenuArt.Gold
        };

        internal static Color Panel(string faction) => faction switch
        {
            "skai" => new Color32(22, 28, 44, 252),
            "water" => new Color32(7, 39, 48, 252),
            "fire" => new Color32(42, 24, 35, 252),
            "earth" => new Color32(16, 36, 71, 252),
            _ => MenuArt.Ink
        };

        /// <summary>Book tab distinguishes researched plans from a trained unit in the same queue.</summary>
        internal static Image Badge(Transform parent, float x, float y)
        {
            Image badge = MenuArt.Box(parent, x, y, 22, 21, MenuArt.Ink);
            MenuArt.Art(badge.transform, "Book", 2, 2, 18, 17, MenuArt.Mint);
            return badge;
        }
    }
}
