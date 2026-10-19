namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Substitution text, shown only after a submission or as a scaffold with DIFFERENT numbers.</summary>
    public static class EomWorkedSolution
    {
        static string N(double v) { return EomAnswerEvaluator.Format(v); }
        static string P(double v) { return v < 0 ? "(" + N(v) + ")" : N(v); }

        public static string Substitution(EomProblemVariant p)
        {
            double ans = EomKinematicsMath.Solve(p);
            var eqs = EomEquationApplicability.DirectEquations(p.knownMask, p.unknown);
            switch (eqs[0])
            {
                case EomEquationId.VelocityTime:
                    return "v = u + at = " + N(p.u) + " + " + P(p.a) + "(" + N(p.t) + ") = " + N(ans) + " m/s";
                case EomEquationId.DisplacementTime:
                    if (p.a == 0) return "s = ut + \u00bdat\u00b2 = (" + N(p.u) + ")(" + N(p.t) + ") + 0 = " + N(ans) + " m";
                    return "s = ut + \u00bdat\u00b2 = (" + N(p.u) + ")(" + N(p.t) + ") + \u00bd" + P(p.a) + "(" + N(p.t) + ")\u00b2 = " + N(ans) + " m";
                default:
                    return "v\u00b2 = u\u00b2 + 2as = " + N(p.u * p.u) + " + 2" + P(p.a) + "(" + N(p.s) + ") = " + N(ans * ans) + ", forward so v = +" + N(ans) + " m/s";
            }
        }

        /// <summary>A worked example with numbers that are not the scored item's numbers.</summary>
        public static string ExampleFor(EomProblemFamily f)
        {
            switch (f)
            {
                case EomProblemFamily.FinalVelocity:
                case EomProblemFamily.GalleryVelocity:
                    return "Example: u = 1 m/s, a = 4 m/s\u00b2, t = 2 s \u2192 v = 1 + 4\u00d72 = 9 m/s.";
                case EomProblemFamily.ZeroAccelerationDisplacement:
                    return "Example: u = 7 m/s, a = 0, t = 3 s \u2192 s = 7\u00d73 + 0 = 21 m.";
                case EomProblemFamily.UpwardMotion:
                    return "Example: u = +25 m/s, a = \u221210 m/s\u00b2, t = 3 s \u2192 v = 25 + (\u221210)(3) = \u22125 m/s (now moving down).";
                case EomProblemFamily.GalleryDisplacement:
                    return "Example: u = 1 m/s, a = 2 m/s\u00b2, t = 2 s \u2192 s = 1\u00d72 + \u00bd\u00d72\u00d74 = 6 m.";
                default:
                    return "Example: u = 3 m/s, a = 2 m/s\u00b2, s = 4 m \u2192 v\u00b2 = 9 + 16 = 25, v = +5 m/s.";
            }
        }
    }
}