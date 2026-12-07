using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Reporting.Documents
{
    public class VoucherBillHeader
    {
        public string DocumentTitle { get; set; } = "VOUCHER";
        public string CompanyName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ContactHeader { get; set; } = string.Empty;
        public string AccountTitle { get; set; } = string.Empty;
        public string VoucherNo { get; set; } = string.Empty;
        public DateTime VoucherDate { get; set; } = DateTime.Today;
        public decimal Amount { get; set; }
        public decimal Discount { get; set; }
        public decimal NetAmount { get; set; }
        public decimal CashPaid { get; set; }
        public decimal CashBack { get; set; }
        public decimal? Balance { get; set; }
        public string Remarks { get; set; } = string.Empty;
        public string ThankyouLine { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public bool IsThermal80mm { get; set; }
    }

    public class VoucherBillLine
    {
        public string ItemName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// QuestPDF document replacing Crystal Reports rpt_PurchaseBill, rpt_SaleInvoice, SaleBill2, and SaleReceipt
    /// for Purchase, Purchase Return, Sale Return, and Stock Adjustment vouchers.
    /// </summary>
    public class VoucherBillDocument : IDocument
    {
        private readonly VoucherBillHeader _header;
        private readonly List<VoucherBillLine> _lines;

        public VoucherBillDocument(VoucherBillHeader header, List<VoucherBillLine> lines)
        {
            _header = header ?? new VoucherBillHeader();
            _lines = lines ?? new List<VoucherBillLine>();
        }

        public static VoucherBillDocument FromDataSet(
            DataSet ds,
            string documentTitle,
            string voucherNo,
            bool isThermal80mm = false)
        {
            var header = new VoucherBillHeader
            {
                DocumentTitle = documentTitle,
                CompanyName = CompanyInfo.CompanyName ?? "Retail Suite",
                Address = CompanyInfo.Address ?? string.Empty,
                ContactHeader = CompanyInfo.ContactHead ?? string.Empty,
                VoucherNo = voucherNo ?? string.Empty,
                ThankyouLine = ConfigInfo.ThankyouLine ?? string.Empty,
                UserName = UserInfo.UserName ?? string.Empty,
                IsThermal80mm = isThermal80mm
            };

            if (ds != null && ds.Tables.Count > 1 && ds.Tables[1].Rows.Count > 0)
            {
                DataRow h = ds.Tables[1].Rows[0];
                header.AccountTitle = ReadString(h, "Title", "Account", "AccountName");
                header.VoucherDate = ReadDate(h, "vdate", "VDate", "Date");
                header.Amount = ReadDecimal(h, "Amount", "TotalAmount");
                header.Discount = ReadDecimal(h, "Discount");
                header.NetAmount = ReadDecimal(h, "NetAmount", "Net");
                header.CashPaid = ReadDecimal(h, "CashReceipt", "CashPaid");
                header.CashBack = ReadDecimal(h, "CashBack");
                header.Remarks = ReadString(h, "descr", "Remarks", "Description");
                if (HasColumn(h, "Balance"))
                    header.Balance = ReadDecimal(h, "Balance");
            }

            var lines = new List<VoucherBillLine>();
            if (ds != null && ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    var line = new VoucherBillLine
                    {
                        ItemName = ReadString(row, "ItemName", "Title", "itemname", "Description", "Item"),
                        Unit = ReadString(row, "Unit", "UnitName", "unit"),
                        Quantity = ReadDecimal(row, "Qty", "qty", "Quantity"),
                        Rate = ReadDecimal(row, "Rate", "rate", "Price", "UnitPrice"),
                        Amount = ReadDecimal(row, "Amount", "amount", "NetAmount", "Total")
                    };
                    if (line.Amount == 0m && line.Quantity != 0m && line.Rate != 0m)
                        line.Amount = line.Quantity * line.Rate;
                    lines.Add(line);
                }
            }

            if (header.Amount == 0m && lines.Count > 0)
            {
                foreach (var l in lines) header.Amount += l.Amount;
                if (header.NetAmount == 0m) header.NetAmount = header.Amount - header.Discount;
            }

            return new VoucherBillDocument(header, lines);
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
        public DocumentSettings GetSettings() => DocumentSettings.Default;

        public void Compose(IDocumentContainer container)
        {
            if (_header.IsThermal80mm)
            {
                ComposeThermal(container);
                return;
            }

            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30, Unit.Point);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9f).FontFamily("Segoe UI").FontColor(Colors.Grey.Darken4));

                page.Header().Element(ComposeHeader);
                page.Content().Element(ComposeContent);
                page.Footer().Element(ComposeFooter);
            });
        }

        private void ComposeHeader(IContainer container)
        {
            container.Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        left.Item().Text(_header.CompanyName).FontSize(17).Bold().FontColor(Colors.Grey.Darken3);
                        if (!string.IsNullOrWhiteSpace(_header.Address))
                            left.Item().Text(_header.Address).FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                        if (!string.IsNullOrWhiteSpace(_header.ContactHeader))
                            left.Item().Text(_header.ContactHeader).FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                    });

                    row.ConstantItem(220).AlignRight().Column(right =>
                    {
                        right.Item().Text(_header.DocumentTitle.ToUpperInvariant()).FontSize(13).Bold().FontColor(Colors.Blue.Darken2);
                        right.Item().PaddingTop(2).Text("Voucher #: " + _header.VoucherNo).FontSize(9).SemiBold();
                        right.Item().Text("Date: " + _header.VoucherDate.ToString("dd-MMM-yyyy")).FontSize(8.5f).FontColor(Colors.Grey.Darken2);
                    });
                });

                col.Item().PaddingTop(8).LineHorizontal(0.75f).LineColor(Colors.Grey.Lighten2);

                col.Item().PaddingTop(6).PaddingBottom(4).Row(r =>
                {
                    r.RelativeItem().Text(t =>
                    {
                        t.Span("Account: ").Bold().FontColor(Colors.Grey.Darken2);
                        t.Span(string.IsNullOrWhiteSpace(_header.AccountTitle) ? "N/A" : _header.AccountTitle).Bold().FontSize(10);
                    });
                });
            });
        }

        private void ComposeContent(IContainer container)
        {
            container.PaddingTop(8).Column(col =>
            {
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(32);
                        c.RelativeColumn(4);
                        c.ConstantColumn(55);
                        c.ConstantColumn(65);
                        c.ConstantColumn(75);
                        c.ConstantColumn(90);
                    });

                    table.Header(h =>
                    {
                        h.Cell().Element(HeaderCell).Text("#");
                        h.Cell().Element(HeaderCell).Text("Item Description");
                        h.Cell().Element(HeaderCell).Text("Unit");
                        h.Cell().Element(HeaderCell).AlignRight().Text("Qty");
                        h.Cell().Element(HeaderCell).AlignRight().Text("Rate");
                        h.Cell().Element(HeaderCell).AlignRight().Text("Amount");
                    });

                    for (int i = 0; i < _lines.Count; i++)
                    {
                        var line = _lines[i];
                        var bg = (i % 2 == 0) ? Colors.White : Colors.Grey.Lighten5;
                        table.Cell().Element(c => BodyCell(c, bg)).Text((i + 1).ToString());
                        table.Cell().Element(c => BodyCell(c, bg)).Text(line.ItemName);
                        table.Cell().Element(c => BodyCell(c, bg)).Text(line.Unit);
                        table.Cell().Element(c => BodyCell(c, bg)).AlignRight().Text(line.Quantity.ToString("#,##0.##"));
                        table.Cell().Element(c => BodyCell(c, bg)).AlignRight().Text(line.Rate.ToString("#,##0.00"));
                        table.Cell().Element(c => BodyCell(c, bg)).AlignRight().Text(line.Amount.ToString("#,##0.00"));
                    }
                });

                col.Item().PaddingTop(12).Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        if (!string.IsNullOrWhiteSpace(_header.Remarks))
                        {
                            left.Item().Text("Remarks:").FontSize(8.5f).Bold().FontColor(Colors.Grey.Darken2);
                            left.Item().Text(_header.Remarks).FontSize(8.5f).FontColor(Colors.Grey.Darken3);
                        }
                    });

                    row.ConstantItem(220).Column(totals =>
                    {
                        AddTotalRow(totals, "Gross Amount", _header.Amount, false);
                        if (_header.Discount != 0m)
                            AddTotalRow(totals, "Discount", _header.Discount, false);
                        AddTotalRow(totals, "Net Amount", _header.NetAmount, true);
                        if (_header.Balance.HasValue && _header.Balance.Value != 0m)
                            AddTotalRow(totals, "Account Balance", _header.Balance.Value, false);
                    });
                });
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.Column(col =>
            {
                col.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten2);
                col.Item().PaddingTop(4).Row(row =>
                {
                    row.RelativeItem().Text($"Printed by {_header.UserName} on {DateTime.Now:dd-MMM-yyyy HH:mm}")
                        .FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                    row.ConstantItem(100).AlignRight().Text(t =>
                    {
                        t.Span("Page ").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                        t.CurrentPageNumber().FontSize(7.5f);
                        t.Span(" / ").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                        t.TotalPages().FontSize(7.5f);
                    });
                });
            });
        }

        private void ComposeThermal(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.ContinuousSize(80, Unit.Millimetre);
                page.Margin(4, Unit.Millimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(8f).FontFamily("Segoe UI").FontColor(Colors.Black));

                page.Content().Column(col =>
                {
                    col.Item().AlignCenter().Text(_header.CompanyName).FontSize(11).Bold();
                    if (!string.IsNullOrWhiteSpace(_header.Address))
                        col.Item().AlignCenter().Text(_header.Address).FontSize(7.5f);
                    if (!string.IsNullOrWhiteSpace(_header.ContactHeader))
                        col.Item().AlignCenter().Text(_header.ContactHeader).FontSize(7.5f);

                    col.Item().PaddingVertical(3).AlignCenter().Text(_header.DocumentTitle.ToUpperInvariant()).FontSize(9).Bold();
                    col.Item().LineHorizontal(0.5f).LineColor(Colors.Black);

                    col.Item().PaddingTop(2).Text($"Voucher: {_header.VoucherNo}   Date: {_header.VoucherDate:dd-MMM-yy}");
                    if (!string.IsNullOrWhiteSpace(_header.AccountTitle))
                        col.Item().Text($"Account: {_header.AccountTitle}").SemiBold();
                    col.Item().PaddingVertical(2).LineHorizontal(0.5f).LineColor(Colors.Black);

                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(4);
                            c.ConstantColumn(30);
                            c.ConstantColumn(36);
                            c.ConstantColumn(44);
                        });
                        t.Header(h =>
                        {
                            h.Cell().Text("Item").Bold();
                            h.Cell().AlignRight().Text("Qty").Bold();
                            h.Cell().AlignRight().Text("Rate").Bold();
                            h.Cell().AlignRight().Text("Amt").Bold();
                        });
                        foreach (var line in _lines)
                        {
                            t.Cell().PaddingVertical(1).Text(line.ItemName).FontSize(7.5f);
                            t.Cell().PaddingVertical(1).AlignRight().Text(line.Quantity.ToString("#,##0.##")).FontSize(7.5f);
                            t.Cell().PaddingVertical(1).AlignRight().Text(line.Rate.ToString("#,##0.##")).FontSize(7.5f);
                            t.Cell().PaddingVertical(1).AlignRight().Text(line.Amount.ToString("#,##0.##")).FontSize(7.5f);
                        }
                    });

                    col.Item().PaddingVertical(3).LineHorizontal(0.5f).LineColor(Colors.Black);
                    AddThermalTotal(col, "Subtotal", _header.Amount, false);
                    if (_header.Discount != 0m) AddThermalTotal(col, "Discount", _header.Discount, false);
                    AddThermalTotal(col, "Net Total", _header.NetAmount, true);
                    if (_header.CashPaid != 0m) AddThermalTotal(col, "Cash Paid", _header.CashPaid, false);
                    if (_header.CashBack != 0m) AddThermalTotal(col, "Change", _header.CashBack, false);

                    if (!string.IsNullOrWhiteSpace(_header.ThankyouLine))
                        col.Item().PaddingTop(6).AlignCenter().Text(_header.ThankyouLine).FontSize(7.5f).Italic();
                    col.Item().PaddingTop(2).AlignCenter().Text($"{_header.UserName} | {DateTime.Now:dd-MMM-yy HH:mm}").FontSize(7f);
                });
            });
        }

        private static void AddTotalRow(ColumnDescriptor col, string label, decimal value, bool bold)
        {
            col.Item().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten3).PaddingVertical(3).Row(r =>
            {
                var l = r.RelativeItem().Text(label).FontSize(bold ? 10 : 8.5f);
                var v = r.ConstantItem(95).AlignRight().Text(value.ToString("#,##0.00")).FontSize(bold ? 10 : 8.5f);
                if (bold) { l.Bold(); v.Bold(); }
            });
        }

        private static void AddThermalTotal(ColumnDescriptor col, string label, decimal value, bool bold)
        {
            col.Item().Row(r =>
            {
                var l = r.RelativeItem().Text(label).FontSize(bold ? 9 : 8);
                var v = r.ConstantItem(60).AlignRight().Text(value.ToString("#,##0.00")).FontSize(bold ? 9 : 8);
                if (bold) { l.Bold(); v.Bold(); }
            });
        }

        private static IContainer HeaderCell(IContainer c) =>
            c.Background(Colors.Grey.Lighten3).BorderBottom(1).BorderColor(Colors.Grey.Darken1).Padding(4).DefaultTextStyle(x => x.SemiBold().FontSize(8.5f));

        private static IContainer BodyCell(IContainer c, string bg) =>
            c.Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten3).Padding(4);

        private static bool HasColumn(DataRow row, string name) =>
            row != null && row.Table != null && row.Table.Columns.Contains(name);

        private static string ReadString(DataRow row, params string[] names)
        {
            foreach (var n in names)
            {
                if (HasColumn(row, n) && row[n] != DBNull.Value)
                    return Convert.ToString(row[n]) ?? string.Empty;
            }
            return string.Empty;
        }

        private static decimal ReadDecimal(DataRow row, params string[] names)
        {
            foreach (var n in names)
            {
                if (HasColumn(row, n) && row[n] != DBNull.Value && decimal.TryParse(Convert.ToString(row[n]), out decimal val))
                    return val;
            }
            return 0m;
        }

        private static DateTime ReadDate(DataRow row, params string[] names)
        {
            foreach (var n in names)
            {
                if (HasColumn(row, n) && row[n] != DBNull.Value && DateTime.TryParse(Convert.ToString(row[n]), out DateTime dt))
                    return dt;
            }
            return DateTime.Today;
        }
    }
}
