using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace SmoothWheel;

/// <summary>
/// Centralized dark palette + recursive theming for the per-app dialogs (issue #1).
/// One <c>Apply(Form)</c> call walks the control tree and typeswitches each control
/// to its dark style, so the look is consistent across all three dialogs and the
/// palette lives in exactly one place.
///
/// The accent color (#E14628) is reused from the tray icon (BuildIcon in TrayApp.cs)
/// so the dialogs feel part of the same product.
/// </summary>
internal static class DarkTheme
{
    // ---- Palette -----------------------------------------------------------
    public static readonly Color Bg        = Color.FromArgb(0x1E, 0x1E, 0x1E);
    public static readonly Color Card      = Color.FromArgb(0x2A, 0x2A, 0x2A);
    public static readonly Color CardAlt   = Color.FromArgb(0x2F, 0x2F, 0x2F);
    public static readonly Color Border    = Color.FromArgb(0x3C, 0x3C, 0x3C);
    public static readonly Color Text      = Color.FromArgb(0xF1, 0xF1, 0xF1);
    public static readonly Color Muted     = Color.FromArgb(0x9A, 0x9A, 0x9A);
    public static readonly Color Input     = Color.FromArgb(0x33, 0x33, 0x33);
    public static readonly Color Accent    = Color.FromArgb(0xE1, 0x46, 0x28);
    public static readonly Color AccentHover = Color.FromArgb(0xC1, 0x3D, 0x22);
    public static readonly Color Selection = Color.FromArgb(0x4A, 0x2A, 0x20); // muted accent

    /// <summary>Tag value marking a Button as the primary action (gets the accent fill).</summary>
    public const string PrimaryTag = "primary";

    /// <summary>
    /// Theme a form and all of its descendants. Sets the Segoe UI font baseline, then
    /// recurses into child control collections. New controls added after this call must
    /// be themed explicitly or added before Apply runs.
    /// </summary>
    public static void Apply(Form form)
    {
        form.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        ThemeControl(form);
        foreach (Control c in form.Controls) ApplyRecursive(c);
    }

    private static void ApplyRecursive(Control control)
    {
        ThemeControl(control);
        // NumericUpDown hosts an up-down button + text; recurse so its inner edit is themed.
        foreach (Control child in control.Controls) ApplyRecursive(child);
    }

    private static void ThemeControl(Control control)
    {
        // Order matters: check most-derived types first.
        switch (control)
        {
            case Button b:
                b.FlatStyle = FlatStyle.Flat;
                b.Cursor = Cursors.Hand;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.MouseOverBackColor = AccentHover;
                b.FlatAppearance.MouseDownBackColor = AccentHover;
                b.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                if (b.Tag is string t && t == PrimaryTag)
                {
                    b.BackColor = Accent;
                    b.ForeColor = Color.White;
                    b.FlatAppearance.BorderColor = Accent;
                }
                else
                {
                    b.BackColor = Card;
                    b.ForeColor = Text;
                    b.FlatAppearance.BorderColor = Border;
                }
                break;

            case TextBox tb:
                tb.BorderStyle = BorderStyle.FixedSingle;
                tb.BackColor = Input;
                tb.ForeColor = Text;
                break;

            case NumericUpDown nud:
                nud.BorderStyle = BorderStyle.FixedSingle;
                nud.BackColor = Input;
                nud.ForeColor = Text;
                break;

            case ComboBox cb:
                cb.FlatStyle = FlatStyle.Flat;
                cb.BackColor = Input;
                cb.ForeColor = Text;
                cb.DropDownStyle = ComboBoxStyle.DropDownList; // theme-friendly (no white edit)
                // Owner-draw the dropdown list items so they render dark instead of the
                // default white system list. MeasureItem gives the row height; DrawItem
                // paints each item with the accent highlight on selection.
                cb.DrawMode = DrawMode.OwnerDrawFixed;
                cb.DrawItem += ComboDrawItem;
                cb.MeasureItem += (_, e) => e.ItemHeight = 22;
                break;

            case DarkCheckBox:
                // Fully owner-drawn — colors set in its constructor; nothing to do here.
                break;

            case CheckBox chk:
                chk.ForeColor = Text;
                chk.BackColor = Card; // blends with card; not transparent on dark
                break;

            case Label lbl:
                // Labels whose Tag is "muted" render as secondary text (e.g. captions).
                lbl.BackColor = Card; // invisible — parent panel carries the fill
                lbl.ForeColor = lbl.Tag is string lt && lt == "muted" ? Muted : Text;
                break;

            case DataGridView grid:
                ThemeGrid(grid);
                break;

            case ListView lv:
                lv.BackColor = Card;
                lv.ForeColor = Text;
                break;

            case Panel p:
                // A CardPanel paints its own border; plain panels just take the bg.
                p.BackColor = p is CardPanel ? Card : Bg;
                break;

            case GroupBox gb:
                gb.BackColor = Card;
                gb.ForeColor = Text;
                break;

            default:
                // Leaves anything we didn't anticipate on the form background so it
                // never shows a bright default control against the dark UI.
                control.BackColor = Bg;
                control.ForeColor = Text;
                break;
        }
    }

    /// <summary>Theme a DataGridView for dark mode: flat headers, tuned grid + selection colors.</summary>
    private static void ThemeGrid(DataGridView grid)
    {
        grid.BackgroundColor = Bg;
        grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.GridColor = Border;
        grid.RowHeadersVisible = false;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.AllowUserToResizeRows = false;

        grid.ColumnHeadersDefaultCellStyle.BackColor = Card;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Card;
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;

        grid.DefaultCellStyle.BackColor = Bg;
        grid.DefaultCellStyle.ForeColor = Text;
        grid.DefaultCellStyle.SelectionBackColor = Selection;
        grid.DefaultCellStyle.SelectionForeColor = Text;
        grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

        grid.AlternatingRowsDefaultCellStyle.BackColor = Card;
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Selection;
    }

    /// <summary>Owner-draw a ComboBox dropdown item dark: input bg, accent on selected.</summary>
    private static void ComboDrawItem(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ComboBox cb) return;
        e.DrawBackground();

        // The dropdown surface behind all items.
        e.Graphics.FillRectangle(new SolidBrush(Input), e.Bounds);

        if (e.Index < 0) return;
        string text = cb.Items[e.Index]?.ToString() ?? "";
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using var font = new Font("Segoe UI", 9F);
        if (selected)
        {
            using var sel = new SolidBrush(Accent);
            e.Graphics.FillRectangle(sel, e.Bounds);
        }
        using var brush = new SolidBrush(selected ? Color.White : Text);
        var sf = new StringFormat { LineAlignment = StringAlignment.Center };
        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        e.Graphics.DrawString(text, font, brush, new RectangleF(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), sf);
        e.DrawFocusRectangle();
    }
}

/// <summary>
/// Fully owner-drawn checkbox for the dark theme. The stock WinForms CheckBox draws
/// its glyph via the OS (a bright square + blue check), which clashes with the dark
/// UI — this class paints everything: a rounded dark-input box with a border, a
/// bright accent fill + white check when ticked, and the caption text in theme text
/// color. Disabled state dims the whole row.
/// </summary>
internal sealed class DarkCheckBox : CheckBox
{
    public DarkCheckBox()
    {
        // Take over all painting of the checkbox (not the text — AutoSize handles layout).
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoSize = true;
        ForeColor = DarkTheme.Text;
        BackColor = Color.Transparent;
        Font = new Font("Segoe UI", 9F);
        TextAlign = ContentAlignment.MiddleLeft;
        // Make room for the glyph before the text.
        Padding = new Padding(28, 0, 0, 0);
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Draw the caption text via the parent (base.OnPaint would also draw the OS
        // glyph — we bypass it entirely and only use it for text layout).
        // Use TextRenderer for pixel-perfect matching with system rendering.
        var textRect = new Rectangle(28, 0, Width - 28, Height);
        TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? ForeColor : DarkTheme.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // Glyph: a 16x16 rounded square, vertically centered.
        int gs = 16;
        int gx = 0;
        int gy = (Height - gs) / 2;
        var boxRect = new Rectangle(gx, gy, gs, gs);
        using var path = RoundedRect(boxRect, 3);

        // Fill + border. Disabled dim, checked uses accent fill, unchecked uses input.
        Color fill = !Enabled ? DarkTheme.Bg
                    : Checked ? DarkTheme.Accent
                    : DarkTheme.Input;
        Color edge = !Enabled ? DarkTheme.Border
                    : Checked ? DarkTheme.Accent
                    : DarkTheme.Border;
        using (var b = new SolidBrush(fill)) g.FillPath(b, path);
        using (var p = new Pen(edge, 1.5f)) g.DrawPath(p, path);

        // Checkmark when ticked — a crisp two-segment tick, hand-drawn for a clean look.
        if (Checked)
        {
            using var tick = new Pen(Color.White, 2f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
            };
            // Points tuned to the 16x16 box.
            g.DrawLine(tick, gx + 4, gy + 8.5f, gx + 7, gy + 11.5f);
            g.DrawLine(tick, gx + 7, gy + 11.5f, gx + 12.5f, gy + 5f);
        }
    }

    // Helper duplicated from CardPanel — rounded-rect path. Small enough to keep local.
    private static GraphicsPath RoundedRect(Rectangle rect, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>
/// A titled, bordered card panel — the visual container for grouped fields in the
/// dialogs (e.g. "Target app", "Behavior", "Overrides"). Custom-paints a 1px border
/// in <see cref="DarkTheme.Border"/> and a title chip above its client area.
/// </summary>
internal sealed class CardPanel : Panel
{
    private string _title = "";
    // Title is set imperatively in code, never via the designer, so we hide it from
    // designer serialization and satisfy the WFO1000 analyzer.
    [NotifyParentProperty(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title
    {
        get => _title;
        set { _title = value; Invalidate(); }
    }

    public CardPanel()
    {
        BackColor = DarkTheme.Card;
        // Reserve a title strip at the top so child controls laid out with padding
        // don't collide with the painted caption.
        Padding = new Padding(16, 28, 16, 16);
        DoubleBuffered = true; // avoid flicker on the painted border/title
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // Card fill is handled by BackColor; here we draw the border + title chip.
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(DarkTheme.Border, 1);
        // Inset by .5 so the 1px line lands on whole pixels and isn't blurry.
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        // Use a rounded rect for a softer, modern feel.
        using var path = RoundedRect(rect, 6);
        g.DrawPath(pen, path);

        // Title chip: a short accent-colored rule + muted caption text. Keeps the
        // header lightweight vs. a full bold label band.
        if (_title.Length > 0)
        {
            float titleY = 12f;
            using var accent = new Pen(DarkTheme.Accent, 2);
            g.DrawLine(accent, 16, titleY, 26, titleY);
            using var font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
            using var brush = new SolidBrush(DarkTheme.Muted);
            // Use uppercase via TextRendering to get a small-caps look cheaply.
            var upper = _title.ToUpperInvariant();
            g.DrawString(upper, font, brush, 32, titleY - 6);
        }

        base.OnPaint(e);
    }

    private static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
