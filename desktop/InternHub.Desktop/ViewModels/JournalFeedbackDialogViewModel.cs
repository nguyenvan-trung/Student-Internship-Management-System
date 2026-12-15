using System.Windows.Input;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Coordinator feedback on one journal entry.</summary>
public sealed class JournalFeedbackDialogViewModel : DialogViewModel
{
    private readonly Guid _placementId;
    private string _text = "";
    private string? _error;

    public JournalFeedbackDialogViewModel(Guid placementId, ProgressEntryResponse entry)
    {
        _placementId = placementId;
        Entry = entry;
        Title = "Phản hồi nhật ký";
        Subtitle = $"Ngày {Ui.Date(entry.EntryDate)} · {Ui.Number(entry.HoursSpent)} giờ";
        SendCommand = new AsyncCommand(Send);
    }

    public override double Width => 520;
    public ProgressEntryResponse Entry { get; }
    public string Text { get => _text; set { Set(ref _text, value); Error = null; } }
    public string? Error { get => _error; set => Set(ref _error, value); }
    public ICommand SendCommand { get; }

    private async Task Send()
    {
        if (string.IsNullOrWhiteSpace(Text))
        {
            Error = "Nhập nội dung phản hồi.";
            return;
        }
        try
        {
            await AppServices.Api.AddFeedbackAsync(_placementId, Entry.Id, Text.Trim());
            AppServices.Toast.Success("Đã gửi phản hồi", $"Nhật ký ngày {Ui.Date(Entry.EntryDate)}");
            Close(true);
        }
        catch (ApiException e) when (e.FieldError("feedback") is { } fe)
        {
            Error = fe;
        }
        catch (Exception e)
        {
            AppServices.Toast.Error("Không gửi được phản hồi", e.Message);
        }
    }
}
