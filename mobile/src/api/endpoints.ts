import { request } from './client';
import type {
  ApplicationResponse,
  ApplicationStatus,
  AuditLogResponse,
  AuthTokenResponse,
  AuthUser,
  EvaluationInput,
  EvaluationResponse,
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
  UserResponse,
  UserRole,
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
    create: (b: { email: string; fullName: string; password: string; role: UserRole }) =>
      request<UserResponse>('POST', '/users', { body: b }),
    setStatus: (id: string, isActive: boolean, reason?: string) =>
      request<UserResponse>('PATCH', `/users/${enc(id)}/status`, { body: { isActive, reason } }),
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
    assignSupervisor: (id: string, supervisorName: string, supervisorContact: string) =>
      request<PlacementResponse>('PUT', `/placements/${enc(id)}/supervisor`, { body: { supervisorName, supervisorContact } }),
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
  evaluations: {
    get: (placementId: string) => request<EvaluationResponse>('GET', `/placements/${enc(placementId)}/evaluation`),
    upsert: (placementId: string, b: EvaluationInput) =>
      request<EvaluationResponse>('PUT', `/placements/${enc(placementId)}/evaluation`, { body: b }),
  },
  audit: {
    search: (q: { entityType?: string; entityId?: string; actorId?: string; page?: number; pageSize?: number } = {}) =>
      request<PagedResponse<AuditLogResponse>>('GET', '/audit-logs', { query: q }),
  },
};
