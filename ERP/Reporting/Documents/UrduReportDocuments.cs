using System;
using System.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Reporting.Documents
{
    public enum UrduReportType
    {
        AccountStatement,
        BalanceSheet,
        CustomerBill
    }

    /// <summary>
    /// QuestPDF Right-to-Left (RTL) document replacing Crystal Reports UrduReports:
    /// CrUrAccountStatement, CrUrBalanceSheet, and CrUrSaleBill.
    /// </summary>
    public class UrduReportDocument : IDocument
    {
        private readonly UrduReportType _reportType;
        private readonly string _companyName;
        private readonly string _accountTitle;
        private readonly DateTime _fromDate;
        private readonly DateTime _toDate;
        private readonly DataTable _data;

        public UrduReportDocument(
            UrduReportType reportType,
            string companyName,
            string accountTitle,
            DateTime fromDate,
            DateTime toDate,
            DataTable data)
        {
            _reportType = reportType;
            _companyName = !string.IsNullOrWhiteSpace(companyName)
                ? companyName
                : (!string.IsNullOrWhiteSpace(CompanyInfo.UrCompanyName) ? CompanyInfo.UrCompanyName : (CompanyInfo.CompanyName ?? "Retail Suite"));
            _accountTitle = accountTitle ?? string.Empty;
            _fromDate = fromDate;
            _toDate = toDate;
            _data = data ?? new DataTable();
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
        public DocumentSettings GetSettings() => DocumentSettings.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28, Unit.Point);
                page.PageColor(Colors.White);
                page.ContentFromRightToLeft();
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontFamily("Tahoma").FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(_companyName).FontSize(17).Bold();
                    col.Item().PaddingTop(2).AlignCenter().Text(GetReportHeading()).FontSize(12).SemiBold().FontColor(Colors.Blue.Darken2);

                    if (!string.IsNullOrWhiteSpace(_accountTitle))
                        col.Item().PaddingTop(3).AlignCenter().Text("کھاتہ: " + _accountTitle).FontSize(10.5f).SemiBold();

                    string periodText = _reportType == UrduReportType.BalanceSheet
                        ? $"بتاریخ: {_toDate:dd-MMM-yyyy}"
                        : $"از تاریخ {_fromDate:dd-MMM-yyyy} تا {_toDate:dd-MMM-yyyy}";
                    col.Item().PaddingTop(2).AlignCenter().Text(periodText).FontSize(8.5f).FontColor(Colors.Grey.Darken2);
                    col.Item().PaddingTop(6).LineHorizontal(0.75f).LineColor(Colors.Grey.Lighten2);
                });

                page.Content().PaddingTop(8).Element(ComposeTable);

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span($"پرنٹ وقت: {DateTime.Now:dd-MMM-yyyy HH:mm}  |  صفحہ ").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                    t.CurrentPageNumber().FontSize(7.5f);
                });
            });
        }

        private string GetReportHeading()
        {
            switch (_reportType)
            {
                case UrduReportType.BalanceSheet: return "بیلنس شیٹ";
                case UrduReportType.CustomerBill: return "کسٹمر بل";
                default: return "کھاتہ تفصیل (اکاؤنٹ اسٹیٹمنٹ)";
            }
        }

        private void ComposeTable(IContainer container)
        {
            if (_reportType == UrduReportType.BalanceSheet)
            {
                ComposeBalanceSheetTable(container);
                return;
            }
            if (_reportType == UrduReportType.CustomerBill)
            {
                ComposeCustomerBillTable(container);
                return;
            }
            ComposeAccountStatementTable(container);
        }

        private void ComposeAccountStatementTable(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(65);
                    c.ConstantColumn(58);
                    c.RelativeColumn(3);
                    c.RelativeColumn(1);
                    c.RelativeColumn(1);
                    c.RelativeColumn(1.1f);
                });

                table.Header(h =>
                {
                    h.Cell().Element(H).Text("تاریخ");
                    h.Cell().Element(H).Text("واؤچر");
                    h.Cell().Element(H).Text("تفصیل");
                    h.Cell().Element(H).AlignLeft().Text("نام (ڈیبٹ)");
                    h.Cell().Element(H).AlignLeft().Text("جمع (کریڈٹ)");
                    h.Cell().Element(H).AlignLeft().Text("بقایا");
                });

                for (int i = 0; i < _data.Rows.Count; i++)
                {
                    DataRow r = _data.Rows[i];
                    var bg = (i % 2 == 0) ? Colors.White : Colors.Grey.Lighten5;
                    table.Cell().Element(c => B(c, bg)).Text(ReadDateStr(r, "VDate", "vdate", "Date"));
                    var vNo = ReadStr(r, "VNo", "vno", "VoucherNo");
                    var voucherLink = VoucherLinkHelper.BuildVoucherUri(vNo);
                    if (!string.IsNullOrEmpty(voucherLink))
                    {
                        table.Cell().Element(c => B(c, bg))
                            .Hyperlink(voucherLink)
                            .Text(vNo)
                            .SemiBold()
                            .FontColor(Colors.Blue.Darken2);
                    }
                    else
                    {
                        table.Cell().Element(c => B(c, bg)).Text(vNo);
                    }
                    table.Cell().Element(c => B(c, bg)).Text(ReadStr(r, "UrParticular", "Particular", "Description", "Descr"));
                    table.Cell().Element(c => B(c, bg)).AlignLeft().Text(ReadMoney(r, "Dr", "Debit"));
                    table.Cell().Element(c => B(c, bg)).AlignLeft().Text(ReadMoney(r, "Cr", "Credit"));
                    table.Cell().Element(c => B(c, bg)).AlignLeft().Text(ReadMoney(r, "Bal", "Balance"));
                }
            });
        }

        private void ComposeBalanceSheetTable(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(1.5f);
                    c.RelativeColumn(3);
                    c.RelativeColumn(1.2f);
                });

                table.Header(h =>
                {
                    h.Cell().Element(H).Text("گروپ");
                    h.Cell().Element(H).Text("کھاتہ");
                    h.Cell().Element(H).AlignLeft().Text("رقم");
                });

                for (int i = 0; i < _data.Rows.Count; i++)
                {
                    DataRow r = _data.Rows[i];
                    var bg = (i % 2 == 0) ? Colors.White : Colors.Grey.Lighten5;
                    table.Cell().Element(c => B(c, bg)).Text(ReadStr(r, "MainHead", "Head", "Category", "Type"));
                    table.Cell().Element(c => B(c, bg)).Text(ReadStr(r, "UrTitle", "Title", "AccountName", "Account"));
                    table.Cell().Element(c => B(c, bg)).AlignLeft().Text(ReadMoney(r, "Balance", "Bal", "Amount"));
                }
            });
        }

        private void ComposeCustomerBillTable(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(65);
                    c.RelativeColumn(3);
                    c.RelativeColumn(0.9f);
                    c.RelativeColumn(1);
                    c.RelativeColumn(1.1f);
                });

                table.Header(h =>
                {
                    h.Cell().Element(H).Text("تاریخ");
                    h.Cell().Element(H).Text("آئٹم / تفصیل");
                    h.Cell().Element(H).AlignLeft().Text("تعداد");
                    h.Cell().Element(H).AlignLeft().Text("ریٹ");
                    h.Cell().Element(H).AlignLeft().Text("رقم");
                });

                decimal total = 0m;
                for (int i = 0; i < _data.Rows.Count; i++)
                {
                    DataRow r = _data.Rows[i];
                    decimal amt = ReadDec(r, "amount", "Amount");
                    total += amt;
                    var bg = (i % 2 == 0) ? Colors.White : Colors.Grey.Lighten5;
                    table.Cell().Element(c => B(c, bg)).Text(ReadDateStr(r, "vdate", "VDate", "Date"));
                    table.Cell().Element(c => B(c, bg)).Text(ReadStr(r, "UrItemName", "ItemName", "Title", "Description"));
                    table.Cell().Element(c => B(c, bg)).AlignLeft().Text(ReadDec(r, "qty", "Qty").ToString("#,##0.##"));
                    table.Cell().Element(c => B(c, bg)).AlignLeft().Text(ReadDec(r, "rate", "Rate").ToString("#,##0.00"));
                    table.Cell().Element(c => B(c, bg)).AlignLeft().Text(amt.ToString("#,##0.00"));
                }

                table.Cell().ColumnSpan(4).Element(H).Text("کل رقم");
                table.Cell().Element(H).AlignLeft().Text(total.ToString("#,##0.00"));
            });
        }

        private static IContainer H(IContainer c) =>
            c.Background(Colors.Grey.Lighten3).BorderBottom(1).BorderColor(Colors.Grey.Darken1).Padding(4).DefaultTextStyle(x => x.SemiBold());

        private static IContainer B(IContainer c, string bg) =>
            c.Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten3).Padding(4);

        private static string ReadStr(DataRow r, params string[] cols)
        {
            foreach (var col in cols)
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToString(r[col]) ?? "";
            return "";
        }

        private static decimal ReadDec(DataRow r, params string[] cols)
        {
            foreach (var col in cols)
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value && decimal.TryParse(Convert.ToString(r[col]), out decimal v))
                    return v;
            return 0m;
        }

        private static string ReadMoney(DataRow r, params string[] cols)
        {
            decimal v = ReadDec(r, cols);
            return v == 0m ? "-" : v.ToString("#,##0.00");
        }

        private static string ReadDateStr(DataRow r, params string[] cols)
        {
            foreach (var col in cols)
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value && DateTime.TryParse(Convert.ToString(r[col]), out DateTime d))
                    return d.ToString("dd-MMM-yyyy");
            return "";
        }
    }
}
