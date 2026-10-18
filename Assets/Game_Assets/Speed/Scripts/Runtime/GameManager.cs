// GameManager: owns the GameFlow state machine and routes every input (speed bar, pedestal, keyboard, panels) and every
// parcel event (grab, release, bin, missed, dropped) to the tutorial or the level round. References are wired by the
// builder; no per-frame searching. Progress is stored in PlayerPrefs ("SpeedParcelSort.*").
using TMPro;
using UnityEngine;

namespace SpeedParcelSort
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public const string PrefsPrefix = "SpeedParcelSort.";

        [Header("Data")]
        public SpeedTheme theme;
        public LevelConfig[] levels = new LevelConfig[3];
        [Header("Controllers")]
        public LevelDirector director;
        public SortingRound sorting;
        public FinalQuiz quiz;
        public TutorialController tutorial;
        public ParcelSpawner spawner;
        public ParcelPool pool;
        [Header("Station")]
        public ConveyorBelt beltCenter, beltLeft, beltRight;
        public Transform stationRoot;
        public PedestalButton startButton, restartButton;
        [Header("Panels")]
        public SpeedPanel speedPanel;
        public BeltSelector beltSelector;
        public LevelHeader header;
        public TimerBoard timer;
        public ScoreBoard score;
        public QuestionBoard questions;
        public ResultsPanel results;
        public GuideBubble guide;
        public WelcomePanel welcome;
        public TMP_Text countdownText;
        [Header("Rigs")]
        public Camera desktopCamera, xrCamera;
        public MouseHandInput mouseHand;
        public PlatformModeSwitcher modeSwitcher;
        public bool autoBoot = true;

        public GameFlow Flow { get; private set; }
        public Camera ActiveCamera { get; private set; }
        public bool Seated { get; private set; }

        void Awake()
        {
            Instance = this;
            Flow = new GameFlow(LoadInt("Unlocked", 1));
            Seated = LoadInt("Seated", 0) == 1;
            ActiveCamera = desktopCamera;
            Flow.Changed += OnFlowChanged;

            if (speedPanel) speedPanel.SpeedPressed += OnSpeedPressed;
            if (speedPanel && speedPanel.testButton) speedPanel.testButton.onPress.AddListener(() => { if (Flow.State == FlowState.Tutorial) tutorial.OnTestPressed(); });
            if (startButton) startButton.onPress.AddListener(OnStart);
            if (restartButton) restartButton.onPress.AddListener(OnRestart);
            if (questions) questions.AnswerPressed += v => { if (quiz) quiz.OnAnswer(v); };
            if (results)
            {
                results.RetryPressed += () => Flow.Fire(FlowEvent.Retry);
                results.NextPressed += () => Flow.Fire(FlowEvent.Next);
                results.MenuPressed += () => Flow.Fire(FlowEvent.Menu);
            }
            if (welcome)
            {
                welcome.StartTutorialPressed += () => Flow.Fire(FlowEvent.StartTutorial);
                welcome.SkipPressed += () => Flow.Fire(FlowEvent.Skip);
                welcome.SeatedPressed += ToggleSeated;
                welcome.LevelPressed += lv => Flow.Fire(lv == 1 ? FlowEvent.SelectLevel1 : lv == 2 ? FlowEvent.SelectLevel2 : FlowEvent.SelectLevel3);
            }
        }

        void Start()
        {
            ApplySeated();
            if (autoBoot && Flow.State == FlowState.Boot) Flow.Fire(FlowEvent.Booted);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnFlowChanged(FlowState from, FlowState to)
        {
            int oldLv = GameFlow.LevelOf(from), newLv = GameFlow.LevelOf(to);
            int phase = GameFlow.PhaseOf(to);
            bool bigChange = oldLv != newLv || to == FlowState.Welcome || from == to || to == FlowState.Tutorial;
            if (from == FlowState.Tutorial && tutorial) tutorial.End();
            if (oldLv > 0 && (newLv != oldLv || phase == 0)) sorting.End();
            if (bigChange && director) director.Fade();
            if (countdownText && phase != 2) countdownText.gameObject.SetActive(false);

            if (to == FlowState.Welcome) { EnterWelcome(); return; }
            if (to == FlowState.Tutorial) { EnterTutorial(); return; }
            if (from == FlowState.FinalQuiz && quiz) quiz.End();
            if (to == FlowState.FinalQuiz) { EnterQuiz(); return; }
            if (to == FlowState.FinalResults) { EnterFinal(); return; }
            if (newLv == 0) return;
            switch (phase)
            {
                case 0: EnterLevel(newLv); break;
                case 1: sorting.BeginCountdown(); break;
                case 2: sorting.Run(); break;
            }
        }

        void EnterWelcome()
        {
            director.Station(1, false, false);
            director.Panels(false, false, false, false, false, false, false, true);
            if (beltCenter) { beltCenter.silentParcels = true; beltCenter.colorSource = () => ParcelColor.Blue; beltCenter.SetSpeed(0.2f); beltCenter.SetRunning(false); beltCenter.Prefill(); }
            if (startButton) { startButton.lit = true; startButton.glow = false; }
            if (welcome) welcome.Refresh(Flow.Unlocked, Seated, BestText());
            guide.Say("Choose a level.");
        }

        void EnterTutorial()
        {
            director.Station(1, true, false);
            director.Panels(true, false, true, false, true, false, false, false);
            if (speedPanel) speedPanel.Configure(LevelRules.SpeedLabels(1), LevelRules.SpeedsMps(1));
            tutorial.Begin();
        }

        void EnterLevel(int level)
        {
            var c = levels[level - 1];
            director.Station(level, false, c.level3TwoBinMode);
            director.Panels(true, false, true, true, true, false, false, false);
            header.Show("LEVEL " + level, c.themeColor, c.themeDark, c.title, c.body, level == 1 ? HeaderIcon.Magnifier : level == 2 ? HeaderIcon.BlueCube : HeaderIcon.FourCubes);
            if (speedPanel) speedPanel.SetTestVisible(false, false);
            sorting.Setup(c);
        }

        void EnterQuiz()
        {
            director.Panels(false, false, false, false, true, true, false, false);
            quiz.Begin();
        }

        void EnterFinal()
        {
            director.Panels(false, false, false, false, false, false, true, false);
            int qc = quiz ? quiz.Correct : 0;
            results.Show("PARCEL SORT COMPLETE!", qc == FinalQuiz.Count ? 3 : (qc >= 2 ? 2 : (qc >= 1 ? 1 : 0)), "You finished all three levels!\nFinal questions: <b>" + qc + " / " + FinalQuiz.Count + " correct</b>\n" + BestText(), new float[0], new double[0], false, "FINISH");
            if (results.next) results.next.gameObject.SetActive(false);
            if (AudioService.Instance) AudioService.UI(AudioService.Instance.fanfare);
        }

        public void ShowResults(string heading, int stars, string stats, float[] used, double[] rows, bool canNext, string nextLabel)
        {
            director.Panels(false, false, false, true, true, false, true, false);
            results.Show(heading, stars, stats, used, rows, canNext, nextLabel);
        }

        void OnSpeedPressed(float v)
        {
            if (GameFlow.PhaseOf(Flow.State) == 0) sorting.OnSpeed(v);
            else if (Flow.State == FlowState.Tutorial) guide.Say("Use the glowing TEST button for this step.");
        }

        public void KeySpeed(int index) { if (speedPanel) speedPanel.PressIndex(index); }
        public void ToggleActiveBelt() { if (sorting) sorting.ToggleBelt(); }
        public void PressStart() { if (startButton && startButton.gameObject.activeInHierarchy) startButton.Press(1); else OnStart(); }

        void OnStart()
        {
            if (Flow.State == FlowState.Welcome) { Flow.Fire(FlowEvent.SelectLevel1); return; }
            if (Flow.State == FlowState.Tutorial) { tutorial.OnStartPressed(); return; }
            int ph = GameFlow.PhaseOf(Flow.State);
            if (ph == 0) Flow.Fire(FlowEvent.Start);
            else if (ph == 3 && !Flow.Fire(FlowEvent.Next)) Flow.Fire(FlowEvent.Retry);
        }

        public void RestartLevel() { if (restartButton && restartButton.gameObject.activeInHierarchy) restartButton.Press(1); else OnRestart(); }

        void OnRestart()
        {
            if (Flow.State == FlowState.Tutorial) { tutorial.End(); tutorial.Begin(); return; }
            Flow.Fire(FlowEvent.Retry);
        }

        public void GoMenu() { Flow.Fire(FlowEvent.Menu); }
        public void ToggleHelp() { if (director && director.help) director.help.SetActive(!director.help.activeSelf); }

        public void ToggleSeated()
        {
            Seated = !Seated;
            PlayerPrefs.SetInt(PrefsPrefix + "Seated", Seated ? 1 : 0);
            ApplySeated();
            if (welcome) welcome.Refresh(Flow.Unlocked, Seated, BestText());
        }

        void ApplySeated()
        {
            if (stationRoot) stationRoot.localPosition = Seated && PlatformModeSwitcher.IsXR ? new Vector3(0f, -0.25f, 0f) : Vector3.zero;
        }

        public void SetActiveCamera(Camera cam) { if (cam) ActiveCamera = cam; ApplySeated(); }

        public void Unlock(int level)
        {
            Flow.Unlock(level);
            if (level > LoadInt("Unlocked", 1)) PlayerPrefs.SetInt(PrefsPrefix + "Unlocked", Mathf.Min(3, level));
        }

        public void RecordBest(int level, int scoreValue, int stars)
        {
            string k = PrefsPrefix + "Best.L" + level;
            if (scoreValue > PlayerPrefs.GetInt(k, 0)) PlayerPrefs.SetInt(k, scoreValue);
            string ks = PrefsPrefix + "Stars.L" + level;
            if (stars > PlayerPrefs.GetInt(ks, 0)) PlayerPrefs.SetInt(ks, stars);
        }

        string BestText()
        {
            string s = "";
            for (int i = 1; i <= 3; i++)
                s += "Level " + i + ": best " + PlayerPrefs.GetInt(PrefsPrefix + "Best.L" + i, 0) + " (" + PlayerPrefs.GetInt(PrefsPrefix + "Stars.L" + i, 0) + " stars)" + (i < 3 ? "   \u2022   " : "");
            return s;
        }

        static int LoadInt(string key, int def) { return PlayerPrefs.GetInt(PrefsPrefix + key, def); }

        public void OnParcelGrabbed(Parcel p, int hand)
        {
            HapticsService.Pulse(hand, HapticsService.GrabAmp, HapticsService.GrabDur);
            if (Flow.State == FlowState.Tutorial && tutorial) tutorial.OnGrab(p);
        }

        public void OnParcelReleased(Parcel p, Vector3 velocity)
        {
            float s = velocity.magnitude;
            if (s > 1.2f && AudioService.Instance) AudioService.At(AudioService.Instance.whoosh, p.transform.position, Mathf.Clamp01(s / 5f), 0.8f + 0.1f * s);
        }

        public void ReportBin(SortBin bin, Parcel p)
        {
            if (p.counted) return;
            if (Flow.State == FlowState.Tutorial && tutorial) { tutorial.OnBin(bin, p); return; }
            if (sorting && sorting.IsRunning && !p.silent) { sorting.OnBin(bin, p); return; }
            p.Resolve(ParcelState.Sorted, 0.6f);
            bin.Flash(theme ? theme.Parcel(bin.color) : Color.white);
        }

        public void ReportMissed(Parcel p, ConveyorBelt belt) { if (sorting && sorting.IsRunning) sorting.OnMissed(p, belt); }

        public void ReportDropped(Parcel p)
        {
            if (p.counted) return;
            if (p.practice && tutorial) { tutorial.OnPracticeDropped(p); return; }
            if (sorting && sorting.IsRunning && !p.silent) { sorting.OnDropped(p); return; }
            p.Resolve(ParcelState.Dropped, 0.3f);
        }
    }
}