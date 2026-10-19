using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Applies an <see cref="EomAssemblyLayout"/>: equation per board row and the tray cell of each of the 21 blocks.</summary>
    public sealed class EomAssemblyLayoutSpawner : MonoBehaviour
    {
        public Transform tray;
        public int columns = 7;
        public float cellX = 0.2f;
        public float cellZ = 0.15f;
        public float blockLift = 0.05f;
        public EomEquationRow[] rows = new EomEquationRow[3];
        public EomSymbolBlock[] blocks = new EomSymbolBlock[0];

        public Vector3 CellLocal(int cell)
        {
            int rowsCount = Mathf.CeilToInt(EomTokenInventory.TotalBlocks / (float)columns);
            int r = cell / columns, c = cell % columns;
            float x = (c - (columns - 1) * 0.5f) * cellX;
            float z = ((rowsCount - 1) * 0.5f - r) * cellZ;
            return new Vector3(x, blockLift, z);
        }

        public Vector3 CellWorld(int cell) { return tray != null ? tray.TransformPoint(CellLocal(cell)) : CellLocal(cell); }

        public void Apply(EomAssemblyLayout layout)
        {
            foreach (var row in rows) if (row != null) row.ClearToHome();
            for (int r = 0; r < rows.Length; r++) if (rows[r] != null) rows[r].Configure((EomEquationId)layout.rowOrder[r]);
            var rot = tray != null ? tray.rotation : Quaternion.identity;
            for (int i = 0; i < blocks.Length; i++)
            {
                var b = blocks[i];
                if (b == null) continue;
                b.SetLocked(false);
                int cell = i < layout.trayCellOfBlock.Length ? layout.trayCellOfBlock[i] : i;
                b.SetHome(CellWorld(cell), rot);
                b.ReturnHome(true);
            }
        }
    }
}