using System.Text;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Progressive hints: 0 symbol meanings, 1 known/unknown highlighting, 2 absent-variable explanation,
    /// 3 one missing term, 4 worked example with different numbers. Never fills in a scored answer.
    /// </summary>
    public sealed class EomHintController : MonoBehaviour
    {
        public const int MaxLevel = 4;

        public static string Symbols()
        {
            return "u = initial velocity (m/s), v = final velocity (m/s), a = acceleration (m/s\u00b2), t = time (s), s = displacement (m).";
        }

        public static string KnownUnknown(EomProblemVariant p)
        {
            var sb = new StringBuilder("Given: ");
            bool first = true;
            foreach (EomQuantity q in System.Enum.GetValues(typeof(EomQuantity)))
                if (p.IsKnown(q)) { if (!first) sb.Append(", "); sb.Append(EomEquationApplicability.Symbol(q)); first = false; }
            sb.Append(".  Unknown: ").Append(EomEquationApplicability.Symbol(p.unknown)).Append('.');
            return sb.ToString();
        }

        public static string Absent(EomProblemVariant p)
        {
            foreach (EomQuantity q in System.Enum.GetValues(typeof(EomQuantity)))
                if (!p.IsKnown(q) && q != p.unknown)
                    return EomEquationApplicability.Symbol(q) + " (" + EomEquationApplicability.Name(q) + ") is neither given nor asked for, so choose the equation that does not contain " + EomEquationApplicability.Symbol(q) + ".";
            return "Every quantity except the unknown is given.";
        }

        public static string MissingTerm(EomEquationId eq)
        {
            switch (eq)
            {
                case EomEquationId.VelocityTime: return "v = u + ___  (the second term is the change in velocity)";
                case EomEquationId.DisplacementTime: return "s = ut + \u00bd\u00b7a\u00b7___  (the last factor is time multiplied by itself)";
                default: return "v\u00b2 = u\u00b2 + ___\u00b7a\u00b7s  (a whole number goes in the box)";
            }
        }

        /// <summary>Hint text for a problem at the given depth.</summary>
        public static string ForProblem(EomProblemVariant p, int level)
        {
            switch (Mathf.Clamp(level, 0, MaxLevel))
            {
                case 0: return Symbols();
                case 1: return KnownUnknown(p);
                case 2: return Absent(p);
                case 3:
                    var eqs = EomEquationApplicability.DirectEquations(p.knownMask, p.unknown);
                    return eqs.Count > 0 ? MissingTerm(eqs[0]) : Absent(p);
                default: return EomWorkedSolution.ExampleFor(p.family);
            }
        }

        /// <summary>Hint text for an assembly row at the given depth.</summary>
        public static string ForRow(EomEquationId eq, int level)
        {
            var def = EomEquationDefinition.Get(eq);
            switch (Mathf.Clamp(level, 0, MaxLevel))
            {
                case 0: return Symbols();
                case 1: return "This row " + def.Meaning + ".";
                case 2: return eq == EomEquationId.VelocityTime ? "This equation has no s." : (eq == EomEquationId.DisplacementTime ? "This equation has no v." : "This equation has no t.");
                case 3: return MissingTerm(eq);
                default: return "Pattern: [quantity found] = [first term] + [second term]; factors in a term multiply.";
            }
        }
    }
}