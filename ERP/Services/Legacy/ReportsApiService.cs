using System;
using System.Collections.Generic;
using System.Data;
using System.Net.Http;
using System.Threading.Tasks;
using ERP.Dtos.Authentication;
using Newtonsoft.Json;

namespace ERP.Services.Legacy
{
    internal class ReportsApiService : ApiServiceBase
    {
        private const string Endpoint = "/api/reports";

        public async Task<DataTable> GetAccountStatementAsync(string account, DateTime fromDate, DateTime toDate, string dateBasis = "VoucherDate")
        {
            var url = Endpoint
                + "/account-statement?account=" + Uri.EscapeDataString(account ?? string.Empty)
                + "&fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&dateBasis=" + Uri.EscapeDataString(dateBasis ?? "VoucherDate");

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<AccountStatementLineDto>>>(json);
                var rows = payload != null && payload.Body != null ? payload.Body : new List<AccountStatementLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("vdate", typeof(DateTime));
                dt.Columns.Add("vno", typeof(string));
                dt.Columns.Add("vseq", typeof(int));
                dt.Columns.Add("particular", typeof(string));
                dt.Columns.Add("dr", typeof(decimal));
                dt.Columns.Add("cr", typeof(decimal));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(
                        rows[i].VDate,
                        string.IsNullOrWhiteSpace(rows[i].VNo) ? (object)DBNull.Value : rows[i].VNo,
                        rows[i].VSeq,
                        rows[i].Particular ?? string.Empty,
                        rows[i].Dr,
                        rows[i].Cr);
                }

                return dt;
            }
        }

        public async Task<DataTable> GetAccountStatementWithDueAsync(string account, DateTime fromDate, DateTime toDate, string dateBasis = "VoucherDate")
        {
            var url = Endpoint
                + "/account-statement-with-due?account=" + Uri.EscapeDataString(account ?? string.Empty)
                + "&fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&dateBasis=" + Uri.EscapeDataString(dateBasis ?? "VoucherDate");

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<AccountStatementWithDueLineDto>>>(json);
                var rows = payload != null && payload.Body != null ? payload.Body : new List<AccountStatementWithDueLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("rid", typeof(int));
                dt.Columns.Add("vdate", typeof(DateTime));
                dt.Columns.Add("vno", typeof(string));
                dt.Columns.Add("vseq", typeof(int));
                dt.Columns.Add("particular", typeof(string));
                dt.Columns.Add("dr", typeof(decimal));
                dt.Columns.Add("cr", typeof(decimal));
                dt.Columns.Add("duedays", typeof(int));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(
                        i + 1,
                        rows[i].VDate,
                        string.IsNullOrWhiteSpace(rows[i].VNo) ? (object)DBNull.Value : rows[i].VNo,
                        rows[i].VSeq,
                        rows[i].Particular ?? string.Empty,
                        rows[i].Dr,
                        rows[i].Cr,
                        rows[i].DueDays.HasValue ? (object)rows[i].DueDays.Value : DBNull.Value);
                }

                return dt;
            }
        }

        public async Task<DataTable> GetBalanceDetailAsync(string account, DateTime toDate)
        {
            var url = Endpoint
                + "/balance-detail?account=" + Uri.EscapeDataString(account ?? string.Empty)
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"));

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<BalanceDetailLineDto>>>(json);
                var rows = payload != null && payload.Body != null ? payload.Body : new List<BalanceDetailLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("account", typeof(string));
                dt.Columns.Add("balance", typeof(decimal));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(rows[i].Account ?? string.Empty, rows[i].Balance);
                }

                return dt;
            }
        }

        public async Task<DataTable> GetTrialBalanceAsync(DateTime fromDate, DateTime toDate)
        {
            var url = Endpoint
                + "/trial-balance?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"));

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<TrialBalanceLineDto>>>(json);
                var rows = payload != null && payload.Body != null ? payload.Body : new List<TrialBalanceLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("lvl1", typeof(string));
                dt.Columns.Add("lvl2", typeof(string));
                dt.Columns.Add("lvl3", typeof(string));
                dt.Columns.Add("lvl4", typeof(string));
                dt.Columns.Add("title", typeof(string));
                dt.Columns.Add("pribal", typeof(decimal));
                dt.Columns.Add("dr", typeof(decimal));
                dt.Columns.Add("cr", typeof(decimal));
                dt.Columns.Add("curbal", typeof(decimal));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(
                        rows[i].Lvl1 ?? string.Empty,
                        rows[i].Lvl2 ?? string.Empty,
                        rows[i].Lvl3 ?? string.Empty,
                        rows[i].Lvl4 ?? string.Empty,
                        rows[i].Title ?? string.Empty,
                        rows[i].PriBal,
                        rows[i].Dr,
                        rows[i].Cr,
                        rows[i].CurBal);
                }

                return dt;
            }
        }

        public async Task<DataTable> GetStockLedgerAsync(string itemId, DateTime fromDate, DateTime toDate, bool showCostPrice = false)
        {
            var url = Endpoint
                + "/stock-ledger?fkItem=" + Uri.EscapeDataString(itemId ?? string.Empty)
                + "&fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&showCostPrice=" + showCostPrice.ToString().ToLowerInvariant();

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<StockLedgerLineDto>>>(json);
                var rows = payload != null && payload.Body != null ? payload.Body : new List<StockLedgerLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("vdate", typeof(DateTime));
                dt.Columns.Add("vno", typeof(string));
                dt.Columns.Add("particular", typeof(string));
                dt.Columns.Add("qtyin", typeof(decimal));
                dt.Columns.Add("qtyout", typeof(decimal));
                dt.Columns.Add("rate", typeof(decimal));
                dt.Columns.Add("costprice", typeof(decimal));
                dt.Columns.Add("secqtyin", typeof(decimal));
                dt.Columns.Add("secqtyout", typeof(decimal));
                dt.Columns.Add("primaryunit", typeof(string));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(
                        rows[i].Vdate,
                        string.IsNullOrWhiteSpace(rows[i].Vno) ? (object)DBNull.Value : rows[i].Vno,
                        rows[i].Particular ?? string.Empty,
                        rows[i].QtyIn,
                        rows[i].QtyOut,
                        rows[i].Rate.HasValue ? (object)rows[i].Rate.Value : DBNull.Value,
                        rows[i].CostPrice.HasValue ? (object)rows[i].CostPrice.Value : DBNull.Value,
                        rows[i].SecQtyIn,
                        rows[i].SecQtyOut,
                        string.IsNullOrWhiteSpace(rows[i].PrimaryUnit) ? (object)DBNull.Value : rows[i].PrimaryUnit);
                }

                return dt;
            }
        }

        public async Task<DataTable> GetStockBalanceAsync(DateTime fromDate, DateTime toDate, string filter, decimal qty, string catagory, string type)
        {
            var url = Endpoint
                + "/stock-balance?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&filter=" + Uri.EscapeDataString(filter ?? "All")
                + "&qty=" + Uri.EscapeDataString(qty.ToString(System.Globalization.CultureInfo.InvariantCulture));

            if (!string.IsNullOrWhiteSpace(catagory))
                url += "&catagory=" + Uri.EscapeDataString(catagory);

            if (!string.IsNullOrWhiteSpace(type))
                url += "&type=" + Uri.EscapeDataString(type);

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<StockBalanceLineDto>>>(json);
                var rows = payload != null && payload.Body != null ? payload.Body : new List<StockBalanceLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("item", typeof(string));
                dt.Columns.Add("unit", typeof(string));
                dt.Columns.Add("priqty", typeof(decimal));
                dt.Columns.Add("qty", typeof(decimal));
                dt.Columns.Add("qtyin", typeof(decimal));
                dt.Columns.Add("qtyout", typeof(decimal));
                dt.Columns.Add("qtybal", typeof(decimal));
                dt.Columns.Add("rate", typeof(decimal));
                dt.Columns.Add("status", typeof(string));
                dt.Columns.Add("lowstockqty", typeof(decimal));
                dt.Columns.Add("secpriqty", typeof(decimal));
                dt.Columns.Add("secqtyin", typeof(decimal));
                dt.Columns.Add("secqtyout", typeof(decimal));
                dt.Columns.Add("secqtybal", typeof(decimal));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(
                        rows[i].Item ?? string.Empty,
                        rows[i].Unit ?? string.Empty,
                        rows[i].PriQty,
                        rows[i].Qty,
                        rows[i].QtyIn,
                        rows[i].QtyOut,
                        rows[i].QtyBal,
                        rows[i].Rate,
                        rows[i].Status ?? "In Stock",
                        (object)rows[i].LowStockQty ?? DBNull.Value,
                        rows[i].SecPriQty,
                        rows[i].SecQtyIn,
                        rows[i].SecQtyOut,
                        rows[i].SecQtyBal);
                }

                return dt;
            }
        }

        public async Task<DataTable> GetBalanceSheetAsync(DateTime toDate)
        {
            var url = Endpoint
                + "/balance-sheet?toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"));

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<BalanceSheetLineDto>>>(json);
                var rows = payload != null && payload.Body != null ? payload.Body : new List<BalanceSheetLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("lvl1", typeof(string));
                dt.Columns.Add("lvl2", typeof(string));
                dt.Columns.Add("lvl3", typeof(string));
                dt.Columns.Add("lvl4", typeof(string));
                dt.Columns.Add("title", typeof(string));
                dt.Columns.Add("pribal", typeof(decimal));
                dt.Columns.Add("drcr", typeof(decimal));
                dt.Columns.Add("curbal", typeof(decimal));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(
                        rows[i].Lvl1 ?? string.Empty,
                        rows[i].Lvl2 ?? string.Empty,
                        rows[i].Lvl3 ?? string.Empty,
                        rows[i].Lvl4 ?? string.Empty,
                        rows[i].Title ?? string.Empty,
                        rows[i].PriBal,
                        rows[i].DrCr,
                        rows[i].CurBal);
                }

                return dt;
            }
        }

        public async Task<DataTable> GetIncomeSummaryAsync(DateTime fromDate, DateTime toDate)
        {
            var url = Endpoint
                + "/income-summary?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"));

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<IncomeSummaryLineDto>>>(json);
                var rows = payload != null && payload.Body != null ? payload.Body : new List<IncomeSummaryLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("vtype", typeof(string));
                dt.Columns.Add("title", typeof(string));
                dt.Columns.Add("dr", typeof(decimal));
                dt.Columns.Add("cr", typeof(decimal));
                dt.Columns.Add("bal", typeof(decimal));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(rows[i].VType ?? string.Empty, rows[i].Title ?? string.Empty, rows[i].Dr, rows[i].Cr, rows[i].Bal);
                }

                return dt;
            }
        }

        public async Task<DataSet> GetCustomerBillAsync(string account, DateTime fromDate, DateTime toDate, string dateBasis = "VoucherDate", bool? isWandaLayout = null)
        {
            var url = Endpoint
                + "/customer-bill?account=" + Uri.EscapeDataString(account ?? string.Empty)
                + "&fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&dateBasis=" + Uri.EscapeDataString(dateBasis ?? "VoucherDate");

            if (isWandaLayout.HasValue)
            {
                url += "&isWandaLayout=" + (isWandaLayout.Value ? "true" : "false");
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<CustomerBillDto>>(json);
                var body = payload != null && payload.Body != null ? payload.Body : new CustomerBillDto();

                var ds = new DataSet();

                var lines = new DataTable();
                lines.Columns.Add("date", typeof(DateTime));
                lines.Columns.Add("vno", typeof(string));
                lines.Columns.Add("item", typeof(string));
                lines.Columns.Add("unit", typeof(string));
                lines.Columns.Add("qty", typeof(decimal));
                lines.Columns.Add("rate", typeof(decimal));
                lines.Columns.Add("addless", typeof(decimal));
                lines.Columns.Add("carriage", typeof(decimal));
                lines.Columns.Add("amount", typeof(decimal));
                lines.Columns.Add("secqty", typeof(decimal));
                lines.Columns.Add("secrate", typeof(decimal));
                lines.Columns.Add("qtyinpack", typeof(decimal));
                lines.Columns.Add("receiptdate", typeof(DateTime));
                lines.Columns.Add("receiptamount", typeof(decimal));
                lines.Columns.Add("transactiontype", typeof(string));

                for (int i = 0; i < body.Lines.Count; i++)
                {
                    var row = body.Lines[i];
                    lines.Rows.Add(
                        row.Date,
                        row.VNo ?? string.Empty,
                        !string.IsNullOrWhiteSpace(row.SubAccountTitle) ? $"{row.Item} [{row.SubAccountTitle}]" : (row.Item ?? string.Empty),
                        row.Unit ?? string.Empty,
                        row.Qty,
                        row.Rate,
                        row.AddLess,
                        (object)row.Carriage ?? DBNull.Value,
                        row.Amount,
                        DBNull.Value,
                        DBNull.Value,
                        DBNull.Value,
                        DBNull.Value,
                        DBNull.Value,
                        "Sale");
                }

                var summary = new DataTable();
                summary.Columns.Add("PreviousBalance", typeof(decimal));
                summary.Columns.Add("Payment", typeof(decimal));
                summary.Columns.Add("Balance", typeof(decimal));
                summary.Columns.Add("EnableCarriage", typeof(bool));
                summary.Columns.Add("TotalSales", typeof(decimal));
                summary.Columns.Add("TotalPurchases", typeof(decimal));
                summary.Columns.Add("TotalSaleReturns", typeof(decimal));
                summary.Columns.Add("TotalPurchaseReturns", typeof(decimal));
                summary.Columns.Add("TotalBill", typeof(decimal));
                summary.Rows.Add(
                    body.Summary.PreviousBalance,
                    body.Summary.Payment,
                    body.Summary.Balance,
                    body.Header?.EnableCarriage ?? false,
                    body.Summary.TotalSales,
                    0m,
                    0m,
                    0m,
                    body.Summary.TotalSales);

                ds.Tables.Add(lines);
                ds.Tables.Add(summary);
                return ds;
            }
        }

        public Task<DataSet> GetNormalCustomerBillAsync(string account, DateTime fromDate, DateTime toDate, string dateBasis = "VoucherDate")
        {
            return GetCustomerBillAsync(account, fromDate, toDate, dateBasis, isWandaLayout: false);
        }

        public async Task<DataSet> GetWandaCustomerBillAsync(string account, DateTime fromDate, DateTime toDate, string dateBasis = "VoucherDate")
        {
            var url = Endpoint
                + "/wanda-customer-bill?account=" + Uri.EscapeDataString(account ?? string.Empty)
                + "&fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&dateBasis=" + Uri.EscapeDataString(dateBasis ?? "VoucherDate");

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<WandaCustomerBillDto>>(json);
                var body = payload != null && payload.Body != null ? payload.Body : new WandaCustomerBillDto();

                var ds = new DataSet();

                var lines = new DataTable();
                lines.Columns.Add("date", typeof(DateTime));
                lines.Columns.Add("vno", typeof(string));
                lines.Columns.Add("item", typeof(string));
                lines.Columns.Add("unit", typeof(string));
                lines.Columns.Add("qty", typeof(decimal));
                lines.Columns.Add("rate", typeof(decimal));
                lines.Columns.Add("addless", typeof(decimal));
                lines.Columns.Add("carriage", typeof(decimal));
                lines.Columns.Add("amount", typeof(decimal));
                lines.Columns.Add("secqty", typeof(decimal));
                lines.Columns.Add("secrate", typeof(decimal));
                lines.Columns.Add("qtyinpack", typeof(decimal));
                lines.Columns.Add("receiptdate", typeof(DateTime));
                lines.Columns.Add("receiptamount", typeof(decimal));
                lines.Columns.Add("transactiontype", typeof(string));

                for (int i = 0; i < body.Lines.Count; i++)
                {
                    var row = body.Lines[i];
                    lines.Rows.Add(
                        row.Date,
                        row.VNo ?? string.Empty,
                        !string.IsNullOrWhiteSpace(row.SubAccountTitle) ? $"{row.Item} [{row.SubAccountTitle}]" : (row.Item ?? string.Empty),
                        row.Unit ?? string.Empty,
                        row.Qty,
                        row.Rate,
                        row.AddLess,
                        (object)row.Carriage ?? DBNull.Value,
                        row.Amount,
                        (object)row.SecQty ?? DBNull.Value,
                        (object)row.SecRate ?? DBNull.Value,
                        (object)row.QtyInPack ?? DBNull.Value,
                        (object)row.ReceiptDate ?? DBNull.Value,
                        (object)row.ReceiptAmount ?? DBNull.Value,
                        row.TransactionType ?? "Sale");
                }

                var summary = new DataTable();
                summary.Columns.Add("PreviousBalance", typeof(decimal));
                summary.Columns.Add("Payment", typeof(decimal));
                summary.Columns.Add("Balance", typeof(decimal));
                summary.Columns.Add("EnableCarriage", typeof(bool));
                summary.Columns.Add("TotalSales", typeof(decimal));
                summary.Columns.Add("TotalPurchases", typeof(decimal));
                summary.Columns.Add("TotalSaleReturns", typeof(decimal));
                summary.Columns.Add("TotalPurchaseReturns", typeof(decimal));
                summary.Columns.Add("TotalBill", typeof(decimal));
                summary.Rows.Add(
                    body.Summary.PreviousBalance,
                    body.Summary.Payment,
                    body.Summary.Balance,
                    body.Header?.EnableCarriage ?? false,
                    body.Summary.TotalSales,
                    body.Summary.TotalPurchases,
                    body.Summary.TotalSaleReturns,
                    body.Summary.TotalPurchaseReturns,
                    body.Summary.TotalBill);

                ds.Tables.Add(lines);
                ds.Tables.Add(summary);
                return ds;
            }
        }


        public async Task<DataSet> GetNormalVendorBillAsync(string account, DateTime fromDate, DateTime toDate, string dateBasis = "VoucherDate")
        {
            var url = Endpoint
                + "/vendor-bill?account=" + Uri.EscapeDataString(account ?? string.Empty)
                + "&fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&dateBasis=" + Uri.EscapeDataString(dateBasis ?? "VoucherDate");

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<VendorBillDto>>(json);
                var body = payload != null && payload.Body != null ? payload.Body : new VendorBillDto();

                var ds = new DataSet();

                var lines = new DataTable();
                lines.Columns.Add("date", typeof(DateTime));
                lines.Columns.Add("vno", typeof(string));
                lines.Columns.Add("item", typeof(string));
                lines.Columns.Add("unit", typeof(string));
                lines.Columns.Add("qty", typeof(decimal));
                lines.Columns.Add("rate", typeof(decimal));
                lines.Columns.Add("addless", typeof(decimal));
                lines.Columns.Add("carriage", typeof(decimal));
                lines.Columns.Add("amount", typeof(decimal));
                lines.Columns.Add("secqty", typeof(decimal));
                lines.Columns.Add("secrate", typeof(decimal));
                lines.Columns.Add("qtyinpack", typeof(decimal));
                lines.Columns.Add("receiptdate", typeof(DateTime));
                lines.Columns.Add("receiptamount", typeof(decimal));
                lines.Columns.Add("transactiontype", typeof(string));

                for (int i = 0; i < body.Lines.Count; i++)
                {
                    var row = body.Lines[i];
                    lines.Rows.Add(
                        row.Date,
                        row.VNo ?? string.Empty,
                        row.Item ?? string.Empty,
                        row.Unit ?? string.Empty,
                        row.Qty,
                        row.Rate,
                        row.AddLess,
                        (object)row.Carriage ?? DBNull.Value,
                        row.Amount,
                        DBNull.Value,
                        DBNull.Value,
                        DBNull.Value,
                        DBNull.Value,
                        DBNull.Value,
                        "Purchase");
                }

                var summary = new DataTable();
                summary.Columns.Add("PreviousBalance", typeof(decimal));
                summary.Columns.Add("Payment", typeof(decimal));
                summary.Columns.Add("Balance", typeof(decimal));
                summary.Columns.Add("EnableCarriage", typeof(bool));
                summary.Columns.Add("TotalPurchases", typeof(decimal));
                summary.Columns.Add("TotalBill", typeof(decimal));
                summary.Rows.Add(
                    body.Summary.PreviousBalance,
                    body.Summary.Payment,
                    body.Summary.Balance,
                    body.Header?.EnableCarriage ?? false,
                    body.Summary.TotalPurchases,
                    body.Summary.TotalPurchases);

                ds.Tables.Add(lines);
                ds.Tables.Add(summary);
                return ds;
            }
        }

        public async Task<DataSet> GetWandaVendorBillAsync(string account, DateTime fromDate, DateTime toDate, string dateBasis = "VoucherDate")
        {
            var url = Endpoint
                + "/wanda-vendor-bill?account=" + Uri.EscapeDataString(account ?? string.Empty)
                + "&fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&dateBasis=" + Uri.EscapeDataString(dateBasis ?? "VoucherDate");

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<WandaVendorBillDto>>(json);
                var body = payload != null && payload.Body != null ? payload.Body : new WandaVendorBillDto();

                var ds = new DataSet();

                var lines = new DataTable();
                lines.Columns.Add("date", typeof(DateTime));
                lines.Columns.Add("vno", typeof(string));
                lines.Columns.Add("item", typeof(string));
                lines.Columns.Add("unit", typeof(string));
                lines.Columns.Add("qty", typeof(decimal));
                lines.Columns.Add("rate", typeof(decimal));
                lines.Columns.Add("addless", typeof(decimal));
                lines.Columns.Add("carriage", typeof(decimal));
                lines.Columns.Add("amount", typeof(decimal));
                lines.Columns.Add("secqty", typeof(decimal));
                lines.Columns.Add("secrate", typeof(decimal));
                lines.Columns.Add("qtyinpack", typeof(decimal));
                lines.Columns.Add("receiptdate", typeof(DateTime));
                lines.Columns.Add("receiptamount", typeof(decimal));
                lines.Columns.Add("transactiontype", typeof(string));

                for (int i = 0; i < body.Lines.Count; i++)
                {
                    var row = body.Lines[i];
                    lines.Rows.Add(
                        row.Date,
                        row.VNo ?? string.Empty,
                        row.Item ?? string.Empty,
                        row.Unit ?? string.Empty,
                        row.Qty,
                        row.Rate,
                        row.AddLess,
                        (object)row.Carriage ?? DBNull.Value,
                        row.Amount,
                        (object)row.SecQty ?? DBNull.Value,
                        (object)row.SecRate ?? DBNull.Value,
                        (object)row.QtyInPack ?? DBNull.Value,
                        (object)row.ReceiptDate ?? DBNull.Value,
                        (object)row.ReceiptAmount ?? DBNull.Value,
                        row.TransactionType ?? "Purchase");
                }

                var summary = new DataTable();
                summary.Columns.Add("PreviousBalance", typeof(decimal));
                summary.Columns.Add("Payment", typeof(decimal));
                summary.Columns.Add("Balance", typeof(decimal));
                summary.Columns.Add("EnableCarriage", typeof(bool));
                summary.Columns.Add("TotalPurchases", typeof(decimal));
                summary.Columns.Add("TotalPurchaseReturns", typeof(decimal));
                summary.Columns.Add("TotalSales", typeof(decimal));
                summary.Columns.Add("TotalSaleReturns", typeof(decimal));
                summary.Columns.Add("TotalBill", typeof(decimal));
                summary.Rows.Add(
                    body.Summary.PreviousBalance,
                    body.Summary.Payment,
                    body.Summary.Balance,
                    body.Header?.EnableCarriage ?? false,
                    body.Summary.TotalPurchases,
                    body.Summary.TotalPurchaseReturns,
                    body.Summary.TotalSales,
                    body.Summary.TotalSaleReturns,
                    body.Summary.TotalBill);

                ds.Tables.Add(lines);
                ds.Tables.Add(summary);
                return ds;
            }
        }

        public async Task<DataTable> GetEnvelopeAsync(string[] accounts)
        {
            var joined = accounts == null ? string.Empty : string.Join(",", accounts);
            var url = Endpoint + "/envelope?accounts=" + Uri.EscapeDataString(joined);

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<List<EnvelopeLineDto>>>(json);
                var rows = payload != null && payload.Body != null ? payload.Body : new List<EnvelopeLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("CustomerName", typeof(string));
                dt.Columns.Add("Address", typeof(string));
                dt.Columns.Add("Cell", typeof(string));
                dt.Columns.Add("CompanyName", typeof(string));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(rows[i].CustomerName ?? string.Empty, rows[i].Address ?? string.Empty, rows[i].Cell ?? string.Empty, rows[i].CompanyName ?? string.Empty);
                }

                return dt;
            }
        }

        public async Task<DataSet> GetSaleBillAsync(string voucherNo)
        {
            var url = Endpoint + "/sale-bill?voucherNo=" + Uri.EscapeDataString(voucherNo ?? string.Empty);

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<SaleBillDto>>(json);
                var body = payload != null && payload.Body != null ? payload.Body : new SaleBillDto();

                var ds = new DataSet();

                var lines = new DataTable();
                lines.Columns.Add("ItemName", typeof(string));
                lines.Columns.Add("Qty", typeof(decimal));
                lines.Columns.Add("Unit", typeof(string));
                lines.Columns.Add("Rate", typeof(decimal));
                lines.Columns.Add("GrossRate", typeof(decimal));
                lines.Columns.Add("disc", typeof(decimal));
                lines.Columns.Add("TAmount", typeof(decimal));

                for (int i = 0; i < body.Lines.Count; i++)
                {
                    var r = body.Lines[i];
                    lines.Rows.Add(r.ItemName ?? string.Empty, r.Qty, r.Unit ?? string.Empty, r.Rate, r.GrossRate, r.Disc, r.TAmount);
                }

                var header = new DataTable();
                header.Columns.Add("vdate", typeof(DateTime));
                header.Columns.Add("Title", typeof(string));
                header.Columns.Add("Amount", typeof(decimal));
                header.Columns.Add("Discount", typeof(decimal));
                header.Columns.Add("NetAmount", typeof(decimal));
                header.Columns.Add("CashReceipt", typeof(decimal));
                header.Columns.Add("CashBack", typeof(decimal));
                header.Columns.Add("descr", typeof(string));
                header.Columns.Add("Balance", typeof(decimal));
                header.Rows.Add(body.Header.VDate, body.Header.Title ?? string.Empty, body.Header.Amount, body.Header.Discount, body.Header.NetAmount, body.Header.CashReceipt, body.Header.CashBack, body.Header.Descr ?? string.Empty, body.Header.Balance);

                var address = new DataTable();
                address.Columns.Add("AccAddress", typeof(string));
                address.Rows.Add(body.AccAddress ?? string.Empty);

                ds.Tables.Add(lines);
                ds.Tables.Add(header);
                ds.Tables.Add(address);
                return ds;
            }
        }

        public async Task<DataSet> GetSaleBill2Async(string voucherNo)
        {
            var url = Endpoint + "/sale-bill?voucherNo=" + Uri.EscapeDataString(voucherNo ?? string.Empty);

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<SaleBillDto>>(json);
                var body = payload != null && payload.Body != null ? payload.Body : new SaleBillDto();

                var ds = new DataSet();

                var lines = new DataTable();
                lines.Columns.Add("Item", typeof(string));
                lines.Columns.Add("Qty", typeof(decimal));
                lines.Columns.Add("Unit", typeof(string));
                lines.Columns.Add("Rate", typeof(decimal));
                lines.Columns.Add("GrossRate", typeof(decimal));
                lines.Columns.Add("disc", typeof(decimal));
                lines.Columns.Add("Amount", typeof(decimal));

                for (int i = 0; i < body.Lines.Count; i++)
                {
                    var r = body.Lines[i];
                    lines.Rows.Add(r.ItemName ?? string.Empty, r.Qty, r.Unit ?? string.Empty, r.Rate, r.GrossRate, r.Disc, r.TAmount);
                }

                var header = new DataTable();
                header.Columns.Add("vdate", typeof(DateTime));
                header.Columns.Add("Title", typeof(string));
                header.Columns.Add("Amount", typeof(decimal));
                header.Columns.Add("Discount", typeof(decimal));
                header.Columns.Add("NetAmount", typeof(decimal));
                header.Columns.Add("CashReceipt", typeof(decimal));
                header.Columns.Add("CashBack", typeof(decimal));
                header.Columns.Add("descr", typeof(string));
                header.Columns.Add("Balance", typeof(decimal));
                header.Rows.Add(body.Header.VDate, body.Header.Title ?? string.Empty, body.Header.Amount, body.Header.Discount, body.Header.NetAmount, body.Header.CashReceipt, body.Header.CashBack, body.Header.Descr ?? string.Empty, body.Header.Balance);

                var address = new DataTable();
                address.Columns.Add("AccAddress", typeof(string));
                address.Rows.Add(body.AccAddress ?? string.Empty);

                ds.Tables.Add(lines);
                ds.Tables.Add(header);
                ds.Tables.Add(address);
                return ds;
            }
        }

        public async Task<DataSet> GetPurchaseBillAsync(string voucherNo)
        {
            var url = Endpoint + "/purchase-bill?voucherNo=" + Uri.EscapeDataString(voucherNo ?? string.Empty);

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<PurchaseBillDto>>(json);
                var body = payload != null && payload.Body != null ? payload.Body : new PurchaseBillDto();

                var ds = new DataSet();

                var lines = new DataTable();
                lines.Columns.Add("ItemName", typeof(string));
                lines.Columns.Add("Qty", typeof(decimal));
                lines.Columns.Add("QtyInPack", typeof(decimal));
                lines.Columns.Add("Unit", typeof(string));
                lines.Columns.Add("Rate", typeof(decimal));
                lines.Columns.Add("TAmount", typeof(decimal));

                for (int i = 0; i < body.Lines.Count; i++)
                {
                    var r = body.Lines[i];
                    lines.Rows.Add(r.ItemName ?? string.Empty, r.Qty, r.QtyInPack, r.Unit ?? string.Empty, r.Rate, r.TAmount);
                }

                var header = new DataTable();
                header.Columns.Add("vdate", typeof(DateTime));
                header.Columns.Add("Title", typeof(string));
                header.Columns.Add("Amount", typeof(decimal));
                header.Columns.Add("Discount", typeof(decimal));
                header.Columns.Add("NetAmount", typeof(decimal));
                header.Rows.Add(body.Header.VDate, body.Header.Title ?? string.Empty, body.Header.Amount, body.Header.Discount, body.Header.NetAmount);

                var address = new DataTable();
                address.Columns.Add("AccAddress", typeof(string));
                address.Rows.Add(body.AccAddress ?? string.Empty);

                ds.Tables.Add(lines);
                ds.Tables.Add(header);
                ds.Tables.Add(address);
                return ds;
            }
        }

        public async Task<DataSet> GetPurchaseRetBillAsync(string voucherNo)
        {
            var url = Endpoint + "/purchase-ret-bill?voucherNo=" + Uri.EscapeDataString(voucherNo ?? string.Empty);

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<PurchaseBillDto>>(json);
                var body = payload != null && payload.Body != null ? payload.Body : new PurchaseBillDto();

                var ds = new DataSet();

                var lines = new DataTable();
                lines.Columns.Add("ItemName", typeof(string));
                lines.Columns.Add("Qty", typeof(decimal));
                lines.Columns.Add("QtyInPack", typeof(decimal));
                lines.Columns.Add("Unit", typeof(string));
                lines.Columns.Add("Rate", typeof(decimal));
                lines.Columns.Add("TAmount", typeof(decimal));

                for (int i = 0; i < body.Lines.Count; i++)
                {
                    var r = body.Lines[i];
                    lines.Rows.Add(r.ItemName ?? string.Empty, r.Qty, r.QtyInPack, r.Unit ?? string.Empty, r.Rate, r.TAmount);
                }

                var header = new DataTable();
                header.Columns.Add("vdate", typeof(DateTime));
                header.Columns.Add("Title", typeof(string));
                header.Columns.Add("Amount", typeof(decimal));
                header.Columns.Add("Discount", typeof(decimal));
                header.Columns.Add("NetAmount", typeof(decimal));
                header.Rows.Add(body.Header.VDate, body.Header.Title ?? string.Empty, body.Header.Amount, body.Header.Discount, body.Header.NetAmount);

                var address = new DataTable();
                address.Columns.Add("AccAddress", typeof(string));
                address.Rows.Add(body.AccAddress ?? string.Empty);

                ds.Tables.Add(lines);
                ds.Tables.Add(header);
                ds.Tables.Add(address);
                return ds;
            }
        }

        public async Task<DataSet> GetSaleRetBillAsync(string voucherNo)
        {
            var url = Endpoint + "/sale-ret-bill?voucherNo=" + Uri.EscapeDataString(voucherNo ?? string.Empty);

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<SaleRetBillDto>>(json);
                var body = payload != null && payload.Body != null ? payload.Body : new SaleRetBillDto();

                var ds = new DataSet();

                var lines = new DataTable();
                lines.Columns.Add("ItemName", typeof(string));
                lines.Columns.Add("Qty", typeof(decimal));
                lines.Columns.Add("QtyInPack", typeof(decimal));
                lines.Columns.Add("Unit", typeof(string));
                lines.Columns.Add("Rate", typeof(decimal));
                lines.Columns.Add("GrossRate", typeof(decimal));
                lines.Columns.Add("TAmount", typeof(decimal));

                for (int i = 0; i < body.Lines.Count; i++)
                {
                    var r = body.Lines[i];
                    lines.Rows.Add(r.ItemName ?? string.Empty, r.Qty, r.QtyInPack, r.Unit ?? string.Empty, r.Rate, r.GrossRate, r.TAmount);
                }

                var header = new DataTable();
                header.Columns.Add("vdate", typeof(DateTime));
                header.Columns.Add("Title", typeof(string));
                header.Columns.Add("Amount", typeof(decimal));
                header.Columns.Add("Discount", typeof(decimal));
                header.Columns.Add("NetAmount", typeof(decimal));
                header.Columns.Add("CashReceipt", typeof(decimal));
                header.Columns.Add("CashBack", typeof(decimal));
                header.Columns.Add("descr", typeof(string));
                header.Columns.Add("Balance", typeof(decimal));
                header.Rows.Add(body.Header.VDate, body.Header.Title ?? string.Empty, body.Header.Amount, body.Header.Discount, body.Header.NetAmount, body.Header.CashReceipt, body.Header.CashBack, body.Header.Descr ?? string.Empty, body.Header.Balance);

                var address = new DataTable();
                address.Columns.Add("AccAddress", typeof(string));
                address.Rows.Add(body.AccAddress ?? string.Empty);

                ds.Tables.Add(lines);
                ds.Tables.Add(header);
                ds.Tables.Add(address);
                return ds;
            }
        }

        public async Task<DataTable> GetPurchaseSupplyComparisonAsync(DateTime fromDate, DateTime toDate, string itemId = null)
        {
            var url = Endpoint
                + "/purchase-supply-comparison?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"));

            if (!string.IsNullOrWhiteSpace(itemId))
            {
                url += "&itemId=" + Uri.EscapeDataString(itemId);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<PurchaseSupplyComparisonDto>>(json);
                var body = payload != null ? payload.Body : null;
                var rows = body != null && body.Lines != null ? body.Lines : new List<PurchaseSupplyComparisonLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("Date", typeof(DateTime));
                dt.Columns.Add("DayName", typeof(string));
                dt.Columns.Add("PurchaseQty", typeof(decimal));
                dt.Columns.Add("PurchaseAvgRate", typeof(decimal));
                dt.Columns.Add("PurchaseAmount", typeof(decimal));
                dt.Columns.Add("SupplyQty", typeof(decimal));
                dt.Columns.Add("SupplyAvgRate", typeof(decimal));
                dt.Columns.Add("SupplyAmount", typeof(decimal));
                dt.Columns.Add("DiffQty", typeof(decimal));
                dt.Columns.Add("DiffAmount", typeof(decimal));
                dt.Columns.Add("Status", typeof(string));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(
                        rows[i].Date,
                        rows[i].DayName ?? string.Empty,
                        rows[i].PurchaseQty,
                        rows[i].PurchaseAvgRate,
                        rows[i].PurchaseAmount,
                        rows[i].SupplyQty,
                        rows[i].SupplyAvgRate,
                        rows[i].SupplyAmount,
                        rows[i].DiffQty,
                        rows[i].DiffAmount,
                        rows[i].Status ?? string.Empty);
                }

                return dt;
            }
        }

        public async Task<DataTable> GetCustomerBalanceRecoveryAsync(DateTime fromDate, DateTime toDate, string customerAccountId = null, string dateBasis = "ClearingDate", string balanceFilter = "All")
        {
            var url = Endpoint
                + "/customer-balance-recovery?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&dateBasis=" + Uri.EscapeDataString(dateBasis ?? "ClearingDate")
                + "&balanceFilter=" + Uri.EscapeDataString(balanceFilter ?? "All");

            if (!string.IsNullOrWhiteSpace(customerAccountId))
            {
                url += "&customerAccountId=" + Uri.EscapeDataString(customerAccountId);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<CustomerBalanceRecoveryDto>>(json);
                var body = payload != null ? payload.Body : null;
                var rows = body != null && body.Lines != null ? body.Lines : new List<CustomerBalanceRecoveryLineDto>();

                var dt = new DataTable();
                dt.Columns.Add("CustomerAccountId", typeof(string));
                dt.Columns.Add("CustomerTitle", typeof(string));
                dt.Columns.Add("Phone", typeof(string));
                dt.Columns.Add("Address", typeof(string));
                dt.Columns.Add("PreviousBalance", typeof(decimal));
                dt.Columns.Add("CurrentBilling", typeof(decimal));
                dt.Columns.Add("TotalDue", typeof(decimal));
                dt.Columns.Add("RecoveryAmount", typeof(decimal));
                dt.Columns.Add("ClosingBalance", typeof(decimal));
                dt.Columns.Add("RecoveryPercentage", typeof(decimal));
                dt.Columns.Add("Status", typeof(string));

                for (int i = 0; i < rows.Count; i++)
                {
                    dt.Rows.Add(
                        rows[i].CustomerAccountId ?? string.Empty,
                        rows[i].CustomerTitle ?? string.Empty,
                        rows[i].Phone ?? string.Empty,
                        rows[i].Address ?? string.Empty,
                        rows[i].PreviousBalance,
                        rows[i].CurrentBilling,
                        rows[i].TotalDue,
                        rows[i].RecoveryAmount,
                        rows[i].ClosingBalance,
                        rows[i].RecoveryPercentage,
                        rows[i].Status ?? string.Empty);
                }

                return dt;
            }
        }
        public async Task<ProfitByCustomerDto> GetProfitByCustomerAsync(DateTime fromDate, DateTime toDate, string customerAccount = null)
        {
            var url = Endpoint + "/profit-by-customer?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"));

            if (!string.IsNullOrWhiteSpace(customerAccount))
            {
                url += "&customerAccount=" + Uri.EscapeDataString(customerAccount);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<ProfitByCustomerDto>>(json);
                return payload != null && payload.Body != null ? payload.Body : new ProfitByCustomerDto();
            }
        }

        public async Task<SaleSummaryDto> GetSaleSummaryAsync(DateTime fromDate, DateTime toDate, string groupBy = "day", string customerAccount = null)
        {
            var url = Endpoint + "/sale-summary?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&groupBy=" + Uri.EscapeDataString(string.IsNullOrWhiteSpace(groupBy) ? "day" : groupBy);

            if (!string.IsNullOrWhiteSpace(customerAccount))
            {
                url += "&customerAccount=" + Uri.EscapeDataString(customerAccount);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<SaleSummaryDto>>(json);
                return payload != null && payload.Body != null ? payload.Body : new SaleSummaryDto();
            }
        }

        public async Task<byte[]> GetSaleSummaryPdfAsync(DateTime fromDate, DateTime toDate, string groupBy = "day", string customerAccount = null)
        {
            var url = Endpoint + "/sale-summary/pdf?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&groupBy=" + Uri.EscapeDataString(string.IsNullOrWhiteSpace(groupBy) ? "day" : groupBy);

            if (!string.IsNullOrWhiteSpace(customerAccount))
            {
                url += "&customerAccount=" + Uri.EscapeDataString(customerAccount);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);
                return await response.Content.ReadAsByteArrayAsync();
            }
        }

        public async Task<PurchaseSummaryDto> GetPurchaseSummaryAsync(DateTime fromDate, DateTime toDate, string groupBy = "day", string vendorAccount = null)
        {
            var url = Endpoint + "/purchase-summary?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&groupBy=" + Uri.EscapeDataString(string.IsNullOrWhiteSpace(groupBy) ? "day" : groupBy);

            if (!string.IsNullOrWhiteSpace(vendorAccount))
            {
                url += "&vendorAccount=" + Uri.EscapeDataString(vendorAccount);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<PurchaseSummaryDto>>(json);
                return payload != null && payload.Body != null ? payload.Body : new PurchaseSummaryDto();
            }
        }

        public async Task<byte[]> GetPurchaseSummaryPdfAsync(DateTime fromDate, DateTime toDate, string groupBy = "day", string vendorAccount = null)
        {
            var url = Endpoint + "/purchase-summary/pdf?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"))
                + "&groupBy=" + Uri.EscapeDataString(string.IsNullOrWhiteSpace(groupBy) ? "day" : groupBy);

            if (!string.IsNullOrWhiteSpace(vendorAccount))
            {
                url += "&vendorAccount=" + Uri.EscapeDataString(vendorAccount);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);
                return await response.Content.ReadAsByteArrayAsync();
            }
        }

        public async Task<byte[]> GetProfitByCustomerPdfAsync(DateTime fromDate, DateTime toDate, string customerAccount = null)
        {
            var url = Endpoint + "/profit-by-customer/pdf?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"));

            if (!string.IsNullOrWhiteSpace(customerAccount))
            {
                url += "&customerAccount=" + Uri.EscapeDataString(customerAccount);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);
                return await response.Content.ReadAsByteArrayAsync();
            }
        }

        public async Task<ProfitByItemDto> GetProfitByItemAsync(DateTime fromDate, DateTime toDate, string itemId = null, string categoryId = null)
        {
            var url = Endpoint + "/profit-by-item?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"));

            if (!string.IsNullOrWhiteSpace(itemId))
            {
                url += "&itemId=" + Uri.EscapeDataString(itemId);
            }

            if (!string.IsNullOrWhiteSpace(categoryId))
            {
                url += "&categoryId=" + Uri.EscapeDataString(categoryId);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);

                var json = await response.Content.ReadAsStringAsync();
                var payload = JsonConvert.DeserializeObject<HttpResponseDto<ProfitByItemDto>>(json);
                return payload != null && payload.Body != null ? payload.Body : new ProfitByItemDto();
            }
        }

        public async Task<byte[]> GetProfitByItemPdfAsync(DateTime fromDate, DateTime toDate, string itemId = null, string categoryId = null)
        {
            var url = Endpoint + "/profit-by-item/pdf?fromDate=" + Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd"))
                + "&toDate=" + Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd"));

            if (!string.IsNullOrWhiteSpace(itemId))
            {
                url += "&itemId=" + Uri.EscapeDataString(itemId);
            }

            if (!string.IsNullOrWhiteSpace(categoryId))
            {
                url += "&categoryId=" + Uri.EscapeDataString(categoryId);
            }

            using (var client = CreateClient(includeTenantId: true))
            {
                var response = await client.GetAsync(url);
                await EnsureSuccessWithServerMessageAsync(response);
                return await response.Content.ReadAsByteArrayAsync();
            }
        }
    }


    internal class AccountStatementLineDto
    {
        [JsonProperty("vDate")]
        public DateTime VDate { get; set; }

        [JsonProperty("vNo")]
        public string VNo { get; set; }

        [JsonProperty("vSeq")]
        public int VSeq { get; set; }

        [JsonProperty("particular")]
        public string Particular { get; set; }

        [JsonProperty("dr")]
        public decimal Dr { get; set; }

        [JsonProperty("cr")]
        public decimal Cr { get; set; }
    }

    internal class AccountStatementWithDueLineDto
    {
        [JsonProperty("vDate")]
        public DateTime VDate { get; set; }

        [JsonProperty("vNo")]
        public string VNo { get; set; }

        [JsonProperty("vSeq")]
        public int VSeq { get; set; }

        [JsonProperty("particular")]
        public string Particular { get; set; }

        [JsonProperty("dr")]
        public decimal Dr { get; set; }

        [JsonProperty("cr")]
        public decimal Cr { get; set; }

        [JsonProperty("dueDays")]
        public int? DueDays { get; set; }
    }

    internal class BalanceDetailLineDto
    {
        [JsonProperty("account")]
        public string Account { get; set; }

        [JsonProperty("balance")]
        public decimal Balance { get; set; }
    }

    internal class TrialBalanceLineDto
    {
        [JsonProperty("lvl1")]
        public string Lvl1 { get; set; }

        [JsonProperty("lvl2")]
        public string Lvl2 { get; set; }

        [JsonProperty("lvl3")]
        public string Lvl3 { get; set; }

        [JsonProperty("lvl4")]
        public string Lvl4 { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("priBal")]
        public decimal PriBal { get; set; }

        [JsonProperty("dr")]
        public decimal Dr { get; set; }

        [JsonProperty("cr")]
        public decimal Cr { get; set; }

        [JsonProperty("curBal")]
        public decimal CurBal { get; set; }
    }

    internal class StockLedgerLineDto
    {
        [JsonProperty("secQtyIn")]
        public decimal SecQtyIn { get; set; }

        [JsonProperty("secQtyOut")]
        public decimal SecQtyOut { get; set; }

        [JsonProperty("primaryUnit")]
        public string PrimaryUnit { get; set; }

        [JsonProperty("vdate")]
        public DateTime Vdate { get; set; }

        [JsonProperty("vno")]
        public string Vno { get; set; }

        [JsonProperty("particular")]
        public string Particular { get; set; }

        [JsonProperty("qtyIn")]
        public decimal QtyIn { get; set; }

        [JsonProperty("qtyOut")]
        public decimal QtyOut { get; set; }

        [JsonProperty("rate")]
        public decimal? Rate { get; set; }

        [JsonProperty("costPrice")]
        public decimal? CostPrice { get; set; }

        [JsonProperty("costAmount")]
        public decimal? CostAmount { get; set; }
    }

    internal class StockBalanceLineDto
    {
        [JsonProperty("item")]
        public string Item { get; set; }

        [JsonProperty("subAccountId")]
        public string SubAccountId { get; set; }

        [JsonProperty("subAccountTitle")]
        public string SubAccountTitle { get; set; }

        [JsonProperty("unit")]
        public string Unit { get; set; }

        [JsonProperty("priQty")]
        public decimal PriQty { get; set; }

        [JsonProperty("qty")]
        public decimal Qty { get; set; }

        [JsonProperty("qtyIn")]
        public decimal QtyIn { get; set; }

        [JsonProperty("qtyOut")]
        public decimal QtyOut { get; set; }

        [JsonProperty("qtyBal")]
        public decimal QtyBal { get; set; }

        [JsonProperty("rate")]
        public decimal Rate { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("lowStockQty")]
        public decimal? LowStockQty { get; set; }

        [JsonProperty("secPriQty")]
        public decimal SecPriQty { get; set; }

        [JsonProperty("secQtyIn")]
        public decimal SecQtyIn { get; set; }

        [JsonProperty("secQtyOut")]
        public decimal SecQtyOut { get; set; }

        [JsonProperty("secQtyBal")]
        public decimal SecQtyBal { get; set; }
    }

    internal class BalanceSheetLineDto
    {
        [JsonProperty("lvl1")]
        public string Lvl1 { get; set; }

        [JsonProperty("lvl2")]
        public string Lvl2 { get; set; }

        [JsonProperty("lvl3")]
        public string Lvl3 { get; set; }

        [JsonProperty("lvl4")]
        public string Lvl4 { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("priBal")]
        public decimal PriBal { get; set; }

        [JsonProperty("drCr")]
        public decimal DrCr { get; set; }

        [JsonProperty("curBal")]
        public decimal CurBal { get; set; }
    }

    internal class IncomeSummaryLineDto
    {
        [JsonProperty("vType")]
        public string VType { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("dr")]
        public decimal Dr { get; set; }

        [JsonProperty("cr")]
        public decimal Cr { get; set; }

        [JsonProperty("bal")]
        public decimal Bal { get; set; }
    }

    internal class CustomerBillHeaderDto
    {
        [JsonProperty("enableCarriage")]
        public bool EnableCarriage { get; set; }
    }

    internal class CustomerBillDto
    {
        [JsonProperty("header")]
        public CustomerBillHeaderDto Header { get; set; } = new CustomerBillHeaderDto();

        [JsonProperty("lines")]
        public List<CustomerBillLineDto> Lines { get; set; } = new List<CustomerBillLineDto>();

        [JsonProperty("summary")]
        public CustomerBillSummaryDto Summary { get; set; } = new CustomerBillSummaryDto();
    }

    internal class CustomerBillLineDto
    {
        [JsonProperty("date")]
        public DateTime Date { get; set; }

        [JsonProperty("vNo")]
        public string VNo { get; set; }

        [JsonProperty("item")]
        public string Item { get; set; }

        [JsonProperty("subAccountId")]
        public string SubAccountId { get; set; }

        [JsonProperty("subAccountTitle")]
        public string SubAccountTitle { get; set; }

        [JsonProperty("unitTitle")]
        public string Unit { get; set; }

        [JsonProperty("qty")]
        public decimal Qty { get; set; }

        [JsonProperty("rate")]
        public decimal Rate { get; set; }

        [JsonProperty("addLess")]
        public decimal AddLess { get; set; }

        [JsonProperty("carriage")]
        public decimal? Carriage { get; set; }

        [JsonProperty("amount")]
        public decimal Amount { get; set; }

        [JsonProperty("imei")]
        public string Imei { get; set; }

        [JsonProperty("imei2")]
        public string Imei2 { get; set; }

        [JsonProperty("ptaStatus")]
        public string PtaStatus { get; set; }

        [JsonProperty("warrantyMonths")]
        public int? WarrantyMonths { get; set; }

        [JsonProperty("conditionNote")]
        public string ConditionNote { get; set; }
    }

    internal class CustomerBillSummaryDto
    {
        [JsonProperty("previousBalance")]
        public decimal PreviousBalance { get; set; }

        [JsonProperty("totalSales")]
        public decimal TotalSales { get; set; }

        [JsonProperty("payment")]
        public decimal Payment { get; set; }

        [JsonProperty("balance")]
        public decimal Balance { get; set; }
    }

    internal class WandaCustomerBillDto
    {
        [JsonProperty("header")]
        public CustomerBillHeaderDto Header { get; set; } = new CustomerBillHeaderDto();

        [JsonProperty("lines")]
        public List<WandaCustomerBillLineDto> Lines { get; set; } = new List<WandaCustomerBillLineDto>();

        [JsonProperty("summary")]
        public WandaCustomerBillSummaryDto Summary { get; set; } = new WandaCustomerBillSummaryDto();

        [JsonProperty("linkedMainAccountId")]
        public string LinkedMainAccountId { get; set; }

        [JsonProperty("linkedMainAccountTitle")]
        public string LinkedMainAccountTitle { get; set; }

        [JsonProperty("linkedMainAccountBalance")]
        public decimal? LinkedMainAccountBalance { get; set; }

        [JsonProperty("isSubAccount")]
        public bool IsSubAccount { get; set; }
    }

    internal class WandaCustomerBillLineDto
    {
        [JsonProperty("date")]
        public DateTime Date { get; set; }

        [JsonProperty("vNo")]
        public string VNo { get; set; }

        [JsonProperty("item")]
        public string Item { get; set; }

        [JsonProperty("subAccountId")]
        public string SubAccountId { get; set; }

        [JsonProperty("subAccountTitle")]
        public string SubAccountTitle { get; set; }

        [JsonProperty("unitTitle")]
        public string Unit { get; set; }

        [JsonProperty("qty")]
        public decimal Qty { get; set; }

        [JsonProperty("rate")]
        public decimal Rate { get; set; }

        [JsonProperty("addLess")]
        public decimal AddLess { get; set; }

        [JsonProperty("carriage")]
        public decimal? Carriage { get; set; }

        [JsonProperty("amount")]
        public decimal Amount { get; set; }

        [JsonProperty("secQty")]
        public decimal? SecQty { get; set; }

        [JsonProperty("secRate")]
        public decimal? SecRate { get; set; }

        [JsonProperty("qtyInPack")]
        public decimal? QtyInPack { get; set; }

        [JsonProperty("secUnitTitle")]
        public string SecUnitTitle { get; set; }

        [JsonProperty("receiptDate")]
        public DateTime? ReceiptDate { get; set; }

        [JsonProperty("receiptAmount")]
        public decimal? ReceiptAmount { get; set; }

        [JsonProperty("imei")]
        public string Imei { get; set; }

        [JsonProperty("imei2")]
        public string Imei2 { get; set; }

        [JsonProperty("ptaStatus")]
        public string PtaStatus { get; set; }

        [JsonProperty("warrantyMonths")]
        public int? WarrantyMonths { get; set; }

        [JsonProperty("conditionNote")]
        public string ConditionNote { get; set; }

        [JsonProperty("transactionType")]
        public string TransactionType { get; set; } = "Sale";
    }

    internal class WandaCustomerBillSummaryDto
    {
        [JsonProperty("previousBalance")]
        public decimal PreviousBalance { get; set; }

        [JsonProperty("totalSales")]
        public decimal TotalSales { get; set; }

        [JsonProperty("totalPurchases")]
        public decimal TotalPurchases { get; set; }

        [JsonProperty("totalSaleReturns")]
        public decimal TotalSaleReturns { get; set; }

        [JsonProperty("totalPurchaseReturns")]
        public decimal TotalPurchaseReturns { get; set; }

        [JsonProperty("totalBill")]
        public decimal TotalBill { get; set; }

        [JsonProperty("payment")]
        public decimal Payment { get; set; }

        [JsonProperty("balance")]
        public decimal Balance { get; set; }
    }


    internal class VendorBillHeaderDto
    {
        [JsonProperty("enableCarriage")]
        public bool EnableCarriage { get; set; }
    }

    internal class VendorBillDto
    {
        [JsonProperty("header")]
        public VendorBillHeaderDto Header { get; set; } = new VendorBillHeaderDto();

        [JsonProperty("lines")]
        public List<VendorBillLineDto> Lines { get; set; } = new List<VendorBillLineDto>();

        [JsonProperty("summary")]
        public VendorBillSummaryDto Summary { get; set; } = new VendorBillSummaryDto();
    }

    internal class VendorBillLineDto
    {
        [JsonProperty("date")]
        public DateTime Date { get; set; }

        [JsonProperty("vNo")]
        public string VNo { get; set; }

        [JsonProperty("item")]
        public string Item { get; set; }

        [JsonProperty("unitTitle")]
        public string Unit { get; set; }

        [JsonProperty("qty")]
        public decimal Qty { get; set; }

        [JsonProperty("rate")]
        public decimal Rate { get; set; }

        [JsonProperty("addLess")]
        public decimal AddLess { get; set; }

        [JsonProperty("carriage")]
        public decimal? Carriage { get; set; }

        [JsonProperty("amount")]
        public decimal Amount { get; set; }
    }

    internal class VendorBillSummaryDto
    {
        [JsonProperty("previousBalance")]
        public decimal PreviousBalance { get; set; }

        [JsonProperty("totalPurchases")]
        public decimal TotalPurchases { get; set; }

        [JsonProperty("payment")]
        public decimal Payment { get; set; }

        [JsonProperty("balance")]
        public decimal Balance { get; set; }
    }

    internal class WandaVendorBillDto
    {
        [JsonProperty("header")]
        public VendorBillHeaderDto Header { get; set; } = new VendorBillHeaderDto();

        [JsonProperty("lines")]
        public List<WandaVendorBillLineDto> Lines { get; set; } = new List<WandaVendorBillLineDto>();

        [JsonProperty("summary")]
        public WandaVendorBillSummaryDto Summary { get; set; } = new WandaVendorBillSummaryDto();
    }

    internal class WandaVendorBillLineDto
    {
        [JsonProperty("date")]
        public DateTime Date { get; set; }

        [JsonProperty("vNo")]
        public string VNo { get; set; }

        [JsonProperty("item")]
        public string Item { get; set; }

        [JsonProperty("unitTitle")]
        public string Unit { get; set; }

        [JsonProperty("qty")]
        public decimal Qty { get; set; }

        [JsonProperty("rate")]
        public decimal Rate { get; set; }

        [JsonProperty("addLess")]
        public decimal AddLess { get; set; }

        [JsonProperty("carriage")]
        public decimal? Carriage { get; set; }

        [JsonProperty("amount")]
        public decimal Amount { get; set; }

        [JsonProperty("secQty")]
        public decimal? SecQty { get; set; }

        [JsonProperty("secRate")]
        public decimal? SecRate { get; set; }

        [JsonProperty("qtyInPack")]
        public decimal? QtyInPack { get; set; }

        [JsonProperty("secUnitTitle")]
        public string SecUnitTitle { get; set; }

        [JsonProperty("receiptDate")]
        public DateTime? ReceiptDate { get; set; }

        [JsonProperty("receiptAmount")]
        public decimal? ReceiptAmount { get; set; }

        [JsonProperty("transactionType")]
        public string TransactionType { get; set; } = "Purchase";
    }

    internal class WandaVendorBillSummaryDto
    {
        [JsonProperty("previousBalance")]
        public decimal PreviousBalance { get; set; }

        [JsonProperty("totalPurchases")]
        public decimal TotalPurchases { get; set; }

        [JsonProperty("totalPurchaseReturns")]
        public decimal TotalPurchaseReturns { get; set; }

        [JsonProperty("totalSales")]
        public decimal TotalSales { get; set; }

        [JsonProperty("totalSaleReturns")]
        public decimal TotalSaleReturns { get; set; }

        [JsonProperty("totalBill")]
        public decimal TotalBill { get; set; }

        [JsonProperty("payment")]
        public decimal Payment { get; set; }

        [JsonProperty("balance")]
        public decimal Balance { get; set; }
    }

    internal class EnvelopeLineDto
    {
        [JsonProperty("customerName")]
        public string CustomerName { get; set; }

        [JsonProperty("address")]
        public string Address { get; set; }

        [JsonProperty("cell")]
        public string Cell { get; set; }

        [JsonProperty("companyName")]
        public string CompanyName { get; set; }
    }

    internal class SaleBillDto
    {
        [JsonProperty("lines")]
        public List<SaleBillLineDto> Lines { get; set; } = new List<SaleBillLineDto>();

        [JsonProperty("header")]
        public SaleBillHeaderDto Header { get; set; } = new SaleBillHeaderDto();

        [JsonProperty("accAddress")]
        public string AccAddress { get; set; }
    }

    internal class SaleBillLineDto
    {

        [JsonProperty("itemName")]
        public string ItemName { get; set; }

        [JsonProperty("qty")]
        public decimal Qty { get; set; }

        [JsonProperty("unitTitle")]
        public string Unit { get; set; }

        [JsonProperty("rate")]
        public decimal Rate { get; set; }

        [JsonProperty("grossRate")]
        public decimal GrossRate { get; set; }

        [JsonProperty("disc")]
        public decimal Disc { get; set; }

        [JsonProperty("tAmount")]
        public decimal TAmount { get; set; }
    }

    internal class SaleBillHeaderDto
    {
        [JsonProperty("vDate")]
        public DateTime VDate { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("amount")]
        public decimal Amount { get; set; }

        [JsonProperty("discount")]
        public decimal Discount { get; set; }

        [JsonProperty("netAmount")]
        public decimal NetAmount { get; set; }

        [JsonProperty("cashReceipt")]
        public decimal CashReceipt { get; set; }

        [JsonProperty("cashBack")]
        public decimal CashBack { get; set; }

        [JsonProperty("descr")]
        public string Descr { get; set; }

        [JsonProperty("balance")]
        public decimal Balance { get; set; }
    }

    internal class SaleRetBillDto
    {
        [JsonProperty("lines")]
        public List<SaleRetBillLineDto> Lines { get; set; } = new List<SaleRetBillLineDto>();

        [JsonProperty("header")]
        public SaleRetBillHeaderDto Header { get; set; } = new SaleRetBillHeaderDto();

        [JsonProperty("accAddress")]
        public string AccAddress { get; set; }
    }

    internal class SaleRetBillLineDto
    {

        [JsonProperty("itemName")]
        public string ItemName { get; set; }

        [JsonProperty("qty")]
        public decimal Qty { get; set; }

        [JsonProperty("qtyInPack")]
        public decimal QtyInPack { get; set; }

        [JsonProperty("unitTitle")]
        public string Unit { get; set; }

        [JsonProperty("rate")]
        public decimal Rate { get; set; }

        [JsonProperty("grossRate")]
        public decimal GrossRate { get; set; }

        [JsonProperty("tAmount")]
        public decimal TAmount { get; set; }
    }

    internal class SaleRetBillHeaderDto
    {
        [JsonProperty("vDate")]
        public DateTime VDate { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("amount")]
        public decimal Amount { get; set; }

        [JsonProperty("discount")]
        public decimal Discount { get; set; }

        [JsonProperty("netAmount")]
        public decimal NetAmount { get; set; }

        [JsonProperty("cashReceipt")]
        public decimal CashReceipt { get; set; }

        [JsonProperty("cashBack")]
        public decimal CashBack { get; set; }

        [JsonProperty("descr")]
        public string Descr { get; set; }

        [JsonProperty("balance")]
        public decimal Balance { get; set; }
    }

    internal class PurchaseBillDto
    {
        [JsonProperty("lines")]
        public List<PurchaseBillLineDto> Lines { get; set; } = new List<PurchaseBillLineDto>();

        [JsonProperty("header")]
        public PurchaseBillHeaderDto Header { get; set; } = new PurchaseBillHeaderDto();

        [JsonProperty("accAddress")]
        public string AccAddress { get; set; }
    }

    internal class PurchaseSupplyComparisonDto
    {
        [JsonProperty("itemTitle")]
        public string ItemTitle { get; set; }

        [JsonProperty("lines")]
        public List<PurchaseSupplyComparisonLineDto> Lines { get; set; }
    }

    internal class PurchaseSupplyComparisonLineDto
    {
        [JsonProperty("date")]
        public DateTime Date { get; set; }

        [JsonProperty("dayName")]
        public string DayName { get; set; }

        [JsonProperty("purchaseQty")]
        public decimal PurchaseQty { get; set; }

        [JsonProperty("purchaseAvgRate")]
        public decimal PurchaseAvgRate { get; set; }

        [JsonProperty("purchaseAmount")]
        public decimal PurchaseAmount { get; set; }

        [JsonProperty("supplyQty")]
        public decimal SupplyQty { get; set; }

        [JsonProperty("supplyAvgRate")]
        public decimal SupplyAvgRate { get; set; }

        [JsonProperty("supplyAmount")]
        public decimal SupplyAmount { get; set; }

        [JsonProperty("diffQty")]
        public decimal DiffQty { get; set; }

        [JsonProperty("diffAmount")]
        public decimal DiffAmount { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }
    }

    internal class PurchaseBillLineDto
    {

        [JsonProperty("itemName")]
        public string ItemName { get; set; }

        [JsonProperty("qty")]
        public decimal Qty { get; set; }

        [JsonProperty("qtyInPack")]
        public decimal QtyInPack { get; set; }

        [JsonProperty("unitTitle")]
        public string Unit { get; set; }

        [JsonProperty("rate")]
        public decimal Rate { get; set; }

        [JsonProperty("tAmount")]
        public decimal TAmount { get; set; }
    }

    internal class PurchaseBillHeaderDto
    {
        [JsonProperty("vDate")]
        public DateTime VDate { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("amount")]
        public decimal Amount { get; set; }

        [JsonProperty("discount")]
        public decimal Discount { get; set; }

        [JsonProperty("netAmount")]
        public decimal NetAmount { get; set; }
    }

    internal class CustomerBalanceRecoveryDto
    {
        [JsonProperty("lines")]
        public List<CustomerBalanceRecoveryLineDto> Lines { get; set; } = new List<CustomerBalanceRecoveryLineDto>();
    }

    internal class CustomerBalanceRecoveryLineDto
    {
        [JsonProperty("customerAccountId")]
        public string CustomerAccountId { get; set; }

        [JsonProperty("customerTitle")]
        public string CustomerTitle { get; set; }

        [JsonProperty("phone")]
        public string Phone { get; set; }

        [JsonProperty("address")]
        public string Address { get; set; }

        [JsonProperty("previousBalance")]
        public decimal PreviousBalance { get; set; }

        [JsonProperty("currentBilling")]
        public decimal CurrentBilling { get; set; }

        [JsonProperty("totalDue")]
        public decimal TotalDue { get; set; }

        [JsonProperty("recoveryAmount")]
        public decimal RecoveryAmount { get; set; }

        [JsonProperty("closingBalance")]
        public decimal ClosingBalance { get; set; }

        [JsonProperty("recoveryPercentage")]
        public decimal RecoveryPercentage { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }
    }
    public class ProfitByCustomerDto
    {
        [JsonProperty("fromDate")]
        public DateTime FromDate { get; set; }

        [JsonProperty("toDate")]
        public DateTime ToDate { get; set; }

        [JsonProperty("totalSales")]
        public decimal TotalSales { get; set; }

        [JsonProperty("totalCost")]
        public decimal TotalCost { get; set; }

        [JsonProperty("grossProfit")]
        public decimal GrossProfit { get; set; }

        [JsonProperty("grossMarginPct")]
        public decimal GrossMarginPct { get; set; }

        [JsonProperty("totalQtySold")]
        public decimal TotalQtySold { get; set; }

        [JsonProperty("customerCount")]
        public int CustomerCount { get; set; }

        [JsonProperty("lines")]
        public List<ProfitByCustomerLineDto> Lines { get; set; } = new List<ProfitByCustomerLineDto>();
    }

    public class ProfitByCustomerLineDto
    {
        [JsonProperty("accountId")]
        public string AccountId { get; set; }

        [JsonProperty("accountTitle")]
        public string AccountTitle { get; set; }

        [JsonProperty("city")]
        public string City { get; set; }

        [JsonProperty("phone")]
        public string Phone { get; set; }

        [JsonProperty("invoiceCount")]
        public int InvoiceCount { get; set; }

        [JsonProperty("totalQty")]
        public decimal TotalQty { get; set; }

        [JsonProperty("totalSales")]
        public decimal TotalSales { get; set; }

        [JsonProperty("totalCost")]
        public decimal TotalCost { get; set; }

        [JsonProperty("grossProfit")]
        public decimal GrossProfit { get; set; }

        [JsonProperty("grossMarginPct")]
        public decimal GrossMarginPct { get; set; }

        [JsonProperty("details")]
        public List<ProfitByCustomerDetailLineDto> Details { get; set; }
    }

    public class ProfitByCustomerDetailLineDto
    {
        [JsonProperty("vDate")]
        public DateTime VDate { get; set; }

        [JsonProperty("vNo")]
        public string VNo { get; set; }

        [JsonProperty("vType")]
        public string VType { get; set; }

        [JsonProperty("itemId")]
        public string ItemId { get; set; }

        [JsonProperty("itemTitle")]
        public string ItemTitle { get; set; }

        [JsonProperty("unit")]
        public string Unit { get; set; }

        [JsonProperty("qty")]
        public decimal Qty { get; set; }

        [JsonProperty("saleRate")]
        public decimal SaleRate { get; set; }

        [JsonProperty("saleAmount")]
        public decimal SaleAmount { get; set; }

        [JsonProperty("costPrice")]
        public decimal CostPrice { get; set; }

        [JsonProperty("costAmount")]
        public decimal CostAmount { get; set; }

        [JsonProperty("profit")]
        public decimal Profit { get; set; }

        [JsonProperty("marginPct")]
        public decimal MarginPct { get; set; }
    }

    public class ProfitByItemDto
    {
        [JsonProperty("fromDate")]
        public DateTime FromDate { get; set; }

        [JsonProperty("toDate")]
        public DateTime ToDate { get; set; }

        [JsonProperty("totalSales")]
        public decimal TotalSales { get; set; }

        [JsonProperty("totalCost")]
        public decimal TotalCost { get; set; }

        [JsonProperty("grossProfit")]
        public decimal GrossProfit { get; set; }

        [JsonProperty("grossMarginPct")]
        public decimal GrossMarginPct { get; set; }

        [JsonProperty("totalQtySold")]
        public decimal TotalQtySold { get; set; }

        [JsonProperty("itemCount")]
        public int ItemCount { get; set; }

        [JsonProperty("lines")]
        public List<ProfitByItemLineDto> Lines { get; set; } = new List<ProfitByItemLineDto>();
    }

    public class ProfitByItemLineDto
    {
        [JsonProperty("itemId")]
        public string ItemId { get; set; }

        [JsonProperty("itemTitle")]
        public string ItemTitle { get; set; }

        [JsonProperty("category")]
        public string Category { get; set; }

        [JsonProperty("unit")]
        public string Unit { get; set; }

        [JsonProperty("totalQty")]
        public decimal TotalQty { get; set; }

        [JsonProperty("avgSaleRate")]
        public decimal AvgSaleRate { get; set; }

        [JsonProperty("totalSales")]
        public decimal TotalSales { get; set; }

        [JsonProperty("avgCostRate")]
        public decimal AvgCostRate { get; set; }

        [JsonProperty("totalCost")]
        public decimal TotalCost { get; set; }

        [JsonProperty("grossProfit")]
        public decimal GrossProfit { get; set; }

        [JsonProperty("grossMarginPct")]
        public decimal GrossMarginPct { get; set; }
    }

    public class SaleSummaryDto
    {
        [JsonProperty("fromDate")]
        public DateTime FromDate { get; set; }

        [JsonProperty("toDate")]
        public DateTime ToDate { get; set; }

        [JsonProperty("groupBy")]
        public string GroupBy { get; set; } = "day";

        [JsonProperty("totalInvoices")]
        public int TotalInvoices { get; set; }

        [JsonProperty("totalReturnInvoices")]
        public int TotalReturnInvoices { get; set; }

        [JsonProperty("totalQty")]
        public decimal TotalQty { get; set; }

        [JsonProperty("totalReturnQty")]
        public decimal TotalReturnQty { get; set; }

        [JsonProperty("netQty")]
        public decimal NetQty { get; set; }

        [JsonProperty("totalGrossSales")]
        public decimal TotalGrossSales { get; set; }

        [JsonProperty("totalDiscount")]
        public decimal TotalDiscount { get; set; }

        [JsonProperty("totalReturnAmount")]
        public decimal TotalReturnAmount { get; set; }

        [JsonProperty("totalNetSales")]
        public decimal TotalNetSales { get; set; }

        [JsonProperty("totalCashReceived")]
        public decimal TotalCashReceived { get; set; }

        [JsonProperty("totalCreditBalance")]
        public decimal TotalCreditBalance { get; set; }

        [JsonProperty("periodCount")]
        public int PeriodCount { get; set; }

        [JsonProperty("lines")]
        public List<SaleSummaryLineDto> Lines { get; set; } = new List<SaleSummaryLineDto>();
    }

    public class SaleSummaryLineDto
    {
        [JsonProperty("periodKey")]
        public string PeriodKey { get; set; }

        [JsonProperty("periodLabel")]
        public string PeriodLabel { get; set; }

        [JsonProperty("periodDate")]
        public DateTime PeriodDate { get; set; }

        [JsonProperty("invoiceCount")]
        public int InvoiceCount { get; set; }

        [JsonProperty("returnCount")]
        public int ReturnCount { get; set; }

        [JsonProperty("salesQty")]
        public decimal SalesQty { get; set; }

        [JsonProperty("returnQty")]
        public decimal ReturnQty { get; set; }

        [JsonProperty("netQty")]
        public decimal NetQty { get; set; }

        [JsonProperty("grossSales")]
        public decimal GrossSales { get; set; }

        [JsonProperty("discount")]
        public decimal Discount { get; set; }

        [JsonProperty("returnAmount")]
        public decimal ReturnAmount { get; set; }

        [JsonProperty("netSales")]
        public decimal NetSales { get; set; }

        [JsonProperty("cashReceived")]
        public decimal CashReceived { get; set; }

        [JsonProperty("creditBalance")]
        public decimal CreditBalance { get; set; }
    }

    public class PurchaseSummaryDto
    {
        [JsonProperty("fromDate")]
        public DateTime FromDate { get; set; }

        [JsonProperty("toDate")]
        public DateTime ToDate { get; set; }

        [JsonProperty("groupBy")]
        public string GroupBy { get; set; } = "day";

        [JsonProperty("totalInvoices")]
        public int TotalInvoices { get; set; }

        [JsonProperty("totalReturnInvoices")]
        public int TotalReturnInvoices { get; set; }

        [JsonProperty("totalQty")]
        public decimal TotalQty { get; set; }

        [JsonProperty("totalReturnQty")]
        public decimal TotalReturnQty { get; set; }

        [JsonProperty("netQty")]
        public decimal NetQty { get; set; }

        [JsonProperty("totalGrossPurchases")]
        public decimal TotalGrossPurchases { get; set; }

        [JsonProperty("totalDiscount")]
        public decimal TotalDiscount { get; set; }

        [JsonProperty("totalReturnAmount")]
        public decimal TotalReturnAmount { get; set; }

        [JsonProperty("totalNetPurchases")]
        public decimal TotalNetPurchases { get; set; }

        [JsonProperty("totalCashPaid")]
        public decimal TotalCashPaid { get; set; }

        [JsonProperty("totalCreditBalance")]
        public decimal TotalCreditBalance { get; set; }

        [JsonProperty("periodCount")]
        public int PeriodCount { get; set; }

        [JsonProperty("lines")]
        public List<PurchaseSummaryLineDto> Lines { get; set; } = new List<PurchaseSummaryLineDto>();
    }

    public class PurchaseSummaryLineDto
    {
        [JsonProperty("periodKey")]
        public string PeriodKey { get; set; }

        [JsonProperty("periodLabel")]
        public string PeriodLabel { get; set; }

        [JsonProperty("periodDate")]
        public DateTime PeriodDate { get; set; }

        [JsonProperty("invoiceCount")]
        public int InvoiceCount { get; set; }

        [JsonProperty("returnCount")]
        public int ReturnCount { get; set; }

        [JsonProperty("purchaseQty")]
        public decimal PurchaseQty { get; set; }

        [JsonProperty("returnQty")]
        public decimal ReturnQty { get; set; }

        [JsonProperty("netQty")]
        public decimal NetQty { get; set; }

        [JsonProperty("grossPurchases")]
        public decimal GrossPurchases { get; set; }

        [JsonProperty("discount")]
        public decimal Discount { get; set; }

        [JsonProperty("returnAmount")]
        public decimal ReturnAmount { get; set; }

        [JsonProperty("netPurchases")]
        public decimal NetPurchases { get; set; }

        [JsonProperty("cashPaid")]
        public decimal CashPaid { get; set; }

        [JsonProperty("creditBalance")]
        public decimal CreditBalance { get; set; }
    }
}
