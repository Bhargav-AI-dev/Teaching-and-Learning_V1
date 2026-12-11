// Reads a student's Speed-Time Graph plan.json (StudentData/students/<id>/speed_time_graph/plan.json) and checks it
// with StgPlanRules.Sanitize.
using System;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace SpeedTimeGraphFree
{
    [Serializable]
    public class StgPlanFile : PlanHeader
    {
        public List<StgPlanLevel> levels = new List<StgPlanLevel>();
    }

    public static class StgPlanLoader
    {
        /// <summary>The checked plan, or null for a guest or a student without a plan.</summary>
        public static StgActivePlan Load(RosterEntry student)
        {
            if (student == null) return null;
            var file = StudentDataStore.ReadPlan<StgPlanFile>(student.id, StgPlanRules.ModuleKey);
            if (file == null) return null;
            var plan = StgPlanRules.Sanitize(file.planId, file.startLevel, file.levels, file.questionIds);
            Debug.Log("[STGF] plan " + plan.planId + " for " + student.id + (plan.fixes.Count > 0 ? ", repaired: " + string.Join(" | ", plan.fixes.ToArray()) : ""));
            return plan;
        }
    }
}