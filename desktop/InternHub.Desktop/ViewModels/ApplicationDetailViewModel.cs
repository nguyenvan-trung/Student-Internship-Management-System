using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Controls;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

public sealed record AppTimelineItem(string Title, string? Time, string? Text, Brush Color, Brush Tint, string Glyph, bool IsLast)
{
    public bool HasTime => !string.IsNullOrEmpty(Time);
    public bool HasText => !string.IsNullOrEmpty(Text);
    public bool ShowLine => !IsLast;
}

public sealed class ApplicationDetailViewModel(Guid id) : PageViewModel
{
    private ApplicationResponse? _a;
    private OpportunityResponse? _o;
    private PeriodResponse? _period;
    private string _letter = "";
    private string? _letterError;
    private bool _busy;

    public Guid Id { get; } = id;
    public override Section Section => Section.Applications;
    public override string Title => _o?.Title ?? "Hồ sơ ứng tuyển";

    public bool HasData => _a is not null;
    public ApplicationResponse? A => _a;
    public string Eyebrow => _a is null ? "" : $"HỒ SƠ #{Ui.ShortId(_a.Id)}";
    public StatusMeta? StatusMeta => _a is null ? null : Ui.Of(_a.Status);
    public string UpdatedText => _a is null ? "" : "Cập nhật " + Ui.Relative(_a.ReviewedAtUtc ?? _a.SubmittedAtUtc ?? _a.CreatedAtUtc);

    // ------------------------------------------------------------ stepper
    public IReadOnlyList<StepItem> Steps => _a is null ? [] :
    [
        new("Nháp", ""),
        new("Đã nộp", ""),
        new("Đang xét", ""),
        _a.Status switch
        {
            ApplicationStatus.Rejected => new StepItem("Từ chối", ""),
            ApplicationStatus.Withdrawn => new StepItem("Đã rút", ""),
            ApplicationStatus.Accepted => new StepItem("Được nhận", ""),
            _ => new StepItem("Kết quả", ""),
        },
    ];

    public int StepCurrent => _a?.Status switch
    {
        ApplicationStatus.Draft => 0,
        ApplicationStatus.Submitted => 1,
        ApplicationStatus.UnderReview => 2,
        ApplicationStatus.Accepted => 4,
        _ => 3,
    };

    public bool StepFailed => _a?.Status is ApplicationStatus.Rejected or ApplicationStatus.Withdrawn;
    public bool Finished => _a?.Status == ApplicationStatus.Accepted;

    // ------------------------------------------------------------ review reason
    public bool ShowReason => _a is { ReviewReason: { Length: > 0 }, Status: ApplicationStatus.Accepted or ApplicationStatus.Rejected };
    public string ReasonTitle => _a?.Status == ApplicationStatus.Accepted ? "Lời nhắn từ cán bộ" : "Lý do từ chối";
    public string ReasonText => $"“{_a?.ReviewReason}”";
    public Brush ReasonBorder => Ui.Brush(_a?.Status == ApplicationStatus.Accepted ? "#5934D399" : "#59FB7185");
    public Brush ReasonAccent => Ui.Brush(_a?.Status == ApplicationStatus.Accepted ? Ui.Green : Ui.Red);

    // ------------------------------------------------------------ cover letter
    public bool CanEditLetter => IsStudent && _a?.Status == ApplicationStatus.Draft;
    public bool ShowLetterText => !CanEditLetter && !string.IsNullOrEmpty(_a?.CoverLetter);
    public bool ShowNoLetter => !CanEditLetter && string.IsNullOrEmpty(_a?.CoverLetter) && _a is not null;
    public string CoverLetterText => _a?.CoverLetter ?? "";

    public string Letter
    {
        get => _letter;
        set
        {
            if (!Set(ref _letter, value)) return;
            LetterError = null;
            OnPropertyChanged(nameof(Dirty));
            OnPropertyChanged(nameof(LetterCount));
        }
    }

    public string LetterCount => $"{_letter.Length}/{ApplyDialogViewModel.MaxLetter}";
    public string? LetterError { get => _letterError; set => Set(ref _letterError, value); }
    public bool Dirty => _a is not null && _letter != _a.CoverLetter;

    // ------------------------------------------------------------ timeline
    public IReadOnlyList<AppTimelineItem> Timeline
    {
        get
        {
            if (_a is null) return [];
            var tl = new List<(string Title, string? Time, string? Text, string Hex, string Glyph)>
            {
                ("Tạo hồ sơ nháp", Ui.DateTime(_a.CreatedAtUtc), null, Ui.Dim, ""),
            };
            if (_a.SubmittedAtUtc is not null) tl.Add(("Đã nộp hồ sơ", Ui.DateTime(_a.SubmittedAtUtc), null, Ui.Blue, ""));
            if (_a.Status == ApplicationStatus.UnderReview) tl.Add(("Cán bộ đang xét duyệt", null, "Kết quả sẽ được cập nhật tại đây.", Ui.Amber, ""));
            if (_a.Status == ApplicationStatus.Accepted) tl.Add(("Được nhận thực tập", Ui.DateTime(_a.ReviewedAtUtc), _a.ReviewReason, Ui.Green, ""));
            if (_a.Status == ApplicationStatus.Rejected) tl.Add(("Hồ sơ bị từ chối", Ui.DateTime(_a.ReviewedAtUtc), _a.ReviewReason, Ui.Red, ""));
            if (_a.Status == ApplicationStatus.Withdrawn)
                tl.Add(("Sinh viên đã rút hồ sơ", null, string.IsNullOrEmpty(_a.ReviewReason) ? null : "Lý do: " + _a.ReviewReason, Ui.Muted, ""));
            tl.Reverse();
            return tl.Select((t, i) => new AppTimelineItem(t.Title, t.Time, t.Text, Ui.Brush(t.Hex), Ui.Brush(t.Hex, 0.15), t.Glyph, i == tl.Count - 1)).ToList();
        }
    }

    // ------------------------------------------------------------ side
    public bool HasOpportunity => _o is not null;
    public bool NoOpportunity => _a is not null && _o is null;
    public OpportunityResponse? O => _o;
    public Brush Mark => Ui.HashGradient(_o?.Organization ?? "?");
    public string Initials => _o is null ? "?" : Ui.Initials(_o.Organization);
    public string FieldGlyph => _o is null ? "" : Ui.FieldGlyph(_o.Field);
    public string SlotsText => _o is null ? "" : $"{_o.RemainingSlots}/{_o.Quota}";
    public string OpenOppName => _o is null ? "" : $"Mở vị trí {_o.Title}";

    public IReadOnlyList<OppInfoRow> Info
    {
        get
        {
            if (_a is null) return [];
            var rows = new List<OppInfoRow> { new("", "Mã hồ sơ", "#" + Ui.ShortId(_a.Id)) };
            if (IsCoordinator) rows.Add(new("", "Sinh viên", Ui.ShortId(_a.StudentId)));
            rows.Add(new("", "Ngày nộp", _a.SubmittedAtUtc is null ? "Chưa nộp" : Ui.DateTime(_a.SubmittedAtUtc)));
            if (_period is not null) rows.Add(new("", "Kỳ thực tập", _period.Name, "Hạn nộp " + Ui.Date(_period.ApplicationDeadlineUtc)));
            return rows;
        }
    }

    // ------------------------------------------------------------ actions
    public bool Busy { get => _busy; private set { Set(ref _busy, value); CommandManager.InvalidateRequerySuggested(); } }
    public bool CanSubmit => IsStudent && _a?.Status == ApplicationStatus.Draft;
    public bool CanWithdraw => IsStudent && _a?.Status is ApplicationStatus.Draft or ApplicationStatus.Submitted or ApplicationStatus.UnderReview;
    public bool CanStartReview => IsCoordinator && _a?.Status == ApplicationStatus.Submitted;
    public bool CanReject => IsCoordinator && _a?.Status is ApplicationStatus.Submitted or ApplicationStatus.UnderReview;
    public bool CanAccept => IsCoordinator && _a?.Status == ApplicationStatus.UnderReview;
    public bool HasPlacement => _a is { Status: ApplicationStatus.Accepted, CreatedPlacementId: not null };

    public ICommand SubmitCommand => new AsyncCommand(SubmitAsync, () => !Busy);
    public ICommand WithdrawCommand => new AsyncCommand(WithdrawAsync, () => !Busy);
    public ICommand StartReviewCommand => new AsyncCommand(StartReviewAsync, () => !Busy);
    public ICommand AcceptCommand => new AsyncCommand(AcceptAsync, () => !Busy);
    public ICommand RejectCommand => new AsyncCommand(RejectAsync, () => !Busy);
    public ICommand SaveLetterCommand => new AsyncCommand(SaveLetterAsync, () => Dirty && !Busy);
    public ICommand UndoLetterCommand => new RelayCommand(() => Letter = _a?.CoverLetter ?? "", () => Dirty && !Busy);
    public ICommand OpenOpportunityCommand => new RelayCommand(() => { if (_o is not null) AppServices.Nav.Navigate(new OpportunityDetailViewModel(_o.Id)); });
    public ICommand OpenPlacementCommand => new RelayCommand(() =>
    {
        if (_a?.CreatedPlacementId is { } pid) AppServices.Nav.Navigate(new PlacementDetailViewModel(pid));
    });
    public ICommand BackToListCommand => new RelayCommand(() =>
    {
        if (AppServices.Nav.CanGoBack) AppServices.Nav.Back();
        else AppServices.Nav.Navigate(new ApplicationsViewModel(), root: true);
    });

    // ------------------------------------------------------------ load
    protected override async Task OnLoadAsync()
    {
        var a = await Api.GetApplicationAsync(Id);
        var oTask = Safe(async () => (OpportunityResponse?)await Api.GetOpportunityAsync(a.OpportunityId));
        var pTask = Safe(async () => (PeriodResponse?)await Api.GetPeriodAsync(a.PeriodId));
        await Task.WhenAll(oTask, pTask);
        _a = a;
        _o = oTask.Result;
        _period = pTask.Result;
        _letter = a.CoverLetter;
        _letterError = null;
        OnPropertyChanged(string.Empty);
    }

    private static async Task<T?> Safe<T>(Func<Task<T?>> f) where T : class
    {
        try { return await f(); }
        catch { return null; }
    }

    private async Task<bool> Act(Func<Task> action, string success, string? text = null)
    {
        Busy = true;
        try
        {
            var ok = await RunAsync(action, success, text);
            if (ok) await LoadAsync();
            return ok;
        }
        finally
        {
            Busy = false;
        }
    }

    private async Task SaveLetterAsync()
    {
        if (_a is null) return;
        Busy = true;
        try
        {
            await Api.UpdateApplicationAsync(_a.Id, _letter);
            AppServices.Toast.Success("Đã lưu thư giới thiệu");
            await LoadAsync();
        }
        catch (Exception e)
        {
            if (e is ApiException api) LetterError = api.FieldError("coverLetter");
            AppServices.Toast.Error("Chưa lưu được", e.Message);
        }
        finally
        {
            Busy = false;
        }
    }

    private async Task SubmitAsync()
    {
        if (_a is null) return;
        if (_letter.Trim().Length < 20)
        {
            LetterError = "Thư giới thiệu cần ít nhất 20 ký tự trước khi nộp.";
            return;
        }
        var (ok, _) = await AppServices.Dialogs.ConfirmAsync("Nộp hồ sơ?", "Sau khi nộp, bạn không thể sửa thư giới thiệu nữa.", "Nộp hồ sơ");
        if (!ok) return;
        var dirty = Dirty;
        var id = _a.Id;
        var letter = _letter;
        if (await Act(async () =>
            {
                if (dirty) await Api.UpdateApplicationAsync(id, letter);
                await Api.SubmitApplicationAsync(id);
            }, "Đã nộp hồ sơ!", "Cán bộ điều phối sẽ sớm xét duyệt hồ sơ của bạn."))
            AppServices.Celebrate();
    }

    private async Task WithdrawAsync()
    {
        var (ok, reason) = await AppServices.Dialogs.ConfirmAsync(
            "Rút hồ sơ này?",
            "Hồ sơ sẽ chuyển sang “Đã rút” và không thể khôi phục. Bạn có thể nộp hồ sơ mới nếu vị trí còn nhận.",
            "Rút hồ sơ", danger: true, reasonLabel: "Lý do (không bắt buộc)", reasonPlaceholder: "VD: Đã nhận vị trí khác");
        if (!ok) return;
        await Act(() => Api.WithdrawApplicationAsync(Id, string.IsNullOrWhiteSpace(reason) ? null : reason), "Đã rút hồ sơ");
    }

    private Task StartReviewAsync() => Act(() => Api.StartReviewAsync(Id), "Đã chuyển sang “Đang xét”");

    private async Task AcceptAsync()
    {
        var (ok, reason) = await AppServices.Dialogs.ConfirmAsync(
            "Duyệt nhận sinh viên?",
            $"Hệ thống sẽ tạo đợt thực tập chờ sinh viên xác nhận{(_o is null ? "" : $" và trừ 1 chỉ tiêu của “{_o.Title}”")}.",
            "Duyệt nhận", reasonLabel: "Ghi chú cho sinh viên (không bắt buộc)", reasonPlaceholder: "VD: Chúc mừng! Vui lòng xác nhận trong 3 ngày.");
        if (!ok) return;
        if (await Act(() => Api.ReviewApplicationAsync(Id, ReviewDecision.Accept, string.IsNullOrWhiteSpace(reason) ? null : reason), "Đã duyệt nhận hồ sơ"))
            AppServices.Celebrate();
    }

    private async Task RejectAsync()
    {
        var (ok, reason) = await AppServices.Dialogs.ConfirmAsync(
            "Từ chối hồ sơ?", "Sinh viên sẽ nhận được lý do bạn nhập dưới đây.", "Từ chối", danger: true,
            reasonLabel: "Lý do từ chối", reasonRequired: true, reasonPlaceholder: "VD: Chưa đáp ứng yêu cầu về React.");
        if (!ok) return;
        await Act(() => Api.ReviewApplicationAsync(Id, ReviewDecision.Reject, reason), "Đã từ chối hồ sơ");
    }
}
