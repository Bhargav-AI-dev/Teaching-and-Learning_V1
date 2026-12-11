using System;
using System.Collections.Generic;
using System.IO;
using DistanceTimeGraph.Logic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace DistanceTimeGraph
{
    /// Distance Time Graph's files in the StudentData folder shared with the personalisation agent (Agent/README.md).
    /// The folder, the roster and file safety come from TeachingAndLearning.StudentData.StudentDataStore. This game keeps
    /// the first layout, without a module folder:
    ///     question_bank.json                                   read here
    ///     students/&lt;id&gt;/plan.json                        written by the agent, read here at session start
    ///     students/&lt;id&gt;/sessions/&lt;sessionId&gt;.json     written here after every run and final check
    public static class StudentStore
    {
        public static string Root
        {
            get => StudentDataStore.Root;
            set => StudentDataStore.Root = value;
        }

        public static bool Available => StudentDataStore.Available;

        public static List<RosterEntry> Roster() => StudentDataStore.Roster();

        /// The class's question bank (invalid questions dropped), or the three built-in questions when there is none.
        public static List<AssessmentQuestion> Bank()
        {
            var b = StudentDataStore.ReadJson<QuestionBank>(StudentDataStore.BankPath(null));
            var list = new List<AssessmentQuestion>();
            if (b?.questions != null)
                foreach (var q in b.questions)
                {
                    var errors = q == null ? new List<string> { "empty" } : PlanValidator.QuestionErrors(q);
                    if (errors.Count == 0) list.Add(q);
                    else Dtg.Log($"question bank: skipped {q?.id}: {string.Join("; ", errors)}");
                }
            if (list.Count == 0) list.AddRange(Assessment.Questions());
            return list;
        }

        public static string StudentDir(string id) => StudentDataStore.StudentDir(id, null);

        /// The student's plan, cleaned so the game can always play it, or null when there is none (or it is unreadable).
        public static SessionPlan Plan(string id, IList<AssessmentQuestion> bank)
        {
            var plan = StudentDataStore.ReadJson<SessionPlan>(Path.Combine(StudentDir(id), "plan.json"));
            if (plan == null) return null;
            var fixes = new List<string>();
            var clean = PlanValidator.Sanitize(plan, bank, fixes);
            Dtg.Log($"plan {clean.planId} for {id}" + (fixes.Count > 0 ? $", repaired: {string.Join(" | ", fixes)}" : ""));
            return clean;
        }

        public static void WriteSession(SessionLog log) =>
            StudentDataStore.WriteAtomic(Path.Combine(StudentDir(log.studentId), "sessions", log.sessionId + ".json"), JsonUtility.ToJson(log, true));
    }
}