using System;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Three length choices and BUILD LINK. Pointing + trigger (or keys 1–3) selects one, BUILD LINK (or A/X, Enter)
    /// commits it. One commit per request: repeated triggers, ray + button presses or controller confirms cannot
    /// submit twice. No choice is pre-selected or highlighted as correct.
    /// </summary>
    public sealed class SkyBridgeChoicePad : MonoBehaviour
    {
        public SkyBridgeButtonLabel[] options = new SkyBridgeButtonLabel[SkyBridgeChoiceGenerator.Count];
        public SkyBridgeButtonLabel build;

        double[] values = new double[0];
        int selected = -1;
        bool armed;

        public int Selected => selected;
        public bool Armed => armed;
        public bool CanBuild => armed && selected >= 0;
        public double SelectedValue => selected >= 0 ? values[selected] : 0;
        public double[] Values => values;

        /// <summary>Raised once with the chosen option index when BUILD LINK is accepted.</summary>
        public event Action<int> Submitted;
        public event Action Picked;

        void Awake()
        {
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                if (options[i] != null) options[i].button.onClick.AddListener(() => Select(k));
            }
            if (build != null) build.button.onClick.AddListener(Submit);
            Refresh();
        }

        public void Arm(double[] choices)
        {
            values = choices;
            selected = -1;
            armed = true;
            for (int i = 0; i < options.Length; i++)
            {
                bool used = i < values.Length;
                options[i].SetVisible(used);
                if (used) options[i].SetText("<b>" + SkyBridgeMath.Format(values[i]) + " m</b>");
            }
            Refresh();
        }

        public void Disarm()
        {
            armed = false;
            Refresh();
        }

        public void Select(int index)
        {
            if (!armed || index < 0 || index >= values.Length) return;
            selected = index;
            Picked?.Invoke();
            Refresh();
        }

        /// <summary>Moves the highlight one option down (+1) or up (-1), wrapping; the first step lands on the top or bottom one.</summary>
        public void Step(int dir)
        {
            if (!armed || values.Length == 0) return;
            int n = values.Length;
            Select(selected < 0 ? (dir > 0 ? 0 : n - 1) : ((selected + dir) % n + n) % n);
        }

        public void Submit()
        {
            if (!CanBuild) return;
            armed = false;   // one-shot: disarmed before anyone hears about it
            Refresh();
            Submitted?.Invoke(selected);
        }

        void Refresh()
        {
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] == null) continue;
                options[i].SetInteractable(armed);
                if (armed) options[i].SetColor(i == selected ? SkyBridgeTheme.ButtonSelected : SkyBridgeTheme.Button);
            }
            if (build != null)
            {
                build.SetInteractable(CanBuild);
                build.SetText(selected >= 0 ? "BUILD " + SkyBridgeMath.Format(SelectedValue) + " m LINK" : "Choose a length");
            }
        }
    }
}
