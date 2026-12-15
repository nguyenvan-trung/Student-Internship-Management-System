using InternHub.Desktop.Models;

namespace InternHub.Desktop.Services;

/// <summary>
/// In-memory "Demo mode" backend — a C# port of web/src/api/mock.ts. It follows the same role rules,
/// state machines, validation messages and audit entries as the ASP.NET Core API, so the whole app can be
/// explored without a server. Data lives only in memory; <see cref="Reset"/> restores the sample data.
/// The signed-in user (the "token") is remembered after <see cref="LoginAsync"/> and every call acts as that user.
/// </summary>
public sealed class DemoInternHubApi : IInternHubApi
{
    private readonly object _gate = new();

    private readonly List<UserResponse> _users = [];
    private readonly Dictionary<Guid, string> _passwords = [];
    private readonly List<PeriodResponse> _periods = [];
    private readonly List<OpportunityResponse> _opps = [];
    private readonly List<ApplicationResponse> _apps = [];
    private readonly List<PlacementResponse> _placements = [];
    private readonly List<ProgressEntryResponse> _entries = [];
    private readonly List<EvaluationResponse> _evals = [];
    private readonly List<AuditLogResponse> _audit = [];

    private Guid? _currentUserId;

    public DemoInternHubApi() => Seed();

    /// <summary>Throw away every demo change and start again from the sample data (the signed-in user stays signed in).</summary>
    public void Reset()
    {
        lock (_gate)
        {
            var email = _currentUserId is { } id ? _users.FirstOrDefault(u => u.Id == id)?.Email : null;
            Seed();
            // Ids are regenerated: keep the same account signed in.
            _currentUserId = email is null ? null : _users.FirstOrDefault(u => u.Email == email)?.Id;
        }
    }

    // ================================================================== seed

    private void Seed()
    {
        _users.Clear(); _passwords.Clear(); _periods.Clear(); _opps.Clear(); _apps.Clear();
        _placements.Clear(); _entries.Clear(); _evals.Clear(); _audit.Clear();

        var t0 = DateTimeOffset.UtcNow;
        DateTimeOffset Days(double n) => t0.AddDays(n);

        UserResponse Mk(string email, string fullName, string password, UserRole role)
        {
            var u = new UserResponse(Guid.NewGuid(), email, fullName, role, true, Days(-60));
            _users.Add(u);
            _passwords[u.Id] = password;
            return u;
        }
        var admin = Mk("admin@university.edu.vn", "Quản trị hệ thống", "Admin@123", UserRole.SystemAdministrator);
        var coord = Mk("coordinator@university.edu.vn", "Lê Minh Châu", "Coord@123", UserRole.InternshipCoordinator);
        var s1 = Mk("student1@university.edu.vn", "Nguyễn Văn An", "Student@123", UserRole.Student);
        var s2 = Mk("student2@university.edu.vn", "Trần Thị Bình", "Student@123", UserRole.Student);
        var s3 = Mk("student3@university.edu.vn", "Phạm Quốc Cường", "Student@123", UserRole.Student);

        var spring = new PeriodResponse(Guid.NewGuid(), "Học kỳ Thực tập Xuân 2027", Days(-5), Days(90), Days(12), 3, PeriodStatus.Open, Days(-20));
        var fall = new PeriodResponse(Guid.NewGuid(), "Học kỳ Thực tập Thu 2026", Days(-160), Days(-40), Days(-140), 3, PeriodStatus.Closed, Days(-200));
        var summer = new PeriodResponse(Guid.NewGuid(), "Học kỳ Thực tập Hè 2027", Days(120), Days(200), Days(100), 2, PeriodStatus.Draft, Days(-2));
        _periods.AddRange([spring, fall, summer]);

        OpportunityResponse O(Guid periodId, string title, string org, string location, string field, string description,
            string requirements, int quota, OpportunityStatus status = OpportunityStatus.Published) =>
            new(Guid.NewGuid(), periodId, title, org, location, field, description, requirements, quota, 0, quota, status, Days(-10));

        var backend = O(spring.Id, "Thực tập sinh Backend .NET / ASP.NET Core", "FPT Software", "Hà Nội", "Software Engineering",
            "Tham gia xây dựng RESTful API theo Clean Architecture với ASP.NET Core và PostgreSQL. Làm việc cùng team Agile, code review hằng ngày và được mentor 1-1.",
            "Nắm vững C#, OOP, SQL cơ bản và Git. Ưu tiên ứng viên từng làm đồ án web.", 3);
        var qa = O(spring.Id, "Thực tập sinh QA / Automation Testing", "Viettel Digital", "Hà Nội", "Quality Assurance",
            "Viết kịch bản kiểm thử tích hợp API, kiểm thử tự động với Playwright và kiểm soát chất lượng hệ thống thanh toán số.",
            "Hiểu về REST API, Postman/Swagger và tư duy kiểm thử.", 2);
        var mobile = O(spring.Id, "Mobile Developer Intern (React Native)", "MoMo", "TP. Hồ Chí Minh", "Mobile",
            "Phát triển tính năng cho siêu ứng dụng ví điện tử hàng chục triệu người dùng. Tối ưu hiệu năng animation và trải nghiệm.",
            "JavaScript/TypeScript, React cơ bản. Có sản phẩm cá nhân là điểm cộng lớn.", 2);
        var data = O(spring.Id, "Data Analyst Intern", "Shopee Vietnam", "TP. Hồ Chí Minh", "Data",
            "Phân tích hành vi người dùng, xây dựng dashboard và hỗ trợ A/B test cho các chiến dịch khuyến mãi.",
            "SQL, Python (pandas), tư duy thống kê.", 4);
        var ai = O(spring.Id, "AI Engineer Intern — LLM Applications", "VinAI", "Hà Nội", "AI / ML",
            "Nghiên cứu và xây dựng ứng dụng mô hình ngôn ngữ lớn cho tiếng Việt: RAG, đánh giá mô hình, fine-tuning.",
            "Python, PyTorch, nền tảng toán tốt. Tiếng Anh đọc hiểu tài liệu.", 1);
        var design = O(spring.Id, "UI/UX Design Intern", "Tiki", "TP. Hồ Chí Minh", "Design",
            "Thiết kế giao diện, nghiên cứu người dùng và xây dựng design system cho ứng dụng thương mại điện tử.",
            "Figma, có portfolio. Hiểu nguyên tắc accessibility.", 2);
        var devops = O(spring.Id, "DevOps / Cloud Intern", "NashTech", "Đà Nẵng", "Cloud",
            "Vận hành CI/CD, container hóa dịch vụ với Docker/Kubernetes và giám sát hệ thống trên Azure.",
            "Linux cơ bản, Git, hiểu mạng máy tính.", 2);
        var security = O(spring.Id, "Security Analyst Intern", "CyStack", "Hà Nội", "Security",
            "Hỗ trợ kiểm thử xâm nhập ứng dụng web và phân tích lỗ hổng theo OWASP Top 10.",
            "Mạng máy tính, HTTP, Linux. Đã chơi CTF là điểm cộng.", 1, OpportunityStatus.Draft);
        var old = O(fall.Id, "Frontend Intern (React)", "KMS Technology", "TP. Hồ Chí Minh", "Software Engineering", "Kỳ cũ.", "React.", 2, OpportunityStatus.Closed);

        // Student 1: an in-progress placement at FPT (accepted) + a withdrawn application at MoMo
        var p1Id = Guid.NewGuid();
        var a1 = new ApplicationResponse(Guid.NewGuid(), spring.Id, s1.Id, backend.Id, ApplicationStatus.Accepted,
            "Em rất mong muốn được tham gia xây dựng hệ thống backend thực tế tại FPT Software.", "Hồ sơ tốt, phù hợp yêu cầu.",
            Days(-9), Days(-8), Days(-6), coord.Id, p1Id);
        var p1 = new PlacementResponse(p1Id, a1.Id, spring.Id, s1.Id, backend.Id, null, "Hoàng Đức Thắng", "thang.hd@fsoft.com.vn",
            PlacementStatus.InProgress, null, Days(-6), Days(-5), null);
        backend = backend with { AcceptedCount = 1, RemainingSlots = 2 };
        var a2 = new ApplicationResponse(Guid.NewGuid(), spring.Id, s1.Id, mobile.Id, ApplicationStatus.Withdrawn,
            "Em yêu thích React Native và đã có 2 ứng dụng cá nhân trên store.", "Tự động rút do đã nhận vị trí khác.",
            Days(-9), Days(-9), null, null, null);
        // Student 2: submitted + under review; student 3: submitted
        var b1 = new ApplicationResponse(Guid.NewGuid(), spring.Id, s2.Id, qa.Id, ApplicationStatus.Submitted,
            "Em đã có kinh nghiệm viết test tự động với Postman và Playwright trong đồ án môn học.", null,
            Days(-3), Days(-2), null, null, null);
        var b2 = b1 with
        {
            Id = Guid.NewGuid(), OpportunityId = data.Id, Status = ApplicationStatus.UnderReview,
            CoverLetter = "Em đam mê dữ liệu, thành thạo SQL và pandas.", SubmittedAtUtc = Days(-4),
        };
        var c1 = b1 with
        {
            Id = Guid.NewGuid(), StudentId = s3.Id, OpportunityId = ai.Id,
            CoverLetter = "Em từng đạt giải nhì Olympic Tin học sinh viên, nghiên cứu về NLP tiếng Việt.", SubmittedAtUtc = Days(-1),
        };

        (int D, string W, decimal H)[] logs =
        [
            (-5, "Onboarding, cài đặt môi trường dev, đọc tài liệu kiến trúc Clean Architecture của dự án.", 6m),
            (-4, "Làm quen codebase, viết unit test đầu tiên cho module Orders. Học xUnit + FluentAssertions.", 8m),
            (-3, "Implement endpoint GET /orders có phân trang + lọc theo trạng thái. Được review 2 vòng.", 7.5m),
            (-2, "Fix bug N+1 query bằng Include/AsSplitQuery. Đo lại hiệu năng giảm từ 900ms xuống 120ms.", 8m),
            (-1, "Tham gia sprint planning, nhận task tích hợp JWT refresh token rotation.", 5m),
        ];
        var today = DateOnly.FromDateTime(DateTime.Now);
        for (var i = 0; i < logs.Length; i++)
        {
            var (d, w, h) = logs[i];
            var fb = i < 2 ? (i == 0 ? "Khởi đầu tốt, nhớ ghi chú các quyết định kiến trúc nhé!" : "Test viết rõ ràng 👍") : null;
            _entries.Add(new ProgressEntryResponse(Guid.NewGuid(), p1.Id, today.AddDays(d), w, h, fb,
                i < 2 ? coord.Id : null, i < 2 ? Days(d + 1) : null, Days(d)));
        }

        // A completed placement from last period for student 2 (shows evaluation)
        var oldPId = Guid.NewGuid();
        var oldApp = b1 with
        {
            Id = Guid.NewGuid(), PeriodId = fall.Id, OpportunityId = old.Id, Status = ApplicationStatus.Accepted,
            SubmittedAtUtc = Days(-150), ReviewedAtUtc = Days(-145), CreatedAtUtc = Days(-152), CreatedPlacementId = oldPId,
        };
        var oldP = new PlacementResponse(oldPId, oldApp.Id, fall.Id, s2.Id, old.Id, null, "Võ Thanh Hà", "ha.vo@kms-technology.com",
            PlacementStatus.Completed, null, Days(-145), Days(-144), Days(-38));
        old = old with { AcceptedCount = 1, RemainingSlots = 1 };

        _opps.AddRange([backend, mobile, ai, qa, data, design, devops, security, old]);
        _apps.AddRange([a1, a2, b1, b2, c1, oldApp]);
        _placements.AddRange([p1, oldP]);

        var (total, outcome) = Scoring.Calculate(9.5m, 8.5m, 9m);
        _evals.Add(new EvaluationResponse(Guid.NewGuid(), oldP.Id, coord.Id, 9.5m, 8.5m, 9m, total, outcome,
            "Bình chủ động, tiếp thu nhanh và có tinh thần trách nhiệm cao. Hoàn thành xuất sắc dự án dashboard.", Days(-39)));

        _audit.Add(new AuditLogResponse(Guid.NewGuid(), coord.Id, "InternshipPeriod", spring.Id, "Opened", null, Days(-20)));
        _audit.Add(new AuditLogResponse(Guid.NewGuid(), coord.Id, "Application", a1.Id, "Accepted", "Hồ sơ tốt, phù hợp yêu cầu.", Days(-6)));
        _audit.Add(new AuditLogResponse(Guid.NewGuid(), s1.Id, "Placement", p1.Id, "Confirmed", null, Days(-5)));
        _audit.Add(new AuditLogResponse(Guid.NewGuid(), admin.Id, "User", s3.Id, "Created", null, Days(-30)));
    }

    // ================================================================== helpers

    private static readonly UserRole[] Student = [UserRole.Student];
    private static readonly UserRole[] Coord = [UserRole.InternshipCoordinator];
    private static readonly UserRole[] Admin = [UserRole.SystemAdministrator];
    private static readonly UserRole[] SC = [UserRole.Student, UserRole.InternshipCoordinator];
    private static readonly UserRole[] CA = [UserRole.InternshipCoordinator, UserRole.SystemAdministrator];
    private static readonly UserRole[] AnyAuth = [];

    private static ApiException Err(int status, string code, string message, Dictionary<string, string[]>? errors = null) =>
        new(status, code, message, errors);
    private static ApiException NotFound() => Err(404, "not_found", "Không tìm thấy dữ liệu.");
    private static ApiException Forbidden() => Err(403, "forbidden", "Bạn không có quyền thực hiện thao tác này.");
    private static ApiException Conflict(string m, string code = "invalid_state_transition") => Err(409, code, m);
    private static ApiException Validation(string field, string m) =>
        Err(400, "validation_failed", "Vui lòng kiểm tra lại thông tin.", new() { [field] = [m] });

    private static DateTimeOffset Now => DateTimeOffset.UtcNow;

    private static List<T> SortNewest<T>(IEnumerable<T> items, Func<T, DateTimeOffset> created) =>
        items.OrderByDescending(created).ToList(); // stable, like Array.prototype.sort

    private static T Find<T>(List<T> list, Func<T, Guid> id, Guid key) =>
        list.FirstOrDefault(x => id(x) == key) ?? throw NotFound();

    private static T Replace<T>(List<T> list, Func<T, Guid> id, T item)
    {
        var i = list.FindIndex(x => id(x) == id(item));
        list[i] = item;
        return item;
    }

    private UserResponse SaveUser(UserResponse x) => Replace(_users, u => u.Id, x);
    private PeriodResponse SavePeriod(PeriodResponse x) => Replace(_periods, p => p.Id, x);
    private OpportunityResponse SaveOpp(OpportunityResponse x) => Replace(_opps, o => o.Id, x);
    private ApplicationResponse SaveApp(ApplicationResponse x) => Replace(_apps, a => a.Id, x);
    private PlacementResponse SavePlacement(PlacementResponse x) => Replace(_placements, p => p.Id, x);
    private ProgressEntryResponse SaveEntry(ProgressEntryResponse x) => Replace(_entries, e => e.Id, x);

    private void Log(Guid actorId, string entityType, Guid entityId, string action, string? reason = null) =>
        _audit.Insert(0, new AuditLogResponse(Guid.NewGuid(), actorId, entityType, entityId, action,
            string.IsNullOrEmpty(reason) ? null : reason, Now));

    private static AuthUser ToAuth(UserResponse u) => new(u.Id, u.Email, u.FullName, u.Role, u.IsActive);

    private static bool Blank(string? s) => string.IsNullOrWhiteSpace(s);

    /// <summary>Simulated network latency, then the handler under the lock as the signed-in user.</summary>
    private async Task<T> Run<T>(UserRole[]? roles, Func<UserResponse, T> handler)
    {
        await Task.Delay(Random.Shared.Next(150, 301)).ConfigureAwait(false);
        lock (_gate)
        {
            var me = _currentUserId is { } id ? _users.FirstOrDefault(u => u.Id == id && u.IsActive) : null;
            if (me is null) throw Err(401, "unauthorized", "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
            if (roles is { Length: > 0 } && !roles.Contains(me.Role)) throw Forbidden();
            return handler(me);
        }
    }

    private static IReadOnlyList<T> Ro<T>(List<T> l) => l;

    // ================================================================== auth

    public async Task<AuthTokenResponse> LoginAsync(string email, string password)
    {
        await Task.Delay(Random.Shared.Next(150, 301)).ConfigureAwait(false);
        lock (_gate)
        {
            var key = (email ?? "").Trim().ToLowerInvariant();
            var u = _users.FirstOrDefault(x => x.Email.ToLowerInvariant() == key);
            if (u is null || _passwords[u.Id] != password) throw Err(401, "invalid_credentials", "Email hoặc mật khẩu không đúng.");
            if (!u.IsActive) throw Err(401, "account_locked", "Tài khoản đã bị khóa. Liên hệ quản trị viên.");
            _currentUserId = u.Id;
            return new AuthTokenResponse($"demo:{u.Id}", $"demo-refresh:{u.Id}:{Guid.NewGuid()}", Now.AddDays(1), ToAuth(u));
        }
    }

    public async Task LogoutAsync(string refreshToken)
    {
        try
        {
            await Run<object?>(AnyAuth, _ => null);
        }
        finally
        {
            lock (_gate) _currentUserId = null;
        }
    }

    // ================================================================== users

    public Task<AuthUser> GetMeAsync() => Run(AnyAuth, ToAuth);

    public Task<PagedResponse<UserResponse>> GetUsersAsync(UserRole? role = null, bool? isActive = null, int page = 1, int pageSize = 20) =>
        Run(Admin, _ =>
        {
            IEnumerable<UserResponse> list = _users;
            if (role is not null) list = list.Where(u => u.Role == role);
            if (isActive is not null) list = list.Where(u => u.IsActive == isActive);
            return PagedResponse<UserResponse>.From(SortNewest(list, u => u.CreatedAtUtc), page, pageSize);
        });

    public Task<UserResponse> CreateUserAsync(CreateUserRequest body) => Run(Admin, me =>
    {
        if (body.Email is null || !body.Email.Contains('@')) throw Validation("email", "Email không hợp lệ.");
        if (Blank(body.FullName)) throw Validation("fullName", "Vui lòng nhập họ tên.");
        if ((body.Password ?? "").Length < 6) throw Validation("password", "Mật khẩu tối thiểu 6 ký tự.");
        if (_users.Any(u => string.Equals(u.Email, body.Email, StringComparison.OrdinalIgnoreCase)))
            throw Err(409, "email_already_exists", "Email đã được sử dụng.");
        var u = new UserResponse(Guid.NewGuid(), body.Email.Trim(), body.FullName.Trim(), body.Role, true, Now);
        _users.Add(u);
        _passwords[u.Id] = body.Password!;
        Log(me.Id, "User", u.Id, "Created");
        return u;
    });

    public Task<UserResponse> SetUserStatusAsync(Guid id, bool isActive, string? reason) => Run(Admin, me =>
    {
        var u = Find(_users, x => x.Id, id);
        if (u.Id == me.Id) throw Conflict("Không thể tự khóa tài khoản của chính mình.", "cannot_lock_self");
        u = SaveUser(u with { IsActive = isActive });
        Log(me.Id, "User", u.Id, u.IsActive ? "Activated" : "Locked", reason);
        return u;
    });

    // ================================================================== periods

    public Task<IReadOnlyList<PeriodResponse>> GetPeriodsAsync(PeriodStatus? status = null) => Run(AnyAuth, _ =>
        Ro(SortNewest(_periods.Where(p => status is null || p.Status == status), p => p.CreatedAtUtc)));

    public Task<PeriodResponse> GetPeriodAsync(Guid id) => Run(AnyAuth, _ => Find(_periods, p => p.Id, id));

    private static void CheckPeriod(PeriodInput b)
    {
        if (Blank(b.Name)) throw Validation("name", "Vui lòng nhập tên kỳ.");
        if (b.EndDateUtc <= b.StartDateUtc) throw Validation("endDateUtc", "Ngày kết thúc phải sau ngày bắt đầu.");
        if (b.ApplicationDeadlineUtc > b.EndDateUtc) throw Validation("applicationDeadlineUtc", "Hạn nộp phải trước ngày kết thúc.");
        if (!(b.MaxApplicationsPerStudent >= 1)) throw Validation("maxApplicationsPerStudent", "Tối thiểu 1 hồ sơ.");
    }

    public Task<PeriodResponse> CreatePeriodAsync(PeriodInput b) => Run(Coord, me =>
    {
        CheckPeriod(b);
        var p = new PeriodResponse(Guid.NewGuid(), b.Name.Trim(), b.StartDateUtc, b.EndDateUtc, b.ApplicationDeadlineUtc,
            b.MaxApplicationsPerStudent, PeriodStatus.Draft, Now);
        _periods.Add(p);
        Log(me.Id, "InternshipPeriod", p.Id, "Created");
        return p;
    });

    public Task<PeriodResponse> UpdatePeriodAsync(Guid id, PeriodInput b) => Run(Coord, me =>
    {
        var p = Find(_periods, x => x.Id, id);
        if (p.Status != PeriodStatus.Draft) throw Conflict("Chỉ sửa được kỳ ở trạng thái Nháp.");
        CheckPeriod(b);
        p = SavePeriod(p with
        {
            Name = b.Name, StartDateUtc = b.StartDateUtc, EndDateUtc = b.EndDateUtc,
            ApplicationDeadlineUtc = b.ApplicationDeadlineUtc, MaxApplicationsPerStudent = b.MaxApplicationsPerStudent,
        });
        Log(me.Id, "InternshipPeriod", p.Id, "Updated");
        return p;
    });

    private Task<PeriodResponse> PeriodTransition(Guid id, PeriodStatus from, PeriodStatus to, string action) => Run(Coord, me =>
    {
        var p = Find(_periods, x => x.Id, id);
        if (p.Status != from) throw Conflict($"Không thể chuyển kỳ từ \"{p.Status}\" sang \"{to}\".");
        p = SavePeriod(p with { Status = to });
        Log(me.Id, "InternshipPeriod", p.Id, action);
        return p;
    });

    public Task<PeriodResponse> OpenPeriodAsync(Guid id) => PeriodTransition(id, PeriodStatus.Draft, PeriodStatus.Open, "Opened");
    public Task<PeriodResponse> ClosePeriodAsync(Guid id) => PeriodTransition(id, PeriodStatus.Open, PeriodStatus.Closed, "Closed");
    public Task<PeriodResponse> ArchivePeriodAsync(Guid id) => PeriodTransition(id, PeriodStatus.Closed, PeriodStatus.Archived, "Archived");

    public Task<PeriodResponse> ExtendDeadlineAsync(Guid id, DateTimeOffset newDeadlineUtc, string reason) => Run(Coord, me =>
    {
        var p = Find(_periods, x => x.Id, id);
        if (p.Status != PeriodStatus.Open) throw Conflict("Chỉ gia hạn được khi kỳ đang mở.");
        if (newDeadlineUtc <= p.ApplicationDeadlineUtc) throw Validation("newDeadlineUtc", "Hạn mới phải sau hạn hiện tại.");
        if (Blank(reason)) throw Validation("reason", "Vui lòng nhập lý do gia hạn.");
        p = SavePeriod(p with { ApplicationDeadlineUtc = newDeadlineUtc });
        Log(me.Id, "InternshipPeriod", p.Id, "DeadlineExtended", reason);
        return p;
    });

    // ================================================================== opportunities

    public Task<PagedResponse<OpportunityResponse>> SearchOpportunitiesAsync(OpportunitySearch q) => Run(AnyAuth, me =>
    {
        IEnumerable<OpportunityResponse> list = _opps;
        if (me.Role == UserRole.Student) list = list.Where(o => o.Status == OpportunityStatus.Published);
        if (!string.IsNullOrEmpty(q.Keyword))
        {
            var k = q.Keyword.ToLowerInvariant();
            list = list.Where(o => new[] { o.Title, o.Organization, o.Description, o.Field }.Any(s => (s ?? "").ToLowerInvariant().Contains(k)));
        }
        if (q.PeriodId is not null) list = list.Where(o => o.PeriodId == q.PeriodId);
        if (!string.IsNullOrEmpty(q.Location)) list = list.Where(o => o.Location.ToLowerInvariant().Contains(q.Location.ToLowerInvariant()));
        if (!string.IsNullOrEmpty(q.Field)) list = list.Where(o => o.Field == q.Field);
        if (q.Status is not null) list = list.Where(o => o.Status == q.Status);
        if (q.OnlyAvailable == true) list = list.Where(o => o.RemainingSlots > 0 && o.Status == OpportunityStatus.Published);
        return PagedResponse<OpportunityResponse>.From(list, q.Page, q.PageSize);
    });

    public Task<OpportunityResponse> GetOpportunityAsync(Guid id) => Run(AnyAuth, me =>
    {
        var o = Find(_opps, x => x.Id, id);
        if (me.Role == UserRole.Student && o.Status == OpportunityStatus.Draft) throw NotFound();
        return o;
    });

    private static void CheckOpp(string? title, string? organization, int quota)
    {
        if (Blank(title)) throw Validation("title", "Vui lòng nhập tên vị trí.");
        if (Blank(organization)) throw Validation("organization", "Vui lòng nhập đơn vị.");
        if (!(quota >= 1)) throw Validation("quota", "Chỉ tiêu tối thiểu là 1.");
    }

    public Task<OpportunityResponse> CreateOpportunityAsync(OpportunityCreateInput b) => Run(Coord, me =>
    {
        CheckOpp(b.Title, b.Organization, b.Quota);
        var p = Find(_periods, x => x.Id, b.PeriodId);
        if (p.Status is PeriodStatus.Archived or PeriodStatus.Closed) throw Conflict("Kỳ thực tập đã đóng.");
        var o = new OpportunityResponse(Guid.NewGuid(), b.PeriodId, b.Title, b.Organization, b.Location ?? "", b.Field ?? "",
            b.Description ?? "", b.Requirements ?? "", b.Quota, 0, b.Quota, OpportunityStatus.Draft, Now);
        _opps.Insert(0, o);
        Log(me.Id, "InternshipOpportunity", o.Id, "Created");
        return o;
    });

    public Task<OpportunityResponse> UpdateOpportunityAsync(Guid id, OpportunityInput b) => Run(Coord, me =>
    {
        var o = Find(_opps, x => x.Id, id);
        CheckOpp(b.Title, b.Organization, b.Quota);
        if (b.Quota < o.AcceptedCount) throw Validation("quota", "Chỉ tiêu không được nhỏ hơn số đã nhận.");
        o = SaveOpp(o with
        {
            Title = b.Title, Organization = b.Organization, Location = b.Location ?? "", Field = b.Field ?? "",
            Description = b.Description ?? "", Requirements = b.Requirements ?? "", Quota = b.Quota, RemainingSlots = b.Quota - o.AcceptedCount,
        });
        Log(me.Id, "InternshipOpportunity", o.Id, "Updated");
        return o;
    });

    public Task<OpportunityResponse> PublishOpportunityAsync(Guid id) => Run(Coord, me =>
    {
        var o = Find(_opps, x => x.Id, id);
        var p = Find(_periods, x => x.Id, o.PeriodId);
        if (p.Status != PeriodStatus.Open) throw Conflict("Chỉ công bố được khi kỳ thực tập đang mở.");
        if (o.Status == OpportunityStatus.Published) throw Conflict("Vị trí đã được công bố.");
        o = SaveOpp(o with { Status = OpportunityStatus.Published });
        Log(me.Id, "InternshipOpportunity", o.Id, "Published");
        return o;
    });

    public Task<OpportunityResponse> CloseOpportunityAsync(Guid id) => Run(Coord, me =>
    {
        var o = Find(_opps, x => x.Id, id);
        if (o.Status != OpportunityStatus.Published) throw Conflict("Chỉ đóng được vị trí đang công bố.");
        o = SaveOpp(o with { Status = OpportunityStatus.Closed });
        Log(me.Id, "InternshipOpportunity", o.Id, "Closed");
        return o;
    });

    // ================================================================== applications

    private ApplicationResponse OwnApp(UserResponse me, Guid id)
    {
        var a = Find(_apps, x => x.Id, id);
        if (me.Role == UserRole.Student && a.StudentId != me.Id) throw NotFound();
        return a;
    }

    private static readonly ApplicationStatus[] Withdrawable = [ApplicationStatus.Draft, ApplicationStatus.Submitted, ApplicationStatus.UnderReview];

    public Task<PagedResponse<ApplicationResponse>> GetApplicationsAsync(
        Guid? periodId = null, Guid? opportunityId = null, ApplicationStatus? status = null, int page = 1, int pageSize = 20) =>
        Run(SC, me =>
        {
            IEnumerable<ApplicationResponse> list = _apps;
            if (me.Role == UserRole.Student) list = list.Where(a => a.StudentId == me.Id);
            if (periodId is not null) list = list.Where(a => a.PeriodId == periodId);
            if (opportunityId is not null) list = list.Where(a => a.OpportunityId == opportunityId);
            if (status is not null) list = list.Where(a => a.Status == status);
            return PagedResponse<ApplicationResponse>.From(SortNewest(list, a => a.CreatedAtUtc), page, pageSize);
        });

    public Task<ApplicationResponse> GetApplicationAsync(Guid id) => Run(SC, me => OwnApp(me, id));

    public Task<ApplicationResponse> CreateApplicationAsync(Guid opportunityId, string coverLetter) => Run(Student, me =>
    {
        var o = Find(_opps, x => x.Id, opportunityId);
        if (o.Status != OpportunityStatus.Published) throw Validation("opportunityId", "Vị trí thực tập không còn nhận hồ sơ.");
        if ((coverLetter ?? "").Length > 4000) throw Validation("coverLetter", "Tối đa 4000 ký tự.");
        var dup = _apps.Any(a => a.StudentId == me.Id && a.OpportunityId == o.Id &&
                                 a.Status is not (ApplicationStatus.Withdrawn or ApplicationStatus.Rejected));
        if (dup) throw Err(409, "duplicate_application", "Bạn đã có hồ sơ cho vị trí này.");
        var a = new ApplicationResponse(Guid.NewGuid(), o.PeriodId, me.Id, o.Id, ApplicationStatus.Draft, coverLetter ?? "", null,
            Now, null, null, null, null);
        _apps.Add(a);
        Log(me.Id, "Application", a.Id, "Created");
        return a;
    });

    public Task<ApplicationResponse> UpdateApplicationAsync(Guid id, string coverLetter) => Run(Student, me =>
    {
        var a = OwnApp(me, id);
        if (a.Status != ApplicationStatus.Draft) throw Conflict("Chỉ sửa được hồ sơ nháp.");
        return SaveApp(a with { CoverLetter = coverLetter ?? "" });
    });

    public Task<ApplicationResponse> SubmitApplicationAsync(Guid id) => Run(Student, me =>
    {
        var a = OwnApp(me, id);
        if (a.Status != ApplicationStatus.Draft) throw Conflict("Hồ sơ đã được nộp trước đó.");
        var p = Find(_periods, x => x.Id, a.PeriodId);
        var o = Find(_opps, x => x.Id, a.OpportunityId);
        if (p.Status != PeriodStatus.Open || p.ApplicationDeadlineUtc < Now)
            throw Conflict("Đã hết hạn nộp hồ sơ của kỳ này.", "application_deadline_passed");
        if (o.Status != OpportunityStatus.Published || o.RemainingSlots <= 0)
            throw Conflict("Vị trí thực tập đã hết chỉ tiêu tiếp nhận.", "opportunity_quota_exceeded");
        var active = _apps.Count(x => x.StudentId == me.Id && x.PeriodId == p.Id &&
                                      x.Status is ApplicationStatus.Submitted or ApplicationStatus.UnderReview or ApplicationStatus.Accepted);
        if (active >= p.MaxApplicationsPerStudent)
            throw Conflict($"Bạn chỉ được nộp tối đa {p.MaxApplicationsPerStudent} hồ sơ trong kỳ này.", "application_limit_reached");
        a = SaveApp(a with { Status = ApplicationStatus.Submitted, SubmittedAtUtc = Now });
        Log(me.Id, "Application", a.Id, "Submitted");
        return a;
    });

    public Task<ApplicationResponse> WithdrawApplicationAsync(Guid id, string? reason) => Run(Student, me =>
    {
        var a = OwnApp(me, id);
        if (!Withdrawable.Contains(a.Status)) throw Conflict("Không thể rút hồ sơ ở trạng thái hiện tại.");
        a = SaveApp(a with { Status = ApplicationStatus.Withdrawn, ReviewReason = string.IsNullOrEmpty(reason) ? null : reason });
        Log(me.Id, "Application", a.Id, "Withdrawn", reason);
        return a;
    });

    public Task<ApplicationResponse> StartReviewAsync(Guid id) => Run(Coord, me =>
    {
        var a = Find(_apps, x => x.Id, id);
        if (a.Status != ApplicationStatus.Submitted) throw Conflict("Chỉ chuyển \"Đang xét\" khi hồ sơ đã nộp.");
        a = SaveApp(a with { Status = ApplicationStatus.UnderReview });
        Log(me.Id, "Application", a.Id, "StartedReview");
        return a;
    });

    public Task<ApplicationResponse> ReviewApplicationAsync(Guid id, ReviewDecision decision, string? reason) => Run(Coord, me =>
    {
        var a = Find(_apps, x => x.Id, id);
        if (a.Status is not (ApplicationStatus.Submitted or ApplicationStatus.UnderReview))
            throw Conflict("Hồ sơ không ở trạng thái chờ duyệt.");
        if (decision == ReviewDecision.Reject)
        {
            if (Blank(reason)) throw Validation("reason", "Bắt buộc nhập lý do khi từ chối.");
            a = a with { Status = ApplicationStatus.Rejected };
        }
        else
        {
            var o = Find(_opps, x => x.Id, a.OpportunityId);
            if (o.RemainingSlots <= 0) throw Conflict("Vị trí thực tập đã hết chỉ tiêu tiếp nhận.", "opportunity_quota_exceeded");
            SaveOpp(o with { AcceptedCount = o.AcceptedCount + 1, RemainingSlots = o.RemainingSlots - 1 });
            var p = new PlacementResponse(Guid.NewGuid(), a.Id, a.PeriodId, a.StudentId, a.OpportunityId, null, null, null,
                PlacementStatus.PendingConfirmation, null, Now, null, null);
            _placements.Add(p);
            a = a with { Status = ApplicationStatus.Accepted, CreatedPlacementId = p.Id };
        }
        a = SaveApp(a with { ReviewReason = string.IsNullOrEmpty(reason) ? null : reason, ReviewedAtUtc = Now, ReviewedById = me.Id });
        Log(me.Id, "Application", a.Id, a.Status.ToString(), reason);
        return a;
    });

    // ================================================================== placements

    private PlacementResponse OwnPlacement(UserResponse me, Guid id)
    {
        var p = Find(_placements, x => x.Id, id);
        if (me.Role == UserRole.Student && p.StudentId != me.Id) throw NotFound();
        return p;
    }

    private static bool Ended(PlacementStatus s) => s is PlacementStatus.Completed or PlacementStatus.Cancelled;

    public Task<PagedResponse<PlacementResponse>> GetPlacementsAsync(Guid? periodId = null, PlacementStatus? status = null, int page = 1, int pageSize = 20) =>
        Run(SC, me =>
        {
            IEnumerable<PlacementResponse> list = _placements;
            if (me.Role == UserRole.Student) list = list.Where(p => p.StudentId == me.Id);
            if (periodId is not null) list = list.Where(p => p.PeriodId == periodId);
            if (status is not null) list = list.Where(p => p.Status == status);
            return PagedResponse<PlacementResponse>.From(SortNewest(list, p => p.CreatedAtUtc), page, pageSize);
        });

    public Task<PlacementResponse> GetPlacementAsync(Guid id) => Run(SC, me => OwnPlacement(me, id));

    public Task<PlacementResponse> ConfirmPlacementAsync(Guid id) => Run(Student, me =>
    {
        var p = OwnPlacement(me, id);
        if (p.Status != PlacementStatus.PendingConfirmation) throw Conflict("Đợt thực tập không chờ xác nhận.");
        p = SavePlacement(p with { Status = PlacementStatus.InProgress, ConfirmedAtUtc = Now });
        // auto-withdraw other active applications in the same period
        foreach (var a in _apps.Where(a => a.StudentId == me.Id && a.PeriodId == p.PeriodId && a.Id != p.ApplicationId &&
                                           Withdrawable.Contains(a.Status)).ToList())
            SaveApp(a with { Status = ApplicationStatus.Withdrawn, ReviewReason = "Tự động rút do đã xác nhận vị trí khác." });
        Log(me.Id, "Placement", p.Id, "Confirmed");
        return p;
    });

    public Task<PlacementResponse> CancelPlacementAsync(Guid id, string reason) => Run(SC, me =>
    {
        var p = OwnPlacement(me, id);
        if (me.Role == UserRole.Student && p.Status != PlacementStatus.PendingConfirmation) throw Forbidden();
        if (Ended(p.Status)) throw Conflict("Không thể hủy đợt thực tập đã kết thúc.");
        if (Blank(reason)) throw Validation("reason", "Vui lòng nhập lý do.");
        p = SavePlacement(p with { Status = PlacementStatus.Cancelled, CancelReason = reason });
        var o = Find(_opps, x => x.Id, p.OpportunityId);
        var accepted = Math.Max(0, o.AcceptedCount - 1);
        SaveOpp(o with { AcceptedCount = accepted, RemainingSlots = o.Quota - accepted });
        Log(me.Id, "Placement", p.Id, "Cancelled", reason);
        return p;
    });

    public Task<PlacementResponse> AssignSupervisorAsync(Guid id, string supervisorName, string supervisorContact) => Run(Coord, me =>
    {
        var p = Find(_placements, x => x.Id, id);
        if (Ended(p.Status)) throw Conflict("Đợt thực tập đã kết thúc.");
        if (Blank(supervisorName)) throw Validation("supervisorName", "Vui lòng nhập tên người hướng dẫn.");
        p = SavePlacement(p with { SupervisorName = supervisorName.Trim(), SupervisorContact = supervisorContact?.Trim() ?? "" });
        Log(me.Id, "Placement", p.Id, "SupervisorAssigned");
        return p;
    });

    public Task<PlacementResponse> StartEvaluationAsync(Guid id) => Run(Coord, me =>
    {
        var p = Find(_placements, x => x.Id, id);
        if (p.Status != PlacementStatus.InProgress) throw Conflict("Chỉ chuyển sang đánh giá khi đang thực tập.");
        p = SavePlacement(p with { Status = PlacementStatus.AwaitingEvaluation });
        Log(me.Id, "Placement", p.Id, "AwaitingEvaluation");
        return p;
    });

    public Task<PlacementResponse> CompletePlacementAsync(Guid id) => Run(Coord, me =>
    {
        var p = Find(_placements, x => x.Id, id);
        if (p.Status != PlacementStatus.AwaitingEvaluation) throw Conflict("Chỉ chốt hoàn tất khi đang chờ đánh giá.");
        if (!_evals.Any(e => e.PlacementId == p.Id)) throw Conflict("Cần lưu phiếu đánh giá trước khi chốt.", "evaluation_required");
        p = SavePlacement(p with { Status = PlacementStatus.Completed, CompletedAtUtc = Now });
        Log(me.Id, "Placement", p.Id, "Completed");
        return p;
    });

    // ================================================================== progress entries

    public Task<IReadOnlyList<ProgressEntryResponse>> GetProgressEntriesAsync(Guid placementId) => Run(SC, me =>
    {
        OwnPlacement(me, placementId);
        return Ro(_entries.Where(e => e.PlacementId == placementId).OrderByDescending(e => e.EntryDate).ToList());
    });

    private static void CheckEntry(ProgressEntryInput b)
    {
        if (Blank(b.WorkSummary)) throw Validation("workSummary", "Vui lòng mô tả công việc.");
        if (!(b.HoursSpent > 0 && b.HoursSpent <= 24)) throw Validation("hoursSpent", "Số giờ phải trong khoảng (0, 24].");
        if (b.EntryDate > DateOnly.FromDateTime(DateTime.Now)) throw Validation("entryDate", "Không ghi nhật ký cho ngày tương lai.");
    }

    public Task<ProgressEntryResponse> CreateProgressEntryAsync(Guid placementId, ProgressEntryInput b) => Run(Student, me =>
    {
        var p = OwnPlacement(me, placementId);
        if (p.Status != PlacementStatus.InProgress) throw Conflict("Chỉ ghi nhật ký khi đang thực tập.");
        CheckEntry(b);
        var e = new ProgressEntryResponse(Guid.NewGuid(), p.Id, b.EntryDate, b.WorkSummary.Trim(), b.HoursSpent, null, null, null, Now);
        _entries.Add(e);
        return e;
    });

    public Task<ProgressEntryResponse> UpdateProgressEntryAsync(Guid placementId, Guid entryId, ProgressEntryInput b) => Run(Student, me =>
    {
        var p = OwnPlacement(me, placementId);
        var e = Find(_entries, x => x.Id, entryId);
        if (p.Status != PlacementStatus.InProgress) throw Conflict("Chỉ sửa nhật ký khi đang thực tập.");
        if (!string.IsNullOrEmpty(e.Feedback)) throw Conflict("Mục đã có phản hồi, không thể sửa.");
        CheckEntry(b);
        return SaveEntry(e with { EntryDate = b.EntryDate, WorkSummary = b.WorkSummary.Trim(), HoursSpent = b.HoursSpent });
    });

    public Task<ProgressEntryResponse> AddFeedbackAsync(Guid placementId, Guid entryId, string feedback) => Run(Coord, me =>
    {
        var e = Find(_entries, x => x.Id, entryId);
        if (Blank(feedback)) throw Validation("feedback", "Vui lòng nhập phản hồi.");
        return SaveEntry(e with { Feedback = feedback.Trim(), FeedbackById = me.Id, FeedbackAtUtc = Now });
    });

    // ================================================================== evaluations

    public async Task<EvaluationResponse?> GetEvaluationAsync(Guid placementId)
    {
        try
        {
            return await Run(SC, me =>
            {
                var p = OwnPlacement(me, placementId);
                if (me.Role == UserRole.Student && p.Status != PlacementStatus.Completed) throw Forbidden();
                return _evals.FirstOrDefault(x => x.PlacementId == p.Id) ?? throw NotFound();
            });
        }
        catch (ApiException e) when (e.Status == 404)
        {
            return null;
        }
    }

    public Task<EvaluationResponse> UpsertEvaluationAsync(Guid placementId, EvaluationInput b) => Run(Coord, me =>
    {
        var p = Find(_placements, x => x.Id, placementId);
        if (p.Status != PlacementStatus.AwaitingEvaluation) throw Conflict("Chỉ đánh giá khi đợt thực tập đang chờ đánh giá.");
        foreach (var (f, v) in new[] { ("attitudeScore", b.AttitudeScore), ("technicalScore", b.TechnicalScore), ("reportingScore", b.ReportingScore) })
            if (!(v >= 0 && v <= 10)) throw Validation(f, "Điểm phải trong đoạn [0.0, 10.0].");
        if ((b.Comments ?? "").Trim().Length < 10) throw Validation("comments", "Nhận xét tối thiểu 10 ký tự.");
        var (total, outcome) = Scoring.Calculate(b.AttitudeScore, b.TechnicalScore, b.ReportingScore);
        var i = _evals.FindIndex(x => x.PlacementId == p.Id);
        var e = new EvaluationResponse(i >= 0 ? _evals[i].Id : Guid.NewGuid(), p.Id, me.Id, b.AttitudeScore, b.TechnicalScore,
            b.ReportingScore, total, outcome, b.Comments!.Trim(), Now);
        if (i >= 0) _evals[i] = e;
        else _evals.Add(e);
        Log(me.Id, "Evaluation", e.Id, "Saved");
        return e;
    });

    // ================================================================== audit

    public Task<PagedResponse<AuditLogResponse>> SearchAuditAsync(string? entityType = null, Guid? entityId = null, Guid? actorId = null, int page = 1, int pageSize = 20) =>
        Run(CA, _ =>
        {
            IEnumerable<AuditLogResponse> list = _audit;
            if (!string.IsNullOrEmpty(entityType)) list = list.Where(a => a.EntityType == entityType);
            if (entityId is not null) list = list.Where(a => a.EntityId == entityId);
            if (actorId is not null) list = list.Where(a => a.ActorId == actorId);
            return PagedResponse<AuditLogResponse>.From(SortNewest(list, a => a.CreatedAtUtc), page, pageSize);
        });
}
