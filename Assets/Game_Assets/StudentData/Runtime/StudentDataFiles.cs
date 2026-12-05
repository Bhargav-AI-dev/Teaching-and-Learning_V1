using System;
using System.Collections.Generic;

namespace TeachingAndLearning.StudentData
{
    /// One student in StudentData/roster.json (Agent/tutor_agent/core/models.py RosterEntry).
    [Serializable]
    public class RosterEntry
    {
        public string id = "";
        public string name = "";
        public int grade;
        public string condition = "";   // the student's study group; "" uses study.json's condition

        public string DisplayName => string.IsNullOrEmpty(name) ? id : name;
    }

    /// StudentData/study.json (optional): who runs the study and where, recorded with every session for research.
    [Serializable]
    public class StudyInfo
    {
        public string studyId = "";
        public string site = "";
        public string facilitator = "";
        public string condition = "";   // the group for students whose roster entry names none
        public bool askConfidence;      // after each final-check answer, ask how sure the student is (ConfidenceAsk)
    }

    /// StudentData/roster.json, shared by every module.
    [Serializable]
    public class Roster
    {
        public List<RosterEntry> students = new List<RosterEntry>();
    }

    /// A module-specific number recorded with a run (e.g. "targetSpeed" = 4), read by the module's agent plug-in.
    [Serializable]
    public class NamedValue
    {
        public string name = "";
        public float value;

        public NamedValue() { }
        public NamedValue(string name, float value) { this.name = name; this.value = value; }
    }

    /// One run of a level, in the format every module shares (models.py AttemptLog). level is 0-based;
    /// reason is the module's failure code, "" on success.
    [Serializable]
    public class ModuleAttempt
    {
        public int level;
        public string variantId = "";
        public bool success;
        public string reason = "";
        public string headline = "";
        public string detail = "";
        public float atSeconds;       // when the run was judged, from the session start
        public float editSeconds;     // time spent preparing the run (planning, aiming, editing)
        public int edits;             // changes made before the run
        public int replays;
        public int pauses;
        public bool hintShown;
        public float hintAtSeconds = -1;  // when the hint first appeared this level, from the session start; -1 none
        public bool hintRequested;        // the student asked for it (false: the game showed it)
        public List<NamedValue> values = new List<NamedValue>();
    }

    /// One submitted final check (models.py QuizLog). answers[i] is -1 when question i was not answered.
    /// itemSeconds[i], answerChanges[i] and confidence[i] are -1 when the module does not measure them.
    [Serializable]
    public class ModuleQuiz
    {
        public List<string> questionIds = new List<string>();
        public List<string> concepts = new List<string>();
        public List<string> prompts = new List<string>();
        public List<int> answers = new List<int>();
        public List<bool> correct = new List<bool>();
        public List<float> itemSeconds = new List<float>();   // time question i was on screen until its final answer
        public List<int> answerChanges = new List<int>();     // times the answer was changed before submitting
        public List<int> confidence = new List<int>();        // 1 guess .. 3 sure
        public int score;
        public string route = "";
        public float atSeconds;
    }

    /// The build, device and study a session was recorded with (models.py SessionContext).
    [Serializable]
    public class SessionContext
    {
        public string appVersion = "";
        public string unityVersion = "";
        public string platform = "";
        public string deviceModel = "";
        public string xrDevice = "";        // the loaded XR display ("" on desktop)
        public string headset = "";         // the head-tracking device's name, once the headset is tracked
        public float refreshRate;           // the headset's display rate (0 on desktop)
        public string studyId = "";
        public string site = "";
        public string facilitator = "";
        public string condition = "";
        public string planSource = "";      // the plan's provenance at session start (see PlanHeader)
        public string planAgentModel = "";
        public string planAgentVersion = "";
        public bool planTeacherEdited;
    }

    /// Something that interrupted or changed the session (models.py SessionEvent). type: focus_lost, app_paused,
    /// headset_off, recenter, hint. seconds is how long it lasted (0 for an instant).
    [Serializable]
    public class SessionEvent
    {
        public string type = "";
        public float atSeconds;
        public float seconds;
        public string detail = "";
    }

    /// Comfort and movement over the session (models.py SessionComfort). FPS counts only time the app had focus.
    [Serializable]
    public class SessionComfort
    {
        public float avgFps;
        public float minFps;              // the slowest whole second
        public float lowFpsSeconds;       // seconds below 80% of the display rate (30 FPS on desktop)
        public float focusLostSeconds;
        public float headsetOffSeconds;
        public float headMovedMeters;
        public float headTurnedDegrees;
    }

    /// StudentData/students/&lt;id&gt;/&lt;module&gt;/sessions/&lt;sessionId&gt;.json (models.py SessionLog).
    /// status: in_progress while playing, ended when the topic is complete, incomplete when the game closed first.
    [Serializable]
    public class ModuleSessionLog
    {
        public int schema = 2;
        public string module = "";
        public string sessionId = "";
        public string studentId = "";
        public string studentName = "";
        public string planId = "";
        public string startedUtc = "";
        public string endedUtc = "";
        public string status = SessionStatus.InProgress;
        public float seconds;
        public int startLevel;
        public SessionContext context = new SessionContext();
        public SessionComfort comfort = new SessionComfort();
        public List<SessionEvent> events = new List<SessionEvent>();
        public List<ModuleAttempt> attempts = new List<ModuleAttempt>();
        public List<ModuleQuiz> quizzes = new List<ModuleQuiz>();
    }

    public static class SessionStatus
    {
        public const string InProgress = "in_progress";
        public const string Ended = "ended";
        public const string Incomplete = "incomplete";
    }

    /// The fields every module's plan.json has (models.py PlanBase). A module's plan class derives from this and adds
    /// what it changes per student; JsonUtility reads the base fields too.
    [Serializable]
    public class PlanHeader
    {
        public int schema = 1;
        public string module = "";
        public string planId = "";
        public string studentId = "";
        public string createdUtc = "";
        public int startLevel;
        public List<string> questionIds = new List<string>();
        public string rationale = "";
        public string teacherNote = "";
        public string source = "";          // llm, heuristic or default
        public string agentModel = "";      // the LLM deployment that decided it ("" when no LLM was used)
        public string agentVersion = "";
        public bool teacherEdited;          // a teacher may set this by hand; a changed file is also caught by agentHash
        public string agentHash = "";       // the file's fingerprint as the agent wrote it (StudentDataStore.PlanEdited)
    }
}