// NSPlan: the tutor agent's plan.json for Number Smash (Agent/tutor_agent/modules/distance_displacement/models.py DDPlan)
// and the loader that checks every value before the game uses it (the C# copy of rules.py).
using System;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>One level of plan.json. tier 1-3 picks the walk; walks/questions are what that tier plays (informational:
    /// the game goes by the tier and notes a mismatch).</summary>
    [Serializable]
    public sealed class NSPlanLevel
    {
        public int level;        // 0-based
        public int tier = 1;
        public List<string> walks = new List<string>();
        public List<string> questions = new List<string>();
    }

    /// <summary>StudentData/students/&lt;id&gt;/distance_displacement/plan.json. questionIds: the concept question of Level 1,
    /// 2 and 3, in that order. startLevel is 0-based.</summary>
    [Serializable]
    public sealed class NSPlan : PlanHeader
    {
        public List<NSPlanLevel> levels = new List<NSPlanLevel>();
    }

    /// <summary>A plan after every value was checked (or the default lesson); fixes lists what was repaired.</summary>
    public sealed class NSActivePlan
    {
        /// <summary>"" = the default lesson (no plan): the session log then names "&lt;id&gt;-default".</summary>
        public string planId = "";
        public string source = "";
        public int startLevel;                                       // 0-based
        public readonly int[] tiers = { 1, 1, 1 };
        public readonly string[] conceptQuestions = (string[])NSLevelData.DefaultConceptQuestion.Clone();
        public readonly List<string> fixes = new List<string>();

        public bool IsDefault { get { return planId.Length == 0; } }

        public static NSActivePlan Default() { return new NSActivePlan(); }

        public int Tier(int levelNumber) { return levelNumber >= 1 && levelNumber <= 3 ? tiers[levelNumber - 1] : 1; }

        public string ConceptQuestion(int levelNumber)
        {
            return levelNumber >= 1 && levelNumber <= 3 ? conceptQuestions[levelNumber - 1] : null;
        }

        /// <summary>The level as this plan plays it (tier + concept question).</summary>
        public NSLevelDef Level(int levelNumber) { return NSLevelData.Level(levelNumber, Tier(levelNumber), ConceptQuestion(levelNumber)); }
    }

    /// <summary>Reads and checks a student's plan. Mirrors Agent/tutor_agent/modules/distance_displacement/rules.py: a tier
    /// outside 1-3 is clamped, the tier wins over walks/questions that disagree with it, a concept question that is not
    /// one of its level's concept questions (challenge "" in the bank, same level) is replaced by the level's default, and a
    /// bad startLevel becomes 0. A missing or unreadable plan (or a guest) plays the default lesson.</summary>
    public static class NSPlanLoader
    {
        public const string ModuleKey = NSQuestionBank.ModuleKey;

        /// <summary>The student's checked plan, or the default lesson.</summary>
        public static NSActivePlan Load(RosterEntry student, NSQuestionBank bank)
        {
            if (student == null) return NSActivePlan.Default();
            NSPlan plan = null;
            try { plan = StudentDataStore.ReadPlan<NSPlan>(student.id, ModuleKey); }
            catch (Exception e) { Debug.LogWarning("[Number Smash] plan not read: " + e.Message); }
            if (plan == null) return NSActivePlan.Default();
            var a = Sanitize(plan, bank);
            Debug.Log("[Number Smash] plan " + a.planId + " for " + student.id + ": tiers " + a.tiers[0] + "/" + a.tiers[1] + "/" + a.tiers[2] +
                      ", concept questions " + string.Join(", ", a.conceptQuestions) + ", start Level " + (a.startLevel + 1) +
                      (a.fixes.Count > 0 ? ", repaired: " + string.Join(" | ", a.fixes.ToArray()) : ""));
            return a;
        }

        /// <summary>Parses plan.json text (JsonUtility) and checks it; null text or bad JSON gives the default lesson.</summary>
        public static NSActivePlan FromJson(string json, NSQuestionBank bank)
        {
            if (string.IsNullOrEmpty(json)) return NSActivePlan.Default();
            NSPlan plan;
            try { plan = JsonUtility.FromJson<NSPlan>(json); }
            catch (Exception) { return NSActivePlan.Default(); }
            return plan == null ? NSActivePlan.Default() : Sanitize(plan, bank);
        }

        /// <summary>True when a bank question is one of this level's concept questions (asked at the end of the level).</summary>
        public static bool IsConceptQuestion(NSQuestionBank bank, string id, int levelNumber)
        {
            var q = bank != null ? bank.Get(id) : null;
            return q != null && q.level == levelNumber && string.IsNullOrEmpty(q.challenge);
        }

        public static NSActivePlan Sanitize(NSPlan plan, NSQuestionBank bank)
        {
            bank = bank ?? NSQuestionBank.Defaults();
            var a = new NSActivePlan { planId = string.IsNullOrEmpty(plan.planId) ? "unnamed-plan" : plan.planId, source = plan.source ?? "" };
            if (plan.startLevel >= 0 && plan.startLevel < NSLevelData.LevelCount) a.startLevel = plan.startLevel;
            else a.fixes.Add("startLevel " + plan.startLevel + " -> 0");

            var seen = new bool[NSLevelData.LevelCount];
            if (plan.levels != null)
                foreach (var p in plan.levels)
                {
                    if (p == null || p.level < 0 || p.level >= NSLevelData.LevelCount || seen[p.level]) { a.fixes.Add("dropped an unknown or repeated level"); continue; }
                    seen[p.level] = true;
                    string where = "Level " + (p.level + 1) + ": ";
                    int tier = NSLevelData.ClampTier(p.tier);
                    if (tier != p.tier) a.fixes.Add(where + "tier " + p.tier + " -> " + tier);
                    var def = NSLevelData.Level(p.level + 1, tier, null);
                    if (p.walks != null && p.walks.Count > 0 && string.Join("+", p.walks) != def.VariantId)
                        a.fixes.Add(where + "walks " + string.Join("+", p.walks) + " are not tier " + tier + "'s; playing " + def.VariantId);
                    if (p.questions != null && p.questions.Count > 0 && string.Join("|", p.questions) != string.Join("|", def.MeasurementQuestionIds()))
                        a.fixes.Add(where + "measurement questions differ from tier " + tier + "'s; asking the tier's");
                    bool inBank = true;
                    foreach (var id in def.MeasurementQuestionIds()) if (!bank.Has(id)) inBank = false;
                    if (!inBank) { a.fixes.Add(where + "tier " + tier + "'s questions are not in the bank -> tier 1"); tier = 1; }
                    a.tiers[p.level] = tier;
                }

            for (int i = 0; i < NSLevelData.LevelCount; i++)
            {
                string id = plan.questionIds != null && i < plan.questionIds.Count ? plan.questionIds[i] : null;
                if (id != null && IsConceptQuestion(bank, id, i + 1)) a.conceptQuestions[i] = id;
                else a.fixes.Add("Level " + (i + 1) + ": concept question " + (id ?? "(none)") + " -> " + a.conceptQuestions[i]);
            }
            return a;
        }
    }
}
