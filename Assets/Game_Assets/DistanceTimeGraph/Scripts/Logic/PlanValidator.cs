using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DistanceTimeGraph.Logic
{
    /// The hard limits of a personalised plan and a solver that proves every course is winnable under its rules.
    /// Mirrors Agent/tutor_agent/modules/distance_time_graph/rules.py: keep the two in step when a limit changes. The agent checks plans before it
    /// writes them; the game checks them again (Sanitize) and replaces anything unsafe, so a bad file never breaks a lesson.
    public static class PlanValidator
    {
        public const int MaxTime = 20, MaxDistance = 80;
        public const int Themes = 6, Islands = 3, Lighting = 4, LandmarkCount = 9;

        public static readonly HashSet<string> TemplateKeys = new HashSet<string>
        {
            "L1.start", "L1.goal", "L1.half",
            "L2.waitPad", "L2.bridgeEnd", "L2.bridgeOpen", "L2.bridgeClose", "L2.waitTime", "L2.waitStart",
            "L3.turnaround", "L3.goal", "L3.back", "L3.total",
        };
        static readonly Regex Placeholder = new Regex(@"\{(L[123]\.[A-Za-z]+)\}");

        public static bool IsSafeId(string id) => TeachingAndLearning.StudentData.StudentDataStore.IsSafeId(id);

        static bool Whole(float x) => Math.Abs(x - Math.Round(x)) < 1e-4;

        /// Why a course is outside what the scene can show (empty when fine).
        public static List<string> CourseErrors(VariantSpec c)
        {
            var e = new List<string>();
            if (string.IsNullOrEmpty(c.id) || c.id.Length > 16) e.Add("id must be 1-16 characters");
            if ((c.title ?? "").Length > 40 || (c.story ?? "").Length > 120 || (c.place ?? "").Length > 40) e.Add("title/story/place too long");
            if (c.theme < 0 || c.theme >= Themes || c.islands < 0 || c.islands >= Islands || c.lighting < 0 || c.lighting >= Lighting)
                e.Add("theme 0-5, islands 0-2, lighting 0-3");
            if ((int)c.landmark < 0 || (int)c.landmark >= LandmarkCount) e.Add("landmark 0-8");
            if (new[] { c.start, c.goal, c.waitPad, c.bridgeEnd, c.turnaround }.Any(d => d % 5 != 0)) e.Add("distances must be multiples of 5 m");
            if (e.Count > 0) return e;

            switch (c.kind)
            {
                case LevelKind.Rising:
                    if (c.goal < 10 || c.goal > MaxDistance) e.Add($"Level 1 goal {c.goal} m: must be 10-80 m");
                    else if (c.start < 0 || c.start > c.goal - 10) e.Add($"Level 1 start {c.start} m: must be 0 to goal-10 m");
                    break;
                case LevelKind.Waiting:
                    int span = c.bridgeEnd - c.waitPad;
                    if (c.start != 0) e.Add("Level 2 starts at 0 m");
                    else if (c.waitPad < 10 || c.waitPad > 70) e.Add($"Level 2 sync pad {c.waitPad} m: must be 10-70 m");
                    else if (span < 10 || span > 20 || c.bridgeEnd > MaxDistance) e.Add($"Level 2 bridge {c.waitPad}->{c.bridgeEnd} m: must be 10-20 m long and end by 80 m");
                    else if (!Whole(c.bridgeOpen) || !Whole(c.bridgeClose) || !Whole(c.waitTime)) e.Add("Level 2 times must be whole seconds");
                    else if (c.bridgeOpen < 4 || c.bridgeOpen > 15) e.Add($"Level 2 bridge opens at {c.bridgeOpen} s: must be 4-15 s");
                    else if (c.bridgeClose - c.bridgeOpen < 3 || c.bridgeClose > 18) e.Add($"Level 2 bridge {c.bridgeOpen}-{c.bridgeClose} s: open at least 3 s, closing by 18 s");
                    else if (c.waitTime < 1 || c.waitTime > 5) e.Add($"Level 2 wait {c.waitTime} s: must be 1-5 s");
                    else if (c.bridgeOpen < c.waitTime + 1) e.Add("Level 2 bridge must open at least waitTime+1 s");
                    break;
                case LevelKind.Returning:
                    if (c.start != 0) e.Add("Level 3 starts at 0 m");
                    else if (c.turnaround < 30 || c.turnaround > MaxDistance) e.Add($"Level 3 turnaround {c.turnaround} m: must be 30-80 m");
                    else if (c.goal < 0 || c.goal > c.turnaround - 10) e.Add($"Level 3 return target {c.goal} m: must be 0 to turnaround-10 m");
                    break;
                default:
                    e.Add($"unknown kind {(int)c.kind}");
                    break;
            }
            return e;
        }

        public static List<string> RulesErrors(RunRules r)
        {
            var e = new List<string>();
            if (r.maxSpeed != 0 && (r.maxSpeed < 2 || r.maxSpeed > 40)) e.Add("maxSpeed must be 0 (off) or 2-40 m/s");
            if (r.finishBy != 0 && (r.finishBy < 5 || r.finishBy > MaxTime || !Whole(r.finishBy))) e.Add("finishBy must be 0 (off) or 5-20 whole seconds");
            if (r.maxPoints != 0 && (r.maxPoints < 2 || r.maxPoints > 10)) e.Add("maxPoints must be 0 (off) or 2-10");
            return e;
        }

        static int Seconds(float distance, float speed)
        {
            if (distance <= 0) return 0;
            return Math.Max(1, speed > 0 ? (int)Math.Ceiling(distance / speed - 1e-4) : 1);
        }

        /// A fastest winning graph for the course under the rules, or null when there is none within 20 s, the time
        /// budget and the point limit.
        public static List<GraphPoint> Solve(VariantSpec c, RunRules r = null)
        {
            r = r ?? new RunRules();
            float s = r.maxSpeed;
            var pts = new List<GraphPoint> { new GraphPoint(0, c.start) };
            if (c.kind == LevelKind.Rising)
                pts.Add(new GraphPoint(Seconds(c.goal - c.start, s), c.goal));
            else if (c.kind == LevelKind.Waiting)
            {
                int arrive = Seconds(c.waitPad, s);
                int leave = Math.Max(arrive + (int)Math.Ceiling(c.waitTime - 1e-4), (int)Math.Ceiling(c.bridgeOpen - 1e-4));
                int end = leave + Seconds(c.bridgeEnd - c.waitPad, s);
                if (end > c.bridgeClose + 1e-4) return null;
                pts.Add(new GraphPoint(arrive, c.waitPad));
                pts.Add(new GraphPoint(leave, c.waitPad));
                pts.Add(new GraphPoint(end, c.bridgeEnd));
            }
            else
            {
                int outT = Seconds(c.turnaround, s);
                int back = outT + Seconds(c.turnaround - c.goal, s);
                pts.Add(new GraphPoint(outT, c.turnaround));
                pts.Add(new GraphPoint(back, c.goal));
            }
            for (int i = 1; i < pts.Count; i++) if (pts[i].t <= pts[i - 1].t) return null;
            int last = pts[pts.Count - 1].t;
            if (last > MaxTime) return null;
            if (r.finishBy > 0 && last > r.finishBy + 1e-4) return null;
            if (r.maxPoints > 0 && pts.Count > r.maxPoints) return null;
            return pts;
        }

        public static List<string> QuestionErrors(AssessmentQuestion q)
        {
            var e = new List<string>();
            if (q.options == null || q.options.Length != 3 || q.correct < 0 || q.correct > 2) e.Add($"question {q.id}: needs 3 options and correct 0-2");
            if (q.level < 1 || q.level > 3) e.Add($"question {q.id}: level must be 1-3 (the level whose idea it checks)");
            foreach (var text in new[] { q.prompt }.Concat(q.options ?? new string[0]))
                foreach (Match m in Placeholder.Matches(text ?? ""))
                    if (!TemplateKeys.Contains(m.Groups[1].Value)) e.Add($"question {q.id}: unknown placeholder {{{m.Groups[1].Value}}}");
            return e;
        }

        /// Everything the game would reject or replace. An empty list means the game plays the plan exactly.
        public static List<string> PlanErrors(SessionPlan plan, IList<AssessmentQuestion> bank)
        {
            var e = new List<string>();
            if (plan.levels == null || plan.levels.Count != 3 || plan.levels.Select(l => l.level).SequenceEqual(new[] { 0, 1, 2 }) == false)
                return new List<string> { "plan must have levels 0, 1, 2 in order" };
            foreach (var lp in plan.levels)
            {
                string name = $"Level {lp.level + 1}";
                var rules = lp.rules ?? new RunRules();
                var ruleErrors = RulesErrors(rules);
                e.AddRange(ruleErrors.Select(x => $"{name} rules: {x}"));
                var courses = lp.courses ?? new List<VariantSpec>();
                if (courses.Count < 1 || courses.Count > 6) e.Add($"{name}: give 1-6 courses");
                if (courses.Select(c => c.id).Distinct().Count() != courses.Count) e.Add($"{name}: duplicate course ids");
                foreach (var c in courses)
                {
                    if ((int)c.kind != lp.level) { e.Add($"{name} course {c.id}: wrong kind {(int)c.kind}"); continue; }
                    var errs = CourseErrors(c);
                    e.AddRange(errs.Select(x => $"{name} course {c.id}: {x}"));
                    if (errs.Count == 0 && ruleErrors.Count == 0 && Solve(c, rules) == null)
                        e.Add($"{name} course {c.id}: cannot be won under the rules");
                }
                if ((lp.hintText ?? "").Length > 160) e.Add($"{name}: hintText longer than 160 characters");
                if (lp.hintAfterFailures < 0 || lp.hintAfterFailures > 5) e.Add($"{name}: hintAfterFailures must be 0-5");
            }
            if (plan.startLevel < 0 || plan.startLevel > 2) e.Add("startLevel must be 0, 1 or 2");
            if (plan.minDifferences < 1 || plan.minDifferences > 6) e.Add("minDifferences must be 1-6");
            var q = plan.questionIds ?? new List<string>();
            if (q.Count != 3 || q.Distinct().Count() != 3) e.Add("questionIds must be exactly 3 distinct ids");
            var known = new HashSet<string>((bank ?? new List<AssessmentQuestion>()).Select(x => x.id));
            var missing = q.Where(x => !known.Contains(x)).ToList();
            if (missing.Count > 0) e.Add($"unknown question ids [{string.Join(", ", missing)}]");
            return e;
        }

        /// A copy of the plan the game can always play: unsafe courses, rules and settings are dropped or replaced by
        /// the built-in ones, and every remaining course is winnable under its level's rules. `fixes` lists the changes.
        public static SessionPlan Sanitize(SessionPlan plan, IList<AssessmentQuestion> bank, List<string> fixes)
        {
            var defaults = VariantCatalog.Defaults();
            var clean = new SessionPlan
            {
                schema = plan.schema, planId = plan.planId ?? "", studentId = plan.studentId ?? "", createdUtc = plan.createdUtc ?? "",
                rationale = plan.rationale ?? "", teacherNote = plan.teacherNote ?? "",
                afterFailure = plan.afterFailure == "equal" || plan.afterFailure == "harder" ? plan.afterFailure : "easier",
                minDifferences = plan.minDifferences >= 1 && plan.minDifferences <= 6 ? plan.minDifferences : 3,
                startLevel = plan.startLevel >= 0 && plan.startLevel <= 2 ? plan.startLevel : 0,
            };
            if (clean.afterFailure != plan.afterFailure) fixes.Add($"afterFailure '{plan.afterFailure}' -> easier");
            if (clean.startLevel != plan.startLevel) fixes.Add($"startLevel {plan.startLevel} -> 0");

            for (int level = 0; level < 3; level++)
            {
                var src = plan.levels?.Find(l => l != null && l.level == level);
                var lp = new LevelPlan { level = level };
                if (src != null)
                {
                    lp.rules = src.rules != null && RulesErrors(src.rules).Count == 0 ? src.rules.Clone() : new RunRules();
                    if (src.rules != null && RulesErrors(src.rules).Count > 0) fixes.Add($"Level {level + 1}: rules dropped ({string.Join("; ", RulesErrors(src.rules))})");
                    lp.hints = src.hints ?? new PlanHints();
                    lp.hintText = (src.hintText ?? "").Length <= 160 ? src.hintText ?? "" : src.hintText.Substring(0, 160);
                    lp.hintAfterFailures = Math.Max(0, Math.Min(5, src.hintAfterFailures));
                    lp.ranges = src.ranges ?? new GeneratorRanges();
                    foreach (var c in src.courses ?? new List<VariantSpec>())
                    {
                        if (c == null) continue;
                        var why = (int)c.kind != level ? new List<string> { "wrong kind" } : CourseErrors(c);
                        if (why.Count == 0 && Solve(c, lp.rules) == null) why.Add("cannot be won under the rules");
                        if (why.Count == 0 && lp.courses.Exists(x => x.id == c.id)) why.Add("duplicate id");
                        if (why.Count > 0) { fixes.Add($"Level {level + 1} course {c.id}: dropped ({string.Join("; ", why)})"); continue; }
                        if (lp.courses.Count < 6) lp.courses.Add(c.Clone());
                    }
                }
                else fixes.Add($"Level {level + 1}: missing, built-in courses used");
                if (lp.courses.Count == 0)
                {
                    // Nothing playable left: the built-in courses, which are winnable without rules.
                    lp.courses = defaults.FindAll(c => (int)c.kind == level);
                    if (lp.rules.Any) fixes.Add($"Level {level + 1}: rules dropped with the built-in courses");
                    lp.rules = new RunRules();
                    lp.ranges = new GeneratorRanges();
                }
                clean.levels.Add(lp);
            }

            var known = new HashSet<string>((bank ?? new List<AssessmentQuestion>()).Select(x => x.id));
            foreach (var id in plan.questionIds ?? new List<string>())
                if (known.Contains(id) && !clean.questionIds.Contains(id)) clean.questionIds.Add(id);
                else fixes.Add($"question {id}: not in the bank or repeated, dropped");
            return clean;
        }
    }
}
