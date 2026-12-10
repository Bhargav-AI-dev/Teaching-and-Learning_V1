using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Reads a student's plan and keeps only what the game can use: known variant ids per level (in order, no
    /// repeats) and the focus flag. Unknown levels and ids are dropped and listed in fixes. Bridge data is never
    /// taken from the plan; it only orders the validated variants.
    /// </summary>
    public static class SkyBridgePlanLoader
    {
        public const string ModuleKey = "non_uniform_motion";

        public sealed class ActivePlan
        {
            public string planId = "";
            public readonly List<string>[] variants = { new List<string>(), new List<string>(), new List<string>() };
            public readonly bool[] focusTip = new bool[3];
            public readonly List<string> fixes = new List<string>();
        }

        public static ActivePlan Load(RosterEntry student, IList<SkyBridgeLevelDefinition> levels)
        {
            if (student == null) return null;
            SkyBridgePlan plan;
            try { plan = StudentDataStore.ReadPlan<SkyBridgePlan>(student.id, ModuleKey); }
            catch (System.Exception e) { Debug.LogWarning("[Sky Bridge] plan not read: " + e.Message); return null; }
            if (plan == null) return null;
            var active = Sanitize(plan, levels);
            Debug.Log("[Sky Bridge] plan " + active.planId + " for " + student.id + (active.fixes.Count > 0 ? ", adjusted: " + string.Join(" | ", active.fixes) : ""));
            return active;
        }

        public static ActivePlan Sanitize(SkyBridgePlan plan, IList<SkyBridgeLevelDefinition> levels)
        {
            var a = new ActivePlan { planId = plan.planId ?? "" };
            var seen = new bool[3];
            if (plan.levels != null)
                foreach (var p in plan.levels)
                {
                    if (p == null || p.level < 0 || p.level > 2 || seen[p.level]) { a.fixes.Add("dropped an unknown or repeated level"); continue; }
                    seen[p.level] = true;
                    var def = levels != null && p.level < levels.Count ? levels[p.level] : null;
                    if (p.variants != null)
                        foreach (var id in p.variants)
                        {
                            if (def != null && def.Variant(id) != null && !a.variants[p.level].Contains(id)) a.variants[p.level].Add(id);
                            else a.fixes.Add("Level " + (p.level + 1) + ": dropped variant " + id);
                        }
                    a.focusTip[p.level] = p.focusTip;
                }
            return a;
        }
    }
}
