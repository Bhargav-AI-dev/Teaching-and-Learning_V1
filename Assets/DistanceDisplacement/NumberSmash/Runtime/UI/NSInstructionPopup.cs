using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// The POP-UP used for every message of the lesson: level intro, the next task, the reveal, level complete and the final
    /// summary. It is placed once ~1.8 m in front of the learner at eye height, facing them, and never follows the head.
    /// It STAYS until the learner presses OK (no timer, no closing on walking away). The pause menu's "Repeat instructions"
    /// shows the current level intro again.
    /// </summary>
    public sealed class NSInstructionPopup : MonoBehaviour
    {
        [Tooltip("The popup canvas transform: moved, scaled and shown/hidden as one.")]
        public RectTransform root;
        public CanvasGroup group;
        public Image accentBar;
        public TMP_Text titleText;
        public TMP_Text bodyText;
        [Tooltip("'YOUR TASK' heading + task line; hidden when a pop-up has no task.")]
        public GameObject taskGroup;
        public TMP_Text taskText;
        public Button okButton;
        public TMP_Text okLabel;
        [Tooltip("The learner's eye camera (placement).")]
        public Transform head;
        public NSAudioBank audioBank;

        [Header("Placement")]
        [Tooltip("Metres in front of the learner's eyes.")]
        public float distance = 1.8f;
        public float minHeight = 1.25f;
        public float maxHeight = 1.85f;

        [Header("Animation")]
        public float popSeconds = 0.3f;
        public float hideSeconds = 0.22f;

        [Header("Body layout (canvas pixels)")]
        public Vector2 bodyWithTask = new Vector2(0f, 118f);
        public float bodyHeightWithTask = 320f;
        public Vector2 bodyAlone = new Vector2(0f, 50f);
        public float bodyHeightAlone = 470f;

        /// <summary>Clicks are ignored while this returns false (e.g. paused).</summary>
        public Func<bool> InputGate;
        /// <summary>Raised when OK closes the pop-up.</summary>
        public event Action Dismissed;

        Vector3 baseScale;
        bool open;
        Coroutine anim;
        // a pop-up shown OVER another one (pause "Repeat instructions"): the covered one comes back on OK
        bool hasCovered;
        string coveredTitle, coveredBody, coveredTask, coveredButton;
        Color coveredAccent;
        string lastButton = "OK";
        Color lastAccent = Color.white;

        public bool IsOpen { get { return open; } }
        public string Title { get; private set; }
        public string Body { get; private set; }
        public string Task { get; private set; }

        void Awake()
        {
            CaptureScale();
            if (okButton != null) okButton.onClick.AddListener(OnOk);
            if (root != null && !open) root.gameObject.SetActive(false);
        }

        void CaptureScale()
        {
            if (root != null && baseScale == Vector3.zero) baseScale = root.localScale;
        }

        void OnOk()
        {
            if (!open) return;
            if (InputGate != null && !InputGate()) return;
            if (audioBank != null) audioBank.PlayClick();
            Dismiss();
        }

        /// <summary>Pops the window up in front of the learner. task may be empty (no "YOUR TASK" block).</summary>
        public void Show(string title, string body, string task, Color accent, string button = "OK", bool animate = true)
        {
            Title = title ?? ""; Body = body ?? ""; Task = task ?? "";
            lastButton = string.IsNullOrEmpty(button) ? "OK" : button; lastAccent = accent;
            if (root == null) { open = true; return; }
            CaptureScale();
            if (titleText != null) titleText.text = Title;
            bool hasTask = Task.Length > 0;
            if (bodyText != null)
            {
                bodyText.text = Body;
                var rt = bodyText.rectTransform;
                rt.anchoredPosition = hasTask ? bodyWithTask : bodyAlone;
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, hasTask ? bodyHeightWithTask : bodyHeightAlone);
            }
            if (taskGroup != null) taskGroup.SetActive(hasTask);
            if (taskText != null) taskText.text = Task;
            if (okLabel != null) okLabel.text = string.IsNullOrEmpty(button) ? "OK" : button;
            if (accentBar != null) accentBar.color = accent;
            Place();
            open = true;
            root.gameObject.SetActive(true);
            if (anim != null) StopCoroutine(anim);
            anim = null;
            if (animate && Application.isPlaying && isActiveAndEnabled)
            {
                anim = StartCoroutine(Pop());
                if (audioBank != null) audioBank.PlayPopup();
            }
            else Apply(1f, 1f);
        }

        /// <summary>
        /// Shows a pop-up on top of whatever is open (pause "Repeat instructions"). If another pop-up is waiting for OK, it
        /// comes back as soon as this one is closed, so the lesson flow never loses a step.
        /// </summary>
        public void ShowOver(string title, string body, string task, Color accent, string button = "OK")
        {
            if (open && !hasCovered)
            {
                hasCovered = true;
                coveredTitle = Title; coveredBody = Body; coveredTask = Task; coveredButton = lastButton; coveredAccent = lastAccent;
            }
            Show(title, body, task, accent, button);
        }

        /// <summary>World-fixed placement: ~distance metres ahead of the eyes (flattened gaze), at eye height, facing the learner.</summary>
        public void Place()
        {
            if (root == null) return;
            Vector3 eye = head != null ? head.position : new Vector3(0f, 1.6f, 0f);
            Vector3 fwd = head != null ? head.forward : Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f && head != null) { fwd = head.up; fwd.y = 0f; }
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            float y = Mathf.Clamp(eye.y - 0.05f, minHeight, maxHeight);
            root.SetPositionAndRotation(new Vector3(eye.x, y, eye.z) + fwd * distance, Quaternion.LookRotation(fwd, Vector3.up));
        }

        /// <summary>Closes with a shrink/fade (OK). Safe to call when already closed.</summary>
        public void Dismiss()
        {
            if (!open) return;
            if (hasCovered)
            {
                hasCovered = false;
                Show(coveredTitle, coveredBody, coveredTask, coveredAccent, coveredButton);
                return;
            }
            open = false;
            if (anim != null) StopCoroutine(anim);
            anim = null;
            if (Application.isPlaying && isActiveAndEnabled && root != null && root.gameObject.activeInHierarchy) anim = StartCoroutine(Shrink());
            else if (root != null) root.gameObject.SetActive(false);
            if (Dismissed != null) Dismissed();
        }

        /// <summary>Hides at once without the animation or the Dismissed event (flow restarts).</summary>
        public void HideImmediate()
        {
            open = false;
            hasCovered = false;
            if (anim != null) StopCoroutine(anim);
            anim = null;
            if (root != null) root.gameObject.SetActive(false);
        }

        void Apply(float scale, float alpha)
        {
            if (root != null) root.localScale = baseScale * scale;
            if (group != null) group.alpha = alpha;
        }

        IEnumerator Pop()
        {
            float t = 0f;
            while (t < popSeconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / popSeconds);
                // ease-out-back: overshoots a little, then settles at full size
                const float c = 1.7f;
                float e = 1f + (c + 1f) * Mathf.Pow(k - 1f, 3f) + c * Mathf.Pow(k - 1f, 2f);
                Apply(Mathf.LerpUnclamped(0.55f, 1f, e), Mathf.Clamp01(k * 1.6f));
                yield return null;
            }
            Apply(1f, 1f);
            anim = null;
        }

        IEnumerator Shrink()
        {
            float t = 0f;
            while (t < hideSeconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / hideSeconds);
                Apply(Mathf.Lerp(1f, 0.6f, k * k), 1f - k);
                yield return null;
            }
            Apply(1f, 0f);
            if (root != null) root.gameObject.SetActive(false);
            anim = null;
        }
    }
}
