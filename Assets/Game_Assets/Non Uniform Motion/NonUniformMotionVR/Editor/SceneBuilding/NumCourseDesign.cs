using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// The approved course (Work/NonUniformMotion/reference/01_plan.png): one closed ride laid out so that, from the
    /// station seat (eye (0, 22, 0), looking +Z, pitch 14 down, vertical FOV 60), the climb is on the left, the crest
    /// left of centre, the drop in the centre, the curve over the river on the right and another hill at the far right,
    /// as in the reference. River surface is y = 0. 1 unit = 1 metre.
    /// </summary>
    public static class NumCourseDesign
    {
        public static readonly Vector3 DesignEye = new Vector3(0f, 22f, 0f);
        public const float DesignPitch = 14f;
        public const float DesignFov = 60f;
        public const float EyeAboveRail = 1.4f;
        public const float StationRailY = 20.6f;

        public static List<NumTrackKnot> Knots()
        {
            return new List<NumTrackKnot>
            {
                K("station", 0f, StationRailY, 0f), K("st2", 0f, StationRailY, 4.5f), K("tr1", -3.5f, 18.3f, 8.5f), K("tr2", -10f, 15.2f, 8.5f),
                K("tr3", -18f, 12.2f, 4f), K("tr4", -27f, 8.8f, 2f), K("tr5", -35f, 6.5f, 8f), K("lift0", -36f, 6.2f, 18f),
                K("lift1", -31f, 10.5f, 26f), K("liftEnd", -24f, 15.62f, 30f), K("mid", -18f, 17.75f, 32f), K("crestA", -14.5f, 18.1f, 36f),
                K("crest", -12f, 18.15f, 41f), K("dsA", -8f, 16.2f, 43f), K("ds1", -2f, 10.4f, 42f), K("ds2", 2f, 4.0f, 40f),
                K("bottom", 6f, 1.6f, 38f), K("brake0", 10f, 1.6f, 36f), K("brake1", 13f, 3.0f, 33f), K("rise", 14f, 6.0f, 29f),
                K("cv0", 13f, 8.6f, 25f), K("cvApex", 15.5f, 8.5f, 22f), K("cv2", 19f, 8.4f, 23f), K("cv3", 21f, 8.2f, 27f),
                K("drop", 23f, 4f, 32f), K("dip", 27f, 1.6f, 35f), K("hill", 32f, 3.6f, 37f), K("hill2", 37f, 2.2f, 35f),
                K("ret0", 42f, 3f, 25f), K("ret1", 42f, 6f, 8f), K("ret2", 34f, 11f, -8f), K("ret3", 18f, 17f, -15f),
                K("ret4", 5f, 20.2f, -13f), K("st0", 0f, StationRailY, -7f)
            };
        }

        static NumTrackKnot K(string n, float x, float y, float z) { return new NumTrackKnot(n, new Vector3(x, y, z)); }

        public static readonly Color Blue = NumMaterialLibraryBuilder.Hex(0x3D8BFF);
        public static readonly Color Cyan = NumMaterialLibraryBuilder.Hex(0x4FE3F5);
        public static readonly Color Orange = NumMaterialLibraryBuilder.Hex(0xFF6A2A);
        public static readonly Color Green = NumMaterialLibraryBuilder.Hex(0x39E26A);
        public static readonly Color Purple = NumMaterialLibraryBuilder.Hex(0xD13BE8);
        public static readonly Color Grey = NumMaterialLibraryBuilder.Hex(0xB8C0CA);
        public static readonly Color BrakeRed = NumMaterialLibraryBuilder.Hex(0xE02424);
        public static readonly Color Violet = NumMaterialLibraryBuilder.Hex(0x8B5CF6);

        /// <summary>Sections from knot distances (path must already contain the knots).</summary>
        public static List<NumTrackSectionDefinition> Sections(NumTrackPath path)
        {
            float D(string k) => path.KnotDistance(k);
            float L = path.Length;
            return new List<NumTrackSectionDefinition>
            {
                Sec("station", "STATION (powered)", NumTrackSectionKind.Station, 0f, D("st2"), false, 3f, 0f, Grey),
                Sec("transfer", "TRANSFER (powered, not measured)", NumTrackSectionKind.Transfer, D("st2"), D("lift0"), false, 6f, 0f, Grey),
                Sec(NumRideSimulation.LiftSectionId, "LIFT (powered, not measured)", NumTrackSectionKind.Lift, D("lift0"), D("mid"), false, 8f, 0f, Grey),
                Sec("climb", "CLIMB (unpowered)", NumTrackSectionKind.Climb, D("mid"), D("crestA"), true, 0f, 0f, Blue),
                Sec("crest", "CREST", NumTrackSectionKind.Crest, D("crestA"), D("dsA"), true, 0f, 0f, Cyan),
                Sec("descent", "BIG DROP", NumTrackSectionKind.Descent, D("dsA"), D("brake0"), true, 0f, 0f, Orange),
                Sec("brake", "BRAKE ZONE", NumTrackSectionKind.Brake, D("brake0"), D("brake1"), true, 0f, 3.4f, BrakeRed),
                Sec("rise", "RISE TO THE CURVE", NumTrackSectionKind.Rise, D("brake1"), D("cv0"), true, 0f, 0f, Violet),
                Sec("curve", "CURVE (about constant speed)", NumTrackSectionKind.Curve, D("cv0"), D("cv3"), true, 0f, 0f, Green),
                Sec("hill", "ANOTHER HILL", NumTrackSectionKind.Hill, D("cv3"), D("hill2"), true, 0f, 0f, Purple),
                Sec("return", "RETURN LIFT (powered, not measured)", NumTrackSectionKind.Return, D("hill2"), D("st0"), false, 6f, 0f, Grey),
                Sec("station_end", "STATION (powered)", NumTrackSectionKind.Station, D("st0"), L + 0.01f, false, 3f, 0f, Grey)
            };
        }


        // ------------------------------------------------------------------ Level 1 and Level 3 courses (open, straight runs)

        public const float L1X = -55f, L1Z0 = -20f, L3X = 62f, L3Z0 = -60f, ProfileLift = 3f;

        static List<NumTrackKnot> Straight(string prefix, float x, float z0, (string n, float h, float y)[] pts)
        {
            var l = new List<NumTrackKnot>();
            foreach (var p in pts) l.Add(new NumTrackKnot(prefix + p.n, new Vector3(x, p.y + ProfileLift, z0 + p.h)));
            return l;
        }

        /// <summary>Level 1: straight bridge (launch), sudden rise, ~5 s high-speed drop, climb and stop.</summary>
        public static List<NumTrackKnot> Level1Knots()
        {
            return Straight("l1_", L1X, L1Z0, new[]
            {
                ("start", 0f, 6f), ("b1", 18f, 6f), ("bridgeEnd", 32f, 6f), ("rise0", 42f, 9f), ("rise1", 50f, 15.5f), ("top", 56f, 17.5f),
                ("t2", 64f, 16.5f), ("d1", 80f, 11f), ("d2", 98f, 4f), ("bottom", 110f, 1.5f), ("c0", 122f, 2.5f), ("c1", 132f, 8f), ("c2", 140f, 13f), ("end", 146f, 14.5f)
            });
        }

        /// <summary>Level 3: launch, very high top-hat, plunge to the very bottom, rise, steady run, stop.</summary>
        public static List<NumTrackKnot> Level3Knots()
        {
            return Straight("l3_", L3X, L3Z0, new[]
            {
                ("start", 0f, 11f), ("b1", 30f, 11f), ("launchEnd", 60f, 11f), ("up0", 72f, 15f), ("up1", 80f, 30f), ("up2", 86f, 42f), ("top", 92f, 44f),
                ("dn0", 98f, 42f), ("dn1", 104f, 24f), ("dn2", 110f, 4f), ("bottom", 122f, 0.5f), ("r0", 136f, 8f), ("r1", 150f, 16f), ("r2", 158f, 20f),
                ("steady0", 170f, 21f), ("steady1", 240f, 17f), ("out0", 255f, 16.6f), ("end", 275f, 16.6f)
            });
        }

        public static List<NumTrackSectionDefinition> Level1Sections(NumTrackPath p)
        {
            float D(string k) => p.KnotDistance(k);
            return new List<NumTrackSectionDefinition>
            {
                Launch(16.5f, 0f, D("l1_bridgeEnd")),
                Sec("bridge", "BRIDGE", NumTrackSectionKind.Climb, D("l1_bridgeEnd"), D("l1_rise0"), true, 0f, 0f, Grey),
                Sec("rise", "SUDDEN RISE", NumTrackSectionKind.Rise, D("l1_rise0"), D("l1_top"), true, 0f, 0f, Blue),
                Sec("drop", "HIGH-SPEED DROP", NumTrackSectionKind.Descent, D("l1_top"), D("l1_bottom"), true, 0f, 0f, Orange),
                Sec("climb", "FINAL CLIMB", NumTrackSectionKind.Climb, D("l1_bottom"), p.Length + 0.01f, true, 0f, 0f, Purple)
            };
        }

        public static List<NumTrackSectionDefinition> Level3Sections(NumTrackPath p)
        {
            float D(string k) => p.KnotDistance(k);
            return new List<NumTrackSectionDefinition>
            {
                Launch(29.5f, 0f, D("l3_launchEnd")),
                Sec("tophat", "CLIMB TO THE VERY TOP", NumTrackSectionKind.Climb, D("l3_launchEnd"), D("l3_top"), true, 0f, 0f, Blue),
                Sec("plunge", "PLUNGE TO THE BOTTOM", NumTrackSectionKind.Descent, D("l3_top"), D("l3_bottom"), true, 0f, 0f, Orange),
                Sec("rise", "RISE", NumTrackSectionKind.Rise, D("l3_bottom"), D("l3_steady0"), true, 0f, 0f, Violet),
                Sec("steady", "STEADY RUN (about constant speed)", NumTrackSectionKind.Curve, D("l3_steady0"), D("l3_steady1"), true, 0f, 0f, Green),
                Sec("runout", "RUN-OUT", NumTrackSectionKind.Hill, D("l3_steady1"), p.Length + 0.01f, true, 0f, 0f, Grey)
            };
        }

        static NumTrackSectionDefinition Launch(float speed, float a, float b)
        {
            var s = Sec(NumRideSimulation.LiftSectionId, "LAUNCH (powered, not measured)", NumTrackSectionKind.Lift, a, b, false, speed, 0f, Grey);
            s.maxControlledAcceleration = 8f;
            return s;
        }
        static NumTrackSectionDefinition Sec(string id, string n, NumTrackSectionKind k, float a, float b, bool assessed, float speed, float brake, Color c)
        {
            return new NumTrackSectionDefinition { id = id, displayName = n, kind = k, startDistance = a, endDistance = b, assessed = assessed, controlledSpeed = speed, brakeDeceleration = brake, color = c };
        }
    }
}