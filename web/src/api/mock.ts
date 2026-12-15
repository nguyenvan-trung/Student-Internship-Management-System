/**
 * In-memory "Demo mode" backend. It follows the same routes, role rules and
 * state machines as the ASP.NET Core API so the whole app can be explored
 * without a running server. Data resets when the app reloads.
 */
import {
  ApiError,
  ApplicationResponse,
  AuditLogResponse,
  AuthUser,
  EvaluationResponse,
  OpportunityResponse,
  PagedResponse,
  PeriodResponse,
  PlacementResponse,
  ProgressEntryResponse,
  UserResponse,
  UserRole,
  calcEvaluation,
} from './types';

type Q = Record<string, string | number | boolean | null | undefined>;

const uid = () =>
  'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
    const r = (Math.random() * 16) | 0;
    return (c === 'x' ? r : (r & 0x3) | 0x8).toString(16);
  });
const now = () => new Date().toISOString();
const days = (n: number) => new Date(Date.now() + n * 86400000).toISOString();
const dateOnly = (n: number) => {
  const d = new Date(Date.now() + n * 86400000);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
};

interface DemoUser extends UserResponse {
  password: string;
}

const db = {
  users: [] as DemoUser[],
  periods: [] as PeriodResponse[],
  opps: [] as OpportunityResponse[],
  apps: [] as ApplicationResponse[],
  placements: [] as PlacementResponse[],
  entries: [] as ProgressEntryResponse[],
  evals: [] as EvaluationResponse[],
  audit: [] as AuditLogResponse[],
};

function seed() {
  const mk = (email: string, fullName: string, password: string, role: UserRole): DemoUser => ({
    id: uid(),
    email,
    fullName,
    password,
    role,
    isActive: true,
    createdAtUtc: days(-60),
  });
  const admin = mk('admin@university.edu.vn', 'Quản trị hệ thống', 'Admin@123', 'SystemAdministrator');
  const coord = mk('coordinator@university.edu.vn', 'Lê Minh Châu', 'Coord@123', 'InternshipCoordinator');
  const s1 = mk('student1@university.edu.vn', 'Nguyễn Văn An', 'Student@123', 'Student');
  const s2 = mk('student2@university.edu.vn', 'Trần Thị Bình', 'Student@123', 'Student');
  const s3 = mk('student3@university.edu.vn', 'Phạm Quốc Cường', 'Student@123', 'Student');
  db.users.push(admin, coord, s1, s2, s3);

  const spring: PeriodResponse = {
    id: uid(),
    name: 'Học kỳ Thực tập Xuân 2027',
    startDateUtc: days(-5),
    endDateUtc: days(90),
    applicationDeadlineUtc: days(12),
    maxApplicationsPerStudent: 3,
    status: 'Open',
    createdAtUtc: days(-20),
  };
  const fall: PeriodResponse = {
    id: uid(),
    name: 'Học kỳ Thực tập Thu 2026',
    startDateUtc: days(-160),
    endDateUtc: days(-40),
    applicationDeadlineUtc: days(-140),
    maxApplicationsPerStudent: 3,
    status: 'Closed',
    createdAtUtc: days(-200),
  };
  const summer: PeriodResponse = {
    id: uid(),
    name: 'Học kỳ Thực tập Hè 2027',
    startDateUtc: days(120),
    endDateUtc: days(200),
    applicationDeadlineUtc: days(100),
    maxApplicationsPerStudent: 2,
    status: 'Draft',
    createdAtUtc: days(-2),
  };
  db.periods.push(spring, fall, summer);

  const o = (
    periodId: string,
    title: string,
    organization: string,
    location: string,
    field: string,
    description: string,
    requirements: string,
    quota: number,
    status: OpportunityResponse['status'] = 'Published',
  ): OpportunityResponse => ({
    id: uid(),
    periodId,
    title,
    organization,
    location,
    field,
    description,
    requirements,
    quota,
    acceptedCount: 0,
    remainingSlots: quota,
    status,
    createdAtUtc: days(-10),
  });
  const backend = o(
    spring.id,
    'Thực tập sinh Backend .NET / ASP.NET Core',
    'FPT Software',
    'Hà Nội',
    'Software Engineering',
    'Tham gia xây dựng RESTful API theo Clean Architecture với ASP.NET Core và PostgreSQL. Làm việc cùng team Agile, code review hằng ngày và được mentor 1-1.',
    'Nắm vững C#, OOP, SQL cơ bản và Git. Ưu tiên ứng viên từng làm đồ án web.',
    3,
  );
  const qa = o(
    spring.id,
    'Thực tập sinh QA / Automation Testing',
    'Viettel Digital',
    'Hà Nội',
    'Quality Assurance',
    'Viết kịch bản kiểm thử tích hợp API, kiểm thử tự động với Playwright và kiểm soát chất lượng hệ thống thanh toán số.',
    'Hiểu về REST API, Postman/Swagger và tư duy kiểm thử.',
    2,
  );
  const mobile = o(
    spring.id,
    'Mobile Developer Intern (React Native)',
    'MoMo',
    'TP. Hồ Chí Minh',
    'Mobile',
    'Phát triển tính năng cho siêu ứng dụng ví điện tử hàng chục triệu người dùng. Tối ưu hiệu năng animation và trải nghiệm.',
    'JavaScript/TypeScript, React cơ bản. Có sản phẩm cá nhân là điểm cộng lớn.',
    2,
  );
  const data = o(
    spring.id,
    'Data Analyst Intern',
    'Shopee Vietnam',
    'TP. Hồ Chí Minh',
    'Data',
    'Phân tích hành vi người dùng, xây dựng dashboard và hỗ trợ A/B test cho các chiến dịch khuyến mãi.',
    'SQL, Python (pandas), tư duy thống kê.',
    4,
  );
  const ai = o(
    spring.id,
    'AI Engineer Intern — LLM Applications',
    'VinAI',
    'Hà Nội',
    'AI / ML',
    'Nghiên cứu và xây dựng ứng dụng mô hình ngôn ngữ lớn cho tiếng Việt: RAG, đánh giá mô hình, fine-tuning.',
    'Python, PyTorch, nền tảng toán tốt. Tiếng Anh đọc hiểu tài liệu.',
    1,
  );
  const design = o(
    spring.id,
    'UI/UX Design Intern',
    'Tiki',
    'TP. Hồ Chí Minh',
    'Design',
    'Thiết kế giao diện, nghiên cứu người dùng và xây dựng design system cho ứng dụng thương mại điện tử.',
    'Figma, có portfolio. Hiểu nguyên tắc accessibility.',
    2,
  );
  const devops = o(
    spring.id,
    'DevOps / Cloud Intern',
    'NashTech',
    'Đà Nẵng',
    'Cloud',
    'Vận hành CI/CD, container hóa dịch vụ với Docker/Kubernetes và giám sát hệ thống trên Azure.',
    'Linux cơ bản, Git, hiểu mạng máy tính.',
    2,
  );
  const security = o(
    spring.id,
    'Security Analyst Intern',
    'CyStack',
    'Hà Nội',
    'Security',
    'Hỗ trợ kiểm thử xâm nhập ứng dụng web và phân tích lỗ hổng theo OWASP Top 10.',
    'Mạng máy tính, HTTP, Linux. Đã chơi CTF là điểm cộng.',
    1,
    'Draft',
  );
  const old = o(fall.id, 'Frontend Intern (React)', 'KMS Technology', 'TP. Hồ Chí Minh', 'Software Engineering', 'Kỳ cũ.', 'React.', 2, 'Closed');
  db.opps.push(backend, mobile, ai, qa, data, design, devops, security, old);

  // Student 1: an in-progress placement at FPT (accepted) + a submitted application at MoMo
  const a1: ApplicationResponse = {
    id: uid(),
    periodId: spring.id,
    studentId: s1.id,
    opportunityId: backend.id,
    status: 'Accepted',
    coverLetter: 'Em rất mong muốn được tham gia xây dựng hệ thống backend thực tế tại FPT Software.',
    reviewReason: 'Hồ sơ tốt, phù hợp yêu cầu.',
    createdAtUtc: days(-9),
    submittedAtUtc: days(-8),
    reviewedAtUtc: days(-6),
    reviewedById: coord.id,
    createdPlacementId: null,
  };
  const p1: PlacementResponse = {
    id: uid(),
    applicationId: a1.id,
    periodId: spring.id,
    studentId: s1.id,
    opportunityId: backend.id,
    supervisorId: null,
    supervisorName: 'Hoàng Đức Thắng',
    supervisorContact: 'thang.hd@fsoft.com.vn',
    status: 'InProgress',
    cancelReason: null,
    createdAtUtc: days(-6),
    confirmedAtUtc: days(-5),
    completedAtUtc: null,
  };
  a1.createdPlacementId = p1.id;
  backend.acceptedCount = 1;
  backend.remainingSlots = 2;
  const a2: ApplicationResponse = {
    id: uid(),
    periodId: spring.id,
    studentId: s1.id,
    opportunityId: mobile.id,
    status: 'Withdrawn',
    coverLetter: 'Em yêu thích React Native và đã có 2 ứng dụng cá nhân trên store.',
    reviewReason: 'Tự động rút do đã nhận vị trí khác.',
    createdAtUtc: days(-9),
    submittedAtUtc: days(-9),
    reviewedAtUtc: null,
    reviewedById: null,
    createdPlacementId: null,
  };
  // Student 2: submitted + under review + draft
  const b1: ApplicationResponse = {
    id: uid(),
    periodId: spring.id,
    studentId: s2.id,
    opportunityId: qa.id,
    status: 'Submitted',
    coverLetter: 'Em đã có kinh nghiệm viết test tự động với Postman và Playwright trong đồ án môn học.',
    reviewReason: null,
    createdAtUtc: days(-3),
    submittedAtUtc: days(-2),
    reviewedAtUtc: null,
    reviewedById: null,
    createdPlacementId: null,
  };
  const b2: ApplicationResponse = {
    ...b1,
    id: uid(),
    opportunityId: data.id,
    status: 'UnderReview',
    coverLetter: 'Em đam mê dữ liệu, thành thạo SQL và pandas.',
    submittedAtUtc: days(-4),
  };
  const c1: ApplicationResponse = {
    ...b1,
    id: uid(),
    studentId: s3.id,
    opportunityId: ai.id,
    coverLetter: 'Em từng đạt giải nhì Olympic Tin học sinh viên, nghiên cứu về NLP tiếng Việt.',
    submittedAtUtc: days(-1),
  };
  db.apps.push(a1, a2, b1, b2, c1);
  db.placements.push(p1);

  const logs: [number, string, number][] = [
    [-5, 'Onboarding, cài đặt môi trường dev, đọc tài liệu kiến trúc Clean Architecture của dự án.', 6],
    [-4, 'Làm quen codebase, viết unit test đầu tiên cho module Orders. Học xUnit + FluentAssertions.', 8],
    [-3, 'Implement endpoint GET /orders có phân trang + lọc theo trạng thái. Được review 2 vòng.', 7.5],
    [-2, 'Fix bug N+1 query bằng Include/AsSplitQuery. Đo lại hiệu năng giảm từ 900ms xuống 120ms.', 8],
    [-1, 'Tham gia sprint planning, nhận task tích hợp JWT refresh token rotation.', 5],
  ];
  logs.forEach(([d, w, h], i) =>
    db.entries.push({
      id: uid(),
      placementId: p1.id,
      entryDate: dateOnly(d),
      workSummary: w,
      hoursSpent: h,
      feedback: i < 2 ? (i === 0 ? 'Khởi đầu tốt, nhớ ghi chú các quyết định kiến trúc nhé!' : 'Test viết rõ ràng 👍') : null,
      feedbackById: i < 2 ? coord.id : null,
      feedbackAtUtc: i < 2 ? days(d + 1) : null,
      createdAtUtc: days(d),
    }),
  );

  // A completed placement from last period for student 2 (shows evaluation)
  const oldApp: ApplicationResponse = {
    ...b1,
    id: uid(),
    periodId: fall.id,
    opportunityId: old.id,
    status: 'Accepted',
    submittedAtUtc: days(-150),
    reviewedAtUtc: days(-145),
    createdAtUtc: days(-152),
  };
  const oldP: PlacementResponse = {
    id: uid(),
    applicationId: oldApp.id,
    periodId: fall.id,
    studentId: s2.id,
    opportunityId: old.id,
    supervisorId: null,
    supervisorName: 'Võ Thanh Hà',
    supervisorContact: 'ha.vo@kms-technology.com',
    status: 'Completed',
    cancelReason: null,
    createdAtUtc: days(-145),
    confirmedAtUtc: days(-144),
    completedAtUtc: days(-38),
  };
  oldApp.createdPlacementId = oldP.id;
  old.acceptedCount = 1;
  old.remainingSlots = 1;
  db.apps.push(oldApp);
  db.placements.push(oldP);
  db.evals.push({
    id: uid(),
    placementId: oldP.id,
    evaluatorId: coord.id,
    attitudeScore: 9.5,
    technicalScore: 8.5,
    reportingScore: 9,
    ...calcEvaluation(9.5, 8.5, 9),
    comments: 'Bình chủ động, tiếp thu nhanh và có tinh thần trách nhiệm cao. Hoàn thành xuất sắc dự án dashboard.',
    evaluatedAtUtc: days(-39),
  });

  [
    [coord.id, 'InternshipPeriod', spring.id, 'Opened', null, -20],
    [coord.id, 'Application', a1.id, 'Accepted', 'Hồ sơ tốt, phù hợp yêu cầu.', -6],
    [s1.id, 'Placement', p1.id, 'Confirmed', null, -5],
    [admin.id, 'User', s3.id, 'Created', null, -30],
  ].forEach(([actorId, entityType, entityId, action, reason, d]) =>
    db.audit.push({
      id: uid(),
      actorId: actorId as string,
      entityType: entityType as string,
      entityId: entityId as string,
      action: action as string,
      reason: reason as string | null,
      createdAtUtc: days(d as number),
    }),
  );
}

// Web build: keep the demo database for the lifetime of the browser tab, so a
// page reload does not wipe what the user just did. Closing the tab resets it.
const DB_KEY = 'internhub.demo.db.v1';
function saveDb() {
  try {
    sessionStorage.setItem(DB_KEY, JSON.stringify(db));
  } catch {
    /* storage full or unavailable: demo keeps working in memory */
  }
}
function restoreDb() {
  try {
    const raw = sessionStorage.getItem(DB_KEY);
    if (!raw) return false;
    Object.assign(db, JSON.parse(raw));
    return db.users.length > 0;
  } catch {
    return false;
  }
}
if (!restoreDb()) {
  seed();
  saveDb();
}

/** Throw away every demo change and start again from the sample data. */
export function resetDemoData() {
  (Object.keys(db) as (keyof typeof db)[]).forEach((k) => (db[k].length = 0));
  seed();
  saveDb();
}

// ---------- helpers ----------
const err = (status: number, code: string, message: string, errors?: Record<string, string[]>) =>
  new ApiError(status, { code, message, traceId: 'demo', errors });
const notFound = () => err(404, 'not_found', 'Không tìm thấy dữ liệu.');
const forbidden = () => err(403, 'forbidden', 'Bạn không có quyền thực hiện thao tác này.');
const conflict = (m: string, code = 'invalid_state_transition') => err(409, code, m);
const validation = (field: string, m: string) => err(400, 'validation_failed', 'Vui lòng kiểm tra lại thông tin.', { [field]: [m] });

function paged<T>(items: T[], q: Q): PagedResponse<T> {
  const page = Math.max(1, Number(q.page ?? 1));
  const pageSize = Math.max(1, Number(q.pageSize ?? 20));
  const totalCount = items.length;
  return {
    items: items.slice((page - 1) * pageSize, page * pageSize),
    page,
    pageSize,
    totalCount,
    totalPages: Math.max(1, Math.ceil(totalCount / pageSize)),
  };
}
const byNewest = <T extends { createdAtUtc: string }>(a: T, b: T) => b.createdAtUtc.localeCompare(a.createdAtUtc);
const strip = ({ password: _p, ...u }: DemoUser): UserResponse => u;
const authUser = (u: DemoUser): AuthUser => ({ id: u.id, email: u.email, fullName: u.fullName, role: u.role, isActive: u.isActive });
const tokens = (u: DemoUser) => ({
  accessToken: `demo:${u.id}`,
  refreshToken: `demo-refresh:${u.id}:${uid()}`,
  expiresAtUtc: days(1),
  user: authUser(u),
});

function log(actorId: string, entityType: string, entityId: string, action: string, reason?: string | null) {
  db.audit.unshift({ id: uid(), actorId, entityType, entityId, action, reason: reason ?? null, createdAtUtc: now() });
}

function find<T extends { id: string }>(list: T[], id: string): T {
  const x = list.find((i) => i.id === id);
  if (!x) throw notFound();
  return x;
}

const clone = <T>(x: T): T => JSON.parse(JSON.stringify(x));
const sleep = (ms: number) => new Promise((r) => setTimeout(r, ms));

// ---------- router ----------
type Ctx = { me: DemoUser | null; body: any; q: Q; params: string[] };
type Handler = (c: Ctx) => unknown;
const routes: [string, RegExp, Handler, (UserRole[] | 'auth' | 'public')][] = [];
const G = '([0-9a-fA-F-]{36})';
const on = (m: string, p: string, roles: UserRole[] | 'auth' | 'public', h: Handler) =>
  routes.push([m, new RegExp(`^${p.replace(/:id/g, G)}$`), h, roles]);

const STUDENT: UserRole[] = ['Student'];
const COORD: UserRole[] = ['InternshipCoordinator'];
const ADMIN: UserRole[] = ['SystemAdministrator'];
const SC: UserRole[] = ['Student', 'InternshipCoordinator'];
const CA: UserRole[] = ['InternshipCoordinator', 'SystemAdministrator'];

// Auth
on('POST', '/auth/login', 'public', ({ body }) => {
  const u = db.users.find((x) => x.email.toLowerCase() === String(body?.email ?? '').trim().toLowerCase());
  if (!u || u.password !== body?.password) throw err(401, 'invalid_credentials', 'Email hoặc mật khẩu không đúng.');
  if (!u.isActive) throw err(401, 'account_locked', 'Tài khoản đã bị khóa. Liên hệ quản trị viên.');
  return tokens(u);
});
on('POST', '/auth/refresh', 'public', ({ body }) => {
  const id = String(body?.refreshToken ?? '').split(':')[1];
  const u = db.users.find((x) => x.id === id);
  if (!u) throw err(401, 'invalid_refresh_token', 'Phiên đăng nhập đã hết hạn.');
  return tokens(u);
});
on('POST', '/auth/logout', 'auth', () => undefined);

// Users
on('GET', '/users/me', 'auth', ({ me }) => strip(me!));
on('GET', '/users', ADMIN, ({ q }) => {
  let list = db.users.map(strip);
  if (q.role) list = list.filter((u) => u.role === q.role);
  if (q.isActive !== undefined && q.isActive !== '') list = list.filter((u) => String(u.isActive) === String(q.isActive));
  return paged(list.sort(byNewest), q);
});
on('POST', '/users', ADMIN, ({ me, body }) => {
  if (!body?.email?.includes('@')) throw validation('email', 'Email không hợp lệ.');
  if (!body?.fullName?.trim()) throw validation('fullName', 'Vui lòng nhập họ tên.');
  if ((body?.password ?? '').length < 6) throw validation('password', 'Mật khẩu tối thiểu 6 ký tự.');
  if (db.users.some((u) => u.email.toLowerCase() === body.email.toLowerCase()))
    throw err(409, 'email_already_exists', 'Email đã được sử dụng.');
  const u: DemoUser = {
    id: uid(),
    email: body.email.trim(),
    fullName: body.fullName.trim(),
    password: body.password,
    role: body.role,
    isActive: true,
    createdAtUtc: now(),
  };
  db.users.push(u);
  log(me!.id, 'User', u.id, 'Created');
  return strip(u);
});
on('PATCH', '/users/:id/status', ADMIN, ({ me, body, params }) => {
  const u = find(db.users, params[0]);
  if (u.id === me!.id) throw conflict('Không thể tự khóa tài khoản của chính mình.', 'cannot_lock_self');
  u.isActive = !!body?.isActive;
  log(me!.id, 'User', u.id, u.isActive ? 'Activated' : 'Locked', body?.reason);
  return strip(u);
});

// Periods
on('GET', '/internship-periods', 'auth', ({ q }) =>
  db.periods.filter((p) => !q.status || p.status === q.status).sort(byNewest),
);
on('GET', '/internship-periods/:id', 'auth', ({ params }) => find(db.periods, params[0]));
const checkPeriod = (b: any) => {
  if (!b?.name?.trim()) throw validation('name', 'Vui lòng nhập tên kỳ.');
  if (new Date(b.endDateUtc) <= new Date(b.startDateUtc)) throw validation('endDateUtc', 'Ngày kết thúc phải sau ngày bắt đầu.');
  if (new Date(b.applicationDeadlineUtc) > new Date(b.endDateUtc))
    throw validation('applicationDeadlineUtc', 'Hạn nộp phải trước ngày kết thúc.');
  if (!(b.maxApplicationsPerStudent >= 1)) throw validation('maxApplicationsPerStudent', 'Tối thiểu 1 hồ sơ.');
};
on('POST', '/internship-periods', COORD, ({ me, body }) => {
  checkPeriod(body);
  const p: PeriodResponse = { id: uid(), ...body, name: body.name.trim(), status: 'Draft', createdAtUtc: now() };
  db.periods.push(p);
  log(me!.id, 'InternshipPeriod', p.id, 'Created');
  return p;
});
on('PUT', '/internship-periods/:id', COORD, ({ me, body, params }) => {
  const p = find(db.periods, params[0]);
  if (p.status !== 'Draft') throw conflict('Chỉ sửa được kỳ ở trạng thái Nháp.');
  checkPeriod(body);
  Object.assign(p, body);
  log(me!.id, 'InternshipPeriod', p.id, 'Updated');
  return p;
});
const periodTransition = (from: string[], to: PeriodResponse['status'], action: string) => ({ me, params }: Ctx) => {
  const p = find(db.periods, params[0]);
  if (!from.includes(p.status)) throw conflict(`Không thể chuyển kỳ từ "${p.status}" sang "${to}".`);
  p.status = to;
  log(me!.id, 'InternshipPeriod', p.id, action);
  return p;
};
on('POST', '/internship-periods/:id/open', COORD, periodTransition(['Draft'], 'Open', 'Opened'));
on('POST', '/internship-periods/:id/close', COORD, periodTransition(['Open'], 'Closed', 'Closed'));
on('POST', '/internship-periods/:id/archive', COORD, periodTransition(['Closed'], 'Archived', 'Archived'));
on('POST', '/internship-periods/:id/extend-deadline', COORD, ({ me, body, params }) => {
  const p = find(db.periods, params[0]);
  if (p.status !== 'Open') throw conflict('Chỉ gia hạn được khi kỳ đang mở.');
  if (new Date(body?.newDeadlineUtc) <= new Date(p.applicationDeadlineUtc))
    throw validation('newDeadlineUtc', 'Hạn mới phải sau hạn hiện tại.');
  if (!body?.reason?.trim()) throw validation('reason', 'Vui lòng nhập lý do gia hạn.');
  p.applicationDeadlineUtc = body.newDeadlineUtc;
  log(me!.id, 'InternshipPeriod', p.id, 'DeadlineExtended', body.reason);
  return p;
});

// Opportunities
on('GET', '/opportunities', 'auth', ({ me, q }) => {
  let list = db.opps.slice();
  if (me!.role === 'Student') list = list.filter((o) => o.status === 'Published');
  if (q.keyword) {
    const k = String(q.keyword).toLowerCase();
    list = list.filter((o) => [o.title, o.organization, o.description, o.field].some((s) => s.toLowerCase().includes(k)));
  }
  if (q.periodId) list = list.filter((o) => o.periodId === q.periodId);
  if (q.location) list = list.filter((o) => o.location.toLowerCase().includes(String(q.location).toLowerCase()));
  if (q.field) list = list.filter((o) => o.field === q.field);
  if (q.status) list = list.filter((o) => o.status === q.status);
  if (String(q.onlyAvailable) === 'true') list = list.filter((o) => o.remainingSlots > 0 && o.status === 'Published');
  return paged(list, q);
});
on('GET', '/opportunities/:id', 'auth', ({ me, params }) => {
  const o = find(db.opps, params[0]);
  if (me!.role === 'Student' && o.status === 'Draft') throw notFound();
  return o;
});
const checkOpp = (b: any) => {
  if (!b?.title?.trim()) throw validation('title', 'Vui lòng nhập tên vị trí.');
  if (!b?.organization?.trim()) throw validation('organization', 'Vui lòng nhập đơn vị.');
  if (!(Number(b?.quota) >= 1)) throw validation('quota', 'Chỉ tiêu tối thiểu là 1.');
};
on('POST', '/opportunities', COORD, ({ me, body }) => {
  checkOpp(body);
  const p = find(db.periods, body.periodId);
  if (p.status === 'Archived' || p.status === 'Closed') throw conflict('Kỳ thực tập đã đóng.');
  const o: OpportunityResponse = {
    id: uid(),
    ...body,
    quota: Number(body.quota),
    acceptedCount: 0,
    remainingSlots: Number(body.quota),
    status: 'Draft',
    createdAtUtc: now(),
  };
  db.opps.unshift(o);
  log(me!.id, 'InternshipOpportunity', o.id, 'Created');
  return o;
});
on('PUT', '/opportunities/:id', COORD, ({ me, body, params }) => {
  const o = find(db.opps, params[0]);
  checkOpp(body);
  if (Number(body.quota) < o.acceptedCount) throw validation('quota', 'Chỉ tiêu không được nhỏ hơn số đã nhận.');
  Object.assign(o, body, { quota: Number(body.quota), remainingSlots: Number(body.quota) - o.acceptedCount });
  log(me!.id, 'InternshipOpportunity', o.id, 'Updated');
  return o;
});
on('POST', '/opportunities/:id/publish', COORD, ({ me, params }) => {
  const o = find(db.opps, params[0]);
  const p = find(db.periods, o.periodId);
  if (p.status !== 'Open') throw conflict('Chỉ công bố được khi kỳ thực tập đang mở.');
  if (o.status === 'Published') throw conflict('Vị trí đã được công bố.');
  o.status = 'Published';
  log(me!.id, 'InternshipOpportunity', o.id, 'Published');
  return o;
});
on('POST', '/opportunities/:id/close', COORD, ({ me, params }) => {
  const o = find(db.opps, params[0]);
  if (o.status !== 'Published') throw conflict('Chỉ đóng được vị trí đang công bố.');
  o.status = 'Closed';
  log(me!.id, 'InternshipOpportunity', o.id, 'Closed');
  return o;
});

// Applications
const ownApp = (me: DemoUser, id: string) => {
  const a = find(db.apps, id);
  if (me.role === 'Student' && a.studentId !== me.id) throw notFound();
  return a;
};
on('GET', '/applications', SC, ({ me, q }) => {
  let list = db.apps.slice();
  if (me!.role === 'Student') list = list.filter((a) => a.studentId === me!.id);
  if (q.periodId) list = list.filter((a) => a.periodId === q.periodId);
  if (q.opportunityId) list = list.filter((a) => a.opportunityId === q.opportunityId);
  if (q.status) list = list.filter((a) => a.status === q.status);
  return paged(list.sort(byNewest), q);
});
on('GET', '/applications/:id', SC, ({ me, params }) => ownApp(me!, params[0]));
on('POST', '/applications', STUDENT, ({ me, body }) => {
  const o = find(db.opps, body?.opportunityId);
  if (o.status !== 'Published') throw validation('opportunityId', 'Vị trí thực tập không còn nhận hồ sơ.');
  if ((body?.coverLetter ?? '').length > 4000) throw validation('coverLetter', 'Tối đa 4000 ký tự.');
  const dup = db.apps.find(
    (a) => a.studentId === me!.id && a.opportunityId === o.id && !['Withdrawn', 'Rejected'].includes(a.status),
  );
  if (dup) throw err(409, 'duplicate_application', 'Bạn đã có hồ sơ cho vị trí này.');
  const a: ApplicationResponse = {
    id: uid(),
    periodId: o.periodId,
    studentId: me!.id,
    opportunityId: o.id,
    status: 'Draft',
    coverLetter: body?.coverLetter ?? '',
    reviewReason: null,
    createdAtUtc: now(),
    submittedAtUtc: null,
    reviewedAtUtc: null,
    reviewedById: null,
    createdPlacementId: null,
  };
  db.apps.push(a);
  log(me!.id, 'Application', a.id, 'Created');
  return a;
});
on('PUT', '/applications/:id', STUDENT, ({ me, body, params }) => {
  const a = ownApp(me!, params[0]);
  if (a.status !== 'Draft') throw conflict('Chỉ sửa được hồ sơ nháp.');
  a.coverLetter = body?.coverLetter ?? '';
  return a;
});
on('POST', '/applications/:id/submit', STUDENT, ({ me, params }) => {
  const a = ownApp(me!, params[0]);
  if (a.status !== 'Draft') throw conflict('Hồ sơ đã được nộp trước đó.');
  const p = find(db.periods, a.periodId);
  const o = find(db.opps, a.opportunityId);
  if (p.status !== 'Open' || new Date(p.applicationDeadlineUtc) < new Date())
    throw conflict('Đã hết hạn nộp hồ sơ của kỳ này.', 'application_deadline_passed');
  if (o.status !== 'Published' || o.remainingSlots <= 0)
    throw conflict('Vị trí thực tập đã hết chỉ tiêu tiếp nhận.', 'opportunity_quota_exceeded');
  const active = db.apps.filter(
    (x) => x.studentId === me!.id && x.periodId === p.id && ['Submitted', 'UnderReview', 'Accepted'].includes(x.status),
  ).length;
  if (active >= p.maxApplicationsPerStudent)
    throw conflict(`Bạn chỉ được nộp tối đa ${p.maxApplicationsPerStudent} hồ sơ trong kỳ này.`, 'application_limit_reached');
  a.status = 'Submitted';
  a.submittedAtUtc = now();
  log(me!.id, 'Application', a.id, 'Submitted');
  return a;
});
on('POST', '/applications/:id/withdraw', STUDENT, ({ me, body, params }) => {
  const a = ownApp(me!, params[0]);
  if (!['Draft', 'Submitted', 'UnderReview'].includes(a.status)) throw conflict('Không thể rút hồ sơ ở trạng thái hiện tại.');
  a.status = 'Withdrawn';
  a.reviewReason = body?.reason || null;
  log(me!.id, 'Application', a.id, 'Withdrawn', body?.reason);
  return a;
});
on('POST', '/applications/:id/start-review', COORD, ({ me, params }) => {
  const a = find(db.apps, params[0]);
  if (a.status !== 'Submitted') throw conflict('Chỉ chuyển "Đang xét" khi hồ sơ đã nộp.');
  a.status = 'UnderReview';
  log(me!.id, 'Application', a.id, 'StartedReview');
  return a;
});
on('POST', '/applications/:id/review', COORD, ({ me, body, params }) => {
  const a = find(db.apps, params[0]);
  if (!['Submitted', 'UnderReview'].includes(a.status)) throw conflict('Hồ sơ không ở trạng thái chờ duyệt.');
  if (body?.decision === 'Reject') {
    if (!body?.reason?.trim()) throw validation('reason', 'Bắt buộc nhập lý do khi từ chối.');
    a.status = 'Rejected';
  } else {
    const o = find(db.opps, a.opportunityId);
    if (o.remainingSlots <= 0) throw conflict('Vị trí thực tập đã hết chỉ tiêu tiếp nhận.', 'opportunity_quota_exceeded');
    o.acceptedCount += 1;
    o.remainingSlots -= 1;
    a.status = 'Accepted';
    const p: PlacementResponse = {
      id: uid(),
      applicationId: a.id,
      periodId: a.periodId,
      studentId: a.studentId,
      opportunityId: a.opportunityId,
      supervisorId: null,
      supervisorName: null,
      supervisorContact: null,
      status: 'PendingConfirmation',
      cancelReason: null,
      createdAtUtc: now(),
      confirmedAtUtc: null,
      completedAtUtc: null,
    };
    db.placements.push(p);
    a.createdPlacementId = p.id;
  }
  a.reviewReason = body?.reason || null;
  a.reviewedAtUtc = now();
  a.reviewedById = me!.id;
  log(me!.id, 'Application', a.id, a.status, body?.reason);
  return a;
});

// Placements
const ownPlacement = (me: DemoUser, id: string) => {
  const p = find(db.placements, id);
  if (me.role === 'Student' && p.studentId !== me.id) throw notFound();
  return p;
};
on('GET', '/placements', SC, ({ me, q }) => {
  let list = db.placements.slice();
  if (me!.role === 'Student') list = list.filter((p) => p.studentId === me!.id);
  if (q.periodId) list = list.filter((p) => p.periodId === q.periodId);
  if (q.status) list = list.filter((p) => p.status === q.status);
  return paged(list.sort(byNewest), q);
});
on('GET', '/placements/:id', SC, ({ me, params }) => ownPlacement(me!, params[0]));
on('POST', '/placements/:id/confirm', STUDENT, ({ me, params }) => {
  const p = ownPlacement(me!, params[0]);
  if (p.status !== 'PendingConfirmation') throw conflict('Đợt thực tập không chờ xác nhận.');
  p.status = 'InProgress';
  p.confirmedAtUtc = now();
  // auto-withdraw other active applications in the same period
  db.apps
    .filter((a) => a.studentId === me!.id && a.periodId === p.periodId && a.id !== p.applicationId && ['Draft', 'Submitted', 'UnderReview'].includes(a.status))
    .forEach((a) => {
      a.status = 'Withdrawn';
      a.reviewReason = 'Tự động rút do đã xác nhận vị trí khác.';
    });
  log(me!.id, 'Placement', p.id, 'Confirmed');
  return p;
});
on('POST', '/placements/:id/cancel', SC, ({ me, body, params }) => {
  const p = ownPlacement(me!, params[0]);
  if (me!.role === 'Student' && p.status !== 'PendingConfirmation') throw forbidden();
  if (['Completed', 'Cancelled'].includes(p.status)) throw conflict('Không thể hủy đợt thực tập đã kết thúc.');
  if (!body?.reason?.trim()) throw validation('reason', 'Vui lòng nhập lý do.');
  p.status = 'Cancelled';
  p.cancelReason = body.reason;
  const o = find(db.opps, p.opportunityId);
  o.acceptedCount = Math.max(0, o.acceptedCount - 1);
  o.remainingSlots = o.quota - o.acceptedCount;
  log(me!.id, 'Placement', p.id, 'Cancelled', body.reason);
  return p;
});
on('PUT', '/placements/:id/supervisor', COORD, ({ me, body, params }) => {
  const p = find(db.placements, params[0]);
  if (['Completed', 'Cancelled'].includes(p.status)) throw conflict('Đợt thực tập đã kết thúc.');
  if (!body?.supervisorName?.trim()) throw validation('supervisorName', 'Vui lòng nhập tên người hướng dẫn.');
  p.supervisorName = body.supervisorName.trim();
  p.supervisorContact = body.supervisorContact?.trim() ?? '';
  log(me!.id, 'Placement', p.id, 'SupervisorAssigned');
  return p;
});
on('POST', '/placements/:id/start-evaluation', COORD, ({ me, params }) => {
  const p = find(db.placements, params[0]);
  if (p.status !== 'InProgress') throw conflict('Chỉ chuyển sang đánh giá khi đang thực tập.');
  p.status = 'AwaitingEvaluation';
  log(me!.id, 'Placement', p.id, 'AwaitingEvaluation');
  return p;
});
on('POST', '/placements/:id/complete', COORD, ({ me, params }) => {
  const p = find(db.placements, params[0]);
  if (p.status !== 'AwaitingEvaluation') throw conflict('Chỉ chốt hoàn tất khi đang chờ đánh giá.');
  if (!db.evals.some((e) => e.placementId === p.id)) throw conflict('Cần lưu phiếu đánh giá trước khi chốt.', 'evaluation_required');
  p.status = 'Completed';
  p.completedAtUtc = now();
  log(me!.id, 'Placement', p.id, 'Completed');
  return p;
});

// Progress entries
on('GET', '/placements/:id/progress-entries', SC, ({ me, params }) => {
  ownPlacement(me!, params[0]);
  return db.entries.filter((e) => e.placementId === params[0]).sort((a, b) => b.entryDate.localeCompare(a.entryDate));
});
const checkEntry = (b: any) => {
  if (!b?.workSummary?.trim()) throw validation('workSummary', 'Vui lòng mô tả công việc.');
  const h = Number(b?.hoursSpent);
  if (!(h > 0 && h <= 24)) throw validation('hoursSpent', 'Số giờ phải trong khoảng (0, 24].');
  if (b.entryDate > dateOnly(0)) throw validation('entryDate', 'Không ghi nhật ký cho ngày tương lai.');
};
on('POST', '/placements/:id/progress-entries', STUDENT, ({ me, body, params }) => {
  const p = ownPlacement(me!, params[0]);
  if (p.status !== 'InProgress') throw conflict('Chỉ ghi nhật ký khi đang thực tập.');
  checkEntry(body);
  const e: ProgressEntryResponse = {
    id: uid(),
    placementId: p.id,
    entryDate: body.entryDate,
    workSummary: body.workSummary.trim(),
    hoursSpent: Number(body.hoursSpent),
    feedback: null,
    feedbackById: null,
    feedbackAtUtc: null,
    createdAtUtc: now(),
  };
  db.entries.push(e);
  return e;
});
on('PUT', '/placements/:id/progress-entries/:id', STUDENT, ({ me, body, params }) => {
  const p = ownPlacement(me!, params[0]);
  const e = find(db.entries, params[1]);
  if (p.status !== 'InProgress') throw conflict('Chỉ sửa nhật ký khi đang thực tập.');
  if (e.feedback) throw conflict('Mục đã có phản hồi, không thể sửa.');
  checkEntry(body);
  Object.assign(e, { entryDate: body.entryDate, workSummary: body.workSummary.trim(), hoursSpent: Number(body.hoursSpent) });
  return e;
});
on('POST', '/placements/:id/progress-entries/:id/feedback', COORD, ({ me, body, params }) => {
  const e = find(db.entries, params[1]);
  if (!body?.feedback?.trim()) throw validation('feedback', 'Vui lòng nhập phản hồi.');
  Object.assign(e, { feedback: body.feedback.trim(), feedbackById: me!.id, feedbackAtUtc: now() });
  return e;
});

// Evaluations
on('GET', '/placements/:id/evaluation', SC, ({ me, params }) => {
  const p = ownPlacement(me!, params[0]);
  if (me!.role === 'Student' && p.status !== 'Completed') throw forbidden();
  const e = db.evals.find((x) => x.placementId === p.id);
  if (!e) throw notFound();
  return e;
});
on('PUT', '/placements/:id/evaluation', COORD, ({ me, body, params }) => {
  const p = find(db.placements, params[0]);
  if (p.status !== 'AwaitingEvaluation') throw conflict('Chỉ đánh giá khi đợt thực tập đang chờ đánh giá.');
  for (const f of ['attitudeScore', 'technicalScore', 'reportingScore']) {
    const v = Number(body?.[f]);
    if (!(v >= 0 && v <= 10)) throw validation(f, 'Điểm phải trong đoạn [0.0, 10.0].');
  }
  if ((body?.comments ?? '').trim().length < 10) throw validation('comments', 'Nhận xét tối thiểu 10 ký tự.');
  const scores = calcEvaluation(+body.attitudeScore, +body.technicalScore, +body.reportingScore);
  let e = db.evals.find((x) => x.placementId === p.id);
  const data = {
    attitudeScore: +body.attitudeScore,
    technicalScore: +body.technicalScore,
    reportingScore: +body.reportingScore,
    comments: body.comments.trim(),
    ...scores,
    evaluatorId: me!.id,
    evaluatedAtUtc: now(),
  };
  if (e) Object.assign(e, data);
  else db.evals.push((e = { id: uid(), placementId: p.id, ...data }));
  log(me!.id, 'Evaluation', e.id, 'Saved');
  return e;
});

// Audit
on('GET', '/audit-logs', CA, ({ q }) => {
  let list = db.audit.slice();
  if (q.entityType) list = list.filter((a) => a.entityType === q.entityType);
  if (q.entityId) list = list.filter((a) => a.entityId === q.entityId);
  if (q.actorId) list = list.filter((a) => a.actorId === q.actorId);
  return paged(list.sort(byNewest), q);
});

export async function mockRequest<T>(method: string, path: string, body: unknown, q: Q, token: string | null): Promise<T> {
  await sleep(250 + Math.random() * 350); // feel like a real network
  for (const [m, re, h, roles] of routes) {
    if (m !== method) continue;
    const match = path.match(re);
    if (!match) continue;
    let me: DemoUser | null = null;
    if (roles !== 'public') {
      const id = token?.startsWith('demo:') ? token.slice(5) : null;
      me = db.users.find((u) => u.id === id && u.isActive) ?? null;
      if (!me) throw err(401, 'unauthorized', 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.');
      if (Array.isArray(roles) && !roles.includes(me.role)) throw forbidden();
    }
    const result = clone(h({ me, body: body as any, q, params: match.slice(1) })) as T;
    if (method !== 'GET') saveDb();
    return result;
  }
  throw notFound();
}

export const demoAccounts = [
  { role: 'Student' as UserRole, email: 'student1@university.edu.vn', password: 'Student@123', label: 'Sinh viên' },
  { role: 'InternshipCoordinator' as UserRole, email: 'coordinator@university.edu.vn', password: 'Coord@123', label: 'Cán bộ' },
  { role: 'SystemAdministrator' as UserRole, email: 'admin@university.edu.vn', password: 'Admin@123', label: 'Quản trị' },
];
