using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ERP.UI.Theme;

namespace ERP.UI.Shell
{
    /// <summary>
    /// Ctrl+K Quick-Launch Command Palette for instant keyboard-only navigation across all permitted forms & reports.
    /// </summary>
    public class CommandPaletteDialog : Form
    {
        private readonly List<NavEntry> _allEntries;
        private readonly TextBox _txtSearch;
        private readonly ListBox _lstResults;
        private List<NavEntry> _filtered = new List<NavEntry>();

        public NavEntry SelectedEntry { get; private set; }

        public CommandPaletteDialog(IEnumerable<NavEntry> entries)
        {
            _allEntries = entries?.ToList() ?? new List<NavEntry>();

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(560, 400);
            BackColor = AppTheme.SurfaceBg;
            KeyPreview = true;
            ShowInTaskbar = false;
            Padding = new Padding(12);

            var lblHeader = new Label
            {
                Text = "Quick Launch  (Type to search, ↑/↓ to select, Enter to open, Esc to close)",
                Dock = DockStyle.Top,
                Height = 24,
                Font = AppTheme.SmallBoldFont,
                ForeColor = AppTheme.TextSecondary
            };

            _txtSearch = new TextBox
            {
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 12f, FontStyle.Regular),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = AppTheme.InputFocusBg,
                ForeColor = AppTheme.TextPrimary,
                Margin = new Padding(0, 6, 0, 8)
            };
            _txtSearch.TextChanged += (s, e) => RefreshList();
            _txtSearch.KeyDown += HandleSearchKeyDown;

            _lstResults = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = AppTheme.SurfaceBg,
                ForeColor = AppTheme.TextPrimary,
                Font = AppTheme.BodyFont,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 36,
                IntegralHeight = false
            };
            _lstResults.DrawItem += DrawResultItem;
            _lstResults.DoubleClick += (s, e) => ConfirmSelection();
            _lstResults.KeyDown += HandleSearchKeyDown;

            var spacer = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent };

            Controls.Add(_lstResults);
            Controls.Add(spacer);
            Controls.Add(_txtSearch);
            Controls.Add(lblHeader);

            Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Primary, 2))
                    e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
            };

            Deactivate += (s, e) =>
            {
                if (DialogResult == DialogResult.None)
                    DialogResult = DialogResult.Cancel;
            };

            RefreshList();
            Shown += (s, e) => _txtSearch.Focus();
        }

        private void RefreshList()
        {
            string query = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(query))
            {
                _filtered = _allEntries.Take(40).ToList();
            }
            else
            {
                var terms = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                _filtered = _allEntries
                    .Where(e => terms.All(t => e.Keywords.Contains(t)))
                    .OrderByDescending(e => e.Title.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                    .ThenBy(e => e.Title.Length)
                    .Take(40)
                    .ToList();
            }

            _lstResults.BeginUpdate();
            _lstResults.Items.Clear();
            foreach (var item in _filtered)
                _lstResults.Items.Add(item);
            if (_lstResults.Items.Count > 0)
                _lstResults.SelectedIndex = 0;
            _lstResults.EndUpdate();
        }

        private void HandleSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Down)
            {
                e.Handled = true;
                if (_lstResults.Items.Count > 0)
                    _lstResults.SelectedIndex = Math.Min(_lstResults.Items.Count - 1, _lstResults.SelectedIndex + 1);
            }
            else if (e.KeyCode == Keys.Up)
            {
                e.Handled = true;
                if (_lstResults.Items.Count > 0)
                    _lstResults.SelectedIndex = Math.Max(0, _lstResults.SelectedIndex - 1);
            }
            else if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ConfirmSelection();
            }
        }

        private void ConfirmSelection()
        {
            if (_lstResults.SelectedIndex >= 0 && _lstResults.SelectedIndex < _filtered.Count)
            {
                SelectedEntry = _filtered[_lstResults.SelectedIndex];
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void DrawResultItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _filtered.Count) return;
            var item = _filtered[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            using (var bg = new SolidBrush(selected ? AppTheme.GridSelectionBg : AppTheme.SurfaceBg))
                e.Graphics.FillRectangle(bg, e.Bounds);

            var titleRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 4, e.Bounds.Width - 150, 18);
            var groupRect = new Rectangle(e.Bounds.Right - 140, e.Bounds.Y + 9, 130, 18);
            var pathRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 20, e.Bounds.Width - 150, 14);

            TextRenderer.DrawText(e.Graphics, item.Title, AppTheme.BoldFont, titleRect,
                selected ? AppTheme.GridSelectionFg : AppTheme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, item.Path, AppTheme.SmallFont, pathRect,
                AppTheme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, item.Group, AppTheme.SmallBoldFont, groupRect,
                selected ? AppTheme.Primary : AppTheme.TextMuted, TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
        }
    }
}
