using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// Validation only (added by Tools/Distance And Displacement/3b): plays the whole lesson like a learner,
    /// with auto-walk, one wrong prediction and one wrong answer, then writes play-validation.log.
    /// Never present in the built scene.
    /// </summary>
    public sealed class DDTestBot : MonoBehaviour
    {
        public string reportPath = "Work/DistanceDisplacement/play-validation.log";
        public float timeScale = 5f;
        public float timeoutSeconds = 900f;
        public bool quitWhenDone = true;
        DDGameManager game;
        int bonusTaken;
        float l2Distance = -1, l2Displacement = -1, l3Distance = -1, l3Displacement = -1, l2Odo = -1, l3Odo = -1;
        readonly List<string> errors = new List<string>();
        bool done;
        public static bool Finished;
        public static bool AnyFail;
        float started;

        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; }
        void OnLog(string m, string s, LogType t) { if ((t == LogType.Error || t == LogType.Exception) && !s.Contains("UnityEditor.Search")) errors.Add(m); }

        float nextBeat;
        void Start() { started = Time.realtimeSinceStartup; Debug.Log("[DD bot] started"); }

        void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartup > nextBeat) { nextBeat = Time.realtimeSinceStartup + 5f; Debug.Log("[DD bot] frame " + Time.frameCount + " state " + (game != null ? game.State + " waiting " + game.WaitingForInput + " expects " + string.Join("/", game.Expected) : "no game")); }
            if (game == null)
            {
                game = FindAnyObjectByType<DDGameManager>();
                if (game == null) return;
                game.autoWalk = true; game.fastWaits = true; Time.timeScale = timeScale;
            }
            if (game.State == DDGameState.L2_Result && l2Distance < 0) { l2Distance = game.hud.ShownDistance; l2Displacement = game.hud.ShownDisplacement; l2Odo = game.LastWalkOdometer; }
            if (game.State == DDGameState.L3_Result && l3Distance < 0) { l3Distance = game.hud.ShownDistance; l3Displacement = game.hud.ShownDisplacement; l3Odo = game.LastWalkOdometer; }
            if (Time.realtimeSinceStartup - started > timeoutSeconds) { Finish("timed out in state " + game.State); return; }
            if (!game.WaitingForInput) return;
            var e = game.Expected;
            if (e.Contains("replaygame")) { Finish(null); return; }
            if (e.Contains("route")) { game.Command("route", 0); return; }                 // predicts A (wrong) on purpose
            if (e.Contains("answer"))
            {
                var q = game.board.Current;
                game.Command("answer", q.questionId == "Q_L2_Displacement" ? 0 : q.correctIndex); return;   // one wrong answer
            }
            if (e.Contains("bonus") && bonusTaken == 0) { bonusTaken++; game.Command("bonus"); return; }
            if (e.Contains("next")) { game.Command("next"); return; }
            if (e.Contains("continue")) game.Command("continue");
        }

        void Finish(string failure)
        {
            done = true; Finished = true;
            Time.timeScale = 1f;
            var lines = new List<string> { "Play-through " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " (scripted learner, auto-walk 1.4 m/s, time x" + timeScale + ")" };
            void C(bool ok, string m) => lines.Add((ok ? "PASS  " : "FAIL  ") + m);
            if (failure != null) C(false, failure);
            var visited = new HashSet<DDGameState>(game.visited);
            var all = Enum.GetValues(typeof(DDGameState)).Cast<DDGameState>().ToList();
            C(all.All(visited.Contains), "All states visited in play: " + visited.Count + "/" + all.Count + (all.All(visited.Contains) ? "" : " missing " + string.Join(",", all.Where(s => !visited.Contains(s)))));
            C(game.illegalTransitions.Count == 0, "No illegal transitions" + (game.illegalTransitions.Count > 0 ? ": " + string.Join("; ", game.illegalTransitions) : ""));
            C(Mathf.Abs(l2Distance - 20f) < 0.05f && Mathf.Abs(l2Displacement - 12f) < 0.05f, "Level 2 arrival HUD: distance " + l2Distance + " m, displacement " + l2Displacement + " m");
            C(Mathf.Abs(l2Odo - 20f) <= 0.3f, "Level 2 odometer (auto-walk) " + l2Odo.ToString("0.00") + " m (20 +/- 0.3)");
            C(Mathf.Abs(l3Distance - 40f) < 0.05f && Mathf.Abs(l3Displacement) < 0.05f, "Level 3 result HUD: distance " + l3Distance + " m, displacement " + l3Displacement + " m");
            C(Mathf.Abs(l3Odo - 40f) <= 0.5f, "Level 3 odometer (auto-walk) " + l3Odo.ToString("0.00") + " m (40 +/- 0.5)");
            C(game.MaxShownDistanceDrop <= 0f, "Shown distance never decreased");
            C(errors.Count == 0, "No errors in play (" + errors.Count + ")");
            lines.Add("      State sequence: " + string.Join(" > ", game.visited));
            lines.Add("      Final score " + game.score.Total + " (L1 " + game.score.score[0] + "/" + game.score.maximum[0] + ", L2 " + game.score.score[1] + "/" + game.score.maximum[1] + ", L3 " + game.score.score[2] + "/" + game.score.maximum[2] + ")");
            foreach (var err in errors.Take(10)) lines.Add("      error: " + err);
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllLines(reportPath, lines);
            Debug.Log("[DD play] " + string.Join("\n", lines));
            AnyFail = lines.Any(l => l.StartsWith("FAIL"));
#if UNITY_EDITOR
            if (quitWhenDone)
            {
                if (Application.isBatchMode) UnityEditor.EditorApplication.Exit(lines.Any(l => l.StartsWith("FAIL")) ? 2 : 0);
                else UnityEditor.EditorApplication.isPlaying = false;
            }
#endif
        }
    }
}


