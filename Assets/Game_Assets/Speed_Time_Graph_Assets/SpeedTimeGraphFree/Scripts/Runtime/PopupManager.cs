using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpeedTimeGraphFree
{
    /// <summary>Start / pass / attempt popups: title + one-line idea + up to three buttons. Disappears on START.</summary>
    public class PopupManager : MonoBehaviour
    {
        public GameObject surface; public TMP_Text title, body; public Button[] buttons = new Button[3]; public TMP_Text[] labels = new TMP_Text[3];
        public bool Blocking => surface && surface.activeSelf;
        public void Show(string heading, string text, string first, Action a, string second = null, Action b = null, string third = null, Action c = null)
        {
            surface.SetActive(true); title.text = heading; body.text = text;
            if (baseScale == Vector3.zero) baseScale = surface.transform.localScale;
            surface.transform.localScale = baseScale;   // Enlarge() lasts for one popup only
            FitText();
            if (surface.TryGetComponent(out Canvas canvas)) canvas.sortingOrder = 100;   // drawn over every other panel
            // In VR it opens straight in front of the learner's eyes, also when one popup replaces another.
            var front = surface.GetComponent<FrontOfEyes>(); if (!front) front = surface.AddComponent<FrontOfEyes>();
            front.Place();
            string[] names = { first, second, third }; Action[] actions = { a, b, c };
            for (int i = 0; i < 3; i++)
            {
                int n = i; buttons[i].onClick.RemoveAllListeners();
                buttons[i].gameObject.SetActive(names[i] != null); labels[i].text = names[i] ?? "";
                if (actions[i] != null) buttons[i].onClick.AddListener(() => actions[n]());
            }
            // Centre the visible buttons in a row.
            int visible = 0; foreach (var btn in buttons) if (btn.gameObject.activeSelf) visible++;
            var panel = (RectTransform)surface.transform; float gap = 20, x = 0;
            float width = 0; foreach (var btn in buttons) if (btn.gameObject.activeSelf) width += ((RectTransform)btn.transform).sizeDelta.x;
            x = (panel.sizeDelta.x - width - gap * (visible - 1)) * .5f;
            foreach (var btn in buttons)
            {
                if (!btn.gameObject.activeSelf) continue;
                var rt = (RectTransform)btn.transform; rt.anchoredPosition = new Vector2(x + rt.sizeDelta.x * .5f, rt.anchoredPosition.y); x += rt.sizeDelta.x + gap;
            }
            Debug.Log("[STGF] popup " + heading);
        }
        public void Hide() { if (surface) surface.SetActive(false); }
        /// <summary>Makes the popup just shown bigger (a wrong answer must not be missed).</summary>
        public void Enlarge(float factor) { if (surface && baseScale != Vector3.zero) surface.transform.localScale = baseScale * factor; }
        Vector3 baseScale;

        /// <summary>Long text (a question part lists all three vehicles) makes the card taller instead of running over the
        /// buttons: the text keeps its size, the frame grows and the buttons move down below it.</summary>
        void FitText()
        {
            var panel = (RectTransform)surface.transform;
            if (authored == null)
            {
                authored = new System.Collections.Generic.Dictionary<RectTransform, (Vector2 pos, Vector2 size)>();
                authoredHeight = panel.sizeDelta.y;
                foreach (RectTransform child in panel) authored[child] = (child.anchoredPosition, child.sizeDelta);
            }
            var bodyRect = body.rectTransform;
            float extra = Mathf.Max(0, body.GetPreferredValues(body.text, authored[bodyRect].size.x, 0).y - authored[bodyRect].size.y);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, authoredHeight + extra);
            foreach (var kv in authored)
            {
                var (pos, size) = kv.Value; var rt = kv.Key;
                bool frame = size.y >= authoredHeight - 1, isBody = rt == bodyRect, isButton = Array.Exists(buttons, b => b && b.transform == rt);
                rt.sizeDelta = frame || isBody ? new Vector2(size.x, size.y + extra) : size;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, pos.y - (frame || isBody ? extra * .5f : isButton ? extra : 0));
            }
        }
        System.Collections.Generic.Dictionary<RectTransform, (Vector2 pos, Vector2 size)> authored; float authoredHeight;

        public void Press(int i) { if (Blocking && buttons[i].gameObject.activeSelf) buttons[i].onClick.Invoke(); }
    }
}