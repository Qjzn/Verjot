using System.Runtime.InteropServices;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace DynamicIsland.Services;

/// <summary>
/// The tray menu's fixed look: a light rounded card, no icon column, hairline rules that run the whole
/// width, and a full-width grey band under the pointer. It never follows the island's theme — the island
/// can be black while this stays white, exactly like the system's own tray menus.
///
/// Still a WinForms strip: a WPF popup opened from the tray once broke the UI badly, and native menu
/// navigation, keyboard handling and dismissal are worth keeping. Everything visual is owner-drawn here.
///
/// All sizes are in 96-dpi units and scaled by the monitor the menu opens on, so a 150 % screen gets a
/// 150 % menu instead of a postage stamp.
/// </summary>
internal sealed class TrayMenu : Forms.ContextMenuStrip
{
    private const int RowHeight = 34;      // one command
    private const int RuleHeight = 20;     // the gap a separator lives in
    private const int EdgePad = 10;        // breathing room above the first and below the last row
    private const int TextIndent = 22;     // text starts here, and the same space is kept on the right
    private const int KeyGap = 18;         // least space between a label and its shortcut
    private const int MinWidth = 168;      // the card never gets narrower than this
    private const int MaxWidth = 360;
    private const int FontPx = 15;
    private const int KeyFontPx = 13;
    private const int CornerRadius = 12;

    private readonly TrayMenuRenderer _renderer = new();
    private Drawing.Font? _font, _keyFont;
    private int _dpi;

    public TrayMenu()
    {
        Renderer = _renderer;
        ShowImageMargin = false;
        ShowCheckMargin = false;
        AutoSize = true;
        Apply(96);
    }

    /// <summary>
    /// We scale every size ourselves from the monitor's DPI. WinForms' own DPI scaling would multiply our
    /// already-scaled rows a second time when the handle appears on a 150 % screen, so it is turned off here.
    /// </summary>
    protected override void ScaleControl(Drawing.SizeF factor, Forms.BoundsSpecified specified) { }

    /// <summary>
    /// The card's own frame: one pixel of border on the sides, the breathing room above the first and
    /// below the last row. Overriding the default (rather than assigning Padding) is what makes it stick —
    /// the strip recomputes Padding from this whenever the image margin or the items change.
    /// </summary>
    protected override Forms.Padding DefaultPadding
    {
        get
        {
            int dpi = Math.Max(96, _dpi);
            int side = Math.Max(1, dpi / 96);
            int edge = EdgePad * dpi / 96;
            return new Forms.Padding(side, edge, side, edge);
        }
    }

    /// <summary>The monitor under the pointer decides the scale (the tray icon can sit on any screen).</summary>
    protected override void OnOpening(System.ComponentModel.CancelEventArgs e)
    {
        base.OnOpening(e);
        Apply(DpiAtCursor());   // also re-measures: a caption may have changed since the last opening
    }

    private void Apply(int dpi)
    {
        dpi = Math.Clamp(dpi, 96, 480);
        if (_dpi == dpi && _font != null) { Fit(dpi); return; }
        _dpi = dpi;
        _font?.Dispose();
        _keyFont?.Dispose();
        // YaHei for Chinese (Segoe UI has no CJK and would fall back to a mismatched face), Segoe UI otherwise
        string family = Loc.Lang == "zh" ? "Microsoft YaHei UI" : "Segoe UI";
        _font = new Drawing.Font(family, FontPx * dpi / 96f, Drawing.FontStyle.Regular, Drawing.GraphicsUnit.Pixel);
        _keyFont = new Drawing.Font(family, KeyFontPx * dpi / 96f, Drawing.FontStyle.Regular, Drawing.GraphicsUnit.Pixel);
        _renderer.SetFonts(_font, _keyFont);
        Font = _font;
        BackColor = TrayMenuRenderer.Surface;
        ForeColor = TrayMenuRenderer.Ink;
        Fit(dpi);
    }

    private void Fit(int dpi)
    {
        if (_font == null || _keyFont == null) return;
        int U(int v) => v * dpi / 96;

        int width = U(MinWidth);
        foreach (Forms.ToolStripItem item in Items)
        {
            if (item is not Forms.ToolStripMenuItem command || !command.Available) continue;
            int label = Forms.TextRenderer.MeasureText(command.Text, _font, Drawing.Size.Empty,
                Forms.TextFormatFlags.NoPadding).Width;
            string keys = command.ShortcutKeyDisplayString ?? "";
            int key = keys.Length == 0 ? 0 : Forms.TextRenderer.MeasureText(keys, _keyFont, Drawing.Size.Empty,
                Forms.TextFormatFlags.NoPadding).Width + U(KeyGap);
            width = Math.Max(width, label + key + U(TextIndent) * 2);
        }
        var work = Forms.Screen.FromPoint(Forms.Cursor.Position).WorkingArea;
        width = Math.Clamp(width, U(120), Math.Min(U(MaxWidth), work.Width - U(24)));

        foreach (Forms.ToolStripItem item in Items)
        {
            if (item is Forms.ToolStripSeparator)
            {
                item.AutoSize = false;
                item.Margin = Forms.Padding.Empty;
                item.Padding = Forms.Padding.Empty;
                item.Size = new Drawing.Size(width, U(RuleHeight));
            }
            else if (item is Forms.ToolStripMenuItem)
            {
                item.AutoSize = false;
                item.Margin = Forms.Padding.Empty;
                // the renderer owns the text box; the item only needs the row's height
                item.Padding = Forms.Padding.Empty;
                item.Size = new Drawing.Size(width, U(RowHeight));
            }
        }
        // The strip's own padding is set last: changing ShowImageMargin resets it to the image-column
        // default (8 px on the left), which would push every row off centre.
        // Vertical: the card's breathing room above the first and below the last row.
        // Horizontal: one border pixel — the 30-unit text indent is drawn by the renderer, not padded here.
        Padding = new Forms.Padding(U(1), U(EdgePad), U(1), U(EdgePad));
        int outer = width + U(2);
        int tall = Math.Max(U(60), work.Height - U(24));
        // Pin the size: with only MaximumSize set, the strip may still shrink below the rows we measured,
        // and then the shortcut column (drawn from the row's right edge) lands outside the card.
        MaximumSize = new Drawing.Size(outer, tall);
        MinimumSize = new Drawing.Size(outer, 0);
        _renderer.SetMetrics(U(TextIndent), U(KeyGap), U(CornerRadius));
        PerformLayout();
    }

    /// <summary>Rounded corners: the strip is a plain window, so its region is the card's shape.</summary>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        int r = CornerRadius * _dpi / 96;
        if (Handle == IntPtr.Zero || r <= 0) return;
        var region = CreateRoundRectRgn(0, 0, Width + 1, Height + 1, r * 2, r * 2);
        if (region != IntPtr.Zero) SetWindowRgn(Handle, region, true);   // the system owns the region from here
    }

    private static int DpiAtCursor()
    {
        try
        {
            var p = Forms.Cursor.Position;
            var monitor = MonitorFromPoint(new POINT { X = p.X, Y = p.Y }, 2 /* MONITOR_DEFAULTTONEAREST */);
            if (monitor != IntPtr.Zero && GetDpiForMonitor(monitor, 0 /* MDT_EFFECTIVE_DPI */, out uint x, out _) == 0)
                return (int)x;
        }
        catch (DllNotFoundException) { }        // Windows 7: no shcore
        catch (EntryPointNotFoundException) { }
        return 96;
    }

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT p, uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateRoundRectRgn(int x1, int y1, int x2, int y2, int w, int h);
    [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr h, IntPtr region, bool redraw);

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _font?.Dispose(); _keyFont?.Dispose(); _font = null; _keyFont = null; }
        base.Dispose(disposing);
    }
}

/// <summary>Paints the card: white surface, grey full-width hover band, hairline rules, dim shortcuts.</summary>
internal sealed class TrayMenuRenderer : Forms.ToolStripProfessionalRenderer
{
    internal static readonly Drawing.Color Surface = Drawing.Color.White;
    internal static readonly Drawing.Color Ink = Drawing.Color.FromArgb(31, 31, 31);
    internal static readonly Drawing.Color Dim = Drawing.Color.FromArgb(140, 140, 140);
    private static readonly Drawing.Color Band = Drawing.Color.FromArgb(242, 242, 242);
    private static readonly Drawing.Color BandPress = Drawing.Color.FromArgb(232, 232, 232);
    private static readonly Drawing.Color Rule = Drawing.Color.FromArgb(218, 220, 224);
    private static readonly Drawing.Color Edge = Drawing.Color.FromArgb(222, 223, 223);

    private Drawing.Font? _font, _keyFont;
    private int _indent, _keyGap, _radius;

    public TrayMenuRenderer() : base(new TrayMenuColors()) { RoundedEdges = false; }

    internal void SetFonts(Drawing.Font font, Drawing.Font keyFont)
    {
        _font = font; _keyFont = keyFont;
    }

    internal void SetMetrics(int indent, int keyGap, int radius)
    {
        _indent = indent; _keyGap = keyGap; _radius = radius;
    }

    private static bool HighContrast => Forms.SystemInformation.HighContrast;
    private static Drawing.Color SurfaceNow => HighContrast ? Drawing.SystemColors.Menu : Surface;
    private static Drawing.Color InkNow => HighContrast ? Drawing.SystemColors.MenuText : Ink;
    private static Drawing.Color DimNow => HighContrast ? Drawing.SystemColors.GrayText : Dim;
    private static Drawing.Color BandNow(bool pressed) =>
        HighContrast ? Drawing.SystemColors.Highlight : pressed ? BandPress : Band;
    private static Drawing.Color BandInk => HighContrast ? Drawing.SystemColors.HighlightText : Ink;

    protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e)
    {
        using var b = new Drawing.SolidBrush(SurfaceNow);
        e.Graphics.FillRectangle(b, e.AffectedBounds);
    }

    // the region already rounds the window; a hairline inside it keeps the card readable on white wallpaper
    protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
    {
        if (HighContrast)
        {
            using var hp = new Drawing.Pen(Drawing.SystemColors.WindowFrame);
            e.Graphics.DrawRectangle(hp, 0, 0, Math.Max(0, e.ToolStrip.Width - 1), Math.Max(0, e.ToolStrip.Height - 1));
            return;
        }
        var old = e.Graphics.SmoothingMode;
        e.Graphics.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int r = Math.Max(2, _radius * 2);
        var rect = new Drawing.Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        using var path = Rounded(rect, r);
        using var pen = new Drawing.Pen(Edge);
        e.Graphics.DrawPath(pen, path);
        e.Graphics.SmoothingMode = old;
    }

    protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e) { }

    // the hover band spans the whole row, edge to edge, square corners — like the system's own menus
    protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected && !e.Item.Pressed) return;
        using var b = new Drawing.SolidBrush(BandNow(e.Item.Pressed));
        e.Graphics.FillRectangle(b, new Drawing.Rectangle(0, 0, e.Item.Width, e.Item.Height));
    }

    // the rule runs the full width of the card, not an inset stub
    protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
    {
        using var p = new Drawing.Pen(HighContrast ? Drawing.SystemColors.GrayText : Rule);
        int y = e.Item.Height / 2;
        e.Graphics.DrawLine(p, 0, y, e.Item.Width, y);
    }

    /// <summary>Label on the left, shortcut flush right, both on the row's centre line.</summary>
    protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
    {
        if (e.Item is not Forms.ToolStripMenuItem command || _font == null || _keyFont == null)
        {
            e.TextColor = InkNow;
            base.OnRenderItemText(e);
            return;
        }
        var flags = Forms.TextFormatFlags.SingleLine | Forms.TextFormatFlags.VerticalCenter |
                    Forms.TextFormatFlags.EndEllipsis | Forms.TextFormatFlags.NoPadding |
                    Forms.TextFormatFlags.NoPrefix;
        var row = new Drawing.Rectangle(0, 0, e.Item.Width, e.Item.Height);
        var text = new Drawing.Rectangle(_indent, 0, Math.Max(0, e.Item.Width - _indent * 2), e.Item.Height);
        var ink = !command.Enabled ? DimNow : e.Item.Selected && HighContrast ? BandInk : InkNow;

        string keys = command.ShortcutKeyDisplayString ?? "";
        if (keys.Length > 0)
        {
            int kw = Forms.TextRenderer.MeasureText(e.Graphics, keys, _keyFont, Drawing.Size.Empty,
                Forms.TextFormatFlags.NoPadding).Width;
            var keyBox = new Drawing.Rectangle(Math.Max(text.Left, row.Right - _indent - kw), 0, kw, e.Item.Height);
            Forms.TextRenderer.DrawText(e.Graphics, keys, _keyFont, keyBox, DimNow,
                flags | Forms.TextFormatFlags.Right);
            text.Width = Math.Max(0, keyBox.Left - _keyGap - text.Left);
        }
        Forms.TextRenderer.DrawText(e.Graphics, command.Text, _font, text, ink, flags);
    }

    // no images in this menu; drawing nothing keeps the base renderer from washing anything out
    protected override void OnRenderItemImage(Forms.ToolStripItemImageRenderEventArgs e) { }

    protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = InkNow;
        base.OnRenderArrow(e);
    }

    private static Drawing.Drawing2D.GraphicsPath Rounded(Drawing.Rectangle r, int diameter)
    {
        var p = new Drawing.Drawing2D.GraphicsPath();
        int d = Math.Min(diameter, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

/// <summary>Every gradient the base renderer could paint is the same flat white.</summary>
internal sealed class TrayMenuColors : Forms.ProfessionalColorTable
{
    private static Drawing.Color Panel => Forms.SystemInformation.HighContrast ? Drawing.SystemColors.Menu : Drawing.Color.White;
    private static Drawing.Color Line => Forms.SystemInformation.HighContrast ? Drawing.SystemColors.WindowFrame : Drawing.Color.FromArgb(222, 223, 223);

    public override Drawing.Color ToolStripGradientBegin => Panel;
    public override Drawing.Color ToolStripGradientMiddle => Panel;
    public override Drawing.Color ToolStripGradientEnd => Panel;
    public override Drawing.Color ToolStripBorder => Line;
    public override Drawing.Color ImageMarginGradientBegin => Panel;
    public override Drawing.Color ImageMarginGradientMiddle => Panel;
    public override Drawing.Color ImageMarginGradientEnd => Panel;
    public override Drawing.Color MenuItemPressedGradientBegin => Panel;
    public override Drawing.Color MenuItemPressedGradientMiddle => Panel;
    public override Drawing.Color MenuItemPressedGradientEnd => Panel;
    public override Drawing.Color MenuItemSelectedGradientBegin => Panel;
    public override Drawing.Color MenuItemSelectedGradientEnd => Panel;
    public override Drawing.Color MenuBorder => Line;
    public override Drawing.Color MenuItemBorder => Drawing.Color.Transparent;
    public override Drawing.Color SeparatorDark => Forms.SystemInformation.HighContrast ? Drawing.SystemColors.GrayText : Drawing.Color.FromArgb(218, 220, 224);
    public override Drawing.Color SeparatorLight => Drawing.Color.Transparent;
}