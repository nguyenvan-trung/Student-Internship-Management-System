namespace InternHub.Desktop.ViewModels;

public sealed class PlacementsViewModel : PageViewModel
{
    public override Section Section => Section.Placements;
    public override string Title => "Placements";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
