using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using ERP.Classes;
using ERP.Services.Legacy;

namespace ERP
{
    public partial class frmNormalPurchase : Form
    {
        private readonly PurchaseApiService _apiService;
        private readonly ChartOfAccountApiService _chartOfAccountApiService;
        private readonly NarrationApiService _narrationApiService;
        private readonly ItemCategoryApiService _itemCategoryApiService;
        private readonly UnitApiService _unitApiService;
        private readonly InventoryApiService _inventoryApiService;
        private readonly MobileShopApiService _mobileShopApiService;
        private TextBox txtSellerCnic;
        private TextBox txtSellerContact;
        private Label lblSellerCnic;
        private Label lblSellerContact;
        private List<PurchaseDto> _queryList = new List<PurchaseDto>();

        private readonly DataTable dtItems = new DataTable();
        private DataTable dtUnits = new DataTable();
        private readonly DataTable dtCategories = new DataTable();
        private readonly DataTable dtAccounts = new DataTable();
        private readonly DataTable dtNarration = new DataTable();
        private readonly DataTable dtCashBankAccounts = new DataTable();
        private string _defaultCashAccountId = null;
        private decimal _lastCalculatedTotal = 0;

        private int currentRow;
        private bool resetRow = false;
        private bool FLogIn = true;
        private int VoucherIndex = 0;

        enum Navigators { Up, Down, Home, End }
        private readonly ERP.Controls.VoucherAttachmentsControl _attachmentsControl = new ERP.Controls.VoucherAttachmentsControl();

        public frmNormalPurchase()
        {
            InitializeComponent();
            _apiService = new PurchaseApiService();
            _chartOfAccountApiService = new ChartOfAccountApiService();
            _narrationApiService = new NarrationApiService();
            _itemCategoryApiService = new ItemCategoryApiService();
            _unitApiService = new UnitApiService();
            _inventoryApiService = new InventoryApiService();
            _mobileShopApiService = new MobileShopApiService();
            InitializeLookupTables();
            InitializePartyTransferPaymentUi();
            _attachmentsControl.Configure("purchases");
            tbDetail.Controls.Add(_attachmentsControl);
            dgvSale.Rows.Add();
            EnableDoubleBuffering(dgvSale);
            EnableDoubleBuffering(dgvPayments);
            txtDescription.TabStop = false;
            cmbNarration.TabStop = false;
            txtTotAmount.ReadOnly = true;
            txtCashReceipt.ReadOnly = true;
            txtBalance.ReadOnly = true;
            txtCashBack.ReadOnly = true;
            txtTotAmount.TabStop = false;
            txtCashReceipt.TabStop = false;
            txtBalance.TabStop = false;
            txtCashBack.TabStop = false;
            dgvSale.Enter += dgvSale_Enter;
            UserInfo.ApplyFormPermissions(this, AppResource.Purchases);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if ((keyData == Keys.Enter || keyData == Keys.Tab) && dgvSale.ContainsFocus)
            {
                if (HandleGridEnterNavigation())
                    return true;
            }

            if ((keyData == Keys.Enter || keyData == Keys.Tab) && dgvPayments.ContainsFocus)
            {
                if (HandlePaymentsEnterNavigation())
                    return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private static void EnableDoubleBuffering(Control control)
        {
            try
            {
                typeof(Control).InvokeMember(
                    "DoubleBuffered",
                    System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                    null,
                    control,
                    new object[] { true });
            }
            catch { }
        }

        private void dgvSale_Enter(object sender, EventArgs e)
        {
            if (IsHandleCreated && dgvSale.Rows.Count > 0 && clnItemNo != null)
            {
                BeginInvoke(new Action(() =>
                {
                    try
                    {
                        if (dgvSale.Rows.Count > 0 && clnItemNo != null)
                        {
                            int row = dgvSale.CurrentCell != null ? dgvSale.CurrentCell.RowIndex : 0;
                            if (row >= 0 && row < dgvSale.Rows.Count)
                            {
                                if (dgvSale.CurrentCell == null || dgvSale.CurrentCell.ColumnIndex == clnItemKey.Index)
                                {
                                    dgvSale.CurrentCell = dgvSale[clnItemNo.Index, row];
                                }
                            }
                        }
                    }
                    catch { }
                }));
            }
        }

        private void cmbAccounts_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                if (ApiSession.IsBarcodeFastScanEnabled && groupBox2.Visible && txtBarcode.Enabled)
                {
                    txtBarcode.Focus();
                    txtBarcode.SelectAll();
                }
                else
                {
                    dgvSale.Focus();
                    if (dgvSale.Rows.Count > 0 && clnItemNo != null)
                    {
                        int targetRow = dgvSale.CurrentCell != null ? dgvSale.CurrentCell.RowIndex : 0;
                        if (targetRow < 0 || targetRow >= dgvSale.Rows.Count) targetRow = 0;
                        dgvSale.CurrentCell = dgvSale[clnItemNo.Index, targetRow];
                    }
                }
            }
        }

        private void txtCashReceipt_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                btnSave.Focus();
            }
        }

        private void InitializeLookupTables()
        {
            dtItems.Columns.Add("Id", typeof(string));
            dtItems.Columns.Add("Title", typeof(string));
            dtItems.Columns.Add("fkItemcatagory", typeof(string));
            dtItems.Columns.Add("ItemKey", typeof(string));
            dtItems.Columns.Add("Barcode", typeof(string));
            dtItems.Columns.Add("PriRate", typeof(decimal));
            dtItems.Columns.Add("SecRate", typeof(decimal));
            dtItems.Columns.Add("PrimaryUnit", typeof(string));
            dtItems.Columns.Add("SecondaryUnit", typeof(string));
            dtItems.Columns.Add("DefaultUnit", typeof(string));
            dtItems.Columns.Add("RequireImei", typeof(bool));
            dtItems.Columns.Add("AdditionalUnits", typeof(string));
            dtItems.Columns.Add("SalePriRate", typeof(decimal));
            dtItems.Columns.Add("SaleSecRate", typeof(decimal));
            dtItems.Columns.Add("MinSalePrice", typeof(decimal));

            dtUnits.Columns.Add("Code", typeof(string));
            dtUnits.Columns.Add("Title", typeof(string));
            dtUnits.Columns.Add("ShortTitle", typeof(string));
            dtUnits.Columns.Add("ParentUnitId", typeof(string));
            dtUnits.Columns.Add("ConversionRatio", typeof(decimal));

            dtCategories.Columns.Add("Code", typeof(string));
            dtCategories.Columns.Add("Title", typeof(string));

            dtAccounts.Columns.Add("Account", typeof(string));
            dtAccounts.Columns.Add("Title", typeof(string));

            dtNarration.Columns.Add("Code", typeof(string));
            dtNarration.Columns.Add("Title", typeof(string));

            dtCashBankAccounts.Columns.Add("Account", typeof(string));
            dtCashBankAccounts.Columns.Add("Title", typeof(string));
        }

        private async System.Threading.Tasks.Task LoadLookupsAsync()
        {
            var accountsTask = _chartOfAccountApiService.GetSupplierAccountsAsync();
            var allPartiesTask = _chartOfAccountApiService.GetCustomerAccountsAsync();
            var narrationsTask = _narrationApiService.GetLookupAsync();
            var categoriesTask = _itemCategoryApiService.GetLookupAsync();
            var unitsTask = _unitApiService.GetLookupAsync();
            var itemsTask = _inventoryApiService.GetLookupAsync(null, true);
            var cashBankTask = _chartOfAccountApiService.GetCashBankAccountsAsync();
            await System.Threading.Tasks.Task.WhenAll(accountsTask, allPartiesTask, narrationsTask, categoriesTask, unitsTask, itemsTask, cashBankTask);

            dtItems.Rows.Clear();
            foreach (var item in itemsTask.Result)
                dtItems.Rows.Add(
                    item.Id, item.Title, item.ItemCategoryCode, item.ItemKey, item.Barcode,
                    item.LastPurchaseRate ?? item.PriRate, item.LastPurchaseSecRate ?? item.SecRate,
                    item.PrimaryUnit, item.SecondaryUnit, item.DefaultUnit, item.RequireImei == true, item.AdditionalUnits,
                    item.PriRate, item.SecRate, item.MinSalePrice.HasValue ? (object)item.MinSalePrice.Value : DBNull.Value);

            dtUnits = UnitConversionHelper.CreateUnitsTable(unitsTask.Result);

            dtCategories.Rows.Clear();
            foreach (var c in categoriesTask.Result)
                dtCategories.Rows.Add(c.Code, c.Title);

            dtAccounts.Rows.Clear();
            foreach (var a in accountsTask.Result)
                dtAccounts.Rows.Add(a.Account, a.Title);

            dtNarration.Rows.Clear();
            foreach (var n in narrationsTask.Result)
                dtNarration.Rows.Add(n.Code, n.Title);

            dtCashBankAccounts.Rows.Clear();
            _cashBankAccountIds.Clear();
            _defaultCashAccountId = null;
            foreach (var cb in cashBankTask.Result)
            {
                dtCashBankAccounts.Rows.Add(cb.Account, cb.Title);
                _cashBankAccountIds.Add(cb.Account);
                if (_defaultCashAccountId == null && (cb.Account.StartsWith(AccountHead.DefaultCashPrefix) || cb.Title.IndexOf("Cash", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    _defaultCashAccountId = cb.Account;
                }
            }
            if (_defaultCashAccountId == null && dtCashBankAccounts.Rows.Count > 0)
            {
                _defaultCashAccountId = dtCashBankAccounts.Rows[0]["Account"].ToString();
            }

            dtTransferParties.Rows.Clear();
            foreach (var a in allPartiesTask.Result)
            {
                if (string.IsNullOrWhiteSpace(a.Account) || _cashBankAccountIds.Contains(a.Account))
                    continue;
                string typeLabel = string.Equals(a.AccountType, "Vendor", StringComparison.OrdinalIgnoreCase) ? "Vendor" : "Customer";
                dtTransferParties.Rows.Add(a.Account, $"{a.Title} ({typeLabel})");
            }

            clnPayAccount.DataSource = dtCashBankAccounts;
            clnPayAccount.DisplayMember = "Title";
            clnPayAccount.ValueMember = "Account";

            if (dgvPayments.Rows.Count == 0)
            {
                EnsureDefaultPaymentRow(txtTotAmount.Value);
            }

            FillAccounts();
            FillNarration();
            FillCategories();
            FillItems();
            FillFilterAccounts();
            UnitConversionHelper.UpdateUnitColumnVisibility(dgvSale, clnUnit, clnQty, dtItems, dtUnits);
        }

        private void FillAccounts()
        {
            cmbAccounts.DataSource = dtAccounts.Copy();
            cmbAccounts.DisplayMember = "Title";
            cmbAccounts.ValueMember = "Account";
        }

        private void FillFilterAccounts()
        {
            cmbFilterAccounts.DataSource = dtAccounts.Copy();
            cmbFilterAccounts.DisplayMember = "Title";
            cmbFilterAccounts.ValueMember = "Account";
            cmbFilterAccounts.SelectedIndex = -1;
        }

        private void FillNarration()
        {
            cmbNarration.DataSource = dtNarration.Copy();
            cmbNarration.DisplayMember = "Title";
            cmbNarration.ValueMember = "Code";
        }

        private void FillCategories()
        {
        }

        private void FillItems()
        {
            clnItemNo.DataSource = dtItems.Copy();
            clnItemNo.DisplayMember = "Title";
            clnItemNo.ValueMember = "Id";
        }

        private ERP.Controls.PaginationControl _pager;
        private string _qFrom = "", _qTo = "", _qAccount = "", _qVoucherNo = "";
        private int _qPageSize = 20;

        private void EnsurePager()
        {
            if (_pager != null) return;
            _pager = new ERP.Controls.PaginationControl();
            _pager.PageChanged += async (s, e) =>
            {
                try
                {
                    await FillQueryAsync(_qFrom, _qTo, _qAccount, _qVoucherNo, e.PageNumber, e.PageSize);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading purchases: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            _pager.Attach(tbQuery, dgvQuery);
        }

        private async System.Threading.Tasks.Task FillQueryAsync(
            string fromDate = "", string toDate = "",
            string account = "", string voucherNo = "",
            int pageNumber = 1, int pageSize = 0)
        {
            EnsurePager();
            _qFrom = fromDate; _qTo = toDate; _qAccount = account; _qVoucherNo = voucherNo;
            if (pageSize > 0) _qPageSize = pageSize;

            var page = await _apiService.GetPagedListAsync(fromDate, toDate, account, voucherNo, pageNumber, _qPageSize);
            _queryList = page.Data;
            _pager.SetPagination(page.CurrentPage, page.TotalPages, page.TotalCount, page.PageSize);
            _qPageSize = page.PageSize;

            dgvQuery.Rows.Clear();
            for (int i = 0; i < _queryList.Count; i++)
            {
                var r = _queryList[i];
                dgvQuery.Rows.Add(
                    r.Date.ToString("dd-MMM-yyyy"),
                    "PU-" + r.VoucherNo,
                    r.Account,
                    r.CreatedBy + " | " + r.CreatedOn.ToString("dd-MMM-yyyy hh:mm:ss tt"),
                    !string.IsNullOrWhiteSpace(r.LastModifiedBy)
                        ? r.LastModifiedBy + " | " + r.LastModifiedOn.Value.ToString("dd-MMM-yyyy hh:mm:ss tt")
                        : null);
            }
        }

        internal async System.Threading.Tasks.Task FillPurchaseAsync(string vno)
        {
            var lines = await _apiService.GetDetailAsync(vno);
            txtVoucherNo.Text = "PU-" + vno;
            await _attachmentsControl.LoadForVoucherAsync(vno);
            dgvSale.Rows.Clear();
            dgvPayments.Rows.Clear();
            try
            {
                var payments = await _apiService.GetPaymentsAsync(vno);
                if (payments != null && payments.Count > 0)
                {
                    foreach (var p in payments)
                    {
                        int pIdx = dgvPayments.Rows.Add();
                        dgvPayments[clnPaySeq.Index, pIdx].Value = p.Seq > 0 ? p.Seq.ToString() : (pIdx + 1).ToString();
                        BindPaymentRowMode(pIdx, !_cashBankAccountIds.Contains(p.AccountId), p.AccountId);
                        dgvPayments[clnPayAmount.Index, pIdx].Value = p.Amount.ToString("N2");
                        dgvPayments[clnPayReference.Index, pIdx].Value = p.Reference ?? "";
                    }
                }
            }
            catch { }
            CalcPaymentTotals();

            if (lines.Count > 0)
            {
                var first = lines[0];
                dtpDate.Value = first.Date;
                cmbAccounts.SelectedValue = first.AccountId;
                if (string.IsNullOrWhiteSpace(first.Narration))
                    cmbNarration.SelectedIndex = -1;
                else
                    cmbNarration.SelectedValue = first.Narration;
                txtDescription.Text = first.Description;
                txtCreatedBy.Text = first.CreatedBy + " | " + first.CreatedOn.ToString("dd-MMM-yyyy hh:mm:ss tt");
                txtEditBy.Text = !string.IsNullOrWhiteSpace(first.LastModifiedBy)
                    ? first.LastModifiedBy + " | " + first.LastModifiedOn.Value.ToString("dd-MMM-yyyy hh:mm:ss tt") : null;
                txtCashReceipt.Text = (first.CashPaid ?? 0).ToString("N2");
                txtCashBack.Text = (first.CashBack ?? 0).ToString("N2");

                for (int i = 0; i < lines.Count; i++)
                {
                    var l = lines[i];
                    int ind = dgvSale.Rows.Add();
                    var row = dgvSale.Rows[ind];
                    row.Cells[clnSeq.Index].Value = l.Seq.ToString();
                    row.Cells[clnItemKey.Index].Value = l.ItemKey;
                    row.Cells[clnItemNo.Index].Value = null;
                    row.Cells[clnUnit.Index].Value = null;
                    row.Cells[clnRate.Index].Value = l.Rate.ToString("0.##");
                    row.Cells[clnAddless.Index].Value = l.AddLess.ToString("0.##");
                    row.Cells[clnAmount.Index].Value = l.Amount.ToString("N2");
                    row.Cells[clnStatus.Index].Value = "0";


                    SetcmbItemSource(l.ItemCategoryCode, ind);
                    dgvSale[clnItemNo.Index, ind].Value = l.ItemId;

                    DataRow itemRow = dtItems.Select("Id = '" + l.ItemId.Replace("'", "''") + "'").FirstOrDefault();
                    decimal displayQty = l.Qty;
                    string displayUnitId = l.Unit;
                    if (itemRow != null)
                    {
                        DataRowView drv = dtItems.DefaultView[dtItems.Rows.IndexOf(itemRow)];
                        SetcmbUnitSource(drv, ind);
                        UnitConversionHelper.ResolveDisplayQtyAndUnit(l.Qty, itemRow, dtUnits, out displayQty, out displayUnitId);
                        UnitConversionHelper.BindRowUnitComboBox(row, clnUnit.Index, itemRow, dtUnits, displayUnitId);
                    }
                    else
                    {
                        SetAllUnitsSource(ind);
                        dgvSale[clnUnit.Index, ind].Value = l.Unit;
                    }

                    row.Cells[clnQty.Index].Value = displayQty.ToString("0.####");
                    dgvSale[clnRate.Index, ind].Value = l.Rate.ToString("0.##");

                    if (ApiSession.HasSecondaryQty && dgvSale.Columns.Contains("clnSecQty"))
                    {
                        dgvSale["clnSecQty", ind].Value = (l.SecQty ?? 0).ToString("0.##");
                        dgvSale["clnSecRate", ind].Value = (l.SecRate ?? 0).ToString("0.##");
                    }

                    if (ApiSession.HasMobileShopFeature && dgvSale.Columns.Contains("clnImei"))
                    {
                        dgvSale["clnImei", ind].Value = l.Imei;
                        dgvSale["clnImei2", ind].Value = l.Imei2;
                        dgvSale["clnPtaStatus", ind].Value = l.PtaStatus;
                        dgvSale["clnBatteryHealth", ind].Value = l.BatteryHealth?.ToString();
                        dgvSale["clnConditionNote", ind].Value = l.ConditionNote;
                    }
                }

                if (ApiSession.HasMobileShopFeature && txtSellerCnic != null)
                {
                    var master = _queryList.FirstOrDefault(q => q.VoucherNo == vno);
                    txtSellerCnic.Text = master?.SellerCnic ?? "";
                    txtSellerContact.Text = master?.SellerContact ?? "";
                }
            }

            if (dgvPayments.Rows.Count == 0 && lines.Count > 0)
            {
                EnsureDefaultPaymentRow(lines[0].CashPaid ?? 0);
            }
            CalcPaymentTotals();

            dgvSale.Rows.Add();
            CalcTotAmount();
        }

        internal void FillPurchase(string vno)
        {
            _ = FillPurchaseAsync(vno);
        }

        private void CalcTotAmount()
        {
            decimal totAmount = 0;
            try
            {
                totAmount = (from DataGridViewRow row in dgvSale.Rows
                             where row.Cells[clnAmount.Index].Value != null
                             select ParseDecimal(row.Cells[clnAmount.Index].Value)).Sum();
            }
            catch { }

            lblTotAmount.Text = totAmount.ToString();
            txtTotAmount.Text = totAmount.ToString("N2");

            if (dgvPayments.Rows.Count <= 1)
            {
                if (dgvPayments.Rows.Count == 0)
                {
                    EnsureDefaultPaymentRow(totAmount);
                }
                else
                {
                    decimal currentPay = ParseDecimal(dgvPayments[clnPayAmount.Index, 0].Value);
                    if (string.IsNullOrWhiteSpace(txtVoucherNo.Text) || currentPay == 0 || currentPay == _lastCalculatedTotal)
                    {
                        dgvPayments[clnPayAmount.Index, 0].Value = totAmount.ToString("N2");
                    }
                }
            }
            _lastCalculatedTotal = totAmount;
            CalcPaymentTotals();
        }

        private static decimal ParseDecimal(object value)
        {
            decimal parsed;
            return decimal.TryParse(Convert.ToString(value), out parsed) ? parsed : 0;
        }

        private void AllowNewRow()
        {
            if (dgvSale.CurrentRow != null && dgvSale.CurrentRow.Index == dgvSale.Rows[dgvSale.Rows.Count - 1].Index)
            {
                if (dgvSale.CurrentRow.Cells[clnItemNo.Index].Value != null && !string.IsNullOrWhiteSpace(dgvSale.CurrentRow.Cells[clnItemNo.Index].Value.ToString()))
                {
                    int newIdx = dgvSale.Rows.Add();
                    ClearRowValues(newIdx);
                }
            }
        }

        private void ClearRowValues(int rowIdx)
        {
            if (rowIdx < 0 || rowIdx >= dgvSale.Rows.Count) return;
            var row = dgvSale.Rows[rowIdx];
            row.Cells[clnItemNo.Index].Value = null;
            row.Cells[clnItemKey.Index].Value = null;
            if (clnUnit != null) row.Cells[clnUnit.Index].Value = null;
            row.Cells[clnQty.Index].Value = null;
            row.Cells[clnRate.Index].Value = null;
            row.Cells[clnAddless.Index].Value = null;
            row.Cells[clnAmount.Index].Value = null;
            if (dgvSale.Columns.Contains("clnSecQty")) row.Cells["clnSecQty"].Value = null;
            if (dgvSale.Columns.Contains("clnSecRate")) row.Cells["clnSecRate"].Value = null;
            row.Tag = null;
        }

        private void RecalculateRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= dgvSale.Rows.Count) return;

            decimal qty = ParseDecimal(dgvSale[clnQty.Index, rowIndex].Value);
            decimal rate = ParseDecimal(dgvSale[clnRate.Index, rowIndex].Value);
            decimal addLess = ParseDecimal(dgvSale[clnAddless.Index, rowIndex].Value);

            decimal secQty = 0;
            decimal secRate = 0;
            if (ApiSession.HasSecondaryQty && dgvSale.Columns.Contains("clnSecQty"))
            {
                secQty = ParseDecimal(dgvSale["clnSecQty", rowIndex].Value);
                secRate = ParseDecimal(dgvSale["clnSecRate", rowIndex].Value);
            }

            dgvSale[clnQty.Index, rowIndex].Value = qty.ToString();
            dgvSale[clnRate.Index, rowIndex].Value = rate.ToString();
            dgvSale[clnAddless.Index, rowIndex].Value = addLess.ToString();
            if (ApiSession.HasSecondaryQty && dgvSale.Columns.Contains("clnSecQty"))
            {
                dgvSale["clnSecQty", rowIndex].Value = secQty.ToString();
                dgvSale["clnSecRate", rowIndex].Value = secRate.ToString();
            }

            string rowItemId = Convert.ToString(dgvSale[clnItemNo.Index, rowIndex].Value);
            DataRow rowItem = !string.IsNullOrWhiteSpace(rowItemId)
                ? dtItems.Select("Id = '" + rowItemId.Replace("'", "''") + "'").FirstOrDefault()
                : null;
            string selectedUnitId = Convert.ToString(dgvSale[clnUnit.Index, rowIndex].Value);
            decimal baseQty = UnitConversionHelper.ConvertToBasePrimaryQty(qty, selectedUnitId, rowItem, dtUnits);

            dgvSale[clnAmount.Index, rowIndex].Value = decimal.Round((baseQty * rate) + addLess + (secQty * secRate), 2).ToString();
            CalcTotAmount();
        }

        private void SetupSecondaryQtyColumns()
        {
            clnUnit.Visible = false;

            if (ApiSession.HasSecondaryQty)
            {
                clnQty.HeaderText = "Single Qty";
                clnRate.HeaderText = "Single Rate";

                if (!dgvSale.Columns.Contains("clnSecQty"))
                {
                    var colSecQty = new DataGridViewTextBoxColumn
                    {
                        Name = "clnSecQty",
                        HeaderText = "Pack Qty",
                        Width = 80,
                        DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
                    };
                    var colSecRate = new DataGridViewTextBoxColumn
                    {
                        Name = "clnSecRate",
                        HeaderText = "Pack Rate",
                        Width = 80,
                        DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
                    };
                    dgvSale.Columns.Add(colSecQty);
                    dgvSale.Columns.Add(colSecRate);
                }
                else
                {
                    dgvSale.Columns["clnSecQty"].Visible = true;
                    dgvSale.Columns["clnSecRate"].Visible = true;
                }

                int dIdx = 0;
                clnSeq.DisplayIndex = dIdx++;
                clnItemKey.DisplayIndex = dIdx++;
                clnItemNo.DisplayIndex = dIdx++;
                clnQty.DisplayIndex = dIdx++;
                if (dgvSale.Columns.Contains("clnSecQty")) dgvSale.Columns["clnSecQty"].DisplayIndex = dIdx++;
                clnRate.DisplayIndex = dIdx++;
                if (dgvSale.Columns.Contains("clnSecRate")) dgvSale.Columns["clnSecRate"].DisplayIndex = dIdx++;
                clnAddless.DisplayIndex = dIdx++;
                clnAmount.DisplayIndex = dIdx++;
                if (clnStatus != null) clnStatus.DisplayIndex = dIdx++;
            }
            else
            {
                clnQty.HeaderText = "Qty";
                clnRate.HeaderText = "Rate";

                if (dgvSale.Columns.Contains("clnSecQty"))
                    dgvSale.Columns["clnSecQty"].Visible = false;
                if (dgvSale.Columns.Contains("clnSecRate"))
                    dgvSale.Columns["clnSecRate"].Visible = false;

                int dIdx = 0;
                clnSeq.DisplayIndex = dIdx++;
                clnItemKey.DisplayIndex = dIdx++;
                clnItemNo.DisplayIndex = dIdx++;
                clnQty.DisplayIndex = dIdx++;
                clnRate.DisplayIndex = dIdx++;
                clnAddless.DisplayIndex = dIdx++;
                clnAmount.DisplayIndex = dIdx++;
                if (clnStatus != null) clnStatus.DisplayIndex = dIdx++;
            }
        }

        private void SetupMobileShop()
        {
            if (ApiSession.HasMobileShopFeature)
            {
                if (txtSellerCnic == null)
                {
                    lblSellerCnic = new Label { Text = "Seller CNIC:", AutoSize = true, Location = new Point(550, 72) };
                    txtSellerCnic = new TextBox { Location = new Point(630, 70), Width = 130 };
                    lblSellerContact = new Label { Text = "Seller Mobile:", AutoSize = true, Location = new Point(550, 96) };
                    txtSellerContact = new TextBox { Location = new Point(630, 94), Width = 130 };
                    grpInvoiceDetail.Controls.Add(lblSellerCnic);
                    grpInvoiceDetail.Controls.Add(txtSellerCnic);
                    grpInvoiceDetail.Controls.Add(lblSellerContact);
                    grpInvoiceDetail.Controls.Add(txtSellerContact);
                }

                if (!dgvSale.Columns.Contains("clnImei"))
                {
                    var colImei = new DataGridViewTextBoxColumn
                    {
                        Name = "clnImei",
                        HeaderText = "IMEI / Serial",
                        Width = 140
                    };
                    var colImei2 = new DataGridViewTextBoxColumn
                    {
                        Name = "clnImei2",
                        HeaderText = "IMEI 2",
                        Width = 140
                    };
                    var colPta = new DataGridViewComboBoxColumn
                    {
                        Name = "clnPtaStatus",
                        HeaderText = "PTA Status",
                        Width = 110,
                        DisplayStyle = DataGridViewComboBoxDisplayStyle.ComboBox
                    };
                    colPta.Items.AddRange("Official PTA", "Non-PTA", "CPID", "Patched", "JV");

                    var colBattery = new DataGridViewTextBoxColumn
                    {
                        Name = "clnBatteryHealth",
                        HeaderText = "Battery %",
                        Width = 70
                    };
                    var colCondition = new DataGridViewTextBoxColumn
                    {
                        Name = "clnConditionNote",
                        HeaderText = "Condition / Note",
                        Width = 120
                    };

                    int insertIndex = clnItemNo.Index + 1;
                    dgvSale.Columns.Insert(insertIndex, colImei);
                    dgvSale.Columns.Insert(insertIndex + 1, colImei2);
                    dgvSale.Columns.Insert(insertIndex + 2, colPta);
                    dgvSale.Columns.Insert(insertIndex + 3, colBattery);
                    dgvSale.Columns.Insert(insertIndex + 4, colCondition);
                }
                else
                {
                    dgvSale.Columns["clnImei"].Visible = true;
                    dgvSale.Columns["clnImei2"].Visible = true;
                    dgvSale.Columns["clnPtaStatus"].Visible = true;
                    dgvSale.Columns["clnBatteryHealth"].Visible = true;
                    dgvSale.Columns["clnConditionNote"].Visible = true;
                }
            }
            else
            {
                if (txtSellerCnic != null)
                {
                    lblSellerCnic.Visible = false;
                    txtSellerCnic.Visible = false;
                    lblSellerContact.Visible = false;
                    txtSellerContact.Visible = false;
                }
                if (dgvSale.Columns.Contains("clnImei")) dgvSale.Columns["clnImei"].Visible = false;
                if (dgvSale.Columns.Contains("clnImei2")) dgvSale.Columns["clnImei2"].Visible = false;
                if (dgvSale.Columns.Contains("clnPtaStatus")) dgvSale.Columns["clnPtaStatus"].Visible = false;
                if (dgvSale.Columns.Contains("clnBatteryHealth")) dgvSale.Columns["clnBatteryHealth"].Visible = false;
                if (dgvSale.Columns.Contains("clnConditionNote")) dgvSale.Columns["clnConditionNote"].Visible = false;
            }

            if (!dgvSale.Columns.Contains("clnSalePrice"))
            {
                var colSalePrice = new DataGridViewTextBoxColumn
                {
                    Name = "clnSalePrice",
                    HeaderText = "Sale Price",
                    Width = 85,
                    Visible = ApiSession.AllowSalePriceUpdateInPurchase,
                    DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight }
                };
                var colCatPrices = new DataGridViewButtonColumn
                {
                    Name = "clnCatPrices",
                    HeaderText = "Cat. Rates",
                    Text = "Rates",
                    UseColumnTextForButtonValue = true,
                    Visible = ApiSession.AllowSalePriceUpdateInPurchase,
                    Width = 75
                };

                int insertIdx = clnAmount != null ? clnAmount.Index : dgvSale.Columns.Count;
                dgvSale.Columns.Insert(insertIdx, colSalePrice);
                dgvSale.Columns.Insert(insertIdx + 1, colCatPrices);
            }
            else
            {
                dgvSale.Columns["clnSalePrice"].Visible = ApiSession.AllowSalePriceUpdateInPurchase;
                dgvSale.Columns["clnCatPrices"].Visible = ApiSession.AllowSalePriceUpdateInPurchase;
            }
        }

        private async void frmPurchase_Load(object sender, EventArgs e)
        {
            try
            {
                SetupSecondaryQtyColumns();
                SetupMobileShop();
                ApplyBarcodeFastScanVisibility();
                await LoadLookupsAsync();
                await FillQueryAsync();
                if (_queryList.Count > 0 && txtVoucherNo.Text == "")
                    await FillPurchaseAsync(_queryList[VoucherIndex].VoucherNo);
                FLogIn = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading purchase data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyBarcodeFastScanVisibility()
        {
            try
            {
                if (groupBox2 == null) return;
                int bottomBoundary = grpPayments != null ? grpPayments.Top : Math.Min(panel1.Top, groupBox3.Top);

                if (!ApiSession.IsBarcodeFastScanEnabled)
                {
                    groupBox2.Visible = false;
                    dgvSale.Location = new System.Drawing.Point(groupBox2.Location.X, groupBox2.Location.Y);
                    dgvSale.Height = bottomBoundary - dgvSale.Top - 8;
                }
                else
                {
                    groupBox2.Visible = true;
                    dgvSale.Location = new System.Drawing.Point(groupBox2.Location.X, groupBox2.Bottom + 6);
                    dgvSale.Height = bottomBoundary - dgvSale.Top - 8;
                    txtBarcode.Focus();
                }
            }
            catch { }
        }

        private void dgvPurchase_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
        {
            int seq = 0;
            try
            {
                seq = (int)(from DataGridViewRow row in dgvSale.Rows
                            where row.Cells[clnSeq.Index].Value != null && row.Cells[clnSeq.Index].Value.ToString() != ""
                            select int.Parse(row.Cells[clnSeq.Index].Value.ToString())).Max();
            }
            catch { }

            if (dgvSale.Rows[e.RowIndex].Cells[clnSeq.Index].Value == null)
            {
                dgvSale.Rows[e.RowIndex].Cells[clnSeq.Index].Value = (seq + 1).ToString();
                dgvSale.Rows[e.RowIndex].Cells[clnStatus.Index].Value = "0";
            }
        }

        private void frmPurchase_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F2 && ApiSession.IsBarcodeFastScanEnabled && groupBox2.Visible)
            {
                txtBarcode.Focus();
                txtBarcode.SelectAll();
                e.SuppressKeyPress = true;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F1)
            {
                btnPreview.PerformClick();
            }
            else if (e.KeyCode == Keys.F3)
            {
                btnNew.PerformClick();
            }
            else if (e.KeyCode == Keys.F5)
            {
                btnSave.PerformClick();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                btnClose.PerformClick();
            }
            else if (!txtBarcode.Focused && e.KeyCode == Keys.Enter && !dgvSale.Focused)
            {
                e.SuppressKeyPress = true;
                SendKeys.Send("{tab}");
            }
        }

        private void dgvPurchase_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (e.Control is ComboBox cmb)
            {
                cmb.SelectedIndexChanged -= new EventHandler(cmbItem_SelectedIndexChanged);
                cmb.SelectionChangeCommitted -= new EventHandler(cmbItem_SelectionChangeCommitted);
                cmb.SelectionChangeCommitted -= new EventHandler(cmbUnit_SelectionChangeCommitted);

                if (dgvSale.CurrentCell != null && dgvSale.CurrentCell.ColumnIndex == clnItemNo.Index)
                {
                    cmb.DropDownStyle = ComboBoxStyle.DropDown;
                    cmb.AutoCompleteSource = AutoCompleteSource.ListItems;
                    cmb.AutoCompleteMode = AutoCompleteMode.SuggestAppend;

                    var cellVal = dgvSale.CurrentCell.Value;
                    if (cellVal == null || string.IsNullOrWhiteSpace(cellVal.ToString()))
                    {
                        try
                        {
                            cmb.SelectedIndex = -1;
                            cmb.Text = "";
                        }
                        catch { }
                    }
                    else
                    {
                        try
                        {
                            cmb.SelectedValue = cellVal.ToString();
                        }
                        catch { }
                    }

                    cmb.SelectedIndexChanged += new EventHandler(cmbItem_SelectedIndexChanged);
                    cmb.SelectionChangeCommitted += new EventHandler(cmbItem_SelectionChangeCommitted);
                }
                else if (dgvSale.CurrentCell != null && dgvSale.CurrentCell.ColumnIndex == clnUnit.Index)
                {
                    cmb.DropDownStyle = ComboBoxStyle.DropDownList;
                    var cellVal = dgvSale.CurrentCell.Value;
                    if (cellVal != null && !string.IsNullOrWhiteSpace(cellVal.ToString()))
                    {
                        try { cmb.SelectedValue = cellVal.ToString(); } catch { }
                    }
                    cmb.SelectionChangeCommitted += new EventHandler(cmbUnit_SelectionChangeCommitted);
                }
            }
            else if (dgvSale.CurrentCell != null && (
                dgvSale.CurrentCell.ColumnIndex == clnRate.Index ||
                dgvSale.CurrentCell.ColumnIndex == clnQty.Index ||
                dgvSale.CurrentCell.ColumnIndex == clnAddless.Index ||
                (dgvSale.Columns.Contains("clnSecQty") && dgvSale.CurrentCell.ColumnIndex == dgvSale.Columns["clnSecQty"].Index) ||
                (dgvSale.Columns.Contains("clnSecRate") && dgvSale.CurrentCell.ColumnIndex == dgvSale.Columns["clnSecRate"].Index)))
            {
                TextBox tb = e.Control as TextBox;
                if (tb != null && e.Control.Text != null)
                {
                    if (dgvSale.CurrentCell.ColumnIndex == clnRate.Index || (dgvSale.Columns.Contains("clnSecRate") && dgvSale.CurrentCell.ColumnIndex == dgvSale.Columns["clnSecRate"].Index))
                    {
                        tb.KeyPress -= new KeyPressEventHandler(tbRate_KeyPress);
                        tb.KeyPress += new KeyPressEventHandler(tbRate_KeyPress);
                    }
                    else if (dgvSale.CurrentCell.ColumnIndex == clnAddless.Index)
                    {
                        tb.KeyPress -= new KeyPressEventHandler(tbAddless_KeyPress);
                        tb.KeyPress += new KeyPressEventHandler(tbAddless_KeyPress);
                    }
                    else
                    {
                        tb.KeyPress -= new KeyPressEventHandler(tbQty_KeyPress);
                        tb.KeyPress += new KeyPressEventHandler(tbQty_KeyPress);
                    }
                }
            }
        }

        private void tbAddless_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (dgvSale.CurrentCell.ColumnIndex == clnAddless.Index)
            {
                if ((sender as TextBox).SelectedText.Length > 0)
                {
                    int selind = (sender as TextBox).SelectionStart;
                    (sender as TextBox).Text = (sender as TextBox).Text.Replace((sender as TextBox).SelectedText, "");
                    (sender as TextBox).SelectionStart = selind;
                    (sender as TextBox).SelectionLength = 0;
                }
                if (!char.IsControl(e.KeyChar)
                    && !char.IsDigit(e.KeyChar)
                    && !((sender as TextBox).Text.Count(a => a == '.') == 0 && e.KeyChar == '.')
                    && !(((sender as TextBox).Text.Count(a => a == '-') == 0 && e.KeyChar == '-') && (sender as TextBox).SelectionStart == 0))
                {
                    e.Handled = true;
                }
            }
        }

        private const string PayModeCashBank = "Cash / Bank";
        private const string PayModePartyTransfer = "Party Transfer";
        private DataGridViewComboBoxColumn _clnPayMode;
        private Button _btnAddPartyTransfer;
        private readonly DataTable dtTransferParties = new DataTable();
        private bool _updatingPaymentModeCell = false;

        private void InitializePartyTransferPaymentUi()
        {
            if (dtTransferParties.Columns.Count == 0)
            {
                dtTransferParties.Columns.Add("Account", typeof(string));
                dtTransferParties.Columns.Add("Title", typeof(string));
            }

            _clnPayMode = new DataGridViewComboBoxColumn
            {
                Name = "clnPayMode",
                HeaderText = "Mode",
                FlatStyle = FlatStyle.Flat,
                Width = 112
            };
            _clnPayMode.Items.AddRange(PayModeCashBank, PayModePartyTransfer);
            dgvPayments.Columns.Insert(1, _clnPayMode);

            clnPaySeq.Width = 38;
            clnPayAccount.HeaderText = "Account / Party";
            clnPayAccount.Width = 235;
            clnPayAmount.Width = 120;
            clnPayReference.Width = 200;
            clnPayDelete.Width = 42;

            _btnAddPartyTransfer = new Button
            {
                Name = "btnAddPartyTransfer",
                Text = "+ Party",
                Location = new Point(btnAddPayment.Location.X, btnAddPayment.Bottom + 6),
                Size = new Size(btnAddPayment.Width, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(245, 243, 255),
                ForeColor = Color.FromArgb(124, 58, 237),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            _btnAddPartyTransfer.FlatAppearance.BorderColor = Color.FromArgb(196, 181, 253);
            _btnAddPartyTransfer.Click += btnAddPartyTransfer_Click;
            grpPayments.Controls.Add(_btnAddPartyTransfer);

            dgvPayments.CurrentCellDirtyStateChanged += (s, ev) =>
            {
                if (dgvPayments.IsCurrentCellDirty && dgvPayments.CurrentCell != null && dgvPayments.CurrentCell.ColumnIndex == _clnPayMode.Index)
                {
                    dgvPayments.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            dgvPayments.CellValueChanged += (s, ev) =>
            {
                if (_updatingPaymentModeCell || ev.RowIndex < 0 || _clnPayMode == null) return;
                if (ev.ColumnIndex == _clnPayMode.Index)
                {
                    var mode = Convert.ToString(dgvPayments[_clnPayMode.Index, ev.RowIndex].Value);
                    bool isParty = string.Equals(mode, PayModePartyTransfer, StringComparison.OrdinalIgnoreCase);
                    BindPaymentRowMode(ev.RowIndex, isParty, null);
                }
            };
            dgvPayments.DataError += (s, ev) => { ev.ThrowException = false; };
        }

        private void BindPaymentRowMode(int rowIndex, bool isPartyTransfer, string selectedAccountId)
        {
            if (rowIndex < 0 || rowIndex >= dgvPayments.Rows.Count) return;
            _updatingPaymentModeCell = true;
            try
            {
                if (_clnPayMode != null)
                {
                    dgvPayments[_clnPayMode.Index, rowIndex].Value = isPartyTransfer ? PayModePartyTransfer : PayModeCashBank;
                }

                var accCell = dgvPayments.Rows[rowIndex].Cells[clnPayAccount.Index] as DataGridViewComboBoxCell;
                if (accCell == null) return;

                if (isPartyTransfer)
                {
                    var invoicePartyId = cmbAccounts.SelectedValue?.ToString();
                    var view = new DataView(dtTransferParties);
                    if (!string.IsNullOrWhiteSpace(invoicePartyId) && string.IsNullOrWhiteSpace(selectedAccountId))
                    {
                        view.RowFilter = $"Account <> '{invoicePartyId.Replace("'", "''")}'";
                    }
                    accCell.Value = null;
                    accCell.DataSource = view;
                    accCell.DisplayMember = "Title";
                    accCell.ValueMember = "Account";
                    if (!string.IsNullOrWhiteSpace(selectedAccountId) &&
                        dtTransferParties.Select($"Account = '{selectedAccountId.Replace("'", "''")}'").Length > 0)
                    {
                        accCell.Value = selectedAccountId;
                    }
                }
                else
                {
                    accCell.Value = null;
                    accCell.DataSource = dtCashBankAccounts;
                    accCell.DisplayMember = "Title";
                    accCell.ValueMember = "Account";
                    var targetId = !string.IsNullOrWhiteSpace(selectedAccountId) ? selectedAccountId : _defaultCashAccountId;
                    if (!string.IsNullOrWhiteSpace(targetId) &&
                        dtCashBankAccounts.Select($"Account = '{targetId.Replace("'", "''")}'").Length > 0)
                    {
                        accCell.Value = targetId;
                    }
                }
            }
            finally
            {
                _updatingPaymentModeCell = false;
            }
        }

        private void EnsureDefaultPaymentRow(decimal defaultAmount)
        {
            if (dgvPayments.Rows.Count == 0)
            {
                int idx = dgvPayments.Rows.Add();
                dgvPayments[clnPaySeq.Index, idx].Value = "1";
                BindPaymentRowMode(idx, false, _defaultCashAccountId);
                dgvPayments[clnPayAmount.Index, idx].Value = defaultAmount.ToString("N2");
                dgvPayments[clnPayReference.Index, idx].Value = "";
            }
        }

        private decimal GetTotalPaid()
        {
            decimal sum = 0;
            foreach (DataGridViewRow r in dgvPayments.Rows)
            {
                if (r.IsNewRow) continue;
                sum += ParseDecimal(r.Cells[clnPayAmount.Index].Value);
            }
            return sum;
        }

        private void CalcPaymentTotals()
        {
            decimal totalPaid = GetTotalPaid();
            txtCashReceipt.Text = totalPaid.ToString("N2");
            decimal netBill = txtTotAmount.Value;
            if (totalPaid > netBill)
            {
                txtCashBack.Text = (totalPaid - netBill).ToString("N2");
                txtBalance.Text = "0.00";
            }
            else
            {
                txtCashBack.Text = "0.00";
                txtBalance.Text = (netBill - totalPaid).ToString("N2");
            }
        }

        private List<PaymentRecordRequest> GetPaymentsList()
        {
            var list = new List<PaymentRecordRequest>();
            int seq = 1;
            foreach (DataGridViewRow r in dgvPayments.Rows)
            {
                if (r.IsNewRow) continue;
                var accId = Convert.ToString(r.Cells[clnPayAccount.Index].Value);
                decimal amt = ParseDecimal(r.Cells[clnPayAmount.Index].Value);
                string rf = Convert.ToString(r.Cells[clnPayReference.Index].Value);

                if (!string.IsNullOrWhiteSpace(accId) && amt > 0)
                {
                    list.Add(new PaymentRecordRequest
                    {
                        Seq = seq++,
                        AccountId = accId,
                        Amount = amt,
                        Reference = rf
                    });
                }
            }
            return list;
        }

        private readonly HashSet<string> _cashBankAccountIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private string GetNextAvailableAccountId()
        {
            if (dtCashBankAccounts == null || dtCashBankAccounts.Rows.Count == 0)
                return _defaultCashAccountId;

            var usedAccIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataGridViewRow r in dgvPayments.Rows)
            {
                if (r.IsNewRow) continue;
                var val = Convert.ToString(r.Cells[clnPayAccount.Index].Value);
                if (!string.IsNullOrWhiteSpace(val))
                    usedAccIds.Add(val);
            }

            foreach (DataRow row in dtCashBankAccounts.Rows)
            {
                var acc = row["Account"]?.ToString();
                if (!string.IsNullOrWhiteSpace(acc) && _cashBankAccountIds.Contains(acc) && !usedAccIds.Contains(acc))
                {
                    return acc;
                }
            }

            if (dgvPayments.Rows.Count > 0)
            {
                var lastAcc = Convert.ToString(dgvPayments.Rows[dgvPayments.Rows.Count - 1].Cells[clnPayAccount.Index].Value);
                for (int i = 0; i < dtCashBankAccounts.Rows.Count; i++)
                {
                    if (string.Equals(dtCashBankAccounts.Rows[i]["Account"]?.ToString(), lastAcc, StringComparison.OrdinalIgnoreCase))
                    {
                        int nextIdx = (i + 1) % dtCashBankAccounts.Rows.Count;
                        return dtCashBankAccounts.Rows[nextIdx]["Account"]?.ToString();
                    }
                }
            }

            return _defaultCashAccountId;
        }

        private void btnAddPayment_Click(object sender, EventArgs e)
        {
            decimal netBill = txtTotAmount.Value;
            decimal totalPaid = GetTotalPaid();
            decimal remaining = netBill > totalPaid ? netBill - totalPaid : 0;

            int newRowIdx = dgvPayments.Rows.Add();
            dgvPayments[clnPaySeq.Index, newRowIdx].Value = (newRowIdx + 1).ToString();
            BindPaymentRowMode(newRowIdx, false, GetNextAvailableAccountId());
            dgvPayments[clnPayAmount.Index, newRowIdx].Value = remaining.ToString("N2");
            dgvPayments[clnPayReference.Index, newRowIdx].Value = "";
            CalcPaymentTotals();

            dgvPayments.Focus();
            dgvPayments.CurrentCell = dgvPayments[clnPayAccount.Index, newRowIdx];
            dgvPayments.BeginEdit(true);
        }

        private void btnAddPartyTransfer_Click(object sender, EventArgs e)
        {
            decimal netBill = txtTotAmount.Value;
            decimal totalPaid = GetTotalPaid();
            decimal remaining = netBill > totalPaid ? netBill - totalPaid : 0;

            int newRowIdx = dgvPayments.Rows.Add();
            dgvPayments[clnPaySeq.Index, newRowIdx].Value = (newRowIdx + 1).ToString();
            BindPaymentRowMode(newRowIdx, true, null);
            dgvPayments[clnPayAmount.Index, newRowIdx].Value = remaining.ToString("N2");
            dgvPayments[clnPayReference.Index, newRowIdx].Value = "";
            CalcPaymentTotals();

            dgvPayments.Focus();
            dgvPayments.CurrentCell = dgvPayments[clnPayAccount.Index, newRowIdx];
            dgvPayments.BeginEdit(true);
        }

        private void dgvPayments_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (e.ColumnIndex == clnPayDelete.Index)
            {
                if (dgvPayments.Rows.Count > 1)
                {
                    dgvPayments.Rows.RemoveAt(e.RowIndex);
                    for (int i = 0; i < dgvPayments.Rows.Count; i++)
                    {
                        dgvPayments[clnPaySeq.Index, i].Value = (i + 1).ToString();
                    }
                }
                else
                {
                    dgvPayments[clnPayAmount.Index, 0].Value = "0.00";
                    dgvPayments[clnPayReference.Index, 0].Value = "";
                }
                CalcPaymentTotals();
            }
        }

        private void dgvPayments_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            CalcPaymentTotals();
        }

        private void dgvPayments_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                HandlePaymentsEnterNavigation();
            }
        }

        private bool HandlePaymentsEnterNavigation()
        {
            if (dgvPayments.CurrentCell == null) return false;

            int rowIndex = dgvPayments.CurrentCell.RowIndex;
            int colIndex = dgvPayments.CurrentCell.ColumnIndex;

            if (_clnPayMode != null && colIndex == _clnPayMode.Index)
            {
                dgvPayments.EndEdit();
                dgvPayments.CurrentCell = dgvPayments[clnPayAccount.Index, rowIndex];
                dgvPayments.BeginEdit(true);
                return true;
            }

            if (colIndex == clnPayAccount.Index)
            {
                dgvPayments.EndEdit();
                dgvPayments.CurrentCell = dgvPayments[clnPayAmount.Index, rowIndex];
                dgvPayments.BeginEdit(true);
                return true;
            }

            if (colIndex == clnPayAmount.Index)
            {
                dgvPayments.EndEdit();
                CalcPaymentTotals();

                decimal rowAmt = ParseDecimal(dgvPayments[clnPayAmount.Index, rowIndex].Value);
                decimal netBill = txtTotAmount.Value;
                decimal totalPaid = GetTotalPaid();

                // 1. If amount is zero -> Credit purchase, trigger save
                if (rowAmt == 0 || (totalPaid == 0 && netBill > 0))
                {
                    btnSave.Focus();
                    return true;
                }

                // 2. If amount is less than total balance amount -> auto add new row
                if (totalPaid < netBill)
                {
                    decimal remaining = netBill - totalPaid;
                    int newRowIdx = dgvPayments.Rows.Add();
                    dgvPayments[clnPaySeq.Index, newRowIdx].Value = (newRowIdx + 1).ToString();
                    BindPaymentRowMode(newRowIdx, false, GetNextAvailableAccountId());
                    dgvPayments[clnPayAmount.Index, newRowIdx].Value = remaining.ToString("N2");
                    dgvPayments[clnPayReference.Index, newRowIdx].Value = "";
                    CalcPaymentTotals();

                    dgvPayments.CurrentCell = dgvPayments[clnPayAccount.Index, newRowIdx];
                    dgvPayments.BeginEdit(true);
                    return true;
                }

                // 3. If fully covered -> Focus Save
                btnSave.Focus();
                return true;
            }

            if (colIndex == clnPayReference.Index)
            {
                dgvPayments.EndEdit();
                CalcPaymentTotals();
                decimal netBill = txtTotAmount.Value;
                decimal totalPaid = GetTotalPaid();
                if (totalPaid < netBill)
                {
                    decimal remaining = netBill - totalPaid;
                    int newRowIdx = dgvPayments.Rows.Add();
                    dgvPayments[clnPaySeq.Index, newRowIdx].Value = (newRowIdx + 1).ToString();
                    BindPaymentRowMode(newRowIdx, false, GetNextAvailableAccountId());
                    dgvPayments[clnPayAmount.Index, newRowIdx].Value = remaining.ToString("N2");
                    dgvPayments[clnPayReference.Index, newRowIdx].Value = "";
                    CalcPaymentTotals();

                    dgvPayments.CurrentCell = dgvPayments[clnPayAccount.Index, newRowIdx];
                    dgvPayments.BeginEdit(true);
                }
                else
                {
                    btnSave.Focus();
                }
                return true;
            }

            return false;
        }

        private void SetcmbItemSource(string itemCategory, int rowInd)
        {
            DataGridViewComboBoxCell cmb = dgvSale[clnItemNo.Index, rowInd] as DataGridViewComboBoxCell;
            if (cmb != null)
            {
                cmb.DataSource = dtItems.Copy();
                cmb.DisplayMember = "Title";
                cmb.ValueMember = "Id";
            }
        }

        private void SetAllUnitsSource(int rowInd)
        {
        }

        private void tbQty_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (dgvSale.CurrentCell.ColumnIndex == clnQty.Index || dgvSale.Columns[dgvSale.CurrentCell.ColumnIndex].Name == "clnSecQty")
            {
                if ((sender as TextBox).SelectedText.Length > 0)
                {
                    int selind = (sender as TextBox).SelectionStart;
                    (sender as TextBox).Text = (sender as TextBox).Text.Replace((sender as TextBox).SelectedText, "");
                    (sender as TextBox).SelectionStart = selind;
                    (sender as TextBox).SelectionLength = 0;
                }
                if (!char.IsControl(e.KeyChar)
                    && !char.IsDigit(e.KeyChar)
                    && !((sender as TextBox).Text.Count(a => a == '.') == 0 && e.KeyChar == '.'))
                {
                    e.Handled = true;
                }
            }
        }

        private void tbRate_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (dgvSale.CurrentCell.ColumnIndex == clnRate.Index || dgvSale.Columns[dgvSale.CurrentCell.ColumnIndex].Name == "clnSecRate")
            {
                if ((sender as TextBox).SelectedText.Length > 0)
                {
                    int selind = (sender as TextBox).SelectionStart;
                    (sender as TextBox).Text = (sender as TextBox).Text.Replace((sender as TextBox).SelectedText, "");
                    (sender as TextBox).SelectionStart = selind;
                    (sender as TextBox).SelectionLength = 0;
                }
                if (!char.IsControl(e.KeyChar)
                    && !char.IsDigit(e.KeyChar)
                    && !((sender as TextBox).Text.Count(a => a == '.') == 0 && e.KeyChar == '.'))
                {
                    e.Handled = true;
                }
            }
        }

        private void cmbItem_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dgvSale.CurrentCell == null || dgvSale.CurrentCell.ColumnIndex != clnItemNo.Index)
                return;

            if (sender is ComboBox cmb && cmb.SelectedIndex != -1)
            {
                DataRowView dr = cmb.SelectedItem as DataRowView;
                if (dr == null || !dr.Row.Table.Columns.Contains("Id"))
                    return;

                if (string.IsNullOrWhiteSpace(cmb.Text) && (dgvSale.CurrentCell.Value == null || string.IsNullOrWhiteSpace(dgvSale.CurrentCell.Value.ToString())))
                    return;

                if (cmb.SelectedValue == null)
                    cmb.SelectedValue = dr["Id"].ToString();

                int rowInd = dgvSale.CurrentCellAddress.Y;
                if (rowInd >= 0 && rowInd < dgvSale.Rows.Count)
                {
                    dgvSale[clnItemNo.Index, rowInd].Value = dr["Id"].ToString();
                    if (dr.Row.Table.Columns.Contains("ItemKey"))
                        dgvSale[clnItemKey.Index, rowInd].Value = dr["ItemKey"]?.ToString();
                    if (dr.Row.Table.Columns.Contains("DefaultUnit"))
                    {
                        try
                        {
                            dgvSale[clnUnit.Index, rowInd].Value = dr["DefaultUnit"]?.ToString();
                        }
                        catch { }
                    }
                }
                SetcmbUnitSource(dr, dgvSale.CurrentCellAddress.Y);
            }
        }

        private void cmbItem_SelectionChangeCommitted(object sender, EventArgs e)
        {
            if (dgvSale.CurrentCell != null && dgvSale.CurrentCell.ColumnIndex != clnItemNo.Index)
                return;

            if (sender is ComboBox cmb && cmb.SelectedItem is DataRowView drv)
            {
                if (!drv.Row.Table.Columns.Contains("Id"))
                    return;

                int rowInd = dgvSale.CurrentCellAddress.Y;
                if (rowInd >= 0 && rowInd < dgvSale.Rows.Count)
                {
                    string id = drv["Id"].ToString();
                    dgvSale[clnItemNo.Index, rowInd].Value = id;
                    if (drv.Row.Table.Columns.Contains("ItemKey"))
                        dgvSale[clnItemKey.Index, rowInd].Value = drv["ItemKey"]?.ToString();
                    SetcmbUnitSource(drv, rowInd);
                }
            }
        }

        private void cmbUnit_SelectionChangeCommitted(object sender, EventArgs e)
        {
            if (dgvSale.CurrentCell != null && dgvSale.CurrentCell.ColumnIndex != clnUnit.Index)
                return;

            if (sender is ComboBox cmb)
            {
                int rowInd = dgvSale.CurrentCellAddress.Y;
                if (rowInd >= 0 && rowInd < dgvSale.Rows.Count)
                {
                    string unitCode = cmb.SelectedValue?.ToString();
                    if (string.IsNullOrEmpty(unitCode) && cmb.SelectedItem is DataRowView drv && drv.Row.Table.Columns.Contains("Code"))
                    {
                        unitCode = drv["Code"]?.ToString();
                    }

                    if (!string.IsNullOrEmpty(unitCode))
                    {
                        dgvSale[clnUnit.Index, rowInd].Value = unitCode;
                        RecalculateRow(rowInd);
                    }
                }
            }
        }

        private void SetcmbUnitSource(DataRowView dr, int rowInd)
        {
            if (dr == null || !dr.Row.Table.Columns.Contains("Id") || rowInd < 0 || rowInd >= dgvSale.Rows.Count)
                return;

            dgvSale[clnRate.Index, rowInd].Value = dr["PriRate"].ToString();
            UnitConversionHelper.BindRowUnitComboBox(dgvSale.Rows[rowInd], clnUnit.Index, dr.Row, dtUnits);

            if (ApiSession.HasSecondaryQty && dgvSale.Columns.Contains("clnSecQty"))
            {
                if (dgvSale["clnSecQty", rowInd].Value == null || string.IsNullOrWhiteSpace(dgvSale["clnSecQty", rowInd].Value.ToString()))
                    dgvSale["clnSecQty", rowInd].Value = "0";
                dgvSale["clnSecRate", rowInd].Value = dr["SecRate"]?.ToString() ?? "0";
            }

            PopulateRowSalePrices(rowInd, dr.Row);
        }

        private void PopulateRowSalePrices(int rowInd, DataRow itemRow)
        {
            if (itemRow == null || rowInd < 0 || rowInd >= dgvSale.Rows.Count) return;

            if (dgvSale.Columns.Contains("clnSalePrice") && itemRow.Table.Columns.Contains("SalePriRate"))
                dgvSale["clnSalePrice", rowInd].Value = itemRow["SalePriRate"] != DBNull.Value ? Convert.ToDecimal(itemRow["SalePriRate"]).ToString("0.##") : "0";

            dgvSale.Rows[rowInd].Tag = new PurchaseRowPriceState
            {
                SecSalePrice = itemRow.Table.Columns.Contains("SaleSecRate") && itemRow["SaleSecRate"] != DBNull.Value ? (decimal?)Convert.ToDecimal(itemRow["SaleSecRate"]) : null,
                MinSalePrice = itemRow.Table.Columns.Contains("MinSalePrice") && itemRow["MinSalePrice"] != DBNull.Value ? (decimal?)Convert.ToDecimal(itemRow["MinSalePrice"]) : null,
                CustomerCategoryPrices = null
            };
        }

        private void dgvPurchase_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
        }

        private void dgvPurchase_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                HandleGridEnterNavigation();
            }
        }

        private void dgvPurchase_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == clnItemKey.Index)
            {
                string itemKey = ((string)dgvSale[e.ColumnIndex, e.RowIndex].Value).nullToEmpty().ToUpper();
                DataRow dr = dtItems.Select("ItemKey = '" + itemKey.Replace("'", "''") + "'").FirstOrDefault();
                if (dr != null)
                {
                    DataRowView drv = dtItems.DefaultView[dtItems.Rows.IndexOf(dr)];
                    SetcmbItemSource(dr["fkItemcatagory"].ToString(), dgvSale.CurrentCellAddress.Y);
                    dgvSale[clnItemNo.Index, e.RowIndex].Value = dr["Id"].ToString();
                    SetcmbUnitSource(drv, e.RowIndex);
                }
            }

            AllowNewRow();
            currentRow = e.RowIndex;
            RecalculateRow(e.RowIndex);
        }

        private void dgvPurchase_SelectionChanged(object sender, EventArgs e)
        {
            if (resetRow)
            {
                resetRow = false;
                dgvSale.CurrentCell = dgvSale.Rows[currentRow].Cells[dgvSale.CurrentCell.ColumnIndex];
            }
        }

        private bool HandleGridEnterNavigation()
        {
            if (dgvSale.CurrentCell == null) return false;

            int rowIndex = dgvSale.CurrentCell.RowIndex;
            int colIndex = dgvSale.CurrentCell.ColumnIndex;

            // 0. If on Item Key column
            if (colIndex == clnItemKey.Index)
            {
                dgvSale.EndEdit();
                var currentKeyVal = dgvSale[clnItemKey.Index, rowIndex].Value?.ToString();
                if (!string.IsNullOrWhiteSpace(currentKeyVal))
                {
                    DataRow dr = dtItems.Select("ItemKey = '" + currentKeyVal.Replace("'", "''") + "'").FirstOrDefault();
                    if (dr != null)
                    {
                        DataRowView drv = dtItems.DefaultView[dtItems.Rows.IndexOf(dr)];
                        SetcmbItemSource(dr["fkItemcatagory"].ToString(), rowIndex);
                        dgvSale[clnItemNo.Index, rowIndex].Value = dr["Id"].ToString();
                        SetcmbUnitSource(drv, rowIndex);
                    }
                }

                dgvSale.CurrentCell = dgvSale[clnItemNo.Index, rowIndex];
                dgvSale.BeginEdit(true);
                return true;
            }

            // 1. If on Item Description column (clnItemNo)
            if (colIndex == clnItemNo.Index)
            {
                if (dgvSale.EditingControl is ComboBox cmb)
                {
                    if (cmb.SelectedItem is DataRowView drv)
                    {
                        string id = drv["Id"].ToString();
                        dgvSale[clnItemNo.Index, rowIndex].Value = id;
                        if (drv.Row.Table.Columns.Contains("ItemKey"))
                            dgvSale[clnItemKey.Index, rowIndex].Value = drv["ItemKey"]?.ToString();
                        SetcmbUnitSource(drv, rowIndex);
                    }
                    else if (!string.IsNullOrWhiteSpace(cmb.Text))
                    {
                        string text = cmb.Text.Trim();
                        var match = dtItems.AsEnumerable().FirstOrDefault(r =>
                            string.Equals(r["Title"]?.ToString(), text, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(r["ItemKey"]?.ToString(), text, StringComparison.OrdinalIgnoreCase));
                        if (match == null)
                        {
                            match = dtItems.AsEnumerable().FirstOrDefault(r =>
                                r["Title"]?.ToString().StartsWith(text, StringComparison.OrdinalIgnoreCase) == true);
                        }
                        if (match != null)
                        {
                            string id = match["Id"].ToString();
                            dgvSale[clnItemNo.Index, rowIndex].Value = id;
                            var drvMatch = dtItems.DefaultView[dtItems.Rows.IndexOf(match)];
                            if (match.Table.Columns.Contains("ItemKey"))
                                dgvSale[clnItemKey.Index, rowIndex].Value = match["ItemKey"]?.ToString();
                            SetcmbUnitSource(drvMatch, rowIndex);
                        }
                    }
                }

                dgvSale.EndEdit();

                var itemVal = dgvSale[clnItemNo.Index, rowIndex].Value;
                bool isItemEmpty = itemVal == null || string.IsNullOrWhiteSpace(itemVal.ToString());
                bool isLastRow = (rowIndex == dgvSale.Rows.Count - 1);

                // If on last row without selecting item -> Exit grid to dgvPayments!
                if (isLastRow && isItemEmpty)
                {
                    dgvSale.EndEdit();
                    CalcTotAmount();
                    if (dgvPayments.Rows.Count == 0)
                        EnsureDefaultPaymentRow(txtTotAmount.Value);

                    dgvPayments.Focus();
                    if (dgvPayments.Rows.Count > 0)
                    {
                        dgvPayments.CurrentCell = dgvPayments[clnPayAmount.Index, 0];
                        dgvPayments.BeginEdit(true);
                    }
                    return true;
                }

                // If an item is selected
                if (!isItemEmpty)
                {
                    if (dgvSale[clnQty.Index, rowIndex].Value == null || string.IsNullOrWhiteSpace(dgvSale[clnQty.Index, rowIndex].Value.ToString()) || dgvSale[clnQty.Index, rowIndex].Value.ToString() == "0")
                    {
                        dgvSale[clnQty.Index, rowIndex].Value = "1";
                    }
                    RecalculateRow(rowIndex);

                    // Check if unit is visible and HAS MORE THAN ONE UNIT
                    bool hasMultipleUnits = false;
                    if (clnUnit != null && clnUnit.Visible && rowIndex >= 0 && rowIndex < dgvSale.Rows.Count)
                    {
                        var unitCell = dgvSale.Rows[rowIndex].Cells[clnUnit.Index] as DataGridViewComboBoxCell;
                        if (unitCell != null && !unitCell.ReadOnly)
                        {
                            if (unitCell.DataSource is DataTable dtUnitChoices)
                            {
                                hasMultipleUnits = dtUnitChoices.Rows.Count > 1;
                            }
                            else if (unitCell.Items != null)
                            {
                                hasMultipleUnits = unitCell.Items.Count > 1;
                            }
                        }
                    }

                    if (hasMultipleUnits)
                    {
                        dgvSale.CurrentCell = dgvSale[clnUnit.Index, rowIndex];
                    }
                    else
                    {
                        dgvSale.CurrentCell = dgvSale[clnQty.Index, rowIndex];
                    }
                    dgvSale.BeginEdit(true);
                    return true;
                }

                return true;
            }

            // 2. If on Unit column
            if (colIndex == clnUnit.Index)
            {
                if (dgvSale.EditingControl is ComboBox cmbUnit)
                {
                    string unitCode = cmbUnit.SelectedValue?.ToString();
                    if (string.IsNullOrEmpty(unitCode) && cmbUnit.SelectedItem is DataRowView drv && drv.Row.Table.Columns.Contains("Code"))
                    {
                        unitCode = drv["Code"]?.ToString();
                    }
                    if (!string.IsNullOrEmpty(unitCode))
                    {
                        dgvSale[clnUnit.Index, rowIndex].Value = unitCode;
                    }
                }

                dgvSale.EndEdit();
                RecalculateRow(rowIndex);
                dgvSale.CurrentCell = dgvSale[clnQty.Index, rowIndex];
                dgvSale.BeginEdit(true);
                return true;
            }

            // 3. If on Qty column
            if (colIndex == clnQty.Index)
            {
                dgvSale.EndEdit();
                RecalculateRow(rowIndex);

                bool hasSecQty = ApiSession.HasSecondaryQty &&
                                 dgvSale.Columns.Contains("clnSecQty") &&
                                 dgvSale.Columns["clnSecQty"].Visible;

                if (hasSecQty)
                {
                    dgvSale.CurrentCell = dgvSale.Rows[rowIndex].Cells[dgvSale.Columns["clnSecQty"].Index];
                    dgvSale.BeginEdit(true);
                    return true;
                }

                // Move to next row's Item No
                int nextRowIdx;
                if (rowIndex == dgvSale.Rows.Count - 1)
                {
                    nextRowIdx = dgvSale.Rows.Add();
                    ClearRowValues(nextRowIdx);
                }
                else
                {
                    nextRowIdx = rowIndex + 1;
                }
                dgvSale.CurrentCell = dgvSale[clnItemNo.Index, nextRowIdx];
                dgvSale.BeginEdit(true);
                return true;
            }

            // 4. If on secondary qty or rate or addless
            bool isSecQtyCol = dgvSale.Columns.Contains("clnSecQty") && colIndex == dgvSale.Columns["clnSecQty"].Index;
            if (isSecQtyCol || colIndex == clnRate.Index || colIndex == clnAddless.Index)
            {
                dgvSale.EndEdit();
                RecalculateRow(rowIndex);

                // Move to next row's Item No
                int nextRowIdx;
                if (rowIndex == dgvSale.Rows.Count - 1)
                {
                    nextRowIdx = dgvSale.Rows.Add();
                    ClearRowValues(nextRowIdx);
                }
                else
                {
                    nextRowIdx = rowIndex + 1;
                }
                dgvSale.CurrentCell = dgvSale[clnItemNo.Index, nextRowIdx];
                dgvSale.BeginEdit(true);
                return true;
            }

            // Fallback
            dgvSale.EndEdit();
            RecalculateRow(rowIndex);
            int targetIdx;
            if (rowIndex < dgvSale.Rows.Count - 1)
            {
                targetIdx = rowIndex + 1;
            }
            else
            {
                targetIdx = dgvSale.Rows.Add();
                ClearRowValues(targetIdx);
            }
            dgvSale.CurrentCell = dgvSale[clnItemNo.Index, targetIdx];
            dgvSale.BeginEdit(true);
            return true;
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Are you sure?" + Environment.NewLine + "You want to save this...!", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            if (cmbAccounts.SelectedValue == null)
            {
                MessageBox.Show("Please Select Account...!");
                return;
            }

            var lines = new List<PurchaseLineRequest>();
            foreach (DataGridViewRow row in dgvSale.Rows)
            {
                if (row.Cells[clnItemNo.Index].Value == null)
                    continue;

                decimal secQty = 0;
                decimal secRate = 0;
                string secUnit = null;
                string itemId = Convert.ToString(row.Cells[clnItemNo.Index].Value);
                DataRow itemRow = dtItems.Select("Id = '" + itemId.Replace("'", "''") + "'").FirstOrDefault();
                string imei = ApiSession.HasMobileShopFeature && dgvSale.Columns.Contains("clnImei") ? Convert.ToString(row.Cells["clnImei"].Value) : null;
                bool reqImei = itemRow != null && dtItems.Columns.Contains("RequireImei") && itemRow["RequireImei"] != DBNull.Value && Convert.ToBoolean(itemRow["RequireImei"]);
                if (reqImei && string.IsNullOrWhiteSpace(imei))
                {
                    MessageBox.Show($"Item '{itemRow["Title"]}' requires an IMEI / Serial number.", "IMEI Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (ApiSession.HasSecondaryQty && dgvSale.Columns.Contains("clnSecQty"))
                {
                    secQty = ParseDecimal(row.Cells["clnSecQty"].Value);
                    secRate = ParseDecimal(row.Cells["clnSecRate"].Value);
                    
                    if (itemRow != null)
                    {
                        secUnit = Convert.ToString(itemRow["SecondaryUnit"]);
                    }
                }

                decimal enteredQty = ParseDecimal(row.Cells[clnQty.Index].Value);
                string selectedUnitId = Convert.ToString(row.Cells[clnUnit.Index].Value);
                decimal baseQty = UnitConversionHelper.ConvertToBasePrimaryQty(enteredQty, selectedUnitId, itemRow, dtUnits);

                lines.Add(new PurchaseLineRequest
                {
                    Seq = int.Parse(Convert.ToString(row.Cells[clnSeq.Index].Value)),
                    ItemId = Convert.ToString(row.Cells[clnItemNo.Index].Value),
                    Qty = baseQty,
                    Rate = ParseDecimal(row.Cells[clnRate.Index].Value),
                    AddLess = ParseDecimal(row.Cells[clnAddless.Index].Value),
                    SecQty = secQty,
                    SecRate = secRate,
                    SecUnit = secUnit,
                    Imei = ApiSession.HasMobileShopFeature && dgvSale.Columns.Contains("clnImei") ? Convert.ToString(row.Cells["clnImei"].Value) : null,
                    Imei2 = ApiSession.HasMobileShopFeature && dgvSale.Columns.Contains("clnImei2") ? Convert.ToString(row.Cells["clnImei2"].Value) : null,
                    PtaStatus = ApiSession.HasMobileShopFeature && dgvSale.Columns.Contains("clnPtaStatus") ? Convert.ToString(row.Cells["clnPtaStatus"].Value) : null,
                    BatteryHealth = ApiSession.HasMobileShopFeature && dgvSale.Columns.Contains("clnBatteryHealth") && int.TryParse(Convert.ToString(row.Cells["clnBatteryHealth"].Value), out int bh) ? (int?)bh : null,
                    ConditionNote = ApiSession.HasMobileShopFeature && dgvSale.Columns.Contains("clnConditionNote") ? Convert.ToString(row.Cells["clnConditionNote"].Value) : null,
                    SalePrice = ApiSession.AllowSalePriceUpdateInPurchase && dgvSale.Columns.Contains("clnSalePrice") && decimal.TryParse(Convert.ToString(row.Cells["clnSalePrice"].Value), out decimal sp) ? (decimal?)sp : null,
                    SecSalePrice = ApiSession.AllowSalePriceUpdateInPurchase ? (row.Tag as PurchaseRowPriceState)?.SecSalePrice : null,
                    MinSalePrice = ApiSession.AllowSalePriceUpdateInPurchase ? (row.Tag as PurchaseRowPriceState)?.MinSalePrice : null,
                    CustomerCategoryPrices = ApiSession.AllowSalePriceUpdateInPurchase ? (row.Tag as PurchaseRowPriceState)?.CustomerCategoryPrices : null
                });
            }

            try
            {
                string voucher = txtVoucherNo.Text != "" ? txtVoucherNo.Text.Substring(3) : null;
                bool isNew = string.IsNullOrWhiteSpace(voucher);
                var payments = GetPaymentsList();
                var invoicePartyId = cmbAccounts.SelectedValue?.ToString();
                if (!string.IsNullOrWhiteSpace(invoicePartyId) && payments.Any(p => string.Equals(p.AccountId, invoicePartyId, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("Direct party transfer cannot target the same supplier as the purchase bill.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (isNew)
                {
                    var createRequest = new PurchaseCreateRequest
                    {
                        Date = dtpDate.Value.ToString("yyyy-MM-dd"),
                        Account = cmbAccounts.SelectedValue.ToString(),
                        Description = txtDescription.Text,
                        Narration = cmbNarration.SelectedValue?.ToString(),
                        CashPaid = txtCashReceipt.Value,
                        CashBack = txtCashBack.Value,
                        SellerCnic = ApiSession.HasMobileShopFeature && txtSellerCnic != null ? txtSellerCnic.Text.Trim() : null,
                        SellerContact = ApiSession.HasMobileShopFeature && txtSellerContact != null ? txtSellerContact.Text.Trim() : null,
                        Lines = lines,
                        Payments = payments
                    };
                    voucher = await _apiService.CreateAsync(createRequest);
                }
                else
                {
                    var updateRequest = new PurchaseUpdateRequest
                    {
                        Date = dtpDate.Value.ToString("yyyy-MM-dd"),
                        Account = cmbAccounts.SelectedValue.ToString(),
                        Description = txtDescription.Text,
                        Narration = cmbNarration.SelectedValue?.ToString(),
                        CashPaid = txtCashReceipt.Value,
                        CashBack = txtCashBack.Value,
                        SellerCnic = ApiSession.HasMobileShopFeature && txtSellerCnic != null ? txtSellerCnic.Text.Trim() : null,
                        SellerContact = ApiSession.HasMobileShopFeature && txtSellerContact != null ? txtSellerContact.Text.Trim() : null,
                        Lines = lines,
                        Payments = payments
                    };
                    await _apiService.UpdateAsync(voucher, updateRequest);
                }

                await _attachmentsControl.SyncForVoucherAsync(voucher, false);
                await FillPurchaseAsync(voucher);
                await FillQueryAsync();
                VoucherIndex = _queryList.FindIndex(x => x.VoucherNo == voucher);
                if (VoucherIndex < 0) VoucherIndex = 0;

                MessageBox.Show("Record Successfully Saved...!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving purchase: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool _isQueryLoading = false;
        private async void btnFind_Click(object sender, EventArgs e)
        {
            if (_isQueryLoading) return;
            _isQueryLoading = true;
            btnFind.Enabled = false;
            try
            {
                string voucher = txtFilterVoucher.Text;
                if (!string.IsNullOrWhiteSpace(voucher) && voucher.StartsWith("PU-", StringComparison.OrdinalIgnoreCase))
                    voucher = voucher.Substring(3);

                await FillQueryAsync(
                    txtFdate.Text,
                    txtTdate.Text,
                    cmbFilterAccounts.SelectedValue != null ? cmbFilterAccounts.SelectedValue.ToString() : "",
                    voucher);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading purchase data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isQueryLoading = false;
                btnFind.Enabled = true;
            }
        }

        private void txtFdate_Validated(object sender, EventArgs e)
        {
            try
            {
                string text = (sender as TextBox).Text.Replace(" ", "-").Replace("/", "-");
                DateTime date = DateTime.ParseExact(text, Validation.dateformats, CultureInfo.InvariantCulture, DateTimeStyles.None);
                (sender as TextBox).Text = date.ToString("dd-MMM-yyyy");
            }
            catch (Exception)
            {
                (sender as TextBox).Text = "";
            }
        }

        private void txtFilterVoucher_Validated(object sender, EventArgs e)
        {
            txtFilterVoucher.Text = txtFilterVoucher.Text.ToUpper();
            if (!Regex.IsMatch(txtFilterVoucher.Text, @"PU-\d{5}"))
                txtFilterVoucher.Text = "";
        }

        private async void dgvQuery_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (!FLogIn && e.RowIndex != -1)
            {
                VoucherIndex = e.RowIndex;
                string voucherNo = dgvQuery.Rows[e.RowIndex].Cells[clnVoucherNum.Index].Value.ToString();
                tbSaleQuery.SelectedTab = tbDetail;
                await FillPurchaseAsync(voucherNo.Substring(3));
            }
        }

        private void btnNew_Click(object sender, EventArgs e)
        {
            dgvSale.Rows.Clear();
            dgvPayments.Rows.Clear();
            EnsureDefaultPaymentRow(0);
            CalcPaymentTotals();
            Validation.Clear(grpInvoiceDetail);
            txtDescription.Text = "";
            txtCreatedBy.Text = "";
            txtEditBy.Text = "";
            txtBarcode.Text = "";
            txtVoucherNo.Text = "";
            _attachmentsControl.ClearAttachments();
            lblTotAmount.Text = "0";
            txtTotAmount.Text = "0";
            txtCashReceipt.Text = "0";
            txtCashBack.Text = "0";
            txtBalance.Text = "0";
            dgvSale.Rows.Add();
            if (dgvSale.Rows.Count > 0 && clnItemNo != null)
            {
                try
                {
                    dgvSale.CurrentCell = dgvSale[clnItemNo.Index, 0];
                }
                catch { }
            }
            cmbAccounts.SelectedIndex = -1;
            cmbNarration.SelectedIndex = -1;
            cmbAccounts.Focus();
        }

        private void txtCashReceipt_TextChanged(object sender, EventArgs e)
        {
            txtCashBack.Text = (txtCashReceipt.Value - txtTotAmount.Value <= 0 ? 0 : txtCashReceipt.Value - txtTotAmount.Value).ToString("N2");
            txtBalance.Text = (txtTotAmount.Value - (txtCashReceipt.Value - txtCashBack.Value)).ToString("N2");
        }

        private void txtTotAmount_TextChanged(object sender, EventArgs e)
        {
            txtCashBack.Text = (txtCashReceipt.Value - txtTotAmount.Value <= 0 ? 0 : txtCashReceipt.Value - txtTotAmount.Value).ToString("N2");
            txtBalance.Text = (txtTotAmount.Value - (txtCashReceipt.Value - txtCashBack.Value)).ToString("N2");
        }

        private void txtCashBack_TextChanged(object sender, EventArgs e)
        {
            txtBalance.Text = (txtTotAmount.Value - (txtCashReceipt.Value - txtCashBack.Value)).ToString("N2");
        }

        void CopyAsNew()
        {
            if (txtVoucherNo.Text != "")
            {
                txtVoucherNo.Text = "";
            _attachmentsControl.ClearAttachments();
                txtCreatedBy.Text = "";
                txtEditBy.Text = "";
                dtpDate.Value = DateTime.Now;
                MessageBox.Show("Record copied for new entry. Click Save to create a new record.", "Copy as New", MessageBoxButtons.OK, MessageBoxIcon.Information);
                dtpDate.Focus();
            }
            else
            {
                MessageBox.Show("No record to copy. Please load a record first.", "Copy as New", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnNewCopy_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("This will copy the current record as a new entry." + Environment.NewLine + "Do you want to continue?", "Copy as New", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                CopyAsNew();
            }
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
        }

        private void Navigate(Navigators nav)
        {
            if (dgvQuery.CurrentRow != null && tbSaleQuery.SelectedTab == tbDetail)
            {
                if (nav == Navigators.Up && VoucherIndex > 0)
                {
                    VoucherIndex--;
                    _ = FillPurchaseAsync(_queryList[VoucherIndex].VoucherNo);
                }
                else if (nav == Navigators.Down && _queryList.Count - 1 > VoucherIndex)
                {
                    VoucherIndex++;
                    _ = FillPurchaseAsync(_queryList[VoucherIndex].VoucherNo);
                }
                else if (nav == Navigators.Home && _queryList.Count > 0)
                {
                    VoucherIndex = _queryList.Count - 1;
                    _ = FillPurchaseAsync(_queryList[VoucherIndex].VoucherNo);
                }
                else if (nav == Navigators.End && _queryList.Count > 0)
                {
                    VoucherIndex = 0;
                    _ = FillPurchaseAsync(_queryList[VoucherIndex].VoucherNo);
                }
            }
        }

        private void btnHome_Click(object sender, EventArgs e) => Navigate(Navigators.Home);
        private void btnPri_Click(object sender, EventArgs e) => Navigate(Navigators.Up);
        private void btnNext_Click(object sender, EventArgs e) => Navigate(Navigators.Down);
        private void btnEnd_Click(object sender, EventArgs e) => Navigate(Navigators.End);

        private void tbSaleQuery_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.PageDown)
                Navigate(Navigators.Down);
            else if (e.KeyCode == Keys.PageUp)
                Navigate(Navigators.Up);
            else if (e.KeyCode == Keys.Home)
                Navigate(Navigators.Home);
            else if (e.KeyCode == Keys.End)
                Navigate(Navigators.End);
        }

        private async void btnDelete_Click(object sender, EventArgs e)
        {
            if (txtVoucherNo.Text == "")
                return;

            if (MessageBox.Show("Are you sure?" + Environment.NewLine + "You want to Delete this...!", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    string vno = txtVoucherNo.Text.Substring(3);
                    await _apiService.DeleteAsync(vno);
                    _queryList.RemoveAll(r => r.VoucherNo == vno);

                    DataGridViewRow row = dgvQuery.Rows.Cast<DataGridViewRow>()
                        .FirstOrDefault(r => r.Cells[clnVoucherNum.Index].Value.ToString().Equals(txtVoucherNo.Text));

                    btnNew_Click(null, null);
                    if (row != null)
                        dgvQuery.Rows.Remove(row);

                    CalcTotAmount();
                    MessageBox.Show("Record Successfully Deleted..!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error deleting purchase: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void deleteRecordToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Are you sure?" + Environment.NewLine + "You want to Delete this...!", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                if (dgvSale[clnSeq.Index, dgvSale.CurrentRow.Index].Value != null)
                {
                    try
                    {
                        if (txtVoucherNo.Text != "")
                        {
                            int seq = int.Parse(dgvSale[clnSeq.Index, dgvSale.CurrentRow.Index].Value.ToString());
                            await _apiService.DeleteLineAsync(txtVoucherNo.Text.Substring(3), seq);
                        }

                        dgvSale.Rows.RemoveAt(dgvSale.CurrentRow.Index);
                        CalcTotAmount();
                        MessageBox.Show("Record Successfully Deleted..!");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error deleting line: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void dgvSale_CellMouseUp(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                dgvSale.Rows[e.RowIndex].Selected = true;
                dgvSale.CurrentCell = this.dgvSale.Rows[e.RowIndex].Cells[e.ColumnIndex];
                contextMenuStrip1.Show(Cursor.Position);
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void tbDetail_Click(object sender, EventArgs e)
        {
        }

        private void dgvSale_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (dgvSale.Columns[e.ColumnIndex].Name == "clnCatPrices")
            {
                var row = dgvSale.Rows[e.RowIndex];
                string itemId = Convert.ToString(row.Cells[clnItemNo.Index].Value);
                if (string.IsNullOrWhiteSpace(itemId)) return;

                string itemTitle = Convert.ToString(row.Cells[clnItemNo.Index].FormattedValue) ?? itemId;
                decimal salePri = dgvSale.Columns.Contains("clnSalePrice") ? ParseDecimal(row.Cells["clnSalePrice"].Value) : 0;
                var priceState = row.Tag as PurchaseRowPriceState ?? new PurchaseRowPriceState();

                using (var dlg = new ERP.Forms.frmItemCategoryRates(
                    itemId,
                    itemTitle,
                    salePri,
                    priceState.SecSalePrice,
                    priceState.CustomerCategoryPrices,
                    deferSave: true,
                    minSalePrice: priceState.MinSalePrice,
                    showSecondaryRate: ApiSession.HasSecondaryQty))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        if (dlg.EditedPriRate.HasValue && dgvSale.Columns.Contains("clnSalePrice"))
                            row.Cells["clnSalePrice"].Value = dlg.EditedPriRate.Value.ToString("0.##");

                        priceState.SecSalePrice = dlg.EditedSecSalePrice;
                        priceState.MinSalePrice = dlg.EditedMinSalePrice;
                        priceState.CustomerCategoryPrices = dlg.ConfiguredRates;
                        row.Tag = priceState;
                    }
                }
            }
        }

        private bool _isProcessingBarcodeScan = false;

        private void txtBarcode_TextChanged(object sender, EventArgs e)
        {
            if (!_isProcessingBarcodeScan && txtBarcode.Text != "" && (txtBarcode.Text.Contains("\n") || txtBarcode.Text.Contains("\r")))
            {
                ProcessBarcodeScan();
            }
        }

        private void txtBarcode_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                if (!_isProcessingBarcodeScan)
                {
                    ProcessBarcodeScan();
                }
            }
        }

        private DataRow FindItemByBarcodeOrCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || dtItems == null || dtItems.Rows.Count == 0)
                return null;

            string clean = code.Trim();

            // 1. Exact Barcode match (case-insensitive)
            DataRow match = dtItems.AsEnumerable().FirstOrDefault(r =>
                r["Barcode"] != DBNull.Value &&
                string.Equals(r["Barcode"].ToString().Trim(), clean, StringComparison.OrdinalIgnoreCase));

            // 2. Exact ItemKey match (case-insensitive)
            if (match == null)
            {
                match = dtItems.AsEnumerable().FirstOrDefault(r =>
                    r["ItemKey"] != DBNull.Value &&
                    string.Equals(r["ItemKey"].ToString().Trim(), clean, StringComparison.OrdinalIgnoreCase));
            }

            // 3. Exact Id match (case-insensitive)
            if (match == null)
            {
                match = dtItems.AsEnumerable().FirstOrDefault(r =>
                    r["Id"] != DBNull.Value &&
                    string.Equals(r["Id"].ToString().Trim(), clean, StringComparison.OrdinalIgnoreCase));
            }

            // 4. Exact Title match (case-insensitive)
            if (match == null)
            {
                match = dtItems.AsEnumerable().FirstOrDefault(r =>
                    r["Title"] != DBNull.Value &&
                    string.Equals(r["Title"].ToString().Trim(), clean, StringComparison.OrdinalIgnoreCase));
            }

            // 5. Partial Barcode or Title match if length >= 3
            if (match == null && clean.Length >= 3)
            {
                var partials = dtItems.AsEnumerable().Where(r =>
                    (r["Barcode"] != DBNull.Value && r["Barcode"].ToString().IndexOf(clean, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (r["Title"] != DBNull.Value && r["Title"].ToString().IndexOf(clean, StringComparison.OrdinalIgnoreCase) >= 0)
                ).Take(2).ToList();

                if (partials.Count == 1)
                {
                    match = partials[0];
                }
            }

            return match;
        }

        private void ProcessBarcodeScan()
        {
            if (_isProcessingBarcodeScan) return;
            try
            {
                _isProcessingBarcodeScan = true;

                string raw = txtBarcode.Text.Trim();
                txtBarcode.Clear();
                if (string.IsNullOrWhiteSpace(raw)) return;

                var parsed = BarcodeParser.Parse(raw, dtItems);
                if (parsed == null)
                {
                    ScannerToneHelper.PlayError();
                    return;
                }

                DataRow dr = parsed.ItemRow;
                decimal qtyToScan = parsed.Qty;
                decimal itemPriRate = parsed.Rate;

                string itemId = dr["Id"].ToString();
                string itemKey = dr["ItemKey"] != DBNull.Value ? dr["ItemKey"].ToString() : "";
                string itemCategory = dr["fkItemcatagory"] != DBNull.Value ? dr["fkItemcatagory"].ToString() : "";
                string defaultUnit = !string.IsNullOrWhiteSpace(parsed.Unit)
                    ? parsed.Unit
                    : (dr["DefaultUnit"] != DBNull.Value ? dr["DefaultUnit"].ToString() : "");

                DataRowView drv = dtItems.DefaultView[dtItems.Rows.IndexOf(dr)];
                bool isFind = false;
                int ind = -1;

                if (ApiSession.FastScanAutoIncrement)
                {
                    for (int i = 0; i < dgvSale.Rows.Count; i++)
                    {
                        if (Convert.ToString(dgvSale[clnItemNo.Index, i].Value) == itemId)
                        {
                            decimal existingRate = ParseDecimal(dgvSale[clnRate.Index, i].Value);
                            // If same item with same rate, increment quantity
                            if (Math.Abs(existingRate - itemPriRate) < 0.001m)
                            {
                                decimal existingQty = ParseDecimal(dgvSale[clnQty.Index, i].Value);
                                string rowUnitId = Convert.ToString(dgvSale[clnUnit.Index, i].Value);
                                decimal qtyToAddInRowUnit = UnitConversionHelper.ConvertFromBasePrimaryQty(qtyToScan, rowUnitId, dr, dtUnits);
                                dgvSale[clnQty.Index, i].Value = (existingQty + qtyToAddInRowUnit).ToString("0.####");
                                isFind = true;
                                ind = i;
                                break;
                            }
                        }
                    }
                }

                if (!isFind)
                {
                    int emptyRowIdx = -1;
                    for (int i = 0; i < dgvSale.Rows.Count; i++)
                    {
                        var cellVal = dgvSale[clnItemNo.Index, i].Value;
                        if (cellVal == null || string.IsNullOrWhiteSpace(cellVal.ToString()))
                        {
                            emptyRowIdx = i;
                            break;
                        }
                    }

                    if (emptyRowIdx >= 0)
                    {
                        ind = emptyRowIdx;
                    }
                    else
                    {
                        ind = dgvSale.Rows.Add();
                    }

                    if (dgvSale[clnSeq.Index, ind].Value == null || string.IsNullOrWhiteSpace(dgvSale[clnSeq.Index, ind].Value.ToString()))
                    {
                        int maxSeq = 0;
                        for (int i = 0; i < dgvSale.Rows.Count; i++)
                        {
                            if (i != ind && dgvSale[clnSeq.Index, i].Value != null && int.TryParse(dgvSale[clnSeq.Index, i].Value.ToString(), out int s))
                            {
                                if (s > maxSeq) maxSeq = s;
                            }
                        }
                        dgvSale[clnSeq.Index, ind].Value = (maxSeq + 1).ToString();
                    }

                    dgvSale[clnItemKey.Index, ind].Value = itemKey;
                    SetcmbItemSource(itemCategory, ind);
                    dgvSale[clnItemNo.Index, ind].Value = itemId;
                    SetcmbUnitSource(drv, ind);

                    decimal displayScanQty = qtyToScan;
                    string displayScanUnit = defaultUnit;
                    UnitConversionHelper.ResolveDisplayQtyAndUnit(qtyToScan, dr, dtUnits, out displayScanQty, out displayScanUnit);
                    UnitConversionHelper.BindRowUnitComboBox(dgvSale.Rows[ind], clnUnit.Index, dr, dtUnits, displayScanUnit);

                    dgvSale[clnRate.Index, ind].Value = itemPriRate.ToString("0.##");
                    PopulateRowSalePrices(ind, dr);
                    dgvSale[clnQty.Index, ind].Value = displayScanQty.ToString("0.####");
                    if (dgvSale[clnAddless.Index, ind].Value == null)
                        dgvSale[clnAddless.Index, ind].Value = "0";
                    dgvSale[clnStatus.Index, ind].Value = "0";

                    if (ind == dgvSale.Rows.Count - 1)
                    {
                        dgvSale.Rows.Add();
                    }
                }

                decimal qty = ParseDecimal(dgvSale[clnQty.Index, ind].Value);
                string unitIdOnRow = Convert.ToString(dgvSale[clnUnit.Index, ind].Value);
                decimal baseQtyOnRow = UnitConversionHelper.ConvertToBasePrimaryQty(qty, unitIdOnRow, dr, dtUnits);
                decimal rate = ParseDecimal(dgvSale[clnRate.Index, ind].Value);
                decimal addLess = ParseDecimal(dgvSale[clnAddless.Index, ind].Value);
                decimal secQty = 0m;
                decimal secRate = 0m;
                if (ApiSession.HasSecondaryQty && dgvSale.Columns.Contains("clnSecQty"))
                {
                    secQty = ParseDecimal(dgvSale["clnSecQty", ind].Value);
                    secRate = ParseDecimal(dgvSale["clnSecRate", ind].Value);
                    dgvSale["clnSecQty", ind].Value = secQty.ToString("0.##");
                    dgvSale["clnSecRate", ind].Value = secRate.ToString("0.##");
                }

                dgvSale[clnQty.Index, ind].Value = qty.ToString("0.####");
                dgvSale[clnRate.Index, ind].Value = rate.ToString("0.##");
                dgvSale[clnAddless.Index, ind].Value = addLess.ToString("0.##");
                dgvSale[clnAmount.Index, ind].Value = decimal.Round((baseQtyOnRow * rate) + addLess + (secQty * secRate), 2).ToString("N2");
                CalcTotAmount();

                ScannerToneHelper.PlaySuccess();
            }
            catch (Exception ex)
            {
                ScannerToneHelper.PlayError();
                MessageBox.Show("Error adding item from barcode scan: " + ex.Message, "Fast Scan Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                txtBarcode.Clear();
                txtBarcode.Focus();
                _isProcessingBarcodeScan = false;
            }
        }

        private void btnPreview_Click(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            if (txtVoucherNo.Text != "")
            {
                DataSet ds = ReportQuery.PurchaseBill(txtVoucherNo.Text.Substring(3));
                if (ds.Tables[1].Rows.Count > 0)
                {
                    frmReportView frm = new frmReportView();
                    Reports.rpt_PurchaseBill rpt = new Reports.rpt_PurchaseBill();

                    rpt.SetDataSource(ds.Tables[0]);
                    rpt.SetParameterValue("@HeaderLocation", Application.StartupPath + "\\rptHeader.jpg");
                    rpt.SetParameterValue("@Account", (string)ds.Tables[1].Rows[0]["Title"]);
                    rpt.SetParameterValue("@VoucherNo", txtVoucherNo.Text);
                    rpt.SetParameterValue("@VDate", (DateTime)ds.Tables[1].Rows[0]["vdate"]);
                    rpt.SetParameterValue("@Amount", ds.Tables[1].Rows[0]["Amount"]);
                    rpt.SetParameterValue("@Discount", ds.Tables[1].Rows[0]["Discount"]);
                    rpt.SetParameterValue("@NetAmount", ds.Tables[1].Rows[0]["NetAmount"]);
                    Cursor.Current = Cursors.Default;
                    frm.rptViewer.ReportSource = rpt;
                    frm.ShowDialog();
                }
            }
        }
    }
}
