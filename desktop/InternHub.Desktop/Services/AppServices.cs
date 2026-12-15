using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;

namespace InternHub.Desktop.Services;

/// <summary>Tiny service locator: the app is small enough that DI would only add ceremony.</summary>
public static class AppServices
{
    public static Session Session { get; } = new();
    public static Navigator Nav { get; } = new();
    public static ToastService Toast { get; } = new();
    public static DialogService Dialogs { get; } = new();

    /// <summary>The API for the current mode (demo or live).</summary>
    public static IInternHubApi Api => Session.Api;

    /// <summary>Raised to play the confetti animation in the shell.</summary>
    public static event Action? CelebrateRequested;

    public static void Celebrate() => CelebrateRequested?.Invoke();
}

public enum ApiMode { Demo, Live }

/// <summary>Who is logged in and against which backend. Live sessions persist to %LOCALAPPDATA%\InternHub.</summary>
public sealed class Session : ObservableObject
{
    private static readonly string StorePath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InternHub", "session.json");

    private ApiMode _mode = ApiMode.Demo;
    private string _baseUrl = "http://localhost:5033";
    private AuthUser? _user;
    private string? _refreshToken;
    private HttpInternHubApi? _http;
    private readonly DemoInternHubApi _demo = new();

    public ApiMode Mode { get => _mode; private set => Set(ref _mode, value); }
    public string BaseUrl { get => _baseUrl; private set => Set(ref _baseUrl, value); }
    public AuthUser? User { get => _user; private set { if (Set(ref _user, value)) OnPropertyChanged(nameof(IsLoggedIn)); } }
    public bool IsLoggedIn => User is not null;
    public bool IsDemo => Mode == ApiMode.Demo;

    public IInternHubApi Api => Mode == ApiMode.Demo ? _demo : (_http ??= CreateHttp());

    /// <summary>Raised when the server rejects the refresh token (shell returns to login).</summary>
    public event Action? Expired;

    public DemoInternHubApi Demo => _demo;

    private HttpInternHubApi CreateHttp()
    {
        var h = new HttpInternHubApi(BaseUrl);
        h.TokensRefreshed += t =>
        {
            _refreshToken = t.RefreshToken;
            Application.Current.Dispatcher.Invoke(() => User = t.User);
            Save(h.AccessToken);
        };
        h.SessionExpired += () => Application.Current.Dispatcher.Invoke(() =>
        {
            ClearUser();
            Expired?.Invoke();
        });
        return h;
    }

    public void SetConnection(ApiMode mode, string baseUrl)
    {
        Mode = mode;
        if (!string.IsNullOrWhiteSpace(baseUrl) && baseUrl.Trim() != BaseUrl)
        {
            BaseUrl = baseUrl.Trim();
            _http = null;
        }
        OnPropertyChanged(nameof(IsDemo));
        Save(null);
    }

    public async Task<AuthUser> LoginAsync(string email, string password)
    {
        var t = await Api.LoginAsync(email.Trim(), password);
        _refreshToken = t.RefreshToken;
        User = t.User;
        if (Mode == ApiMode.Live) Save(t.AccessToken);
        return t.User;
    }

    public async Task LogoutAsync()
    {
        if (_refreshToken is not null)
        {
            try
            {
                await Api.LogoutAsync(_refreshToken);
            }
            catch
            {
                // Logging out locally is enough if the server is unreachable.
            }
        }
        ClearUser();
    }

    private void ClearUser()
    {
        _refreshToken = null;
        if (_http is not null)
        {
            _http.AccessToken = null;
            _http.RefreshToken = null;
        }
        User = null;
        Save(null);
    }

    // ------------------------------------------------------------ persistence

    private sealed record Stored(ApiMode Mode, string BaseUrl, string? AccessToken, string? RefreshToken, AuthUser? User);

    /// <summary>Restore the last connection and, for live mode, the signed-in user.</summary>
    public void Restore()
    {
        try
        {
            if (!File.Exists(StorePath)) return;
            var s = JsonSerializer.Deserialize<Stored>(File.ReadAllText(StorePath), HttpInternHubApi.Json);
            if (s is null) return;
            Mode = s.Mode;
            BaseUrl = s.BaseUrl;
            OnPropertyChanged(nameof(IsDemo));
            if (s.Mode == ApiMode.Live && s.RefreshToken is not null && s.User is not null)
            {
                var h = (HttpInternHubApi)Api;
                h.AccessToken = s.AccessToken;
                h.RefreshToken = s.RefreshToken;
                _refreshToken = s.RefreshToken;
                User = s.User;
            }
        }
        catch
        {
            // Corrupt file: start fresh.
        }
    }

    private void Save(string? accessToken)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
            var live = Mode == ApiMode.Live && User is not null;
            var s = new Stored(Mode, BaseUrl, live ? accessToken ?? _http?.AccessToken : null, live ? _refreshToken : null, live ? User : null);
            File.WriteAllText(StorePath, JsonSerializer.Serialize(s, HttpInternHubApi.Json));
        }
        catch
        {
            // Not being able to persist is not fatal.
        }
    }
}

/// <summary>Page navigation inside the shell, with a back stack.</summary>
public sealed class Navigator : ObservableObject
{
    private readonly Stack<object> _back = new();
    private object? _current;

    public object? Current { get => _current; private set => Set(ref _current, value); }
    public bool CanGoBack => _back.Count > 0;

    /// <summary>Raised with the navigation "section" key so the sidebar can highlight it.</summary>
    public event Action<object>? Navigated;

    public void Navigate(object page, bool root = false)
    {
        if (root) _back.Clear();
        else if (Current is not null) _back.Push(Current);
        Current = page;
        OnPropertyChanged(nameof(CanGoBack));
        Navigated?.Invoke(page);
        if (page is ViewModels.PageViewModel p) _ = p.LoadAsync();
    }

    public void Back()
    {
        if (_back.Count == 0) return;
        Current = _back.Pop();
        OnPropertyChanged(nameof(CanGoBack));
        if (Current is not null) Navigated?.Invoke(Current);
        if (Current is ViewModels.PageViewModel p) _ = p.LoadAsync();
    }

    public void Reset()
    {
        _back.Clear();
        Current = null;
        OnPropertyChanged(nameof(CanGoBack));
    }
}

public enum ToastKind { Success, Error, Info }

public sealed class ToastItem(ToastKind kind, string title, string? text)
{
    public ToastKind Kind { get; } = kind;
    public string Title { get; } = title;
    public string? Text { get; } = text;
    public bool HasText => !string.IsNullOrWhiteSpace(Text);
    public string Glyph => Kind switch { ToastKind.Success => "", ToastKind.Error => "", _ => "" };
    public System.Windows.Media.Brush Color => Ui.Brush(Kind switch { ToastKind.Success => "#10B981", ToastKind.Error => "#F43F5E", _ => "#3B82F6" });
    public double Seconds => Kind == ToastKind.Error ? 6 : 4;
}

public sealed class ToastService
{
    public ObservableCollection<ToastItem> Items { get; } = [];

    public void Success(string title, string? text = null) => Show(ToastKind.Success, title, text);
    public void Error(string title, string? text = null) => Show(ToastKind.Error, title, text);
    public void Info(string title, string? text = null) => Show(ToastKind.Info, title, text);

    public void Show(ToastKind kind, string title, string? text)
    {
        var d = Application.Current?.Dispatcher;
        if (d is null) return;
        d.Invoke(() =>
        {
            var item = new ToastItem(kind, title, text);
            Items.Add(item);
            while (Items.Count > 4) Items.RemoveAt(0);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(item.Seconds) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                Items.Remove(item);
            };
            timer.Start();
        });
    }
}
