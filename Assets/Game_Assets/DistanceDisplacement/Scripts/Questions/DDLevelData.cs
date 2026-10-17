using System;
using UnityEngine;

namespace DistanceDisplacement
{
    [Serializable]
    public struct DDVoiceLine
    {
        public string key;
        [TextArea] public string text;
        public AudioClip clip;
    }

    /// <summary>Everything that describes one level: where it starts, which paths and markers it uses, its questions and its voice lines.</summary>
    [CreateAssetMenu(menuName = "Distance And Displacement/Level", fileName = "L_New")]
    public sealed class DDLevelData : ScriptableObject
    {
        public int levelIndex;
        public string levelName;
        public string title;
        [TextArea] public string subtitle;
        public string[] stepTitles = new string[3];
        [Tooltip("Where the learner's feet are placed at the start of the level (y ignored).")]
        public Vector3 startPosition;
        public float startYaw;
        [Tooltip("Desktop camera pitch at the start (positive looks down).")]
        public float startPitch = 12f;
        [Tooltip("The origin used for displacement (the start point S).")]
        public Vector3 displacementOrigin;
        public string[] pathIds = new string[0];
        public float markerSpacing = 5f;
        public DDQuestionData[] questions = new DDQuestionData[0];
        public DDVoiceLine[] voiceLines = new DDVoiceLine[0];

        public string Line(string key, params object[] args)
        {
            foreach (var line in voiceLines)
                if (line.key == key) return args.Length > 0 ? string.Format(line.text, args) : line.text;
            return key;
        }

        public AudioClip Clip(string key)
        {
            foreach (var line in voiceLines) if (line.key == key) return line.clip;
            return null;
        }

        public DDQuestionData Question(string id)
        {
            foreach (var q in questions) if (q != null && q.questionId == id) return q;
            return null;
        }
    }
}
