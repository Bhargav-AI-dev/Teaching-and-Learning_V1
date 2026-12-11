using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.XR;

namespace TeachingAndLearning.MotionLab.EditorTools
{
    /// <summary>
    /// Records the Game view (what the headset shows over Quest Link; no audio) to an MP4 for lessons that Motion Lab
    /// launched for a student. Motion Lab picks the file, StudentData/students/&lt;id&gt;/recordings/&lt;module&gt;/
    /// &lt;YYYYMMDD-HHMMSS&gt;_session&lt;n&gt;.mp4, and sends it in request.json (recordingPath; empty = do not record).
    /// MotionLabGateway calls <see cref="LaunchPlaying"/> once the lesson is playing; the file is finished when Play mode
    /// ends or a newer launch replaces it. Progress goes to Library/MotionLab/recordings/&lt;requestId&gt;.json (one report
    /// per launch, newest 50 kept) and Library/MotionLab/recording.json (the latest report):
    /// {requestId, sessionId, studentId, path, state: recording|saved|failed|off, message, startedUnix, endedUnix, bytes}.
    /// A recording cut off by a script reload or an Editor crash is reported as failed, never as saved.
    /// Uses the Unity Recorder with a variable frame rate so the headset's frame rate is never slowed down; only every
    /// n-th rendered frame is encoded to reach about recordingFps. Never throws into the Editor.
    /// </summary>
    [InitializeOnLoad]
    public static class MotionLabRecorder
    {
        /// <summary>What Motion Lab asked for, kept in SessionState (survives the domain reload of entering Play mode).</summary>
        [Serializable]
        internal class Media
        {
            public string requestId; public long sessionId; public string studentId; public string recordingPath;
            public string studentDataRoot;   // Motion Lab's StudentData folder: recordings stay in its students/<id>/recordings/
            public int recordingFps; public int recordingMaxWidth; public bool liveView; public int liveFps; public int liveWidth;
        }

        [Serializable]
        class Report
        {
            public string requestId; public long sessionId; public string studentId; public string path; public string state;
            public string message; public long startedUnix; public long endedUnix; public long bytes;
        }

        /// <summary>The media request of the lesson now in Play mode (set by MotionLabGateway before EnterPlaymode).</summary>
        internal const string ActiveMediaKey = "MotionLab.ActiveMedia";
        const string ReportKey = "MotionLab.RecordingReport";        // the running recording (lost encoder after a reload)
        const string FinishingKey = "MotionLab.RecordingFinishing";  // stopped cleanly, waiting for the file
        const float MaxFrameRateCap = 1000f;   // Variable mode sleeps to this rate: far above any headset, so never
        const float FinalizeWaitSeconds = 15f;
        const int KeepReports = 50;
        const int MinHeight = 720;             // videos are never smaller than 720p, whatever recordingMaxWidth says
        const int MaxWidth = 3840;
        static readonly Regex SafeId = new Regex("^[A-Za-z0-9_-]{1,64}$");

        static readonly string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "MotionLab"));
        static RecorderController controller;
        static RecorderControllerSettings controllerSettings;
        static MovieRecorderSettings movieSettings;
        static Report current;                 // the recording in progress
        static Report finishing;               // stopped, waiting for the Recorder to finish the file
        static double finalizeUntil;
        // The Game view before the Recorder resized it (restored when the recording stops).
        static bool viewSaved;
        static uint viewWidth, viewHeight;
        static PlayModeWindow.PlayModeViewTypes viewType;

        static MotionLabRecorder()
        {
            if (Application.isBatchMode) return;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            try
            {
                // Stopped cleanly before a reload: the Recorder closed the file, so wait for it as usual.
                var stopped = ParseReport(SessionState.GetString(FinishingKey, ""));
                if (stopped != null && !string.IsNullOrEmpty(stopped.path))
                {
                    finishing = stopped;
                    BeginFinalize(stopped.message);
                }
                // Still recording when scripts reloaded, or the Editor crashed and restarted: the encoder is gone and the
                // file is incomplete. Report it as failed, whatever its size.
                var cut = ParseReport(SessionState.GetString(ReportKey, ""));
                SessionState.EraseString(ReportKey);
                var latest = ParseReport(ReadText(Path.Combine(Dir, "recording.json")));
                if (cut == null && latest != null && latest.state == "recording" &&
                    (stopped == null || stopped.requestId != latest.requestId)) cut = latest;   // stopped cleanly: still finishing
                if (cut != null && cut.state == "recording")
                {
                    cut.state = "failed";
                    cut.endedUnix = Now;
                    cut.bytes = FileSize(cut.path);
                    cut.message = "Unity stopped before the video was finished (scripts reloaded or the Editor closed); the file is incomplete.";
                    Write(cut);
                    Debug.LogWarning($"[Motion Lab] recording interrupted: {cut.path}");
                }
            }
            catch (Exception) { SessionState.EraseString(ReportKey); SessionState.EraseString(FinishingKey); }
        }

        static Report ParseReport(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Report>(json); }
            catch (Exception) { return null; }
        }

        internal static Media ParseMedia(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Media>(json); }
            catch (Exception) { return null; }
        }

        /// <summary>The lesson for this request is playing: start recording if Motion Lab asked for it.</summary>
        internal static void LaunchPlaying(string mediaJson)
        {
            try
            {
                var m = ParseMedia(mediaJson);
                if (m == null) return;
                MotionLabLiveView.Apply(m);
                if (current != null && current.state == "recording")
                {
                    if (current.requestId == m.requestId) return;
                    Stop("A newer launch replaced this lesson.");
                }
                if (string.IsNullOrEmpty(m.recordingPath))
                {
                    Write(Make(m, "off", string.IsNullOrEmpty(m.studentId) ? "Launched without a student: nothing is recorded."
                                                                             : "Recording is switched off in Motion Lab."));
                    return;
                }
                Start(m);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Motion Lab] recording could not start: {e.Message}");
            }
        }

        /// <summary>The launch failed before the lesson played: nothing is recorded for it.</summary>
        internal static void LaunchFailed(string mediaJson, string reason)
        {
            try
            {
                var m = ParseMedia(mediaJson);
                if (m == null || string.IsNullOrEmpty(m.recordingPath)) return;
                Write(Make(m, "off", $"Not recorded: the lesson did not start. {reason}"));
            }
            catch (Exception e) { Debug.LogWarning($"[Motion Lab] {e.Message}"); }
        }

        /// <summary>Only an .mp4 inside &lt;studentDataRoot&gt;/students/&lt;studentId&gt;/recordings/: both absolute local
        /// paths (no network share), no "." or ".." segment, and the resolved path must stay inside that folder.</summary>
        internal static bool IsSafePath(string path, string studentId, string root)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(root) || studentId == null || !SafeId.IsMatch(studentId)) return false;
                if (!path.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)) return false;
                if (!IsLocalRooted(path) || !IsLocalRooted(root)) return false;
                char[] bad = Path.GetInvalidPathChars().Concat(new[] { '<', '>', '*', '?', '|', '"' }).ToArray();
                if (path.IndexOfAny(bad) >= 0 || root.IndexOfAny(bad) >= 0) return false;
                if (path.Split('/', '\\').Any(seg => seg == ".." || seg == ".")) return false;
                string allowed = Path.GetFullPath(Path.Combine(root, "students", studentId, "recordings"))
                                     .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                return Path.GetFullPath(path).StartsWith(allowed, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception) { return false; }
        }

        /// <summary>A rooted path on a local drive (C:\...), not a network share (\\server\...) or device path.</summary>
        static bool IsLocalRooted(string p)
        {
            if (!Path.IsPathRooted(p)) return false;
            string norm = p.Replace('/', '\\');
            if (norm.StartsWith(@"\\")) return false;
            string root = Path.GetPathRoot(p) ?? "";
            return root.Length >= 2 && root[1] == ':';
        }

        static void Start(Media m)
        {
            if (!IsSafePath(m.recordingPath, m.studentId, m.studentDataRoot))
            {
                Write(Make(m, "failed", "Not recorded: the file path from Motion Lab was refused (it must be an .mp4 in the student's recordings folder)."));
                return;
            }
            if (!EditorApplication.isPlaying)
            {
                Write(Make(m, "failed", "Not recorded: Unity was not in Play mode."));
                return;
            }
            string path = Path.GetFullPath(m.recordingPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            GameViewSize(out int gw, out int gh);
            int maxWidth = m.recordingMaxWidth > 0 ? m.recordingMaxWidth : 1280;
            int width = Mathf.Min(gw, maxWidth);
            int height = Mathf.RoundToInt(width * (float)gh / gw);
            if (height < MinHeight)                                                                      // at least 720p, even for a wide Game view
            {
                height = MinHeight;
                width = Mathf.Min(MaxWidth, Mathf.RoundToInt(height * (float)gw / gh));
                height = Mathf.RoundToInt(width * (float)gh / gw);
            }
            if (height > 2160) { height = 2160; width = Mathf.RoundToInt(height * (float)gw / gh); }   // H.264 limit
            width = Mathf.Max(2, width & ~1);                                                            // even sizes for H.264
            height = Mathf.Max(2, height & ~1);

            movieSettings = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movieSettings.name = "Motion Lab gameplay";
            movieSettings.Enabled = true;
            movieSettings.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
            };
            movieSettings.CaptureAlpha = false;
            movieSettings.CaptureAudio = false;
            movieSettings.ImageInputSettings = new GameViewInputSettings { OutputWidth = width, OutputHeight = height };
            movieSettings.OutputFile = path.Substring(0, path.Length - 4).Replace('\\', '/');   // the Recorder adds .mp4

            // Encode about recordingFps frames per second without touching the game's own frame rate.
            int fps = m.recordingFps > 0 ? m.recordingFps : 30;
            int everyNth = Mathf.Max(1, Mathf.RoundToInt(DisplayRefreshRate() / fps));
            var so = new SerializedObject(movieSettings);
            var nth = so.FindProperty("captureEveryNthFrame");
            if (nth != null) { nth.intValue = everyNth; so.ApplyModifiedPropertiesWithoutUndo(); }

            controllerSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            controllerSettings.AddRecorderSettings(movieSettings);
            controllerSettings.SetRecordModeToManual();
            controllerSettings.FrameRatePlayback = FrameRatePlayback.Variable;   // Constant would slow game time to the video rate
            controllerSettings.FrameRate = MaxFrameRateCap;
            controllerSettings.CapFrameRate = false;

            SaveGameView();
            controller = new RecorderController(controllerSettings);
            bool ok;
            try
            {
                controller.PrepareRecording();
                ok = controller.StartRecording();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Motion Lab] Unity Recorder: {e.Message}");
                ok = false;
            }
            if (!ok)
            {
                StopController();
                RestoreGameView();
                Cleanup();
                Write(Make(m, "failed", "Not recorded: the Unity Recorder could not start. See the Unity Console."));
                return;
            }
            current = Make(m, "recording", $"Recording the Game view at {width}x{height}, about {fps} frames per second, no sound.");
            current.path = path;
            current.startedUnix = Now;
            Write(current);
            Debug.Log($"[Motion Lab] recording {m.studentId}: {path}");
        }

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode && current != null && current.state == "recording")
                Stop("Play mode ended.");
        }

        /// <summary>Stops the Recorder (it writes the end of the file) and reports saved or failed.</summary>
        static void Stop(string why)
        {
            StopController();
            RestoreGameView();
            Cleanup();
            if (current == null) return;
            if (finishing != null) TryFinalize(true);     // an older file still waiting: settle it now
            finishing = current;
            current = null;
            SessionState.EraseString(ReportKey);
            BeginFinalize(why);
        }

        static void BeginFinalize(string why)
        {
            if (finishing == null) return;
            finishing.state = "finishing";
            finishing.message = why;
            SessionState.SetString(FinishingKey, JsonUtility.ToJson(finishing));
            finalizeUntil = EditorApplication.timeSinceStartup + FinalizeWaitSeconds;
            if (!TryFinalize(false)) { EditorApplication.update -= FinalizeTick; EditorApplication.update += FinalizeTick; }
        }

        static void FinalizeTick()
        {
            if (TryFinalize(false)) EditorApplication.update -= FinalizeTick;
        }

        /// <summary>True once a cleanly stopped file is settled: saved when the .mp4 exists and is not empty, else failed
        /// after the wait (or at once with force).</summary>
        static bool TryFinalize(bool force)
        {
            if (finishing == null) return true;
            long bytes = FileSize(finishing.path);
            bool timeUp = force || EditorApplication.timeSinceStartup >= finalizeUntil;
            if (bytes <= 0 && !timeUp) return false;
            finishing.endedUnix = Now;
            finishing.bytes = bytes;
            finishing.state = bytes > 0 ? "saved" : "failed";
            finishing.message = bytes > 0 ? $"Saved ({bytes / 1048576f:0.0} MB). {finishing.message}"
                                          : $"The video file was not written. {finishing.message}";
            Write(finishing, latest: current == null);   // a newer recording keeps recording.json; its own report gets this
            Debug.Log($"[Motion Lab] recording {finishing.state}: {finishing.path}");
            finishing = null;
            SessionState.EraseString(FinishingKey);
            return true;
        }

        /// <summary>Called before every Cleanup: disposes the sessions and destroys the Recorder's scene component, also
        /// when recording never started (StopRecording is safe when nothing records).</summary>
        static void StopController()
        {
            if (controller == null) return;
            try { controller.StopRecording(); }
            catch (Exception e) { Debug.LogWarning($"[Motion Lab] stopping the Unity Recorder: {e.Message}"); }
        }

        static void SaveGameView()
        {
            try
            {
                PlayModeWindow.GetRenderingResolution(out viewWidth, out viewHeight);
                viewType = PlayModeWindow.GetViewType();
                viewSaved = viewWidth > 0 && viewHeight > 0;
            }
            catch (Exception) { viewSaved = false; }
        }

        /// <summary>Puts the Game view back to the resolution (and view type) it had before the Recorder resized it. Only
        /// the public PlayModeWindow API exists for this, so a "Free Aspect" selection comes back as a custom size with
        /// the same resolution.</summary>
        static void RestoreGameView()
        {
            if (!viewSaved) return;
            viewSaved = false;
            try
            {
                if (PlayModeWindow.GetViewType() != viewType) PlayModeWindow.SetViewType(viewType);
                PlayModeWindow.GetRenderingResolution(out uint w, out uint h);
                if (w != viewWidth || h != viewHeight)
                    PlayModeWindow.SetCustomRenderingResolution(viewWidth, viewHeight, "Motion Lab (before recording)");
            }
            catch (Exception e) { Debug.LogWarning($"[Motion Lab] could not restore the Game view size: {e.Message}"); }
        }

        static void Cleanup()
        {
            controller = null;
            if (controllerSettings != null) UnityEngine.Object.DestroyImmediate(controllerSettings);
            if (movieSettings != null) UnityEngine.Object.DestroyImmediate(movieSettings);
            controllerSettings = null;
            movieSettings = null;
        }

        static Report Make(Media m, string state, string message) => new Report
        {
            requestId = m.requestId ?? "", sessionId = m.sessionId, studentId = m.studentId ?? "",
            path = string.IsNullOrEmpty(m.recordingPath) ? "" : m.recordingPath, state = state, message = message,
        };

        static void GameViewSize(out int width, out int height)
        {
            Vector2 size = Vector2.zero;
            try { size = Handles.GetMainGameViewSize(); } catch (Exception) { /* no Game view */ }
            width = size.x >= 2 ? (int)size.x : 1920;
            height = size.y >= 2 ? (int)size.y : 1080;
        }

        static readonly List<XRDisplaySubsystem> Displays = new List<XRDisplaySubsystem>();

        /// <summary>The headset's refresh rate (Quest Link: 72-120 Hz), else the monitor's, else 60.</summary>
        static float DisplayRefreshRate()
        {
            try
            {
                Displays.Clear();
                SubsystemManager.GetSubsystems(Displays);
                foreach (var d in Displays)
                    if (d.running && d.TryGetDisplayRefreshRate(out float hz) && hz > 1f) return hz;
                double monitor = Screen.currentResolution.refreshRateRatio.value;
                if (monitor > 1) return (float)monitor;
            }
            catch (Exception) { /* fall through */ }
            return 60f;
        }

        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        static long FileSize(string path)
        {
            try { return !string.IsNullOrEmpty(path) && File.Exists(path) ? new FileInfo(path).Length : 0; }
            catch (Exception) { return 0; }
        }

        static string ReadText(string path)
        {
            try { return File.Exists(path) ? File.ReadAllText(path) : ""; }
            catch (Exception) { return ""; }
        }

        /// <summary>Writes the launch's own report (recordings/&lt;requestId&gt;.json) and, when latest, recording.json.</summary>
        static void Write(Report report, bool latest = true)
        {
            string json = JsonUtility.ToJson(report);
            if (report.state == "recording") SessionState.SetString(ReportKey, json);
            try
            {
                if (SafeId.IsMatch(report.requestId ?? ""))
                {
                    string dir = Path.Combine(Dir, "recordings");
                    WriteAtomic(Path.Combine(dir, report.requestId + ".json"), json);
                    Prune(dir);
                }
                if (latest) WriteAtomic(Path.Combine(Dir, "recording.json"), json);
            }
            catch (Exception e) { Debug.LogWarning($"[Motion Lab] could not write the recording report: {e.Message}"); }
        }

        static void WriteAtomic(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text);
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        static void Prune(string dir)
        {
            var old = new DirectoryInfo(dir).GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc).Skip(KeepReports);
            foreach (var f in old)
                try { f.Delete(); } catch (Exception) { /* next time */ }
        }
    }
}
