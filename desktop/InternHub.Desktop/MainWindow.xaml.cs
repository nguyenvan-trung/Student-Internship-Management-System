using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using InternHub.Desktop.Services;
using InternHub.Desktop.ViewModels;

namespace InternHub.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        // Fit small / high-DPI screens: never start taller or wider than the work area.
        var area = SystemParameters.WorkArea;
        Width = Math.Min(Width, area.Width * 0.94);
        Height = Math.Min(Height, area.Height * 0.94);
        MinWidth = Math.Min(MinWidth, Width);
        MinHeight = Math.Min(MinHeight, Height);
        var session = AppServices.Session;
        session.PropertyChanged += OnSessionChanged;
        session.Expired += () => AppServices.Toast.Error("Phiên đăng nhập đã hết hạn", "Vui lòng đăng nhập lại.");
        AppServices.CelebrateRequested += () => Confetti.Burst();
        StateChanged += (_, _) => MaxButton.Content = WindowState == WindowState.Maximized ? "" : "";
        PreviewKeyDown += OnKey;
        ShowRoot();
    }

    private void OnSessionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Session.User)) ShowRoot();
        if (e.PropertyName is nameof(Session.Mode)) UpdateMode();
    }

    private void ShowRoot()
    {
        UpdateMode();
        AppServices.Nav.Reset();
        Host.Model = AppServices.Session.IsLoggedIn ? new ShellViewModel() : new LoginViewModel();
    }

    private void UpdateMode() => ModeLabel.Text = AppServices.Session.IsDemo ? "· Chế độ Demo" : $"· {AppServices.Session.BaseUrl}";

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && AppServices.Dialogs.Stack.Count > 0)
        {
            AppServices.Dialogs.CancelTop();
            e.Handled = true;
        }
        else if (e.Key == Key.K && Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && Host.Model is ShellViewModel shell)
        {
            shell.OpenPaletteCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnMaximize(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void OnClose(object sender, RoutedEventArgs e) => Close();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // Keep the maximized window inside the work area (WindowChrome otherwise overflows by the resize border).
        StateChanged += (_, _) => Root.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
    }
}
