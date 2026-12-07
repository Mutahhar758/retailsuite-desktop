using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using ERP.UI.Theme;

namespace ERP.UI.Keyboard
{
    /// <summary>
    /// Centralized, zero-latency Enter-key data entry engine for RetailSuite Desktop (.NET 10).
    /// Provides:
    /// - Deterministic Enter / Shift+Enter focus traversal (replaces fragile SendKeys("{tab}")).
    /// - Active-field focus tint + automatic SelectAll() on text/numeric inputs.
    /// - Standardized DataGridView Enter navigation for grids without custom ProcessCmdKey overrides.
    /// - Global shortcuts: Ctrl+K (Quick Launch), Ctrl+W (Close Tab), Ctrl+Tab (Cycle Tabs),
    ///   Ctrl+S (Save), Ctrl+N (New/Clear), Ctrl+P (Print/Preview).
    /// </summary>
    public sealed class FastEntryManager : IMessageFilter
    {
        private const int WM_KEYDOWN = 0x0100;
        private static FastEntryManager _instance;
        private static readonly HashSet<int> _attachedControlHandles = new HashSet<int>();
        private static readonly Dictionary<Type, bool> _hasCustomProcessCmdKeyCache = new Dictionary<Type, bool>();

        public static Action GlobalQuickLaunchRequested;
        public static Action GlobalCloseTabRequested;
        public static Action<bool> GlobalCycleTabRequested;

        public static void InstallGlobalFilter()
        {
            if (_instance != null) return;
            _instance = new FastEntryManager();
            Application.AddMessageFilter(_instance);
        }

        /// <summary>
        /// Attaches active-field focus tint and auto-SelectAll() to all editable inputs on a Form.
        /// </summary>
        public static void AttachFocusUx(Control root)
        {
            if (root == null || root.IsDisposed) return;

            foreach (Control c in root.Controls)
            {
                if (c is TextBoxBase tb && !tb.ReadOnly)
                {
                    AttachTextBoxFocus(tb);
                }
                else if (c is ComboBox cmb)
                {
                    AttachComboBoxFocus(cmb);
                }

                if (c.HasChildren)
                    AttachFocusUx(c);
            }
        }

        private static void AttachTextBoxFocus(TextBoxBase tb)
        {
            int key = tb.GetHashCode();
            if (!_attachedControlHandles.Add(key)) return;

            tb.Enter += (s, e) =>
            {
                if (tb.IsDisposed || tb.ReadOnly) return;
                tb.BackColor = AppTheme.InputFocusBg;
                if (!tb.Multiline)
                {
                    tb.BeginInvoke(new Action(() =>
                    {
                        if (!tb.IsDisposed && tb.Focused) tb.SelectAll();
                    }));
                }
            };

            tb.Leave += (s, e) =>
            {
                if (tb.IsDisposed) return;
                tb.BackColor = tb.ReadOnly ? AppTheme.InputReadOnlyBg : AppTheme.InputBg;
            };
        }

        private static void AttachComboBoxFocus(ComboBox cmb)
        {
            int key = cmb.GetHashCode();
            if (!_attachedControlHandles.Add(key)) return;

            cmb.Enter += (s, e) =>
            {
                if (!cmb.IsDisposed) cmb.BackColor = AppTheme.InputFocusBg;
            };
            cmb.Leave += (s, e) =>
            {
                if (!cmb.IsDisposed) cmb.BackColor = AppTheme.InputBg;
            };
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_KEYDOWN) return false;

            Keys keyCode = (Keys)(int)m.WParam & Keys.KeyCode;
            Keys modifiers = Control.ModifierKeys;

            // 1. Shell-level shortcuts (Ctrl+K, Ctrl+W, Ctrl+Tab)
            if (modifiers == Keys.Control && keyCode == Keys.K)
            {
                GlobalQuickLaunchRequested?.Invoke();
                return true;
            }
            if (modifiers == Keys.Control && keyCode == Keys.W)
            {
                GlobalCloseTabRequested?.Invoke();
                return true;
            }
            if ((modifiers == Keys.Control || modifiers == (Keys.Control | Keys.Shift)) && keyCode == Keys.Tab)
            {
                GlobalCycleTabRequested?.Invoke((modifiers & Keys.Shift) == 0);
                return true;
            }

            Control focused = Control.FromHandle(m.HWnd);
            if (focused == null) return false;

            Form activeForm = ResolveActiveHostForm(focused);
            if (activeForm == null || activeForm is frmMainMenu || activeForm is ERP.UI.Shell.CommandPaletteDialog)
                return false;

            // 2. Global Form Action Shortcuts (Ctrl+S, Ctrl+N, Ctrl+P)
            if (modifiers == Keys.Control)
            {
                if (keyCode == Keys.S && TryClickButton(activeForm, "btnSave", "btnSubmit", "btnPost", "Save"))
                    return true;
                if (keyCode == Keys.N && TryClickButton(activeForm, "btnNew", "btnClear", "New"))
                    return true;
                if (keyCode == Keys.P && TryClickButton(activeForm, "btnPrint", "btnPreview", "Print"))
                    return true;
            }

            // 3. Fast Enter / Shift+Enter Navigation
            if (keyCode == Keys.Enter && (modifiers == Keys.None || modifiers == Keys.Shift))
            {
                bool shift = (modifiers == Keys.Shift);
                return HandleEnterKey(activeForm, focused, shift);
            }

            return false;
        }

        private static bool HandleEnterKey(Form activeForm, Control focused, bool shift)
        {
            // Never intercept Enter on buttons, links, or WebView2
            if (focused is ButtonBase && !(focused is CheckBox) && !(focused is RadioButton))
                return false;
            if (focused.GetType().FullName != null && focused.GetType().FullName.Contains("WebView2"))
                return false;

            // Respect barcode scanners, search/filter inputs, and opt-out controls
            string name = (focused.Name ?? string.Empty).ToLowerInvariant();
            if (name.Contains("barcode") || name.Contains("search") || name.Contains("filter") ||
                (focused.Tag != null && string.Equals(focused.Tag.ToString(), "custom-enter", StringComparison.OrdinalIgnoreCase)))
                return false;

            // Respect DataGridView (including its embedded editing control)
            DataGridView dgv = focused as DataGridView ?? FindParent<DataGridView>(focused);
            if (dgv != null)
            {
                // If this form already implements specialized ProcessCmdKey grid navigation, let it handle Enter
                if (HasCustomProcessCmdKey(activeForm.GetType()))
                    return false;

                if (!dgv.ReadOnly)
                    return FastGridNavigator.HandleEnter(dgv, moveBackward: shift);

                return false;
            }

            // Respect multiline textboxes that explicitly accept Return
            if (focused is TextBox tb && tb.Multiline && tb.AcceptsReturn)
                return false;

            // Respect ComboBox when dropdown is open (close it & commit, then advance)
            if (focused is ComboBox cmb && cmb.DroppedDown)
            {
                cmb.DroppedDown = false;
            }

            // If this control already has a custom KeyDown/KeyPress handler on a specialized field (like cmbAccounts in frmNormalSale),
            // only skip if it's a ComboBox with custom KeyDown that jumps to grid/barcode; otherwise advance cleanly!
            if (focused is ComboBox && HasEventSubscribers(focused, "EventKeyDown"))
                return false;

            if (focused is TextBoxBase && HasEventSubscribers(focused, "EventKeyDown"))
            {
                // Allow forms with custom KeyDown on specific textboxes (e.g., voucher lookup on Enter) to run their handler
                if (name.Contains("voucher") || name.Contains("vno") || name.Contains("code") || name.Contains("item") || name.Contains("password"))
                    return false;
            }

            // Deterministic, beep-free focus advancement
            return activeForm.SelectNextControl(focused, forward: !shift, tabStopOnly: true, nested: true, wrap: false);
        }

        private static Form ResolveActiveHostForm(Control control)
        {
            Control curr = control;
            while (curr != null)
            {
                if (curr is Form f) return f;
                curr = curr.Parent;
            }
            return null;
        }

        private static T FindParent<T>(Control control) where T : Control
        {
            Control curr = control?.Parent;
            while (curr != null)
            {
                if (curr is T match) return match;
                curr = curr.Parent;
            }
            return null;
        }

        private static bool HasCustomProcessCmdKey(Type formType)
        {
            if (_hasCustomProcessCmdKeyCache.TryGetValue(formType, out bool cached))
                return cached;

            var method = formType.GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic);
            bool custom = method != null && method.DeclaringType != typeof(Form) && method.DeclaringType != typeof(ContainerControl) && method.DeclaringType != typeof(Control);
            _hasCustomProcessCmdKeyCache[formType] = custom;
            return custom;
        }

        private static bool HasEventSubscribers(Control control, string eventKeyFieldName)
        {
            try
            {
                var keyField = typeof(Control).GetField(eventKeyFieldName, BindingFlags.Static | BindingFlags.NonPublic);
                var eventsProp = typeof(Component).GetProperty("Events", BindingFlags.Instance | BindingFlags.NonPublic);
                if (keyField == null || eventsProp == null) return false;
                var key = keyField.GetValue(null);
                var list = eventsProp.GetValue(control) as System.ComponentModel.EventHandlerList;
                return list != null && list[key] != null;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryClickButton(Control root, params string[] namesOrTexts)
        {
            Button match = FindButton(root, namesOrTexts);
            if (match != null && match.Visible && match.Enabled)
            {
                match.Focus();
                match.PerformClick();
                return true;
            }
            return false;
        }

        private static Button FindButton(Control root, string[] namesOrTexts)
        {
            foreach (Control c in root.Controls)
            {
                if (c is Button btn && btn.Visible && btn.Enabled)
                {
                    foreach (var token in namesOrTexts)
                    {
                        if (string.Equals(btn.Name, token, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals((btn.Text ?? "").Replace("&", "").Trim(), token, StringComparison.OrdinalIgnoreCase))
                        {
                            return btn;
                        }
                    }
                }
                if (c.HasChildren)
                {
                    var found = FindButton(c, namesOrTexts);
                    if (found != null) return found;
                }
            }
            return null;
        }
    }
}
