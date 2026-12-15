using System.Windows;
using System.Windows.Threading;
using InternHub.Desktop.Services;

namespace InternHub.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;
        var shot = e.Args.Contains("--shot");
        if (!shot) AppServices.Session.Restore();
        var window = new MainWindow();
        Snapshot.TryRun(e.Args, window);
        window.Show();
    }

    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        System.IO.File.AppendAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "internhub-errors.log"), e.Exception + "\n\n");
        // Never crash on a stray error: show it and keep the app usable.
        AppServices.Toast.Error("Đã có lỗi xảy ra", e.Exception.Message);
        e.Handled = true;
    }
}
