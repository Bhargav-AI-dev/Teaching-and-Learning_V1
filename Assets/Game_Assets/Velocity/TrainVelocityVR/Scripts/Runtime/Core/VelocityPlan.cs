using System;
using System.Collections.Generic;
using System.Text;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>One planned challenge in plan.json (Agent/tutor_agent/modules/velocity/models.py Variant). The game copies
    /// the curated variant named by <see cref="@base"/> (for the scenery) and overwrites these values.</summary>
    [Serializable]
    public sealed class VelocityPlanVariant
    {
        public string id = "";
        public int level;
        public string @base = "";
        public string label = "";
        public int difficulty = 1;
        public int railIndexA;
        public int railIndexB = 1;
        public float startDistanceA;
        public float startDistanceB;
        public float initialSpeedA;
        public float initialSpeedB;
        public float timeLimitSeconds = 90f;
        public float checkpointCentre = 50f;
        public float dangerCentre = 100f;
        public float dangerHalfWidth = 10f;
        public int sceneryLayout;
    }

    [Serializable]
    public sealed class VelocityLevelPlan
    {
        public int level;
        public List<VelocityPlanVariant> variants = new List<VelocityPlanVariant>();
        public int successesRequired = 1;
    }

    /// <summary>StudentData/students/&lt;id&gt;/velocity/plan.json, written by the personalisation agent.</summary>
    [Serializable]
    public sealed class VelocityPlan : PlanHeader
    {
        public List<VelocityLevelPlan> levels = new List<VelocityLevelPlan>();
    }

    /// <summary>A plan made safe to play: every challenge passed <see cref="VelocityPlanValidator"/>.</summary>
    public sealed class VelocityActivePlan
    {
        public string planId = "";
        public int startLevel;
        /// <summary>Per level: the challenges in play order, or null to use the level's curated variants.</summary>
        public readonly List<VelocityLevelVariant>[] variants = new List<VelocityLevelVariant>[VelocitySessionProgress.LevelCount];
        public readonly int[] successesRequired = { 1, 1, 1 };
        /// <summary>The final-check questions the plan chose (ids <see cref="VelocityQuizBank"/> knows), asked on the first check.</summary>
        public readonly List<string> questionIds = new List<string>();
        public readonly List<string> fixes = new List<string>();
    }

    /// <summary>Hard limits of a planned challenge, from the Velocity scene's rails and the tuning profile. Mirrors
    /// Agent/tutor_agent/modules/velocity/rules.py: keep the two in step when a limit changes.</summary>
    public static class VelocityPlanValidator
    {
        public const float TrainHalf = 11.91f, Braking = 3f, MinRun = 15f, RaceStart = -50f;
        public const float FinishMin = 150f, FinishMax = 285f, TimeMin = 45f, TimeMax = 180f;
        public const int L1MaxSpeed = 60, L1Step = 5, L2MaxSpeed = 20, L2Step = 2;
        public const float CrossingA = 56f, CrossingB = 60f, CrossingHalf = 4f;
        public const float L2StartAMin = 13f, L2StartAMax = 40f, L2StartBMin = 13f, L2StartBMax = 44f;
        public const float L3StartAMin = 13f, L3StartBMax = 187f, L3HalfMin = 6f, L3HalfMax = 12f, L3GapMin = 30f, L3GapMax = 80f;

        static bool Whole(float x, float step = 1f) { return Mathf.Abs(x / step - Mathf.Round(x / step)) < 1e-4f; }
        static bool SpeedOk(float v, int top, int step) { return v == 0f || (v >= step && v <= top && Whole(v, step)); }

        public static void Gaps(VelocityPlanVariant v, out float gapA, out float gapB)
        {
            gapA = (v.dangerCentre - v.dangerHalfWidth) - (v.startDistanceA + TrainHalf);
            gapB = (v.startDistanceB - TrainHalf) - (v.dangerCentre + v.dangerHalfWidth);
        }

        public static float BrakingDistance(float speed) { return speed * speed / (2f * Braking); }

        /// <summary>Adds the reasons <paramref name="v"/> cannot be played (none = playable).</summary>
        public static bool Validate(VelocityPlanVariant v, List<string> errors)
        {
            int before = errors.Count;
            if (string.IsNullOrEmpty(v.id) || v.id.Length > 24) errors.Add("id must be 1-24 characters");
            if (v.level < 0 || v.level > 2) { errors.Add("unknown level " + v.level); return false; }
            if (v.difficulty < 0 || v.difficulty > 3) errors.Add("difficulty must be 0-3");
            if (v.sceneryLayout < 0 || v.sceneryLayout > 2) errors.Add("sceneryLayout must be 0-2");
            if (v.timeLimitSeconds < TimeMin || v.timeLimitSeconds > TimeMax) errors.Add("time limit must be 45-180 s");
            float a = v.initialSpeedA, b = v.initialSpeedB;

            if (v.level == 0)
            {
                if (!((v.railIndexA == 0 && v.railIndexB == 1) || (v.railIndexA == 1 && v.railIndexB == 0))) errors.Add("the trains race on tracks 0 and 1");
                if (v.startDistanceA != RaceStart || v.startDistanceB != RaceStart) errors.Add("both trains start on the start line");
                if (v.checkpointCentre < FinishMin || v.checkpointCentre > FinishMax || !Whole(v.checkpointCentre, 5f)) errors.Add("finish must be 150-285 m in steps of 5");
                if (!SpeedOk(a, L1MaxSpeed, L1Step) || !SpeedOk(b, L1MaxSpeed, L1Step)) errors.Add("speeds must be 0 or 5-60 in steps of 5");
                if (a > 0f && b > 0f && a == b) errors.Add("preset speeds must differ");
                if (errors.Count == before)
                {
                    float race = v.checkpointCentre - RaceStart - TrainHalf;
                    float slow = a > 0f && b > 0f ? Mathf.Min(a, b) : Mathf.Max(a, b);
                    if (slow > 0f && race / slow > v.timeLimitSeconds - 5f) errors.Add("the preset race is too long for the time limit");
                }
                return errors.Count == before;
            }

            if (!SpeedOk(a, L2MaxSpeed, L2Step) || !SpeedOk(b, L2MaxSpeed, L2Step)) errors.Add("speeds must be 0 or an even number 2-20");
            if (!Whole(v.startDistanceA) || !Whole(v.startDistanceB)) errors.Add("start distances must be whole metres");

            if (v.level == 1)
            {
                if (v.railIndexA != 0 || v.railIndexB != 1) errors.Add("Train A uses the east track and Train B the north track");
                if (v.startDistanceA < L2StartAMin || v.startDistanceA > L2StartAMax) errors.Add("Train A start must be 13-40 m");
                if (v.startDistanceB < L2StartBMin || v.startDistanceB > L2StartBMax) errors.Add("Train B start must be 13-44 m");
                if (errors.Count == before)
                {
                    if (a > 0f && (CrossingA + CrossingHalf + TrainHalf - v.startDistanceA) / a > v.timeLimitSeconds - 5f) errors.Add("Train A is too slow to clear the crossing in time");
                    if (b > 0f && (CrossingB + CrossingHalf + TrainHalf - v.startDistanceB) / b > v.timeLimitSeconds - 5f) errors.Add("Train B is too slow to clear the crossing in time");
                }
                return errors.Count == before;
            }

            if (v.railIndexA != 0 || v.railIndexB != 0) errors.Add("both trains use the shared track");
            if (v.startDistanceA < L3StartAMin) errors.Add("Train A start must be 13 m or more");
            if (v.startDistanceB > L3StartBMax) errors.Add("Train B start must be 187 m or less");
            if (v.dangerHalfWidth < L3HalfMin || v.dangerHalfWidth > L3HalfMax || !Whole(v.dangerHalfWidth)) errors.Add("danger half-width must be 6-12 m");
            if (!Whole(v.dangerCentre)) errors.Add("danger centre must be whole metres");
            if (errors.Count != before) return false;
            Gaps(v, out float gapA, out float gapB);
            if (gapA < L3GapMin || gapA > L3GapMax) errors.Add("Train A gap " + gapA.ToString("0.0") + " m must be 30-80 m");
            else if (a > 0f && BrakingDistance(a) + MinRun > gapA) errors.Add("Train A cannot stop in its gap at the preset speed");
            if (gapB < L3GapMin || gapB > L3GapMax) errors.Add("Train B gap " + gapB.ToString("0.0") + " m must be 30-80 m");
            else if (b > 0f && BrakingDistance(b) + MinRun > gapB) errors.Add("Train B cannot stop in its gap at the preset speed");
            return errors.Count == before;
        }
    }

    /// <summary>Reads a student's Velocity plan and checks every value before the game uses it. Anything unsafe is dropped
    /// (and listed in fixes): a level whose planned challenges are not enough keeps its curated variants.</summary>
    public static class VelocityPlanLoader
    {
        public const string ModuleKey = "velocity";
        public static readonly string[] Concepts = { "same_direction", "different_direction", "opposite_direction" };

        /// <param name="curated">Per level, the curated variants (the bases planned challenges copy).</param>
        public static VelocityActivePlan Load(RosterEntry student, IList<VelocityLevelVariant>[] curated)
        {
            if (student == null || curated == null) return null;
            var plan = StudentDataStore.ReadPlan<VelocityPlan>(student.id, ModuleKey);
            if (plan == null) return null;
            var active = Sanitize(plan, curated);
            Debug.Log("[Velocity] plan " + active.planId + " for " + student.id + (active.fixes.Count > 0 ? ", repaired: " + string.Join(" | ", active.fixes) : ""));
            return active;
        }

        public static VelocityActivePlan Sanitize(VelocityPlan plan, IList<VelocityLevelVariant>[] curated)
        {
            var a = new VelocityActivePlan { planId = plan.planId ?? "" };
            if (plan.startLevel >= 0 && plan.startLevel < VelocitySessionProgress.LevelCount) a.startLevel = plan.startLevel;
            else a.fixes.Add("startLevel " + plan.startLevel + " -> 1");
            if (plan.questionIds != null)
                foreach (var id in plan.questionIds)
                {
                    if (VelocityQuizBank.Knows(id)) a.questionIds.Add(id);
                    else a.fixes.Add("dropped unknown question " + id);
                }
            if (plan.levels == null) { a.fixes.Add("no levels"); return a; }
            foreach (var lp in plan.levels)
            {
                if (lp == null || lp.level < 0 || lp.level >= VelocitySessionProgress.LevelCount) { a.fixes.Add("skipped a level entry"); continue; }
                int li = lp.level;
                var list = new List<VelocityLevelVariant>();
                var seen = new HashSet<string>();
                if (lp.variants != null)
                    foreach (var pv in lp.variants)
                    {
                        string where = "Level " + (li + 1) + ": ";
                        if (pv == null || pv.level != li || string.IsNullOrEmpty(pv.id) || !seen.Add(pv.id)) { a.fixes.Add(where + "dropped a challenge (missing, duplicate or wrong level)"); continue; }
                        var baseVariant = FindBase(curated != null && li < curated.Length ? curated[li] : null, pv.@base);
                        if (baseVariant == null) { a.fixes.Add(where + "dropped " + pv.id + " (unknown base " + pv.@base + ")"); continue; }
                        var errors = new List<string>();
                        if (VelocityPlanValidator.Validate(pv, errors)) list.Add(ToVariant(pv, baseVariant));
                        else a.fixes.Add(where + "dropped " + pv.id + " (" + errors[0] + ")");
                    }
                int required = Mathf.Clamp(lp.successesRequired, 1, 3);
                if (list.Count >= Mathf.Max(required, 2))
                {
                    a.variants[li] = list;
                    a.successesRequired[li] = required;
                }
                else
                {
                    foreach (var v in list) Release(v);
                    a.fixes.Add("Level " + (li + 1) + ": too few playable challenges, using the standard ones");
                }
            }
            return a;
        }

        static VelocityLevelVariant FindBase(IList<VelocityLevelVariant> pool, string id)
        {
            if (pool == null || string.IsNullOrEmpty(id)) return null;
            foreach (var v in pool) if (v != null && (v.variantId == id || v.name == id)) return v;
            return null;
        }

        public static VelocityLevelVariant ToVariant(VelocityPlanVariant p, VelocityLevelVariant baseVariant)
        {
            var v = UnityEngine.Object.Instantiate(baseVariant);
            v.hideFlags = HideFlags.DontSave;
            v.name = p.id;
            v.variantId = p.id;
            if (!string.IsNullOrEmpty(p.label)) v.displayName = p.label;
            v.setupNote = "Planned for this student (from " + baseVariant.variantId + ").";
            v.difficulty = p.difficulty;
            v.railIndexA = p.railIndexA;
            v.railIndexB = p.railIndexB;
            v.startDistanceA = p.startDistanceA;
            v.startDistanceB = p.startDistanceB;
            v.directionA = 1;
            v.directionB = p.level == 2 ? -1 : 1;
            v.initialSpeedA = p.initialSpeedA;
            v.initialSpeedB = p.initialSpeedB;
            v.timeLimitSeconds = p.timeLimitSeconds;
            if (p.level == 0) v.checkpointCentre = p.checkpointCentre;
            if (p.level == 2) { v.dangerCentre = p.dangerCentre; v.dangerHalfWidth = p.dangerHalfWidth; }
            v.sceneryLayout = p.sceneryLayout;
            return v;
        }

        public static void Release(VelocityLevelVariant v)
        {
            if (v == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(v); else UnityEngine.Object.DestroyImmediate(v);
        }

        /// <summary>Failure codes shared with the agent (prompts.py): CrossingConflict -> crossing_conflict.</summary>
        public static string ReasonCode(VelocityFailureCause cause)
        {
            if (cause == VelocityFailureCause.None) return "";
            string n = cause.ToString();
            var sb = new StringBuilder(n.Length + 4);
            for (int i = 0; i < n.Length; i++)
            {
                if (char.IsUpper(n[i]) && i > 0) sb.Append('_');
                sb.Append(char.ToLowerInvariant(n[i]));
            }
            return sb.ToString();
        }
    }
}