using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Companies;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Programs;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Xml;

public sealed record XmlImportResultDto(
    Guid PeriodId,
    Guid CompanyId,
    Guid OpportunityId,
    Guid StudentId,
    Guid ApplicationId,
    Guid PlacementId,
    string StudentCode,
    string CompanyCode,
    PlacementStatus PlacementStatus);

public interface IInternshipXmlService
{
    string GetXsdSchema();
    Task<string> ExportPlacementXmlAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task<XmlImportResultDto> ImportPlacementXmlAsync(string xmlContent, CancellationToken cancellationToken = default);
}

public sealed class InternshipXmlService : IInternshipXmlService
{
    public const string TargetNamespace = "urn:sims:internship-record:v1";

    // S02: Strict XSD validating student identity, training program, company, period dates, opportunity & supervisors
    private const string InternshipRecordXsd = """
        <?xml version="1.0" encoding="utf-8"?>
        <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"
                   targetNamespace="urn:sims:internship-record:v1"
                   xmlns:tns="urn:sims:internship-record:v1"
                   elementFormDefault="qualified">

          <xs:simpleType name="NonEmptyString">
            <xs:restriction base="xs:string">
              <xs:minLength value="1"/>
              <xs:pattern value=".*\S.*"/>
            </xs:restriction>
          </xs:simpleType>

          <xs:simpleType name="EmailType">
            <xs:restriction base="xs:string">
              <xs:pattern value="[^@\s]+@[^@\s]+\.[^@\s]+"/>
            </xs:restriction>
          </xs:simpleType>

          <xs:simpleType name="CodeType">
            <xs:restriction base="xs:string">
              <xs:pattern value="[A-Za-z0-9_-]{2,32}"/>
            </xs:restriction>
          </xs:simpleType>

          <xs:simpleType name="PositiveInt">
            <xs:restriction base="xs:int">
              <xs:minInclusive value="1"/>
            </xs:restriction>
          </xs:simpleType>

          <xs:element name="InternshipRecord">
            <xs:complexType>
              <xs:sequence>
                <xs:element name="Student">
                  <xs:complexType>
                    <xs:sequence>
                      <xs:element name="StudentCode" type="tns:CodeType"/>
                      <xs:element name="FullName" type="tns:NonEmptyString"/>
                      <xs:element name="Email" type="tns:EmailType"/>
                      <xs:element name="ProgramCode" type="tns:CodeType"/>
                      <xs:element name="ProgramName" type="tns:NonEmptyString"/>
                    </xs:sequence>
                  </xs:complexType>
                </xs:element>
                <xs:element name="Company">
                  <xs:complexType>
                    <xs:sequence>
                      <xs:element name="CompanyCode" type="tns:CodeType"/>
                      <xs:element name="Name" type="tns:NonEmptyString"/>
                      <xs:element name="Address" type="xs:string" minOccurs="0"/>
                      <xs:element name="ContactEmail" type="tns:EmailType" minOccurs="0"/>
                      <xs:element name="Capacity" type="tns:PositiveInt"/>
                    </xs:sequence>
                  </xs:complexType>
                </xs:element>
                <xs:element name="Period">
                  <xs:complexType>
                    <xs:sequence>
                      <xs:element name="Name" type="tns:NonEmptyString"/>
                      <xs:element name="StartDateUtc" type="xs:dateTime"/>
                      <xs:element name="EndDateUtc" type="xs:dateTime"/>
                      <xs:element name="ApplicationDeadlineUtc" type="xs:dateTime"/>
                    </xs:sequence>
                  </xs:complexType>
                </xs:element>
                <xs:element name="Opportunity">
                  <xs:complexType>
                    <xs:sequence>
                      <xs:element name="Title" type="tns:NonEmptyString"/>
                      <xs:element name="Location" type="tns:NonEmptyString"/>
                      <xs:element name="Field" type="tns:NonEmptyString"/>
                      <xs:element name="Quota" type="tns:PositiveInt"/>
                    </xs:sequence>
                  </xs:complexType>
                </xs:element>
                <xs:element name="Placement">
                  <xs:complexType>
                    <xs:sequence>
                      <xs:element name="StartDateUtc" type="xs:dateTime"/>
                      <xs:element name="EndDateUtc" type="xs:dateTime"/>
                      <xs:element name="CompanySupervisorName" type="tns:NonEmptyString"/>
                      <xs:element name="CompanySupervisorEmail" type="tns:EmailType" minOccurs="0"/>
                      <xs:element name="LecturerSupervisorName" type="tns:NonEmptyString" minOccurs="0"/>
                      <xs:element name="LecturerSupervisorEmail" type="tns:EmailType" minOccurs="0"/>
                    </xs:sequence>
                  </xs:complexType>
                </xs:element>
              </xs:sequence>
            </xs:complexType>
          </xs:element>
        </xs:schema>
        """;

    private readonly IUserRepository _users;
    private readonly ITrainingProgramRepository _programs;
    private readonly ICompanyRepository _companies;
    private readonly IInternshipPeriodRepository _periods;
    private readonly IOpportunityRepository _opportunities;
    private readonly IApplicationRepository _applications;
    private readonly IPlacementRepository _placements;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public InternshipXmlService(
        IUserRepository users,
        ITrainingProgramRepository programs,
        ICompanyRepository companies,
        IInternshipPeriodRepository periods,
        IOpportunityRepository opportunities,
        IApplicationRepository applications,
        IPlacementRepository placements,
        IPasswordHasher passwordHasher,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _users = users;
        _programs = programs;
        _companies = companies;
        _periods = periods;
        _opportunities = opportunities;
        _applications = applications;
        _placements = placements;
        _passwordHasher = passwordHasher;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public string GetXsdSchema() => InternshipRecordXsd;

    public async Task<string> ExportPlacementXmlAsync(Guid placementId, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập để xuất XML.", "placement_not_found");

        var student = await _users.GetByIdAsync(placement.StudentId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy sinh viên của đợt thực tập.", "student_not_found");

        var period = await _periods.GetByIdAsync(placement.PeriodId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        var opp = await _opportunities.GetByIdAsync(placement.OpportunityId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy vị trí thực tập.", "opportunity_not_found");

        TrainingProgram? program = student.TrainingProgramId.HasValue
            ? await _programs.GetByIdAsync(student.TrainingProgramId.Value, cancellationToken)
            : null;

        Company? company = opp.CompanyId.HasValue
            ? await _companies.GetByIdAsync(opp.CompanyId.Value, cancellationToken)
            : null;

        User? companySup = placement.SupervisorId.HasValue
            ? await _users.GetByIdAsync(placement.SupervisorId.Value, cancellationToken)
            : null;

        User? lecturerSup = placement.LecturerSupervisorId.HasValue
            ? await _users.GetByIdAsync(placement.LecturerSupervisorId.Value, cancellationToken)
            : null;

        XNamespace ns = TargetNamespace;
        var studentCode = student.StudentCode ?? $"SV{student.Id.ToString("N")[..6].ToUpperInvariant()}";
        var companyCode = company?.Code ?? "COMP01";
        var startDate = placement.StartDateUtc ?? period.StartDateUtc;
        var endDate = placement.EndDateUtc ?? period.EndDateUtc;

        var placementEl = new XElement(ns + "Placement",
            new XElement(ns + "StartDateUtc", startDate.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)),
            new XElement(ns + "EndDateUtc", endDate.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)),
            new XElement(ns + "CompanySupervisorName", string.IsNullOrWhiteSpace(placement.SupervisorName) ? "Chưa phân công" : placement.SupervisorName));

        if (!string.IsNullOrWhiteSpace(companySup?.Email))
            placementEl.Add(new XElement(ns + "CompanySupervisorEmail", companySup.Email));

        if (!string.IsNullOrWhiteSpace(placement.LecturerSupervisorName))
            placementEl.Add(new XElement(ns + "LecturerSupervisorName", placement.LecturerSupervisorName));

        if (!string.IsNullOrWhiteSpace(lecturerSup?.Email))
            placementEl.Add(new XElement(ns + "LecturerSupervisorEmail", lecturerSup.Email));

        var companyEl = new XElement(ns + "Company",
            new XElement(ns + "CompanyCode", companyCode),
            new XElement(ns + "Name", company?.Name ?? opp.Organization),
            new XElement(ns + "Address", company?.Address ?? opp.Location));

        if (!string.IsNullOrWhiteSpace(company?.ContactEmail))
            companyEl.Add(new XElement(ns + "ContactEmail", company.ContactEmail));

        companyEl.Add(new XElement(ns + "Capacity", company?.Capacity ?? opp.Quota));

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement(ns + "InternshipRecord",
                new XElement(ns + "Student",
                    new XElement(ns + "StudentCode", studentCode),
                    new XElement(ns + "FullName", student.FullName),
                    new XElement(ns + "Email", student.Email),
                    new XElement(ns + "ProgramCode", program?.Code ?? "SE"),
                    new XElement(ns + "ProgramName", program?.Name ?? "Kỹ thuật phần mềm")),
                companyEl,
                new XElement(ns + "Period",
                    new XElement(ns + "Name", period.Name),
                    new XElement(ns + "StartDateUtc", period.StartDateUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)),
                    new XElement(ns + "EndDateUtc", period.EndDateUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)),
                    new XElement(ns + "ApplicationDeadlineUtc", period.ApplicationDeadlineUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture))),
                new XElement(ns + "Opportunity",
                    new XElement(ns + "Title", opp.Title),
                    new XElement(ns + "Location", string.IsNullOrWhiteSpace(opp.Location) ? "Hà Nội" : opp.Location),
                    new XElement(ns + "Field", string.IsNullOrWhiteSpace(opp.Field) ? "IT" : opp.Field),
                    new XElement(ns + "Quota", opp.Quota)),
                placementEl));

        var xmlText = doc.ToString();
        // Self-validate exported XML against our XSD to guarantee 100% conformance
        ValidateXmlAgainstXsd(xmlText);
        return xmlText;
    }

    public async Task<XmlImportResultDto> ImportPlacementXmlAsync(string xmlContent, CancellationToken cancellationToken = default)
    {
        // S03: Strictly validate XML against XSD BEFORE touching the database
        if (string.IsNullOrWhiteSpace(xmlContent))
            throw new BusinessRuleException("Nội dung tệp XML không được để trống.", "xml_empty");

        var doc = ValidateXmlAgainstXsd(xmlContent);
        XNamespace ns = TargetNamespace;

        var root = doc.Root!;
        var studentEl = root.Element(ns + "Student")!;
        var companyEl = root.Element(ns + "Company")!;
        var periodEl = root.Element(ns + "Period")!;
        var oppEl = root.Element(ns + "Opportunity")!;
        var placementEl = root.Element(ns + "Placement")!;

        // Cross-field semantic checks BEFORE DB writes
        var periodStart = DateTimeOffset.Parse(periodEl.Element(ns + "StartDateUtc")!.Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        var periodEnd = DateTimeOffset.Parse(periodEl.Element(ns + "EndDateUtc")!.Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        var periodDeadline = DateTimeOffset.Parse(periodEl.Element(ns + "ApplicationDeadlineUtc")!.Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        var placementStart = DateTimeOffset.Parse(placementEl.Element(ns + "StartDateUtc")!.Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        var placementEnd = DateTimeOffset.Parse(placementEl.Element(ns + "EndDateUtc")!.Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

        if (periodStart >= periodEnd)
            throw new BusinessRuleException("XML không hợp lệ: Period.StartDateUtc phải nhỏ hơn Period.EndDateUtc.", "xml_invalid_dates");
        if (periodDeadline > periodEnd)
            throw new BusinessRuleException("XML không hợp lệ: Period.ApplicationDeadlineUtc không được lớn hơn Period.EndDateUtc.", "xml_invalid_dates");
        if (placementStart >= placementEnd)
            throw new BusinessRuleException("XML không hợp lệ: Placement.StartDateUtc phải nhỏ hơn Placement.EndDateUtc.", "xml_invalid_dates");

        // S03: Execute all DB writes inside a single atomic transaction (automatic rollback on any error)
        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var now = _clock.UtcNow;

            // 1. Upsert/Find TrainingProgram
            var progCode = studentEl.Element(ns + "ProgramCode")!.Value.Trim().ToUpperInvariant();
            var progName = studentEl.Element(ns + "ProgramName")!.Value.Trim();
            var program = await _programs.GetByCodeAsync(progCode, ct);
            if (program is null)
            {
                program = TrainingProgram.Create(progCode, progName, "Imported", now);
                await _programs.AddAsync(program, ct);
            }

            // 2. Find or create Student User
            var studentCode = studentEl.Element(ns + "StudentCode")!.Value.Trim().ToUpperInvariant();
            var studentEmail = studentEl.Element(ns + "Email")!.Value.Trim().ToLowerInvariant();
            var studentFullName = studentEl.Element(ns + "FullName")!.Value.Trim();

            var student = await _users.GetByEmailAsync(studentEmail, ct)
                          ?? await _users.GetByStudentCodeAsync(studentCode, ct);

            if (student is null)
            {
                var temp = User.Create(studentEmail, studentFullName, "temp", UserRole.Student, now, studentCode: studentCode, trainingProgramId: program.Id);
                var hash = _passwordHasher.Hash(temp, "Student@123");
                student = User.Create(studentEmail, studentFullName, hash, UserRole.Student, now, temp.Id, studentCode, program.Id);
                await _users.AddAsync(student, ct);
            }
            else if (student.Role != UserRole.Student)
            {
                throw new ConflictException($"Email '{studentEmail}' thuộc tài khoản không phải Sinh viên.", "xml_student_role_mismatch");
            }
            else if (student.StudentCode is null || student.TrainingProgramId is null)
            {
                student.UpdateStudentProfile(student.StudentCode ?? studentCode, student.TrainingProgramId ?? program.Id);
            }

            // 3. Find or create Company
            var compCode = companyEl.Element(ns + "CompanyCode")!.Value.Trim().ToUpperInvariant();
            var compName = companyEl.Element(ns + "Name")!.Value.Trim();
            var compAddress = companyEl.Element(ns + "Address")?.Value.Trim() ?? string.Empty;
            var compEmail = companyEl.Element(ns + "ContactEmail")?.Value.Trim() ?? string.Empty;
            var compCapacity = int.Parse(companyEl.Element(ns + "Capacity")!.Value, CultureInfo.InvariantCulture);

            var company = await _companies.GetByCodeAsync(compCode, ct);
            if (company is null)
            {
                company = Company.Create(compCode, compName, compAddress, compEmail, compCapacity, now);
                await _companies.AddAsync(company, ct);
            }

            // 4. Find or create Period
            var periodName = periodEl.Element(ns + "Name")!.Value.Trim();
            var period = await _periods.GetByNameAsync(periodName, ct);
            if (period is null)
            {
                period = InternshipPeriod.Create(periodName, new PeriodDateRange(periodStart, periodEnd, periodDeadline), 3, now);
                period.Open();
                await _periods.AddAsync(period, ct);
            }

            // 5. Create Opportunity linked to Company & Period
            var oppTitle = oppEl.Element(ns + "Title")!.Value.Trim();
            var oppLocation = oppEl.Element(ns + "Location")!.Value.Trim();
            var oppField = oppEl.Element(ns + "Field")!.Value.Trim();
            var oppQuota = int.Parse(oppEl.Element(ns + "Quota")!.Value, CultureInfo.InvariantCulture);

            // S22: Enforce company capacity before reserving slot
            var acceptedAcrossCompany = await _opportunities.SumAcceptedCountByCompanyAsync(company.Id, ct);
            company.EnsureAndTouchCapacity(acceptedAcrossCompany);

            // S23: Prevent overlapping placement dates for the same student across ALL periods
            var existingActivePlacements = await _placements.GetActivePlacementsByStudentAcrossAllPeriodsAsync(student.Id, null, ct);
            foreach (var existing in existingActivePlacements)
            {
                var exStart = existing.StartDateUtc ?? DateTimeOffset.MinValue;
                var exEnd = existing.EndDateUtc ?? DateTimeOffset.MaxValue;
                if (Placement.RangesOverlap(placementStart, placementEnd, exStart, exEnd))
                    throw new ConflictException(
                        "Khoảng thời gian thực tập bị trùng lấn với một đợt thực tập khác của sinh viên.",
                        "placement_date_overlap");
            }

            var opportunity = InternshipOpportunity.Create(
                period.Id,
                InternshipPeriodStatus.Open,
                oppTitle,
                company.Name,
                oppLocation,
                oppField,
                "Imported via XML",
                "Imported via XML",
                oppQuota,
                now,
                companyId: company.Id);
            if (period.Status == InternshipPeriodStatus.Open && now <= period.ApplicationDeadlineUtc)
                opportunity.Publish(period, now);
            opportunity.ReserveSlot();
            await _opportunities.AddAsync(opportunity, ct);

            // 6. Create Accepted Application + Placement
            var app = Domain.Applications.Application.CreateDraft(period.Id, student.Id, opportunity.Id, "Imported via XML", now);
            app.Submit(now);
            app.Accept(_currentUser.UserId, now, "Imported via XML");
            await _applications.AddAsync(app, ct);

            var placement = Placement.CreatePendingConfirmation(app.Id, period.Id, student.Id, opportunity.Id, now, placementStart, placementEnd);

            // Optional Supervisor account linking
            var compSupName = placementEl.Element(ns + "CompanySupervisorName")!.Value.Trim();
            var compSupEmail = placementEl.Element(ns + "CompanySupervisorEmail")?.Value.Trim().ToLowerInvariant();
            var lectSupName = placementEl.Element(ns + "LecturerSupervisorName")?.Value.Trim();
            var lectSupEmail = placementEl.Element(ns + "LecturerSupervisorEmail")?.Value.Trim().ToLowerInvariant();

            User? compSupUser = !string.IsNullOrWhiteSpace(compSupEmail) ? await _users.GetByEmailAsync(compSupEmail, ct) : null;
            User? lectSupUser = !string.IsNullOrWhiteSpace(lectSupEmail) ? await _users.GetByEmailAsync(lectSupEmail, ct) : null;

            placement.AssignSupervisor(
                compSupName,
                compSupEmail ?? string.Empty,
                compSupUser?.Id,
                lectSupUser?.Id,
                lectSupName ?? lectSupUser?.FullName,
                lectSupEmail);

            await _placements.AddAsync(placement, ct);
            await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), placement.Id, "ImportPlacementXml", $"StudentCode={studentCode}; CompanyCode={compCode}", ct);

            await _unitOfWork.SaveChangesAsync(ct);

            return new XmlImportResultDto(
                period.Id,
                company.Id,
                opportunity.Id,
                student.Id,
                app.Id,
                placement.Id,
                studentCode,
                compCode,
                placement.Status);
        }, cancellationToken);
    }

    private static XDocument ValidateXmlAgainstXsd(string xmlContent)
    {
        var schemas = new XmlSchemaSet();
        using (var xsdReader = XmlReader.Create(new StringReader(InternshipRecordXsd)))
        {
            schemas.Add(TargetNamespace, xsdReader);
        }

        var errors = new List<string>();
        XDocument doc;

        try
        {
            doc = XDocument.Parse(xmlContent, LoadOptions.SetLineInfo);
        }
        catch (XmlException ex)
        {
            throw new BusinessRuleException(
                $"XML sai cú pháp tại dòng {ex.LineNumber}, cột {ex.LinePosition}: {ex.Message}",
                "xml_syntax_invalid");
        }

        if (doc.Root is null || doc.Root.Name.NamespaceName != TargetNamespace)
        {
            throw new BusinessRuleException(
                $"XML phải có phần tử gốc 'InternshipRecord' thuộc namespace '{TargetNamespace}'.",
                "xml_namespace_invalid");
        }

        doc.Validate(schemas, (_, e) =>
        {
            var lineInfo = e.Exception is not null
                ? $" (dòng {e.Exception.LineNumber}, cột {e.Exception.LinePosition})"
                : string.Empty;
            errors.Add($"{e.Severity}{lineInfo}: {e.Message}");
        });

        if (errors.Count > 0)
        {
            throw new BusinessRuleException(
                "XML không hợp lệ theo XSD: " + string.Join(" | ", errors),
                "xml_xsd_validation_failed");
        }

        return doc;
    }
}
