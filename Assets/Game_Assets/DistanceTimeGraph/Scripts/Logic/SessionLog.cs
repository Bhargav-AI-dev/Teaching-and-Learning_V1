using System;
using System.Collections.Generic;
using TeachingAndLearning.StudentData;

namespace DistanceTimeGraph.Logic
{
    /// One run of a graph, as the personalisation agent reads it (Agent/tutor_agent/modules/distance_time_graph/models.py DtgAttempt).
    [Serializable]
    public class AttemptLog
    {
        public int level;
        public string variantId = "";
        public VariantSpec course;
        public RunRules rules;
        public List<GraphPoint> points = new List<GraphPoint>();
        public bool success;
        public string reason = "";    // RunProfile.reason: short, no_wait, too_fast, ...
        public string headline = "";
        public string detail = "";
        public float atSeconds;       // when the run was judged, from the session start
        public float editSeconds;     // time spent on the graph before this run
        public int edits;             // points added, moved or deleted before this run
        public int replays;           // replays watched on this course before this run
        public int pauses;            // pauses during this run
        public bool hintShown;        // the level's hint sentence was on screen
        public float hintAtSeconds = -1;  // when the hint first appeared on this course; -1 none
        public bool hintRequested;
    }

    /// One submitted final check.
    [Serializable]
    public class QuizLog
    {
        public List<string> questionIds = new List<string>();
        public List<string> concepts = new List<string>();
        public List<string> prompts = new List<string>();
        public List<int> answers = new List<int>();
        public List<bool> correct = new List<bool>();
        public List<float> itemSeconds = new List<float>();   // -1 when not measured (see ModuleQuiz)
        public List<int> answerChanges = new List<int>();
        public List<int> confidence = new List<int>();
        public int score;
        public string route = "";     // NextTopic, or Practise:2,3 (the levels sent back)
        public float atSeconds;
    }

    /// StudentData/students/&lt;id&gt;/sessions/&lt;sessionId&gt;.json, rewritten after every run and final check.
    /// status: in_progress while playing, ended after TOPIC COMPLETE, incomplete when the game closed before that.
    [Serializable]
    public class SessionLog
    {
        public int schema = 2;
        public string sessionId = "";
        public string studentId = "";
        public string studentName = "";
        public string planId = "";
        public string startedUtc = "";
        public string endedUtc = "";
        public string status = "in_progress";
        public float seconds;
        public int startLevel;
        public SessionContext context = new SessionContext();   // research data shared with every module
        public SessionComfort comfort = new SessionComfort();
        public List<SessionEvent> events = new List<SessionEvent>();
        public List<AttemptLog> attempts = new List<AttemptLog>();
        public List<QuizLog> quizzes = new List<QuizLog>();
    }
}
