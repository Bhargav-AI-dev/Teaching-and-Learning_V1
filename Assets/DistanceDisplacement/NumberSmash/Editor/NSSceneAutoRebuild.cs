using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>
    /// Makes a stale Number Smash scene impossible to play by accident. The builder stamps NSSceneVersion (code constant +
    /// a hash of the builder sources) into Distance_And_Displacement.unity. Before Play (ExitingEditMode) and when that scene
    /// is opened, the stamp is read straight from the scene file; if it is missing or different, Play is cancelled, the
    /// user's open scenes are saved, the scene is rebuilt, the scene setup is restored and Play is started again. A failed
    /// build is logged as an error and Play stays cancelled. Never runs in batchmode (tests and command-line builds).
    /// </summary>
    [InitializeOnLoad]
    public static class NSSceneAutoRebuild
    {
        static bool busy;

        /// <summary>
        /// Hash of the builder sources as they were when this code was COMPILED (captured at domain load). Using the files on
        /// disk instead would let an edit that is not compiled yet be stamped by the old builder code.
        /// </summary>
        public static string LoadedSourceHash { get; private set; }

        static NSSceneAutoRebuild()
        {
            LoadedSourceHash = ComputeSourceHash();   // body runs after every static field initializer
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            // after a script reload (e.g. new builder code) the lesson scene may already be open and stale
            EditorApplication.delayCall += CheckOpenScene;
        }

        static void CheckOpenScene()
        {
            if (busy || Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).path != NSSceneBuilder.ScenePath) continue;
                string reason = StaleReason();
                if (reason == null) return;
                Debug.LogWarning("[Number Smash] The open Distance_And_Displacement scene is out of date (" + reason + "). Rebuilding it now...");
                RebuildKeepingSetup(false, reason);
                return;
            }
        }

        // ------------------------------------------------------------------ staleness
        static readonly string[] SourceFiles =
        {
            NSSceneBuilder.Root + "/Runtime/Track/NSTrackGeometry.cs",
            NSSceneBuilder.Root + "/Runtime/Core/NSSceneVersion.cs",
        };

        /// <summary>Hash of every file that shapes the generated scene (builder partials, mesh factory, track geometry).</summary>
        public static string ComputeSourceHash()
        {
            var files = new System.Collections.Generic.List<string>();
            string editorDir = NSSceneBuilder.Root + "/Editor";
            if (Directory.Exists(editorDir))
            {
                files.AddRange(Directory.GetFiles(editorDir, "NSSceneBuilder*.cs"));
                files.AddRange(Directory.GetFiles(editorDir, "NSMeshFactory*.cs"));
            }
            files.AddRange(SourceFiles);
            files.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder();
            foreach (var f in files)
            {
                if (!File.Exists(f)) continue;
                sb.Append(Path.GetFileName(f)).Append('\n');
                sb.Append(File.ReadAllText(f).Replace("\r", ""));
            }
            using (var md5 = MD5.Create())
            {
                var bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                var hex = new StringBuilder();
                for (int i = 0; i < 8; i++) hex.Append(bytes[i].ToString("x2"));
                return hex.ToString();
            }
        }

        /// <summary>Reads the stamp from the scene FILE (no scene load). Returns a reason when stale, null when current.</summary>
        public static string StaleReason()
        {
            string path = NSSceneBuilder.ScenePath;
            if (!File.Exists(path)) return "scene file missing";
            string text = File.ReadAllText(path);
            var v = Regex.Match(text, @"builtVersion: (\d+)");
            if (!v.Success) return "no NSSceneVersion stamp (built before stamping existed)";
            int built = int.Parse(v.Groups[1].Value);
            if (built != NSSceneVersion.Current) return "scene built with v" + built + ", code is v" + NSSceneVersion.Current;
            var h = Regex.Match(text, @"sourceHash: (\w+)");
            string now = LoadedSourceHash;
            if (!h.Success || h.Groups[1].Value != now) return "builder sources changed since the last build";
            return null;
        }

        // ------------------------------------------------------------------ hooks
        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode || busy || Application.isBatchMode) return;
            if (!PlayWouldUseScene()) return;
            string reason = StaleReason();
            if (reason == null) return;
            EditorApplication.isPlaying = false;   // cancel this Play; rebuild first, then start Play again
            Debug.LogWarning("[Number Smash] Distance_And_Displacement is out of date (" + reason + "). Rebuilding before Play...");
            EditorApplication.delayCall += () => RebuildKeepingSetup(true, reason);
        }

        static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (busy || Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (scene.path != NSSceneBuilder.ScenePath) return;
            string reason = StaleReason();
            if (reason == null) return;
            Debug.LogWarning("[Number Smash] Opened an out-of-date Distance_And_Displacement (" + reason + "). Rebuilding it now...");
            EditorApplication.delayCall += () => RebuildKeepingSetup(false, reason);
        }

        /// <summary>Play uses the lesson scene when it is open, or when the open scene is the first build scene (the launcher).</summary>
        static bool PlayWouldUseScene()
        {
            string first = null;
            foreach (var s in EditorBuildSettings.scenes) { if (s.enabled) { first = s.path; break; } }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc.path == NSSceneBuilder.ScenePath) return true;
                if (first != null && sc.path == first) return true;
            }
            return false;
        }

        static void RebuildKeepingSetup(bool thenPlay, string reason)
        {
            if (busy) return;
            busy = true;
            try
            {
                // save the user's other open scenes (named ones silently; untitled ones through the usual prompt)
                bool untitledDirty = false;
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var sc = SceneManager.GetSceneAt(i);
                    if (!sc.isDirty || sc.path == NSSceneBuilder.ScenePath) continue;
                    if (string.IsNullOrEmpty(sc.path)) untitledDirty = true;
                    else EditorSceneManager.SaveScene(sc);
                }
                if (untitledDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Debug.LogError("[Number Smash] Rebuild cancelled: save your untitled scene first, then press Play again.");
                    return;
                }
                var setup = EditorSceneManager.GetSceneManagerSetup();
                NSSceneBuilder.Build();
                Debug.Log("[Number Smash] Scene rebuilt (v" + NSSceneVersion.Current + "; was: " + reason + ").");
                bool hasNamed = false;
                foreach (var s in setup) if (!string.IsNullOrEmpty(s.path)) hasNamed = true;
                if (hasNamed) EditorSceneManager.RestoreSceneManagerSetup(setup);
                if (thenPlay) EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
            }
            catch (Exception e)
            {
                Debug.LogError("[Number Smash] AUTO-REBUILD FAILED - Play was cancelled. Fix the error below, then use Tools > Distance And Displacement > Number Smash > Build Scene.\n" + e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                busy = false;
            }
        }
    }
}
