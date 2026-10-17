using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Socket zone on the launcher. A ball released inside the zone is handed to the guided launcher,
    /// with its release velocity discarded.</summary>
    public sealed class UniformLauncherSocket : MonoBehaviour
    {
        [SerializeField] internal UniformGuidedLauncher launcher;
        [SerializeField] internal float captureRadius = 0.38f;
        [SerializeField] internal GameObject highlight;

        public UniformGuidedLauncher Launcher => launcher;

        public bool InRange(Vector3 point) { return Vector3.Distance(point, launcher.Muzzle) <= captureRadius; }

        public bool TrySocket(UniformGuidedBall ball, Vector3 releasePoint)
        {
            if (ball == null || !InRange(releasePoint)) return false;
            launcher.Socket(ball);
            return true;
        }

        public void SocketDirect(UniformGuidedBall ball) { launcher.Socket(ball); }

        public void SetHighlight(bool on) { if (highlight != null && highlight.activeSelf != on) highlight.SetActive(on); }
    }
}