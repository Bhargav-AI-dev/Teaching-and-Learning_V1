using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Wraps imported train/track/station content and normalises renderer bounds without editing sources.</summary>
    public static class VelocityModelNormalizer
    {
        public static Bounds RendererBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            bool any = false;
            var b = new Bounds(root.transform.position, Vector3.zero);
            foreach (var r in renderers)
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>Scales <paramref name="content"/> uniformly so its largest horizontal extent equals
        /// <paramref name="targetSize"/>, then moves it so its footprint is centred on the wrapper and rests on y = 0.</summary>
        public static void FitHorizontal(Transform wrapper, GameObject content, float targetSize)
        {
            content.transform.SetParent(wrapper, false);
            content.transform.localPosition = Vector3.zero;
            var b = RendererBounds(content);
            float largest = Mathf.Max(b.size.x, b.size.z);
            if (largest > 1e-4f) content.transform.localScale *= targetSize / largest;
            b = RendererBounds(content);
            Vector3 shift = wrapper.position - new Vector3(b.center.x, b.min.y, b.center.z);
            content.transform.position += shift;
        }

        /// <summary>Builds the station wrapper prefab from the supplied FBX (nested instance, atlas material overrides only).</summary>
        public static GameObject BuildStationWrapper(string fbxPath, Material atlasMaterial, float targetWidth, float yaw)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null) { Debug.LogError("[Velocity] Station FBX not found: " + fbxPath); return null; }
            var wrapper = new GameObject("Velocity_StationWrapper");
            var turn = new GameObject("Orientation");
            turn.transform.SetParent(wrapper.transform, false);
            turn.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = "Station_FBX";
            if (atlasMaterial != null)
                foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = atlasMaterial;
                    r.sharedMaterials = mats;
                }
            FitHorizontal(turn.transform, instance, targetWidth);
            string path = VelocityAssetFactory.Generated + "/Prefabs/Velocity_StationWrapper.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, path);
            Object.DestroyImmediate(wrapper);
            return prefab;
        }
    }
}