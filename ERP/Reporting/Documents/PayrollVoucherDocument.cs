using System;
using System.Collections.Generic;
using System.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Reporting.Documents
{
    public class PayrollVoucherLine
    {
        public string EmployeeName { get; set; } = string.Empty;
        public decimal Salary { get; set; }
        public decimal Leaves { get; set; }
        public decimal LeaveCharges { get; set; }
        public decimal Overtime { get; set; }
        public decimal OvertimeCharges { get; set; }
        public decimal Bonus { get; set; }
        public decimal NetSalary { get; set; }
    }

    /// <summary>
    /// QuestPDF replacement for Crystal Reports rpt_Payroll.rpt.
    /// </summary>
    public class PayrollVoucherDocument : IDocument
    {
        private readonly string _companyName;
        private readonly string _voucherNo;
        private readonly DateTime _voucherDate;
        private readonly List<PayrollVoucherLine> _lines;

        public PayrollVoucherDocument(string companyName, string voucherNo, DateTime voucherDate, DataTable dt)
        {
            _companyName = string.IsNullOrWhiteSpace(companyName) ? (CompanyInfo.CompanyName ?? "Retail Suite") : companyName;
            _voucherNo = voucherNo ?? string.Empty;
            _voucherDate = voucherDate;
            _lines = new List<PayrollVoucherLine>();

            if (dt != null)
            {
                foreach (DataRow r in dt.Rows)
                {
                    _lines.Add(new PayrollVoucherLine
                    {
                        EmployeeName = GetStr(r, "hrname"),
                        Salary = GetDec(r, "Salary"),
                        Leaves = GetDec(r, "NoOfLeave"),
                        LeaveCharges = GetDec(r, "LeaveCharges"),
                        Overtime = GetDec(r, "Overtime"),
                        OvertimeCharges = GetDec(r, "OvertimeCharges"),
                        Bonus = GetDec(r, "Bonus"),
                        NetSalary = GetDec(r, "NetSalary")
                    });
                }
            }
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
        public DocumentSettings GetSettings() => DocumentSettings.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(28, Unit.Point);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(8.5f).FontFamily("Segoe UI").FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Column(l =>
                        {
                            l.Item().Text(_companyName).FontSize(16).Bold().FontColor(Colors.Grey.Darken3);
                            l.Item().Text("PAYROLL VOUCHER").FontSize(11).SemiBold().FontColor(Colors.Blue.Darken2);
                        });
                        r.ConstantItem(200).AlignRight().Column(rt =>
                        {
                            rt.Item().Text("Voucher #: " + _voucherNo).SemiBold();
                            rt.Item().Text("Date: " + _voucherDate.ToString("dd-MMM-yyyy")).FontColor(Colors.Grey.Darken2);
                        });
                    });
                    col.Item().PaddingTop(6).LineHorizontal(0.75f).LineColor(Colors.Grey.Lighten2);
                });

                page.Content().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(28);
                        c.RelativeColumn(3);
                        c.RelativeColumn(1.2f);
                        c.RelativeColumn(0.9f);
                        c.RelativeColumn(1.2f);
                        c.RelativeColumn(0.9f);
                        c.RelativeColumn(1.2f);
                        c.RelativeColumn(1.1f);
                        c.RelativeColumn(1.3f);
                    });

                    table.Header(h =>
                    {
                        h.Cell().Element(H).Text("#");
                        h.Cell().Element(H).Text("Employee");
                        h.Cell().Element(H).AlignRight().Text("Salary");
                        h.Cell().Element(H).AlignRight().Text("Leaves");
                        h.Cell().Element(H).AlignRight().Text("Leave Ded.");
                        h.Cell().Element(H).AlignRight().Text("OT Hrs");
                        h.Cell().Element(H).AlignRight().Text("OT Amount");
                        h.Cell().Element(H).AlignRight().Text("Bonus");
                        h.Cell().Element(H).AlignRight().Text("Net Salary");
                    });

                    decimal totSalary = 0, totLeaveChg = 0, totOtChg = 0, totBonus = 0, totNet = 0;
                    for (int i = 0; i < _lines.Count; i++)
                    {
                        var l = _lines[i];
                        totSalary += l.Salary;
                        totLeaveChg += l.LeaveCharges;
                        totOtChg += l.OvertimeCharges;
                        totBonus += l.Bonus;
                        totNet += l.NetSalary;

                        var bg = (i % 2 == 0) ? Colors.White : Colors.Grey.Lighten5;
                        table.Cell().Element(c => B(c, bg)).Text((i + 1).ToString());
                        table.Cell().Element(c => B(c, bg)).Text(l.EmployeeName);
                        table.Cell().Element(c => B(c, bg)).AlignRight().Text(l.Salary.ToString("#,##0.00"));
                        table.Cell().Element(c => B(c, bg)).AlignRight().Text(l.Leaves.ToString("#,##0.##"));
                        table.Cell().Element(c => B(c, bg)).AlignRight().Text(l.LeaveCharges.ToString("#,##0.00"));
                        table.Cell().Element(c => B(c, bg)).AlignRight().Text(l.Overtime.ToString("#,##0.##"));
                        table.Cell().Element(c => B(c, bg)).AlignRight().Text(l.OvertimeCharges.ToString("#,##0.00"));
                        table.Cell().Element(c => B(c, bg)).AlignRight().Text(l.Bonus.ToString("#,##0.00"));
                        table.Cell().Element(c => B(c, bg)).AlignRight().Text(l.NetSalary.ToString("#,##0.00")).SemiBold();
                    }

                    // Totals row
                    table.Cell().ColumnSpan(2).Element(T).Text("TOTAL");
                    table.Cell().Element(T).AlignRight().Text(totSalary.ToString("#,##0.00"));
                    table.Cell().Element(T).Text("");
                    table.Cell().Element(T).AlignRight().Text(totLeaveChg.ToString("#,##0.00"));
                    table.Cell().Element(T).Text("");
                    table.Cell().Element(T).AlignRight().Text(totOtChg.ToString("#,##0.00"));
                    table.Cell().Element(T).AlignRight().Text(totBonus.ToString("#,##0.00"));
                    table.Cell().Element(T).AlignRight().Text(totNet.ToString("#,##0.00"));
                });

                page.Footer().AlignRight().Text(t =>
                {
                    t.Span($"Generated {DateTime.Now:dd-MMM-yyyy HH:mm}  |  Page ").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                    t.CurrentPageNumber().FontSize(7.5f);
                });
            });
        }

        private static IContainer H(IContainer c) =>
            c.Background(Colors.Grey.Lighten3).BorderBottom(1).BorderColor(Colors.Grey.Darken1).Padding(4).DefaultTextStyle(x => x.SemiBold().FontSize(8.5f));

        private static IContainer B(IContainer c, string bg) =>
            c.Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten3).Padding(4);

        private static IContainer T(IContainer c) =>
            c.Background(Colors.Grey.Lighten4).BorderTop(1).BorderColor(Colors.Grey.Darken1).Padding(5).DefaultTextStyle(x => x.Bold().FontSize(8.5f));

        private static string GetStr(DataRow r, string col) =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]) ?? "" : "";

        private static decimal GetDec(DataRow r, string col) =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value && decimal.TryParse(Convert.ToString(r[col]), out decimal v) ? v : 0m;
    }
}
