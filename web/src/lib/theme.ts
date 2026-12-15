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
  bg: '#070814',
  text: '#F4F5FF',
  textDim: '#A9ADCB',
  textMuted: '#7C80A6',
  primary: '#8B5CF6',
  indigo: '#6366F1',
  cyan: '#22D3EE',
  pink: '#F472B6',
  green: '#34D399',
  amber: '#FBBF24',
  red: '#FB7185',
  blue: '#60A5FA',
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
  Student: { label: 'Sinh viên', short: 'Sinh viên', color: colors.cyan, icon: GraduationCap, gradient: ['#22D3EE', '#6366F1'] },
  InternshipCoordinator: {
    label: 'Cán bộ điều phối',
    short: 'Cán bộ',
    color: colors.primary,
    icon: Briefcase,
    gradient: ['#8B5CF6', '#F472B6'],
  },
  SystemAdministrator: {
    label: 'Quản trị viên',
    short: 'Quản trị',
    color: colors.amber,
    icon: ShieldCheck,
    gradient: ['#FBBF24', '#FB7185'],
  },
  CompanySupervisor: { label: 'Người hướng dẫn', short: 'Hướng dẫn', color: colors.green, icon: Users, gradient: ['#34D399', '#22D3EE'] },
};

const palettes: [string, string][] = [
  ['#8B5CF6', '#22D3EE'],
  ['#F472B6', '#8B5CF6'],
  ['#34D399', '#3B82F6'],
  ['#FBBF24', '#F472B6'],
  ['#22D3EE', '#6366F1'],
  ['#FB7185', '#FBBF24'],
  ['#A78BFA', '#F0ABFC'],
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
