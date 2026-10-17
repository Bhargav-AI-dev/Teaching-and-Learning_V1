using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Outcome of one level attempt (kept in the session history and shown in the result popup).</summary>
    [Serializable]
    public sealed class NumLevelResult
    {
        public int level;
        public string variantId;
        public bool success;
        public int predictionIndex = -1;
        public bool predictionCorrect;
        public List<string> answers = new List<string>();
        public List<bool> answerCorrect = new List<bool>();
        public string evidence;
        public string misconception;
        public float minSpeed;
        public string minCheckpoint;
        public float maxSpeed;
        public string maxCheckpoint;
    }
}