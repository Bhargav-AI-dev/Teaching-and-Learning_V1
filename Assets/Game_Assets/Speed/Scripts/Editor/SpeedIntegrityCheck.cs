// SpeedIntegrityCheck: Tools > Speed > Integrity Check (V-13). Compares every *.cs/.unity/.asset/.prefab/.mat/.meta under
// Assets, Packages and ProjectSettings with the SHA-256 baseline in Work/Speed/integrity-before.json. Only new paths may
// appear, apart from Assets/Scenes/Speed.unity (and its .meta if Unity rewrote it). Writes Work/Speed/integrity-report.txt.
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace SpeedParcelSort.Editor
{
    public static class SpeedIntegrityCheck
    {
        static readonly string[] Exts = { ".cs", ".unity", ".asset", ".prefab", ".mat", ".meta" };
        static readonly HashSet<string> Allowed = new HashSet<string> { "Assets/Scenes/Speed.unity", "Assets/Scenes/Speed.unity.meta" };

        [MenuItem("Tools/Speed/Integrity Check", priority = 4)]
        public static void Menu()
        {
            bool ok;
            string r = Run(MainRoot(), out ok);
            EditorUtility.DisplayDialog("Integrity", (ok ? "PASS\n" : "FAIL\n") + r.Substring(0, Mathf.Min(600, r.Length)), "OK");
        }

        public static string MainRoot()
        {
            return Path.GetFullPath(Path.Combine(SpeedSceneBuilder.WorkDir, "..", ".."));
        }

        public static string Run(string root, out bool ok)
        {
            // The project was reorganised (games moved into Assets/Game_Assets) after the Phase 0 baseline, so the
            // baseline taken just before installing is preferred when it exists.
            string basePath = Path.Combine(root, "Work/Speed/integrity-before-install.json");
            if (!File.Exists(basePath)) basePath = Path.Combine(root, "Work/Speed/integrity-before.json");
            var sb = new StringBuilder();
            ok = true;
            if (!File.Exists(basePath)) { ok = false; return "baseline missing: " + basePath + "\n\n\n"; }
            var before = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(File.ReadAllText(basePath), "\"([^\"]+)\":\\s*\"([0-9a-f]{64})\"")) before[m.Groups[1].Value] = m.Groups[2].Value;
            var now = new Dictionary<string, string>();
            using (var sha = SHA256.Create())
                foreach (var top in new[] { "Assets", "Packages", "ProjectSettings" })
                {
                    string dir = Path.Combine(root, top);
                    if (!Directory.Exists(dir)) continue;
                    foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                    {
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        if (System.Array.IndexOf(Exts, ext) < 0) continue;
                        string rel = f.Substring(root.Length).TrimStart('\\', '/').Replace('\\', '/');
                        byte[] h = sha.ComputeHash(File.ReadAllBytes(f));
                        var hs = new StringBuilder(64);
                        foreach (var b in h) hs.Append(b.ToString("x2"));
                        now[rel] = hs.ToString();
                    }
                }
            int changed = 0, gone = 0, added = 0, allowed = 0, outside = 0;
            foreach (var kv in before)
            {
                string cur;
                if (!now.TryGetValue(kv.Key, out cur)) { gone++; ok = false; sb.AppendLine("MISSING  " + kv.Key); continue; }
                if (cur == kv.Value) continue;
                if (Allowed.Contains(kv.Key)) { allowed++; sb.AppendLine("CHANGED (allowed target)  " + kv.Key); }
                else { changed++; ok = false; sb.AppendLine("CHANGED  " + kv.Key); }
            }
            var newPaths = new List<string>();
            foreach (var k in now.Keys)
            {
                if (before.ContainsKey(k)) continue;
                added++;
                newPaths.Add(k);
                if (!k.StartsWith("Assets/Game_Assets/Speed/") && !Allowed.Contains(k)) { outside++; ok = false; sb.AppendLine("NEW OUTSIDE Assets/Game_Assets/Speed  " + k); }
            }
            string head = "Integrity check " + System.DateTime.Now + " (baseline " + Path.GetFileName(basePath) + ")\n" +
                          "baseline files " + before.Count + ", now " + now.Count + "\n" +
                          "changed (not allowed) " + changed + ", missing " + gone + ", allowed target changes " + allowed + ", new files " + added + " (outside Assets/Game_Assets/Speed: " + outside + ")\n" +
                          "RESULT: " + (ok ? "PASS" : "FAIL") + "\n\n";
            string rep = head + sb + "\nNew paths:\n" + string.Join("\n", newPaths) + "\n";
            File.WriteAllText(Path.Combine(root, "Work/Speed/integrity-report.txt"), rep);
            return rep;
        }
    }
}