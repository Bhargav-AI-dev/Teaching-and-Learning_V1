using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Offline PNG renders for composition checks (written under Logs/Eom/previews, outside Assets).</summary>
    public static class EomPreviewRenderer
    {
        public const string Folder = "Logs/Eom/previews";

        public static string Capture(Camera cam, int w, int h, string file)
        {
            Directory.CreateDirectory(Folder);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prev = cam.targetTexture; var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            cam.targetTexture = prev; RenderTexture.active = prevActive;
            string path = Folder + "/" + file;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            return path;
        }

        public static Camera MakeCamera(Vector3 pos, Vector3 look, float fov)
        {
            var go = new GameObject("PreviewCamera");
            var cam = go.AddComponent<Camera>();
            cam.transform.position = pos; cam.transform.LookAt(look);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 3000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            return cam;
        }

        static void Studio()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = EomEditorKit.Skybox();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.65f, 0.72f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.52f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.32f, 0.3f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.3f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        }

        public static void Prefabs(params string[] paths)
        {
            Studio();
            foreach (var p in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (prefab == null) { Debug.LogWarning("[Eom] preview: missing " + p); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var b = EomPrefabBuilder.Bounds(go);
                float r = Mathf.Max(b.extents.magnitude, 0.05f);
                var cam = MakeCamera(b.center + new Vector3(-0.9f, 0.6f, -1.3f).normalized * r * 2.6f, b.center, 40f);
                Debug.Log("[Eom] preview " + Capture(cam, 640, 480, Path.GetFileNameWithoutExtension(p) + ".png") + " bounds " + b.size.ToString("F2"));
                cam.transform.position = b.center + new Vector3(0f, 0.15f, -1f).normalized * r * 2.6f;
                cam.transform.LookAt(b.center);
                Capture(cam, 640, 480, Path.GetFileNameWithoutExtension(p) + "_front.png");
                Object.DestroyImmediate(cam.gameObject);
                Object.DestroyImmediate(go);
            }
        }

        public static void CubeMeshes()
        {
            Studio();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(EomPrefabBuilder.CubeMaterial);
            int i = 0;
            foreach (EomCubeVisualExtractor.CubeColor c in System.Enum.GetValues(typeof(EomCubeVisualExtractor.CubeColor)))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(EomEditorPaths.Meshes + "/Eom_Cube_" + c + ".asset");
                if (mesh == null) continue;
                EomEditorKit.Place("Cube" + c, null, mesh, mat, new Vector3(i * 1.4f, 0, 0), Quaternion.Euler(0, 0, 0));
                i++;
            }
            var cam = MakeCamera(new Vector3(2.8f, 2.2f, -5f), new Vector3(2.8f, 0, 0), 45f);
            Debug.Log("[Eom] preview " + Capture(cam, 900, 400, "cubes.png"));
        }
    }
}