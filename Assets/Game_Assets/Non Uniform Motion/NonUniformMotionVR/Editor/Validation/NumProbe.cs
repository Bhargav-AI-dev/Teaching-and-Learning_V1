using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Developer probe: renders the converted cart and course prefabs in an empty scene (no saving).</summary>
    public static class NumProbe
    {
        public static void BatchRenderModels()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cart = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.CartPrefab));
            var b = new Bounds(); bool f = true;
            foreach (var r in cart.GetComponentsInChildren<Renderer>()) { if (f) { b = r.bounds; f = false; } else b.Encapsulate(r.bounds); }
            Debug.Log($"[NUM probe] cart bounds center {b.center} size {b.size}");
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube); marker.transform.position = b.center + new Vector3(0, 0, b.extents.z + 0.3f); marker.transform.localScale = Vector3.one * 0.2f;
            var cam = Camera.main;
            cam.transform.position = b.center + new Vector3(4f, 2f, 0f); cam.transform.LookAt(b.center); cam.fieldOfView = 40f;
            NumPreviewRenderer.Render(cam, "probe_cart_side");
            cam.transform.position = b.center + new Vector3(0f, 1.2f, -5f); cam.transform.LookAt(b.center);
            NumPreviewRenderer.Render(cam, "probe_cart_back");
            cam.transform.position = b.center + new Vector3(0.0f, 1.45f - b.center.y + b.min.y + 0.0f, 0f); cam.transform.rotation = Quaternion.Euler(14f, 0f, 0f); cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f;
            NumPreviewRenderer.Render(cam, "probe_cart_seat");
            Object.DestroyImmediate(cart); Object.DestroyImmediate(marker);
            foreach (var p in new[] { NumEditorPaths.HillPrefab, NumEditorPaths.HelixPrefab })
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p));
                var bb = new Bounds(); bool ff = true;
                foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (ff) { bb = r.bounds; ff = false; } else bb.Encapsulate(r.bounds); }
                cam.fieldOfView = 50f; cam.farClipPlane = 500f;
                cam.transform.position = bb.center + new Vector3(-bb.size.x * 0.9f, bb.size.y * 1.2f, -bb.size.z * 1.1f); cam.transform.LookAt(bb.center);
                NumPreviewRenderer.Render(cam, "probe_" + System.IO.Path.GetFileNameWithoutExtension(p));
                Object.DestroyImmediate(g);
            }
            EditorApplication.Exit(0);
        }
    }
}