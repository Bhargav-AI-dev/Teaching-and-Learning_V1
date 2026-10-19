using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>LEVEL COMPLETE popup: concept learned, evidence, CONTINUE and REPLAY NEW SETUP.</summary>
    public sealed class EomLevelResultPresenter : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text title;
        public TMP_Text concept;
        public TMP_Text evidence;
        public EomPressButton continueButton;
        public EomPressButton replayButton;
        public EomLevelResult Shown { get; private set; }

        public bool Visible { get { return root != null && root.activeSelf; } }

        public void Show(EomLevelResult r, string continueLabel)
        {
            Shown = r;
            if (root != null) root.SetActive(true);
            if (title != null) title.text = r.title;
            if (concept != null) concept.text = "Concept learned: " + r.concept;
            if (evidence != null) evidence.text = r.evidence;
            if (continueButton != null) continueButton.SetLabel(continueLabel);
            if (replayButton != null) replayButton.SetLabel("REPLAY NEW SETUP");
        }

        public void Hide() { if (root != null) root.SetActive(false); }

        public void PlaceAt(Transform anchor)
        {
            if (root == null || anchor == null) return;
            root.transform.SetPositionAndRotation(anchor.position, anchor.rotation); root.transform.localScale = anchor.localScale;
        }
    }
}