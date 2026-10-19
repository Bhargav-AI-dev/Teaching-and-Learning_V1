using System;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Shuffles which equation sits on which target. A new arrangement always differs from the previous one.</summary>
    public static class EomGalleryTargetLayout
    {
        public static int[] Arrange(int seed, int draw, int[] previous)
        {
            var rng = new Random(unchecked(seed * 92821 + draw * 68917 + 7));
            for (int attempt = 0; attempt < 20; attempt++)
            {
                var a = new[] { 0, 1, 2 };
                for (int i = a.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = a[i]; a[i] = a[j]; a[j] = t; }
                if (previous == null || !Same(a, previous)) return a;
            }
            return new[] { previous[1], previous[2], previous[0] };
        }

        public static bool Same(int[] a, int[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}