// SmoothWheel — smooth, trackpad-style scrolling for Windows mouse wheels.
// Copyright (C) 2026 ibrahim-shoil

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SmoothWheel;

public sealed class DarkColorTable : ProfessionalColorTable
{
    public static readonly Color BackgroundDark = Color.FromArgb(28, 28, 30);
    public static readonly Color DropDownDark = Color.FromArgb(32, 32, 35);
    public static readonly Color BorderColor = Color.FromArgb(48, 48, 52);
    public static readonly Color HoverColor = Color.FromArgb(52, 52, 58);
    public static readonly Color SelectedColor = Color.FromArgb(62, 62, 70);
    public static readonly Color SeparatorDarkColor = Color.FromArgb(55, 55, 60);

    public override Color MenuItemSelected => HoverColor;
    public override Color MenuItemSelectedGradientBegin => HoverColor;
    public override Color MenuItemSelectedGradientEnd => HoverColor;
    public override Color MenuItemBorder => Color.Transparent;
    public override Color MenuBorder => BorderColor;
    public override Color ToolStripDropDownBackground => DropDownDark;
    public override Color ImageMarginGradientBegin => DropDownDark;
    public override Color ImageMarginGradientMiddle => DropDownDark;
    public override Color ImageMarginGradientEnd => DropDownDark;
    public override Color SeparatorDark => SeparatorDarkColor;
    public override Color SeparatorLight => Color.Transparent;
    public override Color CheckBackground => Color.FromArgb(70, 70, 80);
    public override Color CheckSelectedBackground => Color.FromArgb(90, 90, 105);
    public override Color CheckPressedBackground => Color.FromArgb(90, 90, 105);
    public override Color MenuItemPressedGradientBegin => DropDownDark;
    public override Color MenuItemPressedGradientMiddle => DropDownDark;
    public override Color MenuItemPressedGradientEnd => DropDownDark;
}

public sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkColorTable())
    {
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var brush = new SolidBrush(DarkColorTable.DropDownDark);
        e.Graphics.FillRectangle(brush, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var pen = new Pen(DarkColorTable.BorderColor);
        e.Graphics.DrawRectangle(pen, new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1));
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.Item == null || !e.Item.Enabled) return;

        if (e.Item.Selected || e.Item.Pressed)
        {
            var rect = new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height);
            using var brush = new SolidBrush(DarkColorTable.HoverColor);
            e.Graphics.FillRectangle(brush, rect);
        }
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (e.Item != null)
        {
            e.TextColor = e.Item.Enabled ? Color.FromArgb(240, 240, 240) : Color.FromArgb(110, 110, 115);
        }
        base.OnRenderItemText(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(e.ImageRectangle.X + 1, e.ImageRectangle.Y + 1, 14, 14);
        using var bgBrush = new SolidBrush(Color.FromArgb(40, 120, 210));
        g.FillRectangle(bgBrush, rect);

        using var pen = new Pen(Color.White, 2f);
        g.DrawLines(pen, new[]
        {
            new Point(rect.X + 3, rect.Y + 7),
            new Point(rect.X + 6, rect.Y + 10),
            new Point(rect.X + 11, rect.Y + 4)
        });
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = (e.Item != null && e.Item.Enabled) ? Color.FromArgb(200, 200, 200) : Color.FromArgb(100, 100, 100);
        base.OnRenderArrow(e);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(DarkColorTable.SeparatorDarkColor);
        int y = e.Item.Height / 2;
        e.Graphics.DrawLine(pen, 6, y, e.Item.Width - 6, y);
    }
}
