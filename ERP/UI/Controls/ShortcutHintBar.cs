using System;
using System.Drawing;
using System.Windows.Forms;
using ERP.UI.Theme;

namespace ERP.UI.Controls
{
    /// <summary>
    /// Compact 26px keyboard shortcut hint bar docked at the bottom of data-entry forms.
    /// </summary>
    public class ShortcutHintBar : Panel
    {
        private readonly Label _lblHints;

        public ShortcutHintBar(string customHints = null)
        {
            Dock = DockStyle.Bottom;
            Height = 26;
            Padding = new Padding(10, 0, 10, 0);
            Tag = "no-theme";

            _lblHints = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = AppTheme.SmallFont,
                Text = string.IsNullOrWhiteSpace(customHints)
                    ? "Enter: Next Field   |   Shift+Enter: Previous   |   Ctrl+S: Save   |   Ctrl+N: New   |   Ctrl+P: Print   |   Ctrl+K: Quick Launch   |   Ctrl+W: Close Tab"
                    : customHints,
                Tag = "no-theme"
            };

            Controls.Add(_lblHints);
            ApplyThemeColors();
            AppTheme.ThemeChanged += OnThemeChanged;
        }

        public void SetHints(string hints)
        {
            if (!string.IsNullOrWhiteSpace(hints))
                _lblHints.Text = hints;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed) ApplyThemeColors();
        }

        private void ApplyThemeColors()
        {
            BackColor = AppTheme.SubtleSurfaceBg;
            _lblHints.ForeColor = AppTheme.TextSecondary;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(AppTheme.BorderColor, 1))
            {
                e.Graphics.DrawLine(pen, 0, 0, Width, 0);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                AppTheme.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
