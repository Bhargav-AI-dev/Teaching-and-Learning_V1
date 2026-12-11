using System;
using System.Collections;
using System.Collections.Generic;
using DistanceTimeGraph.Logic;
using TeachingAndLearning.StudentData;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DistanceTimeGraph
{
    /// Runs the topic: WHO IS PLAYING? (when StudentData/roster.json lists students), Introduction, then three levels
    /// (edit, run, complete or attempt recorded and a new course), the final check and its routing. Graph editing is
    /// only possible in the edit states. A named student plays their personalised plan (StudentData/students/<id>/plan.json,
    /// written by the agent in Agent/) and the session is logged for the agent; a guest plays the built-in courses.
    public class GameFlowManager : MonoBehaviour
    {
        [Header("Data")]
        public DtgCatalog catalog;
        public ProgressData progress = new ProgressData();

        [Header("Systems")]
        public LevelManager level;
        public AdaptiveVariantManager variants;
        public GraphEditor graph;
        public GraphPlaybackController playback;
        public CarMotionController car;
        public CarPreviewController preview;
        public GhostReplayController ghosts;
        public TimedBridgeController bridge;
        public RearCarCameraController rearCamera;

        [Header("Interface")]
        public ActivityPanel activity;
        public ControlConsole console;
        public PopupPanel popup;
        public DimVeil veil;
        public AssessmentManager assessment;

        [Header("Students (StudentData folder, see Agent/README.md)")]
        [Tooltip("Ask WHO IS PLAYING? at the start when StudentData/roster.json lists students. Off: always a guest.")]
        public bool askWhoIsPlaying = true;

        [Header("Next topic")]
        public UnityEvent NextTopicRequested = new UnityEvent();
        [Tooltip("Loaded after TOPIC COMPLETE when set (and in Build Settings). Falls back to the catalog's value.")]
        public string nextTopicSceneName = "";

        public GameState State { get; private set; } = GameState.Introduction;
        public VariantSpec Current { get; private set; }
        public int LevelIndex { get; private set; }

        static readonly string[] Lessons =
        {
            "An upward graph segment moved the car away from the start.",
            "A horizontal graph segment kept the car at the same distance while time continued.",
            "A descending distance-from-start graph made the car return toward the start.",
        };

        bool replaying;          // a replay started from the console or a popup
        GraphModel savedGraph;   // the learner's graph while an older attempt is replayed
        AttemptRecord lastAttempt;

        // Personalisation
        RosterEntry student;                     // null = guest
        SessionPlan plan;                        // the student's plan (already made safe), null = built-in courses
        List<AssessmentQuestion> bank;
        SessionLogger logger;                    // null for a guest
        StudentPicker picker;
        Transform legend;
        bool hintShown;                          // the level's hint sentence is on screen for the current course
        readonly int[] failures = new int[3];                      // failed runs per level this session
        readonly HashSet<int> failedLevels = new HashSet<int>();   // levels with a failed run: harder final questions
        readonly HashSet<string> askedQuestions = new HashSet<string>();
        readonly VariantSpec[] passedCourse = new VariantSpec[3];  // the course each level was last completed on
        readonly List<int> practise = new List<int>();             // levels the final check sent back, in order

        static readonly LevelPlan BuiltInLevel = new LevelPlan();
        /// The current plan's settings for a level (rules, hints, hint sentence), or the built-in ones.
        LevelPlan Settings(int level) => plan?.Level(level) ?? BuiltInLevel;
        RunRules Rules => Settings(LevelIndex).rules;

        void Start()
        {
            UiKit.OnClick(console.run, RunGraph);
            UiKit.OnClick(console.pause, TogglePause);
            UiKit.OnClick(console.edit, EditGraph);
            UiKit.OnClick(console.replay, ReplayLatest);
            UiKit.OnClick(console.reset, ResetLevel);
            UiKit.OnClick(console.delete, () => graph.DeleteSelected());
            graph.Changed += OnGraphChanged;
            graph.Changed += () => logger?.Edited();
            graph.SelectionChanged += RefreshConsole;
            assessment.Close();
            ChooseStudent();
        }

        void OnApplicationQuit() => logger?.End("incomplete");
        void OnDestroy() => logger?.End("incomplete");

        // ---------------- who is playing ----------------

        void ChooseStudent()
        {
            bank = StudentStore.Bank();
            // Picked already in this run (in an earlier module or a previous visit): no need to ask again.
            if (askWhoIsPlaying && CurrentStudent.Chosen) { StartSession(CurrentStudent.Student); return; }
            var roster = askWhoIsPlaying && StudentStore.Available ? StudentStore.Roster() : new List<RosterEntry>();
            if (roster.Count == 0) { StartSession(null); return; }
            popup.Hide();
            veil.SetDim(true);
            if (picker == null) picker = StudentPicker.Create(popup.transform.parent);
            picker.Show(roster, who => { CurrentStudent.Set(who); StartSession(who); });
        }

        void StartSession(RosterEntry who)
        {
            student = who;
            plan = null;
            if (who != null)
            {
                try { plan = StudentStore.Plan(who.id, bank); }
                catch (Exception e) { Debug.LogWarning($"[DTG] plan for {who.id} not used: {e.Message}"); }
                logger = new SessionLogger(who, plan, plan?.startLevel ?? 0);
            }
            variants.UsePlan(plan);
            ShowIntroduction();
        }

        // ---------------- states ----------------

        void SetState(GameState s)
        {
            if (State != s) Dtg.Log($"state {State} -> {s}");
            State = s;
            graph.Editable = GameStates.CanEdit(s) && !replaying;
            preview.Active = graph.Editable && Settings(LevelIndex).hints.previewCar;
            if (!graph.Editable) graph.Select(-1);
            graph.Refresh();
            RefreshConsole();
        }

        void ShowIntroduction()
        {
            SetState(GameState.Introduction);
            veil.SetDim(true);
            int startLevel = plan?.startLevel ?? 0;
            var first = variants.First((LevelKind)startLevel);
            ApplyCourse(startLevel, first);
            SetState(GameState.Introduction);
            string welcome = student == null ? "" : $"<b>Welcome, {(string.IsNullOrEmpty(student.name) ? student.id : student.name)}.</b>" +
                (startLevel > 0 ? $" You start at Level {startLevel + 1}." : "") + "\n";
            popup.Show("DISTANCE FROM START–TIME GRAPH",
                welcome + "The graph is the car's program. Plot points on the graph to move the car.\n\n" +
                "<color=#29DBFF>Rising line</color>: the car moves away from the start.\n" +
                "<color=#FFD63D>Horizontal line</color>: the car stays in one place.\n" +
                "<color=#FF8C1F>Falling line</color>: the car moves back toward the start.",
                Palette.Cyan, ("START", () =>
                {
                    popup.Hide();
                    veil.SetDim(false);
                    for (int i = 0; i < startLevel; i++) progress.levelComplete[i] = true;   // skipped: mastered earlier
                    SetState(GameStates.Edit(startLevel));
                }));
        }

        /// Loads a course: the world layout, a fresh graph at the start point, ghosts of this course only.
        void ApplyCourse(int levelIndex, VariantSpec v, string banner = null)
        {
            LevelIndex = levelIndex;
            Current = v;
            level.Apply(v);
            var model = new GraphModel(catalog.maxTime, catalog.maxDistance, v.start);
            graph.SetModel(model);
            var settings = Settings(levelIndex);
            var hints = settings.hints;
            graph.ReturnHint = v.kind == LevelKind.Returning && hints.returnCallout;
            graph.SegmentColours = hints.segmentColours;
            if (legend == null && graph.plot != null) legend = graph.plot.parent.Find("Legend");
            if (legend != null) legend.gameObject.SetActive(hints.segmentColours);
            graph.SetBridgeBand(v.kind == LevelKind.Waiting && hints.bridgeBand, v.bridgeOpen, v.bridgeClose);
            graph.SetHighlight(-1, null);
            graph.SetCursor(-1f, 0f);
            car.Teleport(v.start);
            preview.SyncFrom(car);
            // World ghosts only for attempts on this exact route; older courses keep their small replay card.
            ghosts.Show(progress.attempts.FindAll(a => a.variantId == v.id));
            string heading = $"LEVEL {levelIndex + 1} · {v.title}";
            string text = v.Instruction + (v.kind == LevelKind.Waiting ? $"\n<b>BRIDGE OPEN {v.bridgeOpen:0}–{v.bridgeClose:0} s</b>" : "");
            if (settings.rules.Any) text += $"\n<color=#FF8C1F><b>RULES: {settings.rules.Describe().ToUpperInvariant()}</b></color>";
            hintShown = !string.IsNullOrEmpty(settings.hintText) && failures[levelIndex] >= settings.hintAfterFailures;
            if (hintShown) text += $"\n<color=#FFD63D>HINT: {settings.hintText}</color>";
            activity.SetActivity(heading, text);
            logger?.CourseLoaded();
            if (hintShown) logger?.HintShown(false, settings.hintText);
            activity.SetBanner(banner, Palette.Blue);
            RefreshCards();
            rearCamera.Follow(car.transform, "LIVE");
            OnGraphChanged();
        }

        void BeginLevel(int levelIndex, VariantSpec v, string banner = null)
        {
            popup.Hide();
            assessment.Close();
            veil.SetDim(false);
            ApplyCourse(levelIndex, v, banner);
            SetState(GameStates.Edit(levelIndex));
        }

        // ---------------- editing ----------------

        void OnGraphChanged()
        {
            var v = Current;
            if (v == null) return;
            var model = graph.Model;
            var judged = LevelRules.Run(model, v, Rules);
            var last = model[model.Count - 1];
            if (!Settings(LevelIndex).hints.prediction)
            {
                activity.SetPrediction("", Palette.SoftInk);
                RefreshConsole();
                return;
            }
            switch (v.kind)
            {
                case LevelKind.Waiting:
                    bool safe = judged.success;
                    bridge.Preview(safe);
                    string arrival = judged.arrivalTime >= 0 ? $"Predicted arrival at {v.bridgeEnd} m: {judged.arrivalTime:0.#} s" : $"The plan does not reach {v.bridgeEnd} m yet";
                    activity.SetPrediction($"{arrival}\nBridge preview: {(safe ? "SAFE" : "NOT SAFE")}", safe ? Palette.Green : Palette.Orange);
                    break;
                case LevelKind.Returning:
                    activity.SetPrediction($"The graph ends at {last.d} m after {last.t} s.", Palette.SoftInk);
                    break;
                default:
                    activity.SetPrediction($"The graph ends at {last.d} m after {last.t} s.", Palette.SoftInk);
                    break;
            }
            RefreshConsole();
        }

        void Update()
        {
            if (Current == null) return;
            // Backward arrows on the road while the selected point (or the running car) returns toward the start.
            bool reversePlan = false;
            if (graph.Editable && graph.Selected > 0 && graph.Model.Slope(graph.Selected - 1) < 0)
            {
                reversePlan = true;
                level.PlaceRoadReturn(graph.Model[graph.Selected - 1].d, graph.Model[graph.Selected].d);
            }
            else if (playback.Playing && car.Reversing)
            {
                reversePlan = true;
                level.PlaceRoadReturn(car.Distance, Mathf.Max(0f, car.Distance - 20f));
            }
            if (!reversePlan) level.ShowRoadReturn(false);

            // The monitor watches the preview car while a point is being placed, otherwise the real car.
            if (preview.Visible) rearCamera.Follow(preview.previewCar.transform, "PREVIEW");
            else rearCamera.Follow(car.transform, replaying || playback.Mode == PlaybackMode.Replay && playback.Playing ? "REPLAY" : "LIVE");

            float t = playback.Playing ? playback.Time : 0f;
            string motion = car.Reversing ? "moving back" : car.Velocity > 0.05f ? "moving away" : "stopped";
            activity.SetStatus($"t = {t:0.0} s   ·   {car.Distance:0.0} m from start   ·   {motion}");
            Keys();
        }

        void RefreshConsole()
        {
            bool edit = GameStates.CanEdit(State) && !replaying;
            bool run = State == GameStates.Run(LevelIndex) && playback.Playing;
            bool anyReplay = replaying && playback.Playing;
            bool hasAttempt = progress.attempts.Exists(a => Current != null && a.variantId == Current.id);
            console.SetStates(
                canRun: edit && graph.Model.Count > 1,
                canPause: run || anyReplay,
                canEdit: run || (anyReplay && GameStates.CanEdit(State)),
                canReplay: edit && hasAttempt,
                canReset: edit,
                canDelete: edit && graph.Selected > 0,
                paused: playback.Paused);
        }

        void RefreshCards() => activity.SetCards(progress.Recent(LevelIndex), catalog.maxTime, catalog.maxDistance);

        // ---------------- console ----------------

        public void RunGraph()
        {
            if (!GameStates.CanEdit(State) || replaying || graph.Model.Count < 2) return;
            var program = graph.Model.Clone();
            var profile = LevelRules.Run(program, Current, Rules);
            graph.SetHighlight(-1, null);
            level.ResetMarkers();
            SetState(GameStates.Run(LevelIndex));
            playback.Play(profile, program, PlaybackMode.Live, () => OnRunFinished(program, profile));
            RefreshConsole();
        }

        public void TogglePause()
        {
            if (!playback.Playing) return;
            if (playback.Paused) playback.Resume();
            else { playback.Pause(); if (!replaying) logger?.Paused(); }
            RefreshConsole();
        }

        /// During a run: stop it and go back to editing (the run is not judged). During a replay: stop the replay.
        public void EditGraph()
        {
            if (replaying) { StopReplay(); return; }
            if (State != GameStates.Run(LevelIndex)) return;
            playback.Stop();
            car.Teleport(Current.start);
            ghosts.Rest();
            SetState(GameStates.Edit(LevelIndex));
        }

        public void ResetLevel()
        {
            if (!GameStates.CanEdit(State) || replaying) return;
            graph.ResetGraph(Current.start);
            car.Teleport(Current.start);
            level.ResetMarkers();
            ghosts.Rest();
            Dtg.Log("level reset");
        }

        /// Replays the newest attempt on this course: its graph, cursor, car and bridge together.
        public void ReplayLatest()
        {
            var a = progress.attempts.FindLast(x => Current != null && x.variantId == Current.id);
            if (a == null || !GameStates.CanEdit(State)) return;
            logger?.Replayed();
            StartReplay(a, StopReplay);
        }

        void StartReplay(AttemptRecord a, System.Action done)
        {
            replaying = true;
            savedGraph ??= graph.Model;
            var shown = new GraphModel(catalog.maxTime, catalog.maxDistance, 0) { points = new List<GraphPoint>(a.points) };
            graph.SetModel(shown);
            if (!a.success) graph.SetHighlight(a.profile.causeSegment, a.profile.headline);
            SetState(State);
            playback.Play(a.profile, shown, PlaybackMode.Replay, () => done?.Invoke());
            RefreshConsole();
        }

        void StopReplay()
        {
            playback.Stop();
            replaying = false;
            if (savedGraph != null) { graph.SetModel(savedGraph); savedGraph = null; }
            graph.SetHighlight(-1, null);
            if (GameStates.CanEdit(State)) car.Teleport(Current.start);
            ghosts.Rest();
            SetState(State);
        }

        // ---------------- results ----------------

        void OnRunFinished(GraphModel program, RunProfile profile)
        {
            var record = new AttemptRecord
            {
                variantId = Current.id,
                level = LevelIndex,
                points = program.ToArray(),
                profile = profile,
                success = profile.success,
                summary = $"{Current.id} · {(profile.success ? "success" : profile.headline)}"
            };
            progress.Record(record);
            lastAttempt = record;
            logger?.Attempt(LevelIndex, Current, Rules, record.points, profile, hintShown);
            if (!profile.success) { failures[LevelIndex]++; failedLevels.Add(LevelIndex); }
            Dtg.Log($"run finished on {Current.id}: {(profile.success ? "SUCCESS" : "FAIL")} - {profile.headline} {profile.detail}");
            RefreshCards();

            if (profile.success)
            {
                progress.levelComplete[LevelIndex] = true;
                progress.completedVariant[LevelIndex] = Current.id;
                passedCourse[LevelIndex] = Current;
                ghosts.Show(progress.attempts.FindAll(a => a.variantId == Current.id));
                ShowComplete();
            }
            else
            {
                // The failed attempt stays on the road as a faded orange ghost until the next course loads.
                ghosts.Show(progress.attempts.FindAll(a => a.variantId == Current.id));
                SetState(GameState.AttemptRecorded);
                StartCoroutine(FailureSequence(record));
            }
        }

        void ShowComplete()
        {
            SetState(GameStates.Complete(LevelIndex));
            veil.SetDim(true);
            bool last = NextLevelIndex() < 0;
            popup.Show($"LEVEL {LevelIndex + 1} COMPLETE", Lessons[LevelIndex], Palette.Green,
                (last ? "FINAL QUESTIONS" : "NEXT LEVEL", NextLevel),
                ("REPLAY SUCCESS", ReplaySuccess));
        }

        void ReplaySuccess()
        {
            popup.Hide();
            veil.SetDim(false);
            StartReplay(lastAttempt, () => { StopReplay(); ShowComplete(); });
        }

        IEnumerator FailureSequence(AttemptRecord record)
        {
            // 1. The car is already frozen safely where the run ended. 2-3. Replay once with the cursor and highlight.
            graph.SetHighlight(record.profile.causeSegment, record.profile.headline);
            if (!Settings(LevelIndex).hints.autoReplay) { ShowAttemptRecorded(record); yield break; }
            yield return new WaitForSeconds(0.9f);
            bool done = false;
            StartReplay(record, () => done = true);
            while (!done) yield return null;
            playback.Stop();
            replaying = false;
            graph.SetHighlight(record.profile.causeSegment, record.profile.headline);
            ShowAttemptRecorded(record);
        }

        void ShowAttemptRecorded(AttemptRecord record)
        {
            SetState(GameState.AttemptRecorded);
            popup.Show("ATTEMPT RECORDED",
                "Observe what happened. Your next challenge will have a different route.\n\n" +
                $"<size=80%><color=#FFB060>{record.profile.headline} {record.profile.detail}</color></size>",
                Palette.Orange,
                ("WATCH RESULT", () => WatchResult(record)),
                ("CONTINUE TO NEW CHALLENGE", () => ContinueAfterFailure(record)));
        }

        void WatchResult(AttemptRecord record)
        {
            popup.Hide();
            logger?.Replayed();
            StartReplay(record, () =>
            {
                playback.Stop();
                replaying = false;
                ShowAttemptRecorded(record);
            });
        }

        void ContinueAfterFailure(AttemptRecord record)
        {
            savedGraph = null;
            var failed = Current;
            var next = variants.AfterFailure(failed);
            BeginLevel(LevelIndex, next, $"NEW ROUTE · {next.place.ToUpperInvariant()}");
        }

        /// The level after this one: the next level, or while practising after the final check, the next level sent
        /// back. -1 when the final check comes next.
        int NextLevelIndex()
        {
            if (practise.Count > 0)
            {
                int i = practise.IndexOf(LevelIndex);
                return i >= 0 && i + 1 < practise.Count ? practise[i + 1] : -1;
            }
            return LevelIndex < 2 ? LevelIndex + 1 : -1;
        }

        void NextLevel()
        {
            int n = NextLevelIndex();
            if (n >= 0)
            {
                BeginLevel(n, variants.First((LevelKind)n, practise.Count > 0 ? passedCourse[n] : null));
                return;
            }
            // Every level done: the final check, on all three levels, or after practice only on the practised ones.
            var levels = practise.Count > 0 ? new List<int>(practise) : new List<int> { 0, 1, 2 };
            practise.Clear();
            OpenFinalCheck(levels);
        }

        void OpenFinalCheck(List<int> levels)
        {
            popup.Hide();
            playback.Stop();
            SetState(GameState.FinalAssessment);
            veil.SetDim(true);
            var chosen = Assessment.Pick(bank, plan?.questionIds, levels, failedLevels, askedQuestions);
            if (chosen.Count == 0) { OnAssessmentRoute(new List<int>()); return; }
            var courses = new List<VariantSpec>(passedCourse);
            var shown = chosen.ConvertAll(q => QuestionBank.Fill(q, courses));
            foreach (var q in chosen) askedQuestions.Add(q.id);
            Dtg.Log($"final check on levels {string.Join(",", levels.ConvertAll(l => l + 1))}: {string.Join(", ", chosen.ConvertAll(q => q.id))}");
            logger?.QuestionsShown(shown.ConvertAll(q => q.id));
            assessment.AnswerChosen = (q, o) => logger?.AnswerPicked(q.id, o);
            assessment.askConfidence = ConfidenceAsk.Enabled(logger);
            assessment.ConfidenceChosen = (q, level) => logger?.Confidence(q.id, level);
            assessment.Open(shown, progress.answers, OnAssessmentRoute, (qs, answers, missed) =>
            {
                logger?.Quiz(qs, answers, missed);
                SetState(GameState.AssessmentResult);
            });
        }

        // ---------------- assessment routing ----------------

        /// All correct: the next topic. Otherwise each missed question's level is practised again on a new route (in level
        /// order, nothing else is reset), followed by new questions on those levels.
        void OnAssessmentRoute(List<int> missed)
        {
            SetState(GameState.NextTopicOrReview);
            Dtg.Log($"assessment route: {Assessment.RouteName(missed)}");
            if (missed.Count > 0)
            {
                progress.ResetLevels(missed);
                ghosts.Clear();
                practise.Clear();
                practise.AddRange(missed);
                int first = missed[0];
                BeginLevel(first, variants.First((LevelKind)first, passedCourse[first]), "PRACTICE · NEW ROUTE");
                return;
            }
            logger?.End("ended");
            NextTopicRequested?.Invoke();
            string scene = !string.IsNullOrEmpty(nextTopicSceneName) ? nextTopicSceneName : catalog.nextTopicSceneName;
            if (!string.IsNullOrEmpty(scene) && Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
            else if (NextTopicRequested.GetPersistentEventCount() == 0)
            {
                assessment.Close();
                popup.Show("TOPIC COMPLETE", "You understand how graph shape controls straight-line motion.\n\nThe next topic will open here once it is assigned.", Palette.Green);
            }
        }

        // ---------------- keyboard fallback (Editor play-testing) ----------------

        void Keys()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
            {
                if (popup.IsOpen) { if (popup.Primary != null) popup.Primary.onClick.Invoke(); }
                else RunGraph();
            }
            // Keys chosen so they do not clash with the XR Device Simulator (WASD, Q/E, Tab, Space, G, T/Y, mouse).
            if (k.pKey.wasPressedThisFrame) TogglePause();
            if (k.escapeKey.wasPressedThisFrame) EditGraph();
            if (k.backspaceKey.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame) graph.DeleteSelected();
            if (k.homeKey.wasPressedThisFrame) ResetLevel();
            if (!graph.Editable) return;
            int n = graph.Model.Count;
            if (k.rightBracketKey.wasPressedThisFrame && n > 1) graph.Select(graph.Selected <= 0 ? 1 : graph.Selected % (n - 1) + 1);
            if (k.leftBracketKey.wasPressedThisFrame && n > 1) graph.Select(graph.Selected <= 1 ? n - 1 : graph.Selected - 1);
            if (k.insertKey.wasPressedThisFrame)
            {
                var last = graph.Model[graph.Model.Count - 1];
                int i = graph.Model.Add(last.t + 2, last.d);
                if (i > 0) { graph.Select(i); graph.Refresh(); OnGraphChanged(); }
            }
            if (k.upArrowKey.wasPressedThisFrame) graph.Nudge(0, GraphModel.DistanceStep);
            if (k.downArrowKey.wasPressedThisFrame) graph.Nudge(0, -GraphModel.DistanceStep);
            if (k.rightArrowKey.wasPressedThisFrame) graph.Nudge(GraphModel.TimeStep, 0);
            if (k.leftArrowKey.wasPressedThisFrame) graph.Nudge(-GraphModel.TimeStep, 0);
        }
    }
}
