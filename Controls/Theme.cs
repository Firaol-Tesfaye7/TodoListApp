using System.Drawing.Drawing2D;

namespace TodoListApp.Controls;

/// <summary>Central place for colours, fonts and drawing helpers so the whole UI looks consistent.</summary>
internal static class Theme
{
    // Blue / white / light-gray palette
    public static readonly Color Primary = Color.FromArgb(37, 99, 235);
    public static readonly Color PrimaryHover = Color.FromArgb(29, 78, 216);
    public static readonly Color PrimaryLight = Color.FromArgb(219, 234, 254);
    public static readonly Color Sidebar = Color.FromArgb(30, 58, 138);
    public static readonly Color SidebarHover = Color.FromArgb(37, 72, 165);
    public static readonly Color SidebarActive = Color.FromArgb(59, 100, 210);
    public static readonly Color Background = Color.FromArgb(241, 245, 249);
    public static readonly Color Surface = Color.White;
    public static readonly Color Border = Color.FromArgb(226, 232, 240);
    public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
    public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    public static readonly Color Success = Color.FromArgb(22, 163, 74);
    public static readonly Color SuccessLight = Color.FromArgb(220, 252, 231);
    public static readonly Color Warning = Color.FromArgb(180, 83, 9);
    public static readonly Color WarningLight = Color.FromArgb(254, 243, 199);
    public static readonly Color Danger = Color.FromArgb(220, 38, 38);
    public static readonly Color DangerLight = Color.FromArgb(254, 226, 226);

    private const string FontFamily = "Segoe UI";
    private static readonly Dictionary<(float, FontStyle), Font> FontCache = new();

    /// <summary>Returns a cached font (these live for the whole application).</summary>
    public static Font Font(float size, FontStyle style = FontStyle.Regular)
    {
        if (!FontCache.TryGetValue((size, style), out var font))
        {
            font = new Font(FontFamily, size, style, GraphicsUnit.Point);
            FontCache[(size, style)] = font;
        }
        return font;
    }

    private static float? _scale;

    /// <summary>Scales a pixel value to the system DPI. Needed for controls created after the form was scaled.</summary>
    public static int S(int pixels)
    {
        if (_scale == null)
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            _scale = g.DpiX / 96f;
        }
        return (int)Math.Round(pixels * _scale.Value);
    }

    public static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(1, radius * 2);
        d = Math.Min(d, Math.Min(r.Width, r.Height));
        if (d <= 1) { path.AddRectangle(r); return path; }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Color PriorityColor(Models.TaskPriority p) => p switch
    {
        Models.TaskPriority.High => Danger,
        Models.TaskPriority.Medium => Warning,
        _ => Success
    };

    public static Color PriorityBack(Models.TaskPriority p) => p switch
    {
        Models.TaskPriority.High => DangerLight,
        Models.TaskPriority.Medium => WarningLight,
        _ => SuccessLight
    };

    /// <summary>Formats a due date the way it is shown in lists, e.g. "Sat, 19 Dec 2026".</summary>
    public static string FormatDate(DateTime date) => date.ToString("ddd, d MMM yyyy");
}

/// <summary>A FlowLayoutPanel / Panel that paints without flicker.</summary>
internal class BufferedPanel : Panel
{
    public BufferedPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }
}
