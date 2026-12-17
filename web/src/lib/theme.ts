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
import { t } from '@/lib/i18n';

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
  Draft: { get label() { return t('Nháp'); }, color: colors.textDim, icon: FileEdit },
  Submitted: { get label() { return t('Đã nộp'); }, color: colors.blue, icon: Send },
  UnderReview: { get label() { return t('Đang xét'); }, color: colors.amber, icon: Hourglass },
  Accepted: { get label() { return t('Được nhận'); }, color: colors.green, icon: CheckCircle2 },
  Rejected: { get label() { return t('Từ chối'); }, color: colors.red, icon: XCircle },
  Withdrawn: { get label() { return t('Đã rút'); }, color: colors.textMuted, icon: Undo2 },
};

export const placementStatus: Record<PlacementStatus, StatusMeta> = {
  PendingConfirmation: { get label() { return t('Chờ xác nhận'); }, color: colors.amber, icon: MailQuestion },
  InProgress: { get label() { return t('Đang thực tập'); }, color: colors.cyan, icon: Rocket },
  AwaitingEvaluation: { get label() { return t('Chờ đánh giá'); }, color: colors.pink, icon: ClipboardList },
  Completed: { get label() { return t('Hoàn tất'); }, color: colors.green, icon: Trophy },
  Cancelled: { get label() { return t('Đã hủy'); }, color: colors.red, icon: Ban },
};

export const periodStatus: Record<PeriodStatus, StatusMeta> = {
  Draft: { get label() { return t('Nháp'); }, color: colors.textDim, icon: FileText },
  Open: { get label() { return t('Đang mở'); }, color: colors.green, icon: Radio },
  Closed: { get label() { return t('Đã đóng'); }, color: colors.amber, icon: Lock },
  Archived: { get label() { return t('Lưu trữ'); }, color: colors.textMuted, icon: Archive },
};

export const opportunityStatus: Record<OpportunityStatus, StatusMeta> = {
  Draft: { get label() { return t('Nháp'); }, color: colors.textDim, icon: FileText },
  Published: { get label() { return t('Đang tuyển'); }, color: colors.green, icon: Megaphone },
  Closed: { get label() { return t('Đã đóng'); }, color: colors.red, icon: Lock },
};

export const roleMeta: Record<UserRole, StatusMeta & { gradient: [string, string]; short: string }> = {
  Student: { get label() { return t('Sinh viên'); }, get short() { return t('Sinh viên'); }, color: colors.cyan, icon: GraduationCap, gradient: ['#18181B', '#52525B'] },
  InternshipCoordinator: {
    get label() { return t('Cán bộ điều phối'); },
    get short() { return t('Cán bộ'); },
    color: colors.primary,
    icon: Briefcase,
    gradient: ['#27272A', '#71717A'],
  },
  SystemAdministrator: {
    get label() { return t('Quản trị viên'); },
    get short() { return t('Quản trị'); },
    color: colors.amber,
    icon: ShieldCheck,
    gradient: ['#3F3F46', '#A1A1AA'],
  },
  CompanySupervisor: { get label() { return t('Người hướng dẫn DN'); }, short: 'Mentor DN', color: colors.green, icon: Users, gradient: ['#18181B', '#3F3F46'] },
  LecturerSupervisor: { get label() { return t('Giảng viên hướng dẫn'); }, get short() { return t('Giảng viên'); }, color: colors.blue, icon: GraduationCap, gradient: ['#27272A', '#52525B'] },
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
