// rts/src/Game/Assets/Scripts/Editor/GameDataPack.cs
// Build step (HANDOFF_UNITY.md, web build): before every player build, packs every *.json under rts/data and rts/campaign into
// Assets/Resources/GameData.bytes, which GameFiles reads in players, so a build needs no manual copy of the data and works in WebGL.
// Entries are "data/<path>" and "campaign/<path>" with '/' separators and each file's exact bytes (never re-serialised or re-encoded:
// the content digest in every state hash is computed from them). The pack is generated, git-ignored, and also made by the menu item
// RTS > Pack Game Data. Editor only. Part of Rts.Game.Editor.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Rts.Game.Bootstrap;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Rts.Game.EditorTools
{
    /// <summary>Writes the game data pack before each build.</summary>
    public sealed class GameDataPack : IPreprocessBuildWithReport
    {
        /// <summary>Asset path of the generated pack.</summary>
        public const string PackPath = "Assets/Resources/" + GameFiles.PackResource + ".bytes";

        /// <summary>Runs early, before Unity collects Resources.</summary>
        public int callbackOrder => 0;

        /// <summary>Packs the data before a player build.</summary>
        /// <param name="report">The build being prepared (unused).</param>
        public void OnPreprocessBuild(BuildReport report)
        {
            Write();
        }

        /// <summary>Menu entry: writes the pack now and logs its size.</summary>
        [MenuItem("RTS/Pack Game Data")]
        public static void WriteFromMenu()
        {
            Write();
        }

        /// <summary>Writes the pack from rts/data and rts/campaign and imports it. Throws when a folder is missing or holds no file.</summary>
        public static void Write()
        {
            // The rts folder, three levels above Assets (rts/src/Game/Assets).
            string rts = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            SortedDictionary<string, byte[]> entries = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (string folder in new[] { "data", "campaign" })
            {
                string root = Path.Combine(rts, folder);
                string[] files = Directory.Exists(root) ? Directory.GetFiles(root, "*.json", SearchOption.AllDirectories) : new string[0];
                if (files.Length == 0)
                {
                    throw new BuildFailedException("GameDataPack: no .json files under " + root);
                }
                foreach (string file in files)
                {
                    entries[folder + "/" + file.Substring(root.Length + 1).Replace('\\', '/')] = File.ReadAllBytes(file);
                }
            }
            Directory.CreateDirectory(Path.GetDirectoryName(PackPath));
            using (BinaryWriter writer = new BinaryWriter(File.Create(PackPath), Encoding.UTF8))
            {
                writer.Write(Encoding.ASCII.GetBytes(GameFiles.Magic));
                writer.Write(entries.Count);
                foreach (KeyValuePair<string, byte[]> entry in entries)
                {
                    writer.Write(entry.Key);
                    writer.Write(entry.Value.Length);
                    writer.Write(entry.Value);
                }
            }
            AssetDatabase.ImportAsset(PackPath, ImportAssetOptions.ForceUpdate);
            // Read it back so a broken pack fails the build here, not in the player.
            int count = GameFiles.Read(File.ReadAllBytes(PackPath)).Count;
            Debug.Log("[GameDataPack] " + count + " files, " + new FileInfo(PackPath).Length + " bytes -> " + PackPath);
        }
    }
}
