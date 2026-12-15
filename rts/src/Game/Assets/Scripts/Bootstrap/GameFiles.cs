// rts/src/Game/Assets/Scripts/Bootstrap/GameFiles.cs
// Reads the game's data and campaign files on every platform (HANDOFF_UNITY.md, web build): from disk in the editor and whenever a
// player has no pack, and in a player from the pack the build step writes (Resources/GameData.bytes, Editor/GameDataPack.cs), so a
// WebGL build (no file system) and a desktop build (no manual copy) load the same files synchronously. Pack paths start with
// PackRoot ("pack:/data/...", "pack:/campaign/..."). Each pack entry holds a file's exact bytes and is decoded like File.ReadAllText
// (UTF-8, byte order mark honoured), so the content digest and every state hash match the editor and the harness. Pack layout:
// "RTSPACK1", entry count (int32), then per entry its path (BinaryWriter string) and its bytes (int32 length, bytes). Part of Rts.Game.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Rts.Game.Bootstrap
{
    /// <summary>File access for data, scripts and missions: disk or the build's pack.</summary>
    public static class GameFiles
    {
        /// <summary>Path prefix of files served from the pack.</summary>
        public const string PackRoot = "pack:/";

        /// <summary>Resources name of the pack (without extension).</summary>
        public const string PackResource = "GameData";

        /// <summary>First bytes of a pack file.</summary>
        public const string Magic = "RTSPACK1";

        /// <summary>Pack entries by path ("data/units/skai/fledgling.json"), or null before the first use or when there is no pack.</summary>
        private static SortedDictionary<string, byte[]> _pack;

        /// <summary>True once the pack lookup ran (found or not). Unit: on/off.</summary>
        private static bool _loaded;

        /// <summary>The pack root for one top folder ("data" or "campaign") when a player carries a pack, else null (read the disk).</summary>
        /// <param name="folder">"data" or "campaign".</param>
        public static string PackedRoot(string folder)
        {
#if UNITY_EDITOR
            return null;
#else
            return Pack() != null ? PackRoot + folder : null;
#endif
        }

        /// <summary>True when a path names a pack entry or folder.</summary>
        /// <param name="path">A path from PackedRoot or the disk.</param>
        public static bool IsPacked(string path)
        {
            return path.StartsWith(PackRoot, StringComparison.Ordinal);
        }

        /// <summary>True when the file exists.</summary>
        /// <param name="path">A disk path or a pack path.</param>
        public static bool Exists(string path)
        {
            return IsPacked(path) ? Pack() != null && Pack().ContainsKey(Key(path)) : File.Exists(path);
        }

        /// <summary>A file's text, decoded as File.ReadAllText does. Throws FileNotFoundException when it is missing.</summary>
        /// <param name="path">A disk path or a pack path.</param>
        public static string ReadText(string path)
        {
            if (!IsPacked(path))
            {
                return File.ReadAllText(path);
            }
            if (Pack() == null || !Pack().TryGetValue(Key(path), out byte[] bytes))
            {
                throw new FileNotFoundException("Not in the game data pack: " + path);
            }
            using (StreamReader reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, true))
            {
                return reader.ReadToEnd();
            }
        }

        /// <summary>Every *.json file under a folder, as full paths in ordinal order; empty when the folder does not exist.</summary>
        /// <param name="folder">A disk folder or a pack folder.</param>
        /// <param name="recursive">True to include subfolders.</param>
        public static List<string> JsonFiles(string folder, bool recursive)
        {
            List<string> files = new List<string>();
            if (IsPacked(folder))
            {
                // Entry prefix of the folder, with its trailing slash.
                string prefix = Key(folder).TrimEnd('/') + "/";
                if (Pack() != null)
                {
                    foreach (string key in Pack().Keys)
                    {
                        if (key.StartsWith(prefix, StringComparison.Ordinal) && key.EndsWith(".json", StringComparison.Ordinal)
                            && (recursive || key.IndexOf('/', prefix.Length) < 0))
                        {
                            files.Add(PackRoot + key);
                        }
                    }
                }
            }
            else if (Directory.Exists(folder))
            {
                files.AddRange(Directory.GetFiles(folder, "*.json", recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
            }
            files.Sort(StringComparer.Ordinal);
            return files;
        }

        /// <summary>The pack entry key of a pack path: no prefix, '/' separators, no "./" or doubled slashes.</summary>
        /// <param name="path">A pack path, possibly joined with Path.Combine.</param>
        private static string Key(string path)
        {
            string key = path.Substring(PackRoot.Length).Replace('\\', '/');
            while (key.Contains("//"))
            {
                key = key.Replace("//", "/");
            }
            return key.Replace("/./", "/").TrimStart('/');
        }

        /// <summary>Loads the pack once from Resources; null when the build carries none.</summary>
        private static SortedDictionary<string, byte[]> Pack()
        {
            if (_loaded)
            {
                return _pack;
            }
            _loaded = true;
            TextAsset asset = Resources.Load<TextAsset>(PackResource);
            if (asset == null)
            {
                return null;
            }
            _pack = Read(asset.bytes);
            Resources.UnloadAsset(asset);
            return _pack;
        }

        /// <summary>Parses a pack. Throws InvalidDataException for a file that is not one.</summary>
        /// <param name="bytes">The pack file's bytes.</param>
        public static SortedDictionary<string, byte[]> Read(byte[] bytes)
        {
            SortedDictionary<string, byte[]> entries = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            using (BinaryReader reader = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8))
            {
                if (Encoding.ASCII.GetString(reader.ReadBytes(Magic.Length)) != Magic)
                {
                    throw new InvalidDataException("GameData pack has no " + Magic + " header.");
                }
                // Entries in the pack. Range: 0 upward.
                int count = reader.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    string key = reader.ReadString();
                    entries[key] = reader.ReadBytes(reader.ReadInt32());
                }
            }
            return entries;
        }
    }
}
