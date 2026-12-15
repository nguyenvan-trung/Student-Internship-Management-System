using System.Windows.Input;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Extend the application deadline of an open period, with a reason (coordinator).</summary>
public sealed class PeriodExtendDialogViewModel : DialogViewModel
{
    private readonly PeriodResponse _period;
    private DateTime? _date;
    private string _time;
    private string _reason = "";
    private string? _deadlineError, _reasonError, _formError;

    public PeriodExtendDialogViewModel(PeriodResponse period)
    {
        _period = period;
        Title = "Gia hạn nộp hồ sơ";
        Subtitle = $"{period.Name} · hạn hiện tại {Ui.DateTime(period.ApplicationDeadlineUtc)}";
        var d = period.ApplicationDeadlineUtc.AddDays(7).ToLocalTime();
        _date = d.Date;
        _time = d.ToString("HH:mm");
        SaveCommand = new AsyncCommand(Save);
    }

    public override double Width => 480;

    public DateTime? Date { get => _date; set { Set(ref _date, value); DeadlineError = null; } }
    public string Time { get => _time; set { Set(ref _time, value); DeadlineError = null; } }
    public string Reason { get => _reason; set { Set(ref _reason, value); ReasonError = null; } }
    public string? DeadlineError { get => _deadlineError; set => Set(ref _deadlineError, value); }
    public string? ReasonError { get => _reasonError; set => Set(ref _reasonError, value); }
    public string? FormError { get => _formError; set => Set(ref _formError, value); }
    public ICommand SaveCommand { get; }

    private async Task Save()
    {
        FormError = null;
        var local = PeriodFormDialogViewModel.Combine(Date, Time);
        DateTimeOffset? newDeadline = local is null ? null : new DateTimeOffset(DateTime.SpecifyKind(local.Value, DateTimeKind.Local)).ToUniversalTime();
        if (Date is null) DeadlineError = "Chọn hạn mới.";
        else if (newDeadline is null) DeadlineError = "Giờ không hợp lệ (định dạng HH:mm).";
        else if (newDeadline <= _period.ApplicationDeadlineUtc) DeadlineError = "Hạn mới phải sau hạn hiện tại.";
        if (string.IsNullOrWhiteSpace(Reason)) ReasonError = "Nhập lý do gia hạn.";
        if (DeadlineError is not null || ReasonError is not null) return;
        try
        {
            await AppServices.Api.ExtendDeadlineAsync(_period.Id, newDeadline!.Value, Reason.Trim());
            AppServices.Toast.Success("Đã gia hạn nộp hồ sơ", $"Hạn mới: {Ui.DateTime(newDeadline)}");
            Close(true);
        }
        catch (ApiException e)
        {
            DeadlineError = e.FieldError("newDeadlineUtc");
            FormError = e.Message;
        }
        catch (Exception e)
        {
            FormError = e.Message;
        }
    }
}
