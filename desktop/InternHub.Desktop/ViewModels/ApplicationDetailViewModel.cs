namespace InternHub.Desktop.ViewModels;

public sealed class ApplicationDetailViewModel(Guid id) : PageViewModel
{
    public Guid Id { get; } = id;
    public override Section Section => Section.Applications;
    public override string Title => "ApplicationDetail";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
