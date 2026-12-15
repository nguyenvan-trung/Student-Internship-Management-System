using System.Windows.Input;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Assign / change the company supervisor of a placement (coordinator).</summary>
public sealed class PlacementSupervisorDialogViewModel : DialogViewModel
{
    private readonly Guid _placementId;
    private string _name;
    private string _contact;
    private string? _nameError;
    private string? _contactError;

    public PlacementSupervisorDialogViewModel(PlacementResponse p)
    {
        _placementId = p.Id;
        _name = p.SupervisorName ?? "";
        _contact = p.SupervisorContact ?? "";
        Title = "Người hướng dẫn";
        Subtitle = "Người phụ trách sinh viên tại doanh nghiệp.";
        SaveCommand = new AsyncCommand(Save);
    }

    public override double Width => 480;

    public string Name { get => _name; set { Set(ref _name, value); NameError = null; } }
    public string Contact { get => _contact; set { Set(ref _contact, value); ContactError = null; } }
    public string? NameError { get => _nameError; set => Set(ref _nameError, value); }
    public string? ContactError { get => _contactError; set => Set(ref _contactError, value); }

    public ICommand SaveCommand { get; }

    private async Task Save()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            NameError = "Nhập tên người hướng dẫn.";
            return;
        }
        try
        {
            await AppServices.Api.AssignSupervisorAsync(_placementId, Name.Trim(), Contact.Trim());
            AppServices.Toast.Success("Đã cập nhật người hướng dẫn", Name.Trim());
            Close(true);
        }
        catch (ApiException e) when (e.Errors is not null)
        {
            NameError = e.FieldError("supervisorName");
            ContactError = e.FieldError("supervisorContact");
            if (NameError is null && ContactError is null) AppServices.Toast.Error("Không lưu được", e.Message);
        }
        catch (Exception e)
        {
            AppServices.Toast.Error("Không lưu được", e.Message);
        }
    }
}
