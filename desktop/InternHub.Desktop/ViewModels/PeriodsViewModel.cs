namespace InternHub.Desktop.ViewModels;

public sealed class PeriodsViewModel : PageViewModel
{
    public override Section Section => Section.Periods;
    public override string Title => "Periods";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
