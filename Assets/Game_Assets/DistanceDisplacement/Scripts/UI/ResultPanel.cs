using TMPro;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// Big world board for results: the Level 3 pair (TOTAL DISTANCE 40 m | DISPLACEMENT 0 m) and the final
    /// screen (score per level, stars, Replay / Next).
    /// </summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        public GameObject pairRoot;
        public TMP_Text leftTitle, leftValue, rightTitle, rightValue, caption;
        public GameObject finalRoot;
        public TMP_Text finalTitle;
        public TMP_Text[] levelNames = new TMP_Text[3];
        public TMP_Text[] levelScores = new TMP_Text[3];
        public Renderer[] stars = new Renderer[9];
        public TMP_Text totalText;
        public AnswerButton replayButton, nextButton;
        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public void Hide() { gameObject.SetActive(false); }

        public void ShowPair(Vector3 position, float yaw, string lt, string lv, string rt, string rv, string text)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            gameObject.SetActive(true);
            if (pairRoot != null) pairRoot.SetActive(true);
            if (finalRoot != null) finalRoot.SetActive(false);
            leftTitle.text = lt; leftValue.text = lv; rightTitle.text = rt; rightValue.text = rv;
            if (caption != null) caption.text = text;
        }

        public void ShowFinal(Vector3 position, float yaw, string[] names, int[] scores, int[] maxima, int[] starCount, int total)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            gameObject.SetActive(true);
            if (pairRoot != null) pairRoot.SetActive(false);
            if (finalRoot != null) finalRoot.SetActive(true);
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < 3; i++)
            {
                levelNames[i].text = "Level " + (i + 1) + "  " + names[i];
                levelScores[i].text = scores[i] + " / " + maxima[i];
                for (int k = 0; k < 3; k++)
                {
                    var r = stars[i * 3 + k];
                    if (r == null) continue;
                    bool lit = k < starCount[i];
                    r.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, lit ? new Color(1f, 0.78f, 0.2f) : new Color(0.25f, 0.3f, 0.42f));
                    block.SetColor(EmissionId, lit ? new Color(1f, 0.7f, 0.15f) * 1.2f : Color.black);
                    r.SetPropertyBlock(block);
                }
            }
            if (totalText != null) totalText.text = "Total score  " + total;
            if (replayButton != null) { replayButton.gameObject.SetActive(true); replayButton.SetInteractable(true); }
            if (nextButton != null) { nextButton.gameObject.SetActive(true); nextButton.SetInteractable(true); }
        }
    }
}
