using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>
    /// Renders verification PNGs of the built scene from fixed viewpoints (eye height 1.6 m): START along the track, START
    /// toward the kiosk/board, the W &lt;- -&gt; E sign, the 10 m window, the 20 m corner, the Level 1 intro pop-up, the Level 1
    /// question panel (and its hint), the Level 2 reveal (track + pop-up) and a high overview. The head-following UI
    /// group is recentred on the shot camera and the kiosk is placed exactly as the runtime places it, so the HUD and the
    /// kiosk appear where a player would see them. The scene is never saved.
    ///   Unity.exe -batchmode -projectPath P -executeMethod DistanceDisplacement.NumberSmash.Editor.NSSceneScreenshots.RenderFromCommandLine
    ///             -nsShotDir D:/some/folder -logFile L -quit          (do NOT pass -nographics: it needs a GPU)
    /// </summary>
    public static class NSSceneScreenshots
    {
        public const float EyeHeight = 1.6f;
        // world labels (leg lengths, the arrow label) turn to face the shot camera after it is placed
        static NSTrailView shotTrail;
        static NSDisplacementView shotArrow;

        [MenuItem("Tools/Distance And Displacement/Number Smash/Render Verification Screenshots", priority = 30)]
        public static void RenderMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string dir = Path.GetFullPath("Temp/NumberSmashShots");
            Render(dir);
            EditorSceneManager.OpenScene(NSSceneBuilder.ScenePath, OpenSceneMode.Single);   // drop the temporary changes
            EditorUtility.RevealInFinder(dir);
        }

        public static void RenderFromCommandLine()
        {
            int code = 0;
            try
            {
                string dir = Arg("-nsShotDir") ?? Path.GetFullPath("Temp/NumberSmashShots");
                Render(dir);
            }
            catch (Exception e)
            {
                Debug.LogError("[Number Smash shots] FAILED: " + e);
                code = 1;
            }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        public static void Render(string dir)
        {
            Directory.CreateDirectory(dir);
            foreach (var old in Directory.GetFiles(dir, "*.png")) File.Delete(old);
            var scene = EditorSceneManager.OpenScene(NSSceneBuilder.ScenePath, OpenSceneMode.Single);
            var manager = UnityEngine.Object.FindAnyObjectByType<NSGameManager>();
            var follow = UnityEngine.Object.FindAnyObjectByType<NSLazyFollow>();
            var kiosk = UnityEngine.Object.FindAnyObjectByType<NSKiosk>();
            var hud = UnityEngine.Object.FindAnyObjectByType<NSHUD>();
            var mission = UnityEngine.Object.FindAnyObjectByType<NSMissionPanel>();
            var board = UnityEngine.Object.FindAnyObjectByType<NSInfoBoard>();
            var popup = UnityEngine.Object.FindAnyObjectByType<NSInstructionPopup>();
            var dialog = manager != null ? manager.dialog : null;
            var trail = UnityEngine.Object.FindAnyObjectByType<NSTrailView>();
            var arrow = UnityEngine.Object.FindAnyObjectByType<NSDisplacementView>();
            var l1 = NSLevelData.Level(1);
            var l2 = NSLevelData.Level(2);
            if (board != null) board.Build();
            if (mission != null)
            {
                mission.SetVisible(true);
                mission.SetMission(l1.Title, l1.Parts[0].Walk.Task);
                mission.SetChecklist("");
            }

            var camGo = new GameObject("NS Screenshot Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1000f;
            cam.fieldOfView = 80f;
            cam.allowHDR = false;
            if (trail != null) trail.viewer = cam.transform;
            if (arrow != null) arrow.viewer = cam.transform;
            shotTrail = trail;
            shotArrow = arrow;
            if (popup != null) popup.head = cam.transform;

            var C = new Vector3((float)NSTrackGeometry.CentreX, 0f, (float)NSTrackGeometry.CentreZ);
            var start = NSTrackGeometry.StationPosition(0) + Vector3.up * EyeHeight;
            var kioskPos = NSKiosk.PositionFor(0.0, 1, kiosk != null ? kiosk.ahead : 1.6f, kiosk != null ? kiosk.inward : 2.1f, 0f);
            int s10 = NSTrackGeometry.StationForLabel(10), s20 = NSTrackGeometry.StationForLabel(20);

            // the journey the HUD / trail / arrow show in each shot
            var journey = new NSJourneyTracker();
            if (trail != null) trail.Bind(journey);
            if (arrow != null) arrow.Bind(journey);
            System.Action<bool, bool> state = (conceal, lengths) =>
            {
                if (hud != null)
                {
                    hud.SetVisible(true);
                    if (hud.distanceText != null) hud.distanceText.text = NSHUD.DistanceLine(journey.Snapshot, conceal);
                    if (hud.displacementText != null) hud.displacementText.text = NSHUD.DisplacementLine(journey.Snapshot, conceal);
                }
                if (arrow != null) { arrow.SetConcealed(conceal); arrow.Refresh(); }
                if (trail != null) { trail.SetShowLengths(lengths); trail.Refresh(); }
            };
            if (hud != null) hud.SetTask("Go to window 15 and PUNCH it");
            state(false, false);

            Shot(cam, follow, kiosk, 0.0, start, Quaternion.Euler(14f, 90f, 0f), Path.Combine(dir, "01_start_along_track.png"));
            var toKiosk = kioskPos + Vector3.up * 1.4f - start; toKiosk.y = 0f;
            Shot(cam, follow, kiosk, 0.0, start, Quaternion.LookRotation(toKiosk.normalized) * Quaternion.Euler(6f, 0f, 0f), Path.Combine(dir, "02_start_toward_kiosk_board.png"));
            // the W <- -> E compass sign, as seen from START turning a little to the right
            var toSign = NSSceneBuilder.CompassSignPos + Vector3.up * 2.1f - start;
            Shot(cam, follow, kiosk, 0.0, start, Quaternion.LookRotation(toSign.normalized), Path.Combine(dir, "03_compass_sign_W_E.png"));
            journey.MoveTo(10);
            state(false, false);
            Shot(cam, follow, kiosk, NSTrackGeometry.StationU(s10), NSTrackGeometry.StationPosition(s10) + Vector3.up * EyeHeight,
                Quaternion.Euler(18f, 90f + 35f, 0f), Path.Combine(dir, "04_station_10m_walking.png"));
            journey.Reset(0.0);
            journey.MoveTo(NSTrackGeometry.StationU(s20) - 2.0);
            state(false, false);
            Shot(cam, follow, kiosk, NSTrackGeometry.StationU(s20) - 2.0, NSTrackGeometry.TrackPoint(NSTrackGeometry.StationU(s20) - 2.0) + Vector3.up * EyeHeight,
                Quaternion.Euler(16f, 90f, 0f), Path.Combine(dir, "05_corner_20m.png"));

            var bank = NSQuestionBank.Defaults();
            if (popup != null)
            {
                // 06: the Level 1 intro pop-up, placed by its own runtime code in front of a learner at START
                journey.Reset(0.0);
                state(false, false);
                if (hud != null) hud.SetTask(NSLevelData.Level(1).Parts[0].Walk.Task.Length > 0 ? "Go to window 15 and PUNCH it" : "");
                cam.transform.SetPositionAndRotation(start, Quaternion.Euler(4f, 90f, 0f));
                popup.Show(l1.Title, l1.Intro, l1.Parts[0].Walk.Task, NSPalette.DistanceOrange, "OK", false);
                if (kiosk != null && kiosk.missionCanvas != null) kiosk.missionCanvas.enabled = false;
                Shot(cam, follow, kiosk, 0.0, start, Quaternion.Euler(4f, 90f, 0f), Path.Combine(dir, "06_level1_intro_popup.png"));
                popup.HideImmediate();
                if (kiosk != null && kiosk.missionCanvas != null) kiosk.missionCanvas.enabled = true;
            }

            if (dialog != null && kiosk != null)
            {
                // 07: the Level 1 measurement question on the world-fixed kiosk beside a learner standing at window 5
                journey.Reset(0.0); journey.MoveTo(15); journey.MoveTo(5);
                state(true, false);
                if (hud != null) hud.SetTask(NSGameManager.AnswerTaskLine);
                var q = bank.Get("l1_q_distance");
                dialog.Show("QUESTION", q.prompt, q.options.ToArray(), null, NSPalette.DistanceOrange);
                if (kiosk.missionCanvas != null) kiosk.missionCanvas.enabled = false;
                var eye = NSTrackGeometry.TrackPoint(5.0) + Vector3.up * EyeHeight;
                var kp = NSKiosk.PositionFor(5.0, -1, kiosk.ahead, kiosk.inward, 0f) + Vector3.up * 1.4f;
                Shot(cam, follow, kiosk, 5.0, eye, Quaternion.LookRotation((kp - eye).normalized), Path.Combine(dir, "07_level1_question_panel.png"), -1);
                // 07b: the same question after a wrong answer: its hint, then try again
                dialog.Show("TRY AGAIN", "<size=80%><color=#FFB347>Not quite. " + q.Feedback(1) + "</color></size>\n\n" + q.prompt, q.options.ToArray(), null, NSPalette.DistanceOrange);
                Shot(cam, follow, kiosk, 5.0, eye, Quaternion.LookRotation((kp - eye).normalized), Path.Combine(dir, "07b_level1_question_hint.png"), -1);
                dialog.Hide();
                if (kiosk.missionCanvas != null) kiosk.missionCanvas.enabled = true;
            }

            // 08: the Level 2 reveal on the track (raised view): blue arrow "10 m West", orange legs "20 m" + "10 m"
            journey.Reset(0.0); journey.MoveTo(20); journey.MoveTo(10);
            state(false, true);
            if (hud != null) hud.SetTask("Look at the track, then press OK");
            // raised view from inside the square, looking across the first side toward the W <- -> E sign
            var look = new Vector3(9f, 0.6f, -1.2f);
            var high3 = new Vector3(9f, 6.5f, 9.5f);
            if (follow != null) follow.gameObject.SetActive(false);
            Shot(cam, follow, kiosk, 10.0, high3, Quaternion.LookRotation((look - high3).normalized), Path.Combine(dir, "08_level2_reveal_track.png"));
            if (follow != null) follow.gameObject.SetActive(true);
            if (popup != null)
            {
                // 09: the reveal pop-up in first person at window 10, looking back toward START
                var eye10 = NSTrackGeometry.TrackPoint(10.0) + Vector3.up * EyeHeight;
                var rot = Quaternion.Euler(10f, -90f, 0f);
                cam.transform.SetPositionAndRotation(eye10, rot);
                var part = l2.Parts[0];
                string body = "<color=#FFA035>Distance (orange path): 20 m + 10 m = <b>30 m</b></color>\n<color=#52CCFF>Displacement (blue arrow): <b>" +
                              journey.Snapshot.DisplacementText + "</b></color>\n\n" + part.RevealNote;
                popup.Show("Correct! Here is what happened", body, "", NSPalette.DisplacementBlue, "OK", false);
                Shot(cam, follow, kiosk, 10.0, eye10, rot, Path.Combine(dir, "09_level2_reveal_popup.png"), -1);
                popup.HideImmediate();
            }

            var high = C + new Vector3(-6f, 24f, -16f);
            if (follow != null) follow.gameObject.SetActive(false);   // no head UI in the overview
            Shot(cam, follow, kiosk, 0.0, high, Quaternion.LookRotation((C - high).normalized), Path.Combine(dir, "10_overview.png"));

            UnityEngine.Object.DestroyImmediate(camGo);
            Debug.Log("[Number Smash shots] Wrote PNGs to " + dir + (manager == null ? " (no NSGameManager found!)" : ""));
            EditorSceneManager.MarkSceneDirty(scene);   // never saved: batchmode quits, the menu reopens the scene
        }

        static void Shot(Camera cam, NSLazyFollow follow, NSKiosk kiosk, double u, Vector3 pos, Quaternion rot, string file, int dir = 1)
        {
            cam.transform.SetPositionAndRotation(pos, rot);
            if (shotArrow != null) shotArrow.Refresh();
            if (shotTrail != null) shotTrail.Refresh();
            if (follow != null)
            {
                follow.head = cam.transform;
                follow.Recenter();
            }
            if (kiosk != null && kiosk.root != null)
            {
                // same pose the runtime uses (PlaceForTrack without the grow animation)
                var feet = NSTrackGeometry.TrackPoint(u);
                var p = NSKiosk.PositionFor(u, dir, kiosk.ahead, kiosk.inward, 0f);
                var face = p - feet; face.y = 0f;
                kiosk.root.SetPositionAndRotation(p, Quaternion.LookRotation(face.normalized, Vector3.up));
                kiosk.root.localScale = Vector3.one;
            }
            Canvas.ForceUpdateCanvases();
            const int w = 1600, h = 1200;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log("[Number Smash shots] " + file);
        }
    }
}
