// RestMotionRules: what each difficulty tier changes (no Unity objects, so EditMode tests can check it). Codes and
// variant ids match Agent/tutor_agent/modules/rest_and_motion/models.py.
using System;
using UnityEngine;

namespace TeachingAndLearning.RestAndMotion
{
    /// <summary>
    /// The tiers (1 = the game's standard scenario):
    ///   Level 1: 1 one lift rides 7 floors up and back, the other stays still; 2 the moving lift creeps up only 2 floors;
    ///            3 both lifts start, one stops after a one-floor hop: which is in motion NOW?
    ///   Level 2: the reference (frame) asked about: 1 the lift (right: at rest); 2 the building (right: in motion);
    ///            3 lift or building, picked afresh for every question.
    ///   Level 3: 1 the ground (who moved? both); 2 the lift (what moved? the building); 3 either, picked afresh.
    /// Frame 0 is the standard reference (Level 2 the lift, Level 3 the ground), frame 1 the other one; Level 1 is always 0.
    /// </summary>
    public static class RestMotionRules
    {
        public const float FloorHeight = 3.2f;
        public const float ShortShare = 2f / 7f;     // tier 2: 2 of the 7 floors of the standard ride
        const float Rise = 10f;

        public static int ClampTier(int tier) => Mathf.Clamp(tier, 1, 3);

        /// <summary>The reference for the next question. random(n) returns 0..n-1 (tier 3 only).</summary>
        public static int PickFrame(int level, int tier, Func<int, int> random)
        {
            if (level == 0) return 0;
            tier = ClampTier(tier);
            return tier == 1 ? 0 : tier == 2 ? 1 : (random != null ? random(2) : 0) == 0 ? 0 : 1;
        }

        public static string VariantId(int level, int tier, int frame, bool movingIsB)
        {
            switch (level)
            {
                case 0: return (ClampTier(tier) == 1 ? "lift_" : ClampTier(tier) == 2 ? "short_" : "stop_") + (movingIsB ? "b" : "a");
                case 1: return frame == 0 ? "ride" : "ride_building";
                default: return frame == 0 ? "fall" : "fall_lift";
            }
        }

        /// <summary>The right answer as logged: Level 1 the moving lift; Level 2 at rest (lift) / in motion (building);
        /// Level 3 both (ground) / the building (lift).</summary>
        public static int RightAnswer(int level, int frame, bool movingIsB)
        {
            switch (level)
            {
                case 0: return movingIsB ? 1 : 0;
                case 1: return frame == 0 ? 0 : 1;
                default: return frame == 0 ? 2 : 1;
            }
        }

        /// <summary>The failure code of an answer ("" when right), as the agent's rest_and_motion module reads it.</summary>
        public static string WrongReason(int level, int tier, int frame, int answer, bool movingIsB)
        {
            if (answer == RightAnswer(level, frame, movingIsB)) return "";
            switch (level)
            {
                case 0: return ClampTier(tier) == 3 ? "picked_stopped_lift" : "picked_still_lift";
                case 1: return frame == 0 ? "moving_with_lift" : "still_relative_to_building";
                default:
                    if (frame == 0) return answer == 0 ? "lift_only" : "person_only";
                    return answer == 0 ? "person_moves_in_lift" : "nothing_moved";
            }
        }

        // Each question in three wordings with the same meaning; a retry moves to the next one. {0} in a Level 2 caption
        // is the number of floors ridden.
        static readonly string[] L1Prompts =
        {
            "Which lift is in motion?",
            "Which lift changed its position compared with the building?",
            "Which lift moved relative to the ground?",
        };
        static readonly string[] L1NowPrompts =
        {
            "Both lifts started. Which lift is in motion NOW?",
            "Which lift is changing its position compared with the building right now?",
            "Right now, which lift is moving relative to the ground?",
        };
        static readonly string[] L2LiftPrompts =
        {
            "While the lift was moving, were you at rest or in motion relative to the LIFT?",
            "During the ride, did your distance from the floor panel beside you change?",
            "Relative to the lift walls, how far did you move during the ride?",
        };
        static readonly string[] L2BuildingPrompts =
        {
            "While the lift was moving, were you at rest or in motion relative to the BUILDING?",
            "During the ride, did your height above the ground floor change?",
            "Relative to the building, how far did you move during the ride?",
        };
        static readonly string[][] L2Captions = { new[] { "AT REST", "IN MOTION" }, new[] { "NO", "YES" }, new[] { "0 m", "{0} FLOORS" } };
        static readonly string[] L3GroundPrompts =
        {
            "During the fall, who was in motion relative to the GROUND?",
            "Relative to the ground, what fell from floor 12?",
            "Watching from the street, who would you see falling?",
        };
        static readonly string[][] L3GroundCaptions = { new[] { "LIFT", "PERSON", "BOTH" }, new[] { "THE LIFT", "THE PERSON", "BOTH" }, new[] { "LIFT", "PERSON", "BOTH" } };
        static readonly string[] L3LiftPrompts =
        {
            "During the fall, what was in motion relative to the LIFT?",
            "Seen from inside the falling lift, what moved?",
            "Relative to the lift walls, what changed its position during the fall?",
        };
        static readonly string[] L3LiftCaptions = { "THE PERSON", "THE BUILDING", "NOTHING" };

        public const int Wordings = 3;

        public static string Prompt(int level, int tier, int frame, int wording)
        {
            int w = ((wording % Wordings) + Wordings) % Wordings;
            switch (level)
            {
                case 0: return (ClampTier(tier) == 3 ? L1NowPrompts : L1Prompts)[w];
                case 1: return (frame == 0 ? L2LiftPrompts : L2BuildingPrompts)[w];
                default: return (frame == 0 ? L3GroundPrompts : L3LiftPrompts)[w];
            }
        }

        /// <summary>The captions listed by answer (the index logged).</summary>
        public static string[] Captions(int level, int frame, int wording, int floors)
        {
            int w = ((wording % Wordings) + Wordings) % Wordings;
            switch (level)
            {
                case 0: return new[] { "LIFT A", "LIFT B" };
                case 1: return Array.ConvertAll(L2Captions[w], c => string.Format(c, floors));
                default: return (string[])(frame == 0 ? L3GroundCaptions[w] : L3LiftCaptions).Clone();
            }
        }

        /// <summary>Seconds of watching before the Level 1 question pops up.</summary>
        public static float WatchSeconds(int tier) => ClampTier(tier) == 3 ? 4f : 3f;

        /// <summary>Level 1 lift heights above their bases after t seconds of watching: the moving lift (up, hold, down,
        /// repeated) and the other lift (still, or in tier 3 a one-floor hop in the first 2 s, then still).</summary>
        public static void LiftHeights(int tier, float t, float travel, out float moving, out float other)
        {
            tier = ClampTier(tier);
            float hold = tier == 3 ? 0.2f : 1.5f;
            float cycle = Mathf.Repeat(t, 2f * (Rise + hold));
            float s = cycle < Rise ? cycle / Rise : cycle < Rise + hold ? 1f : cycle < 2f * Rise + hold ? 1f - (cycle - Rise - hold) / Rise : 0f;
            s = Smooth(s);
            moving = s * travel * (tier == 2 ? ShortShare : 1f);
            other = tier == 3 ? Smooth(Mathf.Clamp01(t / 2f)) * FloorHeight : 0f;
        }

        static float Smooth(float s) => s * s * (3f - 2f * s);

        /// <summary>The feedback after an answer (the wrong ones end before "watch / ride again").</summary>
        public static string Feedback(int level, int tier, int frame, int answer, bool movingIsB, int floors)
        {
            bool right = answer == RightAnswer(level, frame, movingIsB);
            switch (level)
            {
                case 0:
                {
                    string moving = movingIsB ? "Lift B" : "Lift A", still = movingIsB ? "Lift A" : "Lift B";
                    if (ClampTier(tier) == 3)
                        return right ? "Correct! " + moving + " is changing its position now. " + still + " hopped up one floor and stopped: it moved before, but it is at rest now."
                                     : "Look again: " + still + " moved at first, but it stopped and its position is not changing now. Watch both lifts once more.";
                    return right ? "Correct! " + moving + " changes its position compared with the building, so it is in motion. " + still + " stays where it is: at rest."
                                 : "Look again: " + still + " is not changing its position compared with the building. Watch both lifts once more.";
                }
                case 1:
                    if (frame == 0)
                        return right ? "Correct! Relative to the lift you were AT REST. But you AND the lift were both moving relative to the building."
                                     : "The panel and the walls stayed the same distance from you during the whole ride, so relative to the lift you did not move. Ride again and watch the panel.";
                    return right ? "Correct! Relative to the building you were IN MOTION: the lift carried you " + floors + " floors. Relative to the lift you were at rest."
                                 : "You went from one floor of the building to another, so relative to the building you moved. Ride again and watch the floor numbers.";
                default:
                    if (frame == 0)
                        return right ? "Correct! BOTH the lift and the person fell relative to the ground. Relative to the lift the person was at rest, which is why the loose things floated along with you."
                                     : (answer == 0 ? "You were inside the lift and fell with it, so the person moved too." : "The lift moved as well: it fell from floor 12 to the ground.") + " Watch the fall again.";
                    return right ? "Correct! Relative to the lift the BUILDING rushed upward past the glass. You fell with the lift, so relative to it you stayed at rest."
                                 : (answer == 0 ? "You fell together with the lift, so relative to the lift you did not move." : "Look outside: relative to the lift, the building rushed past the glass.") + " Watch the fall again.";
            }
        }
    }
}
