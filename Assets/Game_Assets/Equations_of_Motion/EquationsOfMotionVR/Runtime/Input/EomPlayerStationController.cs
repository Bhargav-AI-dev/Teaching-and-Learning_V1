using System;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Moves the XR Origin between station spots behind a fade (never during tracking, never rolling or shaking the view).
    /// Recenter is only done on request. Seated mode lifts the origin; board height follows the comfort offset.
    /// </summary>
    public sealed class EomPlayerStationController : MonoBehaviour
    {
        public Transform xrOrigin;
        public Transform cameraTransform;
        public EomScreenFader fader;
        public EomDesktopInputBridge desktop;
        public EomComfortSettings comfort;
        public Transform[] anchors = new Transform[0];
        public Transform[] adjustableHeights = new Transform[0];
        public float seatedLift = 0.35f;
        Vector3[] adjustableBase;

        public int CurrentStation { get; private set; } = -1;
        public int Moves { get; private set; }

        void Awake()
        {
            adjustableBase = new Vector3[adjustableHeights.Length];
            for (int i = 0; i < adjustableHeights.Length; i++) if (adjustableHeights[i] != null) adjustableBase[i] = adjustableHeights[i].localPosition;
            if (comfort != null) comfort.Changed += ApplyComfort;
        }

        void OnDestroy() { if (comfort != null) comfort.Changed -= ApplyComfort; }

        public void ApplyComfort()
        {
            if (adjustableBase == null) return;
            float off = comfort != null ? comfort.boardHeightOffset : 0f;
            for (int i = 0; i < adjustableHeights.Length; i++) if (adjustableHeights[i] != null) adjustableHeights[i].localPosition = adjustableBase[i] + Vector3.up * off;
            if (CurrentStation >= 0) Place(CurrentStation);
        }

        public void GoTo(int station, Action whileDark = null)
        {
            if (fader != null) fader.FadeThrough(() => { Place(station); if (whileDark != null) whileDark(); });
            else { Place(station); if (whileDark != null) whileDark(); }
        }

        public void Place(int station)
        {
            if (station < 0 || station >= anchors.Length || anchors[station] == null || xrOrigin == null) return;
            CurrentStation = station;
            Moves++;
            var a = anchors[station];
            float lift = comfort != null && comfort.seated ? seatedLift : 0f;
            xrOrigin.SetPositionAndRotation(a.position + Vector3.up * lift, Quaternion.Euler(0f, a.eulerAngles.y, 0f));
            if (desktop != null) { float x = a.localEulerAngles.x; desktop.ResetView(x > 180f ? x - 360f : x); }
        }

        /// <summary>On request: puts the tracked head over the station spot, facing the station (yaw only).</summary>
        public void Recenter()
        {
            if (CurrentStation < 0 || xrOrigin == null || cameraTransform == null) return;
            var a = anchors[CurrentStation];
            float headYaw = cameraTransform.eulerAngles.y - xrOrigin.eulerAngles.y;
            xrOrigin.rotation = Quaternion.Euler(0f, a.eulerAngles.y - headYaw, 0f);
            var offset = cameraTransform.position - xrOrigin.position;
            offset.y = 0f;
            float lift = comfort != null && comfort.seated ? seatedLift : 0f;
            xrOrigin.position = a.position + Vector3.up * lift - offset;
        }
    }
}