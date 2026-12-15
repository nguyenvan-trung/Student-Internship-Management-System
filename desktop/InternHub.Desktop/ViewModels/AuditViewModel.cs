namespace InternHub.Desktop.ViewModels;

public sealed class AuditViewModel : PageViewModel
{
    public override Section Section => Section.Audit;
    public override string Title => "Audit";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
