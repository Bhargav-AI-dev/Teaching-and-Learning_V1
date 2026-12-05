using UnityEngine;

namespace TeachingAndLearning.StudentData
{
    /// When Motion Lab (MotionLab/ next to Assets/) launches a lesson, it names the student who checked in. This picks
    /// that student before the first scene loads, so the scene skips "WHO IS PLAYING?" and records under
    /// StudentData/students/&lt;id&gt;/. Editor only: Assets/Editor/MotionLab/MotionLabGateway.cs leaves the id in
    /// SessionState just before it enters Play mode, and it is used for that one Play session.
    public static class MotionLabStudent
    {
        public const string SessionKey = "MotionLab.PlayStudentId";

        // After CurrentStudent's own reset (SubsystemRegistration), before any scene object starts.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PickBeforeFirstScene()
        {
#if UNITY_EDITOR
            string id = UnityEditor.SessionState.GetString(SessionKey, "");
            UnityEditor.SessionState.EraseString(SessionKey);
            if (id.Length == 0) return;
            if (!StudentDataStore.IsSafeId(id))
            {
                Debug.LogWarning($"[StudentData] Motion Lab sent an invalid student id '{id}'; the scene will ask who is playing.");
                return;
            }
            RosterEntry entry = null;
            try { entry = StudentDataStore.Roster().Find(s => s.id == id); }
            catch (System.Exception e) { Debug.LogWarning("[StudentData] roster not read: " + e.Message); }
            CurrentStudent.Set(entry ?? new RosterEntry { id = id, name = id });
            Debug.Log($"[StudentData] Motion Lab student: {id}. Data goes to {StudentDataStore.Root}/students/{id}/");
#endif
        }
    }
}
