using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>One board row: up to 8 sockets laid out for the row's equation (6, 8 or 7 slots), a check and a reset button.</summary>
    public sealed class EomEquationRow : MonoBehaviour
    {
        public int rowIndex;
        public EomEquationSocket[] sockets = new EomEquationSocket[0];
        public TMP_Text badge;
        public TMP_Text caption;
        public TMP_Text status;
        public Renderer background;
        public EomPressButton checkButton;
        public EomPressButton resetButton;
        public float slotSpacing = 0.165f;
        public float slotStartX;
        public Color normalColor = new Color(0.05f, 0.08f, 0.15f);
        public Color successColor = new Color(0.07f, 0.35f, 0.15f);

        public EomEquationId Equation { get; private set; }
        public bool Locked { get; private set; }
        public bool Verified { get { return Locked; } }
        public int ActiveCount { get; private set; }
        MaterialPropertyBlock mpb;

        public void Configure(EomEquationId eq)
        {
            Lock(false);
            foreach (var s in sockets) if (s != null) s.Evict();
            Equation = eq;
            var def = EomEquationDefinition.Get(eq);
            ActiveCount = Mathf.Min(def.SlotCount, sockets.Length);
            for (int i = 0; i < sockets.Length; i++)
            {
                var s = sockets[i];
                bool on = i < ActiveCount;
                s.gameObject.SetActive(on);
                s.SetHover(false);
                var lp = s.transform.localPosition;
                s.transform.localPosition = new Vector3(slotStartX + i * slotSpacing, lp.y, lp.z);
            }
            if (caption != null) { caption.text = def.Display; caption.gameObject.SetActive(false); }
            SetStatus(string.Empty, Color.white);
        }

        public List<EomTokenId?> Tokens()
        {
            var l = new List<EomTokenId?>(ActiveCount);
            for (int i = 0; i < ActiveCount; i++) l.Add(sockets[i].Token);
            return l;
        }

        public void Lock(bool on)
        {
            Locked = on;
            for (int i = 0; i < sockets.Length; i++)
                if (sockets[i] != null && sockets[i].Occupant != null) sockets[i].Occupant.SetLocked(on);
            if (checkButton != null) checkButton.SetInteractable(!on);
            if (background != null)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                background.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", on ? successColor : normalColor);
                background.SetPropertyBlock(mpb);
            }
        }

        public void ClearToHome()
        {
            Lock(false);
            foreach (var s in sockets) if (s != null) s.Evict();
        }

        public void ShowCaption(bool on) { if (caption != null) caption.gameObject.SetActive(on); }

        public void SetStatus(string text, Color c)
        {
            if (status == null) return;
            status.text = text; status.color = c;
        }

        public int FilledCount()
        {
            int n = 0;
            for (int i = 0; i < ActiveCount; i++) if (sockets[i].Occupant != null) n++;
            return n;
        }
    }
}