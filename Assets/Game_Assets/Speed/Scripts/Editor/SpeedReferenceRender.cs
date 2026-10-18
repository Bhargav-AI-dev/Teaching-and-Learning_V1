// SpeedReferenceRender: Tools > Speed > Render Reference Comparison. Stages each level in edit mode (station, panels,
// pre-filled belts, gloves holding parcels as in the image), renders the ReferenceCamera (0, 1.58, -0.15), FOV 68, at the
// portrait crop 552x821 and the 16:9 desktop view, writes Work/Speed/renders/level{N}.png, desktop_level{N}.png and
// compare_level{N}.png (reference | render), and reports a palette distance per screen region. The scene is reloaded
// afterwards, so staging never gets saved.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpeedParcelSort.Editor
{
    public static class SpeedReferenceRender
    {
        static readonly string[] RefFiles = { "02_level1.png", "03_level2.png", "04_level3.png" };

        [MenuItem("Tools/Speed/Render Reference Comparison", priority = 3)]
        public static void RenderMenu()
        {
            string rep = RenderAll();
            EditorUtility.DisplayDialog("Parcel Sort VR", "Renders written to Work/Speed/renders\n\n" + rep, "OK");
        }

        public static void BatchRender()
        {
            try { RenderAll(); if (Application.isBatchMode) EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); if (Application.isBatchMode) EditorApplication.Exit(1); }
        }

        public static string RenderAll()
        {
            EditorSceneManager.OpenScene(SpeedSceneBuilder.ScenePath, OpenSceneMode.Single);
            string outDir = Path.Combine(SpeedSceneBuilder.WorkDir, "renders");
            Directory.CreateDirectory(outDir);
            var sb = new StringBuilder();
            for (int lv = 1; lv <= 3; lv++)
            {
                var temp = Stage(lv);
                var cam = FindCam("ReferenceCamera");
                Object.DestroyImmediate(Render(cam, 552, 821));   // warm-up: first batch frame has no lighting/shaders ready
                var portrait = Render(cam, 552, 821);
                var wide = Render(cam, 1280, 720);
                File.WriteAllBytes(Path.Combine(outDir, "level" + lv + ".png"), portrait.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(outDir, "desktop_level" + lv + ".png"), wide.EncodeToPNG());
                var reference = LoadRef(RefFiles[lv - 1], 552, 821);
                if (reference != null)
                {
                    var cmp = SideBySide(reference, portrait);
                    File.WriteAllBytes(Path.Combine(outDir, "compare_level" + lv + ".png"), cmp.EncodeToPNG());
                    sb.AppendLine("Level " + lv + ": " + PaletteReport(reference, portrait));
                    Object.DestroyImmediate(cmp);
                    Object.DestroyImmediate(reference);
                }
                Object.DestroyImmediate(portrait);
                Object.DestroyImmediate(wide);
                foreach (var g in temp) if (g) Object.DestroyImmediate(g);
            }
            File.WriteAllText(Path.Combine(outDir, "palette-report.txt"), sb.ToString());
            EditorSceneManager.OpenScene(SpeedSceneBuilder.ScenePath, OpenSceneMode.Single);
            return sb.ToString();
        }

        static Camera FindCam(string name)
        {
            foreach (var c in Resources.FindObjectsOfTypeAll<Camera>()) if (c.name == name && c.gameObject.scene.IsValid()) return c;
            return null;
        }

        static T Find<T>() where T : Object { return Object.FindAnyObjectByType<T>(FindObjectsInactive.Include); }

        /// <summary>Sets up the station and panels for a level exactly as the game does, with prefilled parcels.</summary>
        public static List<GameObject> Stage(int lv)
        {
            var temp = new List<GameObject>();
            var gm = Find<GameManager>();
            var dir = gm.director;
            var cfg = gm.levels[lv - 1];
            dir.Station(lv, false, cfg.level3TwoBinMode);
            dir.Panels(true, false, true, true, true, false, false, false);
            gm.speedPanel.Configure(LevelRules.SpeedLabels(lv), LevelRules.SpeedsMps(lv));
            gm.header.Show("LEVEL " + lv, cfg.themeColor, cfg.themeDark, cfg.title, cfg.body, lv == 1 ? HeaderIcon.Magnifier : lv == 2 ? HeaderIcon.BlueCube : HeaderIcon.FourCubes);
            float selected = cfg.defaultLeft;
            gm.speedPanel.Show(selected, false, false);
            gm.beltSelector.Refresh(0, cfg.defaultLeft, cfg.defaultRight, false);
            var led = new ScoreLedger();
            var spec = LevelRules.Spec(lv);
            gm.timer.Message("LIVES", spec.lives + " / " + spec.lives, "Collect " + spec.goal + " boxes");
            gm.score.ShowLives(led, spec.goal, spec.lives, spec.lives);
            gm.guide.Say("Collect " + spec.goal + " boxes. 5 lives.");
            foreach (var b in Object.FindObjectsByType<PressableButton>(FindObjectsInactive.Include)) b.RefreshVisual();

            var pool = gm.pool;
            System.Func<ParcelColor, Vector3, GameObject> put = (c, pos) =>
            {
                var go = (GameObject)Object.Instantiate(pool.prefab.gameObject);
                go.name = "PreviewParcel";
                var p = go.GetComponent<Parcel>();
                var set = pool.colorSets[(int)c];
                p.body.sharedMaterials = set.materials;
                go.transform.position = pos;
                temp.Add(go);
                return go;
            };
            var bag1 = new ColorBag(cfg.seed); var bag2 = new ColorBag(cfg.seed + 1);
            if (lv == 1)
            {
                foreach (var z in BeltKinematics.PrefillPositions(0.2)) put(ParcelColor.Blue, gm.beltCenter.WorldPoint(z));
            }
            else
            {
                foreach (var z in BeltKinematics.PrefillPositions(cfg.defaultLeft)) if (z > 1.2) put(lv == 2 ? ParcelColor.Blue : bag1.Next(), gm.beltLeft.WorldPoint(z));
                foreach (var z in BeltKinematics.PrefillPositions(cfg.defaultRight)) if (z > 1.2) put(lv == 2 ? ParcelColor.Red : bag2.Next(), gm.beltRight.WorldPoint(z));
            }

            // gloves as in the image: L1 right hand points, L2/L3 both hands grip a parcel
            var mh = gm.mouseHand;
            var cam = gm.desktopCamera;
            mh.leftGlove.SetPositionAndRotation(cam.transform.TransformPoint(mh.leftRestLocal), cam.transform.rotation * Quaternion.Euler(20f, 15f, 0f));
            if (lv == 1)
            {
                mh.rightGlove.SetPositionAndRotation(new Vector3(0.26f, 1.02f, 0.80f), Quaternion.LookRotation(new Vector3(-0.35f, -0.35f, 1f)));
                mh.rightPose.SetPose(GlovePose.Point); mh.rightPose.ApplyImmediate();
                mh.leftPose.SetPose(GlovePose.Open); mh.leftPose.ApplyImmediate();
            }
            else
            {
                Vector3 lp = new Vector3(-0.30f, 1.10f, 0.78f), rp = new Vector3(0.30f, 1.10f, 0.78f);
                put(lv == 2 ? ParcelColor.Blue : ParcelColor.Blue, lp + new Vector3(0f, -0.05f, 0.12f)).transform.rotation = Quaternion.Euler(0f, 12f, 0f);
                put(lv == 2 ? ParcelColor.Red : ParcelColor.Yellow, rp + new Vector3(0f, -0.05f, 0.12f)).transform.rotation = Quaternion.Euler(0f, -12f, 0f);
                mh.leftGlove.SetPositionAndRotation(lp + new Vector3(-0.12f, 0.02f, -0.05f), Quaternion.LookRotation(new Vector3(0.6f, -0.35f, 1f)));
                mh.rightGlove.SetPositionAndRotation(rp + new Vector3(0.12f, 0.02f, -0.05f), Quaternion.LookRotation(new Vector3(-0.6f, -0.35f, 1f)));
                mh.rightPose.SetPose(GlovePose.Grip); mh.rightPose.ApplyImmediate();
                mh.leftPose.SetPose(GlovePose.Grip); mh.leftPose.ApplyImmediate();
            }
            Canvas.ForceUpdateCanvases();
            foreach (var t in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Exclude)) t.ForceMeshUpdate();
            return temp;
        }

        public static Texture2D Render(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            bool was = cam.enabled;
            cam.enabled = true;
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();
            cam.targetTexture = null;
            cam.ResetAspect();
            cam.enabled = was;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            rt.Release();
            Object.DestroyImmediate(rt);
            return tex;
        }

        static Texture2D LoadRef(string file, int w, int h)
        {
            string p = Path.Combine(SpeedSceneBuilder.WorkDir, "reference", file);
            if (!File.Exists(p)) return null;
            var src = new Texture2D(2, 2);
            src.LoadImage(File.ReadAllBytes(p));
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(src);
            return t;
        }

        static Texture2D SideBySide(Texture2D a, Texture2D b)
        {
            int gap = 12;
            var t = new Texture2D(a.width + b.width + gap, Mathf.Max(a.height, b.height), TextureFormat.RGB24, false);
            var fill = new Color[t.width * t.height];
            for (int i = 0; i < fill.Length; i++) fill[i] = Color.white;
            t.SetPixels(fill);
            t.SetPixels(0, 0, a.width, a.height, a.GetPixels());
            t.SetPixels(a.width + gap, 0, b.width, b.height, b.GetPixels());
            t.Apply();
            return t;
        }

        /// <summary>Mean colour distance (0..441) between reference and render in 3x3 screen regions.</summary>
        public static string PaletteReport(Texture2D a, Texture2D b)
        {
            var sb = new StringBuilder();
            float total = 0f;
            string[] names = { "bottom-left", "bottom-mid", "bottom-right", "mid-left", "centre", "mid-right", "top-left", "top-mid", "top-right" };
            for (int ry = 0; ry < 3; ry++)
                for (int rx = 0; rx < 3; rx++)
                {
                    Color ca = Mean(a, rx, ry), cb = Mean(b, rx, ry);
                    float d = Mathf.Sqrt(Sq(ca.r - cb.r) + Sq(ca.g - cb.g) + Sq(ca.b - cb.b)) * 255f;
                    total += d;
                    sb.Append(names[ry * 3 + rx] + " " + d.ToString("0") + "  ");
                }
            return "mean RGB distance " + (total / 9f).ToString("0.0") + "  [" + sb.ToString().Trim() + "]";
        }

        static float Sq(float x) { return x * x; }

        static Color Mean(Texture2D t, int rx, int ry)
        {
            int x0 = t.width * rx / 3, x1 = t.width * (rx + 1) / 3, y0 = t.height * ry / 3, y1 = t.height * (ry + 1) / 3;
            Color s = Color.black; int n = 0;
            for (int y = y0; y < y1; y += 3) for (int x = x0; x < x1; x += 3) { s += t.GetPixel(x, y); n++; }
            return s / Mathf.Max(1, n);
        }
    }
}