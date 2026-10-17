using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// The two-train console: per-train signed velocity, compass direction, current-speed bar, target marker and
    /// selection frame; plus a toast line for messages and refusals. Text updates are change-driven and allocation-free.
    /// </summary>
    public sealed class VelocityHUDController : MonoBehaviour
    {
        [SerializeField] VelocityHUDTrainCard cardA = new VelocityHUDTrainCard { trainId = VelocityTrainId.A };
        [SerializeField] VelocityHUDTrainCard cardB = new VelocityHUDTrainCard { trainId = VelocityTrainId.B };
        [SerializeField] TMP_Text toastText;
        [SerializeField] float toastSeconds = 3.5f;
        [SerializeField] TMP_Text stateText;
        [SerializeField] VelocityInputRouter inputRouter;
        [SerializeField] TMP_Text controlsHintText;

        VelocityGameEvents events;
        VelocityTrainRegistry registry;
        VelocityGameFlowController flow;
        float toastTimer;
        int shownInputMode = -1;

        public string LastToast { get; private set; } = string.Empty;
        /// <summary>Raised when a message is shown, so the NEXT STEP window can pop up to display it.</summary>
        public event System.Action ToastShown;

        public void Initialize(VelocityGameEvents gameEvents, VelocityTrainRegistry trainRegistry, VelocityGameFlowController flowController)
        {
            Unsubscribe();
            events = gameEvents;
            registry = trainRegistry;
            flow = flowController;
            if (events != null)
            {
                events.MessagePosted += OnMessage;
                events.ActionRejected += OnRejected;
                events.StateChanged += OnStateChanged;
            }
        }

        void OnDestroy() { Unsubscribe(); }

        void Unsubscribe()
        {
            if (events == null) return;
            events.MessagePosted -= OnMessage;
            events.ActionRejected -= OnRejected;
            events.StateChanged -= OnStateChanged;
        }

        void OnMessage(string message) { ShowToast(message, false); }
        void OnRejected(VelocityRejection r) { ShowToast(r.Message, true); }

        void ShowToast(string message, bool warning)
        {
            LastToast = message;
            toastTimer = toastSeconds;
            if (toastText == null) return;
            toastText.text = warning ? "<color=#FF7A6A>" + message + "</color>" : message;
            toastText.gameObject.SetActive(true);
            ToastShown?.Invoke();
        }

        void OnStateChanged(VelocityStateChange change)
        {
            if (stateText == null) return;
            switch (change.To)
            {
                case VelocityGameState.LevelReady: stateText.text = "READY"; break;
                case VelocityGameState.LevelRunning: stateText.text = "RUNNING"; break;
                case VelocityGameState.LevelFailed: stateText.text = "STOPPED SAFELY"; break;
                case VelocityGameState.LevelComplete: stateText.text = "LEVEL COMPLETE"; break;
                case VelocityGameState.Paused: stateText.text = "PAUSED"; break;
                case VelocityGameState.FinalQuiz: stateText.text = "FINAL CHECK"; break;
                default: stateText.text = string.Empty; break;
            }
        }

        void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastText != null) toastText.gameObject.SetActive(false);
            }
            if (registry == null) return;
            UpdateCard(cardA, registry.TrainA);
            UpdateCard(cardB, registry.TrainB);
            if (controlsHintText != null && inputRouter != null)
            {
                int mode = inputRouter.UsingXR ? 1 : 0;
                if (mode != shownInputMode)
                {
                    shownInputMode = mode;
                    controlsHintText.text = mode == 1
                        ? "Point and pull the trigger to press a button.  Menu: pause"
                        : "Keyboard: arrow keys = speed, Enter = START, R = REV\nSpace = brake (Level 3), mouse click = press";
                }
            }
        }

        void UpdateCard(VelocityHUDTrainCard card, VelocityTrainController train)
        {
            if (card == null || train == null) return;
            float signed = train.SignedVelocity;
            int key = Mathf.RoundToInt(signed * 10f);
            if (key != card.lastValueKey && card.valueText != null)
            {
                card.lastValueKey = key;
                if (key >= 0) card.valueText.SetText("v = +{0:1} m/s", key / 10f);
                else card.valueText.SetText("v = -{0:1} m/s", -key / 10f);
            }
            int targetKey = Mathf.RoundToInt(train.TargetSpeed * 10f);
            if (targetKey != card.lastTargetKey && card.targetText != null)
            {
                card.lastTargetKey = targetKey;
                card.targetText.SetText("target {0:1} m/s", targetKey / 10f);
            }
            if (train.Rail != null && card.directionText != null)
            {
                Vector3 heading = train.Rail.PositiveDirection * train.DirectionSign;
                int dk = Mathf.Abs(heading.x) >= Mathf.Abs(heading.z) ? (heading.x >= 0f ? 0 : 1) : (heading.z >= 0f ? 2 : 3);
                if (dk != card.lastDirectionKey)
                {
                    card.lastDirectionKey = dk;
                    card.directionText.text = dk == 0 ? "EAST >" : dk == 1 ? "< WEST" : dk == 2 ? "NORTH ^" : "SOUTH v";
                }
            }
            float max = train.Motor.MaximumSpeed > 0f ? train.Motor.MaximumSpeed : 8f;
            if (card.currentBar != null)
            {
                float w = Mathf.Clamp01(train.CurrentSpeed / max) * card.barWidth;
                var s = card.currentBar.localScale;
                s.x = Mathf.Max(0.001f, w);
                card.currentBar.localScale = s;
                var p = card.currentBar.localPosition;
                p.x = -card.barWidth * 0.5f + w * 0.5f;
                card.currentBar.localPosition = p;
            }
            if (card.targetMarker != null)
            {
                var p = card.targetMarker.localPosition;
                p.x = -card.barWidth * 0.5f + Mathf.Clamp01(train.TargetSpeed / max) * card.barWidth;
                card.targetMarker.localPosition = p;
            }
            if (card.selectedFrame != null && card.selectedFrame.activeSelf != train.Selected) card.selectedFrame.SetActive(train.Selected);
        }
    }
}