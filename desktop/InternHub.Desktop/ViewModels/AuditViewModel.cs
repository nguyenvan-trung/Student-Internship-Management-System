using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Port of web/src/pages/Audit.tsx + lib/audit.ts: filters and a timeline grouped by day.</summary>
public sealed class AuditViewModel : PageViewModel
{
    private const int PageSize = 15;
    private string _entityType = "";
    private string _entityId = "";
    private string _actorId = "";
    private (string Type, string Entity, string Actor) _applied = ("", "", "");
    private int _page = 1;
    private string? _filterError;

    public override Section Section => Section.Audit;
    public override string Title => "Nhật ký hệ thống";

    public static readonly IReadOnlyDictionary<string, string> EntityLabels = new Dictionary<string, string>
    {
        ["InternshipPeriod"] = "Kỳ thực tập", ["InternshipOpportunity"] = "Vị trí", ["Opportunity"] = "Vị trí",
        ["Application"] = "Hồ sơ", ["InternshipApplication"] = "Hồ sơ", ["Placement"] = "Đợt thực tập",
        ["InternshipPlacement"] = "Đợt thực tập", ["User"] = "Tài khoản", ["Evaluation"] = "Đánh giá", ["ProgressEntry"] = "Nhật ký",
    };

    private static readonly Dictionary<string, (string Label, string Color, string Glyph)> Actions = new()
    {
        ["Created"] = ("Tạo mới", Ui.Blue, ""),
        ["Updated"] = ("Cập nhật", Ui.Dim, ""),
        ["Submitted"] = ("Nộp hồ sơ", Ui.Blue, ""),
        ["Withdrawn"] = ("Rút hồ sơ", Ui.Muted, ""),
        ["StartedReview"] = ("Bắt đầu xét", Ui.Amber, ""),
        ["Accepted"] = ("Duyệt nhận", Ui.Green, ""),
        ["Rejected"] = ("Từ chối", Ui.Red, ""),
        ["Published"] = ("Đăng tuyển", Ui.Green, ""),
        ["Opened"] = ("Mở kỳ", Ui.Green, ""),
        ["Closed"] = ("Đóng", Ui.Amber, ""),
        ["Archived"] = ("Lưu trữ", Ui.Muted, ""),
        ["DeadlineExtended"] = ("Gia hạn", Ui.Cyan, ""),
        ["Confirmed"] = ("Xác nhận", Ui.Cyan, ""),
        ["Cancelled"] = ("Hủy", Ui.Red, ""),
        ["Completed"] = ("Hoàn tất", Ui.Green, ""),
        ["Saved"] = ("Lưu đánh giá", Ui.Pink, ""),
        ["AwaitingEvaluation"] = ("Chuyển đánh giá", Ui.Pink, ""),
        ["SupervisorAssigned"] = ("Phân công hướng dẫn", Ui.Primary, ""),
        ["Activated"] = ("Mở khóa", Ui.Green, ""),
        ["Locked"] = ("Khóa", Ui.Red, ""),
    };

    public static StatusMeta ActionMeta(string action) =>
        Actions.TryGetValue(action, out var a) ? Ui.Pill(a.Label, a.Color, a.Glyph) : Ui.Pill(action, Ui.Dim, "");

    public IReadOnlyList<TypeOption> EntityTypes { get; } =
        new[] { "", "InternshipPeriod", "InternshipOpportunity", "Application", "Placement", "Evaluation", "User" }
            .Select(t => new TypeOption(t, t == "" ? "Tất cả" : EntityLabels.GetValueOrDefault(t, t))).ToList();

    public string EntityType { get => _entityType; set => Set(ref _entityType, value); }
    public string EntityId { get => _entityId; set { Set(ref _entityId, value); FilterError = null; } }
    public string ActorId { get => _actorId; set { Set(ref _actorId, value); FilterError = null; } }
    public string? FilterError { get => _filterError; set => Set(ref _filterError, value); }
    public bool HasFilter => _applied != ("", "", "");

    public ObservableCollection<DayGroup> Days { get; } = [];
    public bool IsEmpty => !IsLoading && !HasError && Days.Count == 0;
    public string EmptyText => HasFilter ? "Không có bản ghi khớp bộ lọc. Thử xóa bớt điều kiện." : "Chưa có hoạt động nào được ghi lại.";
    public int TotalPages { get; private set; } = 1;
    public string PageText => $"Trang {_page} / {TotalPages}";
    public bool ShowPager => TotalPages > 1;

    public ICommand ApplyCommand => new AsyncCommand(async () =>
    {
        Guid? Parse(string s) => string.IsNullOrWhiteSpace(s) ? Guid.Empty : Guid.TryParse(s.Trim(), out var g) ? g : null;
        if (Parse(EntityId) is null || Parse(ActorId) is null)
        {
            FilterError = "Mã phải là GUID đầy đủ.";
            return;
        }
        _applied = (EntityType, EntityId.Trim(), ActorId.Trim());
        _page = 1;
        await LoadAsync();
    });

    public ICommand ClearCommand => new AsyncCommand(async () =>
    {
        EntityType = "";
        EntityId = "";
        ActorId = "";
        _applied = ("", "", "");
        _page = 1;
        await LoadAsync();
    });

    public ICommand PrevCommand => new AsyncCommand(async () => { _page--; await LoadAsync(); }, () => _page > 1);
    public ICommand NextCommand => new AsyncCommand(async () => { _page++; await LoadAsync(); }, () => _page < TotalPages);

    protected override async Task OnLoadAsync()
    {
        if (IsStudent) throw new ApiException(403, "forbidden", "Bạn không có quyền xem nội dung này.");
        var res = await Api.SearchAuditAsync(
            _applied.Type == "" ? null : _applied.Type,
            _applied.Entity == "" ? null : Guid.Parse(_applied.Entity),
            _applied.Actor == "" ? null : Guid.Parse(_applied.Actor),
            _page, PageSize);
        TotalPages = Math.Max(1, res.TotalPages);
        Days.Clear();
        foreach (var g in res.Items.OrderByDescending(a => a.CreatedAtUtc).GroupBy(a => a.CreatedAtUtc.ToLocalTime().Date))
            Days.Add(new DayGroup(g.Key, g.Select(a => new Entry(a)).ToList()));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(HasFilter));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageText));
        OnPropertyChanged(nameof(ShowPager));
    }

    internal static void Copy(Guid id)
    {
        try
        {
            Clipboard.SetText(id.ToString());
            AppServices.Toast.Info("Đã sao chép mã", id.ToString());
        }
        catch
        {
            AppServices.Toast.Error("Không sao chép được");
        }
    }

    public sealed record TypeOption(string Value, string Label);

    public sealed class DayGroup(DateTime day, IReadOnlyList<Entry> items)
    {
        public string Label => day == DateTime.Today ? "Hôm nay" : day == DateTime.Today.AddDays(-1) ? "Hôm qua"
            : $"{Ui.Weekday(DateOnly.FromDateTime(day))}, {day:dd/MM/yyyy}";
        public string Count => $"{items.Count} hoạt động";
        public IReadOnlyList<Entry> Items { get; } = items;
    }

    public sealed class Entry(AuditLogResponse a)
    {
        public StatusMeta Meta { get; } = ActionMeta(a.Action);
        public string Time => a.CreatedAtUtc.ToLocalTime().ToString("HH:mm");
        public string Relative => Ui.Relative(a.CreatedAtUtc);
        public string FullTime => Ui.DateTime(a.CreatedAtUtc);
        public string Entity => EntityLabels.GetValueOrDefault(a.EntityType, a.EntityType);
        public string EntityShort => "#" + Ui.ShortId(a.EntityId);
        public string ActorShort => "#" + Ui.ShortId(a.ActorId);
        public string? Reason => a.Reason;
        public bool HasReason => !string.IsNullOrWhiteSpace(a.Reason);
        public string CopyEntityName => $"Sao chép mã {a.EntityId}";
        public string CopyActorName => $"Sao chép mã {a.ActorId}";
        public ICommand CopyEntityCommand => new RelayCommand(() => Copy(a.EntityId));
        public ICommand CopyActorCommand => new RelayCommand(() => Copy(a.ActorId));
    }
}
