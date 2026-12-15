namespace InternHub.Desktop.ViewModels;

public sealed class OpportunityDetailViewModel(Guid id) : PageViewModel
{
    public Guid Id { get; } = id;
    public override Section Section => Section.Opportunities;
    public override string Title => "OpportunityDetail";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
