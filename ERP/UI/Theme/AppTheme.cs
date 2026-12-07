using System;
using System.Drawing;
using System.Windows.Forms;

namespace ERP.UI.Theme
{
    public enum AppThemeMode
    {
        Light,
        Dark
    }

    /// <summary>
    /// Centralized native .NET 10 WinForms design system (Light & Dark modes).
    /// Zero third-party UI dependencies; leverages .NET 10 SystemColorMode + semantic Tailwind-inspired palette.
    /// </summary>
    public static class AppTheme
    {
        private static AppThemeMode _mode = AppThemeMode.Light;

        public static event EventHandler ThemeChanged;

        public static AppThemeMode Mode => _mode;
        public static bool IsDark => _mode == AppThemeMode.Dark;

        // Core Surfaces
        public static Color CanvasBg => IsDark ? Color.FromArgb(15, 23, 42) : Color.FromArgb(248, 250, 252);       // Slate-900 / Slate-50
        public static Color SurfaceBg => IsDark ? Color.FromArgb(30, 41, 59) : Color.White;                         // Slate-800 / White
        public static Color SubtleSurfaceBg => IsDark ? Color.FromArgb(23, 33, 50) : Color.FromArgb(241, 245, 249); // Slate-850 / Slate-100
        public static Color BorderColor => IsDark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(226, 232, 240);     // Slate-700 / Slate-200
        public static Color InputBorderColor => IsDark ? Color.FromArgb(71, 85, 105) : Color.FromArgb(203, 213, 225);

        // Shell Chrome (Theme-aware: crisp Light sidebar in Light mode, sleek Slate-900 in Dark mode)
        public static Color SidebarBg => IsDark ? Color.FromArgb(15, 23, 42) : Color.White;
        public static Color SidebarHeaderBg => IsDark ? Color.FromArgb(11, 18, 34) : Color.FromArgb(248, 250, 252);
        public static Color SidebarHoverBg => IsDark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(241, 245, 249);
        public static Color SidebarActiveBg => IsDark ? Color.FromArgb(37, 99, 235) : Color.FromArgb(239, 246, 255);
        public static Color SidebarActiveText => IsDark ? Color.White : Color.FromArgb(29, 78, 216);
        public static Color SidebarText => IsDark ? Color.FromArgb(226, 232, 240) : Color.FromArgb(30, 41, 59);
        public static Color SidebarMutedText => IsDark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);
        public static Color TopBarBg => IsDark ? Color.FromArgb(15, 23, 42) : Color.White;

        // Typography Colors
        public static Color TextPrimary => IsDark ? Color.FromArgb(248, 250, 252) : Color.FromArgb(15, 23, 42);
        public static Color TextSecondary => IsDark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);
        public static Color TextMuted => IsDark ? Color.FromArgb(100, 116, 139) : Color.FromArgb(148, 163, 184);

        // Accents
        public static Color Primary => Color.FromArgb(37, 99, 235);              // Blue-600
        public static Color PrimaryHover => Color.FromArgb(29, 78, 216);         // Blue-700
        public static Color Success => Color.FromArgb(5, 150, 105);              // Emerald-600
        public static Color Danger => Color.FromArgb(220, 38, 38);               // Red-600
        public static Color Warning => Color.FromArgb(217, 119, 6);              // Amber-600

        // Inputs & Fast-Entry Focus Highlight
        public static Color InputBg => IsDark ? Color.FromArgb(15, 23, 42) : Color.White;
        public static Color InputFocusBg => IsDark ? Color.FromArgb(30, 58, 95) : Color.FromArgb(239, 246, 255);    // Sky/Blue-50 tint
        public static Color InputReadOnlyBg => IsDark ? Color.FromArgb(23, 33, 50) : Color.FromArgb(241, 245, 249);

        // DataGridView Palette
        public static Color GridHeaderBg => IsDark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(241, 245, 249);
        public static Color GridHeaderFg => IsDark ? Color.FromArgb(226, 232, 240) : Color.FromArgb(51, 65, 85);
        public static Color GridRowBg => IsDark ? Color.FromArgb(15, 23, 42) : Color.White;
        public static Color GridAltRowBg => IsDark ? Color.FromArgb(20, 30, 48) : Color.FromArgb(248, 250, 252);
        public static Color GridSelectionBg => IsDark ? Color.FromArgb(30, 64, 175) : Color.FromArgb(219, 234, 254);
        public static Color GridSelectionFg => IsDark ? Color.White : Color.FromArgb(30, 58, 138);
        public static Color GridLineColor => IsDark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(226, 232, 240);

        // Typography
        public static readonly Font BodyFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        public static readonly Font BoldFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font SmallFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        public static readonly Font SmallBoldFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        public static readonly Font SectionFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        public static readonly Font TitleFont = new Font("Segoe UI", 14f, FontStyle.Bold);

        public static void LoadSavedTheme()
        {
            try
            {
                string settingsPath = INIFile.GetAppDataFilePath("Settings.ini", copyFromBaseIfMissing: true);
                string saved = INIFile.ReadValue("UI", "Theme", "Light", settingsPath);
                _mode = string.Equals(saved, "Dark", StringComparison.OrdinalIgnoreCase)
                    ? AppThemeMode.Dark
                    : AppThemeMode.Light;
            }
            catch
            {
                _mode = AppThemeMode.Light;
            }
        }

        public static SystemColorMode GetSystemColorMode()
        {
            return IsDark ? SystemColorMode.Dark : SystemColorMode.Classic;
        }

        public static void SetTheme(AppThemeMode mode)
        {
            if (_mode == mode) return;
            _mode = mode;

            try
            {
                string settingsPath = INIFile.GetAppDataFilePath("Settings.ini", copyFromBaseIfMissing: true);
                INIFile.WriteValue("UI", "Theme", mode.ToString(), settingsPath);
            }
            catch { }

            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        public static void ToggleTheme()
        {
            SetTheme(IsDark ? AppThemeMode.Light : AppThemeMode.Dark);
        }
    }
}
