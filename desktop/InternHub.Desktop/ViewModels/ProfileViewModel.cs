namespace InternHub.Desktop.ViewModels;

public sealed class ProfileViewModel : PageViewModel
{
    public override Section Section => Section.Profile;
    public override string Title => "Profile";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
