using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Display wrapper for an opportunity card / row (Opportunities page, application detail side card).</summary>
public sealed class OpportunityCardItem(OpportunityResponse o, PeriodResponse? period)
{
    public OpportunityResponse O { get; } = o;
    public Guid Id => O.Id;
    public string Title => O.Title;
    public string Organization => O.Organization;
    public string Location => O.Location;
    public string Field => O.Field;
    public string Description => string.IsNullOrWhiteSpace(O.Description) ? "Đơn vị chưa cung cấp mô tả." : O.Description;
    public string FieldGlyph => Ui.FieldGlyph(O.Field);
    public Brush Mark => Ui.HashGradient(O.Organization);
    public string Initials => Ui.Initials(O.Organization);
    public StatusMeta StatusMeta => Ui.Of(O.Status);
    public string AccessibleName => $"{O.Title} — {O.Organization}";

    public string SlotHex => OppUi.SlotHex(O);
    public Brush SlotBrush => Ui.Brush(SlotHex);
    public Brush SlotGlow => OppUi.Glow(SlotHex);
    public Brush SlotBar => OppUi.SlotBar(O);
    public double Fill => O.Quota > 0 ? Math.Clamp(O.AcceptedCount / (double)O.Quota, 0, 1) : 0;
    public string AcceptedText => $"Đã nhận {O.AcceptedCount}/{O.Quota}";
    public string SlotText => O.RemainingSlots > 0 ? $"Còn {O.RemainingSlots} chỗ" : "Hết chỗ";
    public string SlotRatioText => $"Còn {O.RemainingSlots}/{O.Quota} chỗ";

    public bool HasDeadline => period is not null;
    public bool DeadlinePassed => period is not null && period.ApplicationDeadlineUtc < DateTimeOffset.UtcNow;
    public string DeadlineText => period is null ? ""
        : DeadlinePassed ? $"Hết hạn {Ui.Date(period.ApplicationDeadlineUtc)}"
        : $"Hạn nộp {Ui.Date(period.ApplicationDeadlineUtc)} · {Ui.Relative(period.ApplicationDeadlineUtc)}";
    public Brush DeadlineBrush => DeadlinePassed ? Ui.Brush(Ui.Muted) : Ui.Brush("#B45309");

    public ICommand OpenCommand => new RelayCommand(() => AppServices.Nav.Navigate(new OpportunityDetailViewModel(O.Id)));
}

/// <summary>A filter chip (RadioButton with the Chip style). Bind IsChecked TwoWay to <see cref="IsSelected"/>.</summary>
public sealed class ChoiceChip(string key, string label, Action<string> select, string? glyph = null) : ObservableObject
{
    private bool _isSelected;
    private int? _count;

    public string Key { get; } = key;
    public string Label { get; } = label;
    public string? Glyph { get; } = glyph;
    public bool HasGlyph => !string.IsNullOrEmpty(Glyph);
    public int? Count { get => _count; set { Set(ref _count, value); OnPropertyChanged(nameof(HasCount)); } }
    public bool HasCount => Count is not null;
    public string AccessibleName => Count is null ? Label : $"{Label} ({Count})";

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (!Set(ref _isSelected, value)) return;
            if (value) select(Key);
        }
    }

    /// <summary>Update without firing the selection callback.</summary>
    public void Sync(string selectedKey)
    {
        _isSelected = selectedKey == Key;
        OnPropertyChanged(nameof(IsSelected));
    }
}

/// <summary>Simple page number button for pagers.</summary>
public sealed record PageButton(int Number, bool IsCurrent, ICommand Command)
{
    public string Label => Number.ToString();
    public string AccessibleName => $"Trang {Number}";
}

public static class OppUi
{
    public static string SlotHex(OpportunityResponse o)
    {
        var r = o.Quota > 0 ? o.RemainingSlots / (double)o.Quota : 0;
        return r <= 0 ? Ui.Red : r < 0.34 ? Ui.Amber : Ui.Green;
    }

    public static Brush SlotBar(OpportunityResponse o)
    {
        var hex = SlotHex(o);
        var c = (Color)ColorConverter.ConvertFromString(hex);
        var g = new LinearGradientBrush(Color.FromArgb(0x99, c.R, c.G, c.B), c, 0);
        g.Freeze();
        return g;
    }

    /// <summary>Soft radial glow in the top-right corner of a card.</summary>
    public static Brush Glow(string hex, double alpha = 0.16)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        var g = new RadialGradientBrush
        {
            Center = new System.Windows.Point(0.95, 0.0),
            GradientOrigin = new System.Windows.Point(0.95, 0.0),
            RadiusX = 0.55,
            RadiusY = 0.5,
        };
        g.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(alpha * 255), c.R, c.G, c.B), 0));
        g.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
        g.Freeze();
        return g;
    }

    /// <summary>Numbered page buttons around the current page (at most 7).</summary>
    public static IReadOnlyList<PageButton> Pages(int page, int total, Action<int> go)
    {
        if (total <= 1) return [];
        var start = Math.Max(1, Math.Min(page - 3, total - 6));
        var end = Math.Min(total, start + 6);
        var list = new List<PageButton>();
        for (var i = start; i <= end; i++)
        {
            var n = i;
            list.Add(new PageButton(n, n == page, new RelayCommand(() => go(n))));
        }
        return list;
    }

    /// <summary>Requirements text split into bullet lines (newline, ';' or '•').</summary>
    public static IReadOnlyList<string> SplitLines(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : text.Split(['\n', ';', '•'], StringSplitOptions.None)
                .Select(s => s.Trim().TrimStart('-', '*', ' ').Trim())
                .Where(s => s.Length > 0)
                .ToList();
}
