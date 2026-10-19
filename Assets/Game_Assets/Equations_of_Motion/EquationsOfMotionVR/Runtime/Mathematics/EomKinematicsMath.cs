using System;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Constant-acceleration kinematics along a declared positive axis. Values are signed: displacement is not distance
    /// and velocity is not speed. Non-finite inputs are rejected. Square roots never hide negative radicands.
    /// </summary>
    public static class EomKinematicsMath
    {
        public const double Gravity = -10.0; // rounded educational value, positive direction upward

        public static bool IsFinite(double x) { return !double.IsNaN(x) && !double.IsInfinity(x); }

        static void Require(params double[] xs)
        {
            foreach (var x in xs) if (!IsFinite(x)) throw new ArgumentException("kinematics inputs must be finite numbers");
        }

        /// <summary>v = u + at</summary>
        public static double FinalVelocity(double u, double a, double t) { Require(u, a, t); return u + a * t; }

        /// <summary>s = ut + 1/2 a t^2 (signed displacement)</summary>
        public static double Displacement(double u, double a, double t) { Require(u, a, t); return u * t + 0.5 * a * t * t; }

        /// <summary>v^2 = u^2 + 2as (the radicand; may be negative, meaning the motion cannot reach s)</summary>
        public static double VelocitySquared(double u, double a, double s) { Require(u, a, s); return u * u + 2.0 * a * s; }

        /// <summary>
        /// Final velocity from v^2 = u^2 + 2as for explicitly continued forward motion (positive root).
        /// Returns false for a negative radicand instead of taking an absolute value.
        /// </summary>
        public static bool TryForwardFinalVelocity(double u, double a, double s, out double v)
        {
            v = double.NaN;
            double r = VelocitySquared(u, a, s);
            if (r < 0.0) return false;
            v = Math.Sqrt(r);
            return true;
        }

        public static string Unit(EomQuantity q)
        {
            switch (q)
            {
                case EomQuantity.A: return "m/s\u00b2";
                case EomQuantity.T: return "s";
                case EomQuantity.S: return "m";
                default: return "m/s";
            }
        }

        /// <summary>The expected answer of a variant, using the single direct equation for its knowns and unknown.</summary>
        public static double Solve(EomProblemVariant p)
        {
            var eqs = EomEquationApplicability.DirectEquations(p.knownMask, p.unknown);
            if (eqs.Count == 0) throw new InvalidOperationException("variant " + p.id + " has no direct equation");
            var eq = eqs[0];
            switch (eq)
            {
                case EomEquationId.VelocityTime:
                    if (p.unknown == EomQuantity.V) return FinalVelocity(p.u, p.a, p.t);
                    break;
                case EomEquationId.DisplacementTime:
                    if (p.unknown == EomQuantity.S) return Displacement(p.u, p.a, p.t);
                    break;
                case EomEquationId.VelocityDisplacement:
                    if (p.unknown == EomQuantity.V)
                    {
                        if (!p.forwardContinues) throw new InvalidOperationException("variant " + p.id + ": the root sign needs a declared direction");
                        double v;
                        if (!TryForwardFinalVelocity(p.u, p.a, p.s, out v)) throw new InvalidOperationException("variant " + p.id + " has a negative radicand");
                        return v;
                    }
                    break;
            }
            throw new InvalidOperationException("variant " + p.id + ": unsupported unknown " + p.unknown + " for " + eq);
        }
    }
}