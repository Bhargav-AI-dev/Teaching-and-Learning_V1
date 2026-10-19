using System;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// One concrete problem: given quantities (signed, SI units), the unknown and the wording. The expected answer is
    /// computed by <see cref="EomKinematicsMath.Solve"/> from these typed values, never from text.
    /// </summary>
    [Serializable]
    public sealed class EomProblemVariant
    {
        public string id = string.Empty;
        public EomProblemFamily family;
        public double u, v, a, t, s;
        /// <summary>Bit mask of known quantities (see <see cref="EomEquationApplicability.Mask"/>).</summary>
        public int knownMask;
        public EomQuantity unknown;
        /// <summary>Forward / upward motion continues, so the positive square root is the physical answer.</summary>
        public bool forwardContinues;
        public string text = string.Empty;
        public string positiveDirection = "forward";

        public double Value(EomQuantity q)
        {
            switch (q)
            {
                case EomQuantity.U: return u;
                case EomQuantity.V: return v;
                case EomQuantity.A: return a;
                case EomQuantity.T: return t;
                default: return s;
            }
        }

        public bool IsKnown(EomQuantity q) { return EomEquationApplicability.Contains(knownMask, q); }

        public string Unit { get { return EomKinematicsMath.Unit(unknown); } }

        public static EomProblemVariant Make(string id, EomProblemFamily family, EomQuantity unknown, string text, double? u = null, double? a = null, double? t = null, double? s = null, double? v = null)
        {
            var p = new EomProblemVariant { id = id, family = family, unknown = unknown, text = text };
            if (u.HasValue) { p.u = u.Value; p.knownMask |= EomEquationApplicability.Bit(EomQuantity.U); }
            if (a.HasValue) { p.a = a.Value; p.knownMask |= EomEquationApplicability.Bit(EomQuantity.A); }
            if (t.HasValue) { p.t = t.Value; p.knownMask |= EomEquationApplicability.Bit(EomQuantity.T); }
            if (s.HasValue) { p.s = s.Value; p.knownMask |= EomEquationApplicability.Bit(EomQuantity.S); }
            if (v.HasValue) { p.v = v.Value; p.knownMask |= EomEquationApplicability.Bit(EomQuantity.V); }
            return p;
        }
    }
}