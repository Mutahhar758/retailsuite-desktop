using System;
using System.Windows.Forms;

namespace ERP.UI.Keyboard
{
    /// <summary>
    /// Standardized Enter / Shift+Enter cell navigator for DataGridView data-entry grids.
    /// Automatically skips hidden and read-only columns, advances to the next row at row end,
    /// and exits the grid to the next footer/save control when Enter is pressed on an empty new row.
    /// </summary>
    public static class FastGridNavigator
    {
        public static bool HandleEnter(DataGridView dgv, bool moveBackward = false)
        {
            if (dgv == null || dgv.IsDisposed || dgv.ReadOnly || dgv.CurrentCell == null)
                return false;

            try
            {
                if (dgv.IsCurrentCellInEditMode)
                    dgv.EndEdit();

                int rowIdx = dgv.CurrentCell.RowIndex;
                int colIdx = dgv.CurrentCell.ColumnIndex;

                // Fast exit-to-totals: if pressing forward Enter on an empty new row's first editable cell, jump out of grid
                if (!moveBackward && dgv.AllowUserToAddRows && rowIdx == dgv.NewRowIndex && IsRowEmpty(dgv.Rows[rowIdx]))
                {
                    var host = dgv.FindForm();
                    if (host != null)
                    {
                        host.SelectNextControl(dgv, true, true, true, false);
                        return true;
                    }
                }

                if (moveBackward)
                {
                    return MovePreviousEditableCell(dgv, rowIdx, colIdx);
                }

                return MoveNextEditableCell(dgv, rowIdx, colIdx);
            }
            catch
            {
                return false;
            }
        }

        private static bool MoveNextEditableCell(DataGridView dgv, int rowIdx, int colIdx)
        {
            for (int c = colIdx + 1; c < dgv.Columns.Count; c++)
            {
                if (IsEditableColumn(dgv.Columns[c]))
                {
                    dgv.CurrentCell = dgv[c, rowIdx];
                    return true;
                }
            }

            // Wrap to first editable column of next row
            int nextRow = rowIdx + 1;
            if (nextRow < dgv.Rows.Count)
            {
                int firstCol = FindFirstEditableColumn(dgv);
                if (firstCol >= 0)
                {
                    dgv.CurrentCell = dgv[firstCol, nextRow];
                    return true;
                }
            }

            // End of grid: advance focus to next control on form
            var host = dgv.FindForm();
            if (host != null)
            {
                host.SelectNextControl(dgv, true, true, true, false);
                return true;
            }

            return false;
        }

        private static bool MovePreviousEditableCell(DataGridView dgv, int rowIdx, int colIdx)
        {
            for (int c = colIdx - 1; c >= 0; c--)
            {
                if (IsEditableColumn(dgv.Columns[c]))
                {
                    dgv.CurrentCell = dgv[c, rowIdx];
                    return true;
                }
            }

            int prevRow = rowIdx - 1;
            if (prevRow >= 0)
            {
                int lastCol = FindLastEditableColumn(dgv);
                if (lastCol >= 0)
                {
                    dgv.CurrentCell = dgv[lastCol, prevRow];
                    return true;
                }
            }

            return false;
        }

        private static bool IsEditableColumn(DataGridViewColumn col) =>
            col != null && col.Visible && !col.ReadOnly && !(col is DataGridViewButtonColumn);

        private static int FindFirstEditableColumn(DataGridView dgv)
        {
            for (int c = 0; c < dgv.Columns.Count; c++)
                if (IsEditableColumn(dgv.Columns[c])) return c;
            return -1;
        }

        private static int FindLastEditableColumn(DataGridView dgv)
        {
            for (int c = dgv.Columns.Count - 1; c >= 0; c--)
                if (IsEditableColumn(dgv.Columns[c])) return c;
            return -1;
        }

        private static bool IsRowEmpty(DataGridViewRow row)
        {
            if (row == null) return true;
            foreach (DataGridViewCell cell in row.Cells)
            {
                if (cell.Value != null && !string.IsNullOrWhiteSpace(cell.Value.ToString()))
                    return false;
            }
            return true;
        }
    }
}
