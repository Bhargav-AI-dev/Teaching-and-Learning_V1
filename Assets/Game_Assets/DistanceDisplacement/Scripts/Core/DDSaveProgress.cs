using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Local progress in PlayerPrefs. Every key starts with "DD_" so no other game is touched.</summary>
    public static class DDSaveProgress
    {
        const string Prefix = "DD_";

        public static void SaveLevel(int level, int score, int stars)
        {
            string key = Prefix + "L" + (level + 1);
            if (score > PlayerPrefs.GetInt(key + "_Best", 0)) PlayerPrefs.SetInt(key + "_Best", score);
            if (stars > PlayerPrefs.GetInt(key + "_Stars", 0)) PlayerPrefs.SetInt(key + "_Stars", stars);
            PlayerPrefs.SetInt(Prefix + "LastLevel", Mathf.Max(level + 1, PlayerPrefs.GetInt(Prefix + "LastLevel", 0)));
            PlayerPrefs.Save();
        }

        public static int Best(int level) => PlayerPrefs.GetInt(Prefix + "L" + (level + 1) + "_Best", 0);
        public static int Stars(int level) => PlayerPrefs.GetInt(Prefix + "L" + (level + 1) + "_Stars", 0);
        public static int LastLevel => PlayerPrefs.GetInt(Prefix + "LastLevel", 0);

        public static void SaveComplete(int total)
        {
            PlayerPrefs.SetInt(Prefix + "Completed", 1);
            if (total > PlayerPrefs.GetInt(Prefix + "BestTotal", 0)) PlayerPrefs.SetInt(Prefix + "BestTotal", total);
            PlayerPrefs.Save();
        }
    }
}
