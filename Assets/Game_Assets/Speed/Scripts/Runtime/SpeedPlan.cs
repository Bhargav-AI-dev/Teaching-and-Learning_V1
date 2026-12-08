// SpeedPlan: the personalisation agent's plan.json for this game (Agent/tutor_agent/modules/speed/models.py) and the
// loader that checks every value before the game uses it (the C# copy of rules.py).
using System;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace SpeedParcelSort
{
    /// <summary>One level of plan.json: boxes to collect, lives, and the tip on the level card ("" = none).</summary>
    [Serializable]
    public sealed class SpeedPlanLevel
    {
        public int level;        // 0-based
        public int goal;
        public int lives = 5;
        public string tip = "";
    }

    /// <summary>StudentData/students/&lt;id&gt;/speed/plan.json. questionIds: the 3 final word problems (w1-w7).</summary>
    [Serializable]
    public sealed class SpeedPlan : PlanHeader
    {
        public List<SpeedPlanLevel> levels = new List<SpeedPlanLevel>();
    }

    /// <summary>A plan after every value was checked; fixes lists what was repaired.</summary>
    public sealed class SpeedActivePlan
    {
        public string planId = "";
        public int startLevel = 1;                                   // 1-based
        public readonly int[] goals = { 5, 8, 12 };
        public readonly int[] lives = { 5, 5, 5 };
        public readonly string[] tips = { "", "", "" };
        /// <summary>Indices into QuestionBank.Words, in the order asked; empty = the game draws at random.</summary>
        public readonly List<int> questions = new List<int>();
        public readonly List<string> fixes = new List<string>();

        public LevelSpec Spec(int level)
        {
            int i = Mathf.Clamp(level, 1, 3) - 1;
            return new LevelSpec(i + 1, goals[i], lives[i]);
        }

        public string Tip(int level) { return level >= 1 && level <= 3 ? tips[level - 1] : ""; }
    }

    /// <summary>Reads and checks a student's Speed plan. Mirrors Agent/tutor_agent/modules/speed/rules.py: a goal or
    /// lives outside the range is clamped, unknown tips and question ids are dropped, and the final questions are
    /// used only when 3 distinct known ones remain.</summary>
    public static class SpeedPlanLoader
    {
        public const string ModuleKey = "speed";
        public const int MinLives = 3, MaxLives = 7;
        static readonly int[] MinGoal = { 3, 4, 6 }, MaxGoal = { 8, 12, 16 };
        /// <summary>Indexed like QuestionBank.Words.</summary>
        public static readonly string[] QuestionIds = { "w1", "w2", "w3", "w4", "w5", "w6", "w7" };
        static readonly string[] QuestionConcepts = { "speed_formula", "speed_formula", "speed_formula", "speed_decimals", "speed_formula", "speed_decimals", "speed_decimals" };
        static readonly string[][] LevelTips = { new[] { "slow_down", "speed_up" }, new[] { "slow_down", "speed_up", "colours" }, new[] { "slow_down", "speed_up", "colours" } };

        public static int GoalMin(int level) { return MinGoal[Mathf.Clamp(level, 1, 3) - 1]; }
        public static int GoalMax(int level) { return MaxGoal[Mathf.Clamp(level, 1, 3) - 1]; }
        public static string[] Tips(int level) { return level >= 1 && level <= 3 ? LevelTips[level - 1] : new string[0]; }
        public static string QuestionId(int word) { return word >= 0 && word < QuestionIds.Length ? QuestionIds[word] : ""; }
        public static string Concept(int word) { return word >= 0 && word < QuestionConcepts.Length ? QuestionConcepts[word] : ""; }

        public static string TipText(string tip)
        {
            switch (tip)
            {
                case "slow_down": return "Tip: a slower belt gives you more time per box.";
                case "speed_up": return "Tip: try 0.8 m/s or faster for +5 a box.";
                case "colours": return "Tip: check the colour before you drop the box.";
                default: return "";
            }
        }

        public static SpeedActivePlan Load(RosterEntry student)
        {
            if (student == null) return null;
            var plan = StudentDataStore.ReadPlan<SpeedPlan>(student.id, ModuleKey);
            if (plan == null) return null;
            var a = Sanitize(plan);
            Debug.Log("[Speed] plan " + a.planId + " for " + student.id + (a.fixes.Count > 0 ? ", repaired: " + string.Join(" | ", a.fixes.ToArray()) : ""));
            return a;
        }

        public static SpeedActivePlan Sanitize(SpeedPlan plan)
        {
            var a = new SpeedActivePlan { planId = plan.planId ?? "" };
            if (plan.startLevel >= 0 && plan.startLevel <= 2) a.startLevel = plan.startLevel + 1;
            else a.fixes.Add("startLevel " + plan.startLevel + " -> 0");
            var seen = new bool[3];
            if (plan.levels != null)
                foreach (var p in plan.levels)
                {
                    if (p == null || p.level < 0 || p.level > 2 || seen[p.level]) { a.fixes.Add("dropped an unknown or repeated level"); continue; }
                    seen[p.level] = true;
                    int lv = p.level + 1;
                    string where = "Level " + lv + ": ";
                    int goal = Mathf.Clamp(p.goal, GoalMin(lv), GoalMax(lv));
                    if (goal != p.goal) a.fixes.Add(where + "goal " + p.goal + " -> " + goal);
                    a.goals[p.level] = goal;
                    int lives = Mathf.Clamp(p.lives, MinLives, MaxLives);
                    if (lives != p.lives) a.fixes.Add(where + "lives " + p.lives + " -> " + lives);
                    a.lives[p.level] = lives;
                    string tip = p.tip ?? "";
                    if (tip.Length > 0 && Array.IndexOf(Tips(lv), tip) < 0) { a.fixes.Add(where + "dropped tip " + tip); tip = ""; }
                    a.tips[p.level] = tip;
                }
            var picked = new List<int>();
            if (plan.questionIds != null)
                foreach (var id in plan.questionIds)
                {
                    int w = Array.IndexOf(QuestionIds, id);
                    if (w < 0 || picked.Contains(w)) { a.fixes.Add("dropped question " + id); continue; }
                    picked.Add(w);
                }
            if (picked.Count >= 3) a.questions.AddRange(picked.GetRange(0, 3));
            else if (plan.questionIds != null && plan.questionIds.Count > 0) a.fixes.Add("fewer than 3 known questions: random ones");
            return a;
        }
    }
}