using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Authored default data: the catalog, the three level definitions and their mission variants. Used by the editor factory to persist
    /// ScriptableObject assets and by tests to build identical in-memory copies.
    /// Level 1: six launch missions whose answer follows from v = 2 h / t (uniform acceleration from rest). Level 2: four hover-and-climb
    /// missions whose answer follows from speed = distance / time. Level 3: the existing landing missions.
    /// </summary>
    public static class ArMissionDefaults
    {
        /// <summary>
        /// Display travel of the launch rocket (Unity units) when it reaches the target height: two lengths of the 45 m rocket, about 44
        /// degrees above the learner's eye at the console. Less makes a 100-450 m climb look like a slow crawl next to the HUD speed.
        /// </summary>
        public const float TargetDisplayTravel = 90f;
        /// <summary>Display descent height of the landing stage (Unity units) at the start of the braking stage.</summary>
        public const float LandingDisplayHeight = 4f;

        static double CeilTo(double v, double step) { return Math.Ceiling(v / step - 1e-9) * step; }

        static string N(double v) { return v.ToString("0"); }

        static ArRocketMissionVariant Level1(string letter, double massKg, double height, double seconds)
        {
            var v = ScriptableObject.CreateInstance<ArRocketMissionVariant>();
            double answer = ArFreePlayRules.L1AnswerVelocity(height, seconds);
            v.name = "Variant_1" + letter;
            v.variantId = "1" + letter; v.variantLetter = letter; v.level = 1; v.kind = ArMissionKind.Acceleration;
            v.startSpeed = 0.0; v.targetSpeed = answer; v.durationSeconds = seconds; v.targetAcceleration = answer / seconds;
            v.massKg = massKg; v.targetHeight = height; v.hoverAltitude = 0.0; v.heightTolerance = 0.5;
            v.dialMin = 10; v.dialMax = 100; v.dialStep = 10;
            v.graphMaxSpeed = 120.0; v.graphMaxTime = seconds + 2.0; v.graphMaxAxisStep = 20.0;
            v.metresToWorldUnits = (float)Math.Round(TargetDisplayTravel / height, 5);
            v.formulaLine = "h = average speed \u00D7 time,  average speed = (0 + v) \u00F7 2,  so v = 2 \u00D7 h \u00F7 t";
            v.summary = "Launch to " + N(height) + " m in " + N(seconds) + " s: v = 2 \u00D7 " + N(height) + " \u00F7 " + N(seconds) + " = " + N(answer) + " m/s.";
            v.announcement = "Reach " + N(height) + " m in " + N(seconds) + " s. Pick the launch velocity.";
            return v;
        }

        static ArRocketMissionVariant Level2(string letter, double massKg, double answerSpeed, double seconds)
        {
            var v = ScriptableObject.CreateInstance<ArRocketMissionVariant>();
            double hover = ArFreePlayRules.L2HoverAltitude;
            double target = hover + answerSpeed * seconds;
            v.name = "Variant_2" + letter;
            v.variantId = "2" + letter; v.variantLetter = letter; v.level = 2; v.kind = ArMissionKind.Cruise;
            v.startSpeed = 0.0; v.targetSpeed = answerSpeed; v.durationSeconds = seconds; v.targetAcceleration = 0.0;
            v.massKg = massKg; v.targetHeight = target; v.hoverAltitude = hover; v.heightTolerance = 0.5;
            v.dialMin = 10; v.dialStep = 10; v.dialMax = ArFreePlayRules.L2DialMaxFor(answerSpeed, 10);
            v.alertFraction = 0.5;
            v.graphMaxSpeed = 140.0; v.graphMaxTime = ArFreePlayRules.L2LaunchSeconds + seconds + ArFreePlayRules.RescueSeconds; v.graphMaxAxisStep = 20.0;
            v.metresToWorldUnits = (float)Math.Round(TargetDisplayTravel / target, 5);
            v.formulaLine = "distance = speed \u00D7 time,  so speed = distance \u00F7 time";
            v.summary = "Hover at " + N(hover) + " m, climb to " + N(target) + " m in " + N(seconds) + " s: v = " + N(target - hover) + " \u00F7 " + N(seconds) + " = " + N(answerSpeed) + " m/s.";
            v.announcement = "Climb from " + N(hover) + " m to " + N(target) + " m in " + N(seconds) + " s.";
            return v;
        }

        static ArRocketMissionVariant Level3(string letter, double start, double time, double finalDistance, double offset, double wind, string summary)
        {
            var v = ScriptableObject.CreateInstance<ArRocketMissionVariant>();
            v.name = "Variant_3" + letter;
            v.variantId = "3" + letter; v.variantLetter = letter; v.level = 3; v.kind = ArMissionKind.Landing;
            v.startSpeed = start; v.targetSpeed = 5.0; v.durationSeconds = time; v.targetAcceleration = -5.0;
            // kept very easy: wide speed window and slow-down tolerance, a forgiving touchdown (the flight computer lands it)
            v.gravityContribution = 1.0; v.reverseThrustMax = 7.0; v.qualificationMin = 1.0; v.qualificationMax = 15.0;
            v.finalApproachDistance = finalDistance; v.finalApproachTimeLimit = 15.0;
            v.maxTouchdownSpeed = 4.0; v.maxPadOffset = 4.0; v.maxTiltDegrees = 20.0;
            v.startLateralOffset = offset; v.crosswindSpeed = wind; v.averageAccelerationTolerance = 2.5;
            v.massKg = 5000.0;
            v.graphMaxSpeed = CeilTo(start + 5.0, 5.0); v.graphMaxTime = time + 6.0; v.graphMaxAxisStep = 10.0;
            v.metresToWorldUnits = (float)Math.Round(LandingDisplayHeight / v.LandingStartDistance, 4);
            v.summary = summary;
            v.announcement = "Slow the rocket from +" + start.ToString("0") + " to +5 m/s in " + time.ToString("0") + " s, then it touches down gently.";
            return v;
        }

        public static ArRocketMissionDefinition CreateLevel1()
        {
            var d = ScriptableObject.CreateInstance<ArRocketMissionDefinition>();
            d.name = "Mission_Level1"; d.level = 1; d.kind = ArMissionKind.Acceleration;
            d.title = "LEVEL 1  LAUNCH TO THE TARGET";
            d.objective = "Choose the launch velocity that carries the rocket to the target height in the burn time.";
            d.axisStatement = "Positive direction: UP";
            d.conceptSuccess = "The speed rose steadily from 0 to v, so the rocket was speeding up with a steady acceleration. Its average speed was v \u00F7 2.";
            d.positiveAxisDown = false; d.controlName = "VELOCITY DIAL";
            d.howToSteps = new[] { "Read the mission card: height and time.", "Turn the VELOCITY DIAL (steps of 10 m/s).", "Press LAUNCH and watch the speed-time graph." };
            d.throttleMaxForward = 0.0; d.throttleMaxTrim = 0.0;
            d.variants = new List<ArRocketMissionVariant>
            {
                Level1("A", 4000.0, 200.0, 8.0),
                Level1("B", 6000.0, 300.0, 10.0),
                Level1("C", 9000.0, 400.0, 10.0),
                Level1("D", 5000.0, 100.0, 5.0),
                Level1("E", 12000.0, 450.0, 10.0),
                Level1("F", 7000.0, 350.0, 7.0)
            };
            return d;
        }

        public static ArRocketMissionDefinition CreateLevel2()
        {
            var d = ScriptableObject.CreateInstance<ArRocketMissionDefinition>();
            d.name = "Mission_Level2"; d.level = 2; d.kind = ArMissionKind.Cruise;
            d.title = "LEVEL 2  HOVER AND CLIMB";
            d.objective = "The rocket launches and hovers with its engine fire on. Dial the constant climb speed that reaches the target altitude.";
            d.axisStatement = "Positive direction: UP";
            d.conceptSuccess = "At constant speed the speed-time line is flat and the acceleration is zero. Distance = speed \u00D7 time.";
            d.positiveAxisDown = false; d.controlName = "VELOCITY DIAL";
            d.howToSteps = new[] { "Watch the launch, then the hover.", "Turn the VELOCITY DIAL to the climb speed.", "Press CLIMB. If the alert shows, fix the speed in 10 s." };
            d.throttleMaxForward = 0.0; d.throttleMaxTrim = 0.0;
            d.variants = new List<ArRocketMissionVariant>
            {
                Level2("A", 5000.0, 40.0, 10.0),
                Level2("B", 8000.0, 50.0, 8.0),
                Level2("C", 6500.0, 60.0, 10.0),
                Level2("D", 10000.0, 70.0, 10.0)
            };
            return d;
        }

        public static ArRocketMissionDefinition CreateLevel3()
        {
            var d = ScriptableObject.CreateInstance<ArRocketMissionDefinition>();
            d.name = "Mission_Level3"; d.level = 3; d.kind = ArMissionKind.Landing;
            d.title = "LEVEL 3  RETARDATION AND SAFE LANDING";
            d.objective = "Choose the retardation that slows the rocket to a safe speed, then LAND it on the pad.";
            d.axisStatement = "Positive direction: DOWN toward the pad";
            d.conceptSuccess = "Retardation means the acceleration is opposite the rocket's velocity, so its speed decreases. The negative sign comes from the declared downward-positive mission axis.";
            d.positiveAxisDown = true; d.controlName = "BRAKE / RETRO";
            d.howToSteps = new[] { "Work out a = (v - u) / t from the numbers on the card.", "Set the BRAKE SETTING with + and -.", "Press LAND and watch the speed fall on the graph." };
            d.throttleMaxForward = 6.0; d.throttleMaxTrim = 0.0;
            d.variants = new List<ArRocketMissionVariant>
            {
                Level3("A", 40.0, 7.0, 12.0, 0.0, 0.0, "Canonical: +40 to +5 m/s in 7 s, centred pad."),
                Level3("B", 35.0, 6.0, 10.0, 3.0, 0.0, "+35 to +5 m/s in 6 s, announced pad offset of 3 m."),
                Level3("C", 45.0, 8.0, 14.0, 5.5, 0.0, "+45 to +5 m/s in 8 s, wider starting offset of 5.5 m."),
                Level3("D", 30.0, 5.0, 9.0, 2.0, 0.4, "+30 to +5 m/s in 5 s, mild deterministic crosswind.")
            };
            return d;
        }

        public static ArRocketMissionCatalog CreateCatalog()
        {
            var c = ScriptableObject.CreateInstance<ArRocketMissionCatalog>();
            c.name = "MissionCatalog";
            c.levels = new List<ArRocketMissionDefinition> { CreateLevel1(), CreateLevel2(), CreateLevel3() };
            return c;
        }

        public static ArAccessibilitySettings CreateAccessibilityDefaults()
        {
            var a = ScriptableObject.CreateInstance<ArAccessibilitySettings>();
            a.name = "AccessibilityDefaults";
            return a;
        }
    }
}