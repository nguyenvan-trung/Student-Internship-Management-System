import { downloadBlob, request, uploadFormFile } from './client';
import type {
  ApplicationResponse,
  ApplicationStatus,
  AttendanceRecordResponse,
  AttendanceStatus,
  AttendanceSummaryResponse,
  AuditLogResponse,
  AuthTokenResponse,
  AuthUser,
  CompanyResponse,
  DashboardReportResponse,
  EvaluationInput,
  EvaluationResponse,
  FinalReportResponse,
  FinalReportStatus,
  OpportunityInput,
  OpportunityResponse,
  OpportunityStatus,
  PagedResponse,
  PeriodInput,
  PeriodResponse,
  PeriodStatus,
  PlacementResponse,
  PlacementStatus,
  ProgressEntryInput,
  ProgressEntryResponse,
  ReviewDecision,
  StudentProfileResponse,
  TrainingProgramResponse,
  UserResponse,
  UserRole,
  XmlImportResult,
} from './types';

const enc = encodeURIComponent;

export const api = {
  auth: {
    login: (email: string, password: string) =>
      request<AuthTokenResponse>('POST', '/auth/login', { body: { email, password }, auth: false }),
    logout: (refreshToken: string) => request<void>('POST', '/auth/logout', { body: { refreshToken } }),
  },
  users: {
    me: () => request<AuthUser>('GET', '/users/me'),
    list: (q: { page?: number; pageSize?: number; role?: UserRole; isActive?: boolean } = {}) =>
      request<PagedResponse<UserResponse>>('GET', '/users', { query: q }),
    create: (b: {
      email: string;
      fullName: string;
      password: string;
      role: UserRole;
      studentCode?: string | null;
      trainingProgramId?: string | null;
      companyId?: string | null;
    }) => request<UserResponse>('POST', '/users', { body: b }),
    setStatus: (id: string, isActive: boolean, reason?: string) =>
      request<UserResponse>('PATCH', `/users/${enc(id)}/status`, { body: { isActive, reason } }),
  },
  companies: {
    list: (keyword?: string) => request<CompanyResponse[]>('GET', '/companies', { query: { keyword } }),
    get: (id: string) => request<CompanyResponse>('GET', `/companies/${enc(id)}`),
    create: (b: { code: string; name: string; address: string; contactEmail: string; capacity: number }) =>
      request<CompanyResponse>('POST', '/companies', { body: b }),
    update: (id: string, b: { name: string; address: string; contactEmail: string; capacity: number }) =>
      request<CompanyResponse>('PUT', `/companies/${enc(id)}`, { body: b }),
  },
  programs: {
    list: () => request<TrainingProgramResponse[]>('GET', '/training-programs'),
    create: (b: { code: string; name: string; faculty: string }) =>
      request<TrainingProgramResponse>('POST', '/training-programs', { body: b }),
    update: (id: string, b: { name: string; faculty: string }) =>
      request<TrainingProgramResponse>('PUT', `/training-programs/${enc(id)}`, { body: b }),
  },
  students: {
    list: (q: { keyword?: string; trainingProgramId?: string; page?: number; pageSize?: number } = {}) =>
      request<PagedResponse<StudentProfileResponse>>('GET', '/students', { query: q }),
    get: (id: string) => request<StudentProfileResponse>('GET', `/students/${enc(id)}`),
    updateProfile: (id: string, b: { studentCode?: string | null; trainingProgramId?: string | null }) =>
      request<StudentProfileResponse>('PUT', `/students/${enc(id)}/profile`, { body: b }),
  },
  periods: {
    list: (status?: PeriodStatus) => request<PeriodResponse[]>('GET', '/internship-periods', { query: { status } }),
    get: (id: string) => request<PeriodResponse>('GET', `/internship-periods/${enc(id)}`),
    create: (b: PeriodInput) => request<PeriodResponse>('POST', '/internship-periods', { body: b }),
    update: (id: string, b: PeriodInput) => request<PeriodResponse>('PUT', `/internship-periods/${enc(id)}`, { body: b }),
    open: (id: string) => request<PeriodResponse>('POST', `/internship-periods/${enc(id)}/open`),
    close: (id: string) => request<PeriodResponse>('POST', `/internship-periods/${enc(id)}/close`),
    archive: (id: string) => request<PeriodResponse>('POST', `/internship-periods/${enc(id)}/archive`),
    extendDeadline: (id: string, newDeadlineUtc: string, reason: string) =>
      request<PeriodResponse>('POST', `/internship-periods/${enc(id)}/extend-deadline`, { body: { newDeadlineUtc, reason } }),
  },
  opportunities: {
    search: (q: {
      keyword?: string;
      periodId?: string;
      location?: string;
      field?: string;
      status?: OpportunityStatus;
      onlyAvailable?: boolean;
      page?: number;
      pageSize?: number;
    } = {}) => request<PagedResponse<OpportunityResponse>>('GET', '/opportunities', { query: q }),
    get: (id: string) => request<OpportunityResponse>('GET', `/opportunities/${enc(id)}`),
    create: (b: OpportunityInput & { periodId: string }) => request<OpportunityResponse>('POST', '/opportunities', { body: b }),
    update: (id: string, b: OpportunityInput) => request<OpportunityResponse>('PUT', `/opportunities/${enc(id)}`, { body: b }),
    publish: (id: string) => request<OpportunityResponse>('POST', `/opportunities/${enc(id)}/publish`),
    close: (id: string) => request<OpportunityResponse>('POST', `/opportunities/${enc(id)}/close`),
  },
  applications: {
    list: (q: { periodId?: string; opportunityId?: string; status?: ApplicationStatus; page?: number; pageSize?: number } = {}) =>
      request<PagedResponse<ApplicationResponse>>('GET', '/applications', { query: q }),
    get: (id: string) => request<ApplicationResponse>('GET', `/applications/${enc(id)}`),
    create: (opportunityId: string, coverLetter: string) =>
      request<ApplicationResponse>('POST', '/applications', { body: { opportunityId, coverLetter } }),
    update: (id: string, coverLetter: string) =>
      request<ApplicationResponse>('PUT', `/applications/${enc(id)}`, { body: { coverLetter } }),
    submit: (id: string) => request<ApplicationResponse>('POST', `/applications/${enc(id)}/submit`),
    withdraw: (id: string, reason?: string) =>
      request<ApplicationResponse>('POST', `/applications/${enc(id)}/withdraw`, { body: { reason } }),
    startReview: (id: string) => request<ApplicationResponse>('POST', `/applications/${enc(id)}/start-review`),
    review: (id: string, decision: ReviewDecision, reason?: string) =>
      request<ApplicationResponse>('POST', `/applications/${enc(id)}/review`, { body: { decision, reason } }),
  },
  placements: {
    list: (q: { periodId?: string; status?: PlacementStatus; page?: number; pageSize?: number } = {}) =>
      request<PagedResponse<PlacementResponse>>('GET', '/placements', { query: q }),
    get: (id: string) => request<PlacementResponse>('GET', `/placements/${enc(id)}`),
    confirm: (id: string) => request<PlacementResponse>('POST', `/placements/${enc(id)}/confirm`),
    cancel: (id: string, reason: string) => request<PlacementResponse>('POST', `/placements/${enc(id)}/cancel`, { body: { reason } }),
    assignSupervisor: (
      id: string,
      supervisorName: string,
      supervisorContact: string,
      extra?: {
        supervisorId?: string | null;
        lecturerSupervisorId?: string | null;
        lecturerSupervisorName?: string | null;
        lecturerSupervisorContact?: string | null;
      },
    ) =>
      request<PlacementResponse>('PUT', `/placements/${enc(id)}/supervisor`, {
        body: { supervisorName, supervisorContact, ...extra },
      }),
    startEvaluation: (id: string) => request<PlacementResponse>('POST', `/placements/${enc(id)}/start-evaluation`),
    complete: (id: string) => request<PlacementResponse>('POST', `/placements/${enc(id)}/complete`),
  },
  progress: {
    list: (placementId: string) => request<ProgressEntryResponse[]>('GET', `/placements/${enc(placementId)}/progress-entries`),
    create: (placementId: string, b: ProgressEntryInput) =>
      request<ProgressEntryResponse>('POST', `/placements/${enc(placementId)}/progress-entries`, { body: b }),
    update: (placementId: string, entryId: string, b: ProgressEntryInput) =>
      request<ProgressEntryResponse>('PUT', `/placements/${enc(placementId)}/progress-entries/${enc(entryId)}`, { body: b }),
    feedback: (placementId: string, entryId: string, feedback: string) =>
      request<ProgressEntryResponse>('POST', `/placements/${enc(placementId)}/progress-entries/${enc(entryId)}/feedback`, {
        body: { feedback },
      }),
  },
  attendance: {
    get: (placementId: string) => request<AttendanceSummaryResponse>('GET', `/placements/${enc(placementId)}/attendance`),
    upsert: (placementId: string, b: { date: string; status: AttendanceStatus; note?: string | null }) =>
      request<AttendanceRecordResponse>('PUT', `/placements/${enc(placementId)}/attendance`, { body: b }),
  },
  finalReports: {
    get: (placementId: string) => request<FinalReportResponse>('GET', `/placements/${enc(placementId)}/final-report`),
    submit: (placementId: string, b: { title: string; content: string; attachmentUrl?: string | null }) =>
      request<FinalReportResponse>('PUT', `/placements/${enc(placementId)}/final-report`, { body: b }),
    review: (placementId: string, b: { decision: FinalReportStatus; feedback?: string | null }) =>
      request<FinalReportResponse>('POST', `/placements/${enc(placementId)}/final-report/review`, { body: b }),
  },
  evaluations: {
    get: (placementId: string) => request<EvaluationResponse>('GET', `/placements/${enc(placementId)}/evaluation`),
    upsert: (placementId: string, b: EvaluationInput) =>
      request<EvaluationResponse>('PUT', `/placements/${enc(placementId)}/evaluation`, { body: b }),
  },
  audit: {
    search: (q: { entityType?: string; entityId?: string; actorId?: string; page?: number; pageSize?: number } = {}) =>
      request<PagedResponse<AuditLogResponse>>('GET', '/audit-logs', { query: q }),
  },
  reports: {
    dashboard: (q: {
      periodId?: string;
      companyId?: string;
      organization?: string;
      trainingProgramId?: string;
      fromUtc?: string;
      toUtc?: string;
    } = {}) => request<DashboardReportResponse>('GET', '/reports/dashboard', { query: q }),
    exportFile: (
      format: 'csv' | 'json' | 'xml',
      q: {
        periodId?: string;
        companyId?: string;
        organization?: string;
        trainingProgramId?: string;
        fromUtc?: string;
        toUtc?: string;
      } = {},
    ) => downloadBlob('/reports/dashboard/export', { format, ...q }),
  },
  xml: {
    downloadSchema: () => downloadBlob('/xml/schema'),
    exportPlacement: (placementId: string) => downloadBlob(`/xml/placements/${enc(placementId)}/export`),
    importFile: (file: File) => uploadFormFile<XmlImportResult>('/xml/placements/import-file', file),
  },
};
