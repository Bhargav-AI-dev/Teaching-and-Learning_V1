using System.Collections.Generic;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// "Direct" means the equation contains the unknown and every other quantity in it is given, so it finds the unknown
    /// without introducing another unknown.
    /// </summary>
    public static class EomEquationApplicability
    {
        public static int Bit(EomQuantity q) { return 1 << (int)q; }

        public static int Mask(params EomQuantity[] qs) { int m = 0; foreach (var q in qs) m |= Bit(q); return m; }

        public static bool Contains(int mask, EomQuantity q) { return (mask & Bit(q)) != 0; }

        public static bool IsDirect(EomEquationId eq, int knownMask, EomQuantity unknown)
        {
            var def = EomEquationDefinition.Get(eq);
            if (!def.UsesQuantity(unknown) || Contains(knownMask, unknown)) return false;
            foreach (var q in def.Uses) if (q != unknown && !Contains(knownMask, q)) return false;
            return true;
        }

        public static List<EomEquationId> DirectEquations(int knownMask, EomQuantity unknown)
        {
            var l = new List<EomEquationId>();
            foreach (var d in EomEquationDefinition.All) if (IsDirect(d.Id, knownMask, unknown)) l.Add(d.Id);
            return l;
        }

        /// <summary>A scored item must have exactly one direct equation.</summary>
        public static bool IsUnambiguous(int knownMask, EomQuantity unknown) { return DirectEquations(knownMask, unknown).Count == 1; }

        public static string Symbol(EomQuantity q)
        {
            switch (q)
            {
                case EomQuantity.U: return "u";
                case EomQuantity.V: return "v";
                case EomQuantity.A: return "a";
                case EomQuantity.T: return "t";
                default: return "s";
            }
        }

        public static string Name(EomQuantity q)
        {
            switch (q)
            {
                case EomQuantity.U: return "initial velocity";
                case EomQuantity.V: return "final velocity";
                case EomQuantity.A: return "acceleration";
                case EomQuantity.T: return "time";
                default: return "displacement";
            }
        }

        /// <summary>Why an equation is not the direct choice (missing-variable / wrong-unknown feedback).</summary>
        public static string Explain(EomEquationId eq, int knownMask, EomQuantity unknown)
        {
            var def = EomEquationDefinition.Get(eq);
            if (IsDirect(eq, knownMask, unknown)) return def.Display + " contains " + Symbol(unknown) + " and every other quantity in it is given.";
            if (!def.UsesQuantity(unknown)) return def.Display + " does not contain " + Symbol(unknown) + ", so it cannot find it.";
            var missing = new List<string>();
            foreach (var q in def.Uses) if (q != unknown && !Contains(knownMask, q)) missing.Add(Symbol(q) + " (" + Name(q) + ")");
            return def.Display + " also needs " + string.Join(" and ", missing.ToArray()) + ", which is not given \u2014 that would add a second unknown.";
        }
    }
}