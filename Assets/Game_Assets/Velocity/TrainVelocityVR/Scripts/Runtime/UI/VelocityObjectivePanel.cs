using System.Text;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>NEXT STEP panel: one plain instruction for what to do now, the step number, a short checklist,
    /// time left and one measured status line. Never shows the exact solution.</summary>
    public sealed class VelocityObjectivePanel : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text objectiveText;
        [SerializeField] TMP_Text checklistText;
        [SerializeField] TMP_Text liveText;
        [SerializeField] TMP_Text timerText;
        [SerializeField] TMP_Text stepText;
        [SerializeField] VelocityTrainRegistry registry;
        [SerializeField] float refreshInterval = 0.2f;
        [Tooltip("The NEXT STEP window pops up when the instruction changes, then vanishes after this many seconds.")]
        [SerializeField, Min(0.5f)] float showSeconds = 5f;
        [Tooltip("Message line (refusals, notices); while it shows, the window stays up.")]
        [SerializeField] GameObject toastObject;

        readonly StringBuilder builder = new StringBuilder(512);
        VelocityLevelObjectiveBase objective;
        int shownVersion = -1;
        string lastNext;
        int lastStep = -1;
        float refreshTimer;
        float visibleTimer;

        public bool Visible => panelRoot != null && panelRoot.activeSelf;
        public bool Active => objective != null;
        public string ChecklistText => checklistText != null ? checklistText.text : string.Empty;
        public string NextStepText => objectiveText != null ? objectiveText.text : string.Empty;

        public void Show(VelocityLevelObjectiveBase levelObjective, VelocityLevelDefinition definition)
        {
            objective = levelObjective;
            shownVersion = -1;
            refreshTimer = 0f;
            PopUp();
            if (titleText != null && definition != null) titleText.text = definition.title;
            lastNext = null;
            if (liveText != null) liveText.text = string.Empty;
            Refresh();
        }

        public void Hide()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            objective = null;
        }

        /// <summary>Once START is pressed nothing pops up in front of the learner: the window stays closed for the run.</summary>
        bool Running => objective != null && objective.Status == VelocityObjectiveStatus.Running;

        void PopUp()
        {
            if (Running) return;
            visibleTimer = showSeconds;
            if (panelRoot != null && !panelRoot.activeSelf) panelRoot.SetActive(true);
        }

        void Update()
        {
            if (objective == null || panelRoot == null) return;
            if (Running && panelRoot.activeSelf) panelRoot.SetActive(false);
            if (toastObject != null && toastObject.activeInHierarchy == false && toastObject.activeSelf) PopUp();
            if (panelRoot.activeSelf)
            {
                visibleTimer -= Time.unscaledDeltaTime;
                if (visibleTimer <= 0f) panelRoot.SetActive(false);
            }
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = refreshInterval;
            Refresh();
        }

        void Refresh()
        {
            if (objective == null) return;
            var list = objective.Checklist;
            if (list.Version != shownVersion && checklistText != null)
            {
                shownVersion = list.Version;
                builder.Clear();
                for (int i = 0; i < list.Count; i++)
                {
                    var s = list.State(i);
                    builder.Append(s == VelocityChecklistState.Done ? "<color=#5CFF7A>[OK]</color> " : s == VelocityChecklistState.Failed ? "<color=#FF5A4A>[X]</color> " : "<color=#9AA3AF>[  ]</color> ");
                    builder.Append(list.Label(i));
                    if (i < list.Count - 1) builder.Append('\n');
                }
                checklistText.SetText(builder);
            }
            if (timerText != null)
            {
                float left = objective.Status == VelocityObjectiveStatus.Running ? Mathf.Max(0f, objective.TimeLimitSeconds - objective.ElapsedSeconds) : objective.TimeLimitSeconds;
                timerText.SetText("TIME {0:0} s", left);
            }
            if (registry == null || registry.TrainA == null || registry.TrainB == null) return;
            var a = registry.TrainA;
            var b = registry.TrainB;
            string next = objective.NextStep(a, b, registry.SelectedId, out int step, out int steps);
            if (next != lastNext && objectiveText != null) { lastNext = next; objectiveText.text = "<color=#FFD54A>NEXT:</color> " + next; PopUp(); }
            if (step != lastStep && stepText != null) { lastStep = step; stepText.SetText("STEP {0} OF {1}", step, steps); }
            if (liveText == null) return;
            if (objective.Status != VelocityObjectiveStatus.Running) { liveText.text = string.Empty; return; }
            switch (objective)
            {
                case VelocityLevel1CatchUpObjective l1: l1.WriteLiveStatus(liveText, a, b); break;
                case VelocityLevel2DirectionDeliveryObjective l2: l2.WriteLiveStatus(liveText, a, b, registry.SelectedId); break;
                case VelocityLevel3HeadOnRescueObjective l3: l3.WriteLiveStatus(liveText, a, b, registry.SelectedId); break;
            }
        }
    }
}