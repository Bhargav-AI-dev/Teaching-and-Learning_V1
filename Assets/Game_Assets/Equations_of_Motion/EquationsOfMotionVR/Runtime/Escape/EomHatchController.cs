using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// A locked hatch with a status display. Opens only when told to (3/3 solved, or the final assessment passes).
    /// The two leaves slide sideways and the blocking collider is disabled; nothing ever pushes the player.
    /// </summary>
    public sealed class EomHatchController : MonoBehaviour
    {
        public Transform leftLeaf;
        public Transform rightLeaf;
        public Collider blocker;
        public TMP_Text statusTitle;
        public TMP_Text statusDetail;
        public Renderer[] lamps = new Renderer[0];
        public float slide = 0.95f;
        public float speed = 0.8f;
        public string lockedTitle = "LOCKED";

        public bool IsUnlocked { get; private set; }
        public bool IsOpen { get { return IsUnlocked && openT >= 1f; } }
        float openT;
        Vector3 leftClosed, rightClosed;
        bool cached;
        MaterialPropertyBlock mpb;

        void Cache()
        {
            if (cached) return;
            if (leftLeaf != null) leftClosed = leftLeaf.localPosition;
            if (rightLeaf != null) rightClosed = rightLeaf.localPosition;
            cached = true;
        }

        void Awake() { Cache(); }

        public void SetProgress(int solved, int total)
        {
            if (IsUnlocked) return;
            if (statusTitle != null) statusTitle.text = lockedTitle;
            if (statusDetail != null) statusDetail.text = solved + "/" + total + " SOLVED";
            Lamps(new Color(1f, 0.2f, 0.15f));
        }

        public void SetMessage(string title, string detail)
        {
            if (statusTitle != null) statusTitle.text = title;
            if (statusDetail != null) statusDetail.text = detail;
        }

        public void Lock()
        {
            Cache();
            IsUnlocked = false; openT = 0f;
            if (leftLeaf != null) leftLeaf.localPosition = leftClosed;
            if (rightLeaf != null) rightLeaf.localPosition = rightClosed;
            if (blocker != null) blocker.enabled = true;
            Lamps(new Color(1f, 0.2f, 0.15f));
        }

        public void Unlock()
        {
            Cache();
            if (IsUnlocked) return;
            IsUnlocked = true;
            if (blocker != null) blocker.enabled = false;
            if (statusTitle != null) statusTitle.text = "OPEN";
            if (statusDetail != null) statusDetail.text = "3/3 SOLVED";
            Lamps(new Color(0.2f, 1f, 0.35f));
        }

        void Lamps(Color c)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            foreach (var l in lamps)
            {
                if (l == null) continue;
                l.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_EmissionColor", c * 2f);
                l.SetPropertyBlock(mpb);
            }
        }

        void Update()
        {
            if (!IsUnlocked || openT >= 1f) return;
            openT = Mathf.Min(1f, openT + speed * Time.deltaTime);
            float e = openT * openT * (3f - 2f * openT);
            if (leftLeaf != null) leftLeaf.localPosition = leftClosed + Vector3.left * slide * e;
            if (rightLeaf != null) rightLeaf.localPosition = rightClosed + Vector3.right * slide * e;
        }

        /// <summary>Snaps the animation to fully open (tests, fast-forward).</summary>
        public void CompleteAnimation() { if (IsUnlocked) { openT = 0.999f; Update(); openT = 1f; } }
    }
}