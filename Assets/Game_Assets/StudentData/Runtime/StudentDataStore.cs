using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace TeachingAndLearning.StudentData
{
    /// The StudentData folder shared by every module and the personalisation agent (Agent/README.md):
    ///     roster.json                                         the class list
    ///     study.json                                          optional: study id, site, facilitator, default condition, askConfidence
    ///     &lt;module&gt;/question_bank.json                     a module's final-check questions
    ///     students/&lt;id&gt;/&lt;module&gt;/plan.json            written by the agent, read at session start
    ///     students/&lt;id&gt;/&lt;module&gt;/sessions/*.json      written by the game after every run and final check
    /// Where it is: the TL_STUDENT_DATA (or older DTG_STUDENT_DATA) environment variable if set; in the Editor, next to
    /// Assets/; in a desktop build, next to the executable (else the build's data folder); on Android (Quest),
    /// Application.persistentDataPath.
    public static class StudentDataStore
    {
        static readonly Regex SafeId = new Regex("^[A-Za-z0-9_-]{1,40}$");
        static string root;

        public static string Root
        {
            get
            {
                if (root != null) return root;
                foreach (var name in new[] { "TL_STUDENT_DATA", "DTG_STUDENT_DATA" })
                {
                    string env = Environment.GetEnvironmentVariable(name);
                    if (!string.IsNullOrEmpty(env)) return root = env;
                }
#if UNITY_EDITOR
                root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "StudentData"));
#elif UNITY_ANDROID || UNITY_IOS
                root = Path.Combine(Application.persistentDataPath, "StudentData");
#else
                string exeDir = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                root = Path.Combine(exeDir, "StudentData");
                if (!Directory.Exists(root)) root = Path.Combine(Application.dataPath, "StudentData");
#endif
                return root;
            }
            set => root = value;
        }

        public static bool Available => Directory.Exists(Root);

        /// Letters, digits, - and _ only, so an id can never leave the students folder.
        public static bool IsSafeId(string id) => id != null && SafeId.IsMatch(id);

        public static List<RosterEntry> Roster()
        {
            var r = ReadJson<Roster>(Path.Combine(Root, "roster.json"));
            var list = new List<RosterEntry>();
            if (r?.students == null) return list;
            foreach (var s in r.students)
                if (s != null && IsSafeId(s.id)) list.Add(s);
                else Debug.Log($"[StudentData] roster: skipped student id '{s?.id}' (letters, digits, - and _ only)");
            return list;
        }

        /// StudentData/study.json, or an empty StudyInfo when there is none.
        public static StudyInfo Study() => ReadJson<StudyInfo>(Path.Combine(Root, "study.json")) ?? new StudyInfo();

        // ---------------------------------------------------------------- paths
        /// students/&lt;id&gt;/&lt;module&gt;, or students/&lt;id&gt; for the first game's layout (module null or empty).
        public static string StudentDir(string studentId, string module)
        {
            if (!IsSafeId(studentId)) throw new ArgumentException($"bad student id '{studentId}'");
            string dir = Path.Combine(Root, "students", studentId);
            if (string.IsNullOrEmpty(module)) return dir;
            if (!IsSafeId(module)) throw new ArgumentException($"bad module key '{module}'");
            return Path.Combine(dir, module);
        }

        public static string PlanPath(string studentId, string module) => Path.Combine(StudentDir(studentId, module), "plan.json");
        public static string SessionPath(string studentId, string module, string sessionId) => Path.Combine(StudentDir(studentId, module), "sessions", sessionId + ".json");
        public static string BankPath(string module) => string.IsNullOrEmpty(module) ? Path.Combine(Root, "question_bank.json") : Path.Combine(Root, module, "question_bank.json");

        // ---------------------------------------------------------------- plans and sessions
        /// The student's plan for a module, or null when there is none or it cannot be read. The module must still
        /// check every value before using it: the file comes from outside the game.
        public static T ReadPlan<T>(string studentId, string module) where T : PlanHeader
        {
            if (!IsSafeId(studentId)) return null;
            var plan = ReadJson<T>(PlanPath(studentId, module));
            if (plan != null && !string.IsNullOrEmpty(plan.module) && !string.IsNullOrEmpty(module) && plan.module != module)
            {
                Debug.LogWarning($"[StudentData] plan for {studentId} is for module '{plan.module}', not '{module}'; ignored");
                return null;
            }
            return plan;
        }

        static readonly Regex HashField = new Regex("\"agentHash\"\\s*:\\s*\"([0-9a-f]*)\"");
        static readonly Regex JsonSpace = new Regex("[ \\t\\r\\n]+");

        /// True when the plan file's text changed after the agent wrote it (models.py plan_edited does the same):
        /// the SHA-256 of the text without JSON whitespace, with agentHash blanked, no longer starts with agentHash.
        /// False for a plan without agentHash; its teacherEdited says.
        public static bool PlanEdited(string studentId, string module)
        {
            try
            {
                string path = PlanPath(studentId, module);
                return File.Exists(path) && PlanTextEdited(File.ReadAllText(path));
            }
            catch (Exception) { return false; }
        }

        public static bool PlanTextEdited(string text)
        {
            var m = HashField.Match(text ?? "");
            if (!m.Success || m.Groups[1].Length == 0) return false;
            string blank = text.Substring(0, m.Groups[1].Index) + text.Substring(m.Groups[1].Index + m.Groups[1].Length);
            return Fingerprint(blank) != m.Groups[1].Value;
        }

        static string Fingerprint(string text)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(JsonSpace.Replace(text, "")));
                var sb = new System.Text.StringBuilder(16);
                for (int i = 0; i < 8; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public static void WriteSession(ModuleSessionLog log) =>
            WriteAtomic(SessionPath(log.studentId, log.module, log.sessionId), JsonUtility.ToJson(log, true));

        // ---------------------------------------------------------------- files
        public static T ReadJson<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path)) return null;
                string text = File.ReadAllText(path);   // File.ReadAllText drops a UTF-8 BOM
                return string.IsNullOrWhiteSpace(text) ? null : JsonUtility.FromJson<T>(text);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[StudentData] could not read {path}: {e.Message}");
                return null;
            }
        }

        /// Write to a temporary file, then swap it in, so the agent never reads half a file.
        public static void WriteAtomic(string path, string text)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, text);
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[StudentData] could not write {path}: {e.Message}");
            }
        }
    }
}