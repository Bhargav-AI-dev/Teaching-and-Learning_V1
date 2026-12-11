using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace TeachingAndLearning.MotionLab.EditorTools
{
    /// <summary>
    /// Lets the Motion Lab website (MotionLab/ next to Assets/) open a lesson scene in this Editor and enter Play mode.
    /// The website writes Library/MotionLab/request.json; this script answers in Library/MotionLab/status.json and keeps
    /// Library/MotionLab/editor.json fresh so the website knows the Editor is up. Library/ is not in Git.
    /// Unsaved scene changes are never discarded: Unity asks the person at the PC first.
    /// With requireVr the lesson must render in a headset (Quest Link / Air Link, started by VrAutoStart): if Play mode
    /// comes up without one, Play mode is stopped and the launch is reported as failed instead of running on the screen.
    /// The request also carries the recording and live view options: MotionLabRecorder records the Game view for a
    /// student launch once the lesson plays, MotionLabLiveView sends the live picture to the operator page.
    /// </summary>
    [InitializeOnLoad]
    public static class MotionLabGateway
    {
        [Serializable] class Request
        {
            public string id; public string scene; public long requestedUnix; public bool requireVr; public string studentId;
            public long sessionId; public string recordingPath; public string studentDataRoot; public int recordingFps; public int recordingMaxWidth;
            public bool liveView; public int liveFps; public int liveWidth;
        }
        [Serializable] class Status { public string id; public string state; public string scene; public string message; public bool vr; public string headset; public long atUnix; }
        [Serializable] class Heartbeat { public int pid; public string project; public string unityVersion; public bool playing; public bool vr; public string activeScene; public long updatedUnix; }

        // SessionState survives the domain reload that entering Play mode causes; EditorPrefs survives Editor restarts.
        const string PendingId = "MotionLab.PendingId", PendingScene = "MotionLab.PendingScene", Phase = "MotionLab.Phase",
            PhaseSince = "MotionLab.PhaseSince", RequireVr = "MotionLab.RequireVr", LastHandled = "MotionLab.LastHandledId",
            PendingStudent = "MotionLab.PendingStudent",
            PendingMedia = "MotionLab.PendingMedia",   // recording + live view options of the pending request (JSON)
            ActiveStudent = "MotionLab.ActiveStudent";   // the student the current Play session was started for
        // Read by TeachingAndLearning.StudentData.MotionLabStudent when Play mode starts (same key, kept in step).
        const string PlayStudentKey = "MotionLab.PlayStudentId";
        const int MaxRequestAgeSeconds = 900;      // a request waits this long for a cold Editor start, then is ignored
        const float EnterPlayTimeout = 20f;        // still in Edit mode this long after EnterPlaymode: it was refused
        const float VrGraceSeconds = 4f;           // time after entering Play mode for the headset display to start

        static readonly List<XRDisplaySubsystem> Displays = new List<XRDisplaySubsystem>();

        /// <summary>True while a headset display is running, i.e. the scene renders in the headset, not only on the screen.</summary>
        static bool InVr()
        {
            Displays.Clear();
            SubsystemManager.GetSubsystems(Displays);
            return Displays.Exists(d => d.running);
        }

        static string HeadsetName()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return head.isValid ? head.name : "";
        }

        static readonly string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "MotionLab"));
        static double nextPoll, nextBeat;

        static MotionLabGateway()
        {
            if (Application.isBatchMode) return;
            // Preferences > General > Script Changes While Playing = "Recompile After Finished Playing": a script save during a
            // lesson must not reload assemblies mid-play (that drops the XR/UI state and floods the log with exceptions).
            EditorPrefs.SetInt("ScriptCompilationDuringPlay", 1);
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        static void Tick()
        {
            double t = EditorApplication.timeSinceStartup;
            if (t >= nextBeat) { nextBeat = t + 1; WriteJson("editor.json", new Heartbeat {
                pid = System.Diagnostics.Process.GetCurrentProcess().Id, project = Path.GetDirectoryName(Application.dataPath),
                unityVersion = Application.unityVersion, playing = EditorApplication.isPlaying, vr = EditorApplication.isPlaying && InVr(),
                activeScene = SceneManager.GetActiveScene().path, updatedUnix = Now }); }
            if (t < nextPoll) return;
            nextPoll = t + 0.5;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            if (SessionState.GetString(PendingId, "").Length > 0) { Advance(); return; }

            var req = ReadJson<Request>("request.json");
            if (req == null || string.IsNullOrEmpty(req.id) || req.id == EditorPrefs.GetString(LastHandled, "")) return;
            EditorPrefs.SetString(LastHandled, req.id);
            string media = JsonUtility.ToJson(new MotionLabRecorder.Media {
                requestId = req.id, sessionId = req.sessionId, studentId = req.studentId ?? "", recordingPath = req.recordingPath ?? "",
                studentDataRoot = req.studentDataRoot ?? "",
                recordingFps = req.recordingFps, recordingMaxWidth = req.recordingMaxWidth, liveView = req.liveView,
                liveFps = req.liveFps, liveWidth = req.liveWidth });
            if (Now - req.requestedUnix > MaxRequestAgeSeconds) { Reject(req, media, "The launch request expired before Unity was ready."); return; }
            if (!IsLessonScene(req.scene)) { Reject(req, media, $"Scene '{req.scene}' was not found in this project."); return; }
            SessionState.SetString(PendingId, req.id);
            SessionState.SetString(PendingScene, req.scene);
            SessionState.SetBool(RequireVr, req.requireVr);
            SessionState.SetString(PendingStudent, req.studentId ?? "");
            SessionState.SetString(PendingMedia, media);
            SetPhase("open");
            Report(req.id, "opening", req.scene, "Opening the scene.");
            Advance();
        }

        static void Reject(Request req, string media, string message)
        {
            Report(req.id, "failed", req.scene, message);
            MotionLabRecorder.LaunchFailed(media, message);
        }

        static bool IsLessonScene(string scene) =>
            !string.IsNullOrEmpty(scene) && scene.StartsWith("Assets/") && scene.EndsWith(".unity") && !scene.Contains("..") &&
            File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), scene));

        /// <summary>One step of: leave Play mode if another scene is playing, open the scene, enter Play mode.</summary>
        static void Advance()
        {
            string id = SessionState.GetString(PendingId, ""), scene = SessionState.GetString(PendingScene, "");
            string phase = SessionState.GetString(Phase, "open");
            bool sceneActive = SceneManager.GetActiveScene().path == scene;
            // Playing the right scene for another student (or none) counts as the wrong scene: Play mode restarts.
            bool sameStudent = SessionState.GetString(ActiveStudent, "") == SessionState.GetString(PendingStudent, "");

            if (EditorApplication.isPlaying && EditorApplication.isPlayingOrWillChangePlaymode && sceneActive && sameStudent)
            {
                bool vr = InVr(), requireVr = SessionState.GetBool(RequireVr, false);
                if (vr || !requireVr)
                {
                    SessionState.SetString(MotionLabRecorder.ActiveMediaKey, SessionState.GetString(PendingMedia, ""));
                    string where = vr ? $"in VR{(HeadsetName().Length > 0 ? " on " + HeadsetName() : "")}" : "on the PC screen (no headset)";
                    Finish(id, "playing", scene, $"The lesson is running {where}.", vr);
                    return;
                }
                // Playing without a headset: give VrAutoStart a moment, then refuse the flat-screen fallback.
                if (phase != "verifying") { SetPhase("verifying"); Report(id, "entering_play", scene, "Waiting for the headset display."); return; }
                if (EditorApplication.timeSinceStartup - SessionState.GetFloat(PhaseSince, 0) < VrGraceSeconds) return;
                EditorApplication.ExitPlaymode();
                Finish(id, "failed", scene, "No Quest was found on Quest Link, so the lesson would only show on the PC screen. " +
                       "Put on the headset, turn on Quest Link (or Air Link) from its Quick Settings, then press Retry launch.");
                return;
            }
            if (EditorApplication.isPlaying != EditorApplication.isPlayingOrWillChangePlaymode) return;   // mid-transition
            if (EditorApplication.isPlaying)
            {
                Report(id, "opening", scene, "Leaving the scene that is playing.");
                EditorApplication.ExitPlaymode();
                return;
            }
            if (phase == "entering")
            {
                if (EditorApplication.timeSinceStartup - SessionState.GetFloat(PhaseSince, 0) > EnterPlayTimeout)
                    Finish(id, "failed", scene, "Unity did not enter Play mode. Check the Unity Console for compiler errors.");
                return;
            }
            if (!sceneActive)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Finish(id, "failed", scene, "Cancelled in Unity: the open scene has unsaved changes.");
                    return;
                }
                EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            }
            string who = SessionState.GetString(PendingStudent, "");
            if (who.Length > 0) SessionState.SetString(PlayStudentKey, who);
            else SessionState.EraseString(PlayStudentKey);
            SessionState.SetString(ActiveStudent, who);
            // Read by MotionLabLiveView when Play mode has started (after the domain reload).
            SessionState.SetString(MotionLabRecorder.ActiveMediaKey, SessionState.GetString(PendingMedia, ""));
            SetPhase("entering");
            Report(id, "entering_play", scene, who.Length > 0 ? $"Entering Play mode for {who}." : "Entering Play mode.");
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseString(ActiveStudent);
                SessionState.EraseString(MotionLabRecorder.ActiveMediaKey);   // a later manual Play is not a Motion Lab launch
            }
            if (SessionState.GetString(PendingId, "").Length == 0) return;
            if (change == PlayModeStateChange.EnteredPlayMode || change == PlayModeStateChange.EnteredEditMode) Advance();
        }

        static void SetPhase(string phase)
        {
            SessionState.SetString(Phase, phase);
            SessionState.SetFloat(PhaseSince, (float)EditorApplication.timeSinceStartup);
        }

        static void Finish(string id, string state, string scene, string message, bool vr = false)
        {
            string media = SessionState.GetString(PendingMedia, "");
            SessionState.EraseString(PendingMedia);
            SessionState.EraseString(PendingId);
            SessionState.EraseString(PendingScene);
            SessionState.EraseString(Phase);
            SessionState.EraseBool(RequireVr);
            SessionState.EraseString(PendingStudent);
            Report(id, state, scene, message, vr);
            Debug.Log($"[Motion Lab] {state}: {scene}. {message}");
            if (state == "playing") MotionLabRecorder.LaunchPlaying(media);   // starts the recording for a student launch
            else MotionLabRecorder.LaunchFailed(media, message);
        }

        static void Report(string id, string state, string scene, string message, bool vr = false) =>
            WriteJson("status.json", new Status { id = id, state = state, scene = scene, message = message, vr = vr,
                                                  headset = vr ? HeadsetName() : "", atUnix = Now });

        static T ReadJson<T>(string name) where T : class
        {
            try
            {
                string path = Path.Combine(Dir, name);
                return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null;
            }
            catch (Exception) { return null; }   // half-written or locked: read again next poll
        }

        static void WriteJson(string name, object data)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string path = Path.Combine(Dir, name), tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch (Exception e) { Debug.LogWarning($"[Motion Lab] could not write {name}: {e.Message}"); }
        }
    }
}
