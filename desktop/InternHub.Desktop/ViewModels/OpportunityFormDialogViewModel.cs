using System.Windows.Input;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Create / edit an opportunity (coordinator). Port of OpportunityFormDrawer (web/src/components/opp.tsx).</summary>
public sealed class OpportunityFormDialogViewModel : DialogViewModel
{
    private readonly OpportunityResponse? _editing;
    private OppPeriodOption? _period;
    private string _title = "", _organization = "", _location = "", _field = "", _description = "", _requirements = "", _quota = "1";
    private string? _periodError, _titleError, _organizationError, _locationError, _fieldError, _quotaError, _descriptionError, _requirementsError;

    public OpportunityFormDialogViewModel(IReadOnlyList<PeriodResponse> periods, OpportunityResponse? editing)
    {
        _editing = editing;
        Title = editing is null ? "Đăng vị trí thực tập" : "Chỉnh sửa vị trí";
        Subtitle = editing is null ? "Vị trí mới được lưu ở trạng thái nháp cho tới khi bạn công bố." : editing.Organization;
        var usable = periods.Where(p => p.Status is PeriodStatus.Draft or PeriodStatus.Open)
            .OrderByDescending(p => p.Status == PeriodStatus.Open).ThenByDescending(p => p.StartDateUtc).ToList();
        PeriodOptions = usable.Select(p => new OppPeriodOption(p.Id, $"{p.Name} ({(p.Status == PeriodStatus.Open ? "Đang mở" : "Nháp")})")).ToList();
        if (editing is not null)
        {
            _title = editing.Title;
            _organization = editing.Organization;
            _location = editing.Location;
            _field = editing.Field;
            _description = editing.Description;
            _requirements = editing.Requirements;
            _quota = editing.Quota.ToString();
        }
        else
        {
            _period = PeriodOptions.FirstOrDefault();
        }
    }

    public override double Width => 600;

    public bool IsCreate => _editing is null;
    public string SaveLabel => IsCreate ? "Tạo vị trí" : "Lưu thay đổi";
    public string? QuotaHint => _editing is null ? null : $"Không nhỏ hơn số đã nhận ({_editing.AcceptedCount}).";
    public bool HasNoPeriods => IsCreate && PeriodOptions.Count == 0;

    public IReadOnlyList<OppPeriodOption> PeriodOptions { get; }
    public OppPeriodOption? SelectedPeriod { get => _period; set { Set(ref _period, value); PeriodError = null; } }

    public string FormTitle { get => _title; set { Set(ref _title, value); TitleError = null; } }
    public string Organization { get => _organization; set { Set(ref _organization, value); OrganizationError = null; } }
    public string Location { get => _location; set { Set(ref _location, value); LocationError = null; } }
    public string Field { get => _field; set { Set(ref _field, value); FieldError = null; } }
    public string Quota { get => _quota; set { Set(ref _quota, value); QuotaError = null; } }
    public string Description { get => _description; set { Set(ref _description, value); DescriptionError = null; OnPropertyChanged(nameof(DescriptionCount)); } }
    public string Requirements { get => _requirements; set { Set(ref _requirements, value); RequirementsError = null; OnPropertyChanged(nameof(RequirementsCount)); } }
    public string DescriptionCount => $"{_description.Length}/4000";
    public string RequirementsCount => $"{_requirements.Length}/4000";

    public string? PeriodError { get => _periodError; set => Set(ref _periodError, value); }
    public string? TitleError { get => _titleError; set => Set(ref _titleError, value); }
    public string? OrganizationError { get => _organizationError; set => Set(ref _organizationError, value); }
    public string? LocationError { get => _locationError; set => Set(ref _locationError, value); }
    public string? FieldError { get => _fieldError; set => Set(ref _fieldError, value); }
    public string? QuotaError { get => _quotaError; set => Set(ref _quotaError, value); }
    public string? DescriptionError { get => _descriptionError; set => Set(ref _descriptionError, value); }
    public string? RequirementsError { get => _requirementsError; set => Set(ref _requirementsError, value); }

    public OpportunityResponse? Saved { get; private set; }

    public ICommand SaveCommand => new AsyncCommand(SaveAsync);

    private async Task SaveAsync()
    {
        var ok = true;
        if (IsCreate && _period?.Id is null) { PeriodError = "Chọn kỳ thực tập."; ok = false; }
        if (string.IsNullOrWhiteSpace(_title)) { TitleError = "Vui lòng nhập tên vị trí."; ok = false; }
        if (string.IsNullOrWhiteSpace(_organization)) { OrganizationError = "Vui lòng nhập đơn vị."; ok = false; }
        if (string.IsNullOrWhiteSpace(_location)) { LocationError = "Vui lòng nhập địa điểm."; ok = false; }
        if (string.IsNullOrWhiteSpace(_field)) { FieldError = "Vui lòng nhập lĩnh vực."; ok = false; }
        if (!int.TryParse(_quota.Trim(), out var quota) || quota < 1) { QuotaError = "Chỉ tiêu tối thiểu là 1."; ok = false; }
        if (!ok) return;

        try
        {
            if (_editing is null)
            {
                Saved = await AppServices.Api.CreateOpportunityAsync(new OpportunityCreateInput(
                    _period!.Id!.Value, _title.Trim(), _organization.Trim(), _location.Trim(), _field.Trim(), _description, _requirements, quota));
                AppServices.Toast.Success("Đã tạo vị trí ở trạng thái nháp", "Công bố để sinh viên có thể ứng tuyển.");
            }
            else
            {
                Saved = await AppServices.Api.UpdateOpportunityAsync(_editing.Id, new OpportunityInput(
                    _title.Trim(), _organization.Trim(), _location.Trim(), _field.Trim(), _description, _requirements, quota));
                AppServices.Toast.Success("Đã cập nhật vị trí");
            }
            Close(true);
        }
        catch (ApiException e)
        {
            PeriodError = e.FieldError("periodId") ?? PeriodError;
            TitleError = e.FieldError("title");
            OrganizationError = e.FieldError("organization");
            LocationError = e.FieldError("location");
            FieldError = e.FieldError("field");
            QuotaError = e.FieldError("quota");
            DescriptionError = e.FieldError("description");
            RequirementsError = e.FieldError("requirements");
            AppServices.Toast.Error("Chưa lưu được vị trí", e.Message);
        }
    }
}
