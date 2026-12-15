using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Port of web/src/pages/Periods.tsx: period cards with timeline progress; coordinator creates/edits/opens/closes/archives/extends.</summary>
public sealed class PeriodsViewModel : PageViewModel
{
    private List<PeriodResponse> _all = [];
    private string _filter = "all";

    public override Section Section => Section.Periods;
    public override string Title => "Kỳ thực tập";

    public bool CanManage => IsCoordinator;
    public ObservableCollection<FilterChip> Chips { get; } = [];
    public ObservableCollection<Card> Items { get; } = [];
    public bool IsEmpty => !IsLoading && !HasError && Items.Count == 0;
    public string EmptyText => CanManage ? "Tạo kỳ đầu tiên để bắt đầu đăng vị trí và nhận hồ sơ." : "Các kỳ thực tập sẽ xuất hiện tại đây.";

    public ICommand CreateCommand => new AsyncCommand(async () =>
    {
        if (await AppServices.Dialogs.ShowAsync(new PeriodFormDialogViewModel(null))) await LoadAsync();
    });

    public string Filter
    {
        get => _filter;
        set
        {
            if (!Set(ref _filter, value)) return;
            foreach (var c in Chips) c.Refresh();
            Apply();
        }
    }

    protected override async Task OnLoadAsync()
    {
        _all = (await Api.GetPeriodsAsync()).OrderByDescending(p => p.StartDateUtc).ToList();
        Chips.Clear();
        Chips.Add(new FilterChip(this, "all", "Tất cả", null, _all.Count));
        foreach (var s in Enum.GetValues<PeriodStatus>())
            Chips.Add(new FilterChip(this, s.ToString(), Ui.Of(s).Label, Ui.Of(s).Glyph, _all.Count(p => p.Status == s)));
        Apply();
    }

    private void Apply()
    {
        Items.Clear();
        foreach (var p in _all.Where(p => _filter == "all" || p.Status.ToString() == _filter)) Items.Add(new Card(this, p));
        OnPropertyChanged(nameof(IsEmpty));
    }

    internal async Task Transition(PeriodResponse p, string kind)
    {
        var (title, text, label, okText) = kind switch
        {
            "open" => ($"Mở {p.Name}?", "Sinh viên sẽ có thể xem vị trí và nộp hồ sơ cho kỳ này.", "Mở kỳ", "Đã mở kỳ thực tập"),
            "close" => ($"Đóng {p.Name}?", "Sinh viên sẽ không thể nộp hồ sơ mới cho kỳ này nữa.", "Đóng kỳ", "Đã đóng kỳ thực tập"),
            _ => ($"Lưu trữ {p.Name}?", "Kỳ đã lưu trữ chỉ còn để tra cứu, không thể chỉnh sửa.", "Lưu trữ", "Đã lưu trữ kỳ thực tập"),
        };
        var (ok, _) = await AppServices.Dialogs.ConfirmAsync(title, text, label, danger: kind != "open");
        if (!ok) return;
        var done = await RunAsync(() => kind switch
        {
            "open" => Api.OpenPeriodAsync(p.Id),
            "close" => Api.ClosePeriodAsync(p.Id),
            _ => Api.ArchivePeriodAsync(p.Id),
        }, okText);
        if (!done) return;
        if (kind == "open") AppServices.Celebrate();
        await LoadAsync();
    }

    internal async Task Edit(PeriodResponse p)
    {
        if (await AppServices.Dialogs.ShowAsync(new PeriodFormDialogViewModel(p))) await LoadAsync();
    }

    internal async Task Extend(PeriodResponse p)
    {
        if (await AppServices.Dialogs.ShowAsync(new PeriodExtendDialogViewModel(p))) await LoadAsync();
    }

    public sealed class FilterChip(PeriodsViewModel owner, string key, string label, string? glyph, int count) : ObservableObject
    {
        public string Label { get; } = label;
        public string? Glyph { get; } = glyph;
        public bool HasGlyph => Glyph is not null;
        public int Count { get; } = count;
        public bool IsChecked { get => owner.Filter == key; set { if (value) owner.Filter = key; } }
        public void Refresh() => OnPropertyChanged(nameof(IsChecked));
    }

    public sealed class Card(PeriodsViewModel owner, PeriodResponse p)
    {
        public PeriodResponse P { get; } = p;
        public string Name => P.Name;
        public StatusMeta StatusMeta => Ui.Of(P.Status);
        public string Created => $"Tạo {Ui.Relative(P.CreatedAtUtc)}";
        public int MaxApps => P.MaxApplicationsPerStudent;
        public string Start => Ui.Date(P.StartDateUtc);
        public string End => Ui.Date(P.EndDateUtc);
        public string Deadline => Ui.Date(P.ApplicationDeadlineUtc);
        public string DeadlineFull => Ui.DateTime(P.ApplicationDeadlineUtc);
        public bool DeadlinePassed => P.ApplicationDeadlineUtc <= DateTimeOffset.UtcNow;
        public bool DeadlineAccent => !DeadlinePassed && P.Status == PeriodStatus.Open;
        public Brush DeadlineBorder => DeadlineAccent ? Ui.Brush(Ui.Amber, 0.45) : Ui.Brush("#17FFFFFF");
        public Brush DeadlineBrush => DeadlineAccent ? Ui.Brush(Ui.Amber) : Ui.Brush("#F4F5FF");
        public double Progress => Ui.PeriodProgress(P);
        public string ProgressText
        {
            get
            {
                var s = Progress <= 0 ? "Chưa bắt đầu" : Progress >= 1 ? "Đã kết thúc" : "Đang diễn ra";
                if (DeadlineAccent)
                    s += $" · còn {Math.Max(0, (int)Math.Ceiling((P.ApplicationDeadlineUtc - DateTimeOffset.UtcNow).TotalDays))} ngày để nộp hồ sơ";
                return s;
            }
        }
        public Brush BarBrush => P.Status == PeriodStatus.Open
            ? (Brush)System.Windows.Application.Current.FindResource("MintBrush")
            : (Brush)System.Windows.Application.Current.FindResource("GradBrush");

        /// <summary>Soft glow in the card's top-right corner, tinted with the status colour.</summary>
        public Brush Glow
        {
            get
            {
                var c = ((SolidColorBrush)StatusMeta.Color).Color;
                var g = new RadialGradientBrush
                {
                    Center = new System.Windows.Point(1, 0),
                    GradientOrigin = new System.Windows.Point(1, 0),
                    RadiusX = 0.9,
                    RadiusY = 1.1,
                };
                g.GradientStops.Add(new GradientStop(Color.FromArgb(0x30, c.R, c.G, c.B), 0));
                g.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
                g.Freeze();
                return g;
            }
        }

        public bool ShowActions => owner.CanManage && P.Status != PeriodStatus.Archived;
        public bool IsDraft => P.Status == PeriodStatus.Draft;
        public bool IsOpen => P.Status == PeriodStatus.Open;
        public bool IsClosed => P.Status == PeriodStatus.Closed;

        public ICommand EditCommand => new AsyncCommand(() => owner.Edit(P));
        public ICommand OpenCommand => new AsyncCommand(() => owner.Transition(P, "open"));
        public ICommand CloseCommand => new AsyncCommand(() => owner.Transition(P, "close"));
        public ICommand ArchiveCommand => new AsyncCommand(() => owner.Transition(P, "archive"));
        public ICommand ExtendCommand => new AsyncCommand(() => owner.Extend(P));
    }
}
