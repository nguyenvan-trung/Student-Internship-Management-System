namespace InternHub.Desktop.ViewModels;

public sealed class ApplicationsViewModel : PageViewModel
{
    public override Section Section => Section.Applications;
    public override string Title => "Applications";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
