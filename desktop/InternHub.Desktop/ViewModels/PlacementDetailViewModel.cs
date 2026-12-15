namespace InternHub.Desktop.ViewModels;

public sealed class PlacementDetailViewModel(Guid id) : PageViewModel
{
    public Guid Id { get; } = id;
    public override Section Section => Section.Placements;
    public override string Title => "PlacementDetail";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
