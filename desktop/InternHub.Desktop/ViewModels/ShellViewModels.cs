using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/* ===================================================================== Login */

public sealed class LoginViewModel : ObservableObject
{
    private string _email = "";
    private string _password = "";
    private string? _emailError;
    private string? _passwordError;
    private string? _formError;
    private string? _busyKey;
    private string _baseUrl = AppServices.Session.BaseUrl;

    public string Email { get => _email; set { Set(ref _email, value); EmailError = null; FormError = null; } }
    public string Password { get => _password; set { Set(ref _password, value); PasswordError = null; FormError = null; } }
    public string? EmailError { get => _emailError; set => Set(ref _emailError, value); }
    public string? PasswordError { get => _passwordError; set => Set(ref _passwordError, value); }
    public string? FormError { get => _formError; set => Set(ref _formError, value); }
    public string? BusyKey { get => _busyKey; private set { Set(ref _busyKey, value); OnPropertyChanged(nameof(IsBusy)); } }
    public bool IsBusy => BusyKey is not null;

    public bool IsDemo
    {
        get => AppServices.Session.IsDemo;
        set
        {
            AppServices.Session.SetConnection(value ? ApiMode.Demo : ApiMode.Live, BaseUrl);
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsLive));
        }
    }

    public bool IsLive { get => !IsDemo; set => IsDemo = !value; }
    public string BaseUrl { get => _baseUrl; set => Set(ref _baseUrl, value); }

    public IReadOnlyList<DemoCard> DemoCards { get; }

    public ICommand LoginCommand { get; }
    public ICommand ApplyUrlCommand { get; }

    public LoginViewModel()
    {
        LoginCommand = new AsyncCommand(() => DoLogin(Email, Password, "form"), () => !IsBusy);
        ApplyUrlCommand = new RelayCommand(() => AppServices.Session.SetConnection(ApiMode.Live, BaseUrl));
        DemoCards = DemoAccounts.All.Select(a => new DemoCard(a, this)).ToList();
    }

    internal async Task DoLogin(string email, string password, string key)
    {
        EmailError = string.IsNullOrWhiteSpace(email) ? "Nhập email trường cấp."
            : !email.Contains('@') || !email.Contains('.') ? "Email chưa đúng định dạng." : null;
        PasswordError = string.IsNullOrEmpty(password) ? "Nhập mật khẩu." : null;
        if (EmailError is not null || PasswordError is not null) return;
        BusyKey = key;
        try
        {
            if (IsLive) AppServices.Session.SetConnection(ApiMode.Live, BaseUrl);
            var u = await AppServices.Session.LoginAsync(email, password);
            AppServices.Toast.Success($"Xin chào, {System.Text.RegularExpressions.Regex.Replace(u.FullName, @"\s*\(.*\)", "")}!", Ui.Of(u.Role).Label);
        }
        catch (ApiException e)
        {
            FormError = e.Message;
            EmailError = e.FieldError("email");
        }
        catch (Exception e)
        {
            FormError = e.Message;
        }
        finally
        {
            BusyKey = null;
        }
    }

    public sealed class DemoCard(DemoAccounts.Account account, LoginViewModel owner) : ObservableObject
    {
        public string Label => account.Label;
        public string Handle => account.Email.Split('@')[0];
        public string Glyph => account.Glyph;
        public Brush Gradient { get; } = Ui.Gradient(account.ColorA, account.ColorB);
        public string AutomationName => $"Đăng nhập với vai trò {account.Label}";

        public ICommand Command => new AsyncCommand(async () =>
        {
            owner.Email = account.Email;
            owner.Password = account.Password;
            await owner.DoLogin(account.Email, account.Password, account.Email);
        }, () => !owner.IsBusy);
    }
}

/* ===================================================================== Shell */

public sealed class NavItem : ObservableObject
{
    private bool _isActive;

    public required Section Section { get; init; }
    public required string Label { get; init; }
    public required string Glyph { get; init; }
    public required Func<PageViewModel> Create { get; init; }
    public bool IsActive { get => _isActive; set => Set(ref _isActive, value); }
    public ICommand Command => new RelayCommand(() => AppServices.Nav.Navigate(Create(), root: true));
}

public sealed class ShellViewModel : ObservableObject
{
    private bool _collapsed;

    public ObservableCollection<NavItem> Items { get; } = [];
    public Navigator Nav => AppServices.Nav;
    public AuthUser User => AppServices.Session.User!;
    public StatusMeta Role => Ui.Of(User.Role);
    public Brush RoleGradient { get; }
    public string Name => User.FullName;
    public bool IsDemo => AppServices.Session.IsDemo;

    public bool Collapsed
    {
        get => _collapsed;
        set { Set(ref _collapsed, value); OnPropertyChanged(nameof(SidebarWidth)); }
    }

    public double SidebarWidth => Collapsed ? 84 : 264;

    public ICommand ToggleCommand => new RelayCommand(() => Collapsed = !Collapsed);
    public ICommand OpenPaletteCommand => new RelayCommand(() => _ = AppServices.Dialogs.ShowAsync(new CommandPaletteDialogViewModel(Items)));
    public ICommand ProfileCommand => new RelayCommand(() => AppServices.Nav.Navigate(new ProfileViewModel(), root: true));
    public ICommand BackCommand => new RelayCommand(() => AppServices.Nav.Back());

    public ICommand LogoutCommand => new AsyncCommand(async () =>
    {
        var (ok, _) = await AppServices.Dialogs.ConfirmAsync("Đăng xuất?", "Bạn sẽ cần đăng nhập lại để tiếp tục.", "Đăng xuất");
        if (ok) await AppServices.Session.LogoutAsync();
    });

    public ShellViewModel()
    {
        var (a, b) = Ui.RoleGradient(User.Role);
        RoleGradient = Ui.Gradient(a, b);
        var r = User.Role;
        var s = r == UserRole.Student;
        var c = r == UserRole.InternshipCoordinator;
        var ad = r == UserRole.SystemAdministrator;

        void Add(bool show, Section sec, string label, string glyph, Func<PageViewModel> create)
        {
            if (show) Items.Add(new NavItem { Section = sec, Label = label, Glyph = glyph, Create = create });
        }

        Add(true, Section.Dashboard, "Tổng quan", "", () => new DashboardViewModel());
        Add(true, Section.Opportunities, "Vị trí thực tập", "", () => new OpportunitiesViewModel());
        Add(s || c, Section.Applications, "Hồ sơ ứng tuyển", "", () => new ApplicationsViewModel());
        Add(s || c, Section.Placements, "Đợt thực tập", "", () => new PlacementsViewModel());
        Add(c || ad, Section.Periods, "Kỳ thực tập", "", () => new PeriodsViewModel());
        Add(ad, Section.Users, "Tài khoản", "", () => new UsersViewModel());
        Add(c || ad, Section.Audit, "Nhật ký hệ thống", "", () => new AuditViewModel());
        Add(true, Section.Profile, "Cá nhân", "", () => new ProfileViewModel());

        AppServices.Nav.Navigated += OnNavigated;
        AppServices.Nav.Navigate(new DashboardViewModel(), root: true);
    }

    private void OnNavigated(object page)
    {
        if (page is not PageViewModel p) return;
        foreach (var i in Items) i.IsActive = i.Section == p.Section;
    }
}

/* ===================================================================== Command palette */

public sealed class PaletteItem(string label, string? hint, string glyph, string group, Action run)
{
    public string Label { get; } = label;
    public string? Hint { get; } = hint;
    public bool HasHint => !string.IsNullOrEmpty(Hint);
    public string Glyph { get; } = glyph;
    public string Group { get; } = group;
    public Action Run { get; } = run;
    public string Search { get; } = CommandPaletteDialogViewModel.Normalize($"{label} {hint}");
}

public sealed class CommandPaletteDialogViewModel : DialogViewModel
{
    private readonly List<PaletteItem> _all = [];
    private string _query = "";
    private PaletteItem? _selected;

    public ObservableCollection<PaletteItem> Results { get; } = [];
    public override double Width => 640;

    public string Query { get => _query; set { Set(ref _query, value); Filter(); } }
    public PaletteItem? Selected { get => _selected; set => Set(ref _selected, value); }
    public bool IsEmpty => Results.Count == 0;

    public ICommand RunCommand => new RelayCommand(p => Execute(p as PaletteItem ?? Selected));
    public ICommand MoveCommand => new RelayCommand(p =>
    {
        if (Results.Count == 0) return;
        var i = Selected is null ? -1 : Results.IndexOf(Selected);
        i = Math.Clamp(i + (p as string == "up" ? -1 : 1), 0, Results.Count - 1);
        Selected = Results[i];
    });

    public CommandPaletteDialogViewModel(IEnumerable<NavItem> nav)
    {
        Title = "Tìm nhanh";
        Subtitle = "Trang, vị trí thực tập và thao tác — gõ không dấu cũng được.";
        foreach (var n in nav) _all.Add(new PaletteItem(n.Label, null, n.Glyph, "Trang", () => n.Command.Execute(null)));
        Filter();
        _ = LoadOpportunities();
    }

    private async Task LoadOpportunities()
    {
        try
        {
            var page = await AppServices.Api.SearchOpportunitiesAsync(new OpportunitySearch(PageSize: 100));
            foreach (var o in page.Items)
                _all.Add(new PaletteItem(o.Title, $"{o.Organization} · {o.Location}", Ui.FieldGlyph(o.Field), "Vị trí thực tập",
                    () => AppServices.Nav.Navigate(new OpportunityDetailViewModel(o.Id))));
            Filter();
        }
        catch
        {
            // Palette still works for pages.
        }
    }

    private void Execute(PaletteItem? item)
    {
        if (item is null) return;
        Close(true);
        item.Run();
    }

    private void Filter()
    {
        var q = Normalize(Query.Trim());
        Results.Clear();
        foreach (var i in _all.Where(i => q.Length == 0 ? i.Group != "Vị trí thực tập" || _all.IndexOf(i) < 14 : i.Search.Contains(q)).Take(30))
            Results.Add(i);
        Selected = Results.FirstOrDefault();
        OnPropertyChanged(nameof(IsEmpty));
    }

    /// <summary>Lower-case, strip Vietnamese diacritics (đ → d) for accent-insensitive search.</summary>
    public static string Normalize(string s)
    {
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var ch in d)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
        return sb.ToString().Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();
    }
}
