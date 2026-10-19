using System.Collections.Generic;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Validated default content. First variant of each family is the canonical first attempt from the specification;
    /// later variants are equivalent retries. Every expected answer is computed from the typed numbers.
    /// </summary>
    public static class EomDefaultContent
    {
        const string Sq = "\u00b2";
        const string Minus = "\u2212";
        const string MS2 = " m/s\u00b2";

        static string FvText(double u, double a, double t, string who)
        {
            string start = u == 0 ? who + " starts from rest and accelerates" : who + " moving at " + u + " m/s accelerates";
            return start + " uniformly at " + a + MS2 + " for " + t + " s. What is the final velocity?";
        }

        public static List<EomProblemDefinition> EscapeProblems()
        {
            var fv = new EomProblemDefinition { family = EomProblemFamily.FinalVelocity, title = "Final velocity", concept = "v = u + at: velocity grows by a every second." };
            fv.variants.Add(EomProblemVariant.Make("E-FV-1", fv.family, EomQuantity.V, FvText(0, 2, 5, "A car"), u: 0, a: 2, t: 5));
            fv.variants.Add(EomProblemVariant.Make("E-FV-2", fv.family, EomQuantity.V, FvText(3, 2, 4, "A cyclist"), u: 3, a: 2, t: 4));
            fv.variants.Add(EomProblemVariant.Make("E-FV-3", fv.family, EomQuantity.V, FvText(2, 3, 4, "A cart"), u: 2, a: 3, t: 4));

            var za = new EomProblemDefinition { family = EomProblemFamily.ZeroAccelerationDisplacement, title = "Displacement", concept = "With a = 0, s = ut + \u00bdat\u00b2 reduces to s = ut." };
            za.variants.Add(EomProblemVariant.Make("E-ZA-1", za.family, EomQuantity.S, "A train moves in a straight line at 15 m/s for 4 s with zero acceleration. Taking forward as positive, what is its displacement?", u: 15, a: 0, t: 4));
            za.variants.Add(EomProblemVariant.Make("E-ZA-2", za.family, EomQuantity.S, "A bus moves in a straight line at 12 m/s for 5 s with zero acceleration. Taking forward as positive, what is its displacement?", u: 12, a: 0, t: 5));
            za.variants.Add(EomProblemVariant.Make("E-ZA-3", za.family, EomQuantity.S, "A boat moves in a straight line at 8 m/s for 6 s with zero acceleration. Taking forward as positive, what is its displacement?", u: 8, a: 0, t: 6));

            var up = new EomProblemDefinition { family = EomProblemFamily.UpwardMotion, title = "Upward motion", concept = "Velocity can reach zero while the acceleration stays " + Minus + "10 m/s\u00b2." };
            foreach (var d in new[] { new[] { 20.0, 2.0 }, new[] { 30.0, 2.0 }, new[] { 15.0, 1.0 } })
            {
                var p = EomProblemVariant.Make("E-UP-" + (up.variants.Count + 1), up.family, EomQuantity.V,
                    "Positive is upward. A ball is thrown up at +" + d[0] + " m/s with a constant acceleration of " + Minus + "10" + MS2 + ". What is its velocity after " + d[1] + " s?",
                    u: d[0], a: -10, t: d[1]);
                p.positiveDirection = "upward";
                up.variants.Add(p);
            }
            foreach (var p in fv.variants) p.forwardContinues = true;
            foreach (var p in za.variants) p.forwardContinues = true;
            return new List<EomProblemDefinition> { fv, za, up };
        }

        public static List<EomProblemDefinition> GalleryProblems()
        {
            var gv = new EomProblemDefinition { family = EomProblemFamily.GalleryVelocity, title = "Find v from u, a, t", concept = "v = u + at uses u, a and t to find v." };
            foreach (var d in new[] { new[] { 10.0, 3, 5 }, new[] { 2.0, 4, 3 }, new[] { 5.0, 2, 6 } })
                gv.variants.Add(EomProblemVariant.Make("G-V-" + (gv.variants.Count + 1), gv.family, EomQuantity.V,
                    "u = " + d[0] + " m/s, a = " + d[1] + MS2 + ", t = " + d[2] + " s. Find v.", u: d[0], a: d[1], t: d[2]));

            var gd = new EomProblemDefinition { family = EomProblemFamily.GalleryDisplacement, title = "Find s from u, a, t", concept = "s = ut + \u00bdat\u00b2 uses u, a and t to find s." };
            foreach (var d in new[] { new[] { 4.0, 2, 3 }, new[] { 0.0, 4, 5 }, new[] { 2.0, 2, 4 } })
                gd.variants.Add(EomProblemVariant.Make("G-D-" + (gd.variants.Count + 1), gd.family, EomQuantity.S,
                    "u = " + d[0] + " m/s, a = " + d[1] + MS2 + ", t = " + d[2] + " s. Find s.", u: d[0], a: d[1], t: d[2]));

            var gn = new EomProblemDefinition { family = EomProblemFamily.GalleryNoTimeVelocity, title = "Find v without time", concept = "v\u00b2 = u\u00b2 + 2as finds v when the time is not given." };
            foreach (var d in new[] { new[] { 6.0, 2, 16 }, new[] { 4.0, 3, 8 }, new[] { 0.0, 2, 25 } })
            {
                var p = EomProblemVariant.Make("G-N-" + (gn.variants.Count + 1), gn.family, EomQuantity.V,
                    "u = " + d[0] + " m/s, a = " + d[1] + MS2 + ", s = " + d[2] + " m, moving forward the whole time. Find v without using time.", u: d[0], a: d[1], s: d[2]);
                p.forwardContinues = true;
                gn.variants.Add(p);
            }
            foreach (var p in gv.variants) p.forwardContinues = true;
            foreach (var p in gd.variants) p.forwardContinues = true;
            return new List<EomProblemDefinition> { gv, gd, gn };
        }

        static EomQuestionDefinition Q(string id, EomEquationId fam, string prompt, string explanation, params string[] choices)
        {
            return new EomQuestionDefinition { id = id, family = fam, prompt = prompt, choices = choices, correctIndex = 0, explanation = explanation };
        }

        public static List<EomQuestionDefinition> Questions()
        {
            string eq3 = "v" + Sq + " = u" + Sq + " + 2as";
            string eq1 = "v = u + at";
            string eq2 = "s = ut + \u00bdat" + Sq;
            string wrong = "v = u + 2as";
            return new List<EomQuestionDefinition>
            {
                Q("Q-V-1", EomEquationId.VelocityTime, "u = 3 m/s, a = 2" + MS2 + ", t = 4 s. Find v.", "v = 3 + (2)(4) = 11 m/s", "11 m/s", "24 m/s", "8 m/s", "9 m/s"),
                Q("Q-V-2", EomEquationId.VelocityTime, "u = 2 m/s, a = 3" + MS2 + ", t = 5 s. Find v.", "v = 2 + (3)(5) = 17 m/s", "17 m/s", "30 m/s", "15 m/s", "10 m/s"),
                Q("Q-V-3", EomEquationId.VelocityTime, "u = 5 m/s, a = 2" + MS2 + ", t = 3 s. Find v.", "v = 5 + (2)(3) = 11 m/s", "11 m/s", "30 m/s", "6 m/s", "10 m/s"),
                Q("Q-D-1", EomEquationId.DisplacementTime, "u = 2 m/s, a = 2" + MS2 + ", t = 3 s. Find s.", "s = (2)(3) + \u00bd(2)(3)" + Sq + " = 6 + 9 = 15 m", "15 m", "24 m", "9 m", "6 m"),
                Q("Q-D-2", EomEquationId.DisplacementTime, "u = 3 m/s, a = 2" + MS2 + ", t = 2 s. Find s.", "s = (3)(2) + \u00bd(2)(2)" + Sq + " = 6 + 4 = 10 m", "10 m", "14 m", "4 m", "6 m"),
                Q("Q-D-3", EomEquationId.DisplacementTime, "u = 1 m/s, a = 4" + MS2 + ", t = 2 s. Find s.", "s = (1)(2) + \u00bd(4)(2)" + Sq + " = 2 + 8 = 10 m", "10 m", "18 m", "8 m", "2 m"),
                Q("Q-N-1", EomEquationId.VelocityDisplacement, "u = 6 m/s, a = 2" + MS2 + ", s = 16 m, moving forward the whole time. Which equation finds v without time?", "v" + Sq + " = 36 + 64 = 100, so v = +10 m/s", eq3, eq1, eq2, wrong),
                Q("Q-N-2", EomEquationId.VelocityDisplacement, "u = 4 m/s, a = 3" + MS2 + ", s = 8 m, moving forward the whole time. Which equation finds v without time?", "v" + Sq + " = 16 + 48 = 64, so v = +8 m/s", eq3, eq1, eq2, wrong),
                Q("Q-N-3", EomEquationId.VelocityDisplacement, "u = 0 m/s, a = 2" + MS2 + ", s = 25 m, moving forward the whole time. Which equation finds v without time?", "v" + Sq + " = 0 + 100 = 100, so v = +10 m/s", eq3, eq1, eq2, wrong),
            };
        }
    }
}