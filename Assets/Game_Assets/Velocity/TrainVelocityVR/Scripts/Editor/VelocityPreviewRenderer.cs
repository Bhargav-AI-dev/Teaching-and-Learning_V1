using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Editor-only: renders candidate viewpoints of the assembled scene to Logs/VelocityVR/viewpoints for review.</summary>
    public static class VelocityPreviewRenderer
    {
        public static void BatchRenderViewpoints()
        {
            var scene = EditorSceneManager.OpenScene(VelocityLayout.ScenePath, OpenSceneMode.Single);
            var bindings = Object.FindAnyObjectByType<VelocitySceneBindings>(FindObjectsInactive.Include);
            bindings.transform.root.Find("UI").gameObject.SetActive(false);
            Directory.CreateDirectory("Logs/VelocityVR/viewpoints");
            var poses = new (string name, Vector3 pos, Vector3 look)[]
            {
                ("A_west_tower", new Vector3(-130f, 22f, -18f), new Vector3(20f, 0f, 20f)),
                ("B_southwest_corner", new Vector3(-115f, 30f, -80f), new Vector3(10f, 0f, 25f)),
                ("C_south_side_centre", new Vector3(-10f, 24f, -75f), new Vector3(-10f, 0f, 25f)),
            };
            for (int level = 0; level < 3; level++)
            {
                bindings.levelManager.ActivateLevel(level, 0);
                foreach (var p in poses)
                {
                    var go = new GameObject("PreviewCam");
                    var cam = go.AddComponent<Camera>();
                    cam.fieldOfView = 60f; cam.farClipPlane = 2500f; cam.nearClipPlane = 0.1f;
                    go.transform.SetPositionAndRotation(p.pos, Quaternion.LookRotation(p.look - p.pos));
                    var rt = new RenderTexture(1600, 900, 24);
                    cam.targetTexture = rt;
                    cam.Render(); cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
                    File.WriteAllBytes("Logs/VelocityVR/viewpoints/" + p.name + "_L" + (level + 1) + ".png", tex.EncodeToPNG());
                    RenderTexture.active = null;
                    Object.DestroyImmediate(tex); Object.DestroyImmediate(go); rt.Release();
                }
            }
            EditorApplication.Exit(0);
        }
    }
}