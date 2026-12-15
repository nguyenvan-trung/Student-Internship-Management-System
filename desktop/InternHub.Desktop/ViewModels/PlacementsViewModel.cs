using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Port of web/src/pages/Placements.tsx: student cards with a mini progress flow, coordinator table.</summary>
public sealed class PlacementsViewModel : PageViewModel
{
    public static readonly PlacementStatus[] Flow =
        [PlacementStatus.PendingConfirmation, PlacementStatus.InProgress, PlacementStatus.AwaitingEvaluation, PlacementStatus.Completed];

    private List<Row> _all = [];
    private string _filter = "all";

    public override Section Section => Section.Placements;
    public override string Title => "Đợt thực tập";

    public bool StudentMode => IsStudent;
    public bool CoordinatorMode => !IsStudent;
    public string Subtitle => IsStudent
        ? "Theo dõi nơi thực tập, ghi nhật ký tiến độ và xem kết quả đánh giá của bạn."
        : "Phân công người hướng dẫn, theo dõi nhật ký và chốt kết quả cho từng sinh viên.";

    public ObservableCollection<FilterChip> Chips { get; } = [];
    public ObservableCollection<Row> Items { get; } = [];

    public bool IsEmpty => !IsLoading && !HasError && Items.Count == 0;
    public bool HasItems => Items.Count > 0;
    public bool ShowTable => !IsStudent && Items.Count > 0;
    public string EmptyTitle => _filter == "all" ? "Chưa có đợt thực tập nào" : "Không có đợt thực tập ở trạng thái này";
    public string EmptyText => IsStudent
        ? "Khi hồ sơ ứng tuyển được nhận, đợt thực tập sẽ xuất hiện ở đây để bạn xác nhận."
        : "Đợt thực tập được tạo tự động khi một hồ sơ ứng tuyển được duyệt nhận.";

    public ICommand FindOpportunitiesCommand => new RelayCommand(() => AppServices.Nav.Navigate(new OpportunitiesViewModel(), root: true));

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
        var page = await Api.GetPlacementsAsync(null, null, 1, 200);
        var periods = (await Api.GetPeriodsAsync()).ToDictionary(p => p.Id);
        var opps = new Dictionary<Guid, OpportunityResponse>();
        foreach (var id in page.Items.Select(p => p.OpportunityId).Distinct())
        {
            try { opps[id] = await Api.GetOpportunityAsync(id); }
            catch (ApiException) { /* opportunity not visible: show placeholder */ }
        }
        _all = page.Items.Select(p => new Row(p, opps.GetValueOrDefault(p.OpportunityId), periods.GetValueOrDefault(p.PeriodId))).ToList();

        Chips.Clear();
        Chips.Add(new FilterChip(this, "all", "Tất cả", _all.Count));
        foreach (var s in new[] { PlacementStatus.PendingConfirmation, PlacementStatus.InProgress, PlacementStatus.AwaitingEvaluation, PlacementStatus.Completed, PlacementStatus.Cancelled })
            Chips.Add(new FilterChip(this, s.ToString(), Ui.Of(s).Label, _all.Count(r => r.P.Status == s)));
        Apply();
    }

    private void Apply()
    {
        Items.Clear();
        foreach (var r in _all.Where(r => _filter == "all" || r.P.Status.ToString() == _filter)) Items.Add(r);
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(ShowTable));
        OnPropertyChanged(nameof(EmptyTitle));
    }

    public sealed class FilterChip(PlacementsViewModel owner, string key, string label, int count) : ObservableObject
    {
        public string Label { get; } = label;
        public int Count { get; } = count;
        public bool IsChecked { get => owner.Filter == key; set { if (value) owner.Filter = key; } }
        public void Refresh() => OnPropertyChanged(nameof(IsChecked));
    }

    public sealed class Row
    {
        public Row(PlacementResponse p, OpportunityResponse? opp, PeriodResponse? period)
        {
            P = p;
            Opp = opp;
            Period = period;
            var idx = Array.IndexOf(Flow, p.Status);
            Steps = Flow.Select((s, i) => new FlowStep(Ui.Of(s).Label, !Cancelled && i <= idx, i == idx && !Cancelled, i * 0.12 + 0.2)).ToList();
        }

        public PlacementResponse P { get; }
        public OpportunityResponse? Opp { get; }
        public PeriodResponse? Period { get; }

        public string ShortId => "#" + Ui.ShortId(P.Id);
        public string Student => "SV-" + Ui.ShortId(P.StudentId);
        public string OppTitle => Opp?.Title ?? (Opp is null ? "Vị trí thực tập" : "");
        public string TableTitle => Opp?.Title ?? "Vị trí không xác định";
        public string Organization => Opp?.Organization ?? "—";
        public string OrgLocation => $"{Opp?.Organization ?? "—"} · {Opp?.Location ?? ""}";
        public Brush Mark => Ui.HashGradient(Opp?.Organization ?? "?");
        public string MarkGlyph => Opp is null ? "" : Ui.FieldGlyph(Opp.Field);
        public StatusMeta StatusMeta => Ui.Of(P.Status);
        public bool Cancelled => P.Status == PlacementStatus.Cancelled;
        public bool ShowCancelReason => Cancelled && !string.IsNullOrWhiteSpace(P.CancelReason);
        public string CancelReason => $"Lý do hủy: {P.CancelReason}";
        public string? Supervisor => P.SupervisorName;
        public bool HasSupervisor => !string.IsNullOrWhiteSpace(P.SupervisorName);
        public string SupervisorLine => HasSupervisor ? $"Hướng dẫn: {P.SupervisorName}" : "Chưa có người hướng dẫn";
        public string CtaText => P.Status == PlacementStatus.PendingConfirmation ? "Xác nhận ngay" : "Xem chi tiết";
        public IReadOnlyList<FlowStep> Steps { get; }

        public bool ShowPeriod => Period is not null && !Cancelled;
        public double Progress => Ui.PeriodProgress(Period);
        public string PeriodName => Period?.Name ?? "";
        public string PeriodStart => Ui.Date(Period?.StartDateUtc);
        public string PeriodEnd => Ui.Date(Period?.EndDateUtc);

        private DateTimeOffset Updated => P.CompletedAtUtc ?? P.ConfirmedAtUtc ?? P.CreatedAtUtc;
        public string UpdatedRelative => Ui.Relative(Updated);
        public string UpdatedDate => Ui.Date(Updated);
        public string AutomationName => $"Mở đợt thực tập {Ui.ShortId(P.Id)}";

        public ICommand OpenCommand => new RelayCommand(() => AppServices.Nav.Navigate(new PlacementDetailViewModel(P.Id)));
    }

    public sealed record FlowStep(string Label, bool On, bool Current, double Delay)
    {
        public Brush Fill => On ? (Brush)System.Windows.Application.Current.FindResource("GradBrush") : Ui.Brush("#14000000");
        public Brush LabelBrush => Current ? Ui.Brush("#0A0A0A") : Ui.Brush(Ui.Muted);
        public System.Windows.FontWeight Weight => Current ? System.Windows.FontWeights.Bold : System.Windows.FontWeights.Normal;
    }
}
