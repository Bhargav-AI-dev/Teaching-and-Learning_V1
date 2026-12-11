using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Stores <see cref="EomSessionProgress"/> as JSON in PlayerPrefs. Can run in memory only (tests).</summary>
    public sealed class EomProgressRepository : MonoBehaviour
    {
        public const string Key = "TeachingAndLearning.EquationsOfMotion.Progress.v1";
        public bool persist = true;
        /// <summary>The student whose progress this is ("" = a guest or no student data): each student resumes their own.</summary>
        public string profile = string.Empty;
        string StorageKey { get { return string.IsNullOrEmpty(profile) ? Key : Key + "." + profile; } }
        public EomSessionProgress Current = new EomSessionProgress();

        public EomSessionProgress Load()
        {
            Current = new EomSessionProgress();
            if (!persist) return Current;
            try
            {
                string json = PlayerPrefs.GetString(StorageKey, string.Empty);
                if (!string.IsNullOrEmpty(json))
                {
                    var p = JsonUtility.FromJson<EomSessionProgress>(json);
                    if (p != null && p.version == 1) Current = p;
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Eom] progress could not be read, starting fresh: " + e.Message); }
            if (Current.history == null) Current.history = new EomVariantHistory();
            return Current;
        }

        public void Save()
        {
            if (!persist) return;
            PlayerPrefs.SetString(StorageKey, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            Current = new EomSessionProgress();
            if (persist) { PlayerPrefs.DeleteKey(StorageKey); PlayerPrefs.Save(); }
        }
    }
}