using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ERP.UI.Theme;

namespace ERP.UI.Shell
{
    /// <summary>
    /// Modern Home Dashboard tab with company identity, quick-launch cards, and keyboard shortcut guide.
    /// </summary>
    public class HomeDashboardControl : Panel
    {
        private readonly Label _lblCompany;
        private readonly Label _lblSubtitle;
        private readonly PictureBox _picLogo;
        private readonly FlowLayoutPanel _quickActionsPanel;
        private readonly Label _lblShortcuts;

        public event Action OpenCommandPaletteRequested;

        public HomeDashboardControl()
        {
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(32, 28, 32, 28);
            Tag = "no-theme";
            UiStyler.EnableDoubleBuffering(this);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Color.Transparent,
                Tag = "no-theme"
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            // Header Card
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 112,
                Padding = new Padding(20, 16, 20, 16),
                Margin = new Padding(0, 0, 0, 20),
                Tag = "no-theme"
            };

            _picLogo = new PictureBox
            {
                Dock = DockStyle.Left,
                Width = 96,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Tag = "no-theme"
            };

            var titleStack = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 8, 12, 4),
                BackColor = Color.Transparent,
                Tag = "no-theme"
            };

            _lblCompany = new Label
            {
                Text = !string.IsNullOrWhiteSpace(CompanyInfo.CompanyName) ? CompanyInfo.CompanyName : "RetailSuite ERP",
                Dock = DockStyle.Top,
                Height = 36,
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                Tag = "no-theme"
            };

            _lblSubtitle = new Label
            {
                Text = "Press Ctrl+K anytime to jump straight to any voucher, master screen, or report.",
                Dock = DockStyle.Top,
                Height = 24,
                Font = AppTheme.BodyFont,
                Tag = "no-theme"
            };

            titleStack.Controls.Add(_lblSubtitle);
            titleStack.Controls.Add(_lblCompany);

            var btnQuickLaunch = new Button
            {
                Text = "Quick Launch  (Ctrl+K)",
                Dock = DockStyle.Right,
                Width = 190,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = AppTheme.Primary,
                ForeColor = Color.White,
                Font = AppTheme.BoldFont,
                Cursor = Cursors.Hand,
                TabStop = false,
                Tag = "no-theme"
            };
            btnQuickLaunch.FlatAppearance.BorderSize = 0;
            btnQuickLaunch.Click += (s, e) => OpenCommandPaletteRequested?.Invoke();

            var btnWrap = new Panel { Dock = DockStyle.Right, Width = 196, Padding = new Padding(6, 20, 0, 20), BackColor = Color.Transparent, Tag = "no-theme" };
            btnWrap.Controls.Add(btnQuickLaunch);

            headerPanel.Controls.Add(titleStack);
            headerPanel.Controls.Add(_picLogo);
            headerPanel.Controls.Add(btnWrap);

            // Quick Actions Section
            var lblQuickTitle = new Label
            {
                Text = "Quick Actions",
                AutoSize = true,
                Font = AppTheme.SectionFont,
                Margin = new Padding(0, 4, 0, 10),
                Tag = "no-theme"
            };

            _quickActionsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                WrapContents = true,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 20),
                Tag = "no-theme"
            };

            // Shortcuts Reference Card
            var shortcutsCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 110,
                Padding = new Padding(18, 14, 18, 14),
                Tag = "no-theme"
            };

            _lblShortcuts = new Label
            {
                Dock = DockStyle.Fill,
                Font = AppTheme.BodyFont,
                Text = "Fast Keyboard Data Entry Shortcuts\r\n" +
                       "•  Enter / Shift+Enter — Move forward or backward between fields & editable grid cells (auto-skips read-only columns)\r\n" +
                       "•  Ctrl+K — Instant Quick Launch Command Palette   |   Ctrl+Tab — Switch Open Tabs   |   Ctrl+W — Close Active Tab\r\n" +
                       "•  Ctrl+S — Save Voucher   |   Ctrl+N — New / Clear   |   Ctrl+P — Print / Preview   |   Esc — Cancel Edit",
                Tag = "no-theme"
            };
            shortcutsCard.Controls.Add(_lblShortcuts);

            root.Controls.Add(headerPanel, 0, 0);
            root.Controls.Add(lblQuickTitle, 0, 1);
            root.Controls.Add(_quickActionsPanel, 0, 2);
            root.Controls.Add(shortcutsCard, 0, 3);

            Controls.Add(root);

            ApplyThemeColors();
            AppTheme.ThemeChanged += OnThemeChanged;
        }

        public void SetBranding(string companyName, Image logo)
        {
            if (!string.IsNullOrWhiteSpace(companyName))
                _lblCompany.Text = companyName;
            if (logo != null)
                _picLogo.Image = logo;
        }

        public void PopulateQuickActions(IEnumerable<NavEntry> allEntries)
        {
            _quickActionsPanel.SuspendLayout();
            try
            {
                _quickActionsPanel.Controls.Clear();
                if (allEntries == null) return;

                string[] preferredTerms =
                {
                    "touch pos", "sale", "purchase", "receipt", "payment",
                    "journal", "account statement", "stock balance", "item detail"
                };

                var picked = new List<NavEntry>();
                var list = allEntries.ToList();
                foreach (var term in preferredTerms)
                {
                    var match = list.FirstOrDefault(e =>
                        !picked.Contains(e) &&
                        e.Title.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (match != null) picked.Add(match);
                    if (picked.Count >= 8) break;
                }

                if (picked.Count == 0)
                    picked.AddRange(list.Take(8));

                foreach (var entry in picked)
                {
                    var card = new Button
                    {
                        Text = entry.Title + "\r\n" + entry.Group,
                        Size = new Size(210, 74),
                        Margin = new Padding(0, 0, 12, 12),
                        FlatStyle = FlatStyle.Flat,
                        BackColor = AppTheme.SurfaceBg,
                        ForeColor = AppTheme.TextPrimary,
                        Font = AppTheme.BoldFont,
                        TextAlign = ContentAlignment.MiddleLeft,
                        Padding = new Padding(14, 8, 12, 8),
                        Cursor = Cursors.Hand,
                        TabStop = false,
                        Tag = "no-theme"
                    };
                    card.FlatAppearance.BorderSize = 1;
                    card.FlatAppearance.BorderColor = AppTheme.BorderColor;
                    card.FlatAppearance.MouseOverBackColor = AppTheme.InputFocusBg;
                    card.Click += (s, e) => entry.Invoke?.Invoke();
                    _quickActionsPanel.Controls.Add(card);
                }
            }
            finally
            {
                _quickActionsPanel.ResumeLayout(true);
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed) ApplyThemeColors();
        }

        private void ApplyThemeColors()
        {
            BackColor = AppTheme.CanvasBg;
            _lblCompany.ForeColor = AppTheme.TextPrimary;
            _lblSubtitle.ForeColor = AppTheme.TextSecondary;
            _lblShortcuts.ForeColor = AppTheme.TextSecondary;

            foreach (Control c in Controls)
            {
                if (c is TableLayoutPanel tlp)
                {
                    foreach (Control child in tlp.Controls)
                    {
                        if (child is Panel p && !(child is FlowLayoutPanel))
                        {
                            p.BackColor = AppTheme.SurfaceBg;
                        }
                        else if (child is Label l)
                        {
                            l.ForeColor = AppTheme.TextPrimary;
                        }
                    }
                }
            }

            foreach (Control c in _quickActionsPanel.Controls)
            {
                if (c is Button b)
                {
                    b.BackColor = AppTheme.SurfaceBg;
                    b.ForeColor = AppTheme.TextPrimary;
                    b.FlatAppearance.BorderColor = AppTheme.BorderColor;
                    b.FlatAppearance.MouseOverBackColor = AppTheme.InputFocusBg;
                }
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
