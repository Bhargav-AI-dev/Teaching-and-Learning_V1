using System;

namespace TeachingAndLearning.StudentData
{
    /// Who is playing, kept while the app runs so the student is picked once and every module scene records for
    /// them. null means a guest: modules play their built-in levels and record nothing.
    public static class CurrentStudent
    {
        public static RosterEntry Student { get; private set; }
        public static bool Chosen { get; private set; }   // false until someone (or a guest) was picked this run
        public static bool IsGuest => Student == null;

        public static event Action<RosterEntry> Changed;

        // Fresh for every Play session, also when domain reload is switched off.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlay() { Student = null; Chosen = false; Changed = null; }

        public static void Set(RosterEntry student)
        {
            Student = student != null && StudentDataStore.IsSafeId(student.id) ? student : null;
            Chosen = true;
            Changed?.Invoke(Student);
        }

        public static void Clear()
        {
            Student = null;
            Chosen = false;
            Changed?.Invoke(null);
        }
    }
}