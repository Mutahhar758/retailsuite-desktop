using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using ERP.UI.Controls;
using ERP.UI.Keyboard;

namespace ERP.UI.Theme
{
    /// <summary>
    /// Recursively modernizes any existing WinForms Form (all 57 ERP forms) with .NET 10
    /// flat surfaces, modern DataGridViews, semantic buttons, double buffering, and optional shortcut bar.
    /// Respects Tag == "no-theme" to preserve intentional custom styling (e.g., TouchPOS color tiles).
    /// </summary>
    public static class UiStyler
    {
        private static readonly PropertyInfo DoubleBufferedProp =
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);

        public static void Apply(Form form, bool showShortcutBar = false)
        {
            if (form == null || form.IsDisposed) return;

            form.SuspendLayout();
            try
            {
                EnableDoubleBuffering(form);

                if (!IsOptedOut(form))
                {
                    form.BackColor = AppTheme.CanvasBg;
                    form.ForeColor = AppTheme.TextPrimary;
                }

                ApplyRecursive(form.Controls);
                FastEntryManager.AttachFocusUx(form);

                if (showShortcutBar && !HasShortcutBar(form))
                {
                    var bar = new ShortcutHintBar();
                    form.Controls.Add(bar);
                }
            }
            finally
            {
                form.ResumeLayout(true);
            }
        }

        public static void EnableDoubleBuffering(Control control)
        {
            if (control == null) return;
            // Only enable DoubleBuffered on safe managed containers/grids; never on native Win32
            // compound controls (ComboBox, DateTimePicker, TextBox, TabControl) which can throw Win32Exception(1400).
            bool isSafe = control is Form ||
                          control is DataGridView ||
                          control is Panel ||
                          control is ListView ||
                          control is SplitContainer;
            if (!isSafe) return;

            try
            {
                DoubleBufferedProp?.SetValue(control, true, null);
            }
            catch { }
        }

        private static void ApplyRecursive(Control.ControlCollection controls)
        {
            foreach (Control c in controls)
            {
                if (c == null || IsOptedOut(c)) continue;

                EnableDoubleBuffering(c);

                if (c is DataGridView dgv)
                {
                    StyleDataGridView(dgv);
                }
                else if (c is Button btn)
                {
                    StyleButton(btn);
                }
                else if (c is TextBoxBase tb)
                {
                    StyleTextBox(tb);
                }
                else if (c is ComboBox cmb)
                {
                    StyleComboBox(cmb);
                }
                else if (c is GroupBox gb)
                {
                    gb.ForeColor = AppTheme.TextPrimary;
                    gb.BackColor = Color.Transparent;
                }
                else if (c is TabControl tc)
                {
                    foreach (TabPage page in tc.TabPages)
                    {
                        page.AutoScroll = true;
                        if (!IsOptedOut(page))
                        {
                            page.BackColor = AppTheme.CanvasBg;
                            page.ForeColor = AppTheme.TextPrimary;
                        }
                    }
                }
                else if (c is Panel pnl)
                {
                    if (IsDefaultSystemColor(pnl.BackColor))
                    {
                        pnl.BackColor = AppTheme.SurfaceBg;
                    }
                }
                else if (c is Label lbl)
                {
                    if (IsDefaultSystemColor(lbl.ForeColor) || lbl.ForeColor == Color.Black)
                    {
                        lbl.ForeColor = AppTheme.TextPrimary;
                    }
                }
                else if (c is CheckBox chk)
                {
                    chk.ForeColor = AppTheme.TextPrimary;
                }
                else if (c is RadioButton rdo)
                {
                    rdo.ForeColor = AppTheme.TextPrimary;
                }

                if (c.HasChildren)
                {
                    ApplyRecursive(c.Controls);
                }
            }
        }

        public static void StyleDataGridView(DataGridView dgv)
        {
            EnableDoubleBuffering(dgv);

            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.BackgroundColor = AppTheme.GridRowBg;
            dgv.GridColor = AppTheme.GridLineColor;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgv.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

            dgv.ColumnHeadersDefaultCellStyle.BackColor = AppTheme.GridHeaderBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = AppTheme.GridHeaderFg;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppTheme.GridHeaderBg;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = AppTheme.GridHeaderFg;
            dgv.ColumnHeadersDefaultCellStyle.Font = AppTheme.SmallBoldFont;
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
            if (dgv.ColumnHeadersHeight < 32)
            {
                dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
                dgv.ColumnHeadersHeight = 34;
            }

            dgv.DefaultCellStyle.BackColor = AppTheme.GridRowBg;
            dgv.DefaultCellStyle.ForeColor = AppTheme.TextPrimary;
            dgv.DefaultCellStyle.SelectionBackColor = AppTheme.GridSelectionBg;
            dgv.DefaultCellStyle.SelectionForeColor = AppTheme.GridSelectionFg;
            dgv.DefaultCellStyle.Font = AppTheme.BodyFont;
            dgv.DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);

            dgv.AlternatingRowsDefaultCellStyle.BackColor = AppTheme.GridAltRowBg;
            dgv.AlternatingRowsDefaultCellStyle.ForeColor = AppTheme.TextPrimary;

            if (dgv.RowTemplate != null && dgv.RowTemplate.Height < 28)
            {
                dgv.RowTemplate.Height = 29;
            }
        }

        public static void StyleButton(Button btn)
        {
            // Keep custom-colored buttons (like TouchPOS colored tiles) untouched if they have an explicit vivid color
            bool hasCustomBack = !IsDefaultSystemColor(btn.BackColor) &&
                                 btn.BackColor != Color.White &&
                                 btn.BackColor != Color.WhiteSmoke &&
                                 btn.BackColor != Color.Gainsboro;

            btn.FlatStyle = FlatStyle.Flat;
            btn.Cursor = Cursors.Hand;

            if (hasCustomBack)
            {
                btn.FlatAppearance.BorderSize = 0;
                return;
            }

            string key = ((btn.Name ?? "") + " " + (btn.Text ?? "")).ToLowerInvariant();
            if (key.Contains("save") || key.Contains("submit") || key.Contains("post") || key.Contains("ok") || key.Contains("login"))
            {
                btn.BackColor = AppTheme.Primary;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = AppTheme.PrimaryHover;
            }
            else if (key.Contains("delete") || key.Contains("remove") || key.Contains("void"))
            {
                btn.BackColor = AppTheme.Danger;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderSize = 0;
            }
            else if (key.Contains("print") || key.Contains("preview") || key.Contains("export"))
            {
                btn.BackColor = AppTheme.Success;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderSize = 0;
            }
            else
            {
                btn.BackColor = AppTheme.SubtleSurfaceBg;
                btn.ForeColor = AppTheme.TextPrimary;
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = AppTheme.InputBorderColor;
            }
        }

        private static void StyleTextBox(TextBoxBase tb)
        {
            tb.BackColor = tb.ReadOnly ? AppTheme.InputReadOnlyBg : AppTheme.InputBg;
            tb.ForeColor = AppTheme.TextPrimary;
            if (tb.BorderStyle == BorderStyle.Fixed3D)
            {
                tb.BorderStyle = BorderStyle.FixedSingle;
            }
        }

        private static void StyleComboBox(ComboBox cmb)
        {
            cmb.BackColor = AppTheme.InputBg;
            cmb.ForeColor = AppTheme.TextPrimary;
        }

        private static bool IsOptedOut(Control c) =>
            c.Tag != null && string.Equals(c.Tag.ToString(), "no-theme", StringComparison.OrdinalIgnoreCase);

        private static bool HasShortcutBar(Form form)
        {
            foreach (Control c in form.Controls)
                if (c is ShortcutHintBar) return true;
            return false;
        }

        private static bool IsDefaultSystemColor(Color c)
        {
            return c.IsSystemColor || c == Color.Empty || c == Color.Transparent ||
                   c == SystemColors.Control || c == SystemColors.Window || c == SystemColors.ControlText;
        }
    }
}
