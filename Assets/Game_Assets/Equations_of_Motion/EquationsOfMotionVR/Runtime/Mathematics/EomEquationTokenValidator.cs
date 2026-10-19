using System.Collections.Generic;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Structural token-group validation (no expression evaluation, no label strings). The row is split at '=' and '+'.
    /// The left group and each right-hand term are compared as factor multisets, so factor order inside a term may vary
    /// (ta, tu, any order of 1/2 a t^2, any order of 2 a s) while the equality and additive-term order stay fixed.
    /// </summary>
    public static class EomEquationTokenValidator
    {
        static Dictionary<EomTokenId, int> Bag(IList<EomTokenId> l)
        {
            var d = new Dictionary<EomTokenId, int>();
            foreach (var t in l) { int n; d.TryGetValue(t, out n); d[t] = n + 1; }
            return d;
        }

        public static bool SameMultiset(IList<EomTokenId> a, IList<EomTokenId> b)
        {
            if (a.Count != b.Count) return false;
            var da = Bag(a); var db = Bag(b);
            foreach (var kv in da) { int n; if (!db.TryGetValue(kv.Key, out n) || n != kv.Value) return false; }
            return true;
        }

        static bool Has(IList<EomTokenId> l, EomTokenId t) { return l.IndexOf(t) >= 0; }
        static int Count(IList<EomTokenId> l, EomTokenId t) { int n = 0; foreach (var x in l) if (x == t) n++; return n; }

        public static EomRowCheck Validate(EomEquationId id, IList<EomTokenId?> slots)
        {
            var def = EomEquationDefinition.Get(id);
            var r = new EomRowCheck();
            if (slots == null || slots.Count != def.SlotCount) { r.Verdict = EomRowVerdict.Incomplete; r.Message = "This row needs " + def.SlotCount + " blocks."; return r; }
            var tokens = new List<EomTokenId>();
            foreach (var s in slots)
            {
                if (!s.HasValue) { r.Verdict = EomRowVerdict.Incomplete; r.Message = "Fill every slot before checking. Each row uses " + def.SlotCount + " blocks."; return r; }
                tokens.Add(s.Value);
            }
            int eqCount = Count(tokens, EomTokenId.Equals);
            int eqPos = tokens.IndexOf(EomTokenId.Equals);
            if (eqCount != 1 || eqPos == 0 || eqPos == tokens.Count - 1)
            {
                r.Verdict = EomRowVerdict.MisplacedEquals;
                r.Message = "An equation has exactly one '=' with the quantity being found on its left.";
                return r;
            }
            var left = tokens.GetRange(0, eqPos);
            if (Has(left, EomTokenId.Plus)) { r.Verdict = EomRowVerdict.OperatorMisplaced; r.Message = "The left side is a single quantity \u2014 the one this equation finds. Move '+' to the right side."; return r; }
            var terms = new List<List<EomTokenId>>();
            var cur = new List<EomTokenId>();
            for (int i = eqPos + 1; i < tokens.Count; i++)
            {
                if (tokens[i] == EomTokenId.Plus) { terms.Add(cur); cur = new List<EomTokenId>(); }
                else cur.Add(tokens[i]);
            }
            terms.Add(cur);
            foreach (var t in terms)
                if (t.Count == 0) { r.Verdict = EomRowVerdict.OperatorMisplaced; r.Message = "A '+' must sit between two terms."; return r; }

            if (!SameMultiset(left, def.Left))
            {
                r.Verdict = EomRowVerdict.WrongLeftSide;
                r.Message = LeftHint(id, left);
                return r;
            }
            if (terms.Count != def.Terms.Length)
            {
                r.Verdict = EomRowVerdict.WrongTermCount;
                r.Message = "The right side of this equation is two terms joined by one '+'.";
                return r;
            }
            for (int k = 0; k < terms.Count; k++)
            {
                if (!SameMultiset(terms[k], def.Terms[k]))
                {
                    r.Verdict = EomRowVerdict.WrongTerm; r.TermIndex = k;
                    r.Message = TermHint(id, k, terms[k]);
                    return r;
                }
            }
            r.Verdict = EomRowVerdict.Correct;
            r.Canonical = true;
            for (int i = 0; i < tokens.Count; i++) if (tokens[i] != def.Canonical[i]) r.Canonical = false;
            r.Message = r.Canonical ? "Correct: " + def.Display + "." : "Correct \u2014 factor order inside a term can change. It is usually written " + def.Display + ".";
            return r;
        }

        static string LeftHint(EomEquationId id, List<EomTokenId> left)
        {
            switch (id)
            {
                case EomEquationId.VelocityTime: return "This equation finds the final velocity, so its left side is v.";
                case EomEquationId.DisplacementTime: return "This equation finds the displacement, so its left side is s.";
                default: return Has(left, EomTokenId.V) ? "In the no-time equation the velocities are squared: the left side is v\u00b2, not v." : "The no-time equation finds the final velocity squared, v\u00b2.";
            }
        }

        static string TermHint(EomEquationId id, int k, List<EomTokenId> term)
        {
            if (id == EomEquationId.DisplacementTime && k == 1)
            {
                if (Count(term, EomTokenId.T) >= 1 && !Has(term, EomTokenId.TSquared)) return "t\u00b2 means time multiplied by itself, not 2t or t. Use the t\u00b2 block in the acceleration term.";
                if (Has(term, EomTokenId.Two) && !Has(term, EomTokenId.Half)) return "The acceleration term is \u00bd\u00b7a\u00b7t\u00b2 \u2014 a half, not 2.";
                if (!Has(term, EomTokenId.Half)) return "The extra displacement from acceleration has a factor \u00bd (the average extra speed over the time).";
                return "The second term is the extra displacement caused by the acceleration: it combines \u00bd, a and t\u00b2.";
            }
            if (id == EomEquationId.DisplacementTime && k == 0) return "The first term is the displacement at the starting velocity: initial velocity times time.";
            if (id == EomEquationId.VelocityTime && k == 0) return "The first term is the starting (initial) velocity.";
            if (id == EomEquationId.VelocityTime && k == 1)
            {
                if (Has(term, EomTokenId.TSquared)) return "The change in velocity is a \u00d7 t \u2014 time is not squared here.";
                return "The second term is the change in velocity: acceleration multiplied by time.";
            }
            if (id == EomEquationId.VelocityDisplacement && k == 0) return Has(term, EomTokenId.U) ? "In the no-time equation the initial velocity is squared: u\u00b2." : "The first term is the initial velocity squared.";
            if (Has(term, EomTokenId.Half)) return "In the no-time equation the factor is 2, not \u00bd: 2\u00b7a\u00b7s.";
            if (Has(term, EomTokenId.T) || Has(term, EomTokenId.TSquared)) return "This equation does not use time at all: its second term is 2\u00b7a\u00b7s.";
            return "The second term links acceleration and displacement: 2, a and s multiplied together.";
        }
    }
}