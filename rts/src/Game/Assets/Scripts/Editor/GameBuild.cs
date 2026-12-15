// rts/src/Game/Assets/Scripts/Editor/GameBuild.cs
// One-click player builds (HANDOFF_UNITY.md, web build): menu RTS > Build Windows and RTS > Build WebGL, also callable from batch mode
// (-executeMethod Rts.Game.EditorTools.GameBuild.BuildWindows or .BuildWebGL). Both build the scenes enabled in Build Settings into
// rts/build/player (git-ignored); GameDataPack packs the data first. WebGL: IL2CPP (its only backend), managed stripping Minimal,
// App UI's unlinkable TextMate library left out, Gzip with the decompression fallback so a plain local file server can serve it, page template
// Assets/WebGLTemplates/RTS (full window, fullscreen button). The build summary is logged; a failed build throws, so
// batch mode exits non-zero. Editor only. Part of Rts.Game.Editor.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Rts.Game.EditorTools
{
    /// <summary>Player builds for Windows and the browser.</summary>
    public static class GameBuild
    {
        /// <summary>Menu and batch entry: a 64-bit Windows player in rts/build/player/windows.</summary>
        [MenuItem("RTS/Build Windows")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, Path.Combine(Output("windows"), "RTSGame.exe"));
        }

        /// <summary>Menu and batch entry: a WebGL player in rts/build/player/webgl.</summary>
        [MenuItem("RTS/Build WebGL")]
        public static void BuildWebGL()
        {
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Minimal);
            // com.unity.dt.app-ui (pulled in by the AI Assistant editor package, never used by the game) ships libAppUITextMateLib.a for
            // WebGL, built with another Emscripten: its embind calls do not link. Leave it out (in memory only; the package stays untouched,
            // until the next script reload) and let its now-missing textmate_* functions become stubs, which fail only if ever called.
            foreach (PluginImporter plugin in PluginImporter.GetAllImporters())
            {
                if (plugin.assetPath.EndsWith("/libAppUITextMateLib.a") && plugin.GetCompatibleWithPlatform(BuildTarget.WebGL))
                {
                    plugin.SetIncludeInBuildDelegate(path => false);
                    Debug.Log("[GameBuild] WebGL leaves out " + plugin.assetPath);
                }
            }
            PlayerSettings.WebGL.emscriptenArgs = "-sERROR_ON_UNDEFINED_SYMBOLS=0";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            // Assets/WebGLTemplates/RTS: a full-window canvas (the HUD scales with the window) and a fullscreen button.
            PlayerSettings.WebGL.template = "PROJECT:RTS";
            Build(BuildTarget.WebGL, Output("webgl"));
        }

        /// <summary>The output folder rts/build/player/&lt;name&gt; (rts/build is git-ignored).</summary>
        /// <param name="name">Platform folder name.</param>
        private static string Output(string name)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "build", "player", name));
        }

        /// <summary>Builds the enabled scenes for a target and logs the summary; throws when the build does not succeed.</summary>
        /// <param name="target">Build target.</param>
        /// <param name="location">Player path (executable for Windows, folder for WebGL).</param>
        private static void Build(BuildTarget target, string location)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
            {
                throw new BuildFailedException("GameBuild: no scene is enabled in Build Settings.");
            }
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = location,
                target = target,
                options = BuildOptions.None,
            });
            BuildSummary summary = report.summary;
            Debug.Log("[GameBuild] " + target + " " + summary.result + ": " + summary.totalSize + " bytes, " + summary.totalTime + ", " + summary.totalErrors
                + " errors, " + summary.totalWarnings + " warnings -> " + location);
            if (summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException("GameBuild: " + target + " build " + summary.result);
            }
        }
    }
}
