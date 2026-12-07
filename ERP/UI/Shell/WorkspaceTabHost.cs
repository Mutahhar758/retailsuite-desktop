using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ERP.UI.Theme;

namespace ERP.UI.Shell
{
    /// <summary>
    /// Modern Tabbed Document Workspace replacing overlapping classic MDI windows.
    /// Hosts any existing WinForms Form (TopLevel = false, Dock = Fill), supports Ctrl+W close,
    /// Ctrl+Tab switching, duplicate-tab focus reuse, and clean FormClosing lifecycle.
    /// </summary>
    public class WorkspaceTabHost : Panel
    {
        private class TabEntry
        {
            public string Key { get; set; }
            public string Title { get; set; }
            public Control Content { get; set; }
            public Form HostedForm { get; set; }
            public bool Closable { get; set; } = true;
            public Panel TabButton { get; set; }
            public Label TitleLabel { get; set; }
            public Panel FormHeaderBar { get; set; }
            public Label FormHeaderLabel { get; set; }
            public Button FormCloseButton { get; set; }
        }

        private readonly FlowLayoutPanel _tabStrip;
        private readonly Panel _contentHost;
        private readonly List<TabEntry> _tabs = new List<TabEntry>();
        private TabEntry _activeTab;

        public event Action<Form> FormOpened;

        public WorkspaceTabHost()
        {
            Dock = DockStyle.Fill;
            Tag = "no-theme";
            UiStyler.EnableDoubleBuffering(this);

            _tabStrip = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 30,
                WrapContents = false,
                AutoScroll = false,
                Padding = new Padding(6, 2, 6, 0),
                Tag = "no-theme"
            };
            _tabStrip.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.BorderColor, 1))
                    e.Graphics.DrawLine(pen, 0, _tabStrip.Height - 1, _tabStrip.Width, _tabStrip.Height - 1);
            };

            _contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0),
                Tag = "no-theme"
            };
            UiStyler.EnableDoubleBuffering(_contentHost);

            Controls.Add(_contentHost);
            Controls.Add(_tabStrip);

            ApplyThemeColors();
            AppTheme.ThemeChanged += OnThemeChanged;
        }

        public void SetHomeControl(Control homeControl, string title = "Home")
        {
            var existing = _tabs.FirstOrDefault(t => t.Key == "__HOME__");
            if (existing != null)
            {
                ActivateTab(existing);
                return;
            }

            homeControl.Dock = DockStyle.Fill;
            var entry = new TabEntry
            {
                Key = "__HOME__",
                Title = title,
                Content = homeControl,
                Closable = false
            };
            AddTabEntry(entry);
            ActivateTab(entry);
        }

        public void ActivateHome()
        {
            var home = _tabs.FirstOrDefault(t => t.Key == "__HOME__");
            if (home != null) ActivateTab(home);
        }

        public void OpenForm(Form form, string uniqueKey = null, bool allowMultiple = false)
        {
            if (form == null) return;

            string key = uniqueKey ?? form.GetType().FullName;
            if (!allowMultiple)
            {
                var existing = _tabs.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    form.Dispose();
                    ActivateTab(existing);
                    return;
                }
            }
            else
            {
                key = key + "_" + Guid.NewGuid().ToString("N");
            }

            // Capture the form's original designed size BEFORE embedding so it is never squished
            // smaller than its designer layout (which would push Bottom-anchored panels over Top controls).
            Size designedSize = form.Size;
            if (designedSize.Width < 300 || designedSize.Height < 200)
                designedSize = new Size(1000, 650);

            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.WindowState = FormWindowState.Normal;
            form.Dock = DockStyle.None;
            form.Location = Point.Empty;

            UiStyler.Apply(form, showShortcutBar: false);

            string title = string.IsNullOrWhiteSpace(form.Text) ? form.Name : form.Text;

            // Wrap hosted form with a clean header bar + top-right ✕ close button + AutoScroll viewport
            var wrapper = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg,
                Tag = "no-theme"
            };
            UiStyler.EnableDoubleBuffering(wrapper);

            var scrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = AppTheme.CanvasBg,
                Tag = "no-theme"
            };
            UiStyler.EnableDoubleBuffering(scrollHost);

            Action syncFormSize = () =>
            {
                if (form.IsDisposed || scrollHost.IsDisposed) return;
                int availW = Math.Max(scrollHost.ClientSize.Width, designedSize.Width);
                int availH = Math.Max(scrollHost.ClientSize.Height, designedSize.Height);
                if (form.Width != availW || form.Height != availH)
                {
                    form.Size = new Size(availW, availH);
                }
            };
            scrollHost.Resize += (s, e) => syncFormSize();

            var headerBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 26,
                BackColor = AppTheme.SurfaceBg,
                Padding = new Padding(10, 0, 0, 0),
                Tag = "no-theme"
            };
            headerBar.Paint += (s, pe) =>
            {
                using (var pen = new Pen(AppTheme.BorderColor, 1))
                    pe.Graphics.DrawLine(pen, 0, headerBar.Height - 1, headerBar.Width, headerBar.Height - 1);
            };

            var lblFormTitle = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = AppTheme.BoldFont,
                ForeColor = AppTheme.TextPrimary,
                Tag = "no-theme"
            };

            var btnFormClose = new Button
            {
                Text = "✕",
                Dock = DockStyle.Right,
                Width = 42,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = AppTheme.TextSecondary,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false,
                Tag = "no-theme"
            };
            btnFormClose.FlatAppearance.BorderSize = 0;
            btnFormClose.FlatAppearance.MouseOverBackColor = AppTheme.Danger;
            btnFormClose.MouseEnter += (s, e) => btnFormClose.ForeColor = Color.White;
            btnFormClose.MouseLeave += (s, e) => btnFormClose.ForeColor = AppTheme.TextSecondary;

            headerBar.Controls.Add(lblFormTitle);
            headerBar.Controls.Add(btnFormClose);

            scrollHost.Controls.Add(form);
            wrapper.Controls.Add(scrollHost);
            wrapper.Controls.Add(headerBar);
            scrollHost.BringToFront();

            var entry = new TabEntry
            {
                Key = key,
                Title = title,
                Content = wrapper,
                HostedForm = form,
                Closable = true,
                FormHeaderBar = headerBar,
                FormHeaderLabel = lblFormTitle,
                FormCloseButton = btnFormClose
            };

            btnFormClose.Click += (s, e) => CloseTab(entry);

            form.TextChanged += (s, e) =>
            {
                if (!form.IsDisposed)
                {
                    entry.Title = string.IsNullOrWhiteSpace(form.Text) ? form.Name : form.Text;
                    if (entry.TitleLabel != null && !entry.TitleLabel.IsDisposed)
                        entry.TitleLabel.Text = Truncate(entry.Title, 24);
                    if (entry.FormHeaderLabel != null && !entry.FormHeaderLabel.IsDisposed)
                        entry.FormHeaderLabel.Text = entry.Title;
                }
            };

            form.FormClosed += (s, e) => RemoveTabEntry(entry, disposeForm: false);

            AddTabEntry(entry);
            ActivateTab(entry);
            syncFormSize();
            form.Show();
            FormOpened?.Invoke(form);
        }

        public void CloseActiveTab()
        {
            if (_activeTab != null && _activeTab.Closable)
            {
                CloseTab(_activeTab);
            }
        }

        public void CycleTab(bool forward = true)
        {
            if (_tabs.Count <= 1 || _activeTab == null) return;
            int idx = _tabs.IndexOf(_activeTab);
            int next = forward ? (idx + 1) % _tabs.Count : (idx - 1 + _tabs.Count) % _tabs.Count;
            ActivateTab(_tabs[next]);
        }

        public IEnumerable<Form> GetOpenForms()
        {
            return _tabs.Where(t => t.HostedForm != null && !t.HostedForm.IsDisposed).Select(t => t.HostedForm).ToList();
        }

        private void AddTabEntry(TabEntry entry)
        {
            var tabPanel = new Panel
            {
                Height = 26,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(8, 0, entry.Closable ? 2 : 8, 0),
                Margin = new Padding(0, 0, 4, 0),
                Cursor = Cursors.Hand,
                Tag = "no-theme"
            };

            var lbl = new Label
            {
                Text = Truncate(entry.Title, 24),
                AutoSize = true,
                Font = AppTheme.SmallFont,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0, 4, entry.Closable ? 4 : 0, 0),
                Cursor = Cursors.Hand,
                Tag = "no-theme"
            };
            lbl.Click += (s, e) => ActivateTab(entry);
            lbl.MouseUp += (s, e) => { if (e.Button == MouseButtons.Middle && entry.Closable) CloseTab(entry); };
            tabPanel.Click += (s, e) => ActivateTab(entry);
            tabPanel.MouseUp += (s, e) => { if (e.Button == MouseButtons.Middle && entry.Closable) CloseTab(entry); };

            tabPanel.Controls.Add(lbl);

            if (entry.Closable)
            {
                var btnClose = new Button
                {
                    Text = "×",
                    Size = new Size(22, 22),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.Transparent,
                    ForeColor = AppTheme.TextSecondary,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    TabStop = false,
                    Dock = DockStyle.Right,
                    Margin = new Padding(2, 4, 2, 4),
                    Tag = "no-theme"
                };
                btnClose.FlatAppearance.BorderSize = 0;
                btnClose.Click += (s, e) => CloseTab(entry);
                tabPanel.Controls.Add(btnClose);
                lbl.Dock = DockStyle.Left;
            }

            entry.TabButton = tabPanel;
            entry.TitleLabel = lbl;

            _tabs.Add(entry);
            _tabStrip.Controls.Add(tabPanel);
            _contentHost.Controls.Add(entry.Content);
            entry.Content.Visible = false;
        }

        private void ActivateTab(TabEntry entry)
        {
            if (entry == null) return;
            _activeTab = entry;

            foreach (var t in _tabs)
            {
                bool active = (t == entry);
                t.Content.Visible = active;
                if (active) t.Content.BringToFront();

                if (t.TabButton != null && !t.TabButton.IsDisposed)
                {
                    t.TabButton.BackColor = active ? AppTheme.SurfaceBg : AppTheme.SubtleSurfaceBg;
                    t.TitleLabel.ForeColor = active ? AppTheme.Primary : AppTheme.TextSecondary;
                    t.TitleLabel.Font = active ? AppTheme.SmallBoldFont : AppTheme.SmallFont;
                }
            }

            (entry.HostedForm ?? entry.Content).Focus();
        }

        private void CloseTab(TabEntry entry)
        {
            if (entry == null || !entry.Closable) return;

            if (entry.HostedForm != null && !entry.HostedForm.IsDisposed)
            {
                entry.HostedForm.Close();
                if (!entry.HostedForm.IsDisposed)
                    return; // FormClosing was cancelled by user
            }

            RemoveTabEntry(entry, disposeForm: true);
        }

        private void RemoveTabEntry(TabEntry entry, bool disposeForm)
        {
            if (!_tabs.Contains(entry)) return;
            int idx = _tabs.IndexOf(entry);
            _tabs.Remove(entry);

            if (entry.TabButton != null && !entry.TabButton.IsDisposed)
            {
                _tabStrip.Controls.Remove(entry.TabButton);
                entry.TabButton.Dispose();
            }

            if (entry.Content != null && !entry.Content.IsDisposed)
            {
                _contentHost.Controls.Remove(entry.Content);
                if (disposeForm) entry.Content.Dispose();
            }

            if (_activeTab == entry)
            {
                _activeTab = null;
                if (_tabs.Count > 0)
                {
                    ActivateTab(_tabs[Math.Max(0, idx - 1)]);
                }
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            ApplyThemeColors();
            foreach (var t in _tabs)
            {
                if (t.FormHeaderBar != null && !t.FormHeaderBar.IsDisposed)
                {
                    t.FormHeaderBar.BackColor = AppTheme.SurfaceBg;
                    t.FormHeaderBar.Invalidate();
                }
                if (t.FormHeaderLabel != null && !t.FormHeaderLabel.IsDisposed)
                    t.FormHeaderLabel.ForeColor = AppTheme.TextPrimary;
                if (t.FormCloseButton != null && !t.FormCloseButton.IsDisposed)
                    t.FormCloseButton.ForeColor = AppTheme.TextSecondary;
            }
            foreach (var form in GetOpenForms())
            {
                UiStyler.Apply(form, showShortcutBar: false);
            }
            if (_activeTab != null) ActivateTab(_activeTab);
        }

        private void ApplyThemeColors()
        {
            BackColor = AppTheme.CanvasBg;
            _tabStrip.BackColor = AppTheme.SubtleSurfaceBg;
            _contentHost.BackColor = AppTheme.CanvasBg;
            _tabStrip.Invalidate();
        }

        private static string Truncate(string s, int max) =>
            string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s : s.Substring(0, max - 1) + "…");

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                AppTheme.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
