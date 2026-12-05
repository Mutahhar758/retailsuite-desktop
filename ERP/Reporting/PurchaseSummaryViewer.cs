using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClosedXML.Excel;
using CsvHelper;
using ERP.Services.Legacy;
using Microsoft.Web.WebView2.WinForms;

namespace ERP.Reporting
{
    public class PurchaseSummaryViewer : Form
    {
        private readonly ReportsApiService _reportsApiService;

        private Panel pnlTopBar;
        private DateTimePicker dtpFrom;
        private DateTimePicker dtpTo;
        private ComboBox cmbGroupBy;
        private Button btnPresetMonth;
        private Button btnPresetYear;
        private Button btnGenerate;
        private Button btnExportExcel;
        private Button btnExportCsv;
        private Button btnPrint;
        private Label lblStatus;
        private ProgressBar prgLoading;
        private WebView2 webView;

        private PurchaseSummaryDto _currentResult;
        private string _currentPdfPath;
        private bool _isWebViewReady = false;

        public PurchaseSummaryViewer()
        {
            _reportsApiService = new ReportsApiService();
            InitializeComponentCodeFirst();
        }

        private void InitializeComponentCodeFirst()
        {
            this.Text = "Purchase Summary (Day-wise / Month-wise)";
            this.Size = new Size(1320, 840);
            this.MinimumSize = new Size(1040, 640);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            this.BackColor = Color.FromArgb(248, 250, 252);

            pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.White,
                Padding = new Padding(12, 8, 12, 8)
            };
            pnlTopBar.Paint += (s, pe) =>
            {
                pe.Graphics.DrawLine(new Pen(Color.FromArgb(226, 232, 240), 1), 0, pnlTopBar.Height - 1, pnlTopBar.Width, pnlTopBar.Height - 1);
            };

            var lblFrom = CreateHeaderLabel("FROM DATE", 16, 10);
            dtpFrom = new DateTimePicker
            {
                Location = new Point(16, 30),
                Width = 110,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd-MMM-yyyy",
                Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)
            };

            var lblTo = CreateHeaderLabel("TO DATE", 136, 10);
            dtpTo = new DateTimePicker
            {
                Location = new Point(136, 30),
                Width = 110,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd-MMM-yyyy",
                Value = DateTime.Today
            };

            var lblGroup = CreateHeaderLabel("GROUP BY", 256, 10);
            cmbGroupBy = new ComboBox
            {
                Location = new Point(256, 30),
                Width = 105,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbGroupBy.Items.Add("Day-wise");
            cmbGroupBy.Items.Add("Month-wise");
            cmbGroupBy.SelectedIndex = 0;
            cmbGroupBy.SelectedIndexChanged += async (s, e) =>
            {
                if (_isWebViewReady) await LoadAndRenderReportAsync();
            };

            btnPresetMonth = CreatePresetButton("Month", 372, 29, async () =>
            {
                dtpFrom.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                dtpTo.Value = DateTime.Today;
                await LoadAndRenderReportAsync();
            });

            btnPresetYear = CreatePresetButton("This Year", 434, 29, async () =>
            {
                dtpFrom.Value = new DateTime(DateTime.Today.Year, 1, 1);
                dtpTo.Value = DateTime.Today;
                await LoadAndRenderReportAsync();
            });

            btnGenerate = new Button
            {
                Text = "Generate",
                Location = new Point(512, 27),
                Size = new Size(92, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(79, 70, 229),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnGenerate.FlatAppearance.BorderSize = 0;
            btnGenerate.Click += async (s, e) => await LoadAndRenderReportAsync();

            btnExportExcel = CreateActionButton("Excel", 614, 27, Color.FromArgb(21, 128, 61));
            btnExportExcel.Click += (s, e) => ExportToExcel();

            btnExportCsv = CreateActionButton("CSV", 686, 27, Color.FromArgb(2, 132, 199));
            btnExportCsv.Click += (s, e) => ExportToCsv();

            btnPrint = CreateActionButton("Print", 752, 27, Color.FromArgb(71, 85, 105));
            btnPrint.Click += (s, e) => PrintReport();

            lblStatus = new Label
            {
                Location = new Point(830, 32),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Text = "Ready"
            };

            prgLoading = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 3,
                Style = ProgressBarStyle.Marquee,
                Visible = false
            };

            pnlTopBar.Controls.AddRange(new Control[]
            {
                lblFrom, dtpFrom, lblTo, dtpTo, lblGroup, cmbGroupBy,
                btnPresetMonth, btnPresetYear, btnGenerate,
                btnExportExcel, btnExportCsv, btnPrint, lblStatus
            });

            webView = new WebView2
            {
                Dock = DockStyle.Fill
            };

            this.Controls.Add(webView);
            this.Controls.Add(prgLoading);
            this.Controls.Add(pnlTopBar);

            this.Load += async (s, e) =>
            {
                await InitializeWebViewAsync();
                if (_isWebViewReady)
                {
                    await LoadAndRenderReportAsync();
                }
            };
            this.FormClosing += (s, e) => CleanupTempFile();
        }

        private static Label CreateHeaderLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Location = new Point(x, y),
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139)
            };
        }

        private static Button CreatePresetButton(string text, int x, int y, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(text.Length > 6 ? 70 : 54, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(71, 85, 105),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btn.FlatAppearance.BorderSize = 1;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private static Button CreateActionButton(string text, int x, int y, Color foreColor)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(64, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = foreColor,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private async Task InitializeWebViewAsync()
        {
            try
            {
                await webView.EnsureCoreWebView2Async(null);
                _isWebViewReady = true;
                webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
            }
            catch (Exception ex)
            {
                lblStatus.Text = "WebView2 init failed: " + ex.Message;
                lblStatus.ForeColor = Color.Red;
            }
        }

        private string SelectedGroupBy => cmbGroupBy != null && cmbGroupBy.SelectedIndex == 1 ? "month" : "day";

        private async Task LoadAndRenderReportAsync()
        {
            if (!_isWebViewReady) return;

            DateTime fromDate = dtpFrom.Value.Date;
            DateTime toDate = dtpTo.Value.Date;
            string groupBy = SelectedGroupBy;

            SetLoading(true);
            try
            {
                var dtoTask = Task.Run(() => _reportsApiService.GetPurchaseSummaryAsync(fromDate, toDate, groupBy, null));
                var pdfTask = Task.Run(() => _reportsApiService.GetPurchaseSummaryPdfAsync(fromDate, toDate, groupBy, null));

                await Task.WhenAll(dtoTask, pdfTask);
                _currentResult = dtoTask.Result;
                var pdfBytes = pdfTask.Result;

                lblStatus.Text = string.Format(
                    "Net Purchases: Rs. {0:#,##0.00} | Paid: Rs. {1:#,##0.00} | Bills: {2}",
                    _currentResult.TotalNetPurchases,
                    _currentResult.TotalCashPaid,
                    _currentResult.TotalInvoices);
                lblStatus.ForeColor = Color.FromArgb(67, 56, 202);

                string tempPath = Path.Combine(Path.GetTempPath(), $"PurchaseSummary_{Guid.NewGuid():N}.pdf");
                File.WriteAllBytes(tempPath, pdfBytes);

                CleanupTempFile();
                _currentPdfPath = tempPath;
                webView.CoreWebView2.Navigate(new Uri(_currentPdfPath).AbsoluteUri);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Error: " + ex.Message;
                lblStatus.ForeColor = Color.Red;
                MessageBox.Show("Failed to load Purchase Summary report:\n" + ex.Message, "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetLoading(false);
            }
        }

        private void SetLoading(bool loading)
        {
            prgLoading.Visible = loading;
            btnGenerate.Enabled = !loading;
            btnExportExcel.Enabled = !loading;
            btnExportCsv.Enabled = !loading;
            btnPrint.Enabled = !loading;
            if (loading)
            {
                lblStatus.Text = "Generating Purchase Summary...";
                lblStatus.ForeColor = Color.FromArgb(100, 116, 139);
            }
        }

        private void ExportToExcel()
        {
            if (_currentResult == null || _currentResult.Lines == null || _currentResult.Lines.Count == 0)
            {
                MessageBox.Show("No data to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog
            {
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                FileName = $"PurchaseSummary_{(SelectedGroupBy == "month" ? "Monthly" : "Daily")}_{dtpFrom.Value:yyyyMMdd}_{dtpTo.Value:yyyyMMdd}.xlsx"
            })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;

                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Purchase Summary");
                    string[] headers = { "#", SelectedGroupBy == "month" ? "Month" : "Date", "Bills", "Returns", "Net Qty", "Gross Purchases", "Discount", "Returns Amt", "Net Purchases", "Cash Paid", "Balance" };
                    for (int c = 0; c < headers.Length; c++)
                    {
                        ws.Cell(1, c + 1).Value = headers[c];
                        ws.Cell(1, c + 1).Style.Font.Bold = true;
                    }

                    int row = 2;
                    for (int i = 0; i < _currentResult.Lines.Count; i++)
                    {
                        var l = _currentResult.Lines[i];
                        ws.Cell(row, 1).Value = i + 1;
                        ws.Cell(row, 2).Value = l.PeriodLabel;
                        ws.Cell(row, 3).Value = l.InvoiceCount;
                        ws.Cell(row, 4).Value = l.ReturnCount;
                        ws.Cell(row, 5).Value = l.NetQty;
                        ws.Cell(row, 6).Value = l.GrossPurchases;
                        ws.Cell(row, 7).Value = l.Discount;
                        ws.Cell(row, 8).Value = l.ReturnAmount;
                        ws.Cell(row, 9).Value = l.NetPurchases;
                        ws.Cell(row, 10).Value = l.CashPaid;
                        ws.Cell(row, 11).Value = l.CreditBalance;
                        row++;
                    }

                    ws.Cell(row, 2).Value = "GRAND TOTALS";
                    ws.Cell(row, 3).Value = _currentResult.TotalInvoices;
                    ws.Cell(row, 4).Value = _currentResult.TotalReturnInvoices;
                    ws.Cell(row, 5).Value = _currentResult.NetQty;
                    ws.Cell(row, 6).Value = _currentResult.TotalGrossPurchases;
                    ws.Cell(row, 7).Value = _currentResult.TotalDiscount;
                    ws.Cell(row, 8).Value = _currentResult.TotalReturnAmount;
                    ws.Cell(row, 9).Value = _currentResult.TotalNetPurchases;
                    ws.Cell(row, 10).Value = _currentResult.TotalCashPaid;
                    ws.Cell(row, 11).Value = _currentResult.TotalCreditBalance;
                    ws.Row(row).Style.Font.Bold = true;

                    ws.Columns().AdjustToContents();
                    wb.SaveAs(sfd.FileName);
                }

                MessageBox.Show("Exported to Excel successfully.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ExportToCsv()
        {
            if (_currentResult == null || _currentResult.Lines == null || _currentResult.Lines.Count == 0)
            {
                MessageBox.Show("No data to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog
            {
                Filter = "CSV File (*.csv)|*.csv",
                FileName = $"PurchaseSummary_{(SelectedGroupBy == "month" ? "Monthly" : "Daily")}_{dtpFrom.Value:yyyyMMdd}_{dtpTo.Value:yyyyMMdd}.csv"
            })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;

                using (var writer = new StreamWriter(sfd.FileName))
                using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
                {
                    csv.WriteRecords(_currentResult.Lines);
                }

                MessageBox.Show("Exported to CSV successfully.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void PrintReport()
        {
            if (_isWebViewReady && webView.CoreWebView2 != null)
            {
                webView.CoreWebView2.ShowPrintUI();
            }
        }

        private void CleanupTempFile()
        {
            if (!string.IsNullOrEmpty(_currentPdfPath) && File.Exists(_currentPdfPath))
            {
                try { File.Delete(_currentPdfPath); } catch { }
            }
        }
    }
}
