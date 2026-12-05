using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// The OpenXR session only becomes active a few seconds after Play, so the first scene's Awake/Start see "no headset"
    /// and pick their desktop rigs. This waits for the session and reloads the scene once, so every scene script starts
    /// in VR mode. It also keeps simulators off in scenes loaded later.
    /// </summary>
    public sealed class VrSessionWatcher : MonoBehaviour
    {
        const float Timeout = 20f;

        float started;
        bool reloaded;

        public static void Begin()
        {
            var go = new GameObject("[VR Session Watcher]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<VrSessionWatcher>();
            go.AddComponent<QuestControllerPrompt>();
        }

        void OnEnable() { started = Time.realtimeSinceStartup; SceneManager.sceneLoaded += OnSceneLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { VrSession.DisableSimulators(); }

        void Update()
        {
            if (reloaded) return;
            if (XRSettings.isDeviceActive)
            {
                reloaded = true;
                // Only needed when the scene started before the session did.
                if (Time.timeSinceLevelLoad > 0.05f) Reload();
                return;
            }
            if (Time.realtimeSinceStartup - started > Timeout)
            {
                reloaded = true;
                Debug.LogWarning("[VR Launch] The headset session did not become active (put the headset on, check Quest Link). Scene left as it is.");
            }
        }

        static void Reload()
        {
            var scene = SceneManager.GetActiveScene();
            Debug.Log("[VR Launch] Headset session active: reloading '" + scene.name + "' so it starts in VR mode.");
#if UNITY_EDITOR
            // Scenes opened in the Editor need not be in Build Settings.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}
