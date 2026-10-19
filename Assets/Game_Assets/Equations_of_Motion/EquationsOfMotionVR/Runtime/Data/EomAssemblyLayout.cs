using System;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// A Level 1 board setup: which equation each board row holds and which tray cell each inventory block starts in.
    /// Retries pick a different layout so positions and row order change while the equations stay identical.
    /// </summary>
    [Serializable]
    public sealed class EomAssemblyLayout
    {
        public int layoutId;
        public int[] rowOrder = { 0, 1, 2 };
        public int[] trayCellOfBlock = new int[EomTokenInventory.TotalBlocks];
        public bool showLegend;

        public static EomAssemblyLayout Generate(int layoutId, int seed)
        {
            var rng = new Random(unchecked(seed * 7919 + layoutId * 104729 + 17));
            var l = new EomAssemblyLayout { layoutId = layoutId, showLegend = layoutId > 0 };
            int rot = ((layoutId % 3) + 3) % 3;
            for (int i = 0; i < 3; i++) l.rowOrder[i] = (i + rot) % 3;
            var cells = new int[EomTokenInventory.TotalBlocks];
            for (int i = 0; i < cells.Length; i++) cells[i] = i;
            for (int i = cells.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); int tmp = cells[i]; cells[i] = cells[j]; cells[j] = tmp; }
            l.trayCellOfBlock = cells;
            return l;
        }

        /// <summary>Board row that shows the given equation.</summary>
        public int RowOf(EomEquationId id) { return Array.IndexOf(rowOrder, (int)id); }
    }
}