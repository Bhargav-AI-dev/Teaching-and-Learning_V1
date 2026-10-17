using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    public enum UniformTargetVisualState { Hidden, Solid, Active, Prediction, Reveal, Ghost, Hit }

    /// <summary>Visual states only: solid = actual target, translucent yellow = learner prediction, green = correct
    /// position (after commitment), cyan = replay ghost. Colliders are enabled only for the physical target.</summary>
    public sealed class UniformTargetView : MonoBehaviour
    {
        [SerializeField] internal GameObject visualRoot;
        [SerializeField] internal Renderer[] faceRenderers = new Renderer[0];
        [SerializeField] internal GameObject[] solidOnly = new GameObject[0];
        [SerializeField] internal Collider[] physicalColliders = new Collider[0];
        [SerializeField] internal Material predictionMaterial;
        [SerializeField] internal Material revealMaterial;
        [SerializeField] internal Material ghostMaterial;
        [SerializeField] internal GameObject activeIndicator;
        [SerializeField] internal GameObject hitGlow;

        UniformTargetVisualState state = UniformTargetVisualState.Solid;
        Material[][] originals;
        Material[][] prediction, reveal, ghost;
        bool cached;

        public UniformTargetVisualState State => state;
        public bool IsVisible => state != UniformTargetVisualState.Hidden;

        void Cache()
        {
            if (cached) return;
            cached = true;
            int n = faceRenderers.Length;
            originals = new Material[n][];
            prediction = new Material[n][];
            reveal = new Material[n][];
            ghost = new Material[n][];
            for (int i = 0; i < n; i++)
            {
                if (faceRenderers[i] == null) continue;
                originals[i] = faceRenderers[i].sharedMaterials;
                prediction[i] = Fill(originals[i].Length, predictionMaterial);
                reveal[i] = Fill(originals[i].Length, revealMaterial);
                ghost[i] = Fill(originals[i].Length, ghostMaterial);
            }
        }

        static Material[] Fill(int count, Material m)
        {
            var a = new Material[count];
            for (int i = 0; i < count; i++) a[i] = m;
            return a;
        }

        public void SetState(UniformTargetVisualState newState)
        {
            Cache();
            state = newState;
            bool visible = newState != UniformTargetVisualState.Hidden;
            if (visualRoot != null && visualRoot.activeSelf != visible) visualRoot.SetActive(visible);
            bool solid = newState == UniformTargetVisualState.Solid || newState == UniformTargetVisualState.Active || newState == UniformTargetVisualState.Hit;
            for (int i = 0; visible && i < faceRenderers.Length; i++)
            {
                if (faceRenderers[i] == null || originals[i] == null) continue;
                Material[] set = solid ? originals[i] : newState == UniformTargetVisualState.Prediction ? prediction[i] : newState == UniformTargetVisualState.Reveal ? reveal[i] : ghost[i];
                if (set[0] != null) faceRenderers[i].sharedMaterials = set;
            }
            for (int i = 0; i < solidOnly.Length; i++) if (solidOnly[i] != null) solidOnly[i].SetActive(solid);
            for (int i = 0; i < physicalColliders.Length; i++) if (physicalColliders[i] != null) physicalColliders[i].enabled = solid;
            if (activeIndicator != null) activeIndicator.SetActive(newState == UniformTargetVisualState.Active);
            if (hitGlow != null) hitGlow.SetActive(newState == UniformTargetVisualState.Hit);
        }

        void Update()
        {
            // Presentation only: gentle bob of the "active target" pointer.
            if (activeIndicator != null && activeIndicator.activeSelf)
            {
                var p = activeIndicator.transform.localPosition;
                p.y = 0.95f + Mathf.Sin(Time.time * 3f) * 0.06f;
                activeIndicator.transform.localPosition = p;
            }
        }
    }
}