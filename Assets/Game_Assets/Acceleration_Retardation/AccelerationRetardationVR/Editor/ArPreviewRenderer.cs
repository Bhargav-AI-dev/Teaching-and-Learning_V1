using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Offline preview renders (PNG) of generated assets, used for composition checks. Writes under Logs/ArPreviews.</summary>
    public static class ArPreviewRenderer
    {
        public const string OutputFolder = "Logs/ArPreviews";

        public static string Capture(Camera cam, int width, int height, string fileName)
        {
            Directory.CreateDirectory(OutputFolder);
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var prev = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = prevActive;
            string path = OutputFolder + "/" + fileName;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            return path;
        }

        public static Camera MakeCamera(Vector3 position, Vector3 lookAt, float fov, float far = 2000f)
        {
            var go = new GameObject("PreviewCamera");
            var cam = go.AddComponent<Camera>();
            cam.transform.position = position;
            cam.transform.LookAt(lookAt);
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = far;
            cam.clearFlags = CameraClearFlags.Skybox;
            return cam;
        }

        public static Light MakeSun(Vector3 euler, Color color, float intensity)
        {
            var go = new GameObject("PreviewSun");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = color;
            l.intensity = intensity;
            l.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(euler);
            return l;
        }

        /// <summary>Renders the converted yard, the derived rockets and the mount in a throw-away scene.</summary>
        public static void BatchPrefabPreviews()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = ArMaterialLibraryBuilder.Skybox(true);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.55f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.33f, 0.3f);
            MakeSun(new Vector3(48f, -35f, 0f), new Color(1f, 0.96f, 0.88f), 1.25f);

            var env = AssetDatabase.LoadAssetAtPath<GameObject>(ArEditorPaths.PrefabsEnvironment + "/" + ArLaunchSiteOptimizer.EnvironmentPrefabName);
            var mount = AssetDatabase.LoadAssetAtPath<GameObject>(ArEditorPaths.PrefabsEnvironment + "/" + ArLaunchSiteOptimizer.MountPrefabName);
            var launch = AssetDatabase.LoadAssetAtPath<GameObject>(ArEditorPaths.PrefabsRocket + "/" + ArRocketPrefabAssembler.LaunchPrefabName);
            var landing = AssetDatabase.LoadAssetAtPath<GameObject>(ArEditorPaths.PrefabsRocket + "/" + ArRocketPrefabAssembler.LandingPrefabName);
            PrefabUtility.InstantiatePrefab(env);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(mount);
            m.transform.position = new Vector3(0f, 0.18f, 8f);
            var l = (GameObject)PrefabUtility.InstantiatePrefab(launch);
            l.transform.position = new Vector3(0f, 4f, 8f);
            var d = (GameObject)PrefabUtility.InstantiatePrefab(landing);
            d.transform.position = new Vector3(300f, 0f, 0f);

            var cam = MakeCamera(new Vector3(0f, 14f, -64f), new Vector3(0f, 22f, 8f), 55f);
            Debug.Log("[Acceleration] preview " + Capture(cam, 1280, 720, "01_launch_seat.png"));
            cam.transform.position = new Vector3(300f, 14f, -50f);
            cam.transform.LookAt(new Vector3(300f, 15f, 0f));
            cam.fieldOfView = 50f;
            Debug.Log("[Acceleration] preview " + Capture(cam, 1280, 720, "02_landing_stage.png"));
            cam.transform.position = new Vector3(300f, 4f, -16f);
            cam.transform.LookAt(new Vector3(300f, 4f, 0f));
            cam.fieldOfView = 60f;
            Debug.Log("[Acceleration] preview " + Capture(cam, 1280, 720, "03_landing_legs.png"));
            cam.transform.position = new Vector3(0f, 22f, -14f);
            cam.transform.LookAt(new Vector3(0f, 20f, 8f));
            cam.fieldOfView = 50f;
            Debug.Log("[Acceleration] preview " + Capture(cam, 1280, 720, "04_launch_rocket_close.png"));
            Object.DestroyImmediate(cam.gameObject);
        }
    }
}
