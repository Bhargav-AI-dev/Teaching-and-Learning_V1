using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>One level of plan.json (Agent/tutor_agent/modules/acceleration_retardation/models.py LevelPlan): the
    /// order of the level's validated missions and the tip on the mission card. A plan never changes a mission.</summary>
    [Serializable]
    public sealed class ArPlanLevel
    {
        public int level;                                   // 0-based
        public List<string> variants = new List<string>();  // mission ids in play order
        public string tip = "";                             // "" = none, else one of ArPlanLoader.Tips(level)
    }

    /// <summary>StudentData/students/&lt;id&gt;/acceleration_retardation/plan.json, written by the personalisation agent.
    /// questionIds orders the rescue-question kinds.</summary>
    [Serializable]
    public sealed class ArPlan : PlanHeader
    {
        public List<ArPlanLevel> levels = new List<ArPlanLevel>();
    }

    /// <summary>One level of a checked plan. No missions = the game picks as usual.</summary>
    public sealed class ArActiveLevel
    {
        public readonly List<string> variants = new List<string>();
        public string tip = "";
        int next;

        /// <summary>The next planned mission: plan order, cycling, skipping the one just played when there is another.</summary>
        public string NextVariant(string last)
        {
            for (int k = 0; k < variants.Count; k++)
            {
                string id = variants[(next + k) % variants.Count];
                if (id == last && variants.Count > 1) continue;
                next = (next + k + 1) % variants.Count;
                return id;
            }
            return null;
        }
    }

    /// <summary>A plan after every value was checked; fixes lists what was repaired.</summary>
    public sealed class ArActivePlan
    {
        public string planId = "";
        public int startLevel = 1;                          // 1-based, as ArChanceTracker counts
        public readonly ArActiveLevel[] levels = { new ArActiveLevel(), new ArActiveLevel(), new ArActiveLevel() };
        /// <summary>Rescue-question kinds (ArRescueQuestionBank) in the order they are asked.</summary>
        public readonly List<int> questionKinds = new List<int>();
        public readonly List<string> fixes = new List<string>();

        /// <summary>Level 1-3, or null.</summary>
        public ArActiveLevel Level(int number) { return number >= 1 && number <= levels.Length ? levels[number - 1] : null; }
    }

    /// <summary>Reads a student's Acceleration &amp; Retardation plan and checks every value before the game uses it.
    /// Mirrors Agent/tutor_agent/modules/acceleration_retardation/rules.py: unknown missions and tips are dropped, a
    /// level left with fewer than 2 missions plays as standard, and unknown question kinds are ignored.</summary>
    public static class ArPlanLoader
    {
        public const string ModuleKey = "acceleration_retardation";
        public const int MinVariants = 2;
        /// <summary>Indexed by ArRescueQuestionBank kind: 0 speed = distance / time, 1 average speed of a steady speed-up,
        /// 2 distance = speed x time.</summary>
        public static readonly string[] QuestionIds = { "rescue_speed", "rescue_average", "rescue_distance" };
        static readonly string[] QuestionConcepts = { "constant_speed", "uniform_acceleration", "constant_speed" };
        static readonly string[][] LevelTips = { new[] { "half" }, new[] { "climb" }, new[] { "brake_early", "ease_off", "align" } };

        public static string QuestionId(int kind) { return kind >= 0 && kind < QuestionIds.Length ? QuestionIds[kind] : ""; }
        public static string Concept(int kind) { return kind >= 0 && kind < QuestionConcepts.Length ? QuestionConcepts[kind] : ""; }
        /// <summary>The tips a level (1-3) may show.</summary>
        public static string[] Tips(int level) { return level >= 1 && level <= 3 ? LevelTips[level - 1] : new string[0]; }

        public static ArActivePlan Load(RosterEntry student, ArRocketMissionCatalog catalog)
        {
            if (student == null || catalog == null) return null;
            var plan = StudentDataStore.ReadPlan<ArPlan>(student.id, ModuleKey);
            if (plan == null) return null;
            var active = Sanitize(plan, MissionIds(catalog));
            Debug.Log("[Acceleration] plan " + active.planId + " for " + student.id + (active.fixes.Count > 0 ? ", repaired: " + string.Join(" | ", active.fixes.ToArray()) : ""));
            return active;
        }

        /// <summary>The mission ids of levels 1-3 in the catalog.</summary>
        public static List<string>[] MissionIds(ArRocketMissionCatalog catalog)
        {
            var ids = new List<string>[3];
            for (int i = 0; i < 3; i++)
            {
                ids[i] = new List<string>();
                var def = catalog != null ? catalog.GetLevel(i + 1) : null;
                if (def != null) foreach (var v in def.variants) if (v != null) ids[i].Add(v.variantId);
            }
            return ids;
        }

        public static ArActivePlan Sanitize(ArPlan plan, IList<List<string>> missions)
        {
            var a = new ArActivePlan { planId = plan.planId ?? "" };
            if (plan.startLevel >= 0 && plan.startLevel <= 2) a.startLevel = plan.startLevel + 1;
            else a.fixes.Add("startLevel " + plan.startLevel + " -> 0");
            var seen = new bool[3];
            if (plan.levels != null)
                foreach (var p in plan.levels)
                {
                    if (p == null || p.level < 0 || p.level > 2 || seen[p.level]) { a.fixes.Add("dropped an unknown or repeated level"); continue; }
                    seen[p.level] = true;
                    var l = a.levels[p.level];
                    string where = "Level " + (p.level + 1) + ": ";
                    if (p.variants != null)
                        foreach (var id in p.variants)
                        {
                            if (id != null && missions != null && p.level < missions.Count && missions[p.level].Contains(id) && !l.variants.Contains(id)) l.variants.Add(id);
                            else a.fixes.Add(where + "dropped mission " + id);
                        }
                    if (l.variants.Count < MinVariants && l.variants.Count > 0)
                    {
                        l.variants.Clear();
                        a.fixes.Add(where + "fewer than " + MinVariants + " missions, playing the standard ones");
                    }
                    string tip = p.tip ?? "";
                    if (tip.Length == 0 || Array.IndexOf(Tips(p.level + 1), tip) >= 0) l.tip = tip;
                    else a.fixes.Add(where + "unknown tip " + tip);
                }
            for (int i = 0; i < 3; i++) if (!seen[i]) a.fixes.Add("Level " + (i + 1) + ": not in the plan, playing as standard");
            if (plan.questionIds != null)
                foreach (var id in plan.questionIds)
                {
                    int kind = Array.IndexOf(QuestionIds, id);
                    if (kind >= 0 && !a.questionKinds.Contains(kind)) a.questionKinds.Add(kind);
                    else a.fixes.Add("dropped question " + id);
                }
            for (int k = 0; k < QuestionIds.Length; k++)
                if (!a.questionKinds.Contains(k)) { a.questionKinds.Add(k); a.fixes.Add("added question " + QuestionIds[k]); }
            return a;
        }

        /// <summary>The card line for a tip id, or null for none or an unknown id.</summary>
        public static string TipText(string tip)
        {
            switch (tip)
            {
                case "half": return "TIP: the speed starts at 0, so the average speed is only v \u00F7 2.";
                case "climb": return "TIP: climb only from the hover height: distance = target - hover.";
                case "brake_early": return "TIP: brake early and hold it, so the speed falls before the pad.";
                case "ease_off": return "TIP: ease the brake near the pad so the rocket keeps coming down.";
                case "align": return "TIP: use Left/Right to keep the rocket over the pad centre.";
                default: return null;
            }
        }

        /// <summary>The failure code the session log uses for an outcome.</summary>
        public static string Reason(ArMissionKind kind, ArMissionOutcome outcome)
        {
            if (kind == ArMissionKind.Cruise) return "wrong_climb_speed";
            switch (outcome)
            {
                case ArMissionOutcome.FellShort: return "fell_short";
                case ArMissionOutcome.Overshot: return "overshot";
                case ArMissionOutcome.BrakedTooLate: return "braked_too_late";
                case ArMissionOutcome.StoppedAbovePad: return "stopped_above_pad";
                case ArMissionOutcome.HardImpact: return "hard_impact";
                case ArMissionOutcome.OffPad: return "off_pad";
                case ArMissionOutcome.TiltExceeded: return "tilt_exceeded";
                case ArMissionOutcome.Timeout: return "timeout";
                default: return outcome.ToString().ToLowerInvariant();
            }
        }

        /// <summary>Rich-text tags removed, for the session log.</summary>
        public static string Plain(string text) { return string.IsNullOrEmpty(text) ? "" : Regex.Replace(text, "<.*?>", ""); }
    }
}
