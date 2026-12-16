// Mirrors StudentSystem.Api/Contracts/ApiContracts.cs (enums are serialized as strings).

export type UserRole =
  | 'Student'
  | 'InternshipCoordinator'
  | 'SystemAdministrator'
  | 'CompanySupervisor'
  | 'LecturerSupervisor';
export type PeriodStatus = 'Draft' | 'Open' | 'Closed' | 'Archived';
export type OpportunityStatus = 'Draft' | 'Published' | 'Closed';
export type ApplicationStatus = 'Draft' | 'Submitted' | 'UnderReview' | 'Accepted' | 'Rejected' | 'Withdrawn';
export type PlacementStatus = 'PendingConfirmation' | 'InProgress' | 'AwaitingEvaluation' | 'Completed' | 'Cancelled';
export type EvaluationOutcome = 'Pass' | 'Fail';
export type ReviewDecision = 'Accept' | 'Reject';
export type AttendanceStatus = 'Present' | 'Absent' | 'Excused';
export type FinalReportStatus = 'Submitted' | 'RevisionRequested' | 'Approved';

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
  studentCode?: string | null;
  trainingProgramId?: string | null;
  companyId?: string | null;
}

export interface TrainingProgramResponse {
  id: string;
  code: string;
  name: string;
  faculty: string;
  createdAtUtc: string;
}

export interface StudentProfileResponse {
  id: string;
  email: string;
  fullName: string;
  studentCode: string | null;
  trainingProgramId: string | null;
  trainingProgramCode: string | null;
  trainingProgramName: string | null;
  isActive: boolean;
}

export interface CompanyResponse {
  id: string;
  code: string;
  name: string;
  address: string;
  contactEmail: string;
  capacity: number;
  currentAcceptedCount: number;
  remainingCapacity: number;
  isActive: boolean;
  createdAtUtc: string;
}

export interface PeriodResponse {
  id: string;
  name: string;
  startDateUtc: string;
  endDateUtc: string;
  applicationDeadlineUtc: string;
  finalReportDeadlineUtc?: string | null;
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
  finalReportDeadlineUtc?: string | null;
}

export interface OpportunityResponse {
  id: string;
  periodId: string;
  companyId?: string | null;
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
  companyId?: string | null;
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
  lecturerSupervisorId?: string | null;
  lecturerSupervisorName?: string | null;
  lecturerSupervisorContact?: string | null;
  startDateUtc?: string | null;
  endDateUtc?: string | null;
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
  weekNumber?: number | null;
  dueDateUtc?: string | null;
  submittedAtUtc?: string;
  isLate?: boolean;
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
  weekNumber?: number | null;
  dueDateUtc?: string | null;
}

export interface AttendanceRecordResponse {
  id: string;
  placementId: string;
  studentId: string;
  date: string;
  status: AttendanceStatus;
  note: string | null;
  recordedById: string;
  recordedAtUtc: string;
}

export interface AttendanceSummaryResponse {
  placementId: string;
  totalDays: number;
  presentCount: number;
  absentCount: number;
  excusedCount: number;
  records: AttendanceRecordResponse[];
}

export interface FinalReportResponse {
  id: string;
  placementId: string;
  studentId: string;
  title: string;
  content: string;
  attachmentUrl: string | null;
  dueDateUtc: string | null;
  submittedAtUtc: string;
  isLate: boolean;
  status: FinalReportStatus;
  reviewerId: string | null;
  reviewFeedback: string | null;
  reviewedAtUtc: string | null;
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
  evaluatorRole?: UserRole;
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

export interface RateMetric {
  numerator: number;
  denominator: number;
  percentage: number;
  isDenominatorZero: boolean;
}

export interface EvaluationGroupSummary {
  groupKey: string;
  groupName: string;
  evaluationCount: number;
  averageTotalScore: number;
  averageAttitudeScore: number;
  averageTechnicalScore: number;
  averageReportingScore: number;
  passCount: number;
  failCount: number;
}

export interface CompanyParticipationItem {
  companyId: string | null;
  companyCode: string;
  companyName: string;
  capacity: number;
  placementCount: number;
  activePlacementCount: number;
  completedPlacementCount: number;
}

export interface LateProgressEntryItem {
  entryId: string;
  placementId: string;
  studentId: string;
  studentName: string;
  studentCode: string | null;
  weekNumber: number | null;
  entryDate: string;
  dueDateUtc: string | null;
  submittedAtUtc: string;
}

export interface DashboardReportResponse {
  totalStudents: number;
  totalPlacements: number;
  activePlacements: number;
  completedPlacements: number;
  cancelledPlacements: number;
  placementRate: RateMetric;
  completionRate: RateMetric;
  totalEvaluations: number;
  averageTotalScore: number;
  passCount: number;
  failCount: number;
  evaluationsByCompany: EvaluationGroupSummary[];
  evaluationsByProgram: EvaluationGroupSummary[];
  evaluationsByEvaluatorRole: EvaluationGroupSummary[];
  participatingCompanyCount: number;
  placementsByCompany: CompanyParticipationItem[];
  lateProgressEntryCount: number;
  lateProgressEntries: LateProgressEntryItem[];
}

export interface XmlImportResult {
  periodId: string;
  companyId: string;
  opportunityId: string;
  studentId: string;
  applicationId: string;
  placementId: string;
  studentCode: string;
  companyCode: string;
  placementStatus: PlacementStatus;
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
