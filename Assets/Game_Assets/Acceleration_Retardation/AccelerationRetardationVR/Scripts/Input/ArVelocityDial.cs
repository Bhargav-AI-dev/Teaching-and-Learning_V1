using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// The console velocity dial: a detented knob with one position per step (10 m/s by default). The + and - buttons, the arrow keys,
    /// the mouse wheel and the right thumbstick all move it one step. The value is always a multiple of the step.
    /// </summary>
    public sealed class ArVelocityDial : MonoBehaviour
    {
        public Transform knob;
        public ArPushButtonInteractable plusButton;
        public ArPushButtonInteractable minusButton;
        public TMP_Text valueText;
        public Renderer[] highlightRenderers = new Renderer[0];
        public float minAngle = -135f;
        public float maxAngle = 135f;
        public ArHapticFeedbackService haptics;

        int min = 10, max = 100, step = 10, value = 10;
        bool interactable = true;

        public event Action<int> ValueChanged;

        public int Value { get { return value; } }
        public int Min { get { return min; } }
        public int Max { get { return max; } }
        public int Step { get { return step; } }
        public bool Interactable { get { return interactable; } }

        void Awake()
        {
            if (plusButton != null) plusButton.Pressed += b => Nudge(1);
            if (minusButton != null) minusButton.Pressed += b => Nudge(-1);
            Refresh();
        }

        /// <summary>Sets the range for a mission and the starting value (snapped to the step).</summary>
        public void Configure(int newMin, int newMax, int newStep, int start)
        {
            if (newStep < 1) newStep = 1;
            min = newMin; max = Math.Max(newMin, newMax); step = newStep;
            value = Snap(start);
            Refresh();
        }

        public void SetInteractable(bool on)
        {
            interactable = on;
            if (plusButton != null) plusButton.SetInteractable(on);
            if (minusButton != null) minusButton.SetInteractable(on);
        }

        int Snap(int v)
        {
            int steps = (int)Math.Round((v - min) / (double)step);
            int snapped = min + steps * step;
            if (snapped < min) snapped = min;
            if (snapped > max) snapped = min + ((max - min) / step) * step;
            return snapped;
        }

        /// <summary>Moves by whole steps. Returns false when the dial is locked or already at the end.</summary>
        public bool Nudge(int steps)
        {
            if (!interactable || steps == 0) return false;
            int next = Snap(value + steps * step);
            if (next == value) return false;
            value = next;
            Refresh();
            if (haptics != null) haptics.Click(1);
            if (ValueChanged != null) ValueChanged(value);
            return true;
        }

        public bool SetValue(int v)
        {
            int next = Snap(v);
            if (next == value) return false;
            value = next;
            Refresh();
            if (ValueChanged != null) ValueChanged(value);
            return true;
        }

        /// <summary>Knob angle for the current value (degrees about the vertical axis).</summary>
        public float AngleForValue(int v)
        {
            float f = max > min ? (v - min) / (float)(max - min) : 0f;
            return Mathf.Lerp(minAngle, maxAngle, f);
        }

        void Refresh()
        {
            if (knob != null) knob.localRotation = Quaternion.Euler(0f, AngleForValue(value), 0f);
            if (valueText != null) { string s = value + " m/s"; if (valueText.text != s) valueText.text = s; }
        }
    }
}