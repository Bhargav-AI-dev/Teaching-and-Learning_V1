// RestMotionPlan: the personalisation agent's plan.json for this game (Agent/tutor_agent/modules/rest_and_motion/models.py)
// and the loader that checks every value before the game uses it (the C# copy of rules.py).
using System;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.RestAndMotion
{
    /// <summary>One level of plan.json: its difficulty tier, 1-3 (1 = the standard scenario).</summary>
    [Serializable]
    public sealed class RestMotionPlanLevel
    {
        public int level;        // 0-based
        public int tier = 1;
    }

    /// <summary>StudentData/students/&lt;id&gt;/rest_and_motion/plan.json. questionIds: the 3 concept questions asked
    /// after Level 3 (ids of <see cref="RestMotionQuestionBank"/>).</summary>
    [Serializable]
    public sealed class RestMotionPlan : PlanHeader
    {
        public List<RestMotionPlanLevel> levels = new List<RestMotionPlanLevel>();
    }

    /// <summary>A plan after every value was checked; fixes lists what was repaired. Default() is the game without a
    /// plan: tier 1 everywhere from Level 1, no concept questions.</summary>
    public sealed class RestMotionActivePlan
    {
        public string planId = "";
        public int startLevel;                                       // 0-based
        public readonly int[] tiers = { 1, 1, 1 };
        /// <summary>The concept questions in the order asked; empty = none (the game's own behaviour).</summary>
        public readonly List<RestMotionQuestionBank.Entry> questions = new List<RestMotionQuestionBank.Entry>();
        public readonly List<string> fixes = new List<string>();

        public static RestMotionActivePlan Default() => new RestMotionActivePlan();

        public int Tier(int level) => level >= 0 && level < tiers.Length ? tiers[level] : 1;
    }

    /// <summary>Reads and checks a student's plan. Mirrors Agent/tutor_agent/modules/rest_and_motion/rules.py: a tier
    /// outside 1-3 is clamped, a bad startLevel becomes 0, unknown or repeated question ids are dropped, and the
    /// concept questions are asked only when 3 known ones remain.</summary>
    public static class RestMotionPlanLoader
    {
        public const string ModuleKey = "rest_and_motion";
        public const int QuestionCount = 3;

        /// <summary>The student's checked plan, or null (a guest, no plan, or a file that cannot be read): play the
        /// defaults.</summary>
        public static RestMotionActivePlan Load(RosterEntry student)
        {
            if (student == null || !StudentDataStore.IsSafeId(student.id)) return null;
            var plan = StudentDataStore.ReadPlan<RestMotionPlan>(student.id, ModuleKey);
            if (plan == null) return null;
            var a = Sanitize(plan);
            Debug.Log("[Rest and Motion] plan " + a.planId + " for " + student.id + ": tiers " + string.Join("/", Array.ConvertAll(a.tiers, t => t.ToString())) +
                      ", start Level " + (a.startLevel + 1) + ", " + a.questions.Count + " concept questions" +
                      (a.fixes.Count > 0 ? ", repaired: " + string.Join(" | ", a.fixes.ToArray()) : ""));
            return a;
        }

        public static RestMotionActivePlan Sanitize(RestMotionPlan plan)
        {
            var a = new RestMotionActivePlan();
            if (plan == null) { a.fixes.Add("no plan"); return a; }
            a.planId = plan.planId ?? "";
            if (plan.startLevel >= 0 && plan.startLevel <= 2) a.startLevel = plan.startLevel;
            else a.fixes.Add("startLevel " + plan.startLevel + " -> 0");
            var seen = new bool[3];
            if (plan.levels != null)
                foreach (var p in plan.levels)
                {
                    if (p == null || p.level < 0 || p.level > 2 || seen[p.level]) { a.fixes.Add("dropped an unknown or repeated level"); continue; }
                    seen[p.level] = true;
                    int tier = Mathf.Clamp(p.tier, 1, 3);
                    if (tier != p.tier) a.fixes.Add("Level " + (p.level + 1) + ": tier " + p.tier + " -> " + tier);
                    a.tiers[p.level] = tier;
                }
            var picked = new List<RestMotionQuestionBank.Entry>();
            if (plan.questionIds != null)
                foreach (var id in plan.questionIds)
                {
                    var q = RestMotionQuestionBank.Find(id);
                    if (q == null || picked.Contains(q)) { a.fixes.Add("dropped question " + id); continue; }
                    picked.Add(q);
                }
            if (picked.Count >= QuestionCount) a.questions.AddRange(picked.GetRange(0, QuestionCount));
            else if (plan.questionIds != null && plan.questionIds.Count > 0) a.fixes.Add("fewer than 3 known questions: no concept questions");
            return a;
        }
    }
}
