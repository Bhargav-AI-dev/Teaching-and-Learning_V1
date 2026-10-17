using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Editor renders of the built scene: the seat design view (compare with the reference) and overviews.</summary>
    public static class NumRenders
    {
        public static void RenderAll()
        {
            Camera main = null;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c.CompareTag("MainCamera")) main = c;
            if (main == null) return;
            NumPreviewRenderer.Render(main, "design_view_seat");
            var go = new GameObject("NUM_TempRenderCam");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.fieldOfView = 55f;
            cam.transform.SetPositionAndRotation(new Vector3(-55f, 48f, -40f), Quaternion.LookRotation(new Vector3(10f, 4f, 35f) - new Vector3(-55f, 48f, -40f)));
            NumPreviewRenderer.Render(cam, "overview_southwest");
            cam.transform.SetPositionAndRotation(new Vector3(5f, 140f, 30f), Quaternion.Euler(90f, 0f, 0f));
            cam.fieldOfView = 60f;
            NumPreviewRenderer.Render(cam, "overview_top");
            cam.transform.SetPositionAndRotation(new Vector3(0f, 22f, 0f), Quaternion.Euler(14f, 0f, 0f));
            cam.fieldOfView = 60f; cam.nearClipPlane = 0.03f;
            NumPreviewRenderer.Render(cam, "design_view_exact");
            Object.DestroyImmediate(go);
        }
    }
}