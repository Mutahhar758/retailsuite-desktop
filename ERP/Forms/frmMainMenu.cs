using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Threading;
using System.IO;
using ERP.Classes;
using ERP.Forms;
using ERP.Services.Offline;
using ERP.UI.Keyboard;
using ERP.UI.Shell;
using ERP.UI.Theme;
namespace ERP
{
    public partial class frmMainMenu : Form
    {
        public static frmMainMenu ActiveShell { get; private set; }

        private WorkspaceTabHost _workspace;
        private HomeDashboardControl _homeDashboard;
        private Panel _modernTopBar;
        private Button _btnThemeToggle;
        private List<NavEntry> _navEntries = new List<NavEntry>();

        public frmMainMenu()
        {
            InitializeComponent();
            ActiveShell = this;
        }

        public void OpenWorkspaceForm(Form frm, bool allowMultiple = false)
        {
            if (frm == null) return;
            if (_workspace != null && !_workspace.IsDisposed)
            {
                _workspace.OpenForm(frm, allowMultiple: allowMultiple);
            }
            else
            {
                frm.Show();
            }
        }

        private void InitializeModernShell()
        {
            if (_workspace != null) return;

            SuspendLayout();
            try
            {
                IsMdiContainer = false;
                menuStrip1.Visible = true;
                menuStrip1.Dock = DockStyle.Top;
                menuStrip1.Padding = new Padding(8, 4, 8, 4);
                lblCompanyName.Visible = false;
                lblUrCompanyName.Visible = false;
                picLogo.Visible = false;

                _modernTopBar = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 40,
                    BackColor = AppTheme.SubtleSurfaceBg,
                    Padding = new Padding(10, 5, 10, 5),
                    Tag = "no-theme"
                };
                _modernTopBar.Paint += (s, pe) =>
                {
                    using (var pen = new Pen(AppTheme.BorderColor, 1))
                        pe.Graphics.DrawLine(pen, 0, _modernTopBar.Height - 1, _modernTopBar.Width, _modernTopBar.Height - 1);
                };

                var btnHome = new Button
                {
                    Text = "Home",
                    Dock = DockStyle.Left,
                    Width = 72,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = AppTheme.SurfaceBg,
                    ForeColor = AppTheme.TextPrimary,
                    Font = AppTheme.SmallBoldFont,
                    Cursor = Cursors.Hand,
                    TabStop = false,
                    Tag = "no-theme"
                };
                btnHome.FlatAppearance.BorderSize = 1;
                btnHome.FlatAppearance.BorderColor = AppTheme.BorderColor;
                btnHome.Click += (s, e) => _workspace?.ActivateHome();

                var spacer = new Panel { Dock = DockStyle.Left, Width = 8, BackColor = Color.Transparent, Tag = "no-theme" };

                var btnSearchPill = new Button
                {
                    Text = "  Quick Launch — search forms, vouchers, reports...   (Ctrl+K)",
                    Dock = DockStyle.Left,
                    Width = 360,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = AppTheme.SurfaceBg,
                    ForeColor = AppTheme.TextSecondary,
                    Font = AppTheme.SmallFont,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Cursor = Cursors.Hand,
                    TabStop = false,
                    Tag = "no-theme"
                };
                btnSearchPill.FlatAppearance.BorderSize = 1;
                btnSearchPill.FlatAppearance.BorderColor = AppTheme.BorderColor;
                btnSearchPill.Click += (s, e) => OpenCommandPalette();

                _btnThemeToggle = new Button
                {
                    Text = AppTheme.IsDark ? "Light Mode" : "Dark Mode",
                    Dock = DockStyle.Right,
                    Width = 96,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = AppTheme.SurfaceBg,
                    ForeColor = AppTheme.TextPrimary,
                    Font = AppTheme.SmallBoldFont,
                    Cursor = Cursors.Hand,
                    TabStop = false,
                    Tag = "no-theme"
                };
                _btnThemeToggle.FlatAppearance.BorderSize = 1;
                _btnThemeToggle.FlatAppearance.BorderColor = AppTheme.BorderColor;
                _btnThemeToggle.Click += (s, e) =>
                {
                    AppTheme.ToggleTheme();
                    _modernTopBar.BackColor = AppTheme.SubtleSurfaceBg;
                    btnHome.BackColor = AppTheme.SurfaceBg;
                    btnHome.ForeColor = AppTheme.TextPrimary;
                    btnHome.FlatAppearance.BorderColor = AppTheme.BorderColor;
                    btnSearchPill.BackColor = AppTheme.SurfaceBg;
                    btnSearchPill.ForeColor = AppTheme.TextSecondary;
                    btnSearchPill.FlatAppearance.BorderColor = AppTheme.BorderColor;
                    _btnThemeToggle.Text = AppTheme.IsDark ? "Light Mode" : "Dark Mode";
                    _btnThemeToggle.BackColor = AppTheme.SurfaceBg;
                    _btnThemeToggle.ForeColor = AppTheme.TextPrimary;
                    _btnThemeToggle.FlatAppearance.BorderColor = AppTheme.BorderColor;
                    _modernTopBar.Invalidate();
                    ApplyStatusStripTheme();
                };

                _modernTopBar.Controls.Add(btnSearchPill);
                _modernTopBar.Controls.Add(spacer);
                _modernTopBar.Controls.Add(btnHome);
                _modernTopBar.Controls.Add(_btnThemeToggle);

                _homeDashboard = new HomeDashboardControl();
                _homeDashboard.OpenCommandPaletteRequested += OpenCommandPalette;

                _workspace = new WorkspaceTabHost();
                _workspace.SetHomeControl(_homeDashboard, "Home");

                Controls.Add(_workspace);
                Controls.Add(_modernTopBar);

                // Ensure dock order from top: menuStrip1 -> _modernTopBar -> _workspace (Fill)
                menuStrip1.SendToBack();
                _modernTopBar.BringToFront();
                _workspace.BringToFront();

                FastEntryManager.GlobalQuickLaunchRequested = OpenCommandPalette;
                FastEntryManager.GlobalCloseTabRequested = () => _workspace?.CloseActiveTab();
                FastEntryManager.GlobalCycleTabRequested = fwd => _workspace?.CycleTab(fwd);
                ApplyStatusStripTheme();
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        private void ApplyStatusStripTheme()
        {
            if (menuStrip1 != null && !menuStrip1.IsDisposed)
            {
                menuStrip1.Renderer = new ModernMenuRenderer();
                menuStrip1.BackColor = AppTheme.IsDark ? Color.FromArgb(15, 23, 42) : Color.White;
                menuStrip1.ForeColor = AppTheme.TextPrimary;
                menuStrip1.Invalidate();
            }

            if (statusStrip1 == null || statusStrip1.IsDisposed) return;
            statusStrip1.RenderMode = ToolStripRenderMode.System;
            statusStrip1.BackColor = AppTheme.IsDark ? Color.FromArgb(15, 23, 42) : AppTheme.SubtleSurfaceBg;
            statusStrip1.ForeColor = AppTheme.TextPrimary;
            toolStripStatusLabel1.ForeColor = AppTheme.TextSecondary;
            toolStripStatusLabel2.ForeColor = AppTheme.TextSecondary;
            StlblUserId.ForeColor = AppTheme.IsDark ? Color.FromArgb(56, 189, 248) : AppTheme.Primary;
            StConStatus.ForeColor = AppTheme.IsDark ? Color.FromArgb(52, 211, 153) : AppTheme.Success;
        }

        private void RefreshModernNavigation()
        {
            var groups = NavigationCatalog.BuildFromMenuStrip(menuStrip1);
            _navEntries = NavigationCatalog.Flatten(groups);
            _homeDashboard?.PopulateQuickActions(_navEntries);
        }

        public void OpenCommandPalette()
        {
            if (_navEntries == null || _navEntries.Count == 0)
                RefreshModernNavigation();

            using (var palette = new CommandPaletteDialog(_navEntries))
            {
                if (palette.ShowDialog(this) == DialogResult.OK && palette.SelectedEntry != null)
                {
                    palette.SelectedEntry.Invoke?.Invoke();
                }
            }
        }

        private void chartOfAccountToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmChartOfAcc chart = new frmChartOfAcc();
            OpenWorkspaceForm(chart);
        }
        Form frmLogin;
        void INISetting()
        {
            //if (!Directory.Exists("Settings.ini"))
            //File.Create("Settings.ini");
            //if (!Directory.Exists(@"C:\\Con.ini"))
            // File.Create("Prii.ini");
            //INIFile MyINI = new INIFile("Settings.ini");
            ConfigInfo.ThermalPrinterName = INIFile.ReadValue("PrinterSetting", "ThermalPrinter");
            ConfigInfo.A4PrinterName = INIFile.ReadValue("PrinterSetting", "A4Printer");
            ConfigInfo.DefaultBillFormat = INIFile.ReadValue("PrinterSetting", "DefaultBillFormat");


        }
        private void CompanyCetreLoc()
        {
            lblCompanyName.Location = new Point((this.Size.Width - lblCompanyName.Size.Width) / 2, lblCompanyName.Location.Y);
            lblUrCompanyName.Location = new Point((this.Size.Width - lblUrCompanyName.Size.Width) / 2, lblUrCompanyName.Location.Y);
            picLogo.Location = new Point((this.Size.Width - picLogo.Size.Width) / 2, picLogo.Location.Y);
        }

        private MdiClient _mdiClient;
        private Panel _offlineBanner;
        private Label _lblOfflineBanner;
        private ToolStripStatusLabel _stOfflineStatus;
        private ToolStripMenuItem _miOfflineSyncQueue;
        private ToolStripMenuItem _miToggleOfflineMode;
        private ToolStripMenuItem _miRefreshOfflineCache;
        private bool _isSyncPromptOpen = false;

        private void SetupModernTheme()
        {
            menuStrip1.Renderer = new ModernMenuRenderer();
            statusStrip1.Renderer = new ModernMenuRenderer();

            menuStrip1.BackColor = Color.FromArgb(15, 23, 42); // Slate-900
            menuStrip1.ForeColor = Color.White;
            menuStrip1.Font = new Font("Segoe UI", 9.75F, FontStyle.Regular);

            statusStrip1.BackColor = Color.FromArgb(15, 23, 42);
            statusStrip1.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            toolStripStatusLabel1.ForeColor = Color.FromArgb(148, 163, 184); // Slate-400
            toolStripStatusLabel1.Text = "Operator: ";
            StlblUserId.ForeColor = Color.FromArgb(56, 189, 248); // Sky-400
            StlblUserId.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            StlblUserId.BorderSides = ToolStripStatusLabelBorderSides.None;

            toolStripStatusLabel2.ForeColor = Color.FromArgb(148, 163, 184);
            toolStripStatusLabel2.Text = "  |  Version: ";
            StConStatus.ForeColor = Color.FromArgb(52, 211, 153); // Emerald-400
            StConStatus.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            StConStatus.BorderSides = ToolStripStatusLabelBorderSides.None;

            // Setup modern MDI client background
            foreach (Control c in this.Controls)
            {
                if (c is MdiClient mdi)
                {
                    _mdiClient = mdi;
                    _mdiClient.BackColor = Color.FromArgb(248, 250, 252);
                    _mdiClient.Paint += MdiClient_Paint;
                    _mdiClient.Resize += (s, ev) => _mdiClient.Invalidate();
                    break;
                }
            }
        }

        private void MdiClient_Paint(object sender, PaintEventArgs e)
        {
            if (_mdiClient == null) return;

            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;

            int clientWidth = _mdiClient.ClientSize.Width;
            int clientHeight = _mdiClient.ClientSize.Height;

            // Clean Slate-50 background
            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(248, 250, 252)))
            {
                e.Graphics.FillRectangle(bgBrush, 0, 0, clientWidth, clientHeight);
            }

            int centerY = Math.Max(60, (clientHeight - 240) / 2);

            // Draw Logo
            Image logo = picLogo.Image;
            if (logo != null)
            {
                int maxLogoWidth = Math.Min(400, clientWidth - 40);
                int maxLogoHeight = 180;
                float ratio = Math.Min((float)maxLogoWidth / logo.Width, (float)maxLogoHeight / logo.Height);
                int destWidth = Math.Max(1, (int)(logo.Width * ratio));
                int destHeight = Math.Max(1, (int)(logo.Height * ratio));
                int destX = (clientWidth - destWidth) / 2;
                int destY = centerY;

                e.Graphics.DrawImage(logo, new Rectangle(destX, destY, destWidth, destHeight));
            }

            // Draw Company Name above logo
            string company = CompanyInfo.CompanyName ?? "";
            if (!string.IsNullOrEmpty(company))
            {
                using (Font compFont = new Font("Segoe UI", 24F, FontStyle.Bold))
                using (SolidBrush compBrush = new SolidBrush(Color.FromArgb(15, 23, 42))) // Slate-900
                using (StringFormat sf = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    e.Graphics.DrawString(company, compFont, compBrush, new RectangleF(0, Math.Max(10, centerY - 65), clientWidth, 40), sf);
                }
            }

            // Draw Urdu Company Name if present
            string urCompany = CompanyInfo.UrCompanyName ?? "";
            if (!string.IsNullOrEmpty(urCompany))
            {
                using (Font urFont = new Font("Segoe UI", 20F, FontStyle.Bold))
                using (SolidBrush urBrush = new SolidBrush(Color.FromArgb(51, 65, 85))) // Slate-700
                using (StringFormat sf = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    e.Graphics.DrawString(urCompany, urFont, urBrush, new RectangleF(0, Math.Max(0, centerY - 110), clientWidth, 40), sf);
                }
            }

            // Modern Footer Branding
            string footerText = "RetailSuite POS & ERP • BizGrip Solutions (0322-8258734)";
            using (Font footFont = new Font("Segoe UI", 9F, FontStyle.Regular))
            using (SolidBrush footBrush = new SolidBrush(Color.FromArgb(148, 163, 184))) // Slate-400
            using (StringFormat sf = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                e.Graphics.DrawString(footerText, footFont, footBrush, new RectangleF(0, clientHeight - 36, clientWidth, 26), sf);
            }
        }

        private void frmMain_Load(object sender, EventArgs e)
        {
            SetupModernTheme();
            INISetting();
            StlblUserId.Text = UserInfo.UserName;
            this.Text = CompanyInfo.CompanyName;
            lblCompanyName.Text = CompanyInfo.CompanyName;
            lblUrCompanyName.Text = CompanyInfo.UrCompanyName;
            AccountHead.Customer = AccountHead.DefaultCustomerHead;
            AccountHead.Farmer = AccountHead.DefaultVendorHead;
            CompanyCetreLoc();

            frmLogin = this.Owner;
            if (frmLogin != null)
                frmLogin.Hide();

            try
            {
                StConStatus.Text = DeploymentInfo.CurrentVersion;
            }
            catch
            {
                StConStatus.Text = Application.ProductVersion;
            }

            ApplyPermissions();

            SetupDailyStockClosingMenu();

            if (ApiSession.HasMobileShopFeature)
            {
                SetupMobileShopMenu();
            }

            SetupOfflineUi();
            ApiSession.OfflineModeChanged += OnOfflineModeChanged;
            OfflineSyncService.PendingCountChanged += OnPendingCountChanged;
            OfflineSyncService.ConnectivityRestoredWithPendingSales += OnConnectivityRestoredWithPendingSales;
            OfflineSyncService.ApiReachabilityChanged += OnApiReachabilityChanged;

            ApplyOfflineModeState();
            InitializeModernShell();
            RefreshModernNavigation();
            OfflineSyncService.StartMonitor(20);

            if (!ApiSession.IsOfflineMode)
            {
                _ = RefreshCompanyBrandingAsync();

                int pendingCount = OfflineStore.GetPendingCount();
                if (pendingCount > 0)
                {
                    this.BeginInvoke(new Action(() => OpenOfflineSyncQueue(isAutoPrompt: true)));
                }
            }
            else
            {
                picLogo.Image = global::ERP.Properties.Resources.logoPNG;
                _homeDashboard?.SetBranding(CompanyInfo.CompanyName, picLogo.Image);
                CompanyCetreLoc();
                if (_mdiClient != null) _mdiClient.Invalidate();
            }
        }

        public async System.Threading.Tasks.Task RefreshCompanyBrandingAsync()
        {
            try
            {
                this.Text = CompanyInfo.CompanyName;
                lblCompanyName.Text = CompanyInfo.CompanyName;
                lblUrCompanyName.Text = CompanyInfo.UrCompanyName;

                if (!string.IsNullOrWhiteSpace(CompanyInfo.LogoUrl))
                {
                    using (var httpClient = new System.Net.Http.HttpClient())
                    {
                        var bytes = await httpClient.GetByteArrayAsync(CompanyInfo.LogoUrl);
                        if (bytes != null && bytes.Length > 0)
                        {
                            using (var ms = new MemoryStream(bytes))
                            {
                                var img = Image.FromStream(ms);
                                picLogo.Image = new Bitmap(img);
                            }
                        }
                    }
                }
                else
                {
                    picLogo.Image = global::ERP.Properties.Resources.logoPNG;
                }
            }
            catch
            {
                // Keep default logo if custom logo fails to load
            }

            CompanyCetreLoc();
            _homeDashboard?.SetBranding(CompanyInfo.CompanyName, picLogo.Image);
            if (_mdiClient != null)
            {
                _mdiClient.Invalidate();
            }
        }

        private void ApplyPermissions()
        {
            companyInfoToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Settings);
            chartOfAccountToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.ChartOfAccounts);
            detailAccountsToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.DetailAccounts);
            customerInformationToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Customers);
            customerCategoryToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.CustomerCategories);
            supplierInformationToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Vendors);
            bankAccountToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.BankAccounts);
            narrationToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Narrations);
            itemDetailToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.InventoryItems);
            unitIndexToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Units);
            itemCatagoryToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.ItemCategories);
            brandToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Brands);
            hRInfoToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.HRInfo);
            supplyOrderToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.SupplyOrders);
            bomToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.BillOfMaterials);
            
            paymentVoucherToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.PaymentVouchers);
            receiptVoucherToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.ReceiptVouchers);
            journalVoucherToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.JournalVouchers);
            purchaseToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Purchases);
            purchaseReturnToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.PurchaseReturns);
            toolStripMenuItem1.Visible = UserInfo.HasPermission(AppAction.View, AppResource.SaleSupplies);
            customerSupplyRegisterToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.SaleSupplies);
            touchPosToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Sales);
            saleOrderToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Sales);
            saleReturnToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.SaleReturns);
            stockAdjustmentToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.StockAdjustments);
            manufacturingToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Manufacturing);
            bankReconcilationToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.BankReconciliations);
            payrollToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.Payrolls);
            
            // Reports (English / Modern)
            accountStatement2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.AccountStatement);
            accountStatementWithDue2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.AccountStatementWithDue);
            stockBalance2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.StockBalance);
            trialBalance2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.TrialBalance);
            accountBalance2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.AccountBalance);
            itemLedger2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.StockLedger);
            incomeSummary2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.IncomeSummary);
            balanceSheet2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.BalanceSheet);
            customerBill2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.CustomerBill);
            vendorBill2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.VendorBill);
            purchaseSupplyComparison2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.PurchaseSupplyComparison);
            customerBalanceRecovery2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.CustomerBalanceRecovery);
            profitByCustomer2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.ProfitByCustomer);
            profitByItem2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.ProfitByItem);
            saleSummary2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.SaleSummary);
            purchaseSummary2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.PurchaseSummary);
            envelope2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.EnvelopeReport);
            barcode2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.BarcodeReport);
            shipmentLabelTag2ToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.ShipmentLabelReport);
            miscReports2ToolStripMenuItem.Visible = UserInfo.IsOwner || UserInfo.HasPermission(AppAction.View, AppResource.MiscReports) || envelope2ToolStripMenuItem.Visible || barcode2ToolStripMenuItem.Visible || shipmentLabelTag2ToolStripMenuItem.Visible;
            reports2ToolStripMenuItem.Visible = UserInfo.IsOwner ||
                accountStatement2ToolStripMenuItem.Visible || accountStatementWithDue2ToolStripMenuItem.Visible ||
                stockBalance2ToolStripMenuItem.Visible || trialBalance2ToolStripMenuItem.Visible ||
                accountBalance2ToolStripMenuItem.Visible || itemLedger2ToolStripMenuItem.Visible ||
                incomeSummary2ToolStripMenuItem.Visible || balanceSheet2ToolStripMenuItem.Visible ||
                customerBill2ToolStripMenuItem.Visible || vendorBill2ToolStripMenuItem.Visible || purchaseSupplyComparison2ToolStripMenuItem.Visible ||
                customerBalanceRecovery2ToolStripMenuItem.Visible ||
                profitByCustomer2ToolStripMenuItem.Visible || profitByItem2ToolStripMenuItem.Visible ||
                saleSummary2ToolStripMenuItem.Visible || purchaseSummary2ToolStripMenuItem.Visible ||
                miscReports2ToolStripMenuItem.Visible;
            
            configurationToolStripMenuItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.PrinterSettings);
        }

        private void SetupOfflineUi()
        {
            // 1. Offline Mode Amber Banner docked below menuStrip1
            _offlineBanner = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(245, 158, 11), // Amber-500
                Visible = false,
                Padding = new Padding(12, 6, 12, 6)
            };

            _lblOfflineBanner = new Label
            {
                Text = "OFFLINE MODE — Only Touch POS & Sale Billing are available.",
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(12, 8)
            };

            var btnReviewSync = new Button
            {
                Text = "Review / Sync Queue",
                Dock = DockStyle.Right,
                Width = 148,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnReviewSync.FlatAppearance.BorderSize = 0;
            btnReviewSync.Click += (s, e) => OpenOfflineSyncQueue(isAutoPrompt: false);

            var btnTryOnline = new Button
            {
                Text = "Try Go Online",
                Dock = DockStyle.Right,
                Width = 110,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(254, 243, 199),
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnTryOnline.FlatAppearance.BorderSize = 0;
            btnTryOnline.Click += async (s, e) => await TrySwitchOnlineAsync();

            _offlineBanner.Controls.Add(_lblOfflineBanner);
            _offlineBanner.Controls.Add(btnTryOnline);
            _offlineBanner.Controls.Add(btnReviewSync);

            this.Controls.Add(_offlineBanner);
            // Keep menuStrip1 at very top (z-order: higher index docks first)
            this.Controls.SetChildIndex(_offlineBanner, 0);
            menuStrip1.SendToBack();
            statusStrip1.SendToBack();

            // 2. Status bar indicator
            var sep = new ToolStripStatusLabel("  |  ") { ForeColor = Color.FromArgb(148, 163, 184) };
            _stOfflineStatus = new ToolStripStatusLabel
            {
                Text = "● Online",
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                IsLink = false
            };
            _stOfflineStatus.Click += (s, e) => OpenOfflineSyncQueue(isAutoPrompt: false);
            statusStrip1.Items.Add(sep);
            statusStrip1.Items.Add(_stOfflineStatus);

            // 3. Settings menu items
            settingToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());

            _miOfflineSyncQueue = new ToolStripMenuItem("Offline Sync Queue...");
            _miOfflineSyncQueue.Click += (s, e) => OpenOfflineSyncQueue(isAutoPrompt: false);
            settingToolStripMenuItem.DropDownItems.Add(_miOfflineSyncQueue);

            _miToggleOfflineMode = new ToolStripMenuItem("Switch to Offline Mode");
            _miToggleOfflineMode.Click += async (s, e) =>
            {
                if (ApiSession.IsOfflineMode)
                    await TrySwitchOnlineAsync();
                else
                    SwitchToOfflineModeManual();
            };
            settingToolStripMenuItem.DropDownItems.Add(_miToggleOfflineMode);

            _miRefreshOfflineCache = new ToolStripMenuItem("Refresh Offline Catalog Cache");
            _miRefreshOfflineCache.Click += async (s, e) =>
            {
                if (ApiSession.IsOfflineMode)
                {
                    MessageBox.Show("Cannot refresh catalog while in Offline Mode.", "Offline", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try
                {
                    Cursor.Current = Cursors.WaitCursor;
                    await OfflineCacheService.RefreshCatalogAsync();
                    MessageBox.Show("Offline catalog cache updated successfully.", "Cache Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to refresh offline catalog: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    Cursor.Current = Cursors.Default;
                }
            };
            settingToolStripMenuItem.DropDownItems.Add(_miRefreshOfflineCache);
        }

        private void SwitchToOfflineModeManual()
        {
            if (!OfflineStore.HasCatalogCache())
            {
                MessageBox.Show("Please refresh the offline catalog cache while online before switching to Offline Mode.", "No Offline Cache", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Close any open non-sale MDI children before entering Offline Mode
            foreach (Form child in this.MdiChildren)
            {
                if (!(child is frmTouchPOS || child is frmNormalSale || child is frmWandaSale || child is frmConfiguration))
                {
                    child.Close();
                }
            }

            ApiSession.SetOfflineMode(true);
        }

        private async System.Threading.Tasks.Task TrySwitchOnlineAsync()
        {
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                bool reachable = await OfflineSyncService.IsApiReachableAsync(5);
                if (!reachable)
                {
                    MessageBox.Show("Server is still unreachable. Remaining in Offline Mode.", "Still Offline", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int pendingCount = OfflineStore.GetPendingCount();
                if (pendingCount > 0)
                {
                    // Open confirmation dialog so user can authenticate (if needed) and review Sync or Ignore
                    OpenOfflineSyncQueue(isAutoPrompt: false);
                    return;
                }

                if (ApiSession.NeedsOnlineReauth || string.IsNullOrWhiteSpace(ApiSession.AccessToken))
                {
                    // Ask user to log in online via Sync Queue's auth or restart login
                    var ans = MessageBox.Show(
                        "Internet connection is back! To unlock full ERP menus, please sign in with your RetailSuite account now.",
                        "Online Connection Available",
                        MessageBoxButtons.OKCancel,
                        MessageBoxIcon.Information);
                    if (ans == DialogResult.OK)
                    {
                        OpenOfflineSyncQueue(isAutoPrompt: false);
                    }
                    return;
                }

                ApiSession.SetOfflineMode(false);
                _ = OfflineCacheService.RefreshCatalogAsync();
                MessageBox.Show("Switched back to Online Mode.", "Online", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        private void OnOfflineModeChanged(object sender, bool isOffline)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke(new Action(ApplyOfflineModeState)); } catch { }
            }
            else
            {
                ApplyOfflineModeState();
            }
        }

        private void OnApiReachabilityChanged(object sender, bool reachable)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke(new Action(ApplyOfflineModeState)); } catch { }
            }
            else
            {
                ApplyOfflineModeState();
            }
        }

        private void OnPendingCountChanged(object sender, int pendingCount)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke(new Action(UpdateOfflineStatusIndicators)); } catch { }
            }
            else
            {
                UpdateOfflineStatusIndicators();
            }
        }

        private void OnConnectivityRestoredWithPendingSales(object sender, int pendingCount)
        {
            if (this.IsDisposed) return;
            try
            {
                this.BeginInvoke(new Action(() =>
                {
                    if (_isSyncPromptOpen) return;
                    var ans = MessageBox.Show(
                        $"Server connection has been restored and you have {pendingCount} pending offline sale bill(s).\n\nWould you like to open the Sync Confirmation screen to review and Sync or Ignore them?",
                        "Connection Restored — Pending Offline Sales",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);
                    if (ans == DialogResult.Yes)
                    {
                        OpenOfflineSyncQueue(isAutoPrompt: true);
                    }
                }));
            }
            catch { }
        }

        private void OpenOfflineSyncQueue(bool isAutoPrompt)
        {
            if (_isSyncPromptOpen) return;
            _isSyncPromptOpen = true;
            try
            {
                using (var dlg = new frmOfflineSyncQueue())
                {
                    dlg.ShowDialog(this);
                }
                ApplyOfflineModeState();
            }
            finally
            {
                _isSyncPromptOpen = false;
            }
        }

        private void ApplyOfflineModeState()
        {
            bool isOffline = ApiSession.IsOfflineMode;

            // Top-level menus: only Daily Entry (Sale/POS) & Setting remain enabled while offline
            foreach (ToolStripItem topItem in menuStrip1.Items)
            {
                if (topItem == dailyEntryToolStripMenuItem || topItem == settingToolStripMenuItem)
                {
                    topItem.Enabled = true;
                }
                else
                {
                    topItem.Enabled = !isOffline;
                }
            }

            // Inside Daily Entry: only Touch POS and Sale Billing remain enabled while offline
            foreach (ToolStripItem subItem in dailyEntryToolStripMenuItem.DropDownItems)
            {
                if (subItem is ToolStripSeparator) continue;
                if (subItem == touchPosToolStripMenuItem || subItem == saleOrderToolStripMenuItem)
                {
                    subItem.Enabled = true;
                }
                else
                {
                    subItem.Enabled = !isOffline;
                }
            }

            // Re-apply permissions when returning to Online Mode
            if (!isOffline)
            {
                ApplyPermissions();
            }

            if (_miToggleOfflineMode != null)
            {
                _miToggleOfflineMode.Text = isOffline ? "Switch to Online Mode..." : "Switch to Offline Mode";
                // Only allow entering Offline Mode when the server is NOT reachable
                _miToggleOfflineMode.Enabled = isOffline || !OfflineSyncService.IsLastKnownApiReachable;
            }

            if (_miRefreshOfflineCache != null)
                _miRefreshOfflineCache.Enabled = !isOffline;

            if (_offlineBanner != null)
                _offlineBanner.Visible = isOffline;

            UpdateOfflineStatusIndicators();
            RefreshModernNavigation();
        }

        private void UpdateOfflineStatusIndicators()
        {
            int pending = OfflineStore.GetPendingCount();
            string term = OfflineVoucherGenerator.GetTerminalCode();

            if (_lblOfflineBanner != null)
            {
                _lblOfflineBanner.Text = $"OFFLINE MODE — Terminal {term}  |  Only Touch POS & Sale Billing are enabled  |  Pending Bills: {pending}";
            }

            if (_stOfflineStatus != null)
            {
                if (ApiSession.IsOfflineMode)
                {
                    _stOfflineStatus.Text = pending > 0 ? $"● Offline ({term} • {pending} pending)" : $"● Offline ({term})";
                    _stOfflineStatus.ForeColor = Color.FromArgb(251, 191, 36); // Amber-400
                }
                else
                {
                    _stOfflineStatus.Text = pending > 0 ? $"● Online ({pending} offline bill(s) pending review)" : "● Online";
                    _stOfflineStatus.ForeColor = pending > 0 ? Color.FromArgb(251, 191, 36) : Color.FromArgb(52, 211, 153);
                }
            }

            if (_miOfflineSyncQueue != null)
            {
                _miOfflineSyncQueue.Text = pending > 0 ? $"Offline Sync Queue ({pending} Pending)..." : "Offline Sync Queue...";
            }
        }

        private void customerInformationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmCustomerInfo cus = new frmCustomerInfo();
            OpenWorkspaceForm(cus);
        }

        private void paymentVoucherToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmPayments frm = new frmPayments();
            OpenWorkspaceForm(frm);

        }

        private void narrationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmNarration narr = new frmNarration();
            OpenWorkspaceForm(narr);
        }

        private void receiptVoucherToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmReceipt frm = new frmReceipt();
            OpenWorkspaceForm(frm);
        }

        private void supplyOrderToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmSupplyOrder frm = new frmSupplyOrder();
            OpenWorkspaceForm(frm);
        }



        private void unitsToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }

        private void itemDetailToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmItemDetail frm = new frmItemDetail();
            OpenWorkspaceForm(frm);
        }



        public void OpenTouchPosForm()
        {
            if (Application.OpenForms["frmTouchPOS"] != null)
            {
                Application.OpenForms["frmTouchPOS"].Focus();
            }
            else
            {
                frmTouchPOS frm = new frmTouchPOS();
                OpenWorkspaceForm(frm);
            }
        }

        private void touchPosToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenTouchPosForm();
        }

        private void OpenSaleForm()
        {
            if (ApiSession.HasVariablePackFeature)
            {
                frmWandaSale frm = new frmWandaSale();
                OpenWorkspaceForm(frm);
            }
            else
            {
                frmNormalSale frm = new frmNormalSale();
                OpenWorkspaceForm(frm);
            }
        }

        private void saleOrderToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenSaleForm();
        }




        private void unitIndexToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmUnits frm = new frmUnits();
            OpenWorkspaceForm(frm);
        }

        private void accountStatement2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.ReportViewer viewer = new ERP.Reporting.ReportViewer();
            OpenWorkspaceForm(viewer);
        }

        private void accountStatementWithDue2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.ReportViewer viewer = new ERP.Reporting.ReportViewer(ERP.Reporting.ReportViewerMode.AccountStatementWithDue);
            OpenWorkspaceForm(viewer);
        }

        private void stockBalance2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.StockBalanceViewer viewer = new ERP.Reporting.StockBalanceViewer();
            OpenWorkspaceForm(viewer);
        }

        private void trialBalance2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.TrialBalanceViewer viewer = new ERP.Reporting.TrialBalanceViewer();
            OpenWorkspaceForm(viewer);
        }

        private void accountBalance2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.AccountBalanceViewer viewer = new ERP.Reporting.AccountBalanceViewer();
            OpenWorkspaceForm(viewer);
        }

        private void itemLedger2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.ItemLedgerViewer viewer = new ERP.Reporting.ItemLedgerViewer();
            OpenWorkspaceForm(viewer);
        }

        private void incomeSummary2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.IncomeSummaryViewer viewer = new ERP.Reporting.IncomeSummaryViewer();
            OpenWorkspaceForm(viewer);
        }

        private void balanceSheet2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.BalanceSheetViewer viewer = new ERP.Reporting.BalanceSheetViewer();
            OpenWorkspaceForm(viewer);
        }

        private void customerBill2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ApiSession.HasVariablePackFeature)
            {
                ERP.Reporting.WandaCustomerBillViewer viewer = new ERP.Reporting.WandaCustomerBillViewer();
                OpenWorkspaceForm(viewer);
            }
            else
            {
                ERP.Reporting.NormalCustomerBillViewer viewer = new ERP.Reporting.NormalCustomerBillViewer();
                OpenWorkspaceForm(viewer);
            }
        }

        private void vendorBill2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ApiSession.HasVariablePackFeature)
            {
                ERP.Reporting.WandaVendorBillViewer viewer = new ERP.Reporting.WandaVendorBillViewer();
                OpenWorkspaceForm(viewer);
            }
            else
            {
                ERP.Reporting.NormalVendorBillViewer viewer = new ERP.Reporting.NormalVendorBillViewer();
                OpenWorkspaceForm(viewer);
            }
        }

        private void purchaseSupplyComparison2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.PurchaseSupplyComparisonViewer viewer = new ERP.Reporting.PurchaseSupplyComparisonViewer();
            OpenWorkspaceForm(viewer);
        }

        private void customerBalanceRecovery2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.CustomerBalanceRecoveryViewer viewer = new ERP.Reporting.CustomerBalanceRecoveryViewer();
            OpenWorkspaceForm(viewer);
        }

        private void profitByCustomer2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.ProfitByCustomerViewer viewer = new ERP.Reporting.ProfitByCustomerViewer();
            OpenWorkspaceForm(viewer);
        }

        private void profitByItem2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.ProfitByItemViewer viewer = new ERP.Reporting.ProfitByItemViewer();
            OpenWorkspaceForm(viewer);
        }

        private void saleSummary2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.SaleSummaryViewer viewer = new ERP.Reporting.SaleSummaryViewer();
            OpenWorkspaceForm(viewer);
        }

        private void purchaseSummary2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.PurchaseSummaryViewer viewer = new ERP.Reporting.PurchaseSummaryViewer();
            OpenWorkspaceForm(viewer);
        }

        private void envelope2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.EnvelopeViewer viewer = new ERP.Reporting.EnvelopeViewer();
            OpenWorkspaceForm(viewer);
        }

        private void barcode2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.BarcodeViewer viewer = new ERP.Reporting.BarcodeViewer();
            OpenWorkspaceForm(viewer);
        }

        private void shipmentLabelTag2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ERP.Reporting.ShipmentTagViewer viewer = new ERP.Reporting.ShipmentTagViewer();
            OpenWorkspaceForm(viewer);
        }

        private void OpenPurchaseForm()
        {
            if (ApiSession.HasVariablePackFeature)
            {
                frmWandaPurchase frm = new frmWandaPurchase();
                OpenWorkspaceForm(frm);
            }
            else
            {
                frmNormalPurchase frm = new frmNormalPurchase();
                OpenWorkspaceForm(frm);
            }
        }

        private void purchaseToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenPurchaseForm();
        }

        private void frmMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            ApiSession.OfflineModeChanged -= OnOfflineModeChanged;
            OfflineSyncService.PendingCountChanged -= OnPendingCountChanged;
            OfflineSyncService.ConnectivityRestoredWithPendingSales -= OnConnectivityRestoredWithPendingSales;
            OfflineSyncService.ApiReachabilityChanged -= OnApiReachabilityChanged;
            OfflineSyncService.StopMonitor();

            Application.Exit();
        }



        private void journalVoucherToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmJournalVoucher frm = new frmJournalVoucher();
            OpenWorkspaceForm(frm);
        }

        private void frmMain_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.X)
            {
                if (MessageBox.Show("Are you sure?" + Environment.NewLine + "You want to exit this...!", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    Application.Exit();
                }
            }
            else if (e.KeyCode == Keys.F4)
            {
                OpenTouchPosForm();
            }
            else if (e.KeyCode == Keys.F12)
            {
                OpenSaleForm();
            }
            else if (e.KeyCode == Keys.F11)
            {
                OpenPurchaseForm();
            }
            else if (e.KeyCode == Keys.F8)
            {
                if ((Application.OpenForms["frmChartOfAcc"]) != null)
                    Application.OpenForms["frmChartOfAcc"].Focus();
                else
                {
                    frmChartOfAcc frm = new frmChartOfAcc();
                    OpenWorkspaceForm(frm);
                }
            }
        }

        private void itemLedgerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var frm = new ERP.Reporting.ItemLedgerViewer();
            OpenWorkspaceForm(frm);
        }

        private void incomeSummeryToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var frm = new ERP.Reporting.IncomeSummaryViewer();
            OpenWorkspaceForm(frm);
        }

        private void balanceSheetToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var frm = new ERP.Reporting.BalanceSheetViewer();
            OpenWorkspaceForm(frm);
        }

        private void supplierInformationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmSupplierInfo supp = new frmSupplierInfo();
            OpenWorkspaceForm(supp);
        }

        private void bankAccountToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmBankInfo bank = new frmBankInfo();
            OpenWorkspaceForm(bank);
        }

        private void monthlyInstallmentsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var frm = new ERP.Reporting.CustomerBalanceRecoveryViewer();
            OpenWorkspaceForm(frm);
        }

        private void frmMain_SizeChanged(object sender, EventArgs e)
        {


        }

        private void bankReconcilationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmBankReconcilation frm = new frmBankReconcilation();
            OpenWorkspaceForm(frm);
        }

        private void accountStatementToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            var frm = new ERP.Reporting.UrduReportViewer(ERP.Reporting.Documents.UrduReportType.AccountStatement);
            OpenWorkspaceForm(frm);
        }

        private void balanceSheetToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            var frm = new ERP.Reporting.UrduReportViewer(ERP.Reporting.Documents.UrduReportType.BalanceSheet);
            OpenWorkspaceForm(frm);
        }

        private void customerBillToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var frm = new ERP.Reporting.UrduReportViewer(ERP.Reporting.Documents.UrduReportType.CustomerBill);
            OpenWorkspaceForm(frm);
        }

        private void itemCatagoryToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmItemCatagory frm = new frmItemCatagory();
            OpenWorkspaceForm(frm);
        }

        private void customerCategoryToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var frm = new ERP.Forms.frmCustomerCategory();
            OpenWorkspaceForm(frm);
        }

        private void brandToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var frm = new ERP.Forms.frmBrand();
            OpenWorkspaceForm(frm);
        }

        private void configurationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Forms.frmConfiguration frm = new Forms.frmConfiguration();
            OpenWorkspaceForm(frm);
        }





        private void detailAccountsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmChartOfAccLvl5 frm = new frmChartOfAccLvl5();
            OpenWorkspaceForm(frm);
        }

        private void pictureBox5_Click(object sender, EventArgs e)
        {
            frmChartOfAccLvl5 frm = new frmChartOfAccLvl5();
            OpenWorkspaceForm(frm);
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            OpenSaleForm();
        }

        private void pictureBox3_Click(object sender, EventArgs e)
        {
            OpenPurchaseForm();
        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {
            frmReceipt frm = new frmReceipt();
            OpenWorkspaceForm(frm);
        }

        private void pictureBox4_Click(object sender, EventArgs e)
        {
            frmPayments frm = new frmPayments();
            OpenWorkspaceForm(frm);
        }

        private void pictureBox6_Click(object sender, EventArgs e)
        {
            frmJournalVoucher frm = new frmJournalVoucher();
            OpenWorkspaceForm(frm);
        }

        private void pictureBox7_Click(object sender, EventArgs e)
        {
            frmBankReconcilation frm = new frmBankReconcilation();
            OpenWorkspaceForm(frm);
        }

        private void label2_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("http://www.bizgrip.somee.com");
        }

        private void pictureBox7_Click_1(object sender, EventArgs e)
        {
            frmItemDetail frm = new frmItemDetail();
            OpenWorkspaceForm(frm);
        }

        private void stockAdjustmentToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ApiSession.HasVariablePackFeature)
            {
                frmWandaStockAdjustment frm = new frmWandaStockAdjustment();
                OpenWorkspaceForm(frm);
            }
            else
            {
                frmNormalStockAdjustment frm = new frmNormalStockAdjustment();
                OpenWorkspaceForm(frm);
            }
        }

        private void manufacturingToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmManufacturing frm = new frmManufacturing();
            OpenWorkspaceForm(frm);
        }

        private void bomToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmBOM frm = new frmBOM();
            OpenWorkspaceForm(frm);
        }


        private void changePasswordToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Forms.frmChangepassword frm = new Forms.frmChangepassword();
            OpenWorkspaceForm(frm);
        }

        private void companyInfoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Forms.frmCompanyInfo frm = new Forms.frmCompanyInfo();
            OpenWorkspaceForm(frm);
        }

        private void saleReturnToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ApiSession.HasVariablePackFeature)
            {
                frmWandaSaleReturn frm = new frmWandaSaleReturn();
                OpenWorkspaceForm(frm);
            }
            else
            {
                frmNormalSaleReturn frm = new frmNormalSaleReturn();
                OpenWorkspaceForm(frm);
            }
        }

        private void purchaseReturnToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ApiSession.HasVariablePackFeature)
            {
                frmWandaPurchaseReturn frm = new frmWandaPurchaseReturn();
                OpenWorkspaceForm(frm);
            }
            else
            {
                frmNormalPurchaseReturn frm = new frmNormalPurchaseReturn();
                OpenWorkspaceForm(frm);
            }
        }

        private void hRInfoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Forms.frmHRInfo frm = new Forms.frmHRInfo();
            OpenWorkspaceForm(frm);
        }

        private void payrollToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmPayRoll frm = new frmPayRoll();
            OpenWorkspaceForm(frm);
        }

        private void frmMainMenu_Shown(object sender, EventArgs e)
        {
            MainPait();
        }

        private void MainPait()
        {
            if (this.Controls.Contains(panel1))
            {
                this.Controls.Remove(panel1);
            }
            if (_mdiClient != null)
            {
                _mdiClient.Invalidate();
            }
        }

        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {
            if (ApiSession.HasVariablePackFeature)
            {
                frmWandaSaleSupply frm = new frmWandaSaleSupply();
                OpenWorkspaceForm(frm);
            }
            else
            {
                frmNormalSaleSupply frm = new frmNormalSaleSupply();
                OpenWorkspaceForm(frm);
            }
        }

        private void customerSupplyRegisterToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ApiSession.HasVariablePackFeature)
            {
                frmWandaCustomerSupplyRegister frm = new frmWandaCustomerSupplyRegister();
                OpenWorkspaceForm(frm);
            }
            else
            {
                frmNormalCustomerSupplyRegister frm = new frmNormalCustomerSupplyRegister();
                OpenWorkspaceForm(frm);
            }
        }

        private void supplyOrderToolStripMenuItem_Click_1(object sender, EventArgs e)
        {
            frmSupplyOrder frm = new frmSupplyOrder();
            OpenWorkspaceForm(frm);
        }

        private void SetupMobileShopMenu()
        {
            try
            {
                var mobileMenu = new ToolStripMenuItem("Devices & Repairs");

                var repairJobItem = new ToolStripMenuItem("Repair Job Card");
                repairJobItem.Click += (s, e) =>
                {
                    var frm = new ERP.Forms.frmRepairJob();
                    OpenWorkspaceForm(frm);
                };

                var imeiStockItem = new ToolStripMenuItem("IMEI Stock Ledger");
                imeiStockItem.Click += (s, e) =>
                {
                    var frm = new ERP.Forms.frmImeiStock();
                    OpenWorkspaceForm(frm);
                };

                var imeiHistoryItem = new ToolStripMenuItem("IMEI Search & Timeline");
                imeiHistoryItem.Click += (s, e) =>
                {
                    var frm = new ERP.Forms.frmImeiHistory();
                    OpenWorkspaceForm(frm);
                };

                repairJobItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.RepairJobs);
                imeiStockItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.ImeiStock);
                imeiHistoryItem.Visible = UserInfo.HasPermission(AppAction.View, AppResource.ImeiStock);

                mobileMenu.DropDownItems.Add(repairJobItem);
                mobileMenu.DropDownItems.Add(new ToolStripSeparator());
                mobileMenu.DropDownItems.Add(imeiStockItem);
                mobileMenu.DropDownItems.Add(imeiHistoryItem);

                mobileMenu.Visible = UserInfo.IsOwner ||
                    repairJobItem.Visible || imeiStockItem.Visible || imeiHistoryItem.Visible;

                int index = menuStrip1.Items.IndexOf(dailyEntryToolStripMenuItem);
                if (index >= 0)
                    menuStrip1.Items.Insert(index + 1, mobileMenu);
                else
                    menuStrip1.Items.Add(mobileMenu);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error setting up Mobile Shop menu: " + ex.Message);
            }
        }

        private void SetupDailyStockClosingMenu()
        {
            try
            {
                var closingItem = new ToolStripMenuItem("Daily Stock Closing");
                closingItem.Click += (s, e) =>
                {
                    var frm = new ERP.Forms.frmDailyStockClosing();
                    OpenWorkspaceForm(frm);
                };
                closingItem.Visible = UserInfo.IsOwner || UserInfo.HasPermission(AppAction.View, AppResource.Sales);

                int adjIndex = dailyEntryToolStripMenuItem.DropDownItems.IndexOf(stockAdjustmentToolStripMenuItem);
                if (adjIndex >= 0)
                    dailyEntryToolStripMenuItem.DropDownItems.Insert(adjIndex + 1, closingItem);
                else
                    dailyEntryToolStripMenuItem.DropDownItems.Add(closingItem);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error setting up Daily Stock Closing menu: " + ex.Message);
            }
        }

        /// <summary>
        /// Opens the appropriate voucher transaction form as an MDI child window and loads the voucher by number.
        /// Supports PV, RV, JV, SL, PU, SR, PR, SA, SS, MF prefixes, with Wanda / Non-Wanda feature awareness.
        /// </summary>
        public async System.Threading.Tasks.Task OpenVoucherWindowAsync(string rawVoucherNo)
        {
            if (string.IsNullOrWhiteSpace(rawVoucherNo)) return;

            string trimmed = rawVoucherNo.Trim();
            string prefix = string.Empty;
            string cleanNo = trimmed;

            int dashIdx = trimmed.IndexOf('-');
            if (dashIdx > 0)
            {
                prefix = trimmed.Substring(0, dashIdx).ToUpperInvariant();
                cleanNo = trimmed.Substring(dashIdx + 1).Trim();
            }
            else
            {
                int slashIdx = trimmed.IndexOf('/');
                if (slashIdx > 0)
                {
                    prefix = trimmed.Substring(0, slashIdx).ToUpperInvariant();
                    cleanNo = trimmed.Substring(slashIdx + 1).Trim();
                }
                else
                {
                    var match = System.Text.RegularExpressions.Regex.Match(trimmed, @"^([A-Za-z]+)\s*(\d+)$");
                    if (match.Success)
                    {
                        prefix = match.Groups[1].Value.ToUpperInvariant();
                        cleanNo = match.Groups[2].Value;
                    }
                }
            }

            try
            {
                Cursor.Current = Cursors.WaitCursor;

                if (this.WindowState == FormWindowState.Minimized)
                {
                    this.WindowState = FormWindowState.Normal;
                }
                this.Activate();

                switch (prefix)
                {
                    case "PV":
                    case "CPV":
                    case "BPV":
                        {
                            var frm = new frmPayments();
                            OpenWorkspaceForm(frm);
                            await frm.FillPaymentAsync(cleanNo);
                            frm.BringToFront();
                            frm.Activate();
                            break;
                        }
                    case "RV":
                    case "CRV":
                    case "BRV":
                        {
                            var frm = new frmReceipt();
                            OpenWorkspaceForm(frm);
                            await frm.FillReceiptAsync(cleanNo);
                            frm.BringToFront();
                            frm.Activate();
                            break;
                        }
                    case "JV":
                        {
                            var frm = new frmJournalVoucher();
                            OpenWorkspaceForm(frm);
                            await frm.FillJournalAsync(cleanNo);
                            frm.BringToFront();
                            frm.Activate();
                            break;
                        }
                    case "SL":
                    case "SI":
                        {
                            if (ApiSession.HasVariablePackFeature)
                            {
                                var frm = new frmWandaSale();
                                OpenWorkspaceForm(frm);
                                await frm.FillSaleAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            else
                            {
                                var frm = new frmNormalSale();
                                OpenWorkspaceForm(frm);
                                await frm.FillSaleAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            break;
                        }
                    case "PU":
                    case "PI":
                        {
                            if (ApiSession.HasVariablePackFeature)
                            {
                                var frm = new frmWandaPurchase();
                                OpenWorkspaceForm(frm);
                                await frm.FillPurchaseAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            else
                            {
                                var frm = new frmNormalPurchase();
                                OpenWorkspaceForm(frm);
                                await frm.FillPurchaseAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            break;
                        }
                    case "SR":
                        {
                            if (ApiSession.HasVariablePackFeature)
                            {
                                var frm = new frmWandaSaleReturn();
                                OpenWorkspaceForm(frm);
                                await frm.FillSaleAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            else
                            {
                                var frm = new frmNormalSaleReturn();
                                OpenWorkspaceForm(frm);
                                await frm.FillSaleAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            break;
                        }
                    case "PR":
                        {
                            if (ApiSession.HasVariablePackFeature)
                            {
                                var frm = new frmWandaPurchaseReturn();
                                OpenWorkspaceForm(frm);
                                await frm.FillPurchaseAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            else
                            {
                                var frm = new frmNormalPurchaseReturn();
                                OpenWorkspaceForm(frm);
                                await frm.FillPurchaseAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            break;
                        }
                    case "SA":
                        {
                            if (ApiSession.HasVariablePackFeature)
                            {
                                var frm = new frmWandaStockAdjustment();
                                OpenWorkspaceForm(frm);
                                await frm.FillSaleAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            else
                            {
                                var frm = new frmNormalStockAdjustment();
                                OpenWorkspaceForm(frm);
                                await frm.FillSaleAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            break;
                        }
                    case "SS":
                    case "SP":
                        {
                            if (ApiSession.HasVariablePackFeature)
                            {
                                var frm = new frmWandaSaleSupply();
                                OpenWorkspaceForm(frm);
                                await frm.FillSaleAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            else
                            {
                                var frm = new frmNormalSaleSupply();
                                OpenWorkspaceForm(frm);
                                await frm.FillSaleAsync(cleanNo);
                                frm.BringToFront();
                                frm.Activate();
                            }
                            break;
                        }
                    case "MF":
                        {
                            var frm = new frmManufacturing();
                            OpenWorkspaceForm(frm);
                            await frm.LoadVoucherDetailAsync(cleanNo);
                            frm.BringToFront();
                            frm.Activate();
                            break;
                        }
                    default:
                        MessageBox.Show("Unknown or unsupported voucher format: " + rawVoucherNo, "Voucher Navigation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to open voucher " + rawVoucherNo + ": " + ex.Message, "Voucher Navigation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }
    }






}


