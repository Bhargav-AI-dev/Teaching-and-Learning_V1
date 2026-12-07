using UnityEngine;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>Simple park furniture for the sunny-park environment (box-projected UVs in metres).</summary>
    public static partial class NSMeshFactory
    {
        /// <summary>Park bench 1.7 m long facing -Z: wooden slats (submesh 0) on dark cast-metal legs (submesh 1). Origin on the ground.</summary>
        public static Mesh ParkBench(string name)
        {
            var b = new Builder { boxUv = true };
            const float len = 1.7f;
            // seat: three slats
            for (int i = 0; i < 3; i++)
                b.Box(new Vector3(0f, 0.44f, -0.16f + i * 0.14f), new Vector3(len, 0.035f, 0.11f), 0);
            // back rest: two slats, slightly reclined
            b.Box(new Vector3(0f, 0.62f, 0.17f), new Vector3(len, 0.1f, 0.03f), 0);
            b.Box(new Vector3(0f, 0.78f, 0.2f), new Vector3(len, 0.1f, 0.03f), 0);
            // legs / frame at both ends and in the middle
            foreach (float x in new[] { -0.75f, 0f, 0.75f })
            {
                b.Box(new Vector3(x, 0.21f, -0.17f), new Vector3(0.05f, 0.42f, 0.05f), 1);
                b.Box(new Vector3(x, 0.45f, 0.16f), new Vector3(0.05f, 0.9f, 0.05f), 1);
                b.Box(new Vector3(x, 0.405f, 0f), new Vector3(0.05f, 0.04f, 0.42f), 1);
                if (x != 0f) b.Box(new Vector3(x, 0.6f, -0.05f), new Vector3(0.05f, 0.04f, 0.3f), 1);   // arm rest
            }
            return b.Build(name);
        }

        /// <summary>Park lamp post ~3.4 m: dark metal pole and arm (submesh 0), frosted lamp box (submesh 1). Origin on the ground.</summary>
        public static Mesh LampPost(string name)
        {
            var b = new Builder { boxUv = true };
            b.Box(new Vector3(0f, 0.15f, 0f), new Vector3(0.22f, 0.3f, 0.22f), 0);      // foot
            b.Box(new Vector3(0f, 1.75f, 0f), new Vector3(0.08f, 3.2f, 0.08f), 0);      // pole
            b.Box(new Vector3(0f, 3.38f, 0f), new Vector3(0.3f, 0.05f, 0.3f), 0);       // cap
            b.Box(new Vector3(0f, 3.2f, 0f), new Vector3(0.22f, 0.3f, 0.22f), 1);       // lantern glass
            b.Box(new Vector3(0f, 3.03f, 0f), new Vector3(0.26f, 0.04f, 0.26f), 0);     // lantern base
            return b.Build(name);
        }

        /// <summary>Flat compass cross (two thin painted arms) lying on the ground, facing up, arms along X and Z.</summary>
        public static Mesh CompassCross(string name, float length, float width, float lift)
        {
            var b = new Builder();
            float h = length * 0.5f, w = width * 0.5f;
            b.Quad(new Vector3(-h, lift, -w), new Vector3(-h, lift, w), new Vector3(h, lift, w), new Vector3(h, lift, -w));
            b.Quad(new Vector3(-w, lift, -h), new Vector3(-w, lift, h), new Vector3(w, lift, h), new Vector3(w, lift, -h));
            return b.Build(name);
        }
    }
}
