using System.Globalization;
using System.Windows.Input;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Add or edit a progress-journal entry (student, placement In progress).</summary>
public sealed class JournalEntryDialogViewModel : DialogViewModel
{
    private readonly Guid _placementId;
    private readonly ProgressEntryResponse? _entry;
    private readonly HashSet<DateOnly> _taken;
    private DateTime? _date;
    private string _hours;
    private string _summary;
    private string? _dateError;
    private string? _hoursError;
    private string? _summaryError;

    public JournalEntryDialogViewModel(Guid placementId, ProgressEntryResponse? entry, DateOnly? minDate, HashSet<DateOnly> taken)
    {
        _placementId = placementId;
        _entry = entry;
        _taken = taken;
        MinDate = minDate;
        _date = (entry?.EntryDate ?? DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue);
        _hours = Ui.Number(entry?.HoursSpent ?? 8);
        _summary = entry?.WorkSummary ?? "";
        Title = entry is null ? "Thêm nhật ký" : "Sửa mục nhật ký";
        Subtitle = "Ghi ngắn gọn công việc, kết quả và khó khăn trong ngày.";
        SaveCommand = new AsyncCommand(Save);
        QuickHours = new[] { 2, 4, 6, 8 }.Select(h => new QuickHour(this, h)).ToList();
    }

    public override double Width => 560;

    public DateOnly? MinDate { get; }
    public DateTime? DisplayStart => MinDate?.ToDateTime(TimeOnly.MinValue);
    public DateTime DisplayEnd => DateTime.Today;
    public bool IsEdit => _entry is not null;
    public string SaveLabel => IsEdit ? "Lưu thay đổi" : "Lưu nhật ký";

    public DateTime? Date
    {
        get => _date;
        set { Set(ref _date, value); DateError = null; OnPropertyChanged(nameof(DuplicateHint)); }
    }

    public string Hours
    {
        get => _hours;
        set { Set(ref _hours, value); HoursError = null; foreach (var q in QuickHours) q.Refresh(); }
    }

    public string Summary { get => _summary; set { Set(ref _summary, value); SummaryError = null; OnPropertyChanged(nameof(SummaryCount)); } }
    public string SummaryCount => $"{Summary.Length}/2000";
    public string? DateError { get => _dateError; set => Set(ref _dateError, value); }
    public string? HoursError { get => _hoursError; set => Set(ref _hoursError, value); }
    public string? SummaryError { get => _summaryError; set => Set(ref _summaryError, value); }

    public string? DuplicateHint =>
        !IsEdit && Date is { } d && _taken.Contains(DateOnly.FromDateTime(d)) ? "Ngày này đã có một mục nhật ký." : null;

    public IReadOnlyList<QuickHour> QuickHours { get; }
    public ICommand SaveCommand { get; }

    private decimal? ParsedHours =>
        decimal.TryParse(Hours.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var h) ? h : null;

    private bool Validate()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (Date is null) DateError = "Chọn ngày làm việc.";
        else if (DateOnly.FromDateTime(Date.Value) > today) DateError = "Không ghi nhật ký cho ngày tương lai.";
        else if (MinDate is { } min && DateOnly.FromDateTime(Date.Value) < min) DateError = $"Ngày phải từ {Ui.Date(min)} trở đi.";
        var h = ParsedHours;
        if (h is not (> 0 and <= 24)) HoursError = "Số giờ phải lớn hơn 0 và tối đa 24.";
        if (string.IsNullOrWhiteSpace(Summary)) SummaryError = "Mô tả công việc đã làm trong ngày.";
        return DateError is null && HoursError is null && SummaryError is null;
    }

    private async Task Save()
    {
        if (!Validate()) return;
        var date = DateOnly.FromDateTime(Date!.Value);
        var hours = ParsedHours!.Value;
        var input = new ProgressEntryInput(date, Summary.Trim(), hours);
        try
        {
            if (_entry is null) await AppServices.Api.CreateProgressEntryAsync(_placementId, input);
            else await AppServices.Api.UpdateProgressEntryAsync(_placementId, _entry.Id, input);
            AppServices.Toast.Success(IsEdit ? "Đã cập nhật nhật ký" : "Đã lưu nhật ký", $"{Ui.Date(date)} · {Ui.Number(hours)} giờ");
            Close(true);
        }
        catch (ApiException e) when (e.Errors is not null)
        {
            DateError = e.FieldError("entryDate");
            HoursError = e.FieldError("hoursSpent");
            SummaryError = e.FieldError("workSummary");
            if (DateError is null && HoursError is null && SummaryError is null) AppServices.Toast.Error("Không lưu được nhật ký", e.Message);
        }
        catch (Exception e)
        {
            AppServices.Toast.Error("Không lưu được nhật ký", e.Message);
        }
    }

    public sealed class QuickHour(JournalEntryDialogViewModel owner, int hours) : ObservableObject
    {
        public string Label => $"{hours} giờ";
        public bool IsChecked
        {
            get => owner.ParsedHours == hours;
            set { if (value) owner.Hours = hours.ToString(CultureInfo.InvariantCulture); }
        }
        public void Refresh() => OnPropertyChanged(nameof(IsChecked));
    }
}
