using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Stores only this lesson's progress (JSON in PlayerPrefs under a unique key). Supports explicit reset.</summary>
    public sealed class NumProgressRepository
    {
        readonly string key;

        public NumProgressRepository(string key) { this.key = string.IsNullOrEmpty(key) ? "TeachingAndLearning.NonUniformMotionVR.Progress.v1" : key; }

        public string Key => key;

        public NumSessionProgress Load()
        {
            string json = PlayerPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(json)) return new NumSessionProgress();
            try { return JsonUtility.FromJson<NumSessionProgress>(json) ?? new NumSessionProgress(); }
            catch { return new NumSessionProgress(); }
        }

        public void Save(NumSessionProgress progress)
        {
            if (progress == null) return;
            PlayerPrefs.SetString(key, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        public void Reset()
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}