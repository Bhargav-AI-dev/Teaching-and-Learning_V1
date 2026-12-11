using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using TeachingAndLearning.StudentData;

namespace SpeedTimeGraphFree
{
    public enum Part { Intro, Demo, DemoFree, Q1, Q2, Q3, FinalCheck, Result, TopicComplete }
    public enum Mode { Edit, Run, Review, Complete }

    /// <summary>
    /// INTRO -> DEMO (1 shared graph) -> Q1 -> Q2 -> Q3 (3 graphs each) -> FINAL CHECK -> ROUTING.
    /// Every part is EDIT -> RUN -> REVIEW -> edit again; RUN is the check. Switching parts only loads data:
    /// the three vehicles in the TripleVehicleArena are never destroyed or re-created.
    /// </summary>
    public class GameFlowManager : MonoBehaviour
    {
        public TextAsset data;
        public string nextTopicSceneName = "";
        public GraphController graph;
        public TripleVehicleArena arena;
        public PlaybackController playback;
        public PopupManager popup;
        public FinalCheckManager finalCheck;
        public ProveItReplay proof;
        public FeedbackPresenter feedback;
        public ChecklistPanel checklist;
        public GraphWorldLinks links;
        public AudioCues sounds;

        [NonSerialized] public QuestionCatalog catalog;
        [NonSerialized] public ProgressState progress = new ProgressState();
        [NonSerialized] public VariantData variant;
        [NonSerialized] public RunResult lastRun;
        public Part part = Part.Intro;
        public Mode mode = Mode.Edit;
        public int hintLevel, hintLane = -1, prediction = -1;
        [NonSerialized] public string message = "";

        readonly Queue<int> remedial = new Queue<int>();
        bool[] finalWording = new bool[3]; int[] finalItems = { 0, 1, 2 };

        /// <summary>The student's checked plan (null: a guest or no plan.json) and session log (null: not recorded).</summary>
        [NonSerialized] public StgActivePlan plan;
        [NonSerialized] public ModuleSessionLogger logger;
        [NonSerialized] public RosterEntry student;
        bool startUsed;

        public bool IsGraphPart => part == Part.Demo || part == Part.DemoFree || part == Part.Q1 || part == Part.Q2 || part == Part.Q3 || part == Part.Intro;
        public int Question => part == Part.Q1 ? 1 : part == Part.Q2 ? 2 : part == Part.Q3 ? 3 : 0;
        public CourseConfig Course => catalog.course;
        /// <summary>Question 1: the car only, Question 2: car + bike, Question 3: all three (the demo and final check show all).</summary>
        public bool LaneActive(int lane) => QuestionRules.LaneActive(Question, lane);
        IEnumerable<int> ActiveLanes => Enumerable.Range(0, 3).Where(LaneActive);

        void Awake() { Initialize(); }
        void Start()
        {
            if (!Application.isPlaying) return;
            // In VR every card that asks the learner something opens straight in front of the eyes (popups place
            // themselves): the final-check question with its options, and the review card, low enough to keep the graph
            // windows above it in view. The banner keeps its place relative to the eyes (seated or standing), like the
            // graph windows; the button bar leans toward the eyes like a desk.
            if (finalCheck.surface && !finalCheck.surface.GetComponent<FrontOfEyes>()) { var f = finalCheck.surface.AddComponent<FrontOfEyes>(); f.distance = 1.5f; f.drop = .45f; }
            if (feedback.reviewCard && !feedback.reviewCard.GetComponent<FrontOfEyes>()) { var f = feedback.reviewCard.AddComponent<FrontOfEyes>(); f.drop = .2f; }
            var head = Camera.main ? Camera.main.transform : null;
            if (head && feedback.bottomBanner)
            {
                var banner = feedback.bottomBanner.canvas.rootCanvas.gameObject;
                if (!banner.GetComponent<FloatingScreen>()) banner.AddComponent<FloatingScreen>().head = head;
            }
            var bar = graph.partTitle ? graph.partTitle.canvas.rootCanvas.GetComponent<FloatingScreen>() : null;
            if (bar) bar.upright = false;
            // Asks who is playing (at once for a guest or an empty roster), then starts.
            StudentPrompt.WhenChosen(s => { if (this != null) { UseStudent(s); ShowIntro(); } });
        }

        /// <summary>Loads the student's plan and opens their session log. A guest (null) plays the standard lesson and is not recorded.</summary>
        public void UseStudent(RosterEntry s)
        {
            logger?.End(SessionStatus.Incomplete);
            student = s; startUsed = false;
            plan = StgPlanLoader.Load(s);
            logger = ModuleSessionLogger.Begin(StgPlanRules.ModuleKey, s, plan?.planId, plan != null ? plan.startLevel : 0);
        }

        void NewSession()
        {
            if (student != null && (logger == null || !logger.Open)) logger = ModuleSessionLogger.Begin(StgPlanRules.ModuleKey, student, plan?.planId, 0);
        }

        int RunsAllowed(int q) => plan != null ? plan.Runs(q) : Course.maxRunsPerVariant;
        int HintAfter(int q) => plan != null ? plan.HintAfter(q) : StgPlanRules.DefaultHintAfter;
        bool[] PlanWording() => plan != null ? (bool[])plan.wordingB.Clone() : new bool[3];
        static bool[] Other(bool[] w) => new[] { !w[0], !w[1], !w[2] };

        /// <summary>The demo, or the plan's start question the first time through.</summary>
        Part FirstPart()
        {
            bool skip = !startUsed && plan != null && plan.startLevel > 0;
            startUsed = true;
            return skip ? QuestionPart(plan.startLevel + 1) : Part.Demo;
        }

        public void Initialize()
        {
            if (catalog == null && data) catalog = QuestionCatalog.Load(data.text, s => JsonUtility.FromJson<QuestionCatalog>(s));
            if (variant == null && catalog != null) { variant = catalog.demo; graph.LoadVariant(variant, Course); arena.ApplyVariant(variant, Course); }
        }

        void Change(Part p, Mode m, string why = "")
        {
            part = p; mode = m;
            string line = $"[STGF] {p}/{m} {variant?.id} {why}".TrimEnd();
            Debug.Log(line); progress.Log(line);
            Refresh();
        }

        // ------------------------------------------------------------------ parts
        public void ShowIntro()
        {
            Initialize(); remedial.Clear(); finalWording = PlanWording(); finalItems = new[] { 0, 1, 2 };
            Load(catalog.demo); Change(Part.Intro, Mode.Edit);
            popup.Show("CAR, TRAIN & MOTORCYCLE CHALLENGE",
                "You never drive. You draw speed–time graphs.\nPress RUN and the graph controls every ride:\nheight = speed, slope = acceleration, area = distance.",
                "START", () => StartPart(FirstPart()));
        }

        void Load(VariantData v)
        {
            variant = v; lastRun = null; hintLane = -1; prediction = -1; progress.Runs = 0;
            hintLevel = v.question > 0 ? StgPlanRules.HintLevel(0, HintAfter(v.question)) : 0;    // a plan may show hints from the start
            if (v.question > 0) logger?.LevelStarted();
            if (hintLevel > 0) logger?.HintShown(false, "plan");
            graph.LoadVariant(v, Course); arena.ApplyVariant(v, Course); playback.ResetToStart();
        }

        public void StartPart(Part p, bool newVariant = true)
        {
            Initialize(); popup.Hide(); finalCheck.Hide();
            if (p == Part.Demo || p == Part.DemoFree) { if (p == Part.Demo || variant != catalog.demo) Load(catalog.demo); }
            else
            {
                int q = p == Part.Q1 ? 1 : p == Part.Q2 ? 2 : 3;
                int current = variant != null && variant.question == q ? variant.id[1] - 'A' : -1;
                int index = !newVariant && current >= 0 ? current
                          : plan != null && plan.HasOrder(q) ? plan.NextVariant(q, current)
                          : AdaptiveSelection.Next(q, progress, catalog.VariantCount(q));
                Load(catalog.Variant(q, index));
            }
            Change(p, Mode.Edit, "start");
            if (p == Part.DemoFree) { message = "FREE PLAY: draw any graph — watch all three respond."; Refresh(); return; }
            string tip = plan != null ? StgPlanRules.TipText(plan.Tip(Question)) : "";
            // A question part lists what each vehicle must do, so the questions are read in front of the eyes, not only
            // at the top of the side windows.
            string asks = Question > 0 ? "\n" + string.Join("\n", ActiveLanes.Select(i => $"<b>{Course.vehicles[i]}:</b> {variant.lanes[i].story}")) : "";
            popup.Show(variant.title, (tip.Length > 0 ? variant.idea + "\n" + tip : variant.idea) + asks, "START", () => { popup.Hide(); Refresh(); });
        }

        // ------------------------------------------------------------------ buttons
        public void Run()
        {
            if (!IsGraphPart || popup.Blocking || proof.running) return;
            if (mode == Mode.Run) { playback.TogglePause(); return; }
            foreach (int i in graph.SharedMode ? new[] { 0 } : ActiveLanes.ToArray())
                if (graph.Graph(i).Points.Count < 2) { graph.Toast(graph.SharedMode ? "Add at least 2 points before RUN." : $"Add at least 2 points to the {Course.vehicles[i]} graph."); return; }
            if (part == Part.Q2 && prediction < 0)
            {
                popup.Show("PREDICT FIRST", "Which vehicle will stop farther?\n(Not scored — compare after the run.)", "CAR", () => Predict(0), "BIKE", () => Predict(2));
                return;
            }
            StartRun();
        }
        void Predict(int lane) { prediction = lane; popup.Hide(); progress.Log($"prediction {Course.vehicles[lane]}"); StartRun(); }

        void StartRun()
        {
            progress.Runs++; progress.TotalRuns++;
            Change(part, Mode.Run, $"run {progress.Runs}");
            message = Question == 1 ? "RUN: the car follows its graph." : "RUN: every vehicle follows its own graph.";
            playback.Begin();
        }

        /// <summary>Called by the PlaybackController 0.5 s after the latest graph ends.</summary>
        public void FinishRun()
        {
            var graphs = graph.AllGraphs;
            lastRun = QuestionRules.EvaluateAll(variant, graphs, Course);
            bool demo = part == Part.Demo || part == Part.DemoFree;
            bool pass = lastRun.pass;
            if (!demo) LogRun();
            Change(part, pass ? Mode.Complete : Mode.Review, pass ? "pass" : "fail: " + lastRun.Message);
            foreach (var v in lastRun.vehicles) progress.Log($"{v.vehicle}: {(v.pass ? "pass" : v.firstFailure)} (stop {v.distance:0.#} m)");
            if (demo)
            {
                double d = lastRun.vehicles[0].distance;
                if (part == Part.DemoFree)
                {
                    message = $"CAR {lastRun.vehicles[0].distance:0.#} m · TRAIN {lastRun.vehicles[1].distance:0.#} m · BIKE {lastRun.vehicles[2].distance:0.#} m — each stop = the area under its own graph.";
                    Refresh(); return;
                }
                message = Math.Abs(d - variant.lanes[0].stop) <= Course.stopTolerance
                    ? $"Same graph, same motion: all three stopped at {d:0.#} m."
                    : $"Same graph, same motion: all three stopped at {d:0.#} m. Match the rings to reach {variant.lanes[0].stop:0} m.";
                if (part == Part.Demo)
                {
                    progress.Completed[0] = true; sounds.Pass();
                    popup.Show("DEMO COMPLETE", message + "\nThe vehicles look different, but one graph gives one motion.", "NEXT", Next, "WATCH REPLAY", Replay);
                }
                Refresh(); return;
            }
            if (pass)
            {
                progress.Completed[Question] = true; sounds.Pass();
                message = variant.keySentence;
                string extra = PredictionText();
                popup.Show($"QUESTION {Question} COMPLETE", variant.keySentence + extra, "NEXT", Next, "WATCH REPLAY", Replay);
            }
            else
            {
                sounds.Fail();
                message = lastRun.Message + PredictionText();
                // Hint ladder: run 2 -> segment areas + red marker; run 3 -> dashed outline of one lane.
                int hintBefore = hintLevel;
                hintLevel = Math.Max(hintLevel, StgPlanRules.HintLevel(progress.Runs, HintAfter(Question)));
                if (hintLevel > hintBefore) logger?.HintShown(false, "after_failures");
                hintLane = lastRun.FirstFailure?.lane ?? 0;
                if (progress.Runs >= RunsAllowed(Question))
                {
                    progress.Log($"attempt recorded on {variant.id}");
                    popup.Show("ATTEMPT RECORDED", RunReport() + "\nA new story with new numbers is ready.", "NEW STORY", () => StartPart(part, true));
                    popup.Enlarge(1.5f);
                }
                else
                {
                    // A wrong answer opens the big card in front of the eyes, one line per vehicle, instead of only the small review card.
                    string hint = hintLevel > hintBefore ? (hintLevel == 1 ? "\nHINT: segment areas are now shown; the red ring marks the first mismatch." : $"\nHINT: the dashed outline shows the {Course.vehicles[hintLane]} shape.") : "";
                    popup.Show($"NOT YET · TRY {progress.Runs + 1} OF {RunsAllowed(Question)}", RunReport() + PredictionText() + hint, "TRY AGAIN", EditAgain, "WATCH REPLAY", Replay);
                    popup.Enlarge(1.5f);
                }
            }
            Refresh();
        }

        /// <summary>One graded run for the session log: the first failure, the vehicle, the hint showing, the stop errors and the Question 2 prediction.</summary>
        void LogRun()
        {
            if (logger == null || lastRun == null) return;
            var f = lastRun.FirstFailure;
            int far = ActiveLanes.OrderByDescending(i => lastRun.vehicles[i].distance).First();
            bool q2 = part == Part.Q2;
            logger.Attempt(Question - 1, variant.id, lastRun.pass, f != null ? f.failureCode : "", hintLevel > 0,
                new NamedValue("run", progress.Runs), new NamedValue("hintLevel", hintLevel), new NamedValue("failedLane", f != null ? f.lane : -1),
                new NamedValue("stopCar", (float)lastRun.vehicles[0].stopError), new NamedValue("stopTrain", (float)lastRun.vehicles[1].stopError),
                new NamedValue("stopBike", (float)lastRun.vehicles[2].stopError), new NamedValue("prediction", q2 ? prediction : -1),
                new NamedValue("farthest", q2 ? far : -1));
        }

        /// <summary>One submitted final check for the session log (the answer is the option index in the data, 0 = right).</summary>
        public void LogFinal(int[] items, bool[] wording, int[] answers)
        {
            if (logger == null) return;
            var ids = new List<string>(); var concepts = new List<string>(); var prompts = new List<string>(); var picked = new List<int>(); var right = new List<int>();
            foreach (int slot in items)
            {
                var item = catalog.Item(slot, wording[slot]);
                ids.Add(StgPlanRules.QuestionId(slot, wording[slot])); concepts.Add(StgPlanRules.Concepts[slot]); prompts.Add(item.prompt);
                picked.Add(answers[slot]); right.Add(item.correct);
            }
            logger.Quiz(ids, concepts, prompts, picked, right, "final");
        }

        /// <summary>One line per vehicle of the question: green when right, red with what to fix.</summary>
        string RunReport() => string.Join("\n", ActiveLanes.Select(i => lastRun.vehicles[i].pass
            ? $"<color=#3CDC6E><b>{Course.vehicles[i]}:</b> correct!</color>"
            : $"<color=#FF6B5E><b>{Course.vehicles[i]}:</b></color> {lastRun.vehicles[i].firstFailure}"));

        string PredictionText()
        {
            if (part != Part.Q2 || prediction < 0 || lastRun == null) return "";
            int far = ActiveLanes.OrderByDescending(i => lastRun.vehicles[i].distance).First();
            return $"\nYou predicted {Course.vehicles[prediction]}; {Course.vehicles[far]} went farthest ({lastRun.vehicles[far].distance:0.#} m).";
        }

        public void Next()
        {
            popup.Hide();
            if (part == Part.Intro) { StartPart(Part.Demo); return; }
            if (part == Part.Demo) { StartPart(Part.Q1); return; }   // the demo leads straight to the questions (no free play)
            if (remedial.Count > 0 && (part == Part.Q1 || part == Part.Q2 || part == Part.Q3 || part == Part.Result)) { StartPart(QuestionPart(remedial.Dequeue())); return; }
            switch (part)
            {
                case Part.DemoFree: StartPart(Part.Q1); break;
                case Part.Q1: StartPart(Part.Q2); break;
                case Part.Q2: StartPart(Part.Q3); break;
                default: StartFinalCheck(finalWording, finalItems); break;
            }
        }
        static Part QuestionPart(int q) => q == 1 ? Part.Q1 : q == 2 ? Part.Q2 : Part.Q3;

        public void Replay() { popup.Hide(); if (!IsGraphPart) return; Change(part, Mode.Run, "replay"); playback.Begin(); }
        public void EditAgain() { popup.Hide(); playback.ResetToStart(); Change(part, Mode.Edit, "edit"); }
        public void ResetRun() { if (!IsGraphPart || popup.Blocking) return; playback.ResetToStart(); Change(part, Mode.Edit, "reset"); }
        public void Hint()
        {
            if (Question == 0) { graph.Toast("Match the hollow rings: " + string.Join(" ", variant.lanes[0].solution.Select(p => $"({p.t:0.#},{p.v:0.#})")) + "."); return; }
            int before = hintLevel;
            hintLevel = Math.Min(2, hintLevel + 1);
            if (hintLevel > before) logger?.HintShown(true);
            if (hintLane < 0) hintLane = graph.SelectedLane;
            message = hintLevel == 1 ? "HINT: segment areas are shown. The red ring marks the first mismatch." : $"HINT: the dashed outline shows the {Course.vehicles[hintLane]} shape.";
            Refresh();
        }
        public void GraphEdited()
        {
            logger?.Edited();
            if (mode != Mode.Edit) { playback.ResetToStart(); mode = Mode.Edit; }
            Refresh();
        }

        public void TeacherJump(int target)
        {
            popup.Hide(); finalCheck.Hide(); remedial.Clear();
            Debug.Log("[STGF] teacher jump " + target);
            if (target == 0) StartPart(Part.Demo); else StartPart(QuestionPart(target));
        }

        // ------------------------------------------------------------------ final check + routing
        public void StartFinalCheck(bool wordingB, int[] items) => StartFinalCheck(new[] { wordingB, wordingB, wordingB }, items);

        /// <summary>The final check with a wording per slot (slope, area, crossing): true = B.</summary>
        public void StartFinalCheck(bool[] wording, int[] items)
        {
            popup.Hide(); playback.ResetToStart(); message = "";
            arena.ShowFinalCheck();
            Change(Part.FinalCheck, Mode.Edit, "wording " + string.Concat(wording.Select(w => w ? "B" : "A")));
            finalCheck.Begin(wording, items);
            Refresh();
        }

        public void RouteFinal(bool[] correct, bool[] asked)
        {
            // Items not asked this round keep their earlier (correct) result.
            int score = FinalCheckRouting.Score(correct);
            var route = FinalCheckRouting.Route(correct);
            progress.Log($"final check {score}/3 route {route}");
            Change(Part.Result, Mode.Review, $"{score}/3 {route}");
            if (route == FinalRoute.TopicComplete)
            {
                Change(Part.TopicComplete, Mode.Complete);
                sounds.Pass(); SaveLog(); logger?.End(SessionStatus.Ended);
                popup.Show("TOPIC COMPLETE · 3 / 3", "Height = speed.  Slope = acceleration.\nArea = distance.  Crossing lines = equal speed, not the same place.",
                    string.IsNullOrEmpty(nextTopicSceneName) ? "PLAY AGAIN" : "NEXT TOPIC",
                    () => { if (string.IsNullOrEmpty(nextTopicSceneName)) { progress = new ProgressState(); NewSession(); ShowIntro(); } else SceneManager.LoadScene(nextTopicSceneName); });
                return;
            }
            if (route == FinalRoute.RestartDemo)
            {
                finalWording = Other(PlanWording()); finalItems = new[] { 0, 1, 2 }; remedial.Clear();
                popup.Show("0 / 3 — LET'S REPLAY THE DEMO", "Watch again how one graph controls every ride. New numbers are waiting in every question.", "START DEMO", () => StartPart(Part.Demo));
                return;
            }
            remedial.Clear(); foreach (int q in FinalCheckRouting.QuestionsToReplay(correct)) remedial.Enqueue(q);
            finalWording = Other(PlanWording()); finalItems = FinalCheckRouting.ItemsToReask(correct);   // a re-ask uses the other wording
            string names = string.Join(", ", remedial.Select(q => $"Question {q} ({(q == 1 ? "graph shape" : q == 2 ? "faster or slower" : "all three")})"));
            popup.Show($"FINAL CHECK · {score} / 3", $"Let's revisit {names} with new numbers, then try only the missed items again.", "CONTINUE", () => StartPart(QuestionPart(remedial.Dequeue())));
        }

        // ------------------------------------------------------------------ view
        public void Refresh()
        {
            if (catalog == null || variant == null) return;
            graph.Refresh();
            arena.Refresh(this);
            if (checklist) checklist.Refresh(this);
            if (feedback) feedback.Refresh(this);
        }

        void SaveLog()
        {
            try
            {
                System.IO.Directory.CreateDirectory("Logs/SpeedTimeGraphFree");
                System.IO.File.WriteAllLines("Logs/SpeedTimeGraphFree/progress.txt", progress.Events.Concat(progress.Misconceptions.Select(m => "misconception " + m)));
            }
            catch (Exception) { }
        }
        void OnApplicationQuit() { SaveLog(); logger?.End(SessionStatus.Incomplete); }
        void OnDestroy() { logger?.End(SessionStatus.Incomplete); }
    }
}