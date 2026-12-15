using System.Windows.Input;
using System.Windows.Threading;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

public sealed record OppPeriodOption(Guid? Id, string Name);

public sealed class OpportunitiesViewModel : PageViewModel
{
    private const int PageSize = 12;

    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private string _keyword = "";
    private string _location = "";
    private OppPeriodOption? _period;
    private string _field = "";
    private string _status;
    private bool _onlyAvailable;
    private bool _isListView;
    private int _page = 1;
    private int _totalPages = 1;
    private int? _totalCount;
    private bool _isRefreshing;
    private bool _suppress;
    private IReadOnlyList<PeriodResponse> _periods = [];
    private IReadOnlyList<OppPeriodOption> _periodOptions = [new(null, "Tất cả kỳ")];
    private IReadOnlyList<ChoiceChip> _fieldChips = [];
    private IReadOnlyList<OpportunityCardItem> _items = [];
    private IReadOnlyList<PageButton> _pages = [];

    public OpportunitiesViewModel()
    {
        _status = IsCoordinator ? "All" : "Published";
        _period = _periodOptions[0];
        _debounce.Tick += (_, _) =>
        {
            _debounce.Stop();
            _page = 1;
            _ = RefreshAsync();
        };
        StatusChips =
        [
            new ChoiceChip("All", "Tất cả", SetStatus, ""),
            new ChoiceChip("Published", "Đang tuyển", SetStatus, Ui.Of(OpportunityStatus.Published).Glyph),
            new ChoiceChip("Draft", "Nháp", SetStatus, Ui.Of(OpportunityStatus.Draft).Glyph),
            new ChoiceChip("Closed", "Đã đóng", SetStatus, Ui.Of(OpportunityStatus.Closed).Glyph),
        ];
        foreach (var c in StatusChips) c.Sync(_status);
    }

    public override Section Section => Section.Opportunities;
    public override string Title => "Vị trí thực tập";

    public bool CanManage => IsCoordinator;

    // ------------------------------------------------------------ filters
    public string Keyword { get => _keyword; set { if (Set(ref _keyword, value)) Debounce(); } }
    public string Location { get => _location; set { if (Set(ref _location, value)) Debounce(); } }

    public IReadOnlyList<OppPeriodOption> PeriodOptions { get => _periodOptions; private set => Set(ref _periodOptions, value); }
    public OppPeriodOption? SelectedPeriod { get => _period; set { if (Set(ref _period, value) && !_suppress) FilterChanged(); } }

    public bool OnlyAvailable { get => _onlyAvailable; set { if (Set(ref _onlyAvailable, value)) FilterChanged(); } }

    public IReadOnlyList<ChoiceChip> FieldChips { get => _fieldChips; private set => Set(ref _fieldChips, value); }
    public IReadOnlyList<ChoiceChip> StatusChips { get; }

    public bool IsListView { get => _isListView; set { if (Set(ref _isListView, value)) OnPropertyChanged(nameof(IsGridView)); } }
    public bool IsGridView { get => !_isListView; set => IsListView = !value; }

    public bool HasFilters =>
        _keyword.Trim().Length > 0 || _location.Trim().Length > 0 || _period?.Id is not null || _field.Length > 0 || _onlyAvailable
        || (IsCoordinator && _status != "All");

    public ICommand ResetCommand => new RelayCommand(Reset);
    public ICommand CreateCommand => new AsyncCommand(CreateAsync);

    // ------------------------------------------------------------ results
    public IReadOnlyList<OpportunityCardItem> Items { get => _items; private set { Set(ref _items, value); OnPropertyChanged(nameof(IsEmpty)); OnPropertyChanged(nameof(HasItems)); } }
    public bool HasItems => _items.Count > 0;
    public bool IsEmpty => _totalCount is not null && _items.Count == 0;
    public bool IsRefreshing { get => _isRefreshing; private set => Set(ref _isRefreshing, value); }

    public string Subtitle => _totalCount is null
        ? "Đang tải danh sách vị trí…"
        : $"Tìm thấy {_totalCount} vị trí phù hợp{(IsCoordinator ? "" : " đang mở tuyển")}.";
    public int TotalCount => _totalCount ?? 0;

    public string EmptyGlyph => HasFilters ? "" : "";
    public string EmptyTitle => HasFilters ? "Không có vị trí khớp bộ lọc" : "Chưa có vị trí thực tập nào";
    public string EmptyText => HasFilters
        ? "Thử bỏ bớt điều kiện lọc hoặc đổi từ khóa tìm kiếm."
        : IsCoordinator ? "Đăng vị trí đầu tiên để sinh viên bắt đầu ứng tuyển." : "Quay lại sau khi nhà trường công bố vị trí mới.";
    public bool EmptyCanReset => HasFilters;
    public bool EmptyCanCreate => !HasFilters && IsCoordinator;

    // ------------------------------------------------------------ paging
    public int Page { get => _page; private set => Set(ref _page, value); }
    public int TotalPages { get => _totalPages; private set => Set(ref _totalPages, value); }
    public bool HasPages => _totalPages > 1;
    public IReadOnlyList<PageButton> Pages { get => _pages; private set => Set(ref _pages, value); }
    public ICommand PrevCommand => new RelayCommand(() => GoTo(_page - 1), () => _page > 1);
    public ICommand NextCommand => new RelayCommand(() => GoTo(_page + 1), () => _page < _totalPages);

    // ------------------------------------------------------------ loading
    protected override async Task OnLoadAsync()
    {
        var periodsTask = Api.GetPeriodsAsync();
        var allTask = Api.SearchOpportunitiesAsync(new OpportunitySearch(PageSize: 100));
        await Task.WhenAll(periodsTask, allTask);
        _periods = periodsTask.Result;

        // Period combo (keep selection)
        var selectedId = _period?.Id;
        _suppress = true;
        PeriodOptions = [new(null, "Tất cả kỳ"), .. _periods.Select(p => new OppPeriodOption(p.Id, p.Name))];
        SelectedPeriod = PeriodOptions.FirstOrDefault(p => p.Id == selectedId) ?? PeriodOptions[0];
        _suppress = false;

        // Field chips + status counts from the full list
        var all = allTask.Result.Items;
        var fields = all.Select(o => o.Field).Where(f => !string.IsNullOrWhiteSpace(f)).Distinct().Order().ToList();
        if (_field.Length > 0 && !fields.Contains(_field)) fields.Add(_field);
        var chips = new List<ChoiceChip> { new("", "Tất cả lĩnh vực", SetField, "") };
        chips.AddRange(fields.Select(f => new ChoiceChip(f, f, SetField, Ui.FieldGlyph(f))));
        foreach (var c in chips) c.Sync(_field);
        FieldChips = chips;

        StatusChips[0].Count = all.Count;
        StatusChips[1].Count = all.Count(o => o.Status == OpportunityStatus.Published);
        StatusChips[2].Count = all.Count(o => o.Status == OpportunityStatus.Draft);
        StatusChips[3].Count = all.Count(o => o.Status == OpportunityStatus.Closed);

        await SearchAsync();
    }

    private async Task SearchAsync()
    {
        var res = await Api.SearchOpportunitiesAsync(new OpportunitySearch(
            Keyword: NullIfEmpty(_keyword),
            PeriodId: _period?.Id,
            Location: NullIfEmpty(_location),
            Field: NullIfEmpty(_field),
            Status: _status == "All" ? null : Enum.Parse<OpportunityStatus>(_status),
            OnlyAvailable: _onlyAvailable ? true : null,
            Page: _page,
            PageSize: PageSize));
        if (res.TotalPages < _page && res.TotalPages >= 1 && _page > 1)
        {
            _page = res.TotalPages;
            await SearchAsync();
            return;
        }
        var periodMap = _periods.ToDictionary(p => p.Id);
        _totalCount = res.TotalCount;
        Page = res.Page;
        TotalPages = res.TotalPages;
        Pages = OppUi.Pages(res.Page, res.TotalPages, GoTo);
        Items = res.Items.Select(o => new OpportunityCardItem(o, periodMap.GetValueOrDefault(o.PeriodId))).ToList();
        RaiseDerived();
    }

    private async Task RefreshAsync()
    {
        IsRefreshing = true;
        try
        {
            await SearchAsync();
        }
        catch (Exception e)
        {
            AppServices.Toast.Error("Không tải được danh sách", e.Message);
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private void RaiseDerived()
    {
        foreach (var n in new[]
                 {
                     nameof(Subtitle), nameof(TotalCount), nameof(HasFilters), nameof(IsEmpty), nameof(EmptyGlyph), nameof(EmptyTitle),
                     nameof(EmptyText), nameof(EmptyCanReset), nameof(EmptyCanCreate), nameof(HasPages),
                 })
            OnPropertyChanged(n);
    }

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private void Debounce()
    {
        OnPropertyChanged(nameof(HasFilters));
        _debounce.Stop();
        _debounce.Start();
    }

    private void FilterChanged()
    {
        _page = 1;
        OnPropertyChanged(nameof(HasFilters));
        _ = RefreshAsync();
    }

    private void SetField(string key)
    {
        _field = key;
        foreach (var c in FieldChips) c.Sync(key);
        FilterChanged();
    }

    private void SetStatus(string key)
    {
        _status = key;
        foreach (var c in StatusChips) c.Sync(key);
        FilterChanged();
    }

    private void GoTo(int page)
    {
        if (page < 1 || page > _totalPages || page == _page) return;
        _page = page;
        _ = RefreshAsync();
    }

    private void Reset()
    {
        _keyword = "";
        _location = "";
        _onlyAvailable = false;
        _field = "";
        _status = IsCoordinator ? "All" : "Published";
        _suppress = true;
        SelectedPeriod = PeriodOptions[0];
        _suppress = false;
        foreach (var c in FieldChips) c.Sync(_field);
        foreach (var c in StatusChips) c.Sync(_status);
        OnPropertyChanged(nameof(Keyword));
        OnPropertyChanged(nameof(Location));
        OnPropertyChanged(nameof(OnlyAvailable));
        _debounce.Stop();
        FilterChanged();
    }

    private async Task CreateAsync()
    {
        if (!IsCoordinator) return;
        var periods = _periods.Count > 0 ? _periods : await Api.GetPeriodsAsync();
        var dlg = new OpportunityFormDialogViewModel(periods, null);
        if (!await AppServices.Dialogs.ShowAsync(dlg) || dlg.Saved is null) return;
        AppServices.Nav.Navigate(new OpportunityDetailViewModel(dlg.Saved.Id));
    }
}
