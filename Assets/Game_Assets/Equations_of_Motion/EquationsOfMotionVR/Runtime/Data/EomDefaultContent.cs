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

        static EomProblemVariant P(string id, EomProblemFamily f, double u, double a, double t, double s = 0, string who = "")
        {
            return EomProblemText.Make(id, f, u, a, t, s, who);
        }

        public static List<EomProblemDefinition> EscapeProblems()
        {
            var fv = new EomProblemDefinition { family = EomProblemFamily.FinalVelocity, title = "Final velocity", concept = "v = u + at: velocity grows by a every second." };
            fv.variants.Add(P("E-FV-1", fv.family, 0, 2, 5, who: "A car"));
            fv.variants.Add(P("E-FV-2", fv.family, 3, 2, 4, who: "A cyclist"));
            fv.variants.Add(P("E-FV-3", fv.family, 2, 3, 4, who: "A cart"));

            var za = new EomProblemDefinition { family = EomProblemFamily.ZeroAccelerationDisplacement, title = "Displacement", concept = "With a = 0, s = ut + \u00bdat\u00b2 reduces to s = ut." };
            za.variants.Add(P("E-ZA-1", za.family, 15, 0, 4, who: "A train"));
            za.variants.Add(P("E-ZA-2", za.family, 12, 0, 5, who: "A bus"));
            za.variants.Add(P("E-ZA-3", za.family, 8, 0, 6, who: "A boat"));

            var up = new EomProblemDefinition { family = EomProblemFamily.UpwardMotion, title = "Upward motion", concept = "Velocity can reach zero while the acceleration stays " + Minus + "10 m/s\u00b2." };
            up.variants.Add(P("E-UP-1", up.family, 20, -10, 2));
            up.variants.Add(P("E-UP-2", up.family, 30, -10, 2));
            up.variants.Add(P("E-UP-3", up.family, 15, -10, 1));
            return new List<EomProblemDefinition> { fv, za, up };
        }

        public static List<EomProblemDefinition> GalleryProblems()
        {
            var gv = new EomProblemDefinition { family = EomProblemFamily.GalleryVelocity, title = "Find v from u, a, t", concept = "v = u + at uses u, a and t to find v." };
            gv.variants.Add(P("G-V-1", gv.family, 10, 3, 5));
            gv.variants.Add(P("G-V-2", gv.family, 2, 4, 3));
            gv.variants.Add(P("G-V-3", gv.family, 5, 2, 6));

            var gd = new EomProblemDefinition { family = EomProblemFamily.GalleryDisplacement, title = "Find s from u, a, t", concept = "s = ut + \u00bdat\u00b2 uses u, a and t to find s." };
            gd.variants.Add(P("G-D-1", gd.family, 4, 2, 3));
            gd.variants.Add(P("G-D-2", gd.family, 0, 4, 5));
            gd.variants.Add(P("G-D-3", gd.family, 2, 2, 4));

            var gn = new EomProblemDefinition { family = EomProblemFamily.GalleryNoTimeVelocity, title = "Find v without time", concept = "v\u00b2 = u\u00b2 + 2as finds v when the time is not given." };
            gn.variants.Add(P("G-N-1", gn.family, 6, 2, 0, 16));
            gn.variants.Add(P("G-N-2", gn.family, 4, 3, 0, 8));
            gn.variants.Add(P("G-N-3", gn.family, 0, 2, 0, 25));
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