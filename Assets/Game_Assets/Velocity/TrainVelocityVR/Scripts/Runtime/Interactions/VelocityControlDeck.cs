using System;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// The table's manual buttons: for each train "+" (faster), "-" (slower) and REV (reverse when stopped), plus
    /// START (go / OK) and BRAKE (both trains, Level 3). Pressing a train's button also chooses that train.
    /// Every press goes through the flow controller, which decides whether it is allowed right now.
    /// </summary>
    public sealed class VelocityControlDeck : MonoBehaviour
    {
        [SerializeField] VelocityGameFlowController flow;
        [SerializeField] VelocityUIButton plusA, minusA, reverseA, plusB, minusB, reverseB, startButton, brakeButton;
        [SerializeField, Min(0.1f)] float speedStep = 1f;

        Action onPlusA, onMinusA, onRevA, onPlusB, onMinusB, onRevB, onStart, onBrake;

        public VelocityUIButton PlusA => plusA;
        public VelocityUIButton MinusA => minusA;
        public VelocityUIButton PlusB => plusB;
        public VelocityUIButton MinusB => minusB;
        public VelocityUIButton ReverseA => reverseA;
        public VelocityUIButton StartButton => startButton;
        public VelocityUIButton BrakeButton => brakeButton;

        void Bind(VelocityUIButton b, ref Action handler, Action body, bool add)
        {
            if (b == null) return;
            if (handler == null) handler = body;
            if (add) b.Pressed += handler; else b.Pressed -= handler;
        }

        void OnEnable() { Hook(true); }
        void OnDisable() { Hook(false); }

        void Hook(bool add)
        {
            Bind(plusA, ref onPlusA, () => Step(VelocityTrainId.A, speedStep), add);
            Bind(minusA, ref onMinusA, () => Step(VelocityTrainId.A, -speedStep), add);
            Bind(reverseA, ref onRevA, () => Reverse(VelocityTrainId.A), add);
            Bind(plusB, ref onPlusB, () => Step(VelocityTrainId.B, speedStep), add);
            Bind(minusB, ref onMinusB, () => Step(VelocityTrainId.B, -speedStep), add);
            Bind(reverseB, ref onRevB, () => Reverse(VelocityTrainId.B), add);
            Bind(startButton, ref onStart, () => { if (flow != null) flow.RequestConfirm(); }, add);
            Bind(brakeButton, ref onBrake, () => { if (flow != null) flow.RequestEmergencyBrake(); }, add);
        }

        void Step(VelocityTrainId id, float delta) { if (flow != null) flow.RequestSpeedStep(id, delta); }

        void Reverse(VelocityTrainId id)
        {
            if (flow == null) return;
            flow.RequestSelect(id);
            flow.RequestReverse(id);
        }
    }
}