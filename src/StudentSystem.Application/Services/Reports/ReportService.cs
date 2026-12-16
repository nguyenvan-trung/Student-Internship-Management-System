using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Evaluations;
using StudentSystem.Domain.Placements;

namespace StudentSystem.Application.Services.Reports;

public sealed record DashboardReportFilter(
    Guid? PeriodId = null,
    Guid? CompanyId = null,
    string? Organization = null,
    Guid? TrainingProgramId = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null);

public sealed record RateMetricDto(
    int Numerator,
    int Denominator,
    decimal Percentage,
    bool IsDenominatorZero);

public sealed record EvaluationGroupSummaryDto(
    string GroupKey,
    string GroupName,
    int EvaluationCount,
    decimal AverageTotalScore,
    decimal AverageAttitudeScore,
    decimal AverageTechnicalScore,
    decimal AverageReportingScore,
    int PassCount,
    int FailCount);

public sealed record CompanyParticipationItemDto(
    Guid? CompanyId,
    string CompanyCode,
    string CompanyName,
    int Capacity,
    int PlacementCount,
    int ActivePlacementCount,
    int CompletedPlacementCount);

public sealed record LateProgressEntryItemDto(
    Guid EntryId,
    Guid PlacementId,
    Guid StudentId,
    string StudentName,
    string? StudentCode,
    int? WeekNumber,
    DateOnly EntryDate,
    DateTimeOffset? DueDateUtc,
    DateTimeOffset SubmittedAtUtc);

public sealed record DashboardReportDto(
    DashboardReportFilter AppliedFilter,
    int TotalStudents,
    int TotalPlacements,
    int ActivePlacements,
    int CompletedPlacements,
    int CancelledPlacements,
    RateMetricDto PlacementRate,
    RateMetricDto CompletionRate,
    int TotalEvaluations,
    decimal AverageTotalScore,
    int PassCount,
    int FailCount,
    IReadOnlyList<EvaluationGroupSummaryDto> EvaluationsByCompany,
    IReadOnlyList<EvaluationGroupSummaryDto> EvaluationsByProgram,
    IReadOnlyList<EvaluationGroupSummaryDto> EvaluationsByEvaluatorRole,
    int ParticipatingCompanyCount,
    IReadOnlyList<CompanyParticipationItemDto> PlacementsByCompany,
    int LateProgressEntryCount,
    IReadOnlyList<LateProgressEntryItemDto> LateProgressEntries);

public sealed record ExportedReportFile(string FileName, string ContentType, byte[] Content);

public interface IReportService
{
    Task<DashboardReportDto> GetDashboardAsync(DashboardReportFilter filter, CancellationToken cancellationToken = default);
    Task<ExportedReportFile> ExportDashboardAsync(DashboardReportFilter filter, string format, CancellationToken cancellationToken = default);
}

public sealed class ReportService : IReportService
{
    private readonly IUserRepository _users;
    private readonly ITrainingProgramRepository _programs;
    private readonly ICompanyRepository _companies;
    private readonly IOpportunityRepository _opportunities;
    private readonly IPlacementRepository _placements;
    private readonly IEvaluationRepository _evaluations;
    private readonly IProgressEntryRepository _progressEntries;

    public ReportService(
        IUserRepository users,
        ITrainingProgramRepository programs,
        ICompanyRepository companies,
        IOpportunityRepository opportunities,
        IPlacementRepository placements,
        IEvaluationRepository evaluations,
        IProgressEntryRepository progressEntries)
    {
        _users = users;
        _programs = programs;
        _companies = companies;
        _opportunities = opportunities;
        _placements = placements;
        _evaluations = evaluations;
        _progressEntries = progressEntries;
    }

    public async Task<DashboardReportDto> GetDashboardAsync(DashboardReportFilter filter, CancellationToken cancellationToken = default)
    {
        // S05: Load ALL matching data across the entire dataset (never limited to a single page)
        var allStudents = await _users.GetAllStudentsAsync(filter.TrainingProgramId, cancellationToken);
        var studentMap = allStudents.ToDictionary(s => s.Id);
        var programMap = (await _programs.GetAllAsync(cancellationToken)).ToDictionary(p => p.Id);
        var companyMap = (await _companies.GetAllAsync(null, cancellationToken)).ToDictionary(c => c.Id);
        var oppMap = (await _opportunities.GetAllAsync(cancellationToken)).ToDictionary(o => o.Id);
        var allPlacements = await _placements.GetAllAsync(cancellationToken);
        var allEvaluations = await _evaluations.GetAllAsync(cancellationToken);

        // S09: Apply filters consistently across KPIs, groups, and detail lists
        var filteredPlacements = allPlacements.Where(p =>
        {
            if (filter.PeriodId.HasValue && p.PeriodId != filter.PeriodId.Value)
                return false;

            if (filter.TrainingProgramId.HasValue && !studentMap.ContainsKey(p.StudentId))
                return false;

            if (filter.FromUtc.HasValue && p.CreatedAtUtc < filter.FromUtc.Value)
                return false;

            if (filter.ToUtc.HasValue && p.CreatedAtUtc > filter.ToUtc.Value)
                return false;

            if (oppMap.TryGetValue(p.OpportunityId, out var opp))
            {
                if (filter.CompanyId.HasValue && opp.CompanyId != filter.CompanyId.Value)
                    return false;

                if (!string.IsNullOrWhiteSpace(filter.Organization) &&
                    !opp.Organization.Contains(filter.Organization.Trim(), StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            else if (filter.CompanyId.HasValue || !string.IsNullOrWhiteSpace(filter.Organization))
            {
                return false;
            }

            return true;
        }).ToList();

        var placementIds = filteredPlacements.Select(p => p.Id).ToHashSet();
        var placementMap = filteredPlacements.ToDictionary(p => p.Id);

        // S06: Placement Rate & Completion Rate with explicit numerator, denominator, and zero-denominator handling
        var totalStudents = allStudents.Count;
        var placedStudentCount = filteredPlacements
            .Where(p => p.Status is PlacementStatus.InProgress or PlacementStatus.AwaitingEvaluation or PlacementStatus.Completed)
            .Select(p => p.StudentId)
            .Distinct()
            .Count();

        var nonCancelledPlacements = filteredPlacements.Where(p => p.Status != PlacementStatus.Cancelled).ToList();
        var activePlacements = filteredPlacements.Count(p => p.Status is PlacementStatus.InProgress or PlacementStatus.AwaitingEvaluation);
        var completedPlacements = filteredPlacements.Count(p => p.Status == PlacementStatus.Completed);
        var cancelledPlacements = filteredPlacements.Count(p => p.Status == PlacementStatus.Cancelled);

        var placementRate = BuildRate(placedStudentCount, totalStudents);
        var completionRate = BuildRate(completedPlacements, nonCancelledPlacements.Count);

        // S07: Average score & comparison by Company, Program, and EvaluatorRole
        var filteredEvaluations = allEvaluations.Where(e => placementIds.Contains(e.PlacementId)).ToList();
        var totalEvaluations = filteredEvaluations.Count;
        var avgTotal = totalEvaluations == 0 ? 0m : Math.Round(filteredEvaluations.Average(e => e.TotalScore), 2);
        var passCount = filteredEvaluations.Count(e => e.Outcome == EvaluationOutcome.Pass);
        var failCount = filteredEvaluations.Count(e => e.Outcome == EvaluationOutcome.Fail);

        var evalsByCompany = filteredEvaluations
            .GroupBy(e =>
            {
                var pl = placementMap[e.PlacementId];
                if (oppMap.TryGetValue(pl.OpportunityId, out var opp))
                {
                    if (opp.CompanyId.HasValue && companyMap.TryGetValue(opp.CompanyId.Value, out var comp))
                        return (Key: comp.Code, Name: comp.Name);
                    return (Key: opp.Organization, Name: opp.Organization);
                }
                return (Key: "UNKNOWN", Name: "Không xác định");
            })
            .Select(g => BuildEvalGroup(g.Key.Key, g.Key.Name, g))
            .OrderByDescending(g => g.AverageTotalScore)
            .ToList();

        var evalsByProgram = filteredEvaluations
            .GroupBy(e =>
            {
                var pl = placementMap[e.PlacementId];
                if (studentMap.TryGetValue(pl.StudentId, out var stu) &&
                    stu.TrainingProgramId.HasValue &&
                    programMap.TryGetValue(stu.TrainingProgramId.Value, out var prog))
                {
                    return (Key: prog.Code, Name: prog.Name);
                }
                return (Key: "UNASSIGNED", Name: "Chưa gán chương trình");
            })
            .Select(g => BuildEvalGroup(g.Key.Key, g.Key.Name, g))
            .OrderByDescending(g => g.AverageTotalScore)
            .ToList();

        var evalsByRole = filteredEvaluations
            .GroupBy(e => e.EvaluatorRole.ToString())
            .Select(g => BuildEvalGroup(g.Key, g.Key, g))
            .OrderBy(g => g.GroupKey)
            .ToList();

        // S08: Participating companies & placements per company
        var placementsByCompany = filteredPlacements
            .GroupBy(p =>
            {
                if (oppMap.TryGetValue(p.OpportunityId, out var opp))
                {
                    if (opp.CompanyId.HasValue && companyMap.TryGetValue(opp.CompanyId.Value, out var comp))
                        return (Id: (Guid?)comp.Id, Code: comp.Code, Name: comp.Name, Capacity: comp.Capacity);
                    return (Id: (Guid?)null, Code: opp.Organization, Name: opp.Organization, Capacity: opp.Quota);
                }
                return (Id: (Guid?)null, Code: "UNKNOWN", Name: "Không xác định", Capacity: 0);
            })
            .Select(g => new CompanyParticipationItemDto(
                g.Key.Id,
                g.Key.Code,
                g.Key.Name,
                g.Key.Capacity,
                g.Count(),
                g.Count(x => x.Status is PlacementStatus.InProgress or PlacementStatus.AwaitingEvaluation),
                g.Count(x => x.Status == PlacementStatus.Completed)))
            .OrderByDescending(x => x.PlacementCount)
            .ToList();

        // S08: Late progress entries
        var lateEntriesRaw = await _progressEntries.GetLateEntriesAsync(placementIds, cancellationToken);
        var lateEntries = lateEntriesRaw.Select(e =>
        {
            var pl = placementMap[e.PlacementId];
            studentMap.TryGetValue(pl.StudentId, out var stu);
            return new LateProgressEntryItemDto(
                e.Id,
                e.PlacementId,
                pl.StudentId,
                stu?.FullName ?? "Unknown",
                stu?.StudentCode,
                e.WeekNumber,
                e.EntryDate,
                e.DueDateUtc,
                e.SubmittedAtUtc);
        }).ToList();

        return new DashboardReportDto(
            filter,
            totalStudents,
            filteredPlacements.Count,
            activePlacements,
            completedPlacements,
            cancelledPlacements,
            placementRate,
            completionRate,
            totalEvaluations,
            avgTotal,
            passCount,
            failCount,
            evalsByCompany,
            evalsByProgram,
            evalsByRole,
            placementsByCompany.Count,
            placementsByCompany,
            lateEntries.Count,
            lateEntries);
    }

    public async Task<ExportedReportFile> ExportDashboardAsync(DashboardReportFilter filter, string format, CancellationToken cancellationToken = default)
    {
        var report = await GetDashboardAsync(filter, cancellationToken);
        var normalized = (format ?? "csv").Trim().ToLowerInvariant();

        return normalized switch
        {
            "json" => new ExportedReportFile(
                "internship-dashboard-report.json",
                "application/json",
                Encoding.UTF8.GetBytes(JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }))),

            "xml" => new ExportedReportFile(
                "internship-dashboard-report.xml",
                "application/xml",
                Encoding.UTF8.GetBytes(BuildXmlExport(report))),

            "csv" => new ExportedReportFile(
                "internship-dashboard-report.csv",
                "text/csv",
                Encoding.UTF8.GetBytes(BuildCsvExport(report))),

            _ => throw new BusinessRuleException("Định dạng xuất báo cáo chỉ hỗ trợ: csv, json, xml.", "unsupported_export_format")
        };
    }

    private static RateMetricDto BuildRate(int numerator, int denominator)
    {
        if (denominator <= 0)
            return new RateMetricDto(numerator, 0, 0m, IsDenominatorZero: true);

        var pct = Math.Round((decimal)numerator * 100m / denominator, 2, MidpointRounding.AwayFromZero);
        return new RateMetricDto(numerator, denominator, pct, IsDenominatorZero: false);
    }

    private static EvaluationGroupSummaryDto BuildEvalGroup(string key, string name, IEnumerable<Evaluation> group)
    {
        var list = group.ToList();
        return new EvaluationGroupSummaryDto(
            key,
            name,
            list.Count,
            Math.Round(list.Average(e => e.TotalScore), 2),
            Math.Round(list.Average(e => e.AttitudeScore), 2),
            Math.Round(list.Average(e => e.TechnicalScore), 2),
            Math.Round(list.Average(e => e.ReportingScore), 2),
            list.Count(e => e.Outcome == EvaluationOutcome.Pass),
            list.Count(e => e.Outcome == EvaluationOutcome.Fail));
    }

    private static string BuildCsvExport(DashboardReportDto r)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Section,Metric,Value,Numerator,Denominator,Percentage");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"KPI,TotalStudents,{r.TotalStudents},,,"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"KPI,TotalPlacements,{r.TotalPlacements},,,"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"KPI,PlacementRate,,{r.PlacementRate.Numerator},{r.PlacementRate.Denominator},{r.PlacementRate.Percentage}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"KPI,CompletionRate,,{r.CompletionRate.Numerator},{r.CompletionRate.Denominator},{r.CompletionRate.Percentage}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"KPI,AverageTotalScore,{r.AverageTotalScore},{r.PassCount},{r.TotalEvaluations},"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"KPI,ParticipatingCompanyCount,{r.ParticipatingCompanyCount},,,"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"KPI,LateProgressEntryCount,{r.LateProgressEntryCount},,,"));

        foreach (var c in r.PlacementsByCompany)
        {
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Company,\"{EscapeCsv(c.CompanyName)}\",{c.PlacementCount},{c.CompletedPlacementCount},{c.Capacity},"));
        }

        return sb.ToString();
    }

    private static string BuildXmlExport(DashboardReportDto r)
    {
        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement("DashboardReport",
                new XElement("TotalStudents", r.TotalStudents),
                new XElement("TotalPlacements", r.TotalPlacements),
                new XElement("PlacementRate",
                    new XAttribute("numerator", r.PlacementRate.Numerator),
                    new XAttribute("denominator", r.PlacementRate.Denominator),
                    new XAttribute("percentage", r.PlacementRate.Percentage),
                    new XAttribute("isDenominatorZero", r.PlacementRate.IsDenominatorZero)),
                new XElement("CompletionRate",
                    new XAttribute("numerator", r.CompletionRate.Numerator),
                    new XAttribute("denominator", r.CompletionRate.Denominator),
                    new XAttribute("percentage", r.CompletionRate.Percentage),
                    new XAttribute("isDenominatorZero", r.CompletionRate.IsDenominatorZero)),
                new XElement("AverageTotalScore", r.AverageTotalScore),
                new XElement("ParticipatingCompanyCount", r.ParticipatingCompanyCount),
                new XElement("LateProgressEntryCount", r.LateProgressEntryCount),
                new XElement("Companies",
                    r.PlacementsByCompany.Select(c =>
                        new XElement("Company",
                            new XAttribute("code", c.CompanyCode),
                            new XAttribute("name", c.CompanyName),
                            new XAttribute("capacity", c.Capacity),
                            new XAttribute("placements", c.PlacementCount),
                            new XAttribute("completed", c.CompletedPlacementCount))))));
        return doc.ToString();
    }

    private static string EscapeCsv(string value) => value.Replace("\"", "\"\"");
}
