using System;
using System.Collections.Generic;
using System.Globalization;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>One planned problem in plan.json (Agent/tutor_agent/modules/equations_of_motion/models.py Problem).
    /// The game writes the wording from the numbers (<see cref="EomProblemText"/>).</summary>
    [Serializable]
    public sealed class EomPlanProblem
    {
        public string id = "";
        public string family = "";
        public string who = "";
        public double u, a, t, s;
        public int difficulty = 1;
    }

    /// <summary>StudentData/students/&lt;id&gt;/equations_of_motion/plan.json, written by the personalisation agent.</summary>
    [Serializable]
    public sealed class EomPlan : PlanHeader
    {
        public bool showSymbolCard;
        public List<EomPlanProblem> escape = new List<EomPlanProblem>();
        public List<EomPlanProblem> gallery = new List<EomPlanProblem>();
    }

    /// <summary>A plan made safe to play: every problem passed <see cref="EomPlanValidator"/>.</summary>
    public sealed class EomActivePlan
    {
        public string planId = "";
        public int startLevel;
        public bool showSymbolCard;
        /// <summary>Planned problems per family, in play order. A family that is missing keeps the standard problems.</summary>
        public readonly Dictionary<EomProblemFamily, List<EomProblemVariant>> problems = new Dictionary<EomProblemFamily, List<EomProblemVariant>>();
        /// <summary>The first final check's questions, one per equation, or null for the standard draw.</summary>
        public List<string> questionIds;
        public readonly List<string> fixes = new List<string>();
    }

    /// <summary>Wording of a problem from its numbers. <see cref="EomDefaultContent"/> uses it too, so a plan with the
    /// standard numbers shows the standard text.</summary>
    public static class EomProblemText
    {
        const string MS2 = " m/s\u00b2";
        public static readonly string[] Moving = { "A car", "A cyclist", "A cart", "A scooter", "A runner", "A skateboarder" };
        public static readonly string[] Cruising = { "A train", "A bus", "A boat", "A truck", "A tram" };

        public static string N(double x) { return x.ToString("0.##", CultureInfo.InvariantCulture); }

        public static string For(EomProblemFamily f, double u, double a, double t, double s, string who)
        {
            switch (f)
            {
                case EomProblemFamily.FinalVelocity:
                    string start = u == 0 ? who + " starts from rest and accelerates" : who + " moving at " + N(u) + " m/s accelerates";
                    return start + " uniformly at " + N(a) + MS2 + " for " + N(t) + " s. What is the final velocity?";
                case EomProblemFamily.ZeroAccelerationDisplacement:
                    return who + " moves in a straight line at " + N(u) + " m/s for " + N(t) + " s with zero acceleration. Taking forward as positive, what is its displacement?";
                case EomProblemFamily.UpwardMotion:
                    return "Positive is upward. A ball is thrown up at +" + N(u) + " m/s with a constant acceleration of \u221210" + MS2 + ". What is its velocity after " + N(t) + " s?";
                case EomProblemFamily.GalleryVelocity:
                    return "u = " + N(u) + " m/s, a = " + N(a) + MS2 + ", t = " + N(t) + " s. Find v.";
                case EomProblemFamily.GalleryDisplacement:
                    return "u = " + N(u) + " m/s, a = " + N(a) + MS2 + ", t = " + N(t) + " s. Find s.";
                default:
                    return "u = " + N(u) + " m/s, a = " + N(a) + MS2 + ", s = " + N(s) + " m, moving forward the whole time. Find v without using time.";
            }
        }

        /// <summary>A playable variant with the family's knowns, unknown and wording.</summary>
        public static EomProblemVariant Make(string id, EomProblemFamily f, double u, double a, double t, double s, string who)
        {
            string text = For(f, u, a, t, s, who);
            EomProblemVariant p;
            switch (f)
            {
                case EomProblemFamily.FinalVelocity:
                case EomProblemFamily.GalleryVelocity:
                    p = EomProblemVariant.Make(id, f, EomQuantity.V, text, u: u, a: a, t: t); break;
                case EomProblemFamily.ZeroAccelerationDisplacement:
                    p = EomProblemVariant.Make(id, f, EomQuantity.S, text, u: u, a: 0, t: t); break;
                case EomProblemFamily.UpwardMotion:
                    p = EomProblemVariant.Make(id, f, EomQuantity.V, text, u: u, a: EomKinematicsMath.Gravity, t: t);
                    p.positiveDirection = "upward";
                    return p;
                case EomProblemFamily.GalleryDisplacement:
                    p = EomProblemVariant.Make(id, f, EomQuantity.S, text, u: u, a: a, t: t); break;
                default:
                    p = EomProblemVariant.Make(id, f, EomQuantity.V, text, u: u, a: a, s: s); break;
            }
            p.forwardContinues = true;
            return p;
        }
    }

    /// <summary>Hard limits of a planned problem. Mirrors Agent/tutor_agent/modules/equations_of_motion/rules.py: keep the
    /// two in step when a limit changes.</summary>
    public static class EomPlanValidator
    {
        public const double Step = 0.5, UMax = 30, AMin = 0.5, AMax = 10, TMin = 0.5, TMax = 12;
        public const double UpUMin = 5, UpUMax = 40, UpTMax = 4, SMin = 0.5, SMax = 200, MaxAnswer = 500;
        public const int PerFamilyMin = 2, PerFamilyMax = 4;

        static bool OnStep(double x) { return !double.IsNaN(x) && !double.IsInfinity(x) && Math.Abs(x / Step - Math.Round(x / Step)) < 1e-6; }
        static bool In(double x, double lo, double hi) { return x >= lo - 1e-9 && x <= hi + 1e-9; }

        public static bool TryFamily(string name, out EomProblemFamily f)
        {
            f = EomProblemFamily.FinalVelocity;
            if (string.IsNullOrEmpty(name)) return false;
            foreach (EomProblemFamily x in Enum.GetValues(typeof(EomProblemFamily)))
                if (x.ToString() == name) { f = x; return true; }
            return false;
        }

        public static bool IsEscape(EomProblemFamily f) { return (int)f <= 2; }

        public static double Answer(EomProblemFamily f, EomPlanProblem p)
        {
            switch (f)
            {
                case EomProblemFamily.FinalVelocity:
                case EomProblemFamily.GalleryVelocity: return p.u + p.a * p.t;
                case EomProblemFamily.UpwardMotion: return p.u + EomKinematicsMath.Gravity * p.t;
                case EomProblemFamily.ZeroAccelerationDisplacement: return p.u * p.t;
                case EomProblemFamily.GalleryDisplacement: return p.u * p.t + 0.5 * p.a * p.t * p.t;
                default: return Math.Sqrt(Math.Max(0, p.u * p.u + 2 * p.a * p.s));
            }
        }

        /// <summary>Adds the reasons <paramref name="p"/> cannot be played (none = playable).</summary>
        public static bool Validate(EomPlanProblem p, List<string> errors)
        {
            int before = errors.Count;
            if (p == null) { errors.Add("missing problem"); return false; }
            if (string.IsNullOrEmpty(p.id) || p.id.Length > 24) errors.Add("id must be 1-24 characters");
            EomProblemFamily f;
            if (!TryFamily(p.family, out f)) { errors.Add("unknown family " + p.family); return false; }
            if (!OnStep(p.u) || !OnStep(p.a) || !OnStep(p.t) || !OnStep(p.s)) { errors.Add("numbers must be multiples of 0.5"); return false; }
            if (f == EomProblemFamily.UpwardMotion)
            {
                if (!In(p.u, UpUMin, UpUMax)) errors.Add("u must be 5-40 m/s");
                if (!In(p.t, TMin, UpTMax)) errors.Add("t must be 0.5-4 s");
                if (p.a != EomKinematicsMath.Gravity) errors.Add("a must be -10");
                if (errors.Count == before && p.u + EomKinematicsMath.Gravity * p.t < 0) errors.Add("the ball would be falling");
            }
            else
            {
                double lo = f == EomProblemFamily.ZeroAccelerationDisplacement ? 0.5 : 0;
                if (!In(p.u, lo, UMax)) errors.Add("u must be " + lo.ToString(CultureInfo.InvariantCulture) + "-30 m/s");
                if (f == EomProblemFamily.ZeroAccelerationDisplacement) { if (p.a != 0) errors.Add("a must be 0"); }
                else if (!In(p.a, AMin, AMax)) errors.Add("a must be 0.5-10 m/s\u00b2");
                if (f == EomProblemFamily.GalleryNoTimeVelocity)
                {
                    if (!In(p.s, SMin, SMax)) errors.Add("s must be 0.5-200 m");
                    else if (errors.Count == before)
                    {
                        double v = Math.Sqrt(p.u * p.u + 2 * p.a * p.s);
                        if (Math.Abs(v - Math.Round(v)) > 1e-6) errors.Add("u\u00b2 + 2as must be a perfect square");
                    }
                }
                else if (!In(p.t, TMin, TMax)) errors.Add("t must be 0.5-12 s");
            }
            if (f == EomProblemFamily.FinalVelocity && Array.IndexOf(EomProblemText.Moving, p.who) < 0) errors.Add("unknown who " + p.who);
            if (f == EomProblemFamily.ZeroAccelerationDisplacement && Array.IndexOf(EomProblemText.Cruising, p.who) < 0) errors.Add("unknown who " + p.who);
            if (errors.Count == before && Math.Abs(Answer(f, p)) > MaxAnswer) errors.Add("the answer is too large");
            return errors.Count == before;
        }
    }

    /// <summary>Reads a student's Equations of Motion plan and checks every value before the game uses it. Anything
    /// unsafe is dropped (and listed in fixes): a problem type with fewer than 2 playable problems keeps the standard ones.</summary>
    public static class EomPlanLoader
    {
        public const string ModuleKey = "equations_of_motion";

        /// <summary>Concept of a final-check question (Agent question_bank.json).</summary>
        public static string Concept(EomEquationId e) { return e == EomEquationId.VelocityDisplacement ? "choose_equation" : "apply_equations"; }

        public static EomActivePlan Load(RosterEntry student, IList<EomQuestionDefinition> questions)
        {
            if (student == null) return null;
            var plan = StudentDataStore.ReadPlan<EomPlan>(student.id, ModuleKey);
            if (plan == null) return null;
            var active = Sanitize(plan, questions);
            Debug.Log("[Eom] plan " + active.planId + " for " + student.id + (active.fixes.Count > 0 ? ", repaired: " + string.Join(" | ", active.fixes.ToArray()) : ""));
            return active;
        }

        public static EomActivePlan Sanitize(EomPlan plan, IList<EomQuestionDefinition> questions)
        {
            var a = new EomActivePlan { planId = plan.planId ?? "", showSymbolCard = plan.showSymbolCard };
            if (plan.startLevel >= 0 && plan.startLevel <= 2) a.startLevel = plan.startLevel;
            else a.fixes.Add("startLevel " + plan.startLevel + " -> 1");
            Collect(plan.escape, true, a);
            Collect(plan.gallery, false, a);
            a.questionIds = Questions(plan.questionIds, questions, a.fixes);
            return a;
        }

        static void Collect(List<EomPlanProblem> list, bool escape, EomActivePlan a)
        {
            var byFamily = new Dictionary<EomProblemFamily, List<EomProblemVariant>>();
            var seen = new HashSet<string>();
            var numbers = new HashSet<string>();
            string where = escape ? "Level 2: " : "Level 3: ";
            if (list != null)
                foreach (var p in list)
                {
                    var errors = new List<string>();
                    EomProblemFamily f;
                    if (p == null || !EomPlanValidator.TryFamily(p.family, out f) || EomPlanValidator.IsEscape(f) != escape) { a.fixes.Add(where + "dropped a problem of the wrong level"); continue; }
                    if (!EomPlanValidator.Validate(p, errors)) { a.fixes.Add(where + "dropped " + p.id + " (" + errors[0] + ")"); continue; }
                    string key = f + "|" + p.u + "|" + p.a + "|" + p.t + "|" + p.s;
                    if (!seen.Add(p.id) || !numbers.Add(key)) { a.fixes.Add(where + "dropped " + p.id + " (duplicate)"); continue; }
                    List<EomProblemVariant> group;
                    if (!byFamily.TryGetValue(f, out group)) byFamily[f] = group = new List<EomProblemVariant>();
                    if (group.Count < EomPlanValidator.PerFamilyMax) group.Add(EomProblemText.Make(p.id, f, p.u, p.a, p.t, p.s, p.who));
                }
            foreach (EomProblemFamily f in Enum.GetValues(typeof(EomProblemFamily)))
            {
                if (EomPlanValidator.IsEscape(f) != escape) continue;
                List<EomProblemVariant> group;
                if (byFamily.TryGetValue(f, out group) && group.Count >= EomPlanValidator.PerFamilyMin) a.problems[f] = group;
                else a.fixes.Add(where + f + ": too few playable problems, using the standard ones");
            }
        }

        static List<string> Questions(List<string> ids, IList<EomQuestionDefinition> bank, List<string> fixes)
        {
            if (ids == null || ids.Count == 0) return null;
            var found = new List<string>();
            var equations = new HashSet<EomEquationId>();
            foreach (var id in ids)
            {
                EomQuestionDefinition q = null;
                if (bank != null) foreach (var x in bank) if (x != null && x.id == id) { q = x; break; }
                if (q != null && equations.Add(q.family)) found.Add(id);
            }
            if (found.Count == 3) return found;
            fixes.Add("questionIds need one known question per equation, using the standard ones");
            return null;
        }

        /// <summary>The config with the plan's problems: a runtime copy, the asset itself is never changed.</summary>
        public static EomGameConfig Apply(EomGameConfig source, EomActivePlan plan)
        {
            var c = UnityEngine.Object.Instantiate(source);
            c.name = source.name + " (plan)";
            c.hideFlags = HideFlags.DontSave;
            c.EnsureContent();
            foreach (var def in c.escapeProblems) Use(def, plan);
            foreach (var def in c.galleryProblems) Use(def, plan);
            return c;
        }

        static void Use(EomProblemDefinition def, EomActivePlan plan)
        {
            List<EomProblemVariant> list;
            if (def == null || !plan.problems.TryGetValue(def.family, out list)) return;
            def.variants = new List<EomProblemVariant>(list);
            def.ordered = true;
        }
    }
}