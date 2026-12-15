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

export const auditAction: Record<string, { label: string; color: string; icon: LucideIcon }> = {
  Created: { label: 'Tạo mới', color: colors.blue, icon: FilePlus2 },
  Updated: { label: 'Cập nhật', color: colors.textDim, icon: NotebookPen },
  Submitted: { label: 'Nộp hồ sơ', color: colors.blue, icon: FileText },
  Withdrawn: { label: 'Rút hồ sơ', color: colors.textMuted, icon: FileText },
  StartedReview: { label: 'Bắt đầu xét', color: colors.amber, icon: Hourglass },
  Accepted: { label: 'Duyệt nhận', color: colors.green, icon: CheckCircle2 },
  Rejected: { label: 'Từ chối', color: colors.red, icon: UserX },
  Published: { label: 'Đăng tuyển', color: colors.green, icon: Briefcase },
  Opened: { label: 'Mở kỳ', color: colors.green, icon: CalendarClock },
  Closed: { label: 'Đóng', color: colors.amber, icon: CalendarClock },
  Archived: { label: 'Lưu trữ', color: colors.textMuted, icon: CalendarClock },
  DeadlineExtended: { label: 'Gia hạn', color: colors.cyan, icon: CalendarClock },
  Confirmed: { label: 'Xác nhận', color: colors.cyan, icon: Rocket },
  Cancelled: { label: 'Hủy', color: colors.red, icon: UserX },
  Completed: { label: 'Hoàn tất', color: colors.green, icon: Trophy },
  Saved: { label: 'Lưu đánh giá', color: colors.pink, icon: ClipboardCheck },
  AwaitingEvaluation: { label: 'Chuyển đánh giá', color: colors.pink, icon: ClipboardCheck },
  SupervisorAssigned: { label: 'Phân công hướng dẫn', color: colors.primary, icon: UserCheck },
  Activated: { label: 'Mở khóa', color: colors.green, icon: UserCheck },
  Locked: { label: 'Khóa', color: colors.red, icon: UserX },
};

export const entityLabel: Record<string, string> = {
  InternshipPeriod: 'Kỳ thực tập',
  InternshipOpportunity: 'Vị trí',
  Opportunity: 'Vị trí',
  Application: 'Hồ sơ',
  InternshipApplication: 'Hồ sơ',
  Placement: 'Đợt thực tập',
  InternshipPlacement: 'Đợt thực tập',
  User: 'Tài khoản',
  Evaluation: 'Đánh giá',
  ProgressEntry: 'Nhật ký',
};

export function auditMeta(action: string) {
  return auditAction[action] ?? { label: action, color: colors.textDim, icon: ScrollText };
}

