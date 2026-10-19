using System.Collections.Generic;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>The 21 blocks Level 1 needs (all three rows at once), labels, colour keys and inventory checks.</summary>
    public static class EomTokenInventory
    {
        public const int TotalBlocks = 21;

        public static int RequiredCount(EomTokenId t)
        {
            switch (t)
            {
                case EomTokenId.V: return 1;
                case EomTokenId.U: return 2;
                case EomTokenId.A: return 3;
                case EomTokenId.T: return 2;
                case EomTokenId.S: return 2;
                case EomTokenId.VSquared: return 1;
                case EomTokenId.USquared: return 1;
                case EomTokenId.TSquared: return 1;
                case EomTokenId.Half: return 1;
                case EomTokenId.Two: return 1;
                case EomTokenId.Equals: return 3;
                case EomTokenId.Plus: return 3;
                default: return 0;
            }
        }

        /// <summary>The full inventory in a stable order (index = inventory slot).</summary>
        public static List<EomTokenId> Required()
        {
            var l = new List<EomTokenId>(TotalBlocks);
            for (int t = 0; t <= (int)EomTokenId.Plus; t++)
                for (int k = 0; k < RequiredCount((EomTokenId)t); k++) l.Add((EomTokenId)t);
            return l;
        }

        /// <summary>The union of the three canonical sequences, i.e. what the inventory must equal.</summary>
        public static Dictionary<EomTokenId, int> CountsFromEquations()
        {
            var d = new Dictionary<EomTokenId, int>();
            foreach (var e in EomEquationDefinition.All)
                foreach (var t in e.Canonical) { int n; d.TryGetValue(t, out n); d[t] = n + 1; }
            return d;
        }

        public static bool Matches(IEnumerable<EomTokenId> tokens)
        {
            var d = new Dictionary<EomTokenId, int>();
            int total = 0;
            foreach (var t in tokens) { int n; d.TryGetValue(t, out n); d[t] = n + 1; total++; }
            if (total != TotalBlocks) return false;
            for (int t = 0; t <= (int)EomTokenId.Plus; t++) { int n; d.TryGetValue((EomTokenId)t, out n); if (n != RequiredCount((EomTokenId)t)) return false; }
            return true;
        }

        public static string Label(EomTokenId t)
        {
            switch (t)
            {
                case EomTokenId.V: return "v";
                case EomTokenId.U: return "u";
                case EomTokenId.A: return "a";
                case EomTokenId.T: return "t";
                case EomTokenId.S: return "s";
                case EomTokenId.VSquared: return "v\u00b2";
                case EomTokenId.USquared: return "u\u00b2";
                case EomTokenId.TSquared: return "t\u00b2";
                case EomTokenId.Half: return "\u00bd";
                case EomTokenId.Two: return "2";
                case EomTokenId.Equals: return "=";
                case EomTokenId.Plus: return "+";
                default: return "?";
            }
        }

        /// <summary>Colour key by token identity (matches the reference: v blue, u red, a green, t orange, s purple, numbers violet, operators steel).</summary>
        public static int ColorKey(EomTokenId t)
        {
            switch (t)
            {
                case EomTokenId.U: case EomTokenId.USquared: return 0;   // red
                case EomTokenId.V: case EomTokenId.VSquared: return 1;   // blue
                case EomTokenId.A: return 2;                              // green
                case EomTokenId.T: case EomTokenId.TSquared: return 3;   // orange/yellow
                case EomTokenId.S: case EomTokenId.Half: case EomTokenId.Two: return 4; // purple
                default: return 5;                                        // steel operator
            }
        }

        public static bool IsOperator(EomTokenId t) { return t == EomTokenId.Equals || t == EomTokenId.Plus; }

        public static string Meaning(EomTokenId t)
        {
            switch (t)
            {
                case EomTokenId.V: return "v = final velocity (m/s)";
                case EomTokenId.U: return "u = initial velocity (m/s)";
                case EomTokenId.A: return "a = constant acceleration (m/s\u00b2)";
                case EomTokenId.T: return "t = elapsed time (s)";
                case EomTokenId.S: return "s = displacement (m)";
                case EomTokenId.VSquared: return "v\u00b2 = final velocity squared";
                case EomTokenId.USquared: return "u\u00b2 = initial velocity squared";
                case EomTokenId.TSquared: return "t\u00b2 = time multiplied by itself";
                case EomTokenId.Half: return "\u00bd = one half";
                case EomTokenId.Two: return "2 = the number two";
                case EomTokenId.Equals: return "= equals";
                default: return "+ plus";
            }
        }
    }
}