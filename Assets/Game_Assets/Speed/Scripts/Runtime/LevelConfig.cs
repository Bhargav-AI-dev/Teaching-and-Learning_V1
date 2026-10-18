// LevelConfig: ScriptableObject with the per-level values of section 12 (belts, colours, bins, timer, goal, defaults).
using UnityEngine;

namespace SpeedParcelSort
{
    public enum BeltColorMode { AllBlue, BlueLeftRedRight, Mixed }

    [CreateAssetMenu(menuName = "Speed Parcel Sort/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        public int level = 1;
        public string title = "Observe the belt speed.";
        [TextArea] public string body = "Is this belt fast or slow?";
        public Color themeColor = new Color(0.004f, 0.259f, 0.773f);
        public Color themeDark = new Color(0f, 0.17f, 0.54f);
        public int belts = 1;
        public BeltColorMode colorMode = BeltColorMode.AllBlue;
        public ParcelColor[] bins = new ParcelColor[0];
        public float duration = 60f;
        public int goal = 8;
        public int maxMistakes = 2;
        public float defaultLeft = 0.2f;
        public float defaultRight = 0.8f;
        public bool countMissedAsMistake;
        public bool level3TwoBinMode;
        public int seed = 2024;

        public LevelSpec ToSpec() { return LevelRules.Spec(level); }
    }
}