using System.Globalization;
using System.Windows.Input;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Create a period, or edit one that is still Draft (coordinator).</summary>
public sealed class PeriodFormDialogViewModel : DialogViewModel
{
    private readonly PeriodResponse? _period;
    private string _name;
    private DateTime? _start;
    private DateTime? _end;
    private DateTime? _deadlineDate;
    private string _deadlineTime;
    private string _max;
    private string? _nameError, _startError, _endError, _deadlineError, _maxError, _formError;

    public PeriodFormDialogViewModel(PeriodResponse? period)
    {
        _period = period;
        Title = period is null ? "Tạo kỳ thực tập" : "Sửa kỳ thực tập";
        Subtitle = period is null ? "Kỳ mới sẽ ở trạng thái Nháp cho đến khi bạn mở." : period.Name;
        if (period is not null)
        {
            _name = period.Name;
            _start = period.StartDateUtc.UtcDateTime.Date;
            _end = period.EndDateUtc.UtcDateTime.Date;
            var dl = period.ApplicationDeadlineUtc.ToLocalTime();
            _deadlineDate = dl.Date;
            _deadlineTime = dl.ToString("HH:mm");
            _max = period.MaxApplicationsPerStudent.ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            var now = DateTime.Now;
            _name = "";
            _start = now.Date.AddDays(45);
            _end = now.Date.AddDays(150);
            _deadlineDate = now.Date.AddDays(30);
            _deadlineTime = now.ToString("HH:mm");
            _max = "3";
        }
        SaveCommand = new AsyncCommand(Save);
    }

    public override double Width => 540;
    public string SaveLabel => _period is null ? "Tạo kỳ" : "Lưu thay đổi";

    public string Name { get => _name; set { Set(ref _name, value); NameError = null; } }
    public DateTime? Start { get => _start; set { Set(ref _start, value); StartError = null; } }
    public DateTime? End { get => _end; set { Set(ref _end, value); EndError = null; } }
    public DateTime? DeadlineDate { get => _deadlineDate; set { Set(ref _deadlineDate, value); DeadlineError = null; } }
    public string DeadlineTime { get => _deadlineTime; set { Set(ref _deadlineTime, value); DeadlineError = null; } }
    public string Max { get => _max; set { Set(ref _max, value); MaxError = null; } }

    public string? NameError { get => _nameError; set => Set(ref _nameError, value); }
    public string? StartError { get => _startError; set => Set(ref _startError, value); }
    public string? EndError { get => _endError; set => Set(ref _endError, value); }
    public string? DeadlineError { get => _deadlineError; set => Set(ref _deadlineError, value); }
    public string? MaxError { get => _maxError; set => Set(ref _maxError, value); }
    public string? FormError { get => _formError; set => Set(ref _formError, value); }

    public ICommand SaveCommand { get; }

    internal static DateTime? Combine(DateTime? date, string time)
    {
        if (date is null) return null;
        return TimeSpan.TryParseExact(time.Trim(), ["h\\:mm", "hh\\:mm"], CultureInfo.InvariantCulture, out var t) && t < TimeSpan.FromDays(1)
            ? date.Value.Date + t
            : null;
    }

    private async Task Save()
    {
        FormError = null;
        if (string.IsNullOrWhiteSpace(Name)) NameError = "Nhập tên kỳ thực tập.";
        if (Start is null) StartError = "Chọn ngày bắt đầu.";
        if (End is null) EndError = "Chọn ngày kết thúc.";
        else if (Start is not null && End.Value.Date <= Start.Value.Date) EndError = "Ngày kết thúc phải sau ngày bắt đầu.";
        var deadline = Combine(DeadlineDate, DeadlineTime);
        if (DeadlineDate is null) DeadlineError = "Chọn hạn nộp hồ sơ.";
        else if (deadline is null) DeadlineError = "Giờ không hợp lệ (định dạng HH:mm).";
        else if (End is not null && deadline.Value.Date >= End.Value.Date) DeadlineError = "Hạn nộp phải trước ngày kết thúc.";
        if (!int.TryParse(Max.Trim(), out var max) || max < 1) MaxError = "Tối thiểu 1 hồ sơ.";
        if (NameError is not null || StartError is not null || EndError is not null || DeadlineError is not null || MaxError is not null) return;

        var input = new PeriodInput(
            Name.Trim(),
            new DateTimeOffset(DateTime.SpecifyKind(Start!.Value.Date, DateTimeKind.Utc)),
            new DateTimeOffset(DateTime.SpecifyKind(End!.Value.Date, DateTimeKind.Utc)),
            new DateTimeOffset(DateTime.SpecifyKind(deadline!.Value, DateTimeKind.Local)).ToUniversalTime(),
            max);
        try
        {
            if (_period is null) await AppServices.Api.CreatePeriodAsync(input);
            else await AppServices.Api.UpdatePeriodAsync(_period.Id, input);
            AppServices.Toast.Success(_period is null ? "Đã tạo kỳ thực tập" : "Đã lưu thay đổi",
                _period is null ? "Kỳ mới ở trạng thái Nháp — mở kỳ khi sẵn sàng." : null);
            Close(true);
        }
        catch (ApiException e)
        {
            NameError = e.FieldError("name");
            StartError = e.FieldError("startDateUtc");
            EndError = e.FieldError("endDateUtc");
            DeadlineError = e.FieldError("applicationDeadlineUtc");
            MaxError = e.FieldError("maxApplicationsPerStudent");
            FormError = e.Message;
        }
        catch (Exception)
        {
            FormError = "Không lưu được. Vui lòng thử lại.";
        }
    }
}
