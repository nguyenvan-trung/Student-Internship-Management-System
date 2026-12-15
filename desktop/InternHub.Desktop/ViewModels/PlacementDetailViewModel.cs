using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Controls;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>
/// Port of web/src/pages/PlacementDetail.tsx + components/placement/Journal.tsx + EvaluationPanel.tsx:
/// status stepper, coordinator/student actions, progress journal with hours chart, evaluation form/result.
/// </summary>
public sealed class PlacementDetailViewModel(Guid id) : PageViewModel
{
    private static readonly PlacementStatus[] Flow =
        [PlacementStatus.PendingConfirmation, PlacementStatus.InProgress, PlacementStatus.AwaitingEvaluation, PlacementStatus.Completed];

    private PlacementResponse? _p;
    private OpportunityResponse? _opp;
    private PeriodResponse? _period;
    private EvaluationResponse? _evaluation;
    private JournalSection? _journal;
    private EvaluationSection? _eval;

    public Guid Id { get; } = id;
    public override Section Section => Section.Placements;
    public override string Title => _opp?.Title ?? "Đợt thực tập";

    public bool Loaded => _p is not null;
    public PlacementResponse? P => _p;
    public bool StudentRole => IsStudent;
    public bool CoordinatorRole => !IsStudent;

    // ------------------------------------------------------------ header
    public string Eyebrow => _p is null ? "" : $"ĐỢT THỰC TẬP #{Ui.ShortId(_p.Id)}";
    public string Heading => _opp?.Title ?? "Vị trí thực tập";
    public string Organization => _opp?.Organization ?? "—";
    public Brush Mark => Ui.HashGradient(_opp?.Organization ?? "?");
    public string MarkGlyph => _opp is null ? "" : Ui.FieldGlyph(_opp.Field);
    public StatusMeta? StatusMeta => _p is null ? null : Ui.Of(_p.Status);
    public bool HasOpportunity => _opp is not null;
    public ICommand ViewOpportunityCommand => new RelayCommand(() =>
    {
        if (_opp is not null) AppServices.Nav.Navigate(new OpportunityDetailViewModel(_opp.Id));
    });

    // ------------------------------------------------------------ stepper
    public IReadOnlyList<StepItem> Steps { get; } =
    [
        new("Chờ xác nhận", ""),
        new("Đang thực tập", ""),
        new("Chờ đánh giá", ""),
        new("Hoàn tất", ""),
    ];

    public bool Cancelled => _p?.Status == PlacementStatus.Cancelled;
    public bool Completed => _p?.Status == PlacementStatus.Completed;
    public bool Ended => Cancelled || Completed;
    public int StepIndex => _p is null ? 0 : Cancelled ? (_p.ConfirmedAtUtc is null ? 0 : 1) : Array.IndexOf(Flow, _p.Status);
    public bool ShowCancelReason => Cancelled && !string.IsNullOrWhiteSpace(_p?.CancelReason);
    public string? CancelReason => _p?.CancelReason;
    public bool ShowWelcome => IsStudent && _p?.Status == PlacementStatus.PendingConfirmation;

    // ------------------------------------------------------------ actions
    public bool CanStudentConfirm => IsStudent && _p?.Status == PlacementStatus.PendingConfirmation;
    public bool CanStartEvaluation => !IsStudent && _p?.Status == PlacementStatus.InProgress;
    public bool CanComplete => !IsStudent && _p?.Status == PlacementStatus.AwaitingEvaluation;
    public bool HasEvaluation => _evaluation is not null;
    public bool CompleteNeedsEvaluation => CanComplete && _evaluation is null;
    public bool CanManage => !IsStudent && _p is not null && !Ended;
    public string SupervisorButton => string.IsNullOrWhiteSpace(_p?.SupervisorName) ? "Phân công người hướng dẫn" : "Đổi người hướng dẫn";
    public string EndedText => Cancelled ? "Đợt thực tập đã bị hủy." : $"Đã hoàn tất lúc {Ui.DateTime(_p?.CompletedAtUtc)}.";
    public bool StudentInProgressHint => IsStudent && _p?.Status == PlacementStatus.InProgress;
    public bool StudentAwaitingHint => IsStudent && _p?.Status == PlacementStatus.AwaitingEvaluation;

    public ICommand ConfirmCommand => new AsyncCommand(DoConfirm);
    public ICommand CancelCommand => new AsyncCommand(DoCancel);
    public ICommand StartEvaluationCommand => new AsyncCommand(DoStartEvaluation);
    public ICommand CompleteCommand => new AsyncCommand(DoComplete, () => _evaluation is not null);
    public ICommand SupervisorCommand => new AsyncCommand(async () =>
    {
        if (_p is null) return;
        if (await AppServices.Dialogs.ShowAsync(new PlacementSupervisorDialogViewModel(_p))) await LoadAsync();
    });

    // ------------------------------------------------------------ period
    public bool HasPeriod => _period is not null;
    public double PeriodProgress => Ui.PeriodProgress(_period);
    public string PeriodName => _period?.Name ?? "";
    public string PeriodRange => _period is null ? "" : $"{Ui.Date(_period.StartDateUtc)} → {Ui.Date(_period.EndDateUtc)}";

    // ------------------------------------------------------------ info
    public string Location => _opp?.Location ?? "";
    public string StudentCode => _p is null ? "" : "SV-" + Ui.ShortId(_p.StudentId);
    public bool HasSupervisor => !string.IsNullOrWhiteSpace(_p?.SupervisorName);
    public string? SupervisorName => _p?.SupervisorName;
    public bool HasContact => !string.IsNullOrWhiteSpace(_p?.SupervisorContact);
    public string? SupervisorContact => _p?.SupervisorContact;
    public string ConfirmedAt => _p?.ConfirmedAtUtc is null ? "—" : Ui.DateTime(_p.ConfirmedAtUtc);
    public string CompletedAt => _p?.CompletedAtUtc is null ? "—" : Ui.DateTime(_p.CompletedAtUtc);
    public string Field => _opp?.Field ?? "";
    public string CreatedTag => _p is null ? "" : $"Tạo {Ui.Date(_p.CreatedAtUtc)}";

    // ------------------------------------------------------------ sections
    public JournalSection? Journal { get => _journal; private set => Set(ref _journal, value); }
    public EvaluationSection? Evaluation { get => _eval; private set => Set(ref _eval, value); }
    public bool ShowJournal => _p is not null && _p.Status != PlacementStatus.PendingConfirmation && !(Cancelled && _p.ConfirmedAtUtc is null);
    public bool ShowEvaluation => _p is not null && _p.Status is PlacementStatus.AwaitingEvaluation or PlacementStatus.Completed or PlacementStatus.InProgress;

    protected override async Task OnLoadAsync()
    {
        var p = await Api.GetPlacementAsync(Id);
        OpportunityResponse? opp = null;
        PeriodResponse? period = null;
        EvaluationResponse? evaluation = null;
        try { opp = await Api.GetOpportunityAsync(p.OpportunityId); } catch (ApiException) { }
        try { period = await Api.GetPeriodAsync(p.PeriodId); } catch (ApiException) { }
        try { evaluation = await Api.GetEvaluationAsync(p.Id); }
        catch (ApiException e) when (e.Status is 404 or 403) { }

        _p = p;
        _opp = opp;
        _period = period;
        _evaluation = evaluation;
        Evaluation = new EvaluationSection(this, p, evaluation);
        var journal = new JournalSection(this, p, period);
        await journal.LoadAsync();
        Journal = journal;
        OnPropertyChanged(string.Empty);
    }

    private async Task DoConfirm()
    {
        var (ok, _) = await AppServices.Dialogs.ConfirmAsync(
            "Xác nhận tham gia thực tập?",
            $"Bạn sẽ bắt đầu thực tập tại {_opp?.Organization ?? "doanh nghiệp"}. Các hồ sơ khác đang chờ trong cùng kỳ sẽ được rút tự động.",
            "Xác nhận tham gia");
        if (!ok) return;
        if (await RunAsync(() => Api.ConfirmPlacementAsync(Id), "Đã xác nhận tham gia thực tập"))
        {
            AppServices.Celebrate();
            await LoadAsync();
        }
    }

    private async Task DoCancel()
    {
        var (ok, reason) = await AppServices.Dialogs.ConfirmAsync(
            IsStudent ? "Từ chối vị trí thực tập?" : "Hủy đợt thực tập?",
            "Thao tác này không thể hoàn tác. Chỉ tiêu của vị trí sẽ được trả lại.",
            IsStudent ? "Từ chối" : "Hủy đợt thực tập",
            danger: true, reasonLabel: "Lý do", reasonRequired: true, reasonPlaceholder: "Nêu ngắn gọn lý do…");
        if (!ok) return;
        if (await RunAsync(() => Api.CancelPlacementAsync(Id, reason), "Đã hủy đợt thực tập")) await LoadAsync();
    }

    private async Task DoStartEvaluation()
    {
        var (ok, _) = await AppServices.Dialogs.ConfirmAsync(
            "Chuyển sang đánh giá?", "Sinh viên sẽ không thể thêm hoặc sửa nhật ký sau bước này.", "Chuyển sang đánh giá");
        if (!ok) return;
        if (await RunAsync(() => Api.StartEvaluationAsync(Id), "Đã chuyển sang chờ đánh giá")) await LoadAsync();
    }

    private async Task DoComplete()
    {
        var e = _evaluation;
        var result = e is null ? "" : $"{e.TotalScore.ToString("0.00", Ui.Vi)} điểm — {(e.Outcome == EvaluationOutcome.Pass ? "Đạt" : "Không đạt")}";
        var (ok, _) = await AppServices.Dialogs.ConfirmAsync(
            "Chốt hoàn tất đợt thực tập?", $"Kết quả {result} sẽ được công bố cho sinh viên và không thể sửa.", "Chốt hoàn tất");
        if (!ok) return;
        if (await RunAsync(() => Api.CompletePlacementAsync(Id), "Đã chốt hoàn tất đợt thực tập"))
        {
            AppServices.Celebrate();
            await LoadAsync();
        }
    }

    internal Task ReloadAsync() => LoadAsync();

    /* ================================================================= Journal */

    public sealed class JournalSection : ObservableObject
    {
        private readonly PlacementDetailViewModel _owner;
        private readonly PlacementResponse _p;
        private readonly PeriodResponse? _period;
        private List<ProgressEntryResponse> _entries = [];

        public JournalSection(PlacementDetailViewModel owner, PlacementResponse p, PeriodResponse? period)
        {
            _owner = owner;
            _p = p;
            _period = period;
            CanWrite = IsStudent && p.Status == PlacementStatus.InProgress;
            CanReply = !IsStudent && p.Status is PlacementStatus.InProgress or PlacementStatus.AwaitingEvaluation;
        }

        public bool CanWrite { get; }
        public bool CanReply { get; }
        public ObservableCollection<EntryRow> Entries { get; } = [];
        public IList<ChartPoint> Chart { get; private set; } = [];
        public bool ShowChart => Chart.Count > 1;
        public string ChartTitle => $"Số giờ làm việc — {Chart.Count} mục gần nhất";
        public double TotalHours { get; private set; }
        public double Days { get; private set; }
        public double Average { get; private set; }
        public double Pending { get; private set; }
        public bool IsEmpty => Entries.Count == 0;
        public bool HasEntries => Entries.Count > 0;
        public string EmptyText => CanWrite
            ? "Ghi lại công việc mỗi ngày để người hướng dẫn theo dõi và phản hồi."
            : IsStudent ? "Nhật ký được mở khi đợt thực tập ở trạng thái Đang thực tập."
            : "Sinh viên chưa ghi nhật ký cho đợt thực tập này.";

        public ICommand AddCommand => new AsyncCommand(() => Edit(null));

        public async Task LoadAsync()
        {
            _entries = (await Api.GetProgressEntriesAsync(_p.Id)).OrderByDescending(e => e.EntryDate).ThenByDescending(e => e.CreatedAtUtc).ToList();
            Entries.Clear();
            foreach (var e in _entries) Entries.Add(new EntryRow(this, e));
            TotalHours = (double)_entries.Sum(e => e.HoursSpent);
            Days = _entries.Select(e => e.EntryDate).Distinct().Count();
            Average = Days > 0 ? TotalHours / Days : 0;
            Pending = _entries.Count(e => e.Feedback is null);
            Chart = _entries.Take(14).Reverse().Select(e => new ChartPoint(e.EntryDate.ToString("dd/MM"), (double)e.HoursSpent)).ToList();
            OnPropertyChanged(string.Empty);
        }

        internal async Task Edit(ProgressEntryResponse? entry)
        {
            var taken = _entries.Where(e => entry is null || e.Id != entry.Id).Select(e => e.EntryDate).ToHashSet();
            var min = _period is null ? (DateOnly?)null : DateOnly.FromDateTime(_period.StartDateUtc.UtcDateTime);
            if (await AppServices.Dialogs.ShowAsync(new JournalEntryDialogViewModel(_p.Id, entry, min, taken))) await LoadAsync();
        }

        internal async Task Reply(ProgressEntryResponse entry)
        {
            if (await AppServices.Dialogs.ShowAsync(new JournalFeedbackDialogViewModel(_p.Id, entry))) await LoadAsync();
        }
    }

    public sealed class EntryRow(JournalSection owner, ProgressEntryResponse e)
    {
        public ProgressEntryResponse E { get; } = e;
        public string Weekday => Ui.Weekday(E.EntryDate);
        public string Day => E.EntryDate.Day.ToString("00");
        public string Month => $"Th{E.EntryDate.Month}";
        public string DateText => Ui.Date(E.EntryDate);
        public string Hours => $"{Ui.Number(E.HoursSpent)} giờ";
        public string Summary => E.WorkSummary;
        public bool HasFeedback => !string.IsNullOrWhiteSpace(E.Feedback);
        public string? Feedback => E.Feedback;
        public string FeedbackWhen => Ui.Relative(E.FeedbackAtUtc);
        public string FeedbackAt => Ui.DateTime(E.FeedbackAtUtc);
        public bool CanEdit => owner.CanWrite && !HasFeedback;
        public bool CanReply => owner.CanReply && !HasFeedback;
        public string EditName => $"Sửa nhật ký ngày {DateText}";
        public string ReplyName => $"Phản hồi nhật ký ngày {DateText}";
        public ICommand EditCommand => new AsyncCommand(() => owner.Edit(E));
        public ICommand ReplyCommand => new AsyncCommand(() => owner.Reply(E));
    }

    /* ================================================================= Evaluation */

    public sealed class EvaluationSection : ObservableObject
    {
        private readonly PlacementDetailViewModel _owner;
        private readonly PlacementResponse _p;
        private string _comments;
        private string? _commentsError;

        public EvaluationSection(PlacementDetailViewModel owner, PlacementResponse p, EvaluationResponse? e)
        {
            _owner = owner;
            _p = p;
            Existing = e;
            _comments = e?.Comments ?? "";
            Criteria =
            [
                new Criterion(this, "attitudeScore", "Thái độ", 0.3, "", "#F472B6", "#F43F5E", "Chuyên cần, tinh thần, hợp tác", (double)(e?.AttitudeScore ?? 7)),
                new Criterion(this, "technicalScore", "Chuyên môn", 0.5, "", "#F97316", "#FDBA74", "Kiến thức, kỹ năng, chất lượng công việc", (double)(e?.TechnicalScore ?? 7)),
                new Criterion(this, "reportingScore", "Báo cáo", 0.2, "", "#10B981", "#FDBA74", "Nhật ký, báo cáo cuối kỳ", (double)(e?.ReportingScore ?? 7)),
            ];
            if (e is not null)
            {
                Criteria[0].ResultValue = (double)e.AttitudeScore;
                Criteria[1].ResultValue = (double)e.TechnicalScore;
                Criteria[2].ResultValue = (double)e.ReportingScore;
            }
        }

        public EvaluationResponse? Existing { get; }
        public IReadOnlyList<Criterion> Criteria { get; }

        public bool Editable => !IsStudent && _p.Status == PlacementStatus.AwaitingEvaluation;
        public bool ShowResult => !Editable && Existing is not null && (!IsStudent || _p.Status == PlacementStatus.Completed);
        public bool ShowLocked => !Editable && !ShowResult;
        public string LockedTitle => _p.Status == PlacementStatus.Cancelled ? "Đợt thực tập đã hủy" : "Chưa có kết quả đánh giá";
        public string LockedText => _p.Status == PlacementStatus.Cancelled
            ? "Đợt thực tập bị hủy nên không có phiếu đánh giá."
            : IsStudent ? "Kết quả sẽ hiển thị sau khi cán bộ chốt hoàn tất đợt thực tập."
            : "Phiếu đánh giá mở khi đợt thực tập được chuyển sang trạng thái Chờ đánh giá.";

        // live total
        private (decimal Total, EvaluationOutcome Outcome) Calc =>
            Scoring.Calculate((decimal)Criteria[0].Value, (decimal)Criteria[1].Value, (decimal)Criteria[2].Value);

        public double Total => (double)Calc.Total;
        public double TotalRatio => Total / 10;
        public string TotalText => Calc.Total.ToString("N2", Ui.Vi);
        public bool Pass => Calc.Outcome == EvaluationOutcome.Pass;
        public StatusMeta Outcome => Ui.Outcome(Calc.Outcome);
        public Brush RingBrush => Pass ? Ui.Gradient("#10B981", "#FDBA74") : Ui.Gradient("#F43F5E", "#F472B6");

        public string Comments { get => _comments; set { Set(ref _comments, value); CommentsError = null; OnPropertyChanged(nameof(CommentsCount)); } }
        public string CommentsCount => $"{Comments.Trim().Length}/4000";
        public string? CommentsError { get => _commentsError; set => Set(ref _commentsError, value); }
        public string LastSaved => Existing is null ? "Phiếu chưa được lưu." : $"Lần lưu gần nhất: {Ui.DateTime(Existing.EvaluatedAtUtc)}";
        public string SaveLabel => Existing is null ? "Lưu phiếu đánh giá" : "Cập nhật phiếu";

        // result (read-only)
        public double ResultTotal => (double)(Existing?.TotalScore ?? 0);
        public bool ResultPass => Existing?.Outcome == EvaluationOutcome.Pass;
        public StatusMeta? ResultOutcome => Existing is null ? null : Ui.Outcome(Existing.Outcome);
        public Brush ResultColor => Ui.Brush(ResultPass ? Ui.Green : Ui.Red);
        public Brush ResultTint => Ui.Brush(ResultPass ? Ui.Green : Ui.Red, 0.14);
        public Brush ResultStroke => Ui.Brush(ResultPass ? Ui.Green : Ui.Red, 0.45);
        public string ResultGlyph => ResultPass ? "" : "";
        public Brush ResultGlyphBrush => Ui.Brush(ResultPass ? "#B45309" : Ui.Red);
        public string? ResultComments => Existing?.Comments;
        public string ResultAt => $"Đánh giá lúc {Ui.DateTime(Existing?.EvaluatedAtUtc)}";

        internal void ScoresChanged()
        {
            OnPropertyChanged(nameof(Total));
            OnPropertyChanged(nameof(TotalRatio));
            OnPropertyChanged(nameof(TotalText));
            OnPropertyChanged(nameof(Pass));
            OnPropertyChanged(nameof(Outcome));
            OnPropertyChanged(nameof(RingBrush));
        }

        public ICommand SaveCommand => new AsyncCommand(Save);

        private async Task Save()
        {
            var text = Comments.Trim();
            foreach (var c in Criteria) c.Error = null;
            if (text.Length < 10)
            {
                CommentsError = "Nhận xét tối thiểu 10 ký tự.";
                return;
            }
            if (text.Length > 4000)
            {
                CommentsError = "Nhận xét tối đa 4000 ký tự.";
                return;
            }
            var (total, outcome) = Calc;
            try
            {
                await Api.UpsertEvaluationAsync(_p.Id, new EvaluationInput(
                    (decimal)Criteria[0].Value, (decimal)Criteria[1].Value, (decimal)Criteria[2].Value, text));
                AppServices.Toast.Success(Existing is null ? "Đã lưu phiếu đánh giá" : "Đã cập nhật phiếu đánh giá",
                    $"Điểm tổng {total.ToString("N2", Ui.Vi)} · {(outcome == EvaluationOutcome.Pass ? "Đạt" : "Không đạt")}");
                await _owner.ReloadAsync();
            }
            catch (ApiException e) when (e.Errors is not null)
            {
                CommentsError = e.FieldError("comments");
                foreach (var c in Criteria) c.Error = e.FieldError(c.Key);
                if (CommentsError is null && Criteria.All(c => c.Error is null)) AppServices.Toast.Error("Không lưu được phiếu đánh giá", e.Message);
            }
            catch (Exception e)
            {
                AppServices.Toast.Error("Không lưu được phiếu đánh giá", e.Message);
            }
        }
    }

    public sealed class Criterion : ObservableObject
    {
        private readonly EvaluationSection _owner;
        private double _value;
        private string? _error;

        public Criterion(EvaluationSection owner, string key, string label, double weight, string glyph, string c1, string c2, string hint, double value)
        {
            _owner = owner;
            Key = key;
            Label = label;
            Weight = weight;
            Glyph = glyph;
            Color = Ui.Brush(c1);
            Gradient = new LinearGradientBrush(Ui.Brush(c1).Color, Ui.Brush(c2).Color, 0);
            Gradient.Freeze();
            Hint = hint;
            _value = value;
        }

        public string Key { get; }
        public string Label { get; }
        public double Weight { get; }
        public string WeightText => $"· trọng số {Weight * 100:0}%";
        public string WeightShort => $"({Weight * 100:0}%)";
        public string Glyph { get; }
        public Brush Color { get; }
        public LinearGradientBrush Gradient { get; }
        public string Hint { get; }
        public string AutomationName => $"Điểm {Label}";

        public double Value
        {
            get => _value;
            set
            {
                var v = Math.Round(Math.Clamp(value, 0, 10) * 2, MidpointRounding.AwayFromZero) / 2;
                if (!Set(ref _value, v)) return;
                OnPropertyChanged(nameof(ValueText));
                _owner.ScoresChanged();
            }
        }

        public string ValueText => Value.ToString("N2", Ui.Vi);
        public double ResultValue { get; set; }
        public double ResultRatio => ResultValue / 10;
        public string ResultText => ResultValue.ToString("N2", Ui.Vi);
        public string? Error { get => _error; set => Set(ref _error, value); }

        public IReadOnlyList<QuickScore> Quick => [new(this, 0), new(this, 5), new(this, 8), new(this, 10)];
    }

    public sealed class QuickScore(Criterion owner, double value)
    {
        public string Label => value.ToString("0");
        public string AutomationName => $"Đặt {owner.Label} {value:0} điểm";
        public ICommand Command => new RelayCommand(() => owner.Value = value);
    }
}
