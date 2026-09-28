using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace VRCMetrics.Gui.Theming;

/// <summary>
/// Draws a small flat, accent-colored monogram icon at runtime instead of
/// shipping/depending on a designed .ico asset.
/// </summary>
internal static class TrayIconFactory
{
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    internal static Icon CreateMonogramIcon(Color accent)
    {
        const int size = 32;
        using var bitmap = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var accentBrush = new SolidBrush(accent);
            using var path = RoundedRect(new Rectangle(1, 1, size - 2, size - 2), radius: 7);
            g.FillPath(accentBrush, path);

            using var font = new Font("Segoe UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var textBrush = new SolidBrush(Color.White);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("V", font, textBrush, new RectangleF(0, 0, size, size), format);
        }

        var hIcon = bitmap.GetHicon();
        return Icon.FromHandle(hIcon);
    }

    /// <summary>
    /// Icon.FromHandle does not take ownership of the native HICON; release
    /// it explicitly once the icon is no longer needed (app exit).
    /// </summary>
    internal static void Destroy(Icon icon)
    {
        var handle = icon.Handle;
        icon.Dispose();
        DestroyIcon(handle);
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
