using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using ERP.Reporting.Documents;
using ERP.UI.Keyboard;
using ERP.UI.Theme;
using QuestPDF.Fluent;

namespace ERP
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
            {
                MessageBox.Show(e.Exception?.ToString() ?? "Unexpected UI error.", "RetailSuite Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                MessageBox.Show(e.ExceptionObject?.ToString() ?? "Unexpected fatal error.", "RetailSuite Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            try
            {
                // Set QuestPDF Community license
                QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

                ApplicationConfiguration.Initialize();
                AppTheme.LoadSavedTheme();
                Application.SetColorMode(AppTheme.GetSystemColorMode());
                FastEntryManager.InstallGlobalFilter();

                if (args != null && args.Any(a => string.Equals(a, "--smoke-test", StringComparison.OrdinalIgnoreCase)))
                {
                    return RunSmokeTest();
                }

                Application.Run(new frmLogIn());
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "RetailSuite Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static int RunSmokeTest()
        {
            int passedForms = 0;
            int failedForms = 0;
            string logPath = Path.Combine(Path.GetTempPath(), "retailsuite_net10_smoketest.log");
            using (var sw = new StreamWriter(logPath, false))
            {
                sw.WriteLine("=== RetailSuite .NET 10 Form & Resource Smoke Test ===");
                var formTypes = Assembly.GetExecutingAssembly()
                    .GetTypes()
                    .Where(t => t.IsClass && !t.IsAbstract && typeof(Form).IsAssignableFrom(t))
                    .OrderBy(t => t.FullName)
                    .ToList();

                foreach (var type in formTypes)
                {
                    var ctor = type.GetConstructor(Type.EmptyTypes);
                    if (ctor == null) continue;

                    try
                    {
                        using (var frm = (Form)ctor.Invoke(null))
                        {
                            UiStyler.Apply(frm, showShortcutBar: false);
                        }
                        passedForms++;
                    }
                    catch (Exception ex)
                    {
                        failedForms++;
                        sw.WriteLine($"FAIL {type.FullName}: {ex.GetType().Name} - {ex.InnerException?.Message ?? ex.Message}");
                    }
                }

                // Verify QuestPDF rendering on .NET 10
                bool pdfOk = false;
                try
                {
                    var ds = new DataSet();
                    var items = new DataTable();
                    items.Columns.Add("ItemName", typeof(string));
                    items.Columns.Add("Unit", typeof(string));
                    items.Columns.Add("Qty", typeof(decimal));
                    items.Columns.Add("Rate", typeof(decimal));
                    items.Columns.Add("Amount", typeof(decimal));
                    items.Rows.Add("Sample Item", "PCS", 2m, 150m, 300m);

                    var hdr = new DataTable();
                    hdr.Columns.Add("Title", typeof(string));
                    hdr.Columns.Add("vdate", typeof(DateTime));
                    hdr.Columns.Add("Amount", typeof(decimal));
                    hdr.Columns.Add("Discount", typeof(decimal));
                    hdr.Columns.Add("NetAmount", typeof(decimal));
                    hdr.Rows.Add("Walk-in Vendor", DateTime.Today, 300m, 0m, 300m);

                    ds.Tables.Add(items);
                    ds.Tables.Add(hdr);

                    var billDoc = VoucherBillDocument.FromDataSet(ds, "Purchase Bill", "PU-0001");
                    byte[] billBytes = billDoc.GeneratePdf();

                    var payDt = new DataTable();
                    payDt.Columns.Add("hrname", typeof(string));
                    payDt.Columns.Add("Salary", typeof(decimal));
                    payDt.Columns.Add("NoOfLeave", typeof(decimal));
                    payDt.Columns.Add("LeaveCharges", typeof(decimal));
                    payDt.Columns.Add("Overtime", typeof(decimal));
                    payDt.Columns.Add("OvertimeCharges", typeof(decimal));
                    payDt.Columns.Add("Bonus", typeof(decimal));
                    payDt.Columns.Add("NetSalary", typeof(decimal));
                    payDt.Rows.Add("Test Employee", 50000m, 0m, 0m, 2m, 1000m, 500m, 51500m);

                    var payDoc = new PayrollVoucherDocument("Test Co", "PR-0001", DateTime.Today, payDt);
                    byte[] payBytes = payDoc.GeneratePdf();

                    pdfOk = billBytes.Length > 1000 && payBytes.Length > 1000;
                    sw.WriteLine($"QuestPDF VoucherBill bytes={billBytes.Length}, Payroll bytes={payBytes.Length}, OK={pdfOk}");
                }
                catch (Exception ex)
                {
                    sw.WriteLine($"FAIL QuestPDF: {ex.Message}");
                }

                sw.WriteLine($"Summary: Passed={passedForms}, Failed={failedForms}, QuestPDF={pdfOk}");
                return (failedForms == 0 && pdfOk) ? 0 : 1;
            }
        }
    }
}
