using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using InternHub.Desktop.Models;
using InternHub.Desktop.ViewModels;

namespace InternHub.Desktop.Services;

/// <summary>
/// Dev tool: <c>InternHub.exe --shot out.png [--as student|coordinator|admin] [--page Opportunities] [--open first] [--wait 2.5]</c>
/// signs in to the demo backend, opens a page, renders the window to a PNG and exits. Used to check screens without driving the UI.
/// </summary>
public static class Snapshot
{
    public static bool TryRun(string[] args, Window window)
    {
        string? Arg(string name)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        var path = Arg("--shot");
        if (path is null) return false;
        var role = Arg("--as");
        var page = Arg("--page");
        var open = Arg("--open");
        var wait = double.TryParse(Arg("--wait"), System.Globalization.CultureInfo.InvariantCulture, out var w) ? w : 2.5;

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -4000;
        window.Top = 0;
        window.ShowActivated = false;
        window.Loaded += async (_, _) =>
        {
            try
            {
                if (role is not null)
                {
                    AppServices.Session.SetConnection(ApiMode.Demo, AppServices.Session.BaseUrl);
                    var acc = DemoAccounts.All.First(a => a.Email.StartsWith(role switch { "admin" => "admin", "coordinator" => "coord", _ => "student" }));
                    await AppServices.Session.LoginAsync(acc.Email, acc.Password);
                    await Task.Delay(400);
                    if (page is not null)
                    {
                        var t = typeof(PageViewModel).Assembly.GetType($"InternHub.Desktop.ViewModels.{page}ViewModel");
                        if (t is not null && t.GetConstructor(Type.EmptyTypes) is not null)
                            AppServices.Nav.Navigate((PageViewModel)Activator.CreateInstance(t)!, root: true);
                        else if (t is not null)
                            AppServices.Nav.Navigate((PageViewModel)Activator.CreateInstance(t, await FirstId(page))!, root: true);
                    }
                    if (open == "palette") AppServices.Dialogs.ShowAsync(new CommandPaletteDialogViewModel([]))
                        .ContinueWith(_ => { });
                }
                await Task.Delay(TimeSpan.FromSeconds(wait));
                Save(window, path);
            }
            catch (Exception e)
            {
                File.WriteAllText(path + ".error.txt", e.ToString());
            }
            Application.Current.Shutdown();
        };
        return true;
    }

    private static async Task<Guid> FirstId(string page)
    {
        var api = AppServices.Api;
        return page switch
        {
            "OpportunityDetail" => (await api.SearchOpportunitiesAsync(new OpportunitySearch())).Items[0].Id,
            "ApplicationDetail" => (await api.GetApplicationsAsync(null, null, null, 1, 20)).Items[0].Id,
            "PlacementDetail" => (await api.GetPlacementsAsync(null, null, 1, 20)).Items[0].Id,
            _ => Guid.Empty,
        };
    }

    private static void Save(Window window, string path)
    {
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        var el = (FrameworkElement)window.Content;
        var dpi = VisualTreeHelper.GetDpi(window);
        var bmp = new RenderTargetBitmap((int)(el.ActualWidth * dpi.DpiScaleX), (int)(el.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle((Brush)Application.Current.FindResource("BgBrush"), null, new Rect(0, 0, el.ActualWidth, el.ActualHeight));
            dc.DrawRectangle(new VisualBrush(el), null, new Rect(0, 0, el.ActualWidth, el.ActualHeight));
        }
        bmp.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var fs = File.Create(path);
        enc.Save(fs);
    }
}
