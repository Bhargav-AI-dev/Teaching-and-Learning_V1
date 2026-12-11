// StgPlanRules: the checks a plan from the personalisation agent (Agent/tutor_agent/modules/speed_time_graph) gets
// before the game uses it (the C# copy of rules.py), and the plan as the game plays it. No engine references, so the
// EditMode tests can run it; StgPlanLoader (Runtime) reads plan.json and calls Sanitize.
using System;
using System.Collections.Generic;

namespace SpeedTimeGraphFree
{
    /// <summary>One question of plan.json (level 0-2 = Questions 1-3).</summary>
    [Serializable]
    public class StgPlanLevel
    {
        public int level;
        public List<string> variants = new List<string>();
        public int runs = 3;
        public int hintAfter = 2;
        public string tip = "";
    }

    /// <summary>A plan after every value was checked; fixes lists what was repaired. Question numbers are 1-3.</summary>
    public class StgActivePlan
    {
        public string planId = "";
        public int startLevel;                                       // 0-based: 0 plays the demo first
        /// <summary>Variant indices (0 = A) per question, in play order; empty = the game's own order.</summary>
        public readonly List<int>[] order = { new List<int>(), new List<int>(), new List<int>() };
        public readonly int[] runs = { 3, 3, 3 };
        public readonly int[] hintAfter = { 2, 2, 2 };
        public readonly string[] tips = { "", "", "" };
        /// <summary>Final-check wording per slot (slope, area, crossing): true = B.</summary>
        public readonly bool[] wordingB = new bool[3];
        public readonly List<string> fixes = new List<string>();
        readonly int[] cursor = new int[3];

        public int Runs(int question) => question >= 1 && question <= 3 ? runs[question - 1] : StgPlanRules.DefaultRuns;
        public int HintAfter(int question) => question >= 1 && question <= 3 ? hintAfter[question - 1] : StgPlanRules.DefaultHintAfter;
        public string Tip(int question) => question >= 1 && question <= 3 ? tips[question - 1] : "";
        public bool HasOrder(int question) => question >= 1 && question <= 3 && order[question - 1].Count >= 2;

        /// <summary>The next variant of the question in the plan's order, cycling, never the one just shown.</summary>
        public int NextVariant(int question, int current)
        {
            var list = order[question - 1];
            int i = cursor[question - 1] % list.Count;
            if (list[i] == current) i = (i + 1) % list.Count;
            cursor[question - 1] = i + 1;
            return list[i];
        }
    }

    public static class StgPlanRules
    {
        public const string ModuleKey = "speed_time_graph";
        public const int MinRuns = 2, MaxRuns = 5, DefaultRuns = 3, MinHintAfter = 0, MaxHintAfter = 3, DefaultHintAfter = 2;
        /// <summary>Final-check slots in the order asked; ids are concept_a or concept_b.</summary>
        public static readonly string[] Concepts = { "slope", "area", "crossing" };
        static readonly string[][] QuestionTips =
        {
            new[] { "height_is_speed", "end_at_zero" },
            new[] { "slope_formula", "brake_slope" },
            new[] { "area_shapes", "gate_and_zone", "speed_limit" },
        };

        public static string[] Tips(int question) => question >= 1 && question <= 3 ? QuestionTips[question - 1] : new string[0];

        public static string TipText(string tip)
        {
            switch (tip)
            {
                case "height_is_speed": return "Tip: the height of the line is the speed. Put each point at the speed the story gives.";
                case "end_at_zero": return "Tip: every story ends at rest. Finish each graph at 0 m/s.";
                // Question 2 (faster or slower) and Question 3 (all three) are speed stories; the tip names stay the plan's.
                case "slope_formula": return "Tip: 'twice as fast' means double the car's speed (16 m/s → 32 m/s).";
                case "brake_slope": return "Tip: a steady speed is a flat line. Keep it flat, then drop to 0 m/s at the stop time.";
                case "area_shapes": return "Tip: the area under each line is how far that vehicle goes.";
                case "gate_and_zone": return "Tip: draw one vehicle at a time. Put a point at every speed and time its story gives.";
                case "speed_limit": return "Tip: a story that starts 'Start at 16 m/s' begins at that height, not at 0.";
                default: return "";
            }
        }

        /// <summary>The hint shown after this many failed runs on a variant: 1 (segment areas, red ring) from
        /// hintAfter on, 2 (dashed outline) one run later. hintAfter 2 is the game's own ladder.</summary>
        public static int HintLevel(int failedRuns, int hintAfter) => failedRuns >= hintAfter + 1 ? 2 : failedRuns >= hintAfter ? 1 : 0;

        public static string QuestionId(int slot, bool wordingB) => Concepts[slot] + (wordingB ? "_b" : "_a");

        public static StgActivePlan Sanitize(string planId, int startLevel, IList<StgPlanLevel> levels, IList<string> questionIds)
        {
            var a = new StgActivePlan { planId = planId ?? "" };
            if (startLevel >= 0 && startLevel <= 2) a.startLevel = startLevel;
            else a.fixes.Add("startLevel " + startLevel + " -> 0");
            var seen = new bool[3];
            if (levels != null)
                foreach (var p in levels)
                {
                    if (p == null || p.level < 0 || p.level > 2 || seen[p.level]) { a.fixes.Add("dropped an unknown or repeated level"); continue; }
                    seen[p.level] = true;
                    int q = p.level + 1;
                    string where = "Question " + q + ": ";
                    var picked = new List<int>();
                    if (p.variants != null)
                        foreach (var id in p.variants)
                        {
                            int index = id != null && id.Length == 2 && id[0] == (char)('0' + q) && id[1] >= 'A' && id[1] <= 'D' ? id[1] - 'A' : -1;
                            if (index < 0 || picked.Contains(index)) { a.fixes.Add(where + "dropped variant " + id); continue; }
                            picked.Add(index);
                        }
                    if (picked.Count >= 2) a.order[p.level].AddRange(picked);
                    else a.fixes.Add(where + "fewer than 2 variants: the game's own order");
                    int runs = Math.Max(MinRuns, Math.Min(MaxRuns, p.runs));
                    if (runs != p.runs) a.fixes.Add(where + "runs " + p.runs + " -> " + runs);
                    a.runs[p.level] = runs;
                    int hint = Math.Max(MinHintAfter, Math.Min(MaxHintAfter, p.hintAfter));
                    if (hint != p.hintAfter) a.fixes.Add(where + "hintAfter " + p.hintAfter + " -> " + hint);
                    a.hintAfter[p.level] = hint;
                    string tip = p.tip ?? "";
                    if (tip.Length > 0 && Array.IndexOf(Tips(q), tip) < 0) { a.fixes.Add(where + "dropped tip " + tip); tip = ""; }
                    a.tips[p.level] = tip;
                }
            for (int slot = 0; slot < 3; slot++)
            {
                string id = questionIds != null && slot < questionIds.Count ? questionIds[slot] : null;
                if (id == QuestionId(slot, true)) a.wordingB[slot] = true;
                else if (id != QuestionId(slot, false)) a.fixes.Add("final check " + Concepts[slot] + ": " + (id ?? "missing") + " -> " + QuestionId(slot, false));
            }
            return a;
        }
    }
}