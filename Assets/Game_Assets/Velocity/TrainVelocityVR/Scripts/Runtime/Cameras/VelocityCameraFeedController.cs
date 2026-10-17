using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Console monitor feed: either the camera behind the selected train or a fixed overview, rendered into one
    /// RenderTexture. Only one secondary camera renders at a time; neither ever drives the headset camera.
    /// </summary>
    public sealed class VelocityCameraFeedController : MonoBehaviour
    {
        [SerializeField] Camera followCamera;
        [SerializeField] Camera overviewCamera;
        [SerializeField] RenderTexture feedTexture;
        [SerializeField] TMP_Text modeLabel;
        [SerializeField] VelocityUIButton toggleButton;
        [SerializeField] VelocityTrainRegistry registry;
        [SerializeField] VelocityCameraFeedMode mode = VelocityCameraFeedMode.FollowSelected;

        VelocityTrainId shownTrain = (VelocityTrainId)(-1);
        VelocityCameraFeedMode shownMode = (VelocityCameraFeedMode)(-1);

        public VelocityCameraFeedMode Mode => mode;
        public RenderTexture FeedTexture => feedTexture;
        public Camera FollowCamera => followCamera;
        public Camera OverviewCamera => overviewCamera;

        void OnEnable()
        {
            if (toggleButton != null) toggleButton.Pressed += ToggleMode;
            Apply();
        }

        void OnDisable() { if (toggleButton != null) toggleButton.Pressed -= ToggleMode; }

        public void ToggleMode()
        {
            SetMode(mode == VelocityCameraFeedMode.FollowSelected ? VelocityCameraFeedMode.Overview : VelocityCameraFeedMode.FollowSelected);
        }

        public void SetMode(VelocityCameraFeedMode newMode)
        {
            mode = newMode;
            Apply();
        }

        void Apply()
        {
            if (followCamera != null) { followCamera.targetTexture = feedTexture; followCamera.enabled = mode == VelocityCameraFeedMode.FollowSelected; }
            if (overviewCamera != null) { overviewCamera.targetTexture = feedTexture; overviewCamera.enabled = mode == VelocityCameraFeedMode.Overview; }
            shownMode = (VelocityCameraFeedMode)(-1);
            RefreshLabel();
        }

        void Update() { RefreshLabel(); }

        void RefreshLabel()
        {
            if (modeLabel == null) return;
            var selected = registry != null ? registry.SelectedId : VelocityTrainId.A;
            if (selected == shownTrain && mode == shownMode) return;
            shownTrain = selected;
            shownMode = mode;
            modeLabel.text = mode == VelocityCameraFeedMode.Overview ? "MONITOR: OVERVIEW" : (selected == VelocityTrainId.A ? "MONITOR: BEHIND TRAIN A" : "MONITOR: BEHIND TRAIN B");
            if (toggleButton != null) toggleButton.SetLabel(mode == VelocityCameraFeedMode.Overview ? "FOLLOW VIEW" : "OVERVIEW");
        }
    }
}