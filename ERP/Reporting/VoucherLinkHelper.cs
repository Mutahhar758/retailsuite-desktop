using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ERP.Reporting
{
    /// <summary>
    /// Shared helper for generating clickable voucher hyperlinks in desktop QuestPDF reports
    /// and intercepting those links inside WebView2 report viewers to open the corresponding MDI voucher form.
    /// </summary>
    public static class VoucherLinkHelper
    {
        public static string BuildVoucherUri(string rawVoucherNo)
        {
            if (string.IsNullOrWhiteSpace(rawVoucherNo))
                return null;

            string trimmed = rawVoucherNo.Trim();
            if (trimmed == "-")
                return null;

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
                    var match = Regex.Match(trimmed, @"^([A-Za-z]+)\s*(\d+)$");
                    if (match.Success)
                    {
                        prefix = match.Groups[1].Value.ToUpperInvariant();
                        cleanNo = match.Groups[2].Value;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(cleanNo))
                return null;

            switch (prefix)
            {
                case "PV":
                case "CPV":
                case "BPV":
                case "RV":
                case "CRV":
                case "BRV":
                case "JV":
                case "SL":
                case "SI":
                case "PU":
                case "PI":
                case "SR":
                case "PR":
                case "SA":
                case "ADJ":
                case "SS":
                case "SP":
                case "MF":
                    return "https://retailsuite.local/voucher/open/" + Uri.EscapeDataString(trimmed);
                default:
                    return null;
            }
        }

        public static void AttachToWebView(WebView2 webView, Form ownerForm)
        {
            if (webView?.CoreWebView2 == null)
                return;

            var core = webView.CoreWebView2;
            core.NavigationStarting += (s, e) =>
            {
                if (TryHandleVoucherUri(e.Uri, ownerForm))
                    e.Cancel = true;
            };
            core.FrameNavigationStarting += (s, e) =>
            {
                if (TryHandleVoucherUri(e.Uri, ownerForm))
                    e.Cancel = true;
            };
            core.NewWindowRequested += (s, e) =>
            {
                if (TryHandleVoucherUri(e.Uri, ownerForm))
                    e.Handled = true;
            };
            core.LaunchingExternalUriScheme += (s, e) =>
            {
                if (TryHandleVoucherUri(e.Uri, ownerForm))
                    e.Cancel = true;
            };
        }

        public static bool TryHandleVoucherUri(string uriString, Form ownerForm)
        {
            if (string.IsNullOrWhiteSpace(uriString))
                return false;

            string rawVoucherNo = null;

            int openIdx = uriString.IndexOf("/voucher/open/", StringComparison.OrdinalIgnoreCase);
            if (openIdx >= 0)
            {
                rawVoucherNo = uriString.Substring(openIdx + "/voucher/open/".Length);
            }
            else if (uriString.StartsWith("voucher://open/", StringComparison.OrdinalIgnoreCase))
            {
                rawVoucherNo = uriString.Substring("voucher://open/".Length);
            }
            else
            {
                int redirectIdx = uriString.IndexOf("voucher-redirect", StringComparison.OrdinalIgnoreCase);
                if (redirectIdx >= 0)
                {
                    int noIdx = uriString.IndexOf("no=", redirectIdx, StringComparison.OrdinalIgnoreCase);
                    if (noIdx >= 0)
                    {
                        rawVoucherNo = uriString.Substring(noIdx + 3);
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(rawVoucherNo))
                return false;

            int queryIdx = rawVoucherNo.IndexOfAny(new[] { '?', '#', '&' });
            if (queryIdx >= 0)
            {
                rawVoucherNo = rawVoucherNo.Substring(0, queryIdx);
            }

            rawVoucherNo = Uri.UnescapeDataString(rawVoucherNo).Trim().TrimEnd('/');
            if (string.IsNullOrWhiteSpace(rawVoucherNo))
                return false;

            var mainMenu = ownerForm?.MdiParent as frmMainMenu
                ?? Application.OpenForms.OfType<frmMainMenu>().FirstOrDefault();

            if (mainMenu != null)
            {
                mainMenu.BeginInvoke(new Action(async () =>
                {
                    try
                    {
                        await mainMenu.OpenVoucherWindowAsync(rawVoucherNo);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Failed to open voucher: " + ex.Message, "Voucher Open Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }));
            }

            return true;
        }
    }
}
