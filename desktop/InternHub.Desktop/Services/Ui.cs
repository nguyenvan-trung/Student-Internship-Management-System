using System.Globalization;
using System.Windows.Media;
using InternHub.Desktop.Models;

namespace InternHub.Desktop.Services;

/// <summary>Label + colour + Segoe Fluent glyph for a status. Rendered by the StatusMeta DataTemplate (App.xaml) as a badge.</summary>
public sealed record StatusMeta(string Label, Brush Color, Brush Tint, Brush Stroke, string Glyph);

/// <summary>UI helpers shared by view models: colours, status metadata, formatting.</summary>
public static class Ui
{
    private static readonly Dictionary<string, SolidColorBrush> Cache = [];

    public static SolidColorBrush Brush(string hex)
    {
        if (Cache.TryGetValue(hex, out var b)) return b;
        b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return Cache[hex] = b;
    }

    public static SolidColorBrush Brush(string hex, double alpha)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        var b = new SolidColorBrush(Color.FromArgb((byte)(alpha * 255), c.R, c.G, c.B));
        b.Freeze();
        return b;
    }

    public static LinearGradientBrush Gradient(string a, string b)
    {
        var g = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a), (Color)ColorConverter.ConvertFromString(b), 45);
        g.Freeze();
        return g;
    }

    public const string Primary = "#18181B", Cyan = "#0891B2", Pink = "#3F3F46", Green = "#059669",
        Amber = "#D97706", Red = "#E11D48", Blue = "#2563EB", Dim = "#52525B", Muted = "#A1A1AA";

    private static StatusMeta Meta(string label, string hex, string glyph) =>
        new(label, Brush(hex), Brush(hex, 0.13), Brush(hex, 0.32), glyph);

    // Glyphs: Segoe Fluent Icons / MDL2 code points.
    public static StatusMeta Of(ApplicationStatus s) => s switch
    {
        ApplicationStatus.Draft => Meta("Nháp", Dim, ""),
        ApplicationStatus.Submitted => Meta("Đã nộp", Blue, ""),
        ApplicationStatus.UnderReview => Meta("Đang xét", Amber, ""),
        ApplicationStatus.Accepted => Meta("Được nhận", Green, ""),
        ApplicationStatus.Rejected => Meta("Từ chối", Red, ""),
        _ => Meta("Đã rút", Muted, ""),
    };

    public static StatusMeta Of(PlacementStatus s) => s switch
    {
        PlacementStatus.PendingConfirmation => Meta("Chờ xác nhận", Amber, ""),
        PlacementStatus.InProgress => Meta("Đang thực tập", Cyan, ""),
        PlacementStatus.AwaitingEvaluation => Meta("Chờ đánh giá", Pink, ""),
        PlacementStatus.Completed => Meta("Hoàn tất", Green, ""),
        _ => Meta("Đã hủy", Red, ""),
    };

    public static StatusMeta Of(PeriodStatus s) => s switch
    {
        PeriodStatus.Draft => Meta("Nháp", Dim, ""),
        PeriodStatus.Open => Meta("Đang mở", Green, ""),
        PeriodStatus.Closed => Meta("Đã đóng", Amber, ""),
        _ => Meta("Lưu trữ", Muted, ""),
    };

    public static StatusMeta Of(OpportunityStatus s) => s switch
    {
        OpportunityStatus.Draft => Meta("Nháp", Dim, ""),
        OpportunityStatus.Published => Meta("Đang tuyển", Green, ""),
        _ => Meta("Đã đóng", Red, ""),
    };

    public static StatusMeta Of(UserRole r) => r switch
    {
        UserRole.Student => Meta("Sinh viên", "#52525B", ""),
        UserRole.InternshipCoordinator => Meta("Cán bộ điều phối", Primary, ""),
        UserRole.SystemAdministrator => Meta("Quản trị viên", "#3F3F46", ""),
        _ => Meta("Người hướng dẫn", Green, ""),
    };

    public static StatusMeta Outcome(EvaluationOutcome o) =>
        o == EvaluationOutcome.Pass ? Meta("Đạt", Green, "") : Meta("Không đạt", Red, "");

    public static StatusMeta Pill(string label, string hex, string glyph) => Meta(label, hex, glyph);

    public static (string A, string B) RoleGradient(UserRole r) => r switch
    {
        UserRole.Student => ("#71717A", "#3F3F46"),
        UserRole.InternshipCoordinator => ("#18181B", "#52525B"),
        UserRole.SystemAdministrator => ("#3F3F46", "#A1A1AA"),
        _ => ("#52525B", "#09090B"),
    };

    private static readonly (string, string)[] Palettes =
    [
        ("#18181B", "#71717A"), ("#52525B", "#18181B"), ("#27272A", "#A1A1AA"), ("#3F3F46", "#09090B"),
        ("#71717A", "#27272A"), ("#09090B", "#52525B"), ("#52525B", "#A1A1AA"),
    ];

    /// <summary>Deterministic gradient for a name (company marks, avatars).</summary>
    public static LinearGradientBrush HashGradient(string s)
    {
        var h = 0;
        foreach (var ch in s) h = unchecked(h * 31 + ch);
        var (a, b) = Palettes[Math.Abs(h % Palettes.Length)];
        return Gradient(a, b);
    }

    public static string FieldGlyph(string field)
    {
        var f = field.ToLowerInvariant();
        if (f.Contains("mobile")) return "";
        if (f.Contains("data")) return "";
        if (f.Contains("ai") || f.Contains("ml")) return "";
        if (f.Contains("design")) return "";
        if (f.Contains("cloud") || f.Contains("devops")) return "";
        if (f.Contains("security")) return "";
        if (f.Contains("quality") || f.Contains("qa")) return "";
        return "";
    }

    // ------------------------------------------------------------ formatting

    public static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public static string Date(DateTimeOffset? d) => d is null ? "—" : d.Value.ToLocalTime().ToString("dd/MM/yyyy");
    public static string Date(DateOnly d) => d.ToString("dd/MM/yyyy");
    public static string DateTime(DateTimeOffset? d) => d is null ? "—" : d.Value.ToLocalTime().ToString("HH:mm · dd/MM/yyyy");

    private static readonly string[] Weekdays = ["CN", "T2", "T3", "T4", "T5", "T6", "T7"];
    public static string Weekday(DateOnly d) => Weekdays[(int)d.DayOfWeek];

    public static string Relative(DateTimeOffset? d)
    {
        if (d is null) return "";
        var diff = d.Value - DateTimeOffset.Now;
        var abs = diff.Duration();
        if (abs.TotalMinutes < 1) return "vừa xong";
        var v = abs.TotalMinutes < 60 ? $"{(int)abs.TotalMinutes} phút"
            : abs.TotalHours < 24 ? $"{(int)abs.TotalHours} giờ"
            : abs.TotalDays < 30 ? $"{(int)abs.TotalDays} ngày"
            : $"{(int)(abs.TotalDays / 30)} tháng";
        return diff > TimeSpan.Zero ? $"còn {v}" : $"{v} trước";
    }

    public static string ShortId(Guid id) => id.ToString("N")[..6].ToUpperInvariant();

    public static string Initials(string name)
    {
        var parts = System.Text.RegularExpressions.Regex.Replace(name, @"\(.*\)", "").Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "?";
        return (parts[0][..1] + (parts.Length > 1 ? parts[^1][..1] : "")).ToUpperInvariant();
    }

    public static string FirstName(string name)
    {
        var parts = System.Text.RegularExpressions.Regex.Replace(name, @"\(.*\)", "").Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? name : parts[^1];
    }

    public static string Greeting()
    {
        var h = System.DateTime.Now.Hour;
        return h < 11 ? "Chào buổi sáng" : h < 14 ? "Chào buổi trưa" : h < 18 ? "Chào buổi chiều" : "Chào buổi tối";
    }

    public static double PeriodProgress(PeriodResponse? p)
    {
        if (p is null) return 0;
        var total = (p.EndDateUtc - p.StartDateUtc).TotalSeconds;
        if (total <= 0) return 0;
        return Math.Clamp((DateTimeOffset.UtcNow - p.StartDateUtc).TotalSeconds / total, 0, 1);
    }

    public static string Number(decimal v) => v % 1 == 0 ? v.ToString("0", Vi) : v.ToString("0.##", Vi);
}
