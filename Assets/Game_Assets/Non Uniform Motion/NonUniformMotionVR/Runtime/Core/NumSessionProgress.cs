using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Progress of this lesson in the current session (serialised by <see cref="NumProgressRepository"/>).</summary>
    [Serializable]
    public sealed class NumSessionProgress
    {
        public int level = 1;
        public string activeVariantId = "";
        public List<string> usedVariantIds = new List<string>();
        public List<string> failedVariantIds = new List<string>();
        public string lastVariantL1 = "", lastVariantL2 = "", lastVariantL3 = "";
        public int predictionIndex = -1;
        public List<NumLevelResult> results = new List<NumLevelResult>();
        public int scaffoldLevel1, scaffoldLevel2, scaffoldLevel3;
        public int finalScore = -1;
        public bool completed;

        public int Scaffold(int lvl) { return lvl == 1 ? scaffoldLevel1 : lvl == 2 ? scaffoldLevel2 : scaffoldLevel3; }

        public void SetScaffold(int lvl, int value)
        {
            if (lvl == 1) scaffoldLevel1 = value; else if (lvl == 2) scaffoldLevel2 = value; else scaffoldLevel3 = value;
        }

        public string LastVariant(int lvl) { return lvl == 1 ? lastVariantL1 : lvl == 2 ? lastVariantL2 : lastVariantL3; }

        public void SetLastVariant(int lvl, string id)
        {
            if (lvl == 1) lastVariantL1 = id; else if (lvl == 2) lastVariantL2 = id; else lastVariantL3 = id;
        }
    }
}