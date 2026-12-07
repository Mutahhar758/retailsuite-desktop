using System.Drawing;
using System.Windows.Forms;
using ERP.UI.Theme;

namespace ERP.Classes
{
    public class ModernMenuRenderer : ToolStripProfessionalRenderer
    {
        public ModernMenuRenderer() : base(new ModernMenuColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown)
            {
                using (var brush = new SolidBrush(AppTheme.SurfaceBg))
                    e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }
            else
            {
                Color bg = AppTheme.IsDark ? Color.FromArgb(15, 23, 42) : Color.White;
                using (var brush = new SolidBrush(bg))
                    e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.IsOnDropDown)
            {
                if (e.Item.Selected || e.Item.Pressed)
                {
                    Rectangle rect = new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height);
                    Color hoverBg = AppTheme.IsDark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(239, 246, 255);
                    Color accent = AppTheme.IsDark ? Color.FromArgb(56, 189, 248) : Color.FromArgb(37, 99, 235);
                    using (var brush = new SolidBrush(hoverBg))
                        e.Graphics.FillRectangle(brush, rect);
                    using (var barBrush = new SolidBrush(accent))
                        e.Graphics.FillRectangle(barBrush, new Rectangle(2, 2, 3, e.Item.Height - 4));
                }
            }
            else
            {
                if (e.Item.Selected || e.Item.Pressed)
                {
                    Rectangle rect = new Rectangle(0, 0, e.Item.Width, e.Item.Height);
                    Color hoverBg = AppTheme.IsDark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(241, 245, 249);
                    Color accent = AppTheme.IsDark ? Color.FromArgb(56, 189, 248) : Color.FromArgb(37, 99, 235);
                    using (var brush = new SolidBrush(hoverBg))
                        e.Graphics.FillRectangle(brush, rect);
                    using (var barBrush = new SolidBrush(accent))
                        e.Graphics.FillRectangle(barBrush, new Rectangle(0, e.Item.Height - 3, e.Item.Width, 3));
                }
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (var pen = new Pen(AppTheme.BorderColor))
                e.Graphics.DrawLine(pen, 28, y, e.Item.Width - 4, y);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item.IsOnDropDown)
            {
                if (!e.Item.Enabled)
                    e.TextColor = AppTheme.TextMuted;
                else if (e.Item.Selected || e.Item.Pressed)
                    e.TextColor = AppTheme.IsDark ? Color.FromArgb(56, 189, 248) : Color.FromArgb(29, 78, 216);
                else
                    e.TextColor = AppTheme.TextPrimary;
            }
            else
            {
                if (!e.Item.Enabled)
                    e.TextColor = AppTheme.TextMuted;
                else if (e.Item.Selected || e.Item.Pressed)
                    e.TextColor = AppTheme.IsDark ? Color.FromArgb(56, 189, 248) : Color.FromArgb(29, 78, 216);
                else
                    e.TextColor = AppTheme.TextPrimary;
            }
            base.OnRenderItemText(e);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            Rectangle rect = new Rectangle(0, 0, 28, e.ToolStrip.Height);
            using (var brush = new SolidBrush(AppTheme.SubtleSurfaceBg))
                e.Graphics.FillRectangle(brush, rect);
            using (var pen = new Pen(AppTheme.BorderColor))
                e.Graphics.DrawLine(pen, 28, 0, 28, e.ToolStrip.Height);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown)
            {
                using (var pen = new Pen(AppTheme.BorderColor))
                    e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
            else
            {
                using (var pen = new Pen(AppTheme.BorderColor))
                    e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
            }
        }
    }

    public class ModernMenuColorTable : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin => AppTheme.IsDark ? Color.FromArgb(15, 23, 42) : Color.White;
        public override Color MenuStripGradientEnd => AppTheme.IsDark ? Color.FromArgb(15, 23, 42) : Color.White;
        public override Color ToolStripDropDownBackground => AppTheme.SurfaceBg;
        public override Color ImageMarginGradientBegin => AppTheme.SubtleSurfaceBg;
        public override Color ImageMarginGradientMiddle => AppTheme.SubtleSurfaceBg;
        public override Color ImageMarginGradientEnd => AppTheme.SubtleSurfaceBg;
        public override Color MenuBorder => AppTheme.BorderColor;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => AppTheme.IsDark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(239, 246, 255);
        public override Color MenuItemSelectedGradientBegin => MenuItemSelected;
        public override Color MenuItemSelectedGradientEnd => MenuItemSelected;
        public override Color MenuItemPressedGradientBegin => AppTheme.IsDark ? Color.FromArgb(30, 41, 59) : Color.FromArgb(241, 245, 249);
        public override Color MenuItemPressedGradientEnd => MenuItemPressedGradientBegin;
    }
}
