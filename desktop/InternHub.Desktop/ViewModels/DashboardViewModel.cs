using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using InternHub.Desktop.Controls;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Role-specific home page (port of web/src/pages/Dashboard.tsx).</summary>
public sealed class DashboardViewModel : PageViewModel
{
    public override Section Section => Section.Dashboard;
    public override string Title => "Tổng quan";

    // ------------------------------------------------------------ hero
    public UserRole Role { get; } = AppServices.Session.User?.Role ?? UserRole.Student;
    public bool IsStudentView => Role == UserRole.Student;
    public bool IsCoordView => Role == UserRole.InternshipCoordinator;
    public bool IsAdminView => Role == UserRole.SystemAdministrator;
    public StatusMeta RoleMeta => Ui.Of(Role);
    public Brush RoleGradient { get; }
    public string Greeting { get; } = Ui.Greeting() + ",";
    public string Name { get; }

    private string _subtitle = "";
    public string Subtitle { get => _subtitle; private set => Set(ref _subtitle, value); }

    private bool _showContent;
    public bool ShowContent { get => _showContent; private set => Set(ref _showContent, value); }

    // ------------------------------------------------------------ countdown
    private DateTimeOffset? _deadline;
    private DispatcherTimer? _timer;
    private string _countdownLabel = "";
    private IReadOnlyList<CountdownUnit> _countdown = [];
    public string CountdownLabel { get => _countdownLabel; private set => Set(ref _countdownLabel, value); }
    public IReadOnlyList<CountdownUnit> Countdown { get => _countdown; private set => Set(ref _countdown, value); }
    public bool HasCountdown => _deadline is not null;
    public bool ShowCreatePeriod => IsCoordView && ShowContent && !HasCountdown;
    public ICommand CreatePeriodCommand => Go(() => new PeriodsViewModel());

    // ------------------------------------------------------------ shared
    private IReadOnlyList<StatCard> _stats = [];
    public IReadOnlyList<StatCard> Stats { get => _stats; private set => Set(ref _stats, value); }
    private IReadOnlyList<AuditFeedItem> _audit = [];
    public IReadOnlyList<AuditFeedItem> AuditFeed { get => _audit; private set { Set(ref _audit, value); OnPropertyChanged(nameof(AuditEmpty)); } }
    public bool AuditEmpty => AuditFeed.Count == 0;
    public ICommand OpenAuditCommand => Go(() => new AuditViewModel());
    public ICommand OpenApplicationsCommand => Go(() => new ApplicationsViewModel());
    public ICommand OpenOpportunitiesCommand => Go(() => new OpportunitiesViewModel());
    public ICommand OpenPeriodsCommand => Go(() => new PeriodsViewModel());

    // ------------------------------------------------------------ student
    private ActiveCard? _active;
    public ActiveCard? Active { get => _active; private set { Set(ref _active, value); OnPropertyChanged(nameof(HasActive)); } }
    public bool HasActive => Active is not null;
    private string _exploreText = "";
    public string ExploreText { get => _exploreText; private set => Set(ref _exploreText, value); }
    private IReadOnlyList<ChartPoint> _hours = [];
    public IReadOnlyList<ChartPoint> HoursChart { get => _hours; private set { Set(ref _hours, value); OnPropertyChanged(nameof(HasHoursChart)); } }
    public bool HasHoursChart => HoursChart.Count > 0;
    private string _hoursSummary = "";
    public string HoursSummary { get => _hoursSummary; private set => Set(ref _hoursSummary, value); }
    private IReadOnlyList<DashRow> _recent = [];
    public IReadOnlyList<DashRow> RecentApps { get => _recent; private set { Set(ref _recent, value); OnPropertyChanged(nameof(RecentEmpty)); } }
    public bool RecentEmpty => RecentApps.Count == 0;
    private IReadOnlyList<TodoItem> _todos = [];
    public IReadOnlyList<TodoItem> Todos { get => _todos; private set { Set(ref _todos, value); OnPropertyChanged(nameof(TodosEmpty)); } }
    public bool TodosEmpty => Todos.Count == 0;
    private IReadOnlyList<DashRow> _suggestions = [];
    public IReadOnlyList<DashRow> Suggestions { get => _suggestions; private set { Set(ref _suggestions, value); OnPropertyChanged(nameof(SuggestionsEmpty)); } }
    public bool SuggestionsEmpty => Suggestions.Count == 0;

    // ------------------------------------------------------------ coordinator
    private IReadOnlyList<DashRow> _queue = [];
    public IReadOnlyList<DashRow> Queue { get => _queue; private set { Set(ref _queue, value); OnPropertyChanged(nameof(QueueEmpty)); } }
    public bool QueueEmpty => Queue.Count == 0;
    private IReadOnlyList<ChartSlice> _slices = [];
    public IReadOnlyList<ChartSlice> DonutSlices { get => _slices; private set => Set(ref _slices, value); }
    private IReadOnlyList<LegendItem> _legend = [];
    public IReadOnlyList<LegendItem> DonutLegend { get => _legend; private set => Set(ref _legend, value); }
    private double _donutTotal;
    public double DonutTotal { get => _donutTotal; private set => Set(ref _donutTotal, value); }
    public string DonutTitle => IsAdminView ? "Tài khoản theo vai trò" : "Đợt thực tập theo trạng thái";
    public string DonutUnit => IsAdminView ? "tài khoản" : "đợt";
    private IReadOnlyList<BarItem> _bars = [];
    public IReadOnlyList<BarItem> AppBars { get => _bars; private set => Set(ref _bars, value); }
    private PeriodRow? _openPeriod;
    public PeriodRow? OpenPeriod { get => _openPeriod; private set { Set(ref _openPeriod, value); OnPropertyChanged(nameof(HasOpenPeriod)); } }
    public bool HasOpenPeriod => OpenPeriod is not null;

    // ------------------------------------------------------------ admin
    private IReadOnlyList<PeriodRow> _periods = [];
    public IReadOnlyList<PeriodRow> PeriodRows { get => _periods; private set => Set(ref _periods, value); }

    public DashboardViewModel()
    {
        var u = AppServices.Session.User;
        var full = u?.FullName ?? "";
        Name = Role == UserRole.Student ? Ui.FirstName(full) : Regex.Replace(full, @"\s*\(.*\)", "");
        var (a, b) = Ui.RoleGradient(Role);
        RoleGradient = Ui.Gradient(a, b);
        HeroGlowA = Glow(a, 0x66, new Point(0.05, 0), 0.7, 1.4);
        HeroGlowB = Glow(b, 0x48, new Point(1, 1), 0.6, 1.3);
    }

    /// <summary>Soft coloured light for the hero card (radial, fading to transparent).</summary>
    public Brush HeroGlowA { get; }
    public Brush HeroGlowB { get; }

    internal static Brush Glow(string hex, byte alpha, Point at, double rx, double ry)
    {
        var c = ((SolidColorBrush)Ui.Brush(hex)).Color;
        var g = new RadialGradientBrush(c with { A = alpha }, c with { A = 0 }) { Center = at, GradientOrigin = at, RadiusX = rx, RadiusY = ry };
        g.Freeze();
        return g;
    }

    private static ICommand Go(Func<PageViewModel> page, bool root = true) =>
        new RelayCommand(() => AppServices.Nav.Navigate(page(), root));

    protected override async Task OnLoadAsync()
    {
        if (IsStudentView) await LoadStudent();
        else if (IsCoordView) await LoadCoordinator();
        else await LoadAdmin();
        ShowContent = true;
        OnPropertyChanged(nameof(HasCountdown));
        OnPropertyChanged(nameof(ShowCreatePeriod));
    }

    private static async Task<Dictionary<Guid, OpportunityResponse>> LoadOpportunityMap(IEnumerable<Guid> ids)
    {
        var map = new Dictionary<Guid, OpportunityResponse>();
        try
        {
            foreach (var o in (await Api.SearchOpportunitiesAsync(new OpportunitySearch(PageSize: 100))).Items) map[o.Id] = o;
        }
        catch (ApiException)
        {
            // Fall back to loading one by one.
        }
        foreach (var id in ids.Distinct().Where(id => !map.ContainsKey(id)).ToList())
        {
            try
            {
                map[id] = await Api.GetOpportunityAsync(id);
            }
            catch (ApiException)
            {
                // Hidden or deleted: show placeholders.
            }
        }
        return map;
    }

    // ================================================================ student

    private async Task LoadStudent()
    {
        var periodsT = Api.GetPeriodsAsync();
        var appsT = Api.GetApplicationsAsync(pageSize: 100);
        var placementsT = Api.GetPlacementsAsync(pageSize: 50);
        await Task.WhenAll(periodsT, appsT, placementsT);
        var periods = periodsT.Result;
        var apps = appsT.Result.Items;
        var placements = placementsT.Result.Items;

        var running = placements.FirstOrDefault(p => p.Status is PlacementStatus.InProgress or PlacementStatus.AwaitingEvaluation);
        IReadOnlyList<ProgressEntryResponse> entries = [];
        if (running is not null)
        {
            try { entries = await Api.GetProgressEntriesAsync(running.Id); }
            catch (ApiException) { /* no diary access */ }
        }
        var opps = await LoadOpportunityMap(apps.Select(a => a.OpportunityId).Concat(placements.Select(p => p.OpportunityId)));

        var open = periods.FirstOrDefault(p => p.Status == PeriodStatus.Open);
        var deadlineSoon = open is not null && open.ApplicationDeadlineUtc > DateTimeOffset.UtcNow ? open : null;
        var active = running ?? placements.FirstOrDefault(p => p.Status == PlacementStatus.PendingConfirmation);
        var activeOpp = active is not null && opps.TryGetValue(active.OpportunityId, out var ao) ? ao : null;
        var activePeriod = active is null ? null : periods.FirstOrDefault(p => p.Id == active.PeriodId);
        var hours = (double)entries.Sum(e => e.HoursSpent);
        int Count(params ApplicationStatus[] s) => apps.Count(a => s.Contains(a.Status));
        var applied = apps.Select(a => a.OpportunityId).ToHashSet();
        string OrgOf(Guid id, string fallback) => opps.TryGetValue(id, out var o) ? o.Organization : fallback;

        Subtitle = active is not null
            ? $"Bạn đang thực tập tại {activeOpp?.Organization ?? "—"}. Cố lên nhé!"
            : "Hãy bắt đầu bằng việc tìm một vị trí thực tập phù hợp.";
        if (deadlineSoon is not null) StartCountdown(deadlineSoon.ApplicationDeadlineUtc, $"Hạn nộp hồ sơ · {deadlineSoon.Name}");

        Stats =
        [
            new("", Ui.Blue, "Hồ sơ đã gửi", Count(ApplicationStatus.Submitted, ApplicationStatus.UnderReview, ApplicationStatus.Accepted, ApplicationStatus.Rejected),
                $"{Count(ApplicationStatus.Draft)} bản nháp", 0, Go(() => new ApplicationsViewModel())),
            new("", Ui.Amber, "Đang chờ xét", Count(ApplicationStatus.Submitted, ApplicationStatus.UnderReview), "Nhà trường sẽ phản hồi sớm", 0.05,
                Go(() => new ApplicationsViewModel())),
            new("", Ui.Green, "Được nhận", Count(ApplicationStatus.Accepted), "Chúc mừng bạn!", 0.1, Go(() => new ApplicationsViewModel())),
            new("", Ui.Cyan, "Giờ thực tập", hours, $"{entries.Count} ngày đã ghi", 0.15,
                active is null ? null : Go(() => new PlacementDetailViewModel(active.Id), root: false), hours % 1 != 0 ? 1 : 0),
        ];

        if (active is not null && activeOpp is not null)
        {
            var progress = Ui.PeriodProgress(activePeriod);
            var meta = Ui.Of(active.Status);
            Active = new ActiveCard(meta, activePeriod?.Name ?? "", activeOpp.Title, activeOpp.Organization, activeOpp.Location,
                active.SupervisorName, $"{Ui.Date(activePeriod?.StartDateUtc)} → {Ui.Date(activePeriod?.EndDateUtc)}", progress,
                Ui.HashGradient(activeOpp.Organization), Ui.FieldGlyph(activeOpp.Field),
                Go(() => new PlacementDetailViewModel(active.Id), root: false));
        }
        else
        {
            Active = null;
            ExploreText = open is not null
                ? $"{open.Name} đang mở, còn tối đa {open.MaxApplicationsPerStudent} hồ sơ mỗi sinh viên."
                : "Hiện chưa có kỳ thực tập nào đang mở.";
        }

        var sorted = entries.OrderBy(e => e.EntryDate).TakeLast(10).ToList();
        HoursChart = sorted.Select(e => new ChartPoint(e.EntryDate.ToString("dd/MM"), (double)e.HoursSpent)).ToList();
        HoursSummary = sorted.Count == 0 ? "" : $"Trung bình {Ui.Number(Math.Round(entries.Average(e => e.HoursSpent), 1))} giờ/ngày · {entries.Count(e => e.Feedback is not null)} mục có phản hồi";

        RecentApps = apps.OrderByDescending(a => a.CreatedAtUtc).Take(5).Select(a =>
        {
            opps.TryGetValue(a.OpportunityId, out var o);
            return new DashRow(o?.Title ?? "Vị trí thực tập", $"{o?.Organization} · {Ui.Relative(a.SubmittedAtUtc ?? a.CreatedAtUtc)}",
                o is null ? "" : Ui.FieldGlyph(o.Field), Ui.HashGradient(o?.Organization ?? "?"), Ui.Of(a.Status), null,
                Go(() => new ApplicationDetailViewModel(a.Id), root: false));
        }).ToList();

        var todos = new List<TodoItem>();
        foreach (var p in placements.Where(p => p.Status == PlacementStatus.PendingConfirmation))
            todos.Add(new("", Ui.Amber, "Xác nhận tham gia thực tập", $"{OrgOf(p.OpportunityId, "Doanh nghiệp")} đang chờ bạn xác nhận.", "Xác nhận",
                Go(() => new PlacementDetailViewModel(p.Id), root: false)));
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (active?.Status == PlacementStatus.InProgress && !entries.Any(e => e.EntryDate == today))
            todos.Add(new("", Ui.Cyan, "Ghi nhật ký hôm nay", "Bạn chưa ghi lại công việc của ngày hôm nay.", "Ghi ngay",
                Go(() => new PlacementDetailViewModel(active.Id), root: false)));
        foreach (var a in apps.Where(a => a.Status == ApplicationStatus.Draft))
            todos.Add(new("", Ui.Primary, "Hoàn tất hồ sơ nháp",
                $"{(opps.TryGetValue(a.OpportunityId, out var o) ? o.Title : "Hồ sơ")} chưa được nộp.", "Nộp hồ sơ",
                Go(() => new ApplicationDetailViewModel(a.Id), root: false)));
        foreach (var p in placements.Where(p => p.Status == PlacementStatus.Completed).Take(1))
            todos.Add(new("", Ui.Green, "Đã có kết quả đánh giá", "Xem điểm tổng kết và nhận xét của cán bộ.", "Xem",
                Go(() => new PlacementDetailViewModel(p.Id), root: false)));
        Todos = todos;

        Suggestions = opps.Values
            .Where(o => o.Status == OpportunityStatus.Published && o.RemainingSlots > 0 && !applied.Contains(o.Id) && (open is null || o.PeriodId == open.Id))
            .Take(3)
            .Select(o => new DashRow(o.Title, $"{o.Organization} · còn {o.RemainingSlots}/{o.Quota} chỗ", Ui.FieldGlyph(o.Field),
                Ui.HashGradient(o.Organization), null, null, Go(() => new OpportunityDetailViewModel(o.Id), root: false)))
            .ToList();
    }

    // ================================================================ coordinator

    private async Task LoadCoordinator()
    {
        var periodsT = Api.GetPeriodsAsync();
        var appsT = Api.GetApplicationsAsync(pageSize: 200);
        var placementsT = Api.GetPlacementsAsync(pageSize: 200);
        var auditT = SafeAudit(6);
        await Task.WhenAll(periodsT, appsT, placementsT, auditT);
        var periods = periodsT.Result;
        var apps = appsT.Result.Items;
        var placements = placementsT.Result.Items;
        var opps = await LoadOpportunityMap(apps.Select(a => a.OpportunityId));

        var open = periods.FirstOrDefault(p => p.Status == PeriodStatus.Open);
        var queue = apps.Where(a => a.Status is ApplicationStatus.Submitted or ApplicationStatus.UnderReview)
            .OrderBy(a => a.SubmittedAtUtc ?? DateTimeOffset.MinValue).ToList();
        int Pc(PlacementStatus s) => placements.Count(p => p.Status == s);
        var published = opps.Values.Where(o => o.Status == OpportunityStatus.Published).ToList();

        Subtitle = queue.Count > 0 ? $"Có {queue.Count} hồ sơ đang chờ bạn xét duyệt." : "Không có hồ sơ nào đang chờ — tuyệt vời!";
        if (open is not null) StartCountdown(open.ApplicationDeadlineUtc, $"Hạn nộp · {open.Name}");

        Stats =
        [
            new("", Ui.Amber, "Hồ sơ chờ xét", queue.Count, $"{apps.Count(a => a.Status == ApplicationStatus.Submitted)} hồ sơ mới", 0,
                Go(() => new ApplicationsViewModel())),
            new("", Ui.Cyan, "Đang thực tập", Pc(PlacementStatus.InProgress), $"{Pc(PlacementStatus.PendingConfirmation)} chờ xác nhận", 0.05,
                Go(() => new PlacementsViewModel())),
            new("", Ui.Pink, "Chờ đánh giá", Pc(PlacementStatus.AwaitingEvaluation), $"{Pc(PlacementStatus.Completed)} đã hoàn tất", 0.1,
                Go(() => new PlacementsViewModel())),
            new("", Ui.Green, "Vị trí đang tuyển", published.Count, $"{published.Sum(o => o.RemainingSlots)} chỗ còn trống", 0.15,
                Go(() => new OpportunitiesViewModel())),
        ];

        Queue = queue.Take(6).Select(a =>
        {
            opps.TryGetValue(a.OpportunityId, out var o);
            var sid = Ui.ShortId(a.StudentId);
            return new DashRow($"Sinh viên #{sid} · {o?.Title ?? "—"}", $"{o?.Organization} · nộp {Ui.Relative(a.SubmittedAtUtc)}", "",
                null, Ui.Of(a.Status), $"SV {sid}", Go(() => new ApplicationDetailViewModel(a.Id), root: false));
        }).ToList();

        var states = Enum.GetValues<PlacementStatus>();
        DonutSlices = states.Select(s => new ChartSlice(Ui.Of(s).Label, Pc(s), Ui.Of(s).Color)).ToList();
        DonutLegend = states.Select(s => new LegendItem(Ui.Of(s).Label, Pc(s), Ui.Of(s).Color, Ui.Of(s).Glyph)).ToList();
        DonutTotal = placements.Count;

        var appStates = new[] { ApplicationStatus.Submitted, ApplicationStatus.UnderReview, ApplicationStatus.Accepted, ApplicationStatus.Rejected, ApplicationStatus.Withdrawn, ApplicationStatus.Draft };
        var counts = appStates.Select(s => apps.Count(a => a.Status == s)).ToList();
        var max = Math.Max(1, counts.Max());
        AppBars = appStates.Select((s, i) => new BarItem(Ui.Of(s).Label, counts[i], counts[i] / (double)max, Ui.Of(s).Color, Ui.Of(s).Glyph, i)).ToList();

        OpenPeriod = open is null ? null : PeriodRow.From(open);
        AuditFeed = auditT.Result.Select(AuditFeedItem.From).ToList();
    }

    private static async Task<IReadOnlyList<AuditLogResponse>> SafeAudit(int size)
    {
        try { return (await Api.SearchAuditAsync(pageSize: size)).Items; }
        catch (ApiException) { return []; }
    }

    // ================================================================ admin

    private async Task LoadAdmin()
    {
        var usersT = Api.GetUsersAsync(pageSize: 200);
        var auditT = Api.SearchAuditAsync(pageSize: 8);
        var periodsT = Api.GetPeriodsAsync();
        var oppsT = Api.SearchOpportunitiesAsync(new OpportunitySearch(PageSize: 1));
        await Task.WhenAll(usersT, auditT, periodsT, oppsT);
        var users = usersT.Result.Items;
        var periods = periodsT.Result;
        var active = users.Count(u => u.IsActive);

        Subtitle = "Toàn cảnh hệ thống: tài khoản, kỳ thực tập và nhật ký kiểm toán.";
        Stats =
        [
            new("", Ui.Primary, "Tổng tài khoản", users.Count, "Trên toàn hệ thống", 0, Go(() => new UsersViewModel())),
            new("", Ui.Green, "Đang hoạt động", active, $"{Math.Round(active * 100.0 / Math.Max(1, users.Count))}% tổng số", 0.05, Go(() => new UsersViewModel())),
            new("", Ui.Red, "Đã khóa", users.Count - active, "Cần xem xét định kỳ", 0.1, Go(() => new UsersViewModel())),
            new("", Ui.Cyan, "Vị trí thực tập", oppsT.Result.TotalCount, $"{periods.Count} kỳ thực tập", 0.15, Go(() => new OpportunitiesViewModel())),
        ];

        var roles = Enum.GetValues<UserRole>();
        DonutSlices = roles.Select(r => new ChartSlice(Ui.Of(r).Label, users.Count(u => u.Role == r), Ui.Of(r).Color)).ToList();
        DonutLegend = roles.Select(r => new LegendItem(Ui.Of(r).Label, users.Count(u => u.Role == r), Ui.Of(r).Color, Ui.Of(r).Glyph)).ToList();
        DonutTotal = users.Count;
        PeriodRows = periods.Select(PeriodRow.From).ToList();
        AuditFeed = auditT.Result.Items.Select(AuditFeedItem.From).ToList();
    }

    // ================================================================ countdown

    private void StartCountdown(DateTimeOffset to, string label)
    {
        _deadline = to;
        CountdownLabel = label;
        Tick();
        if (_timer is not null || Application.Current is null) return;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            // Stop once the user has left the page.
            if (!ReferenceEquals(AppServices.Nav.Current, this) || !AppServices.Session.IsLoggedIn)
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
        if (_deadline is null) return;
        var ms = Math.Max(0, (_deadline.Value - DateTimeOffset.UtcNow).TotalMilliseconds);
        var t = TimeSpan.FromMilliseconds(ms);
        Countdown =
        [
            new(((int)t.TotalDays).ToString("00"), "ngày"),
            new(t.Hours.ToString("00"), "giờ"),
            new(t.Minutes.ToString("00"), "phút"),
            new(t.Seconds.ToString("00"), "giây"),
        ];
    }
}

// ==================================================================== item types

public sealed record CountdownUnit(string Value, string Unit);

public sealed class StatCard(string glyph, string hex, string label, double value, string sub, double delay, ICommand? command, int decimals = 0)
{
    public string Glyph { get; } = glyph;
    public Brush Color { get; } = Ui.Brush(hex);
    public Brush Glow { get; } = DashboardViewModel.Glow(hex, 0x40, new Point(1, 0), 0.55, 0.9);
    public string Label { get; } = label;
    public double Value { get; } = value;
    public int Decimals { get; } = decimals;
    public string Sub { get; } = sub;
    public double Delay { get; } = delay;
    public ICommand? Command { get; } = command;
    public bool IsClickable => Command is not null;
    public string AutomationName => $"{Label}: {Value.ToString("N" + decimals, Ui.Vi)}. {Sub}";
}

public sealed class TodoItem(string glyph, string hex, string title, string text, string cta, ICommand command)
{
    public string Glyph { get; } = glyph;
    public Brush Color { get; } = Ui.Brush(hex);
    public string Title { get; } = title;
    public string Text { get; } = text;
    public string Cta { get; } = cta;
    public ICommand Command { get; } = command;
    public string AutomationName => $"{Title}. {Text} {Cta}";
}

/// <summary>A clickable list row: company mark (or avatar), two lines of text and an optional status badge.</summary>
public sealed class DashRow(string title, string sub, string glyph, Brush? mark, StatusMeta? status, string? avatarName, ICommand command)
{
    public string Title { get; } = title;
    public string Sub { get; } = sub;
    public string Glyph { get; } = glyph;
    public Brush? Mark { get; } = mark;
    public StatusMeta? Status { get; } = status;
    public string? AvatarName { get; } = avatarName;
    public bool HasAvatar => AvatarName is not null;
    public ICommand Command { get; } = command;
    public string AutomationName => Status is null ? $"{Title}. {Sub}" : $"{Title}. {Sub}. {Status.Label}";
}

public sealed record ActiveCard(
    StatusMeta Status, string PeriodName, string Title, string Organization, string Location, string? Supervisor, string Dates,
    double Progress, Brush Mark, string Glyph, ICommand OpenCommand)
{
    public bool HasSupervisor => !string.IsNullOrWhiteSpace(Supervisor);
    public double ProgressPercent => Math.Round(Progress * 100);
    public Brush Glow { get; } = DashboardViewModel.Glow(((SolidColorBrush)Status.Color).Color.ToString(), 0x38, new Point(0, 0), 0.8, 1.3);
}

public sealed record LegendItem(string Label, double Value, Brush Color, string Glyph);

public sealed class BarItem(string label, int value, double fraction, Brush color, string glyph, int index)
{
    public string Label { get; } = label;
    public int Value { get; } = value;
    public Brush Color { get; } = color;
    public string Glyph { get; } = glyph;
    public GridLength FillWidth { get; } = new(Math.Max(fraction, 0.0001), GridUnitType.Star);
    public GridLength RestWidth { get; } = new(Math.Max(1 - fraction, 0.0001), GridUnitType.Star);
    public bool HasValue => value > 0;
    public Brush Fill { get; } = new LinearGradientBrush(((SolidColorBrush)color).Color with { A = 0x99 }, ((SolidColorBrush)color).Color, 0);
    public double Delay { get; } = 0.1 + index * 0.08;
}

public sealed record PeriodRow(string Name, string Dates, double Progress, StatusMeta Status, Brush Fill)
{
    public double ProgressPercent => Math.Round(Progress * 100);

    public static PeriodRow From(PeriodResponse p) => new(
        p.Name, $"{Ui.Date(p.StartDateUtc)} → {Ui.Date(p.EndDateUtc)}", Ui.PeriodProgress(p), Ui.Of(p.Status),
        p.Status == PeriodStatus.Open ? (Brush)Application.Current.FindResource("MintBrush") : (Brush)Application.Current.FindResource("GradBrush"));
}

public sealed record AuditFeedItem(string Title, string Time, string? Text, Brush Color, Brush Tint, string Glyph)
{
    public bool HasText => !string.IsNullOrWhiteSpace(Text);

    private static readonly Dictionary<string, (string Label, string Hex, string Glyph)> Actions = new()
    {
        ["Created"] = ("Tạo mới", Ui.Blue, ""),
        ["Updated"] = ("Cập nhật", Ui.Dim, ""),
        ["Submitted"] = ("Nộp hồ sơ", Ui.Blue, ""),
        ["Withdrawn"] = ("Rút hồ sơ", Ui.Muted, ""),
        ["StartedReview"] = ("Bắt đầu xét", Ui.Amber, ""),
        ["Accepted"] = ("Duyệt nhận", Ui.Green, ""),
        ["Rejected"] = ("Từ chối", Ui.Red, ""),
        ["Published"] = ("Đăng tuyển", Ui.Green, ""),
        ["Opened"] = ("Mở kỳ", Ui.Green, ""),
        ["Closed"] = ("Đóng", Ui.Amber, ""),
        ["Archived"] = ("Lưu trữ", Ui.Muted, ""),
        ["DeadlineExtended"] = ("Gia hạn", Ui.Cyan, ""),
        ["Confirmed"] = ("Xác nhận", Ui.Cyan, ""),
        ["Cancelled"] = ("Hủy", Ui.Red, ""),
        ["Completed"] = ("Hoàn tất", Ui.Green, ""),
        ["Saved"] = ("Lưu đánh giá", Ui.Pink, ""),
        ["AwaitingEvaluation"] = ("Chuyển đánh giá", Ui.Pink, ""),
        ["SupervisorAssigned"] = ("Phân công hướng dẫn", Ui.Primary, ""),
        ["Activated"] = ("Mở khóa", Ui.Green, ""),
        ["Locked"] = ("Khóa", Ui.Red, ""),
    };

    private static readonly Dictionary<string, string> Entities = new()
    {
        ["InternshipPeriod"] = "Kỳ thực tập", ["InternshipOpportunity"] = "Vị trí", ["Opportunity"] = "Vị trí",
        ["Application"] = "Hồ sơ", ["InternshipApplication"] = "Hồ sơ", ["Placement"] = "Đợt thực tập",
        ["InternshipPlacement"] = "Đợt thực tập", ["User"] = "Tài khoản", ["Evaluation"] = "Đánh giá", ["ProgressEntry"] = "Nhật ký",
    };

    public static AuditFeedItem From(AuditLogResponse a)
    {
        var (label, hex, glyph) = Actions.TryGetValue(a.Action, out var m) ? m : (a.Action, Ui.Dim, "");
        var entity = Entities.TryGetValue(a.EntityType, out var e) ? e : a.EntityType;
        return new AuditFeedItem($"{label} · {entity} #{Ui.ShortId(a.EntityId)}", Ui.Relative(a.CreatedAtUtc), a.Reason,
            Ui.Brush(hex), Ui.Brush(hex, 0.14), glyph);
    }
}
