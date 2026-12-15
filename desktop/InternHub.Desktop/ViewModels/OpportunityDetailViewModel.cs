using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

public sealed record OppStat(string Label, int Value, string Glyph, Brush Color, Brush ValueBrush, double Delay);
public sealed record OppInfoRow(string Glyph, string Label, string Value, string? Sub = null)
{
    public bool HasSub => !string.IsNullOrEmpty(Sub);
}
public sealed record OppCountdownPart(string Value, string Label);

/// <summary>Row in the coordinator's applicant list on an opportunity.</summary>
public sealed class OppApplicantRow(ApplicationResponse a)
{
    public string Code => "#" + Ui.ShortId(a.Id);
    public string Student => "Sinh viên " + Ui.ShortId(a.StudentId);
    public string When => Ui.Relative(a.SubmittedAtUtc ?? a.CreatedAtUtc);
    public StatusMeta StatusMeta => Ui.Of(a.Status);
    public string AccessibleName => $"Hồ sơ {Code} — {StatusMeta.Label}";
    public ICommand OpenCommand => new RelayCommand(() => AppServices.Nav.Navigate(new ApplicationDetailViewModel(a.Id)));
}

public sealed class OpportunityDetailViewModel(Guid id) : PageViewModel
{
    private OpportunityResponse? _o;
    private PeriodResponse? _period;
    private IReadOnlyList<ApplicationResponse> _apps = [];
    private IReadOnlyList<PeriodResponse> _periods = [];
    private DispatcherTimer? _timer;
    private IReadOnlyList<OppCountdownPart> _countdown = [];

    public Guid Id { get; } = id;
    public override Section Section => Section.Opportunities;
    public override string Title => _o?.Title ?? "Chi tiết vị trí";

    public bool HasData => _o is not null;
    public OpportunityResponse? O => _o;

    // ------------------------------------------------------------ hero
    public Brush HeroBrush => _o is null ? Brushes.Transparent : Ui.HashGradient(_o.Organization);
    public string Initials => _o is null ? "" : Ui.Initials(_o.Organization);
    public string FieldGlyph => _o is null ? "" : Ui.FieldGlyph(_o.Field);
    public StatusMeta? StatusMeta => _o is null ? null : Ui.Of(_o.Status);
    public StatusMeta? PeriodMeta => _period is null ? null : PeriodPill(_period.Status);
    public string PeriodName => _period?.Name ?? "";
    public bool HasPeriod => _period is not null;

    private static StatusMeta PeriodPill(PeriodStatus s)
    {
        var m = Ui.Of(s);
        return m with { Label = "Kỳ: " + m.Label };
    }

    // ------------------------------------------------------------ main column
    public IReadOnlyList<OppStat> Stats => _o is null ? [] :
    [
        new("Chỉ tiêu", _o.Quota, "", Ui.Brush("#FDBA74"), Ui.Brush("#2B1D14"), 0.1),
        new("Đã nhận", _o.AcceptedCount, "", Ui.Brush(Ui.Cyan), Ui.Brush("#2B1D14"), 0.17),
        new("Còn trống", _o.RemainingSlots, "", SlotBrush, SlotBrush, 0.24),
    ];

    public string Description => string.IsNullOrWhiteSpace(_o?.Description) ? "Đơn vị chưa cung cấp mô tả." : _o!.Description;
    public IReadOnlyList<string> Requirements => OppUi.SplitLines(_o?.Requirements);
    public bool HasRequirements => Requirements.Count > 0;

    public bool ShowApplicants => IsCoordinator;
    public string ApplicantsTitle => $"Hồ sơ ứng tuyển ({_apps.Count})";
    public IReadOnlyList<OppApplicantRow> Applicants => _apps.Select(a => new OppApplicantRow(a)).ToList();
    public bool HasApplicants => _apps.Count > 0;

    // ------------------------------------------------------------ side panel
    public Brush SlotBrush => _o is null ? Brushes.White : Ui.Brush(OppUi.SlotHex(_o));
    public Brush RingBrush => _o is null ? Brushes.White : Ui.Gradient(OppUi.SlotHex(_o), Ui.Primary);
    public double Fill => _o is null || _o.Quota == 0 ? 0 : Math.Clamp(_o.AcceptedCount / (double)_o.Quota, 0, 1);
    public int Remaining => _o?.RemainingSlots ?? 0;
    public string RingTitle => Remaining > 0 ? "Còn nhận hồ sơ" : "Đã đủ chỉ tiêu";
    public string RingText => _o is null ? "" : $"{_o.AcceptedCount}/{_o.Quota} sinh viên đã được nhận.";

    public bool HasDeadline => _period is not null;
    public string DeadlineDate => Ui.Date(_period?.ApplicationDeadlineUtc);
    public bool DeadlineOpen => _period is not null && _period.ApplicationDeadlineUtc > DateTimeOffset.UtcNow && _period.Status == PeriodStatus.Open;
    public IReadOnlyList<OppCountdownPart> Countdown { get => _countdown; private set => Set(ref _countdown, value); }
    public string CountdownName { get; private set; } = "";

    private ApplicationResponse? Active => _apps.FirstOrDefault(a => a.Status is not (ApplicationStatus.Withdrawn or ApplicationStatus.Rejected));
    public bool ShowMine => IsStudent && Active is not null;
    public StatusMeta? MineMeta => Active is null ? null : Ui.Of(Active.Status);
    public bool CanApply => IsStudent && _o is { Status: OpportunityStatus.Published, RemainingSlots: > 0 } && Active is null && DeadlineOpen;
    public bool ShowBlocked => IsStudent && Active is null && !CanApply && _o is not null;
    public string BlockedText => _o is null ? ""
        : _o.Status != OpportunityStatus.Published ? "Vị trí không còn nhận hồ sơ."
        : _o.RemainingSlots <= 0 ? "Vị trí đã đủ chỉ tiêu."
        : "Đã hết hạn nộp hồ sơ của kỳ này.";

    public bool CanManage => IsCoordinator;
    public bool CanEdit => IsCoordinator && _o is not null && _o.Status != OpportunityStatus.Closed;
    public bool CanPublish => IsCoordinator && _o?.Status == OpportunityStatus.Draft;
    public bool CanClose => IsCoordinator && _o?.Status == OpportunityStatus.Published;

    public IReadOnlyList<OppInfoRow> Info
    {
        get
        {
            if (_o is null) return [];
            var rows = new List<OppInfoRow>
            {
                new("", "Đơn vị", _o.Organization),
                new("", "Địa điểm", _o.Location),
            };
            if (_period is not null)
            {
                rows.Add(new("", "Thời gian thực tập", $"{Ui.Date(_period.StartDateUtc)} – {Ui.Date(_period.EndDateUtc)}"));
                rows.Add(new("", "Giới hạn hồ sơ / sinh viên", $"{_period.MaxApplicationsPerStudent} hồ sơ"));
            }
            rows.Add(new("", "Đăng lúc", Ui.Date(_o.CreatedAtUtc)));
            return rows;
        }
    }

    // ------------------------------------------------------------ commands
    public ICommand ApplyCommand => new AsyncCommand(ApplyAsync, () => CanApply);
    public ICommand ViewMineCommand => new RelayCommand(() => { if (Active is { } a) AppServices.Nav.Navigate(new ApplicationDetailViewModel(a.Id)); });
    public ICommand EditCommand => new AsyncCommand(EditAsync, () => CanEdit);
    public ICommand PublishCommand => new AsyncCommand(PublishAsync, () => CanPublish);
    public ICommand CloseCommand => new AsyncCommand(CloseAsync, () => CanClose);
    public ICommand BackToListCommand => new RelayCommand(() =>
    {
        if (AppServices.Nav.CanGoBack) AppServices.Nav.Back();
        else AppServices.Nav.Navigate(new OpportunitiesViewModel(), root: true);
    });

    // ------------------------------------------------------------ load
    protected override async Task OnLoadAsync()
    {
        var o = await Api.GetOpportunityAsync(Id);
        var periodTask = Safe(() => Api.GetPeriodAsync(o.PeriodId), (PeriodResponse?)null);
        var appsTask = IsStudent || IsCoordinator
            ? Safe(async () => (await Api.GetApplicationsAsync(opportunityId: Id, pageSize: 100)).Items, (IReadOnlyList<ApplicationResponse>)[])
            : Task.FromResult<IReadOnlyList<ApplicationResponse>>([]);
        var periodsTask = IsCoordinator
            ? Safe(() => Api.GetPeriodsAsync(), (IReadOnlyList<PeriodResponse>)[])
            : Task.FromResult<IReadOnlyList<PeriodResponse>>([]);
        await Task.WhenAll(periodTask, appsTask, periodsTask);
        _o = o;
        _period = periodTask.Result;
        _apps = appsTask.Result;
        _periods = periodsTask.Result;
        Tick();
        StartTimer();
        OnPropertyChanged(string.Empty);
    }

    private static async Task<T> Safe<T>(Func<Task<T>> f, T fallback)
    {
        try { return await f(); }
        catch { return fallback; }
    }

    private void StartTimer()
    {
        if (_timer is not null || !DeadlineOpen) return;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            if (!ReferenceEquals(AppServices.Nav.Current, this))
            {
                _timer.Stop();
                _timer = null;
                return;
            }
            Tick();
        };
        _timer.Start();
    }

    private void Tick()
    {
        if (_period is null) return;
        var left = _period.ApplicationDeadlineUtc - DateTimeOffset.UtcNow;
        if (left < TimeSpan.Zero) left = TimeSpan.Zero;
        Countdown =
        [
            new(((int)left.TotalDays).ToString("00"), "ngày"),
            new(left.Hours.ToString("00"), "giờ"),
            new(left.Minutes.ToString("00"), "phút"),
            new(left.Seconds.ToString("00"), "giây"),
        ];
        CountdownName = $"Còn {(int)left.TotalDays} ngày {left.Hours} giờ {left.Minutes} phút";
        OnPropertyChanged(nameof(CountdownName));
    }

    private async Task ApplyAsync()
    {
        if (_o is null) return;
        var dlg = new ApplyDialogViewModel(_o);
        await AppServices.Dialogs.ShowAsync(dlg);
        if (dlg.Created is { } a) AppServices.Nav.Navigate(new ApplicationDetailViewModel(a.Id));
    }

    private async Task EditAsync()
    {
        if (_o is null) return;
        var periods = _periods.Count > 0 ? _periods : await Api.GetPeriodsAsync();
        var dlg = new OpportunityFormDialogViewModel(periods, _o);
        if (await AppServices.Dialogs.ShowAsync(dlg)) await LoadAsync();
    }

    private async Task PublishAsync()
    {
        if (await RunAsync(() => Api.PublishOpportunityAsync(Id), "Đã công bố vị trí")) await LoadAsync();
    }

    private async Task CloseAsync()
    {
        var (ok, _) = await AppServices.Dialogs.ConfirmAsync(
            "Đóng vị trí này?",
            "Sinh viên sẽ không thể nộp hồ sơ mới cho vị trí. Hồ sơ đã nộp vẫn được giữ nguyên.",
            "Đóng vị trí", danger: true);
        if (!ok) return;
        if (await RunAsync(() => Api.CloseOpportunityAsync(Id), "Đã đóng vị trí")) await LoadAsync();
    }
}
