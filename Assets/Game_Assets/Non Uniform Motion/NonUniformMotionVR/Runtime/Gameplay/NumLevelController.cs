using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Shared behaviour of a level: its own course (path), the ride segment and measured window from the active
    /// variant, and the sub-level wording. Levels have no questions of their own; the learner chooses a gate distance
    /// (sub-level A) or a marker time (sub-level B), rides, and reads the results. The final check asks one question
    /// per level from those readings.
    /// </summary>
    public abstract class NumLevelController : MonoBehaviour
    {
        public NumLevelDefinition definition;
        public NumTrackPath path;
        public NumPhysicsSettings physics;
        [Tooltip("Root holding this level's world-only objects (signs, zone arrows); one level root is active at a time.")]
        public GameObject levelRoot;

        public NumLevelVariant Variant { get; private set; }
        public int LevelNumber => definition != null ? definition.levelNumber : 0;
        public float RideStart => Variant.startDistance;
        public float RideEnd => Variant.endDistance;
        public float StartSpeed => Variant.startSpeed;
        public bool HoldAtEnd => Variant.holdAtEnd;
        public float MeasureStart => Variant.measureStartDistance;
        public float MeasureEnd => Variant.measureEndDistance;

        public virtual void Prepare(NumLevelVariant variant) { Variant = variant; }

        /// <summary>One line describing the ride (shown on the intro panel).</summary>
        public abstract string RideDescription { get; }

        public static string SubLevelLetter(NumMeasureMode m) { return m == NumMeasureMode.Distance ? "A" : "B"; }

        public string SubLevelTitle(NumMeasureMode m)
        {
            return $"{definition.title}\n<size=70%>SUB-LEVEL {SubLevelLetter(m)} \u2022 {(m == NumMeasureMode.Distance ? "EQUAL DISTANCES" : "EQUAL TIMES")}</size>";
        }

        public string Objective(NumMeasureMode m)
        {
            return RideDescription + "\n" + (m == NumMeasureMode.Distance
                ? "You choose the distance between gates. Each gate shows how long the cart took since the previous gate."
                : "You choose a time. A marker drops every T seconds and shows the distance covered since the previous marker.");
        }

        public string ChoicePrompt(NumMeasureMode m)
        {
            return m == NumMeasureMode.Distance ? "Choose the DISTANCE between gates for this ride:" : "Choose the TIME between markers for this ride:";
        }

        public static string ChoiceLabel(NumMeasureMode m, float value)
        {
            return m == NumMeasureMode.Distance ? $"{value:0} m between gates" : $"a marker every {value:0} s";
        }
    }
}