// SpeedTheme: the palette sampled from the reference image (section 3.2), shared by the builder and the runtime UI.
using UnityEngine;

namespace SpeedParcelSort
{
    [CreateAssetMenu(menuName = "Speed Parcel Sort/Theme")]
    public class SpeedTheme : ScriptableObject
    {
        public Color panelNavy = Hex(0x0D1D55);
        public Color cardNavy = Hex(0x021951);
        public Color idleButton = Hex(0x012260);
        public Color selectBlue = Hex(0x0245C7);
        public Color glow = Hex(0x29B6FF);
        public Color idleOutline = Hex(0x2A6BFF);
        public Color l1Blue = Hex(0x0142C5);
        public Color l2Green = Hex(0x1FBF3A);
        public Color l2Dark = Hex(0x005623);
        public Color l3Purple = Hex(0x8A3CF0);
        public Color l3Dark = Hex(0x461097);
        public Color parcelBlue = Hex(0x1F5BFF);
        public Color parcelRed = Hex(0xE0262E);
        public Color parcelYellow = Hex(0xFFC21A);
        public Color parcelGreen = Hex(0x2DBE5C);
        public Color chevronOrange = Hex(0xFF8A1E);
        public Color correctGreen = Hex(0x2DBE5C);
        public Color wrongOrange = Hex(0xFF8A1E);

        public Color Parcel(ParcelColor c)
        {
            switch (c)
            {
                case ParcelColor.Red: return parcelRed;
                case ParcelColor.Yellow: return parcelYellow;
                case ParcelColor.Green: return parcelGreen;
                default: return parcelBlue;
            }
        }

        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        public static string Name(ParcelColor c) { return c.ToString().ToUpperInvariant(); }
    }
}