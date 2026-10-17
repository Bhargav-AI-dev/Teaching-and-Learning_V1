using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// One prevalidated setup of a level. A retry always loads a different variant: it changes the evidence
    /// (lift speed, resistance, checkpoint and gate positions, brake strength, accent colour, distractor order) while
    /// the concept stays the same. The editor validator simulates the variant and stores the measured values below.
    /// </summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Non-Uniform Motion/Level Variant", fileName = "NUM_Variant")]
    public sealed class NumLevelVariant : ScriptableObject
    {
        public string variantId = "L1-A";
        [Range(1, 3)] public int level = 1;
        public string setupName = "Setup A";
        public Color accentColor = new Color(0.18f, 0.48f, 1f);

        [Header("Ride segment (metres along the course)")]
        public float startDistance;
        public float endDistance = 100f;
        [Min(0f)] public float startSpeed;
        [Tooltip("Stop the cart exactly at the end with a labelled hold brake (planned safe point).")]
        public bool holdAtEnd = true;
        [Tooltip("Length of the labelled hold brake before the stop point, metres.")]
        public float holdBrakeLength = 14f;

        [Header("Measured window (gates / time markers are built only here)")]
        public float measureStartDistance;
        public float measureEndDistance = 100f;

        [Header("Course parameters")]
        [Tooltip("Lift chain speed = speed at the start of the measured climb, m/s.")]
        public float liftSpeed = 8f;
        [Tooltip("Where the lift releases the cart (end of the powered section), metres.")]
        public float liftEndDistance = 80f;
        public float rollingResistance = 0.118f;
        public float dragCoefficient = 0.0015f;
        [Tooltip("Trim brake after the big drop, m/s^2.")]
        public float brakeDeceleration = 3.4f;

        [Header("Evidence")]
        public List<NumCheckpointDefinition> checkpoints = new List<NumCheckpointDefinition>();
        [Tooltip("Level 2 measurement gate (entry, exit) in metres.")]
        public float gateStartDistance;
        public float gateEndDistance;
        [Tooltip("Level 3: the ride pauses here (end of the controlled-speed curve) to ask about velocity.")]
        public float velocityQuestionDistance;
        public int distractorSeed = 1;

        [Header("Validation (written by the editor simulation)")]
        public string expectedTrend = "";
        public bool validated;
        public float[] measuredCheckpointSpeeds = new float[0];
        public float measuredGateStartSpeed;
        public float measuredGateEndSpeed;
        public float measuredGateTime;
        public float measuredDuration;
        public float measuredMaxSpeed;
        public float measuredMinSpeed;
        public float measuredMaxAcceleration;
        [TextArea] public string validationNote = "";

        public NumCheckpointDefinition FindCheckpoint(string id)
        {
            foreach (var c in checkpoints) if (c.id == id) return c;
            return null;
        }

        public string ValidateStatic()
        {
            if (string.IsNullOrEmpty(variantId)) return "variant without id";
            if (endDistance <= startDistance) return $"{variantId}: end <= start";
            if (liftSpeed <= 0f) return $"{variantId}: lift speed must be positive";
            if (rollingResistance < 0f || dragCoefficient < 0f) return $"{variantId}: negative resistance";
            var ids = new HashSet<string>();
            float last = -1f;
            foreach (var c in checkpoints)
            {
                if (!ids.Add(c.id)) return $"{variantId}: duplicate checkpoint {c.id}";
                if (c.distance < startDistance || c.distance > endDistance) return $"{variantId}: checkpoint {c.id} outside ride segment";
                if (c.distance <= last) return $"{variantId}: checkpoints out of order at {c.id}";
                last = c.distance;
            }
            return null;
        }

        void OnValidate()
        {
            liftSpeed = Mathf.Max(0.1f, liftSpeed);
            rollingResistance = Mathf.Max(0f, rollingResistance);
            dragCoefficient = Mathf.Max(0f, dragCoefficient);
            brakeDeceleration = Mathf.Max(0f, brakeDeceleration);
            endDistance = Mathf.Max(endDistance, startDistance + 1f);
        }
    }
}