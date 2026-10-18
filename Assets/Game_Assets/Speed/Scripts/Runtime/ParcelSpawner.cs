// ParcelSpawner: decides which colour each belt produces for a level (L1 all blue; L2 blue left / red right;
// L3 seeded shuffle bags, two-bin variant red/blue) and spawns the glowing Level 1 test parcel.
using UnityEngine;

namespace SpeedParcelSort
{
    public class ParcelSpawner : MonoBehaviour
    {
        public int Seed { get; private set; }
        ColorBag left, right;

        public void Configure(LevelConfig cfg, ConveyorBelt center, ConveyorBelt l, ConveyorBelt r, int seed)
        {
            Seed = seed;
            if (cfg.level <= 1 || cfg.colorMode == BeltColorMode.AllBlue)
            {
                if (center) center.colorSource = () => ParcelColor.Blue;
                if (l) l.colorSource = () => ParcelColor.Blue;
                if (r) r.colorSource = () => ParcelColor.Blue;
                return;
            }
            if (cfg.colorMode == BeltColorMode.BlueLeftRedRight)
            {
                if (l) l.colorSource = () => ParcelColor.Blue;
                if (r) r.colorSource = () => ParcelColor.Red;
                return;
            }
            if (cfg.level3TwoBinMode)
            {
                left = new ColorBag(seed, ParcelColor.Blue, ParcelColor.Red);
                right = new ColorBag(seed + 1, ParcelColor.Blue, ParcelColor.Red);
            }
            else
            {
                left = new ColorBag(seed);
                right = new ColorBag(seed + 1);
            }
            if (l) l.colorSource = left.Next;
            if (r) r.colorSource = right.Next;
        }

        public Parcel SpawnTest(ConveyorBelt belt, double z)
        {
            var p = belt.Spawn(ParcelColor.Blue, z);
            if (p == null) return null;
            p.isTest = true;
            p.silent = true;
            if (p.outline) p.outline.SetActive(true);
            return p;
        }
    }
}