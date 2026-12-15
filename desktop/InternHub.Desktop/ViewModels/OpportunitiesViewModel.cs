namespace InternHub.Desktop.ViewModels;

public sealed class OpportunitiesViewModel : PageViewModel
{
    public override Section Section => Section.Opportunities;
    public override string Title => "Opportunities";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
