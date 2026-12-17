import {
  Briefcase,
  CalendarClock,
  CheckCircle2,
  ClipboardCheck,
  FilePlus2,
  FileText,
  Hourglass,
  NotebookPen,
  Rocket,
  ScrollText,
  Trophy,
  UserCheck,
  UserX,
  type LucideIcon,
} from 'lucide-react';
import { colors } from './theme';
import { t } from '@/lib/i18n';

export const auditAction: Record<string, { label: string; color: string; icon: LucideIcon }> = {
  Created: { get label() { return t('Tạo mới'); }, color: colors.blue, icon: FilePlus2 },
  Updated: { get label() { return t('Cập nhật'); }, color: colors.textDim, icon: NotebookPen },
  Submitted: { get label() { return t('Nộp hồ sơ'); }, color: colors.blue, icon: FileText },
  Withdrawn: { get label() { return t('Rút hồ sơ'); }, color: colors.textMuted, icon: FileText },
  StartedReview: { get label() { return t('Bắt đầu xét'); }, color: colors.amber, icon: Hourglass },
  Accepted: { get label() { return t('Duyệt nhận'); }, color: colors.green, icon: CheckCircle2 },
  Rejected: { get label() { return t('Từ chối'); }, color: colors.red, icon: UserX },
  Published: { get label() { return t('Đăng tuyển'); }, color: colors.green, icon: Briefcase },
  Opened: { get label() { return t('Mở kỳ'); }, color: colors.green, icon: CalendarClock },
  Closed: { get label() { return t('Đóng'); }, color: colors.amber, icon: CalendarClock },
  Archived: { get label() { return t('Lưu trữ'); }, color: colors.textMuted, icon: CalendarClock },
  DeadlineExtended: { get label() { return t('Gia hạn'); }, color: colors.cyan, icon: CalendarClock },
  Confirmed: { get label() { return t('Xác nhận'); }, color: colors.cyan, icon: Rocket },
  Cancelled: { get label() { return t('Hủy'); }, color: colors.red, icon: UserX },
  Completed: { get label() { return t('Hoàn tất'); }, color: colors.green, icon: Trophy },
  Saved: { get label() { return t('Lưu đánh giá'); }, color: colors.pink, icon: ClipboardCheck },
  AwaitingEvaluation: { get label() { return t('Chuyển đánh giá'); }, color: colors.pink, icon: ClipboardCheck },
  SupervisorAssigned: { get label() { return t('Phân công hướng dẫn'); }, color: colors.primary, icon: UserCheck },
  Activated: { get label() { return t('Mở khóa'); }, color: colors.green, icon: UserCheck },
  Locked: { get label() { return t('Khóa'); }, color: colors.red, icon: UserX },
};

export const entityLabel: Record<string, string> = {
  get InternshipPeriod() { return t('Kỳ thực tập'); },
  get InternshipOpportunity() { return t('Vị trí'); },
  get Opportunity() { return t('Vị trí'); },
  get Application() { return t('Hồ sơ'); },
  get InternshipApplication() { return t('Hồ sơ'); },
  get Placement() { return t('Đợt thực tập'); },
  get InternshipPlacement() { return t('Đợt thực tập'); },
  get User() { return t('Tài khoản'); },
  get Evaluation() { return t('Đánh giá'); },
  get ProgressEntry() { return t('Nhật ký'); },
};

export function auditMeta(action: string) {
  return auditAction[action] ?? { label: action, color: colors.textDim, icon: ScrollText };
}

