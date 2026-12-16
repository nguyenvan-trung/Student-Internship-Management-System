import {
  Archive,
  Ban,
  BadgeCheck,
  BarChart3,
  Briefcase,
  Bug,
  CheckCircle2,
  ClipboardList,
  Cloud,
  Code2,
  FileEdit,
  FileText,
  Hourglass,
  Lock,
  MailQuestion,
  Megaphone,
  Palette,
  Radio,
  Rocket,
  Send,
  ShieldCheck,
  ShieldHalf,
  Smartphone,
  Sparkles,
  Trophy,
  Undo2,
  Users,
  GraduationCap,
  XCircle,
  type LucideIcon,
} from 'lucide-react';
import type { ApplicationStatus, OpportunityStatus, PeriodStatus, PlacementStatus, UserRole } from '@/api/types';

export const colors = {
  bg: '#FAFAFA',
  text: '#0A0A0A',
  textDim: '#52525B',
  textMuted: '#71717A',
  primary: '#18181B',
  indigo: '#3F3F46',
  cyan: '#0891B2',
  pink: '#3F3F46',
  green: '#059669',
  amber: '#D97706',
  red: '#E11D48',
  blue: '#2563EB',
};

export interface StatusMeta {
  label: string;
  color: string;
  icon: LucideIcon;
}

export const applicationStatus: Record<ApplicationStatus, StatusMeta> = {
  Draft: { label: 'Nháp', color: colors.textDim, icon: FileEdit },
  Submitted: { label: 'Đã nộp', color: colors.blue, icon: Send },
  UnderReview: { label: 'Đang xét', color: colors.amber, icon: Hourglass },
  Accepted: { label: 'Được nhận', color: colors.green, icon: CheckCircle2 },
  Rejected: { label: 'Từ chối', color: colors.red, icon: XCircle },
  Withdrawn: { label: 'Đã rút', color: colors.textMuted, icon: Undo2 },
};

export const placementStatus: Record<PlacementStatus, StatusMeta> = {
  PendingConfirmation: { label: 'Chờ xác nhận', color: colors.amber, icon: MailQuestion },
  InProgress: { label: 'Đang thực tập', color: colors.cyan, icon: Rocket },
  AwaitingEvaluation: { label: 'Chờ đánh giá', color: colors.pink, icon: ClipboardList },
  Completed: { label: 'Hoàn tất', color: colors.green, icon: Trophy },
  Cancelled: { label: 'Đã hủy', color: colors.red, icon: Ban },
};

export const periodStatus: Record<PeriodStatus, StatusMeta> = {
  Draft: { label: 'Nháp', color: colors.textDim, icon: FileText },
  Open: { label: 'Đang mở', color: colors.green, icon: Radio },
  Closed: { label: 'Đã đóng', color: colors.amber, icon: Lock },
  Archived: { label: 'Lưu trữ', color: colors.textMuted, icon: Archive },
};

export const opportunityStatus: Record<OpportunityStatus, StatusMeta> = {
  Draft: { label: 'Nháp', color: colors.textDim, icon: FileText },
  Published: { label: 'Đang tuyển', color: colors.green, icon: Megaphone },
  Closed: { label: 'Đã đóng', color: colors.red, icon: Lock },
};

export const roleMeta: Record<UserRole, StatusMeta & { gradient: [string, string]; short: string }> = {
  Student: { label: 'Sinh viên', short: 'Sinh viên', color: colors.cyan, icon: GraduationCap, gradient: ['#18181B', '#52525B'] },
  InternshipCoordinator: {
    label: 'Cán bộ điều phối',
    short: 'Cán bộ',
    color: colors.primary,
    icon: Briefcase,
    gradient: ['#27272A', '#71717A'],
  },
  SystemAdministrator: {
    label: 'Quản trị viên',
    short: 'Quản trị',
    color: colors.amber,
    icon: ShieldCheck,
    gradient: ['#3F3F46', '#A1A1AA'],
  },
  CompanySupervisor: { label: 'Người hướng dẫn DN', short: 'Mentor DN', color: colors.green, icon: Users, gradient: ['#18181B', '#3F3F46'] },
  LecturerSupervisor: { label: 'Giảng viên hướng dẫn', short: 'Giảng viên', color: colors.blue, icon: GraduationCap, gradient: ['#27272A', '#52525B'] },
};

const palettes: [string, string][] = [
  ['#18181B', '#52525B'],
  ['#27272A', '#71717A'],
  ['#3F3F46', '#A1A1AA'],
  ['#09090B', '#3F3F46'],
  ['#52525B', '#A1A1AA'],
  ['#18181B', '#71717A'],
  ['#27272A', '#52525B'],
];

/** Deterministic gradient for a string (company marks, avatars). */
export function hashGradient(s: string): [string, string] {
  let h = 0;
  for (let i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) | 0;
  return palettes[Math.abs(h) % palettes.length];
}

export const gradientCss = (g: [string, string], deg = 135) => `linear-gradient(${deg}deg, ${g[0]}, ${g[1]})`;

export function fieldIcon(field: string): LucideIcon {
  const f = field.toLowerCase();
  if (f.includes('mobile')) return Smartphone;
  if (f.includes('data')) return BarChart3;
  if (f.includes('ai') || f.includes('ml')) return Sparkles;
  if (f.includes('design')) return Palette;
  if (f.includes('cloud') || f.includes('devops')) return Cloud;
  if (f.includes('security')) return ShieldHalf;
  if (f.includes('quality') || f.includes('qa')) return Bug;
  if (f.includes('business') || f.includes('ba')) return BadgeCheck;
  return Code2;
}

/** Translucent tint from a hex color. */
export function tint(hex: string, alpha: number) {
  const h = hex.replace('#', '');
  const n = parseInt(h.length === 3 ? h.replace(/./g, (c) => c + c) : h, 16);
  return `rgba(${(n >> 16) & 255}, ${(n >> 8) & 255}, ${n & 255}, ${alpha})`;
}
