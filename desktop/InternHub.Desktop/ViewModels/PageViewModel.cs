using System.Windows.Input;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Sidebar sections; a page reports which one it belongs to so the sidebar can highlight it.</summary>
public enum Section { Dashboard, Opportunities, Applications, Placements, Periods, Users, Audit, Profile }

/// <summary>
/// Base for every page. Views are found by convention: ViewModels.FooViewModel → Views.FooView.
/// Override <see cref="OnLoadAsync"/>; loading / error / forbidden states are handled here.
/// </summary>
public abstract class PageViewModel : ObservableObject
{
    private bool _isLoading;
    private string? _error;
    private bool _isForbidden;
    private bool _loadedOnce;

    public abstract Section Section { get; }
    public abstract string Title { get; }

    public bool IsLoading { get => _isLoading; private set { Set(ref _isLoading, value); OnPropertyChanged(nameof(ShowSkeleton)); } }
    public string? Error { get => _error; private set { Set(ref _error, value); OnPropertyChanged(nameof(HasError)); } }
    public bool HasError => Error is not null;
    public bool IsForbidden { get => _isForbidden; private set => Set(ref _isForbidden, value); }

    /// <summary>True only for the first load, so reloads keep the current content on screen.</summary>
    public bool ShowSkeleton => IsLoading && !_loadedOnce;

    public ICommand RetryCommand => new AsyncCommand(LoadAsync);
    public ICommand BackCommand => new RelayCommand(() => AppServices.Nav.Back());

    protected static IInternHubApi Api => AppServices.Api;
    protected static AuthUser Me => AppServices.Session.User!;
    protected static bool IsStudent => AppServices.Session.User?.Role == UserRole.Student;
    protected static bool IsCoordinator => AppServices.Session.User?.Role == UserRole.InternshipCoordinator;
    protected static bool IsAdmin => AppServices.Session.User?.Role == UserRole.SystemAdministrator;

    public async Task LoadAsync()
    {
        IsLoading = true;
        Error = null;
        IsForbidden = false;
        try
        {
            await OnLoadAsync();
            _loadedOnce = true;
        }
        catch (ApiException e) when (e.Status == 403)
        {
            IsForbidden = true;
            Error = "Bạn không có quyền xem nội dung này.";
        }
        catch (Exception e)
        {
            Error = e.Message;
        }
        finally
        {
            IsLoading = false;
            OnPropertyChanged(nameof(ShowSkeleton));
        }
    }

    protected abstract Task OnLoadAsync();

    /// <summary>Run an action with toast feedback; returns false when it failed.</summary>
    protected static async Task<bool> RunAsync(Func<Task> action, string? success = null, string? successText = null)
    {
        try
        {
            await action();
            if (success is not null) AppServices.Toast.Success(success, successText);
            return true;
        }
        catch (Exception e)
        {
            AppServices.Toast.Error("Không thực hiện được", e.Message);
            return false;
        }
    }
}
