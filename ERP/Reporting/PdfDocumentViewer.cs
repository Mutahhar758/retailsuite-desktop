using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using ERP.Reporting.Documents;
using ERP.Services.Legacy;
using Microsoft.Web.WebView2.WinForms;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Color = System.Drawing.Color;
using Size = System.Drawing.Size;

namespace ERP.Reporting
{
    /// <summary>
    /// Reusable WebView2 PDF preview and direct print viewer for any QuestPDF IDocument.
    /// Replaces legacy Crystal Reports frmReportView.
    /// </summary>
    public class PdfDocumentViewer : Form
    {
        private readonly IDocument _document;
        private readonly string _defaultPrinterName;
        private WebView2 _webView;
        private Label _lblStatus;
        private string _pdfPath;

        public PdfDocumentViewer(string title, IDocument document, string defaultPrinterName = null)
        {
            _document = document ?? throw new ArgumentNullException(nameof(document));
            _defaultPrinterName = defaultPrinterName;
            InitializeUi(title ?? "Report Preview");
        }

        public static void ShowPreviewDialog(string title, IDocument document, string defaultPrinterName = null, IWin32Window owner = null)
        {
            using (var viewer = new PdfDocumentViewer(title, document, defaultPrinterName))
            {
                if (owner != null) viewer.ShowDialog(owner);
                else viewer.ShowDialog();
            }
        }

        public static void PrintDirect(IDocument document, string printerName = null)
        {
            SaleReceiptDocument.PrintDirectToPrinter(document, printerName);
        }

        private void InitializeUi(string title)
        {
            Text = title;
            Size = new Size(1020, 760);
            MinimumSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(248, 250, 252);

            var topBar = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Color.White, Padding = new Padding(12, 8, 12, 8) };
            var lblTitle = new Label { Text = title, AutoSize = true, Location = new Point(14, 15), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };

            var btnPrint = CreateToolbarButton("Quick Print", Color.FromArgb(37, 99, 235), Color.White);
            btnPrint.Dock = DockStyle.Right;
            btnPrint.Click += async (s, e) =>
            {
                btnPrint.Enabled = false;
                _lblStatus.Text = "Sending to printer...";
                try
                {
                    await Task.Run(() => SaleReceiptDocument.PrintDirectToPrinter(_document, _defaultPrinterName));
                    _lblStatus.Text = "Sent to printer.";
                }
                catch (Exception ex)
                {
                    _lblStatus.Text = "Print failed.";
                    MessageBox.Show("Print failed: " + ex.Message, "Print Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally { btnPrint.Enabled = true; }
            };

            var btnSave = CreateToolbarButton("Save PDF", Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnSave.Dock = DockStyle.Right;
            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrEmpty(_pdfPath) || !File.Exists(_pdfPath)) return;
                using (var sfd = new SaveFileDialog { Filter = "PDF Files (*.pdf)|*.pdf", FileName = SanitizeFileName(title) + ".pdf" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        File.Copy(_pdfPath, sfd.FileName, true);
                        _lblStatus.Text = "Saved to " + sfd.FileName;
                    }
                }
            };

            _lblStatus = new Label { Text = "Rendering PDF...", Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0), BackColor = Color.FromArgb(241, 245, 249), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 8.5f) };

            topBar.Controls.Add(lblTitle);
            topBar.Controls.Add(btnSave);
            topBar.Controls.Add(btnPrint);

            _webView = new WebView2 { Dock = DockStyle.Fill };

            Controls.Add(_webView);
            Controls.Add(topBar);
            Controls.Add(_lblStatus);

            Load += async (s, e) => await RenderAndLoadAsync();
            FormClosed += (s, e) =>
            {
                try { if (!string.IsNullOrEmpty(_pdfPath) && File.Exists(_pdfPath)) File.Delete(_pdfPath); } catch { }
            };
        }

        private async Task RenderAndLoadAsync()
        {
            try
            {
                _pdfPath = Path.Combine(Path.GetTempPath(), $"RS_{Guid.NewGuid():N}.pdf");
                await Task.Run(() => _document.GeneratePdf(_pdfPath));
                await _webView.EnsureCoreWebView2Async();
                _webView.CoreWebView2.Navigate(new Uri(_pdfPath).AbsoluteUri);
                _lblStatus.Text = "Ready.";
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Error: " + ex.Message;
                MessageBox.Show("Unable to render PDF preview: " + ex.Message, "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Button CreateToolbarButton(string text, System.Drawing.Color back, System.Drawing.Color fore)
        {
            var btn = new Button
            {
                Text = text,
                Width = 104,
                FlatStyle = FlatStyle.Flat,
                BackColor = back,
                ForeColor = fore,
                Cursor = Cursors.Hand,
                Margin = new Padding(6, 0, 0, 0),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }
    }

    /// <summary>
    /// Parameterized WebView2 + QuestPDF viewer for Urdu RTL reports (Account Statement, Balance Sheet, Customer Bill).
    /// Replaces the Urdu branches of legacy frmReportParameters.
    /// </summary>
    public class UrduReportViewer : Form
    {
        private readonly UrduReportType _reportType;
        private readonly ChartOfAccountApiService _coaService = new ChartOfAccountApiService();
        private ComboBox _cmbAccount;
        private DateTimePicker _dtpFrom;
        private DateTimePicker _dtpTo;
        private WebView2 _webView;
        private Label _lblStatus;
        private string _pdfPath;
        private IDocument _lastDoc;

        public UrduReportViewer(UrduReportType reportType)
        {
            _reportType = reportType;
            InitializeUi();
        }

        private void InitializeUi()
        {
            Text = _reportType == UrduReportType.BalanceSheet ? "Balance Sheet (Urdu)"
                : _reportType == UrduReportType.CustomerBill ? "Customer Bill (Urdu)"
                : "Account Statement (Urdu)";
            Size = new Size(1120, 780);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(248, 250, 252);

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, BackColor = Color.White, Padding = new Padding(12, 12, 12, 8), WrapContents = false };

            if (_reportType != UrduReportType.BalanceSheet)
            {
                top.Controls.Add(new Label { Text = "Account:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
                _cmbAccount = new ComboBox { Width = 260, DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
                top.Controls.Add(_cmbAccount);

                top.Controls.Add(new Label { Text = "From:", AutoSize = true, Margin = new Padding(10, 6, 4, 0) });
                _dtpFrom = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-30) };
                top.Controls.Add(_dtpFrom);
            }

            top.Controls.Add(new Label { Text = _reportType == UrduReportType.BalanceSheet ? "As On:" : "To:", AutoSize = true, Margin = new Padding(10, 6, 4, 0) });
            _dtpTo = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            top.Controls.Add(_dtpTo);

            var btnLoad = new Button { Text = "Generate", Width = 96, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, Margin = new Padding(12, 0, 0, 0) };
            btnLoad.FlatAppearance.BorderSize = 0;
            btnLoad.Click += async (s, e) => await GenerateAsync();
            top.Controls.Add(btnLoad);

            var btnPrint = new Button { Text = "Print", Width = 80, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(241, 245, 249), ForeColor = Color.FromArgb(15, 23, 42), Margin = new Padding(6, 0, 0, 0) };
            btnPrint.FlatAppearance.BorderSize = 0;
            btnPrint.Click += async (s, e) =>
            {
                if (_lastDoc == null) return;
                await Task.Run(() => SaleReceiptDocument.PrintDirectToPrinter(_lastDoc, ConfigInfo.A4PrinterName));
            };
            top.Controls.Add(btnPrint);

            _lblStatus = new Label { Text = "Select parameters and click Generate.", Dock = DockStyle.Bottom, Height = 24, Padding = new Padding(12, 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.FromArgb(241, 245, 249) };
            _webView = new WebView2 { Dock = DockStyle.Fill };

            Controls.Add(_webView);
            Controls.Add(top);
            Controls.Add(_lblStatus);

            Load += async (s, e) =>
            {
                if (_cmbAccount != null)
                {
                    try
                    {
                        var accounts = await _coaService.GetDetailAccountsAsync();
                        var dt = new DataTable();
                        dt.Columns.Add("Code", typeof(string));
                        dt.Columns.Add("Title", typeof(string));
                        if (accounts != null)
                        {
                            foreach (var acc in accounts)
                                dt.Rows.Add(acc.Account, acc.Title);
                        }
                        _cmbAccount.DisplayMember = "Title";
                        _cmbAccount.ValueMember = "Code";
                        _cmbAccount.DataSource = dt;
                    }
                    catch { }
                }
                if (_reportType == UrduReportType.BalanceSheet)
                    await GenerateAsync();
            };
        }

        private async Task GenerateAsync()
        {
            try
            {
                _lblStatus.Text = "Loading report...";
                string accCode = _cmbAccount?.SelectedValue?.ToString() ?? "";
                string accTitle = _cmbAccount?.Text ?? "";
                DateTime from = _dtpFrom?.Value ?? _dtpTo.Value;
                DateTime to = _dtpTo.Value;

                DataTable dt = await Task.Run(() =>
                {
                    if (_reportType == UrduReportType.BalanceSheet)
                        return ReportQuery.BalanceSheet(to);
                    if (_reportType == UrduReportType.CustomerBill)
                        return ReportQuery.CustomerBill(accCode, from, to, "VoucherDate", false).Tables[0];
                    return ReportQuery.AccountStatement(accCode, from, to, "VoucherDate");
                });

                _lastDoc = new UrduReportDocument(_reportType, CompanyInfo.UrCompanyName, accTitle, from, to, dt);
                _pdfPath = Path.Combine(Path.GetTempPath(), $"RS_UR_{Guid.NewGuid():N}.pdf");
                await Task.Run(() => _lastDoc.GeneratePdf(_pdfPath));
                await _webView.EnsureCoreWebView2Async();
                _webView.CoreWebView2.Navigate(new Uri(_pdfPath).AbsoluteUri);
                _lblStatus.Text = $"Loaded {dt?.Rows.Count ?? 0} rows.";
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Error: " + ex.Message;
                MessageBox.Show("Failed to generate Urdu report: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
