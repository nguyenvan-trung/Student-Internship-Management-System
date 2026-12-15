using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Student applies to an opportunity: write a cover letter, save as draft or submit. Port of ApplyDrawer.</summary>
public sealed class ApplyDialogViewModel : DialogViewModel
{
    public const int MaxLetter = 4000;
    private readonly OpportunityResponse _o;
    private string _letter = "";
    private string? _error;
    private bool _busy;

    public ApplyDialogViewModel(OpportunityResponse o)
    {
        _o = o;
        Title = "Ứng tuyển vị trí";
        Subtitle = $"{o.Title} · {o.Organization}";
    }

    public override double Width => 620;

    public string OppTitle => _o.Title;
    public string OppMeta => $"{_o.Organization} · {_o.Location}";
    public Brush Mark => Ui.HashGradient(_o.Organization);
    public string Initials => Ui.Initials(_o.Organization);

    public string CoverLetter
    {
        get => _letter;
        set
        {
            Set(ref _letter, value);
            Error = null;
            OnPropertyChanged(nameof(CharCount));
        }
    }

    public string CharCount => $"{_letter.Length}/{MaxLetter}";
    public int MaxLength => MaxLetter;
    public string? Error { get => _error; set => Set(ref _error, value); }
    public bool Busy { get => _busy; private set => Set(ref _busy, value); }

    /// <summary>The created (and maybe submitted) application, set when the dialog closes successfully.</summary>
    public ApplicationResponse? Created { get; private set; }

    public ICommand SaveDraftCommand => new AsyncCommand(() => GoAsync(false), () => !Busy);
    public ICommand SubmitCommand => new AsyncCommand(() => GoAsync(true), () => !Busy);

    private async Task GoAsync(bool submit)
    {
        if (submit)
        {
            if (_letter.Trim().Length < 20)
            {
                Error = "Thư giới thiệu cần ít nhất 20 ký tự trước khi nộp.";
                return;
            }
            var (ok, _) = await AppServices.Dialogs.ConfirmAsync(
                "Nộp hồ sơ?", $"Sau khi nộp, bạn không thể sửa thư giới thiệu cho vị trí “{_o.Title}”.", "Nộp hồ sơ");
            if (!ok) return;
        }

        Busy = true;
        ApplicationResponse? created = null;
        try
        {
            created = await AppServices.Api.CreateApplicationAsync(_o.Id, _letter);
            if (submit)
            {
                Created = await AppServices.Api.SubmitApplicationAsync(created.Id);
                AppServices.Toast.Success("Đã nộp hồ sơ!", "Cán bộ điều phối sẽ sớm xét duyệt hồ sơ của bạn.");
                AppServices.Celebrate();
            }
            else
            {
                Created = created;
                AppServices.Toast.Success("Đã lưu nháp", "Bạn có thể chỉnh sửa và nộp sau.");
            }
            Close(true);
        }
        catch (Exception e)
        {
            if (e is ApiException api) Error = api.FieldError("coverLetter");
            if (created is not null)
            {
                AppServices.Toast.Error("Đã lưu nháp nhưng chưa nộp được", e.Message);
                Created = created;
                Close(true);
            }
            else
            {
                AppServices.Toast.Error("Không tạo được hồ sơ", e.Message);
            }
        }
        finally
        {
            Busy = false;
        }
    }
}
