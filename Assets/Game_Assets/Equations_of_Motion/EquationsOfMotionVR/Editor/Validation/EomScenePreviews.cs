using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Renders the built scene from each station's eye point plus an overview (composition check against the references).</summary>
    public static class EomScenePreviews
    {
        public static void Render()
        {
            EditorSceneManager.OpenScene(EomEditorPaths.ScenePath, OpenSceneMode.Single);
            var cam = EomPreviewRenderer.MakeCamera(Vector3.zero, Vector3.forward, 70f);
            System.Action<string, Vector3, Vector3, float> shot = (file, pos, look, fov) =>
            {
                cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                Debug.Log("[Eom] preview " + EomPreviewRenderer.Capture(cam, 1536, 1024, file));
            };
            shot("view_L1.png", new Vector3(0f, 1.62f, -0.6f), new Vector3(0f, 1.45f, 1.2f), 75f);
            var intro = Object.FindAnyObjectByType<EomInstructionPresenter>(FindObjectsInactive.Include);
            if (intro != null) intro.Hide();
            shot("view_L1_board.png", new Vector3(0f, 1.6f, -0.05f), new Vector3(0f, 1.42f, 0.95f), 80f);
            shot("view_L2.png", new Vector3(0f, 1.62f, 11.3f), new Vector3(0f, 2.15f, 14.2f), 78f);
            shot("view_L3.png", new Vector3(0f, 1.62f, 18.6f), new Vector3(0f, 2.3f, 27f), 72f);
            shot("overview.png", new Vector3(9f, 7f, -7f), new Vector3(0f, 0.5f, 16f), 60f);
            shot("overview_canyon.png", new Vector3(-6f, 4f, -12f), new Vector3(0f, 2f, 20f), 80f);
            shot("close_target.png", new Vector3(0.3f, 1.4f, 24.8f), new Vector3(0f, 1.5f, 26.6f), 50f);
            shot("close_blocks.png", new Vector3(0f, 1.25f, -0.1f), new Vector3(0f, 0.85f, 0.45f), 55f);
            shot("close_hatch.png", new Vector3(0f, 1.5f, 12.6f), new Vector3(0f, 1.3f, 14.4f), 55f);
            Object.DestroyImmediate(cam.gameObject);
        }
    }
}