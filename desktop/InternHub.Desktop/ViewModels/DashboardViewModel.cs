namespace InternHub.Desktop.ViewModels;

public sealed class DashboardViewModel : PageViewModel
{
    public override Section Section => Section.Dashboard;
    public override string Title => "Dashboard";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
