using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ERP.UI.Theme;

namespace ERP.Forms
{
    public class frmProductSetup : Form
    {
        private class HostedTabDefinition
        {
            public string Key { get; set; }
            public string Title { get; set; }
            public Func<Form> Factory { get; set; }
            public TabPage Page { get; set; }
            public Form FormInstance { get; set; }
            public bool IsLoaded { get; set; }
        }

        private readonly string _initialTabKey;
        private readonly TabControl _tabControl;
        private readonly List<HostedTabDefinition> _tabs = new List<HostedTabDefinition>();
        private frmItemDetail _itemDetailForm;
        private bool _visitedOtherTabSinceProducts;
        private bool _isClosingHost;

        public frmProductSetup(string initialTabKey = null)
        {
            _initialTabKey = initialTabKey;

            Text = "Products";
            Name = "frmProductSetup";
            Size = new Size(1080, 720);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = AppTheme.CanvasBg;

            _tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(14, 6),
                Font = AppTheme.BoldFont
            };
            _tabControl.SelectedIndexChanged += TabControl_SelectedIndexChanged;

            Controls.Add(_tabControl);

            Load += frmProductSetup_Load;
            FormClosing += frmProductSetup_FormClosing;
        }

        private void frmProductSetup_Load(object sender, EventArgs e)
        {
            BuildPermittedTabs();

            if (_tabs.Count == 0)
            {
                _tabControl.Visible = false;
                var lblDenied = new Label
                {
                    Text = "You do not have permission to view Products, Categories, Brands, or Units.",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = AppTheme.BoldFont,
                    ForeColor = AppTheme.TextSecondary
                };
                Controls.Add(lblDenied);
                return;
            }

            int initialIndex = 0;
            if (!string.IsNullOrWhiteSpace(_initialTabKey))
            {
                int found = _tabs.FindIndex(t => string.Equals(t.Key, _initialTabKey, StringComparison.OrdinalIgnoreCase));
                if (found >= 0) initialIndex = found;
            }

            _tabControl.SelectedIndex = initialIndex;
            EnsureTabLoaded(_tabs[initialIndex]);
        }

        private void BuildPermittedTabs()
        {
            _tabs.Clear();
            _tabControl.TabPages.Clear();

            if (UserInfo.HasPermission(AppAction.View, AppResource.InventoryItems))
            {
                AddTabDefinition("products", "Products", () =>
                {
                    _itemDetailForm = new frmItemDetail();
                    return _itemDetailForm;
                });
            }

            if (UserInfo.HasPermission(AppAction.View, AppResource.ItemCategories))
            {
                AddTabDefinition("categories", "Categories", () => new frmItemCatagory());
            }

            if (UserInfo.HasPermission(AppAction.View, AppResource.Brands))
            {
                AddTabDefinition("brands", "Brands", () => new frmBrand());
            }

            if (UserInfo.HasPermission(AppAction.View, AppResource.Units))
            {
                AddTabDefinition("units", "Units", () => new frmUnits());
            }
        }

        private void AddTabDefinition(string key, string title, Func<Form> factory)
        {
            var page = new TabPage(title)
            {
                BackColor = AppTheme.CanvasBg,
                Padding = new Padding(0)
            };

            var def = new HostedTabDefinition
            {
                Key = key,
                Title = title,
                Factory = factory,
                Page = page
            };

            _tabs.Add(def);
            _tabControl.TabPages.Add(page);
        }

        private async void TabControl_SelectedIndexChanged(object sender, EventArgs e)
        {
            int idx = _tabControl.SelectedIndex;
            if (idx < 0 || idx >= _tabs.Count) return;

            var def = _tabs[idx];
            bool wasAlreadyLoaded = def.IsLoaded;
            EnsureTabLoaded(def);

            if (string.Equals(def.Key, "products", StringComparison.OrdinalIgnoreCase))
            {
                if (wasAlreadyLoaded && _visitedOtherTabSinceProducts && _itemDetailForm != null && !_itemDetailForm.IsDisposed)
                {
                    _visitedOtherTabSinceProducts = false;
                    await _itemDetailForm.RefreshLookupsAsync();
                }
            }
            else
            {
                _visitedOtherTabSinceProducts = true;
            }
        }

        private void EnsureTabLoaded(HostedTabDefinition def)
        {
            if (def == null || def.IsLoaded) return;
            def.IsLoaded = true;

            var childForm = def.Factory();
            def.FormInstance = childForm;

            Size designedSize = childForm.Size;
            if (designedSize.Width < 300 || designedSize.Height < 200)
                designedSize = new Size(960, 620);

            childForm.TopLevel = false;
            childForm.FormBorderStyle = FormBorderStyle.None;
            childForm.WindowState = FormWindowState.Normal;
            childForm.Dock = DockStyle.None;
            childForm.Location = Point.Empty;

            UiStyler.Apply(childForm, showShortcutBar: false);

            var scrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = AppTheme.CanvasBg,
                Tag = "no-theme"
            };
            UiStyler.EnableDoubleBuffering(scrollHost);

            Action syncChildSize = () =>
            {
                if (childForm.IsDisposed || scrollHost.IsDisposed) return;
                int availW = Math.Max(scrollHost.ClientSize.Width, designedSize.Width);
                int availH = Math.Max(scrollHost.ClientSize.Height, designedSize.Height);
                if (childForm.Width != availW || childForm.Height != availH)
                {
                    childForm.Size = new Size(availW, availH);
                }
            };

            scrollHost.Resize += (s, ev) => syncChildSize();

            childForm.FormClosed += (s, ev) =>
            {
                if (!_isClosingHost && !IsDisposed)
                {
                    Close();
                }
            };

            scrollHost.Controls.Add(childForm);
            def.Page.Controls.Add(scrollHost);

            syncChildSize();
            childForm.Show();
        }

        private void frmProductSetup_FormClosing(object sender, FormClosingEventArgs e)
        {
            _isClosingHost = true;
            foreach (var tab in _tabs)
            {
                if (tab.FormInstance != null && !tab.FormInstance.IsDisposed)
                {
                    try
                    {
                        tab.FormInstance.Close();
                        tab.FormInstance.Dispose();
                    }
                    catch
                    {
                        // Ignore child dispose errors during host shutdown
                    }
                }
            }
        }
    }
}
