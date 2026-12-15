import type { ComponentProps } from 'react';
import type { Ionicons } from '@expo/vector-icons';
import type {
  ApplicationStatus,
  OpportunityStatus,
  PeriodStatus,
  PlacementStatus,
  UserRole,
} from '@/api/types';

export type IconName = ComponentProps<typeof Ionicons>['name'];

export const colors = {
  bg: '#070814',
  bg2: '#0D0F24',
  surface: 'rgba(255,255,255,0.06)',
  surfaceStrong: 'rgba(255,255,255,0.10)',
  border: 'rgba(255,255,255,0.10)',
  borderStrong: 'rgba(255,255,255,0.18)',
  text: '#F4F5FF',
  textDim: '#A9ADCB',
  textMuted: '#6E7299',
  primary: '#8B5CF6',
  primary2: '#6366F1',
  cyan: '#22D3EE',
  pink: '#F472B6',
  green: '#34D399',
  amber: '#FBBF24',
  red: '#FB7185',
  blue: '#60A5FA',
};

export const gradients = {
  primary: ['#8B5CF6', '#6366F1', '#22D3EE'] as const,
  sunset: ['#F472B6', '#FB7185', '#FBBF24'] as const,
  mint: ['#34D399', '#22D3EE'] as const,
  danger: ['#FB7185', '#E11D48'] as const,
  night: ['#1E1B4B', '#0B0B1E'] as const,
};

/** Deterministic gradient for a string (company / field hero art). */
const palettes: [string, string][] = [
  ['#8B5CF6', '#22D3EE'],
  ['#F472B6', '#8B5CF6'],
  ['#34D399', '#3B82F6'],
  ['#FBBF24', '#F472B6'],
  ['#22D3EE', '#6366F1'],
  ['#FB7185', '#FBBF24'],
  ['#A78BFA', '#F0ABFC'],
];
export function hashGradient(s: string): [string, string] {
  let h = 0;
  for (let i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) | 0;
  return palettes[Math.abs(h) % palettes.length];
}

export const radius = { sm: 10, md: 16, lg: 22, xl: 28, pill: 999 };
export const space = (n: number) => n * 4;

export const type = {
  hero: { fontSize: 34, fontWeight: '800' as const, letterSpacing: -1, color: colors.text },
  h1: { fontSize: 26, fontWeight: '800' as const, letterSpacing: -0.6, color: colors.text },
  h2: { fontSize: 20, fontWeight: '700' as const, letterSpacing: -0.3, color: colors.text },
  h3: { fontSize: 16, fontWeight: '700' as const, color: colors.text },
  body: { fontSize: 15, lineHeight: 22, color: colors.text },
  small: { fontSize: 13, color: colors.textDim },
  tiny: { fontSize: 11, fontWeight: '600' as const, letterSpacing: 0.6, color: colors.textMuted },
};

export interface StatusMeta {
  label: string;
  color: string;
  icon: IconName;
}

export const applicationStatus: Record<ApplicationStatus, StatusMeta> = {
  Draft: { label: 'Nháp', color: colors.textDim, icon: 'create-outline' },
  Submitted: { label: 'Đã nộp', color: colors.blue, icon: 'paper-plane-outline' },
  UnderReview: { label: 'Đang xét', color: colors.amber, icon: 'hourglass-outline' },
  Accepted: { label: 'Được nhận', color: colors.green, icon: 'checkmark-circle' },
  Rejected: { label: 'Từ chối', color: colors.red, icon: 'close-circle' },
  Withdrawn: { label: 'Đã rút', color: colors.textMuted, icon: 'return-up-back-outline' },
};

export const placementStatus: Record<PlacementStatus, StatusMeta> = {
  PendingConfirmation: { label: 'Chờ xác nhận', color: colors.amber, icon: 'mail-unread-outline' },
  InProgress: { label: 'Đang thực tập', color: colors.cyan, icon: 'rocket-outline' },
  AwaitingEvaluation: { label: 'Chờ đánh giá', color: colors.pink, icon: 'clipboard-outline' },
  Completed: { label: 'Hoàn tất', color: colors.green, icon: 'trophy-outline' },
  Cancelled: { label: 'Đã hủy', color: colors.red, icon: 'ban-outline' },
};

export const periodStatus: Record<PeriodStatus, StatusMeta> = {
  Draft: { label: 'Nháp', color: colors.textDim, icon: 'document-outline' },
  Open: { label: 'Đang mở', color: colors.green, icon: 'radio-button-on' },
  Closed: { label: 'Đã đóng', color: colors.amber, icon: 'lock-closed-outline' },
  Archived: { label: 'Lưu trữ', color: colors.textMuted, icon: 'archive-outline' },
};

export const opportunityStatus: Record<OpportunityStatus, StatusMeta> = {
  Draft: { label: 'Nháp', color: colors.textDim, icon: 'document-outline' },
  Published: { label: 'Đang tuyển', color: colors.green, icon: 'megaphone-outline' },
  Closed: { label: 'Đã đóng', color: colors.red, icon: 'lock-closed-outline' },
};

export const roleMeta: Record<UserRole, StatusMeta & { gradient: readonly [string, string] }> = {
  Student: { label: 'Sinh viên', color: colors.cyan, icon: 'school-outline', gradient: ['#22D3EE', '#6366F1'] },
  InternshipCoordinator: { label: 'Cán bộ điều phối', color: colors.primary, icon: 'briefcase-outline', gradient: ['#8B5CF6', '#F472B6'] },
  SystemAdministrator: { label: 'Quản trị viên', color: colors.amber, icon: 'shield-checkmark-outline', gradient: ['#FBBF24', '#FB7185'] },
  CompanySupervisor: { label: 'Người hướng dẫn', color: colors.green, icon: 'people-outline', gradient: ['#34D399', '#22D3EE'] },
};

export const fieldIcon = (field: string): IconName => {
  const f = field.toLowerCase();
  if (f.includes('mobile')) return 'phone-portrait-outline';
  if (f.includes('data')) return 'analytics-outline';
  if (f.includes('ai') || f.includes('ml')) return 'sparkles-outline';
  if (f.includes('design')) return 'color-palette-outline';
  if (f.includes('cloud') || f.includes('devops')) return 'cloud-outline';
  if (f.includes('security')) return 'shield-half-outline';
  if (f.includes('quality') || f.includes('qa')) return 'bug-outline';
  return 'code-slash-outline';
};
