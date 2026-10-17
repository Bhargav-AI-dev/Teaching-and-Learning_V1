using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>The three pre-built level balls (red, blue, yellow) and their rack cups. No runtime instantiation.</summary>
    public sealed class UniformBallPool : MonoBehaviour
    {
        [SerializeField] internal UniformGuidedBall[] balls = new UniformGuidedBall[3];
        [SerializeField] internal Transform[] rackAnchors = new Transform[3];

        public UniformGuidedBall Get(UniformMotionLevelId level) { return balls[(int)level]; }
        public Transform Rack(UniformMotionLevelId level) { return rackAnchors[(int)level]; }

        /// <summary>Puts the active level's ball in its cup and hides the others.</summary>
        public void ShowOnly(UniformMotionLevelId level)
        {
            for (int i = 0; i < balls.Length; i++)
            {
                if (balls[i] == null) continue;
                if (i == (int)level) balls[i].AttachTo(rackAnchors[i], UniformBallState.Racked);
                else balls[i].HideBall();
            }
        }

        public void ReturnToRack(UniformGuidedBall ball) { ball.AttachTo(rackAnchors[(int)ball.Level], UniformBallState.Racked); }
    }
}