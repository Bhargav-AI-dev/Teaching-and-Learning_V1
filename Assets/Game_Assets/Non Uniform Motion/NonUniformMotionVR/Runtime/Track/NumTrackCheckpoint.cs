using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>World anchor of a checkpoint: a small dot on the rail at the measured distance.</summary>
    public sealed class NumTrackCheckpoint : MonoBehaviour
    {
        public string checkpointId;
        public float distance;
        public Renderer anchorDot;

        public void Configure(NumTrackPath path, NumCheckpointDefinition def)
        {
            checkpointId = def.id;
            distance = def.distance;
            var f = path.Evaluate(def.distance);
            transform.SetPositionAndRotation(f.position + f.up * 0.25f, Quaternion.LookRotation(f.tangent, f.up));
            gameObject.name = "Checkpoint_" + def.id;
        }
    }
}