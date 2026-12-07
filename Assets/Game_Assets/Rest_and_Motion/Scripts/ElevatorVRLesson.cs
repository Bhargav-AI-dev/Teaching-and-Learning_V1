using System;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.RestAndMotion
{
    /// <summary>
    /// Rest and Motion, 3 levels:
    /// 1 Which lift is moving? (watch two lifts from the plaza outside),
    /// 2 Inside the moving lift (ride, then: at rest relative to the lift?),
    /// 3 Emergency free fall (who moved relative to the ground?).
    /// A wrong answer explains and replays the level's scene, then asks a new question on the same idea: the next wording,
    /// Level 1 with a freshly picked moving lift, Levels 2-3 with the buttons reshuffled so the right one changes place.
    /// A right answer fades to the next level.
    /// Every answer is logged for the personalisation agent. At session start the game reads the student's plan
    /// (StudentData/students/&lt;id&gt;/rest_and_motion/plan.json, RestMotionPlan.cs): a difficulty tier per level
    /// (RestMotionRules), the start level and 3 concept questions asked after Level 3. No plan, a guest or an unreadable
    /// plan: tier 1 everywhere from Level 1 and no concept questions (the game as it was).
    /// </summary>
    public sealed class ElevatorVRLesson : MonoBehaviour
    {
        public enum Stage { L1Intro, L1Watch, L1Ask, L2Intro, L2Ride, L2Ask, L3Intro, L3Fall, L3Ask, Quiz, Complete }
        public const string ModuleKey = "rest_and_motion";

        [Header("World")]
        public LiftCar car;
        public FreeFallSequence fall;
        public ScreenFade fade;
        public Transform exterior;
        public Camera eye;
        public Transform rig;
        public ElevatorDesktopPlayer desktop;
        public Transform plazaAnchor;
        public Vector3 plazaWalkSize = new Vector3(9f, 4f, 7f);
        public Transform liftA;
        public Transform liftB;
        public float twinLiftTravel = 22.4f;

        [Header("Cabin board")]
        public TMP_Text progress;
        public TMP_Text prompt;
        public TMP_Text feedback;
        public Renderer[] stepBadges = new Renderer[3];
        public TMP_Text[] stepLabels = new TMP_Text[3];

        [Header("Pop-up")]
        public GameObject popup;
        public Transform popupPlazaAnchor;
        public Transform popupCabinAnchor;
        public TMP_Text popupTitle;
        public TMP_Text popupText;
        public TMP_Text popupFeedback;
        public ElevatorVRInteractable startButton;
        public ElevatorVRInteractable[] answers = new ElevatorVRInteractable[3];
        public ElevatorVRInteractable[] targets;

        [Header("Testing")]
        public bool freePlay;
        public int forcedMovingLift = -1;

        public Stage CurrentStage { get; private set; }
        public int Score { get; private set; }
        public bool MovingIsB { get; private set; }
        public bool AnswerLocked { get; private set; }
        public bool Fading => fadePhase != 0;
        public float MovingLiftHeight { get; private set; }
        public ElevatorVRInteractable Landmark => null;
        public ModuleSessionLogger Logger { get; private set; }
        /// <summary>The checked plan of this session (defaults without one).</summary>
        public RestMotionActivePlan ActivePlan => plan;
        /// <summary>The reference asked about in a level's current question (RestMotionRules: 0 standard, 1 the other).</summary>
        public int Frame(int level) => level >= 0 && level < frame.Length ? frame[level] : 0;
        public int QuizScore { get; private set; }

        // Each level's question wordings, captions, right answers and failure codes per tier: RestMotionRules.
        RestMotionActivePlan plan = RestMotionActivePlan.Default();
        readonly int[] frame = new int[3];
        int quizIndex;
        readonly List<int> quizAnswers = new List<int>();

        readonly bool[] firstTry = { true, true, true };
        readonly int[] asks = new int[3];           // questions asked per level: picks the wording
        readonly int[] slotAnswer = { 0, 1, 2 };    // the answer behind each button
        readonly System.Random shuffle = new System.Random();
        Vector3 cabinRigPosition;
        Quaternion cabinRigRotation;
        Bounds cabinWalk;
        bool cabinPoseKnown;
        float liftABase, liftBBase;
        float watchTime;
        int rideFrom = -1;
        int rideFloors;
        RosterEntry student;
        bool studentKnown;
        float waitTimer;
        Action afterWait;
        int fadePhase;
        float fadeTime;
        Action fadeMiddle;
        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Done = new Color(0.2f, 0.75f, 0.35f);
        static readonly Color Active = new Color(0.18f, 0.44f, 0.88f);
        static readonly Color Pending = new Color(0.2f, 0.24f, 0.32f);

        void Awake() { InitializeLesson(); }
        void Start() { StudentPrompt.WhenChosen(UseStudent); }
        void Update() { Tick(Time.deltaTime); }
        void OnApplicationQuit() { Logger?.End(SessionStatus.Incomplete); }
        void OnDestroy() { Logger?.End(SessionStatus.Incomplete); }

        /// <summary>Who is playing (null: a guest, never recorded). Starts their session with their plan.</summary>
        public void UseStudent(RosterEntry who)
        {
            student = who;
            studentKnown = true;
            ResetGame();
        }

        /// <summary>A new session: reads the student's plan (every session start, so PLAY AGAIN picks up a new one).</summary>
        void NewSession()
        {
            Logger?.End(SessionStatus.Incomplete);
            plan = RestMotionPlanLoader.Load(student) ?? RestMotionActivePlan.Default();
            Logger = ModuleSessionLogger.Begin(ModuleKey, student, plan.planId, plan.startLevel);
            Logger?.LevelStarted();
        }

        int Tier(int level) => plan.Tier(level);

        /// <summary>The variant logged for a level at tier 1: Level 1 the lift that moved.</summary>
        public static string VariantId(int level, bool movingIsB) => RestMotionRules.VariantId(level, 1, 0, movingIsB);

        /// <summary>The failure code of a tier-1 answer ("" when right), as the agent's rest_and_motion module reads it.</summary>
        public static string WrongReason(int level, int answer, bool movingIsB) => RestMotionRules.WrongReason(level, 1, 0, answer, movingIsB);

        public void InitializeLesson()
        {
            if (!cabinPoseKnown && rig != null)
            {
                cabinRigPosition = rig.position;
                cabinRigRotation = rig.rotation;
                if (desktop != null) cabinWalk = desktop.walkBounds;
                cabinPoseKnown = true;
            }
            if (liftA != null) liftABase = liftA.localPosition.y;
            if (liftB != null) liftBBase = liftB.localPosition.y;
            if (car != null)
            {
                car.Initialise();
                car.Arrived -= OnArrived; car.Arrived += OnArrived;
                car.Departed -= OnDeparted; car.Departed += OnDeparted;
            }
            if (fall != null) { fall.Finished -= OnFallFinished; fall.Finished += OnFallFinished; }
            ResetGame();
        }

        /// <summary>Back to Level 1 at once (no fade).</summary>
        public void ResetGame()
        {
            if (studentKnown) NewSession();
            Score = 0;
            QuizScore = 0;
            quizIndex = 0;
            quizAnswers.Clear();
            for (int i = 0; i < firstTry.Length; i++) { firstTry[i] = true; asks[i] = 0; frame[i] = 0; }
            waitTimer = 0f; afterWait = null;
            if (fadePhase != 1) { fadePhase = 0; if (fade != null) fade.SetAlpha(0f); }
            if (fall != null) fall.Clear();
            SetLift(liftA, liftABase, 0f);
            SetLift(liftB, liftBBase, 0f);
            switch (plan.startLevel)
            {
                case 1: EnterLevel2(); break;
                case 2: EnterLevel3(); break;
                default: EnterLevel1(); break;
            }
        }

        // ---------------- per-frame ----------------
        public void Tick(float dt)
        {
            if (fadePhase == 1)
            {
                fadeTime += dt;
                if (fade != null) fade.SetAlpha(fadeTime / 0.4f);
                if (fadeTime >= 0.4f)
                {
                    var middle = fadeMiddle; fadeMiddle = null;
                    middle?.Invoke();
                    fadePhase = 2; fadeTime = 0f;
                }
            }
            else if (fadePhase == 2)
            {
                fadeTime += dt;
                if (fade != null) fade.SetAlpha(1f - fadeTime / 0.4f);
                if (fadeTime >= 0.4f) { fadePhase = 0; if (fade != null) fade.SetAlpha(0f); }
            }
            if (waitTimer > 0f)
            {
                waitTimer -= dt;
                if (waitTimer <= 0f) { var next = afterWait; afterWait = null; next?.Invoke(); }
            }
            if (CurrentStage == Stage.L1Watch || CurrentStage == Stage.L1Ask)
            {
                watchTime += dt;
                AnimateTwinLifts();
                if (CurrentStage == Stage.L1Watch && watchTime >= RestMotionRules.WatchSeconds(Tier(0))) AskLevel1();
            }
            if (CurrentStage == Stage.L3Fall && fall != null) fall.Step(dt);
        }

        void Wait(float seconds, Action next) { waitTimer = Mathf.Max(0.001f, seconds); afterWait = next; }
        void FadeThen(Action middle) { fadePhase = 1; fadeTime = 0f; fadeMiddle = middle; }

        // ---------------- Level 1 ----------------
        void EnterLevel1()
        {
            if (car != null) car.ResetTo(1);
            MovingLiftHeight = 0f;
            SetLift(liftA, liftABase, 0f);
            SetLift(liftB, liftBBase, 0f);
            if (plazaAnchor != null) PlaceRig(plazaAnchor.position, plazaAnchor.rotation, new Bounds(plazaAnchor.position, plazaWalkSize));
            AttachPopup(popupPlazaAnchor);
            CurrentStage = Stage.L1Intro;
            ShowIntro("LEVEL 1 - Which lift is moving?", "You are outside the building, looking at Lift A and Lift B.\nOne of them is going to move. Watch both, then answer.\nPress START.", "START");
            SetBoard("Level 1: watch the two lifts from outside.", "");
        }

        void StartLevel1Watch()
        {
            watchTime = 0f;
            SetLift(liftA, liftABase, 0f);
            SetLift(liftB, liftBBase, 0f);
            HidePopup();
            Logger?.LevelStarted();
            CurrentStage = Stage.L1Watch;
            SetBoard("Watch Lift A and Lift B.", "");
        }

        /// <summary>Which lift moves: random (or the test's forced lift). Picked again for every replay after a wrong answer.</summary>
        void PickMovingLift() { MovingIsB = forcedMovingLift >= 0 ? forcedMovingLift == 1 : UnityEngine.Random.value > 0.5f; }

        void RewatchLevel1()
        {
            PickMovingLift();
            StartLevel1Watch();
        }

        void AskLevel1()
        {
            CurrentStage = Stage.L1Ask;
            frame[0] = 0;
            Ask(0, RestMotionRules.Prompt(0, Tier(0), 0, asks[0]), RestMotionRules.Captions(0, 0, asks[0], 0), false);
        }

        void AnimateTwinLifts()
        {
            RestMotionRules.LiftHeights(Tier(0), watchTime, twinLiftTravel, out float moving, out float other);
            MovingLiftHeight = moving;
            SetLift(MovingIsB ? liftB : liftA, MovingIsB ? liftBBase : liftABase, moving);
            SetLift(MovingIsB ? liftA : liftB, MovingIsB ? liftABase : liftBBase, other);
        }

        static void SetLift(Transform lift, float baseY, float height)
        {
            if (lift == null) return;
            var p = lift.localPosition; p.y = baseY + height; lift.localPosition = p;
        }

        // ---------------- Level 2 ----------------
        void EnterLevel2()
        {
            SetLift(liftA, liftABase, 0f);
            SetLift(liftB, liftBBase, 0f);
            if (car != null) car.ResetTo(1);
            PlaceRig(cabinRigPosition, cabinRigRotation, cabinWalk);
            AttachPopup(popupCabinAnchor);
            CurrentStage = Stage.L2Intro;
            ShowIntro("LEVEL 2 - Inside the moving lift", "You are inside the lift now.\nPress START, then press any floor button on the panel (right wall) and ride.\nWatch the panel and the walls next to you.", "START");
            SetBoard("Level 2: ride the lift.", "");
        }

        void StartLevel2Ride()
        {
            rideFrom = -1;
            HidePopup();
            Logger?.LevelStarted();
            CurrentStage = Stage.L2Ride;
            SetBoard("Press any floor button at least 2 floors away and ride.", "Watch the panel beside you while the city slides past.");
        }

        void OnDeparted(int from, int to)
        {
            if (CurrentStage == Stage.L2Ride && rideFrom < 0) rideFrom = from;
        }

        void OnArrived(int floor)
        {
            if (CurrentStage != Stage.L2Ride) return;
            if (rideFrom >= 0 && Mathf.Abs(floor - rideFrom) >= 2)
            {
                rideFloors = Mathf.Abs(floor - rideFrom);
                rideFrom = -1;
                SetBoard("Floor " + LiftCar.FloorName(floor) + ".", "");
                Wait(1.5f, () =>
                {
                    CurrentStage = Stage.L2Ask;
                    frame[1] = RestMotionRules.PickFrame(1, Tier(1), shuffle.Next);
                    Ask(1, RestMotionRules.Prompt(1, Tier(1), frame[1], asks[1]), RestMotionRules.Captions(1, frame[1], asks[1], rideFloors), true);
                });
            }
            else
            {
                rideFrom = -1;
                SetBoard("That ride was very short.", "Choose a floor at least 2 floors away.");
            }
        }

        // ---------------- Level 3 ----------------
        void EnterLevel3()
        {
            if (fall != null) fall.Clear();
            if (car != null) car.ResetTo(LiftLogic.MaxFloor);
            PlaceRig(cabinRigPosition, cabinRigRotation, cabinWalk);
            AttachPopup(popupCabinAnchor);
            CurrentStage = Stage.L3Intro;
            ShowIntro("LEVEL 3 - Emergency free fall", "You are at floor 12. The lift is making strange noises...\nPress START and hold on to the rail.", "START");
            SetBoard("Level 3: emergency.", "");
        }

        void StartFall()
        {
            HidePopup();
            Logger?.LevelStarted();
            CurrentStage = Stage.L3Fall;
            SetBoard("EMERGENCY! The cable has snapped!", "The lift falls freely. Watch the city and the loose ball and clipboard.");
            if (fall != null) fall.Begin();
        }

        void OnFallFinished()
        {
            if (car != null) car.EndEmergency(0);
            SetBoard("The safety brakes stopped the lift at the ground floor.", "");
            Wait(1f, () =>
            {
                CurrentStage = Stage.L3Ask;
                frame[2] = RestMotionRules.PickFrame(2, Tier(2), shuffle.Next);
                Ask(2, RestMotionRules.Prompt(2, Tier(2), frame[2], asks[2]), RestMotionRules.Captions(2, frame[2], asks[2], 0), true);
            });
        }

        // ---------------- answers ----------------
        /// <summary>The right answer of a level's current question, as logged (RestMotionRules.RightAnswer).</summary>
        public int RightAnswer(int level) => RestMotionRules.RightAnswer(level, frame[level], MovingIsB);

        /// <summary>The button showing an answer (-1 when not shown).</summary>
        public int SlotFor(int answer) => Array.IndexOf(slotAnswer, answer);

        /// <summary>
        /// Shows a level's question with its captions (listed by answer). The first ask keeps the listed order; a retry with
        /// `reshuffle` mixes the buttons so the right answer sits on a different button than last time.
        /// </summary>
        void Ask(int level, string question, string[] captions, bool reshuffle)
        {
            int n = captions.Length, right = RightAnswer(level), before = SlotFor(right);
            for (int i = 0; i < slotAnswer.Length; i++) slotAnswer[i] = i;
            if (reshuffle && asks[level] > 0 && n > 1)
            {
                do
                {
                    for (int i = n - 1; i > 0; i--) { int j = shuffle.Next(i + 1); int t = slotAnswer[i]; slotAnswer[i] = slotAnswer[j]; slotAnswer[j] = t; }
                } while (SlotFor(right) == before);
            }
            asks[level]++;
            var shown = new string[3];
            for (int i = 0; i < n; i++) shown[i] = captions[slotAnswer[i]];
            ShowQuestion("LEVEL " + (level + 1), question, shown[0], shown[1], shown[2]);
        }

        void Answer(int slot)
        {
            if (AnswerLocked) return;
            int index = slot >= 0 && slot < slotAnswer.Length ? slotAnswer[slot] : slot;
            if (CurrentStage == Stage.Quiz) { AnswerQuiz(index); return; }
            if (CurrentStage != Stage.L1Ask && CurrentStage != Stage.L2Ask && CurrentStage != Stage.L3Ask) return;
            LogAnswer(index);
            int level = CurrentStage == Stage.L1Ask ? 0 : CurrentStage == Stage.L2Ask ? 1 : 2;
            string message = RestMotionRules.Feedback(level, Tier(level), frame[level], index, MovingIsB, rideFloors);
            bool right = index == RightAnswer(level);
            switch (level)
            {
                case 0: if (right) Correct(0, message, EnterLevel2); else Wrong(0, message, RewatchLevel1); break;
                case 1: if (right) Correct(1, message, EnterLevel3); else Wrong(1, message, StartLevel2Ride); break;
                default: if (right) Correct(2, message, FinishLevels); else Wrong(2, message, ReplayFall); break;
            }
        }

        void LogAnswer(int index)
        {
            if (Logger == null) return;
            int level = CurrentStage == Stage.L1Ask ? 0 : CurrentStage == Stage.L2Ask ? 1 : 2;
            int tier = Tier(level);
            string reason = RestMotionRules.WrongReason(level, tier, frame[level], index, MovingIsB);
            string variant = RestMotionRules.VariantId(level, tier, frame[level], MovingIsB);
            var answer = new NamedValue("answer", index);
            var wording = new NamedValue("wording", (asks[level] - 1) % RestMotionRules.Wordings);   // every level has three wordings
            var tierValue = new NamedValue("tier", tier);
            if (level == 0) Logger.Attempt(level, variant, reason == "", reason, false, answer, wording, tierValue, new NamedValue("watchSeconds", Mathf.Round(watchTime * 10f) / 10f));
            else if (level == 1) Logger.Attempt(level, variant, reason == "", reason, false, answer, wording, tierValue, new NamedValue("floors", rideFloors));
            else Logger.Attempt(level, variant, reason == "", reason, false, answer, wording, tierValue);
        }

        void Correct(int level, string message, Action next)
        {
            if (firstTry[level]) Score++;
            AnswerLocked = true;
            SetAnswersVisible(false);
            SetPopupFeedback(message, new Color(0.45f, 1f, 0.55f));
            if (car != null) car.PlayChime();
            Refresh();
            Wait(level == 2 ? 3.5f : 4f, () => { if (level == 2) next(); else FadeThen(next); });
        }

        void Wrong(int level, string message, Action replay)
        {
            firstTry[level] = false;
            AnswerLocked = true;
            SetAnswersVisible(false);
            SetPopupFeedback(message, new Color(1f, 0.75f, 0.35f));
            Wait(3.5f, () => { if (replay == ReplayFall) FadeThen(replay); else replay(); });
        }

        void ReplayFall()
        {
            if (fall != null) fall.Clear();
            if (car != null) car.ResetTo(LiftLogic.MaxFloor);
            StartFall();
        }

        /// <summary>After Level 3: the plan's concept questions, or straight to the score card.</summary>
        void FinishLevels()
        {
            if (plan.questions.Count >= RestMotionPlanLoader.QuestionCount) StartQuiz();
            else ShowComplete();
        }

        // ---------------- concept questions (from the plan) ----------------
        void StartQuiz()
        {
            quizIndex = 0;
            quizAnswers.Clear();
            QuizScore = 0;
            CurrentStage = Stage.Quiz;
            AskQuiz();
        }

        void AskQuiz()
        {
            var q = plan.questions[quizIndex];
            for (int i = 0; i < slotAnswer.Length; i++) slotAnswer[i] = i;   // the bank already varies where the right option sits
            Logger?.QuestionShown(q.id);
            ShowQuestion("CONCEPT CHECK " + (quizIndex + 1) + " OF " + plan.questions.Count, q.prompt,
                q.options.Length > 0 ? q.options[0] : null, q.options.Length > 1 ? q.options[1] : null, q.options.Length > 2 ? q.options[2] : null);
        }

        void AnswerQuiz(int index)
        {
            var q = plan.questions[quizIndex];
            Logger?.AnswerPicked(q.id, index);
            quizAnswers.Add(index);
            bool right = index == q.correct;
            if (right) QuizScore++;
            AnswerLocked = true;
            SetAnswersVisible(false);
            SetPopupFeedback((right ? "Correct! " : "The answer is " + q.options[q.correct] + ". ") + q.explanation,
                right ? new Color(0.45f, 1f, 0.55f) : new Color(1f, 0.75f, 0.35f));
            if (right && car != null) car.PlayChime();
            Refresh();
            Wait(right ? 3.5f : 5f, () =>
            {
                quizIndex++;
                if (quizIndex < plan.questions.Count) AskQuiz();
                else { LogQuiz(); ShowComplete(); }
            });
        }

        void LogQuiz()
        {
            if (Logger == null) return;
            var ids = new List<string>(); var concepts = new List<string>(); var prompts = new List<string>(); var rights = new List<int>();
            foreach (var q in plan.questions) { ids.Add(q.id); concepts.Add(q.concept); prompts.Add(q.prompt); rights.Add(q.correct); }
            Logger.Quiz(ids, concepts, prompts, quizAnswers, rights, "final");
        }

        int LevelsPlayed => 3 - plan.startLevel;

        void ShowComplete()
        {
            CurrentStage = Stage.Complete;
            Logger?.End(SessionStatus.Ended);
            string Mark(int i) => i < plan.startLevel ? "skipped (mastered before)" : firstTry[i] ? "first try" : "after a retry";
            string check = quizAnswers.Count > 0 ? "\nConcept check: " + QuizScore + " / " + quizAnswers.Count : "";
            ShowIntro("GAME COMPLETE - Score " + Score + " / " + LevelsPlayed,
                "Level 1: " + Mark(0) + "\nLevel 2: " + Mark(1) + "\nLevel 3: " + Mark(2) + check +
                "\nMotion depends on the reference point: at rest relative to the lift, moving relative to the building and the ground.", "PLAY AGAIN");
            SetBoard("Game complete: " + Score + " / " + LevelsPlayed + " first try.", "Ride the lift freely, or press PLAY AGAIN.");
        }

        // ---------------- input ----------------
        bool InCabinStage => CurrentStage == Stage.L2Intro || CurrentStage == Stage.L2Ride || CurrentStage == Stage.L2Ask || CurrentStage == Stage.Complete;

        public bool IsAvailable(ElevatorVRInteractable target)
        {
            if (Fading) return false;
            switch (target.action)
            {
                case ElevatorVRInteractable.Action.Answer: return !AnswerLocked && (CurrentStage == Stage.L1Ask || CurrentStage == Stage.L2Ask || CurrentStage == Stage.L3Ask || CurrentStage == Stage.Quiz);
                case ElevatorVRInteractable.Action.Ready: return !StudentPrompt.IsOpen && popup != null && popup.activeSelf && startButton != null && startButton.gameObject.activeSelf;
                case ElevatorVRInteractable.Action.Replay: return true;
                case ElevatorVRInteractable.Action.Bell: return true;
                case ElevatorVRInteractable.Action.Landmark: return false;
                default: return freePlay || InCabinStage;
            }
        }

        public void OnPressed(ElevatorVRInteractable target)
        {
            if (!IsAvailable(target))
            {
                if (target.IsLiftButton && CurrentStage == Stage.L3Fall) SetBoard("EMERGENCY! The buttons are not responding!", "");
                return;
            }
            switch (target.action)
            {
                case ElevatorVRInteractable.Action.Floor: FloorPressed(target.floorNumber); break;
                case ElevatorVRInteractable.Action.Open: car.PressOpen(true); break;
                case ElevatorVRInteractable.Action.Close: car.PressClose(); break;
                case ElevatorVRInteractable.Action.Bell: car.PressBell(); break;
                case ElevatorVRInteractable.Action.Stop: car.PressStop(); SetBoard(car.Logic.Paused ? "STOP: the lift pauses. Press GO to continue." : "Lift running again.", null); break;
                case ElevatorVRInteractable.Action.Go: car.PressGo(); break;
                case ElevatorVRInteractable.Action.Answer: Answer(target.answerIndex); break;
                case ElevatorVRInteractable.Action.Ready:
                    switch (CurrentStage)
                    {
                        case Stage.L1Intro: PickMovingLift(); StartLevel1Watch(); break;
                        case Stage.L2Intro: StartLevel2Ride(); break;
                        case Stage.L3Intro: StartFall(); break;
                        case Stage.Complete: FadeThen(ResetGame); break;
                    }
                    break;
                case ElevatorVRInteractable.Action.Replay: FadeThen(ResetGame); break;
            }
            Refresh();
        }

        public void OnReleased(ElevatorVRInteractable target)
        {
            if (target.action == ElevatorVRInteractable.Action.Open && car != null) car.ReleaseOpen();
        }

        void FloorPressed(int floor)
        {
            var result = car.PressFloor(floor);
            string name = LiftCar.FloorName(floor);
            switch (result)
            {
                case LiftLogic.PressResult.Registered: SetBoard(null, "Floor " + name + " lit. The lift stops there."); break;
                case LiftLogic.PressResult.Cancelled: SetBoard(null, "Floor " + name + " cancelled."); break;
                case LiftLogic.PressResult.DoorsReopened: SetBoard(null, "You are at floor " + name + ". Doors opening."); break;
            }
        }

        // ---------------- presentation ----------------
        void PlaceRig(Vector3 position, Quaternion rotation, Bounds walk)
        {
            if (desktop != null) desktop.Teleport(position, rotation.eulerAngles.y, walk);
            else if (rig != null) rig.SetPositionAndRotation(position, rotation);
        }

        void AttachPopup(Transform anchor)
        {
            if (popup == null || anchor == null) return;
            popup.transform.SetParent(anchor, false);
            popup.transform.localPosition = Vector3.zero;
            popup.transform.localRotation = Quaternion.identity;
        }

        void ShowIntro(string title, string text, string button)
        {
            AnswerLocked = false;
            if (popup != null) popup.SetActive(true);
            SetText(popupTitle, title);
            SetText(popupText, text);
            SetPopupFeedback("", Color.white);
            SetAnswersVisible(false);
            if (startButton != null) { startButton.caption = button; startButton.gameObject.SetActive(true); }
            Refresh();
        }

        void ShowQuestion(string title, string question, string a, string b, string c)
        {
            AnswerLocked = false;
            if (popup != null) popup.SetActive(true);
            SetText(popupTitle, title);
            SetText(popupText, question);
            SetPopupFeedback("", Color.white);
            if (startButton != null) startButton.gameObject.SetActive(false);
            var captions = new[] { a, b, c };
            for (int i = 0; i < answers.Length; i++)
            {
                if (answers[i] == null) continue;
                answers[i].caption = captions[i];
                answers[i].gameObject.SetActive(captions[i] != null);
            }
            SetBoard(question, null);
            Refresh();
        }

        void HidePopup() { if (popup != null) popup.SetActive(false); }

        void SetAnswersVisible(bool visible)
        {
            foreach (var answer in answers) if (answer != null && (!visible || !string.IsNullOrEmpty(answer.caption))) answer.gameObject.SetActive(visible);
        }

        void SetPopupFeedback(string message, Color color)
        {
            if (popupFeedback != null) { popupFeedback.text = message; popupFeedback.color = color; }
            if (!string.IsNullOrEmpty(message)) SetText(feedback, message);
        }

        void SetBoard(string promptText, string feedbackText)
        {
            if (promptText != null) SetText(prompt, promptText);
            if (feedbackText != null) SetText(feedback, feedbackText);
            Refresh();
        }

        int LevelIndex => CurrentStage <= Stage.L1Ask ? 0 : CurrentStage <= Stage.L2Ask ? 1 : CurrentStage <= Stage.L3Ask ? 2 : 3;

        void Refresh()
        {
            int level = LevelIndex;
            for (int i = 0; i < 3; i++)
            {
                var color = i < level ? Done : i == level ? Active : Pending;
                if (stepBadges != null && i < stepBadges.Length && stepBadges[i] != null)
                {
                    if (block == null) block = new MaterialPropertyBlock();
                    stepBadges[i].GetPropertyBlock(block);
                    block.SetColor(BaseColorId, color);
                    stepBadges[i].SetPropertyBlock(block);
                }
                if (stepLabels != null && i < stepLabels.Length && stepLabels[i] != null)
                    stepLabels[i].color = i == level ? Color.white : i < level ? new Color(0.7f, 0.9f, 0.75f) : new Color(0.55f, 0.6f, 0.7f);
            }
            string stage = level < 3 ? "LEVEL " + (level + 1) + " OF 3" : CurrentStage == Stage.Quiz ? "CONCEPT CHECK" : "COMPLETE";
            SetText(progress, stage + "   |   SCORE " + Score + " / " + LevelsPlayed);
            if (targets != null) foreach (var t in targets) if (t != null) t.RefreshVisual();
        }

        static void SetText(TMP_Text label, string value) { if (label != null) label.text = value; }
    }
}
