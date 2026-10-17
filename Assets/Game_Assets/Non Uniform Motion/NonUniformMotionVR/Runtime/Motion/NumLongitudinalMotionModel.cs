using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Deterministic fixed-step longitudinal model:
    /// a = g_along + drive - brake - (rolling + k v^2), v' = max(0, v + a dt), d' = d + v' dt.
    /// g_along = dot(gravity, tangent). Drive exists only in labelled speed-controlled sections and brake only in
    /// labelled brake/hold sections. The cart never reverses.
    /// </summary>
    public static class NumLongitudinalMotionModel
    {
        public static float GravityAlongTrack(float gravity, Vector3 tangent)
        {
            return Vector3.Dot(new Vector3(0f, -gravity, 0f), tangent);
        }

        public static float Resistance(float rolling, float drag, float speed)
        {
            return rolling + drag * speed * speed;
        }

        /// <summary>Average tangential acceleration over an interval. Returns false (and 0) if elapsed time is not positive.</summary>
        public static bool TryAverageAcceleration(float vInitial, float vFinal, float elapsed, out float acceleration)
        {
            if (!(elapsed > 1e-4f)) { acceleration = 0f; return false; }
            acceleration = (vFinal - vInitial) / elapsed;
            return true;
        }

        public static NumStepResult Step(NumMotionState s, NumStepInput input, NumMotionParameters p, float dt)
        {
            float k = p.timeScale;
            float k2 = k * k;
            float g = p.gravity * k2;
            float v = Mathf.Max(0f, s.speed);
            var r = new NumStepResult();
            r.gravityAlongTrack = -g * input.tangentY;
            r.resistance = p.rollingResistance * k2 + p.dragCoefficient * v * v;
            float natural = r.gravityAlongTrack - r.resistance;

            if (input.controlled && !input.emergency)
            {
                float comfort = (input.controlledAcceleration > 0f ? input.controlledAcceleration : NumMotionParameters.ControlledComfortAcceleration) * k2;
                float desired = Mathf.Clamp((input.controlledSpeed * k - v) * p.controlledResponse * k, -comfort, comfort);
                float limit = p.controlledMaxAcceleration * k2;
                r.drive = Mathf.Clamp(desired - natural, -limit, limit);
            }
            if (input.brakeDeceleration > 0f && v > 0f) r.brake += input.brakeDeceleration * k2;
            if (input.stopRemaining >= 0f && !input.emergency)
            {
                float required = -(v * v) / (2f * Mathf.Max(0.02f, input.stopRemaining));
                float without = natural + r.drive - r.brake;
                if (without > required) r.brake += without - required;
                if (input.stopRemaining <= 0.001f) r.brake += Mathf.Max(0f, without) + v / dt;
            }
            if (input.emergency && v > 0f)
            {
                float target = -NumMotionParameters.EmergencyDeceleration * k2;
                float without = natural + r.drive - r.brake;
                if (without > target) r.brake += without - target;
            }

            float a = r.gravityAlongTrack + r.drive - r.brake - r.resistance;
            float nv = Mathf.Max(0f, v + a * dt);
            if (!input.assessed && !input.controlled && input.stopRemaining < 0f && !input.emergency && nv < p.safetyMinimumSpeed * k)
            {
                nv = p.safetyMinimumSpeed * k;
                r.safetyMinimumApplied = true;
            }
            var ns = new NumMotionState
            {
                time = s.time + dt,
                speed = nv,
                distance = s.distance + nv * dt,
                acceleration = (nv - v) / dt
            };
            if (input.stopRemaining >= 0f && ns.distance - s.distance > input.stopRemaining)
            {
                ns.distance = s.distance + input.stopRemaining;
            }
            r.state = ns;
            return r;
        }
    }
}