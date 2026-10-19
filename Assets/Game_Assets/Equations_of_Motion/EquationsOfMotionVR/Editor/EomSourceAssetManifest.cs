using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>The permitted source inventory, its audited hashes and the attribution text derived from verified GLB metadata.</summary>
    public static class EomSourceAssetManifest
    {
        public sealed class Entry
        {
            public string Path; public string ExpectedSha256; public long ExpectedBytes; public string Use;
            public string Title = string.Empty, Author = string.Empty, License = string.Empty, Source = string.Empty;
        }

        public static readonly Entry[] Glbs =
        {
            new Entry { Path = EomEditorPaths.BlasterGlb, ExpectedSha256 = "defcea76fcee9dc2f617cd005be2d9a34cd01a1ae9585d44d8d60ee2ae640cc8", ExpectedBytes = 30635860, Use = "Level 3 pointer blaster (red/white derived material)" },
            new Entry { Path = EomEditorPaths.CubesGlb, ExpectedSha256 = "a57df843f9a72f023b5b7b0840332ff327a2dd0197767949a36a1f7e38cb7eab", ExpectedBytes = 18508924, Use = "Symbol block visuals (one normalised cube per colour) and decorative stacks" },
            new Entry { Path = EomEditorPaths.RoomGlb, ExpectedSha256 = "43708ddaecc4fa7e915f1c1117d5b33005d1050442cd86237b81fcb13cdfee4a", ExpectedBytes = 600112, Use = "Laboratory pod beside the escape bay" },
        };

        public static readonly string[] Fbxs = { EomEditorPaths.LabFbx, EomEditorPaths.InteriorFbx };

        public static string Sha256(string path)
        {
            using (var s = SHA256.Create())
            using (var f = File.OpenRead(path))
            {
                var sb = new StringBuilder();
                foreach (var b in s.ComputeHash(f)) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static List<string> VerifyHashes()
        {
            var problems = new List<string>();
            foreach (var e in Glbs)
            {
                if (!File.Exists(e.Path)) { problems.Add("missing " + e.Path); continue; }
                if (new FileInfo(e.Path).Length != e.ExpectedBytes) problems.Add("size differs " + e.Path);
                if (Sha256(e.Path) != e.ExpectedSha256) problems.Add("hash differs " + e.Path);
            }
            return problems;
        }

        public static void FillCredits(string path, EomGlbDocument doc)
        {
            foreach (var e in Glbs) if (e.Path == path) { e.Title = doc.Title; e.Author = doc.Author; e.License = doc.License; e.Source = doc.Source; }
        }

        /// <summary>Reads asset.extras from each GLB when credits were not filled during this session's import.</summary>
        public static void EnsureCredits()
        {
            foreach (var e in Glbs)
            {
                if (!string.IsNullOrEmpty(e.Title) || !File.Exists(e.Path)) continue;
                var doc = EomGlbJsonParser.Parse(EomGlbReader.Read(File.ReadAllBytes(e.Path)).Json);
                e.Title = doc.Title; e.Author = doc.Author; e.License = doc.License; e.Source = doc.Source;
            }
        }

        public static string AttributionMarkdown()
        {
            EnsureCredits();
            var sb = new StringBuilder();
            sb.AppendLine("# Third-party attribution");
            sb.AppendLine();
            sb.AppendLine("Credits are read from the metadata embedded in each GLB (asset.extras). Licence: https://creativecommons.org/licenses/by/4.0/");
            sb.AppendLine();
            foreach (var e in Glbs)
            {
                sb.AppendLine("## " + (string.IsNullOrEmpty(e.Title) ? Path.GetFileName(e.Path) : e.Title));
                sb.AppendLine("- File: `" + e.Path + "` (SHA-256 " + e.ExpectedSha256 + ")");
                sb.AppendLine("- Author: " + e.Author);
                sb.AppendLine("- Licence: " + e.License);
                sb.AppendLine("- Source: " + e.Source);
                sb.AppendLine("- Use: " + e.Use);
                sb.AppendLine("- Modifications: converted to Unity meshes and URP materials by the Equations of Motion editor tools; the source file is unchanged." +
                    (e.Path == EomEditorPaths.BlasterGlb ? " Base colour recoloured red/white in a derived texture." : string.Empty) +
                    (e.Path == EomEditorPaths.CubesGlb ? " Individual cubes separated, un-rotated and normalised to unit size." : string.Empty));
                sb.AppendLine();
            }
            sb.AppendLine("## FBX sources (attribution not established)");
            foreach (var f in Fbxs) sb.AppendLine("- `" + f + "`: author and licence are not recorded in the supplied files and are not invented here.");
            sb.AppendLine("- Textures under `sci-fi-interior-pack-lowpoly/textures` are used through derived materials; source import settings are unchanged.");
            return sb.ToString();
        }

        public static string CreditsText()
        {
            EnsureCredits();
            var sb = new StringBuilder("CREDITS (CC BY 4.0)\n");
            foreach (var e in Glbs) sb.Append("\u2022 ").Append(e.Title).Append(" \u2014 ").Append(e.Author).Append('\n');
            sb.Append("Lab and sci-fi interior FBX packs: supplied with the project (attribution not recorded).");
            return sb.ToString();
        }
    }
}