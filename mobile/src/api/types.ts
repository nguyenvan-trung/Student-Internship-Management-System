// Mirrors StudentSystem.Api/Contracts/ApiContracts.cs (enums are serialized as strings).

export type UserRole = 'Student' | 'InternshipCoordinator' | 'SystemAdministrator' | 'CompanySupervisor';
export type PeriodStatus = 'Draft' | 'Open' | 'Closed' | 'Archived';
export type OpportunityStatus = 'Draft' | 'Published' | 'Closed';
export type ApplicationStatus = 'Draft' | 'Submitted' | 'UnderReview' | 'Accepted' | 'Rejected' | 'Withdrawn';
export type PlacementStatus = 'PendingConfirmation' | 'InProgress' | 'AwaitingEvaluation' | 'Completed' | 'Cancelled';
export type EvaluationOutcome = 'Pass' | 'Fail';
export type ReviewDecision = 'Accept' | 'Reject';

export interface AuthUser {
  id: string;
  email: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
}

export interface AuthTokenResponse {
  accessToken: string;
  refreshToken: string;
  expiresAtUtc: string;
  user: AuthUser;
}

export interface UserResponse extends AuthUser {
  createdAtUtc: string;
}

export interface PeriodResponse {
  id: string;
  name: string;
  startDateUtc: string;
  endDateUtc: string;
  applicationDeadlineUtc: string;
  maxApplicationsPerStudent: number;
  status: PeriodStatus;
  createdAtUtc: string;
}

export interface PeriodInput {
  name: string;
  startDateUtc: string;
  endDateUtc: string;
  applicationDeadlineUtc: string;
  maxApplicationsPerStudent: number;
}

export interface OpportunityResponse {
  id: string;
  periodId: string;
  title: string;
  organization: string;
  location: string;
  field: string;
  description: string;
  requirements: string;
  quota: number;
  acceptedCount: number;
  remainingSlots: number;
  status: OpportunityStatus;
  createdAtUtc: string;
}

export interface OpportunityInput {
  title: string;
  organization: string;
  location: string;
  field: string;
  description: string;
  requirements: string;
  quota: number;
}

export interface ApplicationResponse {
  id: string;
  periodId: string;
  studentId: string;
  opportunityId: string;
  status: ApplicationStatus;
  coverLetter: string;
  reviewReason: string | null;
  createdAtUtc: string;
  submittedAtUtc: string | null;
  reviewedAtUtc: string | null;
  reviewedById: string | null;
  createdPlacementId: string | null;
}

export interface PlacementResponse {
  id: string;
  applicationId: string;
  periodId: string;
  studentId: string;
  opportunityId: string;
  supervisorId: string | null;
  supervisorName: string | null;
  supervisorContact: string | null;
  status: PlacementStatus;
  cancelReason: string | null;
  createdAtUtc: string;
  confirmedAtUtc: string | null;
  completedAtUtc: string | null;
}

export interface ProgressEntryResponse {
  id: string;
  placementId: string;
  entryDate: string; // yyyy-MM-dd
  workSummary: string;
  hoursSpent: number;
  feedback: string | null;
  feedbackById: string | null;
  feedbackAtUtc: string | null;
  createdAtUtc: string;
}

export interface ProgressEntryInput {
  entryDate: string;
  workSummary: string;
  hoursSpent: number;
}

export interface EvaluationInput {
  attitudeScore: number;
  technicalScore: number;
  reportingScore: number;
  comments: string;
}

export interface EvaluationResponse extends EvaluationInput {
  id: string;
  placementId: string;
  evaluatorId: string;
  totalScore: number;
  outcome: EvaluationOutcome;
  evaluatedAtUtc: string;
}

export interface AuditLogResponse {
  id: string;
  actorId: string;
  entityType: string;
  entityId: string;
  action: string;
  reason: string | null;
  createdAtUtc: string;
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface ApiErrorBody {
  code: string;
  message: string;
  traceId?: string;
  errors?: Record<string, string[]> | null;
}

export class ApiError extends Error {
  status: number;
  code: string;
  errors?: Record<string, string[]> | null;
  constructor(status: number, body: ApiErrorBody) {
    super(body.message);
    this.status = status;
    this.code = body.code;
    this.errors = body.errors;
  }
  fieldError(field: string): string | undefined {
    if (!this.errors) return undefined;
    const key = Object.keys(this.errors).find((k) => k.toLowerCase() === field.toLowerCase());
    return key ? this.errors[key]?.[0] : undefined;
  }
}

export function calcEvaluation(a: number, t: number, r: number) {
  const total = Math.round((0.3 * a + 0.5 * t + 0.2 * r) * 100) / 100;
  return { totalScore: total, outcome: (total >= 5 ? 'Pass' : 'Fail') as EvaluationOutcome };
}
