using System;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>One planned challenge in plan.json (Agent/tutor_agent/modules/uniform_motion/models.py Variant). Same
    /// fields as <see cref="UniformMotionChallengeVariant"/>; JsonUtility reads them by name.</summary>
    [Serializable]
    public sealed class UniformMotionPlanVariant
    {
        public string id = "";
        public int level;
        public float distance = 6f;
        public float ballSpeed = 3f;
        public float[] timeOptions = { 2f, 18f, 0.5f, 3f };
        public float x0 = 4f;
        public float velocity = 2f;
        public float observeSeconds = 2f;
        public float horizon = 3f;
        public bool rulerReversed;
        public int layoutIndex;
        public float railDepthOffset;
        public float slotYawOffset;
    }

    [Serializable]
    public sealed class UniformMotionLevelPlan
    {
        public int level;
        public List<UniformMotionPlanVariant> variants = new List<UniformMotionPlanVariant>();
        public int successesRequired = 3;
        public int maxHints = 3;
    }

    /// <summary>StudentData/students/&lt;id&gt;/uniform_motion/plan.json, written by the personalisation agent.</summary>
    [Serializable]
    public sealed class UniformMotionPlan : PlanHeader
    {
        public List<UniformMotionLevelPlan> levels = new List<UniformMotionLevelPlan>();
        public bool generousTolerance;
    }

    /// <summary>A plan made safe to play: every challenge passed <see cref="UniformMotionChallengeValidator"/>.</summary>
    public sealed class UniformMotionActivePlan
    {
        public string planId = "";
        public UniformMotionLevelId startLevel = UniformMotionLevelId.Level1StationaryTargets;
        public bool generousTolerance;
        /// <summary>Per level: the challenges in play order, or null to use the level's curated deck.</summary>
        public readonly List<UniformMotionChallengeVariant>[] variants = new List<UniformMotionChallengeVariant>[3];
        public readonly int[] successesRequired = { 0, 0, 0 };   // 0 = the level definition's value
        public readonly int[] maxHints = { 3, 3, 3 };
        /// <summary>The final-check questions the plan chose (ids <see cref="UniformQuizBank"/> knows), asked on the first check.</summary>
        public readonly List<string> questionIds = new List<string>();
        public readonly List<string> fixes = new List<string>();
    }

    /// <summary>Reads a student's Uniform Motion plan and checks every value before the game uses it. Anything unsafe is
    /// dropped (and listed in fixes): a level whose planned challenges are not enough falls back to its curated deck.</summary>
    public static class UniformMotionPlanLoader
    {
        public const string ModuleKey = "uniform_motion";

        public static UniformMotionActivePlan Load(RosterEntry student, UniformMotionGameSettings settings, UniformLaneRail rail)
        {
            if (student == null || settings == null || rail == null) return null;
            var plan = StudentDataStore.ReadPlan<UniformMotionPlan>(student.id, ModuleKey);
            if (plan == null) return null;
            var active = Sanitize(plan, settings, rail);
            Debug.Log("[Uniform Motion VR] plan " + active.planId + " for " + student.id +
                      (active.fixes.Count > 0 ? ", repaired: " + string.Join(" | ", active.fixes) : ""));
            return active;
        }

        public static UniformMotionActivePlan Sanitize(UniformMotionPlan plan, UniformMotionGameSettings settings, UniformLaneRail rail)
        {
            var a = new UniformMotionActivePlan { planId = plan.planId ?? "", generousTolerance = plan.generousTolerance };
            if (plan.startLevel >= 0 && plan.startLevel <= 2) a.startLevel = (UniformMotionLevelId)plan.startLevel;
            else a.fixes.Add("startLevel " + plan.startLevel + " -> 1");
            if (plan.questionIds != null)
                foreach (var id in plan.questionIds)
                {
                    if (UniformQuizBank.Knows(id)) a.questionIds.Add(id);
                    else a.fixes.Add("dropped unknown question " + id);
                }
            if (plan.levels == null) { a.fixes.Add("no levels"); return a; }
            foreach (var lp in plan.levels)
            {
                if (lp == null || lp.level < 0 || lp.level > 2) { a.fixes.Add("skipped a level entry"); continue; }
                int li = lp.level;
                a.maxHints[li] = Mathf.Clamp(lp.maxHints, 0, 3);
                var list = new List<UniformMotionChallengeVariant>();
                var seen = new HashSet<string>();
                if (lp.variants != null)
                    foreach (var pv in lp.variants)
                    {
                        if (pv == null || pv.level != li || string.IsNullOrEmpty(pv.id) || !seen.Add(pv.id)) { a.fixes.Add("Level " + (li + 1) + ": dropped a challenge (missing, duplicate or wrong level)"); continue; }
                        var v = ToVariant(pv);
                        var errors = new List<string>();
                        bool layoutOk = pv.layoutIndex >= 0 && pv.layoutIndex <= 2 && Mathf.Abs(pv.railDepthOffset) <= 0.5f + 1e-4f;
                        if (layoutOk && UniformMotionChallengeValidator.Validate(v, settings, rail.GeometryFor(v.rulerReversed, v.railDepthOffset), errors)) list.Add(v);
                        else a.fixes.Add("Level " + (li + 1) + ": dropped " + pv.id + (errors.Count > 0 ? " (" + errors[0] + ")" : " (layout)"));
                    }
                int required = Mathf.Clamp(lp.successesRequired, 1, 5);
                if (list.Count >= Mathf.Max(required, 2))
                {
                    a.variants[li] = list;
                    a.successesRequired[li] = required;
                }
                else a.fixes.Add("Level " + (li + 1) + ": too few playable challenges, using the standard ones");
            }
            return a;
        }

        static UniformMotionChallengeVariant ToVariant(UniformMotionPlanVariant p)
        {
            var v = ScriptableObject.CreateInstance<UniformMotionChallengeVariant>();
            v.hideFlags = HideFlags.DontSave;
            v.name = p.id;
            v.id = p.id;
            v.level = (UniformMotionLevelId)p.level;
            v.distance = p.distance;
            v.ballSpeed = p.ballSpeed;
            v.timeOptions = p.timeOptions != null ? (float[])p.timeOptions.Clone() : new float[0];
            v.x0 = p.x0;
            v.velocity = p.velocity;
            v.observeSeconds = p.observeSeconds;
            v.horizon = p.horizon;
            v.rulerReversed = p.rulerReversed;
            v.layoutIndex = p.layoutIndex;
            v.railDepthOffset = p.railDepthOffset;
            v.slotYawOffset = p.slotYawOffset;
            return v;
        }

        /// <summary>Failure codes shared with the agent (models.py, prompts.py).</summary>
        public static string ReasonCode(UniformFailureReason r)
        {
            switch (r)
            {
                case UniformFailureReason.WrongTime: return "wrong_time";
                case UniformFailureReason.WrongMarker: return "wrong_marker";
                case UniformFailureReason.MissedHit: return "missed_hit";
                case UniformFailureReason.WrongTarget: return "wrong_target";
                case UniformFailureReason.TemporalMiss: return "temporal_miss";
                case UniformFailureReason.Timeout: return "timeout";
                default: return "";
            }
        }

        /// <summary>The concept each quiz question checks (StudentData/uniform_motion/question_bank.json).</summary>
        public static string QuizConcept(UniformQuizQuestion q, int index)
        {
            string n = q != null ? q.name : "";
            string concept = UniformQuizBank.ConceptOf(n);
            if (concept.Length > 0) return concept;
            if (n.Contains("Displacement")) return "travel_time";
            if (n.Contains("FuturePosition")) return "future_position";
            if (n.Contains("UniformMotion")) return "constant_velocity";
            return index == 1 ? "travel_time" : index == 2 ? "future_position" : "constant_velocity";
        }
    }
}