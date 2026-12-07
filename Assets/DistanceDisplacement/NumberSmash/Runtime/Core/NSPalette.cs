using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Shared lesson colours: orange = distance, blue = displacement, navy panels, white numbers.</summary>
    public static class NSPalette
    {
        public static readonly Color Navy = new Color(0.067f, 0.118f, 0.212f, 0.94f);
        public static readonly Color NavyLight = new Color(0.137f, 0.243f, 0.380f, 1f);
        public static readonly Color TextSoft = new Color(0.74f, 0.80f, 0.90f, 1f);
        public static readonly Color DistanceOrange = new Color(1f, 0.62f, 0.18f, 1f);
        public static readonly Color DisplacementBlue = new Color(0.32f, 0.80f, 1f, 1f);
        public static readonly Color Cyan = new Color(0.30f, 0.90f, 1f, 1f);
        public static readonly Color Purple = new Color(0.66f, 0.42f, 1f, 1f);
        public static readonly Color GlassNeutral = new Color(0.55f, 0.82f, 1f, 1f);
        public static readonly Color TargetGreen = new Color(0.36f, 0.95f, 0.52f, 1f);
        public static readonly Color NextGold = new Color(1f, 0.82f, 0.26f, 1f);
        public static readonly Color InReachWhite = new Color(0.92f, 1f, 0.96f, 1f);
        public static readonly Color WrongAmber = new Color(1f, 0.56f, 0.12f, 1f);
        public static readonly Color HomeTeal = new Color(0.16f, 0.72f, 0.58f, 1f);
        public static readonly Color Success = new Color(0.45f, 0.95f, 0.6f, 1f);

        /// <summary>
        /// Accent colour of each side of the square (south, east, north, west) for window rims and track trim, chosen to stay
        /// distinct from the state colours (green target, gold next, amber wrong) and the orange/blue measurement colours.
        /// </summary>
        public static readonly Color[] SideAccents =
        {
            new Color(1.00f, 0.36f, 0.72f, 1f),   // south: candy pink
            new Color(0.22f, 0.95f, 0.88f, 1f),   // east: turquoise
            new Color(0.66f, 0.45f, 1.00f, 1f),   // north: violet
            new Color(0.55f, 0.62f, 1.00f, 1f)    // west: periwinkle
        };

        public static readonly string[] SideNames = { "Pink side", "Turquoise side", "Violet side", "Periwinkle side" };

        public static Color SideAccent(int side) { return SideAccents[((side % 4) + 4) % 4]; }

        /// <summary>Bright glint colours mixed into shattered shards.</summary>
        public static readonly Color[] Glints =
        {
            new Color(1f, 0.45f, 0.8f), new Color(0.35f, 1f, 0.95f), new Color(0.75f, 0.55f, 1f),
            new Color(1f, 0.9f, 0.4f), new Color(0.85f, 0.97f, 1f)
        };
    }
}
