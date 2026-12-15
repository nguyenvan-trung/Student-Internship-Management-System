using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

public sealed record AppStatCard(string Label, int Value, string? Sub, string Glyph, Brush Color, double Delay, ICommand Command)
{
    public bool HasSub => !string.IsNullOrEmpty(Sub);
}

/// <summary>One application row (table / review queue).</summary>
public sealed class ApplicationRow(ApplicationResponse a, OpportunityResponse? o)
{
    public ApplicationResponse A { get; } = a;
    public string Code => "#" + Ui.ShortId(A.Id);
    public string OppTitle => o?.Title ?? "Vị trí không còn hiển thị";
    public string OppMeta => o is null ? Ui.ShortId(A.OpportunityId) : $"{o.Organization} · {o.Location}";
    public Brush Mark => Ui.HashGradient(o?.Organization ?? "?");
    public string Initials => o is null ? "?" : Ui.Initials(o.Organization);
    public string StudentCode => Ui.ShortId(A.StudentId);
    public string StudentAvatar => "SV " + A.StudentId.ToString("N")[..2].ToUpperInvariant();
    public StatusMeta StatusMeta => Ui.Of(A.Status);
    public string Submitted => Ui.Date(A.SubmittedAtUtc);
    public string Updated => Ui.Relative(A.ReviewedAtUtc ?? A.SubmittedAtUtc ?? A.CreatedAtUtc);
    public string Waiting => A.SubmittedAtUtc is null ? "" : "Nộp " + Ui.Relative(A.SubmittedAtUtc);
    public string AccessibleName => $"Hồ sơ {Code}{(o is null ? "" : " — " + o.Title)}";
    public ICommand OpenCommand => new RelayCommand(() => AppServices.Nav.Navigate(new ApplicationDetailViewModel(A.Id)));
}

public sealed class ApplicationsViewModel : PageViewModel
{
    private const int PageSize = 10;
    private static readonly string[] Order = ["All", "Draft", "Submitted", "UnderReview", "Accepted", "Rejected", "Withdrawn"];

    private readonly Dictionary<Guid, OpportunityResponse?> _opps = [];
    private string _status = "All";
    private int _page = 1;
    private int _totalPages = 1;
    private bool _loaded;
    private bool _isRefreshing;
    private Dictionary<string, int> _counts = Order.ToDictionary(s => s, _ => 0);
    private IReadOnlyList<ApplicationRow> _rows = [];
    private IReadOnlyList<ApplicationRow> _queue = [];
    private IReadOnlyList<AppStatCard> _stats = [];
    private IReadOnlyList<PageButton> _pages = [];

    public ApplicationsViewModel()
    {
        Chips = Order.Select(s => new ChoiceChip(s, s == "All" ? "Tất cả" : Ui.Of(Enum.Parse<ApplicationStatus>(s)).Label, SetStatus,
            s == "All" ? "" : Ui.Of(Enum.Parse<ApplicationStatus>(s)).Glyph)).ToList();
        foreach (var c in Chips) c.Sync(_status);
    }

    public override Section Section => Section.Applications;
    public override string Title => IsCoordinator ? "Hồ sơ ứng tuyển" : "Hồ sơ của tôi";

    public bool Coord => IsCoordinator;
    public bool IsStudentRole => IsStudent;
    public string Eyebrow => IsCoordinator ? "XÉT DUYỆT" : "CỦA TÔI";
    public string Subtitle => IsCoordinator
        ? $"{_counts["Submitted"] + _counts["UnderReview"]} hồ sơ đang chờ bạn xử lý."
        : "Theo dõi trạng thái từng hồ sơ, từ lúc nộp đến khi có kết quả.";

    public IReadOnlyList<AppStatCard> Stats { get => _stats; private set => Set(ref _stats, value); }
    public IReadOnlyList<ChoiceChip> Chips { get; }
    public IReadOnlyList<ApplicationRow> Rows { get => _rows; private set { Set(ref _rows, value); OnPropertyChanged(nameof(IsEmpty)); OnPropertyChanged(nameof(HasRows)); } }
    public bool HasRows => _rows.Count > 0;
    public bool IsEmpty => _loaded && _rows.Count == 0;
    public bool IsRefreshing { get => _isRefreshing; private set => Set(ref _isRefreshing, value); }

    /// <summary>Coordinator review queue: submitted / under review, oldest first.</summary>
    public IReadOnlyList<ApplicationRow> Queue { get => _queue; private set { Set(ref _queue, value); OnPropertyChanged(nameof(HasQueue)); } }
    public bool HasQueue => IsCoordinator && _queue.Count > 0;
    public string QueueTitle => $"Hàng chờ xét duyệt ({_counts["Submitted"] + _counts["UnderReview"]})";

    public string EmptyTitle => _status == "All"
        ? IsCoordinator ? "Chưa có hồ sơ nào" : "Bạn chưa có hồ sơ nào"
        : $"Không có hồ sơ “{Ui.Of(Enum.Parse<ApplicationStatus>(_status)).Label}”";
    public string EmptyText => IsCoordinator
        ? "Hồ sơ sinh viên nộp sẽ hiện ở đây để bạn xét duyệt."
        : "Khám phá các vị trí đang tuyển và nộp hồ sơ đầu tiên của bạn.";
    public bool EmptyCanShowAll => IsCoordinator && _status != "All";

    public ICommand ExploreCommand => new RelayCommand(() => AppServices.Nav.Navigate(new OpportunitiesViewModel()));
    public ICommand ShowAllCommand => new RelayCommand(() => SetStatus("All"));

    // paging
    public bool HasPages => _totalPages > 1;
    public IReadOnlyList<PageButton> Pages { get => _pages; private set => Set(ref _pages, value); }
    public ICommand PrevCommand => new RelayCommand(() => GoTo(_page - 1), () => _page > 1);
    public ICommand NextCommand => new RelayCommand(() => GoTo(_page + 1), () => _page < _totalPages);

    /// <summary>Pre-select a status filter (e.g. from the dashboard).</summary>
    public ApplicationsViewModel WithStatus(ApplicationStatus status)
    {
        _status = status.ToString();
        foreach (var c in Chips) c.Sync(_status);
        return this;
    }

    protected override async Task OnLoadAsync()
    {
        var all = (await Api.GetApplicationsAsync(pageSize: 500)).Items;
        await EnsureOpportunitiesAsync(all.Select(a => a.OpportunityId));

        _counts = Order.ToDictionary(s => s, _ => 0);
        _counts["All"] = all.Count;
        foreach (var a in all) _counts[a.Status.ToString()]++;
        foreach (var c in Chips) c.Count = _counts[c.Key];

        Stats = IsCoordinator
            ?
            [
                new("Mới nộp", _counts["Submitted"], "Cần chuyển sang xét duyệt", "", Ui.Brush(Ui.Blue), 0, Filter("Submitted")),
                new("Đang xét", _counts["UnderReview"], "Chờ ra quyết định", "", Ui.Brush(Ui.Amber), 0.05, Filter("UnderReview")),
                new("Được nhận", _counts["Accepted"], null, "", Ui.Brush(Ui.Green), 0.1, Filter("Accepted")),
                new("Tổng hồ sơ", _counts["All"], null, "", Ui.Brush("#A78BFA"), 0.15, Filter("All")),
            ]
            :
            [
                new("Tổng hồ sơ", _counts["All"], null, "", Ui.Brush("#A78BFA"), 0, Filter("All")),
                new("Đang chờ", _counts["Submitted"] + _counts["UnderReview"], "Đã nộp hoặc đang xét", "", Ui.Brush(Ui.Blue), 0.05, Filter("Submitted")),
                new("Được nhận", _counts["Accepted"], null, "", Ui.Brush(Ui.Green), 0.1, Filter("Accepted")),
                new("Bản nháp", _counts["Draft"], "Chưa nộp", "", Ui.Brush("#94A3B8"), 0.15, Filter("Draft")),
            ];

        Queue = IsCoordinator
            ? all.Where(a => a.Status is ApplicationStatus.Submitted or ApplicationStatus.UnderReview)
                .OrderBy(a => a.SubmittedAtUtc ?? a.CreatedAtUtc).Take(5)
                .Select(a => new ApplicationRow(a, _opps.GetValueOrDefault(a.OpportunityId))).ToList()
            : [];

        await SearchAsync();
        _loaded = true;
        foreach (var n in new[] { nameof(Subtitle), nameof(QueueTitle), nameof(IsEmpty), nameof(EmptyTitle), nameof(EmptyCanShowAll), nameof(HasQueue) })
            OnPropertyChanged(n);
    }

    private ICommand Filter(string s) => new RelayCommand(() => SetStatus(s));

    private async Task EnsureOpportunitiesAsync(IEnumerable<Guid> ids)
    {
        var missing = ids.Distinct().Where(id => !_opps.ContainsKey(id)).ToList();
        var results = await Task.WhenAll(missing.Select(async id =>
        {
            try { return (id, (OpportunityResponse?)await Api.GetOpportunityAsync(id)); }
            catch { return (id, null); }
        }));
        foreach (var (id, o) in results) _opps[id] = o;
    }

    private async Task SearchAsync()
    {
        var res = await Api.GetApplicationsAsync(
            status: _status == "All" ? null : Enum.Parse<ApplicationStatus>(_status), page: _page, pageSize: PageSize);
        await EnsureOpportunitiesAsync(res.Items.Select(a => a.OpportunityId));
        _totalPages = res.TotalPages;
        _page = res.Page;
        Pages = OppUi.Pages(res.Page, res.TotalPages, GoTo);
        Rows = res.Items.Select(a => new ApplicationRow(a, _opps.GetValueOrDefault(a.OpportunityId))).ToList();
        OnPropertyChanged(nameof(HasPages));
        OnPropertyChanged(nameof(EmptyTitle));
        OnPropertyChanged(nameof(EmptyCanShowAll));
    }

    private async Task RefreshAsync()
    {
        IsRefreshing = true;
        try { await SearchAsync(); }
        catch (Exception e) { AppServices.Toast.Error("Không tải được danh sách", e.Message); }
        finally { IsRefreshing = false; }
    }

    private void SetStatus(string key)
    {
        if (_status == key && _loaded) { foreach (var c in Chips) c.Sync(key); return; }
        _status = key;
        _page = 1;
        foreach (var c in Chips) c.Sync(key);
        if (_loaded) _ = RefreshAsync();
    }

    private void GoTo(int page)
    {
        if (page < 1 || page > _totalPages || page == _page) return;
        _page = page;
        _ = RefreshAsync();
    }
}
