using GLGOffice.Invoices.Presentation;
using System.Drawing.Drawing2D;

namespace GLGOffice.Invoices.Forms;
internal static class Icons
{
    // Replace individual keys with 16x16 PNGs in Icons beside the executable.
    public static Image Get(object key)
    {
        if(key is Command.DuplicateRows)key="SaveAs";
        var path = Path.Combine(AppContext.BaseDirectory, "Icons", key + ".png");
        if (File.Exists(path))
        {
            using var image = Image.FromFile(path);
            return new Bitmap(image);
        }

        string symbol = key switch
        {
            Command.New => "＋",
            Command.Open => "↗",
            Command.Save => "▣",
            Command.SaveAs => "✎",
            Command.Profile => "♙",
            Command.Print => "▤",
            Command.Preview => "◉",
            Command.Source => "▥",
            Command.Refresh => "↻",
            Command.Folder => "▰",
            Command.Serial => "#",
            Command.Add => "+",
            Command.Pick => "⌕",
            Command.Top => "⇈",
            Command.Up => "↑",
            Command.Down => "↓",
            Command.Bottom => "⇊",
            Command.Delete => "×",
            Command.Asc => "▲",
            Command.Desc => "▼",
            "OK" => "✓",
            "File" => "◆",
            "Items" => "≡",
            "Bank" => "₾",
            _ => "•"
        };
        var b = new Bitmap(16, 16);
        using var g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color color = key switch
        {
            Command.Delete => Color.Firebrick,
            Command.Add or Command.New or Command.Refresh or "OK" => Color.SeaGreen,
            Command.Source or Command.Folder or Command.Open => Color.DarkGoldenrod,
            _ => Color.FromArgb(41, 89, 145)};
        using var brush = new SolidBrush(color);
        g.FillRoundedRectangle(brush, new RectangleF(0, 0, 15, 15), new SizeF(3, 3));
        using var font = new Font("Segoe UI Symbol", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        TextRenderer.DrawText(g, symbol, font, new Rectangle(0, 0, 16, 16), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        return b;
    }
}
