using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>
    /// Writes (idempotently, keeping GUIDs) the tuning profile, three level definitions with their variants, the
    /// three exact quiz questions and the GLB import profiles. All distances are real metres on the measured rails.
    /// </summary>
    public static class VelocityLevelDataFactory
    {
        const string Data = VelocityAssetFactory.Root + "/Data";

        public sealed class Bundle
        {
            public VelocityTuningProfile tuning;
            public VelocityLevelDefinition[] levels = new VelocityLevelDefinition[3];
            public VelocityQuizQuestion[] questions = new VelocityQuizQuestion[3];
        }

        public static Bundle CreateAll()
        {
            var b = new Bundle();
            b.tuning = VelocityAssetFactory.LoadOrCreateAsset<VelocityTuningProfile>(Data + "/Tuning/VelocityTuningProfile.asset");
            b.tuning.maximumSpeed = 8f; b.tuning.throttleAdjustRate = 3f; b.tuning.acceleration = 2f; b.tuning.braking = 3f;
            b.tuning.emergencyBraking = 8f; b.tuning.stopThreshold = 0.05f; b.tuning.stationStopTolerance = 0.35f;
            b.tuning.catchUpTolerance = 1f; b.tuning.checkpointTimeTolerance = 2f; b.tuning.worldUnitsPerMetre = VelocityLayout.K;
            EditorUtility.SetDirty(b.tuning);

            b.levels[0] = Level1();
            b.levels[1] = Level2();
            b.levels[2] = Level3();
            b.questions[0] = Question("Q1_SameDirection", "Two trains travel east over the same 300 m. Train A takes 20 s and Train B takes 10 s.\nWhich train has the greater velocity?",
                new[] { "Train A", "Train B", "They are equal" }, 1, "Same distance in less time: Train B, 300 / 10 = 30 m/s east.");
            b.questions[1] = Question("Q2_PerpendicularDirections", "Train A moves east at 10 m/s and Train B moves north at 10 m/s.\nDo they have the same velocity?",
                new[] { "Yes, the speeds are equal", "No, the directions differ", "Yes, both are moving" }, 1, "Velocity includes direction, so east and north velocities differ.");
            b.questions[2] = Question("Q3_OppositeDirections", "Train A moves east at 10 m/s and Train B moves west toward it at 10 m/s.\nHow quickly does the gap between them close?",
                new[] { "0 m/s", "10 m/s", "20 m/s" }, 2, "Opposite directions: 10 + 10 = 20 m/s.");
            AssetDatabase.SaveAssets();
            return b;
        }

        static VelocityQuizQuestion Question(string file, string prompt, string[] choices, int correct, string explanation)
        {
            var q = VelocityAssetFactory.LoadOrCreateAsset<VelocityQuizQuestion>(Data + "/Quiz/" + file + ".asset");
            q.prompt = prompt; q.choices = choices; q.correctIndex = correct; q.explanation = explanation;
            EditorUtility.SetDirty(q);
            return q;
        }

        static VelocityLevelVariant Variant(string file)
        {
            var v = VelocityAssetFactory.LoadOrCreateAsset<VelocityLevelVariant>(Data + "/Variants/" + file + ".asset");
            v.variantId = file; v.directionA = 1; v.directionB = 1; v.initialSpeedA = 0f; v.initialSpeedB = 0f;
            v.maximumSpeedOverride = 0f; v.allowThrottleBeforeStart = true; v.raceStart = false;
            return v;
        }

        static VelocityLevelDefinition Level1()
        {
            var list = new List<VelocityLevelVariant>();
            list.Add(L1("L1_A_Showcase", "Finish 330 m", 2, 0, 1, 280f, 0, "Finish line 330 m from the start. Train A on the far track, Train B on the near track."));
            list.Add(L1("L1_B_Swapped", "Finish 290 m", 1, 1, 0, 240f, 1, "Finish line 290 m from the start. The trains have swapped tracks."));
            list.Add(L1("L1_C_Short", "Finish 250 m", 2, 0, 1, 200f, 2, "Finish line 250 m from the start. Choose speeds that are clearly different."));
            list.Add(L1("L1_D_Long", "Finish 310 m", 1, 1, 0, 260f, 0, "Finish line 310 m from the start. The trains have swapped tracks."));            var d = VelocityAssetFactory.LoadOrCreateAsset<VelocityLevelDefinition>(Data + "/LevelDefinitions/Level01_SameDirection.asset");
            d.levelNumber = 1;
            d.title = "LEVEL 1 \u2014 SAME DIRECTION, DIFFERENT SPEEDS";
            d.mission = "TRAIN RACE";
            d.shortName = "Same Direction\nDifferent Speed";
            d.briefing = "<color=#FFD54A>OBJECTIVE</color>   Both trains start side by side on the start line and travel east to the finish line.\n"
                + "<color=#FFD54A>CONCEPT</color>   For motion in the same direction over the same distance, the train with the greater speed takes less time.\n\n"
                + "<color=#FFD54A>PROCEDURE</color>\n  1.  Set a speed for each train with its + and - buttons (5 m/s per press).\n"
                + "  2.  Press START to begin the race.\n  3.  When both trains have finished, state which train is faster.";            d.objectiveSummary = "Set both speeds, start the race, and identify the faster train.";
            d.successTitle = "LEVEL 1 COMPLETE";
            d.successBody = "Both trains travelled in the same direction over the same distance.\nThe faster train covered it in less time  (speed = distance / time).";
            d.successReplayFormula = "Same distance:  faster train = less time";
            d.objectiveType = VelocityObjectiveType.CatchUp;
            d.speedStep = 5f;
            d.allowedControls = VelocityControlFlags.StartSignal;
            d.accent = VelocityAssetFactory.Hex(0x2E7DF0);
            d.variants = list.ToArray();
            d.showcaseVariantIndex = 0;
            EditorUtility.SetDirty(d);
            return d;
        }

        static VelocityLevelVariant L1(string file, string name, int difficulty, int railA, int railB, float finish, int scenery, string note)
        {
            var v = Variant(file);
            v.displayName = name; v.difficulty = difficulty; v.railIndexA = railA; v.railIndexB = railB;
            v.startDistanceA = VelocityLayout.L1Start; v.startDistanceB = VelocityLayout.L1Start;
            v.initialSpeedA = 0f; v.initialSpeedB = 0f; v.raceStart = true;
            v.checkpointCentre = finish; v.checkpointHalfWidth = 1.5f;
            v.maximumSpeedOverride = 60f; v.timeLimitSeconds = 120f; v.sceneryLayout = scenery; v.setupNote = note;
            EditorUtility.SetDirty(v);
            return v;
        }
        static VelocityLevelDefinition Level2()
        {
            var list = new List<VelocityLevelVariant>();
            list.Add(L2("L2_A_EqualDistance", "Equal distance", 2, 13f, 17f, 0, "Both trains start 27 m from the crossing. Equal speeds would bring them there together."));
            list.Add(L2("L2_B_BCloser", "Train B closer", 1, 13f, 29f, 1, "Train B starts closer to the crossing (15 m) than Train A (27 m)."));
            list.Add(L2("L2_C_ACloser", "Train A closer", 2, 25f, 13f, 2, "Train A starts closer to the crossing (15 m) than Train B (31 m)."));
            var d = VelocityAssetFactory.LoadOrCreateAsset<VelocityLevelDefinition>(Data + "/LevelDefinitions/Level02_DifferentDirections.asset");
            d.levelNumber = 2;
            d.title = "LEVEL 2 \u2014 DIFFERENT DIRECTIONS";
            d.mission = "CROSSING WITHOUT COLLISION";
            d.shortName = "Different Direction";
            d.briefing = "<color=#FFD54A>OBJECTIVE</color>   Train A travels east and Train B travels north. Their tracks meet at one crossing.\n"
                + "<color=#FFD54A>CONCEPT</color>   Different directions mean different velocities. Two paths that cross can still collide if both trains arrive at the same time.\n\n"
                + "<color=#FFD54A>PROCEDURE</color>\n  1.  Set a speed for each train with its + and - buttons (2 m/s per press).\n"
                + "  2.  Press START.\n  3.  Make sure the trains are never in the crossing at the same time. You may change speeds during the run.";
            d.objectiveSummary = "Pass both trains through the crossing without a collision.";
            d.successTitle = "LEVEL 2 COMPLETE";
            d.successBody = "The trains moved in different directions (east and north).\nVelocity includes direction, so the two velocities were different even where the paths met.";
            d.successReplayFormula = "Velocity = speed + direction:  EAST and NORTH are different velocities";
            d.objectiveType = VelocityObjectiveType.DirectionDelivery;
            d.speedStep = 2f;
            d.allowedControls = VelocityControlFlags.StartSignal;
            d.accent = VelocityAssetFactory.Hex(0xF08A1C);
            d.variants = list.ToArray();
            d.showcaseVariantIndex = 0;
            EditorUtility.SetDirty(d);
            return d;
        }

        static VelocityLevelVariant L2(string file, string name, int difficulty, float startA, float startB, int scenery, string note)
        {
            var v = Variant(file);
            v.displayName = name; v.difficulty = difficulty; v.railIndexA = 0; v.railIndexB = 1;
            v.startDistanceA = startA; v.directionA = 1; v.startDistanceB = startB; v.directionB = 1;
            v.crossingDistanceA = VelocityLayout.L2CrossingDistanceA; v.crossingDistanceB = VelocityLayout.L2CrossingDistanceB; v.crossingHalfWidth = 4f;
            v.initialSignalOwner = 0; v.brakingAllowance = 4f; v.raceStart = true; v.maximumSpeedOverride = 20f;
            v.timeLimitSeconds = 90f; v.sceneryLayout = scenery; v.setupNote = note;
            EditorUtility.SetDirty(v);
            return v;
        }

        static VelocityLevelDefinition Level3()
        {
            var list = new List<VelocityLevelVariant>();
            // kept easy: a narrow red zone, about 50 m of track before it on each side and a 10 m/s speed limit
            list.Add(L3("L3_A_Showcase", "Equal gaps", 1, 30f, 170f, 100f, 6f, 0, "The trains start about 52 m from the red zone on each side."));
            list.Add(L3("L3_B_LongGap", "Long gaps", 1, 20f, 180f, 100f, 6f, 1, "The trains start further apart (about 62 m from the red zone)."));
            list.Add(L3("L3_C_ShiftedZone", "Shifted zone", 1, 35f, 168f, 105f, 6f, 2, "The red zone sits a little east of the centre, closer to Train B."));
            var d = VelocityAssetFactory.LoadOrCreateAsset<VelocityLevelDefinition>(Data + "/LevelDefinitions/Level03_OppositeDirections.asset");
            d.levelNumber = 3;
            d.title = "LEVEL 3 \u2014 OPPOSITE DIRECTIONS";
            d.mission = "HEAD-ON APPROACH";
            d.shortName = "Opposite Direction";
            d.briefing = "<color=#FFD54A>OBJECTIVE</color>   The trains start at opposite ends of one track. Train A travels east, Train B travels west, toward each other.\n"
                + "<color=#FFD54A>CONCEPT</color>   In opposite directions the gap closes at speed A + speed B.\n\n"
                + "<color=#FFD54A>PROCEDURE</color>\n  1.  Set a speed for each train with its + and - buttons (2 m/s per press).\n"
                + "  2.  Press START.\n  3.  Press the red BRAKE button at the time given below. It stops both trains before the red zone.";
            d.objectiveSummary = "Start both trains toward each other and stop them before they meet.";
            d.successTitle = "LEVEL 3 COMPLETE";
            d.successBody = "The trains moved in opposite directions along the same line.\nThe gap between them closed at the sum of their speeds.";
            d.successReplayFormula = "Opposite directions:  closing speed = v(A) + v(B)";
            d.objectiveType = VelocityObjectiveType.HeadOnRescue;
            d.speedStep = 2f;
            d.allowedControls = VelocityControlFlags.StartSignal | VelocityControlFlags.EmergencyBrake;
            d.accent = VelocityAssetFactory.Hex(0x37B34A);
            d.variants = list.ToArray();
            d.showcaseVariantIndex = 0;
            EditorUtility.SetDirty(d);
            return d;
        }

        static VelocityLevelVariant L3(string file, string name, int difficulty, float startA, float startB, float zoneCentre, float zoneHalf, int scenery, string note)
        {
            var v = Variant(file);
            v.displayName = name; v.difficulty = difficulty; v.railIndexA = 0; v.railIndexB = 0;
            v.startDistanceA = startA; v.directionA = 1; v.startDistanceB = startB; v.directionB = -1;
            v.raceStart = true; v.maximumSpeedOverride = 10f; v.dangerCentre = zoneCentre; v.dangerHalfWidth = zoneHalf; v.brakingAllowance = 4f;
            v.timeLimitSeconds = 120f; v.sceneryLayout = scenery; v.setupNote = note;
            EditorUtility.SetDirty(v);
            return v;
        }
        /// <summary>Creates the three GLB import profiles (train, Track_1 straight, Track turnout).</summary>
        public static VelocityGlbImportProfile[] ImportProfiles()
        {
            var train = VelocityAssetFactory.LoadOrCreateAsset<VelocityGlbImportProfile>(Data + "/Import/Profile_Train.asset");
            train.sourceAssetPath = VelocityLayout.SourceRoot + "/tangara_sydney_trains_t_set.glb";
            train.outputName = "Velocity_TrainBase";
            train.uniformScale = 1f;
            train.excludedNodes = new List<string> { "Plane_5", "Cube.001_4", "Cube.002_6" };
            train.includeOnlyMeshNodes = new List<string>();
            train.nodeOffsets = new List<VelocityGlbNodeOffset> { new VelocityGlbNodeOffset { nodeName = "Cube.003_7", offset = new Vector3(0f, 0f, -22.78f) } };
            train.recentreBottom = true; train.childPerMaterial = true;
            train.maxTextureSize = 2048; train.resizeTextureCopies = false; train.androidMaxTextureSize = 1024;
            train.enableEmissionOnTintable = true;
            train.tintableMaterials = new List<string> { "TrainBody", "TrainHead", "TrainRear", "TrainTopSide" };
            train.metallicCap = 1f;
            EditorUtility.SetDirty(train);

            var straight = VelocityAssetFactory.LoadOrCreateAsset<VelocityGlbImportProfile>(Data + "/Import/Profile_Track1Straight.asset");
            straight.sourceAssetPath = VelocityLayout.SourceRoot + "/Track_1.glb";
            straight.outputName = "Velocity_Track1Straight";
            straight.uniformScale = 1f;
            straight.excludedNodes = new List<string>();
            straight.includeOnlyMeshNodes = new List<string> { "Object_2", "Object_3" };
            straight.nodeOffsets = new List<VelocityGlbNodeOffset>();
            straight.recentreBottom = true; straight.childPerMaterial = false;
            straight.maxTextureSize = 512; straight.resizeTextureCopies = false; straight.androidMaxTextureSize = 512;
            straight.enableEmissionOnTintable = false; straight.tintableMaterials = new List<string>();
            straight.metallicCap = 0.55f;
            EditorUtility.SetDirty(straight);

            var turnout = VelocityAssetFactory.LoadOrCreateAsset<VelocityGlbImportProfile>(Data + "/Import/Profile_TrackTurnout.asset");
            turnout.sourceAssetPath = VelocityLayout.SourceRoot + "/Track.glb";
            turnout.outputName = "Velocity_TrackTurnout";
            turnout.uniformScale = 1f;
            turnout.excludedNodes = new List<string>();
            turnout.includeOnlyMeshNodes = new List<string>();
            turnout.nodeOffsets = new List<VelocityGlbNodeOffset>();
            turnout.recentreBottom = true; turnout.childPerMaterial = false;
            turnout.maxTextureSize = 1024; turnout.resizeTextureCopies = true; turnout.androidMaxTextureSize = 1024;
            turnout.enableEmissionOnTintable = false; turnout.tintableMaterials = new List<string>();
            turnout.metallicCap = 1f;
            EditorUtility.SetDirty(turnout);
            AssetDatabase.SaveAssets();
            return new[] { train, straight, turnout };
        }
    }
}