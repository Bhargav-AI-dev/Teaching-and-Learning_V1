using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// The orange console: connects the physical push buttons to abstract actions, mirrors the dial and lever layout for left-handed
    /// users, relabels the plate and the START button per level and drives the START lamp.
    /// </summary>
    public sealed class ArConsoleView : MonoBehaviour
    {
        public ArControlInputRouter router;
        public ArPushButtonInteractable startButton, pauseButton, recenterButton, graphButton, comfortButton;
        public Transform dialGroup, brakeGroup, stickGroup;
        public Transform dialGrip, brakeGrip;
        public TMP_Text dialPlate, brakePlate, dialPlateSub;
        public ArVelocityDial dial;
        public Renderer startLamp;
        public ArProceduralHandView hands;
        public Transform[] brakeTicks = new Transform[0];
        public float leverArmLength = 0.36f;
        public float leverX = 0.95f;
        public float stickX = 0.62f;

        MaterialPropertyBlock block;
        bool leftHanded;

        public bool LeftHanded { get { return leftHanded; } }

        void Awake()
        {
            Wire(startButton, ArControlAction.StartConfirm);
            Wire(pauseButton, ArControlAction.PauseToggle);
            Wire(recenterButton, ArControlAction.Recenter);
            Wire(graphButton, ArControlAction.ToggleGraph);
            Wire(comfortButton, ArControlAction.OpenComfort);
        }

        void Wire(ArPushButtonInteractable b, ArControlAction a)
        {
            if (b == null) return;
            b.Pressed += btn => { if (router != null) router.Raise(a); };
        }

        /// <summary>Right-handed default: dial on the left, brake and stick on the right. Left-handed mirrors them.</summary>
        public void ApplyLayout(bool left)
        {
            leftHanded = left;
            float s = left ? -1f : 1f;
            SetX(dialGroup, -leverX * s);
            SetX(brakeGroup, leverX * s);
            SetX(stickGroup, stickX * s);
            if (hands != null)
            {
                Transform leftRest = left ? brakeGrip : dialGrip;
                Transform rightRest = left ? dialGrip : brakeGrip;
                hands.SetRests(leftRest, rightRest);
            }
        }

        /// <summary>Positions the detent tick marks on the deck at the arc positions of a lever's detents.</summary>
        public void UpdateTicks(ArLeverInteractable lever, Transform[] ticks)
        {
            if (lever == null || ticks == null) return;
            for (int i = 0; i < ticks.Length; i++)
            {
                if (ticks[i] == null) continue;
                bool on = lever.detents != null && i < lever.detents.Length;
                ticks[i].gameObject.SetActive(on);
                if (!on) continue;
                float a = lever.AngleForValue(lever.detents[i]) * Mathf.Deg2Rad;
                var p = ticks[i].localPosition; p.z = leverArmLength * Mathf.Sin(a); ticks[i].localPosition = p;
            }
        }

        public void RefreshTicks()
        {
            if (router == null) return;
            UpdateTicks(router.brakeLever, brakeTicks);
        }

        static void SetX(Transform t, float x)
        {
            if (t == null) return;
            var p = t.localPosition; p.x = x; t.localPosition = p;
        }

        /// <summary>Updates the plates for the level: the dial is live in Levels 1-2, the brake lever in Level 3.</summary>
        public void SetPlates(ArMissionKind kind)
        {
            bool landing = kind == ArMissionKind.Landing;
            if (dialPlate != null) dialPlate.text = landing ? "VELOCITY DIAL (OFF)" : "VELOCITY DIAL";
            if (dialPlateSub != null) dialPlateSub.text = landing ? "OFF" : (dial != null ? dial.Value + " m/s" : string.Empty);
            if (brakePlate != null) brakePlate.text = landing ? "BRAKE / RETRO" : "BRAKE (LEVEL 3)";
            if (dial != null) dial.SetInteractable(!landing);
            RefreshTicks();
        }

        /// <summary>Shows the dial value on the deck plate (Levels 1-2).</summary>
        public void ShowDialValue(int value)
        {
            if (dialPlateSub != null) dialPlateSub.text = value + " m/s";
        }

        /// <summary>Relabels the big green button (LAUNCH, CLIMB, START, CONTINUE).</summary>
        public void SetStartLabel(string label)
        {
            if (startButton != null) startButton.SetLabel(label);
        }

        public void SetStartLamp(bool on)
        {
            if (startLamp == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            startLamp.GetPropertyBlock(block);
            block.SetColor("_BaseColor", on ? new Color(0.3f, 1f, 0.5f) : new Color(0.1f, 0.25f, 0.15f));
            block.SetColor("_EmissionColor", on ? new Color(0.2f, 1f, 0.4f) * 1.5f : Color.black);
            startLamp.SetPropertyBlock(block);
            if (on) startLamp.sharedMaterial.EnableKeyword("_EMISSION");
        }
    }
}