namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// One equation: display text, canonical token sequence, the quantities it relates and its structure
    /// (left factor group, then right-hand additive terms, each a multiset of factors).
    /// </summary>
    public sealed class EomEquationDefinition
    {
        public readonly EomEquationId Id;
        public readonly string Display;
        public readonly string Meaning;
        public readonly EomTokenId[] Canonical;
        public readonly EomQuantity[] Uses;
        public readonly EomTokenId[] Left;
        public readonly EomTokenId[][] Terms;

        EomEquationDefinition(EomEquationId id, string display, string meaning, EomTokenId[] canonical, EomQuantity[] uses, EomTokenId[] left, EomTokenId[][] terms)
        {
            Id = id; Display = display; Meaning = meaning; Canonical = canonical; Uses = uses; Left = left; Terms = terms;
        }

        public int SlotCount { get { return Canonical.Length; } }

        public static readonly EomEquationDefinition VelocityTime = new EomEquationDefinition(
            EomEquationId.VelocityTime, "v = u + at", "final velocity = initial velocity + change in velocity (acceleration \u00d7 time)",
            new[] { EomTokenId.V, EomTokenId.Equals, EomTokenId.U, EomTokenId.Plus, EomTokenId.A, EomTokenId.T },
            new[] { EomQuantity.V, EomQuantity.U, EomQuantity.A, EomQuantity.T },
            new[] { EomTokenId.V },
            new[] { new[] { EomTokenId.U }, new[] { EomTokenId.A, EomTokenId.T } });

        public static readonly EomEquationDefinition DisplacementTime = new EomEquationDefinition(
            EomEquationId.DisplacementTime, "s = ut + \u00bdat\u00b2", "displacement = distance at the starting velocity + extra displacement from acceleration",
            new[] { EomTokenId.S, EomTokenId.Equals, EomTokenId.U, EomTokenId.T, EomTokenId.Plus, EomTokenId.Half, EomTokenId.A, EomTokenId.TSquared },
            new[] { EomQuantity.S, EomQuantity.U, EomQuantity.A, EomQuantity.T },
            new[] { EomTokenId.S },
            new[] { new[] { EomTokenId.U, EomTokenId.T }, new[] { EomTokenId.Half, EomTokenId.A, EomTokenId.TSquared } });

        public static readonly EomEquationDefinition VelocityDisplacement = new EomEquationDefinition(
            EomEquationId.VelocityDisplacement, "v\u00b2 = u\u00b2 + 2as", "links velocities and displacement without using time",
            new[] { EomTokenId.VSquared, EomTokenId.Equals, EomTokenId.USquared, EomTokenId.Plus, EomTokenId.Two, EomTokenId.A, EomTokenId.S },
            new[] { EomQuantity.V, EomQuantity.U, EomQuantity.A, EomQuantity.S },
            new[] { EomTokenId.VSquared },
            new[] { new[] { EomTokenId.USquared }, new[] { EomTokenId.Two, EomTokenId.A, EomTokenId.S } });

        public static readonly EomEquationDefinition[] All = { VelocityTime, DisplacementTime, VelocityDisplacement };

        public static EomEquationDefinition Get(EomEquationId id) { return All[(int)id]; }

        public bool UsesQuantity(EomQuantity q) { return System.Array.IndexOf(Uses, q) >= 0; }

        public const string Condition = "These equations apply to straight-line motion with constant acceleration.";
    }
}