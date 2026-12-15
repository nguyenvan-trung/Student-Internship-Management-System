using System.Text.RegularExpressions;
using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Account page (port of web/src/pages/Profile.tsx): who am I, data source, demo reset, logout.</summary>
public sealed class ProfileViewModel : PageViewModel
{
    public override Section Section => Section.Profile;
    public override string Title => "Thông tin cá nhân";

    private AuthUser _user = AppServices.Session.User!;
    private string _baseUrl = AppServices.Session.BaseUrl;

    public AuthUser User { get => _user; private set { Set(ref _user, value); OnPropertyChanged(nameof(DisplayName)); } }
    public string DisplayName => Regex.Replace(User.FullName, @"\s*\(.*\)", "");
    public StatusMeta RoleMeta => Ui.Of(User.Role);
    public Brush RoleGradient { get; }
    public Brush HeaderGlow { get; }
    public StatusMeta ActivePill { get; } = Ui.Pill("Đang hoạt động", Ui.Green, "");

    public bool IsDemo => AppServices.Session.IsDemo;
    public bool IsLive => !IsDemo;
    public string SessionText => IsDemo ? "Demo · dữ liệu trong bộ nhớ" : "Máy chủ thật · tự gia hạn";
    public string ConnectedText => $"Đang kết nối {AppServices.Session.BaseUrl}";

    /// <summary>API address used when switching to the real server (editable only in demo mode, like the web app).</summary>
    public string BaseUrl { get => _baseUrl; set => Set(ref _baseUrl, value); }

    /// <summary>Segmented control: setting it asks to switch, logs out and changes the connection.</summary>
    public bool DemoSelected
    {
        get => IsDemo;
        set { if (value && !IsDemo) _ = SwitchModeAsync(ApiMode.Demo); }
    }

    public bool LiveSelected
    {
        get => IsLive;
        set { if (value && IsDemo) _ = SwitchModeAsync(ApiMode.Live); }
    }

    public ICommand ResetDemoCommand { get; }
    public ICommand LogoutCommand { get; }

    public ProfileViewModel()
    {
        var (a, b) = Ui.RoleGradient(User.Role);
        RoleGradient = Ui.Gradient(a, b);
        var g = new LinearGradientBrush
        {
            StartPoint = new System.Windows.Point(0, 0),
            EndPoint = new System.Windows.Point(1, 1),
            GradientStops =
            {
                new GradientStop(((SolidColorBrush)Ui.Brush(a, 0.45)).Color, 0),
                new GradientStop(((SolidColorBrush)Ui.Brush(b, 0.30)).Color, 0.55),
                new GradientStop(Colors.Transparent, 1),
            },
        };
        g.Freeze();
        HeaderGlow = g;

        ResetDemoCommand = new AsyncCommand(ResetDemoAsync);
        LogoutCommand = new AsyncCommand(async () =>
        {
            // Same flow as ShellViewModel.LogoutCommand.
            var (ok, _) = await AppServices.Dialogs.ConfirmAsync("Đăng xuất?", "Bạn sẽ cần đăng nhập lại để tiếp tục.", "Đăng xuất");
            if (!ok) return;
            await AppServices.Session.LogoutAsync();
            AppServices.Toast.Info("Đã đăng xuất");
        });
    }

    protected override async Task OnLoadAsync()
    {
        User = await Api.GetMeAsync();
        OnPropertyChanged(nameof(RoleMeta));
    }

    private async Task ResetDemoAsync()
    {
        var (ok, _) = await AppServices.Dialogs.ConfirmAsync(
            "Khôi phục dữ liệu demo?",
            "Mọi thay đổi bạn đã làm trong chế độ Demo sẽ mất và bạn sẽ được đăng xuất.",
            "Khôi phục",
            danger: true);
        if (!ok) return;
        AppServices.Session.Demo.Reset();
        await AppServices.Session.LogoutAsync();
        AppServices.Toast.Success("Đã khôi phục dữ liệu demo");
    }

    private async Task SwitchModeAsync(ApiMode mode)
    {
        var (ok, _) = await AppServices.Dialogs.ConfirmAsync(
            mode == ApiMode.Live ? "Chuyển sang máy chủ thật?" : "Chuyển sang chế độ Demo?",
            "Bạn sẽ được đăng xuất và cần đăng nhập lại với nguồn dữ liệu mới.",
            "Chuyển");
        if (!ok)
        {
            // Snap the segmented control back.
            OnPropertyChanged(nameof(DemoSelected));
            OnPropertyChanged(nameof(LiveSelected));
            return;
        }
        await AppServices.Session.LogoutAsync();
        AppServices.Session.SetConnection(mode, BaseUrl);
    }
}
