using System;
using System.Collections.Generic;

namespace DistanceTimeGraph.Logic
{
    /// Extra restrictions on a level's runs. 0 switches a rule off. Written by the personalisation agent
    /// (Agent/tutor_agent/modules/distance_time_graph/models.py RunRules); field names must match it because JsonUtility reads them by name.
    [Serializable]
    public class RunRules
    {
        public float maxSpeed;   // m/s: no graph segment may be steeper than this (up or down). 0 = off, else 2-40.
        public float finishBy;   // s: the graph must end by this time. 0 = off, else 5-20 whole seconds.
        public int maxPoints;    // points including the fixed start point. 0 = off, else 2-10.

        public bool Any => maxSpeed > 0 || finishBy > 0 || maxPoints > 0;
        public RunRules Clone() => (RunRules)MemberwiseClone();

        /// The rules as one short line for the activity panel, or "" when there are none.
        public string Describe()
        {
            var parts = new List<string>();
            if (maxSpeed > 0) parts.Add($"speed limit {maxSpeed:0.#} m/s");
            if (finishBy > 0) parts.Add($"finish by {finishBy:0} s");
            if (maxPoints > 0) parts.Add($"at most {maxPoints} points");
            return string.Join("  ·  ", parts);
        }
    }

    /// Which helps the game shows on a level (true = shown).
    [Serializable]
    public class PlanHints
    {
        public bool previewCar = true;       // transparent car where the selected point puts the car
        public bool segmentColours = true;   // rising cyan / flat yellow / falling orange, and the legend
        public bool bridgeBand = true;       // Level 2: the bridge-open window on the graph
        public bool returnCallout = true;    // Level 3: "LOWER POINT = RETURN" while dragging down
        public bool prediction = true;       // predicted arrival and SAFE / NOT SAFE preview while editing
        public bool autoReplay = true;       // replay a failed run automatically with the cause highlighted
    }

    /// Limits for courses generated after the planned ones run out. minGoal/maxGoal are the level's main distance:
    /// the goal (Level 1), the bridge end (Level 2) or the turnaround (Level 3).
    [Serializable]
    public class GeneratorRanges
    {
        public bool enabled;
        public int minGoal = 20;
        public int maxGoal = 80;
        public int minWindow = 4;
        public int minWait = 2;
        public int maxWait = 3;
    }

    [Serializable]
    public class LevelPlan
    {
        public int level;
        public List<VariantSpec> courses = new List<VariantSpec>();
        public RunRules rules = new RunRules();
        public PlanHints hints = new PlanHints();
        public string hintText = "";
        public int hintAfterFailures = 1;
        public GeneratorRanges ranges = new GeneratorRanges();
    }

    /// StudentData/students/&lt;id&gt;/plan.json: the agent's plan for a student's next session.
    [Serializable]
    public class SessionPlan
    {
        public int schema = 1;
        public string planId = "";
        public string studentId = "";
        public string createdUtc = "";
        public List<LevelPlan> levels = new List<LevelPlan>();
        public int startLevel;
        public string afterFailure = "easier";   // easier | equal | harder
        public int minDifferences = 3;
        public List<string> questionIds = new List<string>();
        public string rationale = "";
        public string teacherNote = "";

        public LevelPlan Level(int level) => levels.Find(l => l.level == level);
    }
}
