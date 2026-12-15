namespace InternHub.Desktop.ViewModels;

public sealed class UsersViewModel : PageViewModel
{
    public override Section Section => Section.Users;
    public override string Title => "Users";
    protected override Task OnLoadAsync() => Task.CompletedTask;
}
