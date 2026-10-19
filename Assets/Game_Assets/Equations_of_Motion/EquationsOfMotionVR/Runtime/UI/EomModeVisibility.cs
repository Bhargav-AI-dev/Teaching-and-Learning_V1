using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Shows controller-attached gloves in XR and camera-attached gloves on desktop.</summary>
    public sealed class EomModeVisibility : MonoBehaviour
    {
        public EomInputRouter router;
        public GameObject[] xrOnly = new GameObject[0];
        public GameObject[] desktopOnly = new GameObject[0];
        int last = -1;

        void LateUpdate()
        {
            int mode = router != null && router.XrMode ? 1 : 0;
            if (mode == last) return;
            last = mode;
            foreach (var g in xrOnly) if (g != null) g.SetActive(mode == 1);
            foreach (var g in desktopOnly) if (g != null) g.SetActive(mode == 0);
        }
    }
}