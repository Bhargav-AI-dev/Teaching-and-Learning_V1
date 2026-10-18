// ColorBag: seeded shuffle bag of parcel colours (each run of 8 holds 2 of each colour, never 3 in a row).
using System;
using System.Collections.Generic;

namespace SpeedParcelSort
{
    public enum ParcelColor { Blue = 0, Red = 1, Yellow = 2, Green = 3 }

    public sealed class ColorBag
    {
        readonly Random rnd;
        readonly List<ParcelColor> bag = new List<ParcelColor>(8);
        readonly ParcelColor[] palette;
        int last = -1, runLength;

        public ColorBag(int seed, params ParcelColor[] colors)
        {
            rnd = new Random(seed);
            palette = colors != null && colors.Length > 0 ? colors : new[] { ParcelColor.Blue, ParcelColor.Red, ParcelColor.Yellow, ParcelColor.Green };
        }

        void Refill()
        {
            int perColor = Math.Max(1, 8 / palette.Length);
            for (int k = 0; k < perColor; k++) foreach (var c in palette) bag.Add(c);
            QuestionBank.Shuffle(bag, rnd);
        }

        public ParcelColor Next()
        {
            if (bag.Count == 0) Refill();
            int pick = 0;
            if (runLength >= 2)
            {
                pick = -1;
                for (int i = 0; i < bag.Count; i++) if ((int)bag[i] != last) { pick = i; break; }
                if (pick < 0)
                {
                    // Only the repeated colour is left: start the next run of 8 instead.
                    var keep = new List<ParcelColor>(bag);
                    bag.Clear(); Refill(); bag.AddRange(keep);
                    for (int i = 0; i < bag.Count; i++) if ((int)bag[i] != last) { pick = i; break; }
                    if (pick < 0) pick = 0;
                }
            }
            ParcelColor c = bag[pick];
            bag.RemoveAt(pick);
            if ((int)c == last) runLength++; else { last = (int)c; runLength = 1; }
            return c;
        }
    }
}