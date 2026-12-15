using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Port of web/src/pages/Users.tsx (admin): search, role/status chips, paged table, lock/unlock, create user.</summary>
public sealed class UsersViewModel : PageViewModel
{
    private const int PageSize = 10;
    private List<UserResponse> _all = [];
    private string _role = "all";
    private string _active = "all";
    private string _search = "";
    private int _page = 1;

    public override Section Section => Section.Users;
    public override string Title => "Tài khoản";

    public ObservableCollection<Row> Rows { get; } = [];
    public bool IsEmpty => !IsLoading && !HasError && Rows.Count == 0;
    public bool HasRows => Rows.Count > 0;
    public int Page => _page;
    public int TotalPages { get; private set; } = 1;
    public string PageText => $"Trang {_page} / {TotalPages}";
    public bool ShowPager => TotalPages > 1;

    public string RoleFilter { get => _role; set { if (Set(ref _role, value)) _ = LoadAsync(); } }
    public string ActiveFilter { get => _active; set { if (Set(ref _active, value)) _ = LoadAsync(); } }
    public string Search { get => _search; set { if (Set(ref _search, value)) { _page = 1; Apply(); } } }

    public ICommand PrevCommand => new RelayCommand(() => { _page--; Apply(); }, () => _page > 1);
    public ICommand NextCommand => new RelayCommand(() => { _page++; Apply(); }, () => _page < TotalPages);
    public ICommand CreateCommand => new AsyncCommand(async () =>
    {
        if (await AppServices.Dialogs.ShowAsync(new UserCreateDialogViewModel())) await LoadAsync();
    });

    protected override async Task OnLoadAsync()
    {
        if (!IsAdmin) throw new ApiException(403, "forbidden", "Bạn không có quyền xem nội dung này.");
        UserRole? role = _role == "all" ? null : Enum.Parse<UserRole>(_role);
        bool? active = _active == "all" ? null : _active == "true";
        _all = (await Api.GetUsersAsync(role, active, 1, 200)).Items.ToList();
        _page = 1;
        Apply();
    }

    private void Apply()
    {
        var t = _search.Trim().ToLowerInvariant();
        var filtered = _all.Where(u => t.Length == 0 || u.FullName.ToLowerInvariant().Contains(t) || u.Email.ToLowerInvariant().Contains(t)).ToList();
        TotalPages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)PageSize));
        _page = Math.Clamp(_page, 1, TotalPages);
        Rows.Clear();
        foreach (var u in filtered.Skip((_page - 1) * PageSize).Take(PageSize)) Rows.Add(new Row(this, u));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageText));
        OnPropertyChanged(nameof(ShowPager));
    }

    internal async Task Toggle(UserResponse u)
    {
        var locking = u.IsActive;
        var (ok, reason) = await AppServices.Dialogs.ConfirmAsync(
            locking ? $"Khóa tài khoản {u.FullName}?" : $"Mở khóa {u.FullName}?",
            locking ? "Người dùng sẽ bị đăng xuất và không thể đăng nhập cho đến khi được mở khóa." : "Người dùng có thể đăng nhập lại ngay.",
            locking ? "Khóa tài khoản" : "Mở khóa", danger: locking, reasonLabel: "Lý do", reasonRequired: locking,
            reasonPlaceholder: locking ? "Ví dụ: Sinh viên đã tốt nghiệp" : "Không bắt buộc");
        if (!ok) return;
        UserResponse? res = null;
        if (await RunAsync(async () => res = await Api.SetUserStatusAsync(u.Id, !locking, string.IsNullOrWhiteSpace(reason) ? null : reason),
                locking ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản") && res is not null)
        {
            var i = _all.FindIndex(x => x.Id == res.Id);
            if (i >= 0) _all[i] = res;
            Apply();
        }
    }

    public sealed class Row(UsersViewModel owner, UserResponse u)
    {
        public UserResponse U { get; } = u;
        public string Name => U.FullName;
        public string Email => U.Email;
        public bool IsSelf => U.Id == AppServices.Session.User?.Id;
        public string SelfTag => IsSelf ? "(bạn)" : "";
        public Brush Avatar => U.IsActive ? Ui.HashGradient(U.FullName) : Ui.Gradient("#E7D5C7", "#2A2A40");
        public StatusMeta RoleMeta => Ui.Of(U.Role);
        public StatusMeta StatusMeta => U.IsActive ? Ui.Pill("Hoạt động", Ui.Green, "") : Ui.Pill("Đã khóa", Ui.Red, "");
        public string Created => Ui.Date(U.CreatedAtUtc);
        public string CreatedRelative => Ui.Relative(U.CreatedAtUtc);
        public string ActionLabel => U.IsActive ? "Khóa" : "Mở khóa";
        public string ActionGlyph => U.IsActive ? "" : "";
        public bool IsActive => U.IsActive;
        public string? ActionTip => IsSelf ? "Không thể tự khóa tài khoản của chính mình" : null;
        public string ActionName => $"{ActionLabel} {U.FullName}";
        public ICommand ToggleCommand => new AsyncCommand(() => owner.Toggle(U), () => !IsSelf);
    }
}
