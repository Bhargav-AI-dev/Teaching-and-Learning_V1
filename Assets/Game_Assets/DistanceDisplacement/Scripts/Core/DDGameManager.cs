using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DistanceDisplacement
{
    /// <summary>
    /// Runs the lesson: Intro, Level 1 (choose the shortest route), Level 2 (around the rock),
    /// Level 3 (return home) and the final score. Every state change goes through SetState, which only
    /// allows the moves listed in DDGameFlow.
    /// </summary>
    public sealed class DDGameManager : MonoBehaviour
    {
        [Header("Data")]
        public DDLevelData[] levels = new DDLevelData[3];

        [Header("Systems")]
        public DDScoreManager score;
        public DDLevelManager levelManager;
        public DDPathSet pathSet;
        public DDXRRigSetup rig;
        public Transform head;
        public OdometerTracker odometer;
        public DisplacementTracker displacement;
        public DisplacementArrow arrow;
        public TrailRecorder trail;
        public PathFollowGuide guide;
        public DDLocomotion locomotion;
        public DesktopFallbackRig desktop;

        [Header("UI")]
        public TitleCard titleCard;
        public StepCards steps;
        public AnswerBoard board;
        public DistanceHUD hud;
        public ResultPanel results;
        public MapBoard mapBoard;
        public InstructorVoice voice;
        public FeedbackPresenter feedback;
        public RoutePrediction routes;

        [Header("Level objects")]
        public PathMarkerSpawner[] markerSets = new PathMarkerSpawner[0];
        public AnswerButton[] signpostArrows = new AnswerButton[3];
        public Vector3[] miniViewFrom = new Vector3[3];
        public Vector3[] miniViewAt = new Vector3[3];
        public Vector3 resultPanelPosition;
        public float resultPanelYaw = 180f;
        public Vector3 finalPanelPosition;
        public float finalPanelYaw = 180f;

        [Header("Testing")]
        public bool autoStart = true;
        public bool autoWalk;
        public float autoWalkSpeed = 1.4f;
        public bool fastWaits;

        public static readonly string[] RouteIds = { "L1_A", "L1_B", "L1_C" };
        public static readonly Color[] RouteColors = { new Color(0.824f, 0.275f, 0.235f), new Color(0.184f, 0.435f, 0.878f), new Color(0.247f, 0.639f, 0.302f) };
        static readonly Color Orange = new Color(1f, 0.55f, 0.1f);

        public DDGameState State { get; private set; } = DDGameState.Intro;
        public readonly List<DDGameState> visited = new List<DDGameState>();
        public readonly List<string> illegalTransitions = new List<string>();
        public float Progress { get; private set; }
        public DDPath ActivePath { get; private set; }
        public int PredictedRoute { get; private set; } = -1;
        public float LastWalkOdometer { get; private set; }
        public float LastWalkDisplacement { get; private set; }
        public bool WaitingForInput { get; private set; }
        public string[] Expected { get; private set; } = new string[0];
        public bool Finished { get; private set; }
        public float MaxShownDistanceDrop { get; private set; }

        string lastCommand;
        int lastIndex;
        bool commandReady;
        bool l1PredictionScored;
        readonly bool[] walkedRoute = new bool[3];
        float footstepMeters, lastOdometer, lastShown;
        Coroutine run;

        DDScoringConfig Cfg => score.Config;

        void Start() { if (autoStart) Begin(); }

        public void Begin()
        {
            if (run != null) StopCoroutine(run);
            Finished = false;
            run = StartCoroutine(Run());
        }

        void OnDestroy() { DDEventBus.Clear(); }

        // ------------------------------------------------------------------ input
        public void OnButton(AnswerButton button)
        {
            if (feedback != null) feedback.Select();
            Command(button.command, button.index);
        }

        public void Command(string command, int index = 0)
        {
            lastCommand = command;
            lastIndex = index;
            commandReady = true;
        }

        public void OnNumberKey(int i)
        {
            if (!WaitingForInput) return;
            if (Expected.Contains("route") && i < 3) Command("route", i);
            else if (Expected.Contains("answer") && board.Current != null && i < board.OptionCount) Command("answer", i);
        }

        public void OnConfirmKey()
        {
            if (!WaitingForInput) return;
            var action = steps.FirstAction();
            if (action != null) { action.Press(); return; }
            if (State == DDGameState.Complete && results.replayButton != null) results.replayButton.Press();
        }

        IEnumerator WaitFor(params string[] commands)
        {
            Expected = commands;
            WaitingForInput = true;
            commandReady = false;
            while (true)
            {
                if (commandReady && commands.Contains(lastCommand)) break;
                commandReady = false;
                yield return null;
            }
            commandReady = false;
            WaitingForInput = false;
            Expected = new string[0];
        }

        object Pause(float seconds) => new WaitForSeconds(fastWaits ? seconds * 0.15f : seconds);

        void SetState(DDGameState next)
        {
            if (visited.Count > 0 && !DDGameFlow.Allowed(State, next))
            {
                illegalTransitions.Add(State + " -> " + next);
                Debug.LogError("[DD] Illegal transition " + State + " -> " + next);
            }
            var previous = State;
            State = next;
            visited.Add(next);
            DDEventBus.RaiseState(previous, next);
            Debug.Log("[DD] State " + previous + " -> " + next);
            if (hud != null) hud.SetScore(score.Total);
        }

        // ------------------------------------------------------------------ flow
        IEnumerator Run()
        {
            visited.Clear();
            illegalTransitions.Clear();
            yield return Intro();
            while (true)
            {
                yield return Level1();
                yield return Level2();
                yield return Level3();
                yield return Complete();
                if (lastCommand == "replaygame") continue;
                int next = SceneManager.GetActiveScene().buildIndex + 1;
                if (next > 0 && next < SceneManager.sceneCountInBuildSettings) { SceneManager.LoadScene(next); yield break; }
                visited.Clear();
                yield return Intro();
            }
        }

        void ResetUi()
        {
            if (results != null) results.Hide();
            if (mapBoard != null) mapBoard.Show(false);
            steps.HideActions();
            steps.HideBanner();
            steps.ShowMini3(false);
            steps.SetInfo("");
            board.Clear("");
            arrow.Show(false);
            arrow.strongGlow = false;
            foreach (var p in pathSet.paths) if (p != null) p.SetGlow(Color.clear);
        }

        void ApplyLevelText(DDLevelData data)
        {
            titleCard.Set(data.title, data.subtitle);
            steps.SetTitles(data.stepTitles);
            if (desktop != null) desktop.startPitch = data.startPitch;
        }

        IEnumerator Intro()
        {
            State = DDGameState.Intro;
            SetState(DDGameState.Intro);
            var data = levels[0];
            ResetUi();
            foreach (var set in markerSets) set.ResetMarkers(true);
            SetSignposts(false, -1);
            trail.Clear();
            hud.Set(0f, 0f);
            ApplyLevelText(data);
            steps.SetActive(-1);
            board.Clear(data.Line("introBoard"));
            steps.RenderMini(1, miniViewFrom[0], miniViewAt[0]);
            voice.Say(data.Line("intro"), 0f, data.Clip("intro"));
            steps.SetInfo(data.Line("introInfo"));
            steps.ShowActions(("Start", "continue"));
            yield return WaitFor("continue");
            steps.HideActions();
        }

        // ------------------------------------------------------------------ Level 1
        IEnumerator Level1()
        {
            var data = levels[0];
            var q = data.Question("Q_L1_Route");
            do
            {
                score.ResetLevel(0, q.points + Cfg.markerReached * 4);
                l1PredictionScored = false;
                for (int i = 0; i < 3; i++) walkedRoute[i] = false;
                PredictedRoute = -1;
                ResetUi();
                foreach (var id in RouteIds) Markers(id).ResetMarkers(true);
                SetState(DDGameState.L1_Observe);
                yield return levelManager.FadeAndPlace(data.startPosition, data.startYaw, () => { trail.Clear(); hud.Set(0f, 0f); });
                ApplyLevelText(data);
                steps.SetActive(0);
                board.Clear(data.Line("observeBoard"));
                steps.RenderMini(1, miniViewFrom[0], miniViewAt[0]);
                voice.Say(data.Line("observe"), 0f, data.Clip("observe"));
                routes.BeginObserve();
                steps.ShowActions(("I'm ready to predict", "continue"));
                Expected = new[] { "continue" };
                WaitingForInput = true;
                commandReady = false;
                while (!(commandReady && lastCommand == "continue") && !routes.AllObserved) { if (commandReady && lastCommand != "continue") commandReady = false; yield return null; }
                WaitingForInput = false;
                Expected = new string[0];
                commandReady = false;
                if (routes.AllObserved) yield return Pause(1.2f);
                routes.StopObserve();
                steps.HideActions();

                SetState(DDGameState.L1_Predict);
                steps.SetActive(1);
                board.ShowRoutes(q.prompt, q.options, RouteColors);
                SetSignposts(true, -1);
                voice.Say(data.Line("predict"), 0f, data.Clip("predict"));
                yield return WaitFor("route");
                PredictedRoute = Mathf.Clamp(lastIndex, 0, 2);
                routes.predicted = PredictedRoute;
                board.Select(PredictedRoute);
                board.Lock();
                SetSignposts(false, PredictedRoute);
                score.ResetLevel(0, q.points + Cfg.markerReached * Markers(RouteIds[PredictedRoute]).markers.Count);
                voice.Say(data.Line("locked", Letter(PredictedRoute)));
                yield return Pause(1.5f);

                yield return WalkRoute(data, PredictedRoute, true);
                yield return Reveal(data, q);
                while (true)
                {
                    int bonus = BonusRoute();
                    var options = new List<(string, string)>();
                    if (bonus >= 0) options.Add(("Walk Path " + Letter(bonus) + " too (+" + Cfg.l1SecondPathBonus + ")", "bonus"));
                    options.Add(("Next level", "next"));
                    options.Add(("Replay level", "replay"));
                    steps.ShowActions(options.ToArray());
                    yield return WaitFor("bonus", "next", "replay");
                    steps.HideActions();
                    if (lastCommand != "bonus") break;
                    yield return WalkRoute(data, bonus, false);
                    score.Add(0, Cfg.l1SecondPathBonus, "walked a second path");
                    voice.Say(data.Line("bonusDone", Letter(bonus), Mathf.RoundToInt(pathSet.Get(RouteIds[bonus]).Length)));
                    yield return Reveal(data, q);
                }
                DDSaveProgress.SaveLevel(0, score.score[0], score.Stars(0));
            }
            while (lastCommand == "replay");
            SetSignposts(false, -1);
        }

        int BonusRoute()
        {
            if (!walkedRoute[1]) return 1;
            for (int i = 0; i < 3; i++) if (!walkedRoute[i]) return i;
            return -1;
        }

        IEnumerator WalkRoute(DDLevelData data, int route, bool first)
        {
            SetState(DDGameState.L1_Walk);
            var path = pathSet.Get(RouteIds[route]);
            var markers = Markers(path.pathId);
            steps.SetActive(0);
            mapBoard.Show(false);
            arrow.Show(false);
            yield return levelManager.FadeAndPlace(path.Start, Yaw(path.TangentAt(0.5f)), () =>
            {
                markers.ResetMarkers(false);
                hud.Set(0f, 0f);
            });
            BeginMeasuring(path.Start);
            guide.Follow(path);
            voice.Say(data.Line("walk", Letter(route)), 0f, data.Clip("walk"));
            yield return Walk(path, markers, path.Length, 0f, m =>
            {
                voice.Say(data.Line("marker", Mathf.RoundToInt(m.arcValue)));
                score.Add(0, Cfg.markerReached, "distance stone " + m.arcValue + " m");
                feedback.Chime();
            });
            EndMeasuring(path);
            walkedRoute[route] = true;
            hud.Set(path.Length, (path.End - path.Start).magnitude);
            voice.Say(data.Line("arrive"));
            yield return Pause(1.5f);
        }

        IEnumerator Reveal(DDLevelData data, DDQuestionData q)
        {
            SetState(DDGameState.L1_Reveal);
            steps.SetActive(2);
            var paths = RouteIds.Select(id => pathSet.Get(id)).ToArray();
            for (int i = 0; i < 3; i++)
            {
                var set = Markers(RouteIds[i]);
                set.ResetMarkers(false);
                if (walkedRoute[i]) set.Reach(paths[i].Length);
            }
            paths[q.correctIndex].SetGlow(new Color(RouteColors[1].r, RouteColors[1].g, RouteColors[1].b, 0.7f));
            mapBoard.SetLengths(paths);
            mapBoard.Show(true);
            steps.ShowMini3(true);
            steps.RenderMini(3, miniViewFrom[0], miniViewAt[0]);
            steps.ShowBanner(data.Line("banner"));
            bool correct = q.IsCorrect(PredictedRoute);
            if (!l1PredictionScored)
            {
                l1PredictionScored = true;
                if (correct) score.Add(0, q.points, "correct prediction");
                DDEventBus.RaiseAnswer(q.questionId, PredictedRoute, correct);
            }
            board.ShowRoutes(q.prompt, q.options, RouteColors);
            board.MarkResult(q.correctIndex, PredictedRoute);
            board.Lock();
            steps.SetInfo(q.Explain(PredictedRoute));
            if (correct) feedback.Correct();
            else
            {
                feedback.Wrong();
                feedback.HighlightPath(paths[PredictedRoute], FeedbackPresenter.Amber, 3f, Color.clear);
                feedback.HighlightMarkers(Markers(RouteIds[PredictedRoute]).markers, 3f);
            }
            voice.Say(q.Explain(PredictedRoute) + " " + data.Line("reveal"), 0f, data.Clip("reveal"));
            yield return Pause(3.5f);
            // The bonus insight: same start, same end, so the same displacement.
            displacement.Begin(paths[1].Start);
            arrow.Show(true);
            arrow.strongGlow = true;
            steps.SetInfo(data.Line("insight"));
            voice.Say(data.Line("insight"), 0f, data.Clip("insight"));
            hud.SetScore(score.Total);
        }

        // ------------------------------------------------------------------ Level 2
        IEnumerator Level2()
        {
            var data = levels[1];
            var path = pathSet.Get("L2_Detour");
            var markers = Markers(path.pathId);
            var qd = data.Question("Q_L2_Displacement");
            var qb = data.Question("Q_L2_Bigger");
            var qe = data.Question("Q_L2_Equal");
            do
            {
                score.ResetLevel(1, qd.points + qb.points + qe.points);
                SetState(DDGameState.L2_Brief);
                ResetUi();
                yield return levelManager.FadeAndPlace(data.startPosition, data.startYaw, () =>
                {
                    trail.Clear();
                    markers.ResetMarkers(false);
                    hud.Set(0f, 0f);
                });
                ApplyLevelText(data);
                steps.SetActive(0);
                board.Clear(data.Line("briefBoard"));
                steps.RenderMini(1, miniViewFrom[1], miniViewAt[1]);
                voice.Say(data.Line("brief"), 0f, data.Clip("brief"));
                steps.ShowActions(("Start walking", "continue"));
                yield return WaitFor("continue");
                steps.HideActions();

                SetState(DDGameState.L2_Walk);
                BeginMeasuring(path.Start);
                arrow.Show(true);
                guide.Follow(path);
                voice.Say(data.Line("walk"));
                Action<DistanceMarker> say = m => { voice.Say(data.Line("marker", Mathf.RoundToInt(m.arcValue))); feedback.Chime(); };
                yield return Walk(path, markers, 15f, 0f, say);

                SetLocked(true);
                SetState(DDGameState.L2_Predict);
                steps.SetActive(1);
                voice.Say(data.Line("freeze"));
                yield return Pause(1f);
                yield return Ask(qd, 1, ok =>
                {
                    if (!ok)
                    {
                        feedback.HighlightArrow(arrow, 3f);
                        feedback.HighlightPath(path, Orange, 3f, Color.clear);
                        feedback.HighlightMarkers(markers.markers, 3f);
                    }
                });
                SetLocked(false);

                SetState(DDGameState.L2_Walk);
                steps.SetActive(0);
                board.Clear(data.Line("resumeBoard"));
                voice.Say(data.Line("resume"));
                yield return Walk(path, markers, path.Length, 15f, say);
                EndMeasuring(path);

                SetState(DDGameState.L2_Result);
                steps.SetActive(2);
                hud.Set(path.Length, (path.End - path.Start).magnitude);
                path.SetGlow(new Color(Orange.r, Orange.g, Orange.b, 0.75f));
                arrow.strongGlow = true;
                steps.ShowMini3(true);
                steps.RenderMini(3, miniViewFrom[1] + new Vector3(0f, 6f, 0f), miniViewAt[1]);
                steps.ShowBanner(data.Line("banner"));
                steps.SetInfo(data.Line("arrive"));
                voice.Say(data.Line("arrive"), 0f, data.Clip("arrive"));
                steps.ShowActions(("Continue", "continue"));
                yield return WaitFor("continue");
                steps.HideActions();

                SetState(DDGameState.L2_Quiz);
                steps.SetActive(1);
                yield return Ask(qb, 1, null);
                yield return Ask(qe, 1, null);
                steps.SetActive(2);
                steps.SetInfo(Summary(1));
                DDSaveProgress.SaveLevel(1, score.score[1], score.Stars(1));
                steps.ShowActions(("Next level", "next"), ("Replay level", "replay"));
                yield return WaitFor("next", "replay");
                steps.HideActions();
            }
            while (lastCommand == "replay");
            path.SetGlow(Color.clear);
            arrow.strongGlow = false;
        }

        // ------------------------------------------------------------------ Level 3
        IEnumerator Level3()
        {
            var data = levels[2];
            var outPath = pathSet.Get("L3_Out");
            var backPath = pathSet.Get("L3_Return");
            var outMarkers = Markers(outPath.pathId);
            var backMarkers = Markers(backPath.pathId);
            var qDistance = data.Question("Q_L3_Distance");
            var qDisplacement = data.Question("Q_L3_Displacement");
            do
            {
                score.ResetLevel(2, Cfg.l3BothCorrect);
                SetState(DDGameState.L3_Out);
                ResetUi();
                yield return levelManager.FadeAndPlace(data.startPosition, data.startYaw, () =>
                {
                    trail.Clear();
                    outMarkers.ResetMarkers(false);
                    backMarkers.ResetMarkers(true);
                    hud.Set(0f, 0f);
                });
                ApplyLevelText(data);
                steps.SetActive(0);
                board.Clear(data.Line("outBoard"));
                steps.RenderMini(1, miniViewFrom[2], miniViewAt[2]);
                BeginMeasuring(outPath.Start);
                arrow.Show(true);
                guide.Follow(outPath);
                voice.Say(data.Line("out"), 0f, data.Clip("out"));
                yield return Walk(outPath, outMarkers, outPath.Length, 0f, m => { voice.Say(data.Line("marker", Mathf.RoundToInt(m.arcValue))); feedback.Chime(); });
                guide.Stop();
                hud.Set(outPath.Length, (outPath.End - outPath.Start).magnitude);

                SetLocked(true);
                SetState(DDGameState.L3_Predict);
                steps.SetActive(1);
                for (int i = 0; i < backMarkers.markers.Count; i++) backMarkers.markers[i].RiseUp(0.35f * i);
                voice.Say(data.Line("turn"));
                yield return Pause(2.5f);
                bool distanceOk = false, displacementOk = false;
                yield return Ask(qDistance, -1, ok => distanceOk = ok);
                yield return Ask(qDisplacement, -1, ok => displacementOk = ok);
                int points = distanceOk && displacementOk ? Cfg.l3BothCorrect : distanceOk || displacementOk ? Cfg.l3PartialCorrect : 0;
                score.Add(2, points, "return-home prediction");
                steps.SetInfo(distanceOk && displacementOk ? data.Line("bothCorrect", points) : data.Line("partial", points));
                SetLocked(false);

                SetState(DDGameState.L3_Back);
                steps.SetActive(0);
                board.Clear(data.Line("backBoard"));
                guide.Follow(backPath);
                voice.Say(data.Line("back"));
                yield return Walk(backPath, backMarkers, backPath.Length, 0f, m =>
                {
                    int d = Mathf.RoundToInt(m.arcValue);
                    int s = Mathf.RoundToInt((backPath.PointAt(m.arcValue - backPath.arcOffset) - outPath.Start).magnitude);
                    voice.Say(data.Line("pair", d, s));
                    feedback.Chime();
                });
                EndMeasuring(backPath);

                SetState(DDGameState.L3_Result);
                steps.SetActive(2);
                hud.Set(outPath.Length + backPath.Length, (backPath.End - outPath.Start).magnitude);
                trail.SetVisible(true);
                arrow.strongGlow = true;
                results.ShowPair(resultPanelPosition, resultPanelYaw, "TOTAL DISTANCE", Mathf.RoundToInt(outPath.Length + backPath.Length) + " m",
                    "DISPLACEMENT", Mathf.RoundToInt((backPath.End - outPath.Start).magnitude) + " m", data.Line("final"));
                steps.ShowMini3(true);
                steps.RenderMini(3, miniViewFrom[2] + new Vector3(0f, 6f, 0f), miniViewAt[2]);
                steps.ShowBanner(data.Line("banner"));
                steps.SetInfo(Summary(2));
                voice.Say(data.Line("final"), 0f, data.Clip("final"));
                DDSaveProgress.SaveLevel(2, score.score[2], score.Stars(2));
                steps.ShowActions(("Finish", "next"), ("Replay level", "replay"));
                yield return WaitFor("next", "replay");
                steps.HideActions();
            }
            while (lastCommand == "replay");
        }

        IEnumerator Complete()
        {
            SetState(DDGameState.Complete);
            ResetUi();
            board.Clear(levels[2].Line("completeBoard"));
            int[] stars = { score.Stars(0), score.Stars(1), score.Stars(2) };
            results.ShowFinal(finalPanelPosition, finalPanelYaw, levels.Select(l => l.levelName).ToArray(), score.score, score.maximum, stars, score.Total);
            DDSaveProgress.SaveComplete(score.Total);
            voice.Say(levels[2].Line("complete", score.Total));
            Finished = true;
            yield return WaitFor("replaygame", "nextscene");
            results.Hide();
            Finished = false;
        }

        // ------------------------------------------------------------------ helpers
        IEnumerator Ask(DDQuestionData q, int level, Action<bool> after)
        {
            board.ShowQuestion(q);
            voice.Say(q.prompt);
            yield return WaitFor("answer");
            int choice = Mathf.Clamp(lastIndex, 0, q.options.Length - 1);
            bool ok = q.IsCorrect(choice);
            board.MarkResult(q.correctIndex, choice);
            board.Lock();
            DDEventBus.RaiseAnswer(q.questionId, choice, ok);
            if (ok) { feedback.Correct(); if (level >= 0) score.Add(level, q.points, q.questionId); }
            else feedback.Wrong();
            steps.SetInfo(q.Explain(choice));
            voice.Say(q.Explain(choice));
            after?.Invoke(ok);
            hud.SetScore(score.Total);
            yield return Pause(ok ? 2.2f : 3.5f);
        }

        /// <summary>
        /// Tracks the walker along 'path' until 'stopArc'. The shown distance is the projected arc length:
        /// monotonic, searched only near the current position so it cannot jump or skip backwards.
        /// </summary>
        IEnumerator Walk(DDPath path, PathMarkerSpawner markers, float stopArc, float from, Action<DistanceMarker> onMarker)
        {
            ActivePath = path;
            Progress = from;
            lastShown = path.arcOffset + from;
            while (true)
            {
                if (autoWalk || (desktop != null && desktop.AutoWalkHeld)) AutoStep(path, stopArc);
                float s = path.Project(head.position, out float lateral, Progress - 1f, Progress + 2.5f);
                if (s > Progress) Progress = Mathf.Min(s, stopArc);
                float shown = path.arcOffset + Progress;
                if (shown < lastShown) MaxShownDistanceDrop = Mathf.Max(MaxShownDistanceDrop, lastShown - shown);
                lastShown = shown;
                hud.Set(shown, displacement.Magnitude);
                if (markers != null) foreach (var m in markers.Reach(shown)) onMarker?.Invoke(m);
                Footsteps(path.surface);
                bool atEnd = stopArc >= path.Length - 0.01f;
                // A real walker arrives within 0.3 m; the scripted auto-walker walks all the way so the odometer can be checked exactly.
                float arrive = autoWalk ? 0.005f : 0.3f;
                if (Progress >= stopArc - arrive && (!atEnd || lateral < path.width * 0.5f + 1.1f)) break;
                yield return null;
            }
            Progress = stopArc;
            if (markers != null) foreach (var m in markers.Reach(path.arcOffset + stopArc)) onMarker?.Invoke(m);
            hud.Set(path.arcOffset + stopArc, displacement.Magnitude);
        }

        void AutoStep(DDPath path, float stopArc)
        {
            float next = Mathf.Min(Progress + autoWalkSpeed * Time.deltaTime, stopArc);
            var target = path.PointAt(next);
            var delta = DDPath.Flat(target - head.position);
            float limit = autoWalkSpeed * Time.deltaTime * 3f + 0.01f;
            if (delta.magnitude > limit) delta = delta.normalized * limit;
            rig.transform.position += delta;
        }

        void BeginMeasuring(Vector3 start)
        {
            odometer.Begin(head.position);
            displacement.Begin(start);
            trail.Begin(head.position);
            trail.SetVisible(true);
            lastOdometer = 0f;
            footstepMeters = 0f;
        }

        void EndMeasuring(DDPath path)
        {
            guide.Stop();
            odometer.Stop();
            trail.Stop();
            LastWalkOdometer = odometer.Distance;
            LastWalkDisplacement = displacement.Magnitude;
            Debug.Log("[DD] Walked " + path.pathId + ": arc " + path.Length.ToString("0.00") + " m, odometer " + odometer.Distance.ToString("0.00") + " m, displacement " + displacement.Magnitude.ToString("0.00") + " m");
        }

        void Footsteps(string surface)
        {
            float d = odometer.Distance - lastOdometer;
            lastOdometer = odometer.Distance;
            footstepMeters += Mathf.Max(0f, d);
            if (footstepMeters >= 0.7f) { footstepMeters = 0f; feedback.Footstep(surface); }
        }

        void SetLocked(bool on)
        {
            if (locomotion != null) locomotion.locked = on;
            if (desktop != null) desktop.locked = on;
        }

        void SetSignposts(bool interactable, int selected)
        {
            for (int i = 0; i < signpostArrows.Length; i++)
            {
                if (signpostArrows[i] == null) continue;
                signpostArrows[i].SetInteractable(interactable);
                signpostArrows[i].SetLook(i == selected ? AnswerButton.Look.Selected : AnswerButton.Look.Normal);
            }
        }

        string Summary(int level)
        {
            int stars = score.Stars(level);
            return "Level " + (level + 1) + " score: " + score.score[level] + " / " + score.maximum[level] + "   " + new string('*', stars) + new string('-', 3 - stars) + " (" + stars + " of 3 stars)";
        }

        public PathMarkerSpawner Markers(string pathId) => markerSets.FirstOrDefault(m => m != null && m.path != null && m.path.pathId == pathId);
        static string Letter(int route) => route == 0 ? "A" : route == 1 ? "B" : "C";
        static float Yaw(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
    }
}

