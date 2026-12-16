import { useState, type FormEvent } from 'react';
import { BookOpen, GraduationCap, Pencil, Plus, Search } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type StudentProfileResponse } from '@/api/types';
import { useAsync } from '@/lib/data';
import { Avatar, Button, Card, Drawer, EmptyState, ErrorState, Input, PageHeader, Pill, Select, SkeletonRows } from '@/components/ui';
import { useOverlay } from '@/components/overlay';

export default function Students() {
  const [keyword, setKeyword] = useState('');
  const [programId, setProgramId] = useState('');
  const [progOpen, setProgOpen] = useState(false);
  const [editingStudent, setEditingStudent] = useState<StudentProfileResponse | null>(null);

  const programsQ = useAsync(() => api.programs.list(), []);
  const studentsQ = useAsync(
    () => api.students.list({ keyword: keyword || undefined, trainingProgramId: programId || undefined, pageSize: 100 }),
    [keyword, programId],
  );

  const programs = programsQ.data ?? [];
  const students = studentsQ.data?.items ?? [];

  return (
    <>
      <PageHeader
        eyebrow="Hồ sơ S20"
        title="Sinh viên & Chương trình đào tạo"
        subtitle="Quản lý mã sinh viên, liên kết tài khoản với chương trình đào tạo và danh mục chương trình."
        actions={
          <Button variant="primary" icon={Plus} onClick={() => setProgOpen(true)}>
            Thêm chương trình đào tạo
          </Button>
        }
      />

      <Card className="pad" style={{ marginBottom: 20 }}>
        <div className="row wrap gap-12" style={{ marginBottom: 14 }}>
          <span className="small dim" style={{ fontWeight: 700 }}>
            Chương trình đào tạo ({programs.length}):
          </span>
          {programs.map((p) => (
            <Pill key={p.id} color="#18181B" icon={BookOpen}>
              {p.code} — {p.name}
            </Pill>
          ))}
        </div>

        <div className="row wrap gap-16">
          <div className="input-wrap grow" style={{ minWidth: 240 }}>
            <Search size={17} aria-hidden />
            <input
              className="input"
              placeholder="Tìm theo mã sinh viên, họ tên hoặc email…"
              value={keyword}
              onChange={(e) => setKeyword(e.target.value)}
            />
          </div>
          <div style={{ minWidth: 240 }}>
            <Select label="Lọc theo chương trình" value={programId} onChange={(e) => setProgramId(e.target.value)}>
              <option value="">Tất cả chương trình</option>
              {programs.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.code} — {p.name}
                </option>
              ))}
            </Select>
          </div>
        </div>
      </Card>

      <Card>
        {studentsQ.error ? (
          <ErrorState error={studentsQ.error} onRetry={studentsQ.reload} />
        ) : !studentsQ.data ? (
          <SkeletonRows rows={6} />
        ) : students.length === 0 ? (
          <EmptyState icon={GraduationCap} title="Không có sinh viên phù hợp" text="Thử đổi từ khóa hoặc chọn lại chương trình đào tạo." />
        ) : (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>Mã SV</th>
                  <th>Sinh viên</th>
                  <th>Chương trình đào tạo</th>
                  <th>Trạng thái</th>
                  <th style={{ textAlign: 'right' }}>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {students.map((s) => (
                  <tr key={s.id}>
                    <td>
                      <Pill color="#18181B">{s.studentCode || 'Chưa cấp'}</Pill>
                    </td>
                    <td>
                      <div className="row gap-10">
                        <Avatar name={s.fullName} size={34} />
                        <div>
                          <div style={{ fontWeight: 700 }}>{s.fullName}</div>
                          <div className="small dim">{s.email}</div>
                        </div>
                      </div>
                    </td>
                    <td>{s.trainingProgramCode ? `${s.trainingProgramCode} — ${s.trainingProgramName}` : <span className="dim">Chưa gán</span>}</td>
                    <td>
                      <Pill color={s.isActive ? '#059669' : '#E11D48'}>{s.isActive ? 'Hoạt động' : 'Đã khóa'}</Pill>
                    </td>
                    <td style={{ textAlign: 'right' }}>
                      <Button size="sm" variant="ghost" icon={Pencil} onClick={() => setEditingStudent(s)}>
                        Cập nhật hồ sơ
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>

      <ProgramDrawer open={progOpen} onClose={() => setProgOpen(false)} onSaved={programsQ.reload} />
      <StudentProfileDrawer
        student={editingStudent}
        programs={programs}
        onClose={() => setEditingStudent(null)}
        onSaved={studentsQ.reload}
      />
    </>
  );
}

function ProgramDrawer({ open, onClose, onSaved }: { open: boolean; onClose: () => void; onSaved: () => void }) {
  const { toast } = useOverlay();
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [faculty, setFaculty] = useState('Công nghệ thông tin');
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState<string | null>(null);

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setErr(null);
    setBusy(true);
    try {
      await api.programs.create({ code: code.trim(), name: name.trim(), faculty: faculty.trim() });
      toast('success', 'Đã tạo chương trình đào tạo');
      setCode('');
      setName('');
      onSaved();
      onClose();
    } catch (ex) {
      setErr(ex instanceof ApiError ? ex.message : 'Không thể tạo chương trình đào tạo.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <Drawer open={open} onClose={onClose} title="Thêm chương trình đào tạo">
      <form className="col gap-16" onSubmit={submit}>
        {err && <div className="banner banner--err">{err}</div>}
        <Input label="Mã chương trình" value={code} onChange={(e) => setCode(e.target.value)} placeholder="VD: SE, IS, AI, CS" required />
        <Input label="Tên chương trình" value={name} onChange={(e) => setName(e.target.value)} placeholder="VD: Kỹ thuật phần mềm" required />
        <Input label="Khoa / Viện" value={faculty} onChange={(e) => setFaculty(e.target.value)} />
        <div className="row end gap-12">
          <Button type="button" variant="ghost" onClick={onClose}>
            Hủy
          </Button>
          <Button type="submit" variant="primary" loading={busy}>
            Tạo mới
          </Button>
        </div>
      </form>
    </Drawer>
  );
}

function StudentProfileDrawer({
  student,
  programs,
  onClose,
  onSaved,
}: {
  student: StudentProfileResponse | null;
  programs: { id: string; code: string; name: string }[];
  onClose: () => void;
  onSaved: () => void;
}) {
  const { toast } = useOverlay();
  const [studentCode, setStudentCode] = useState(student?.studentCode ?? '');
  const [programId, setProgramId] = useState(student?.trainingProgramId ?? '');
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState<string | null>(null);

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    if (!student) return;
    setErr(null);
    setBusy(true);
    try {
      await api.students.updateProfile(student.id, {
        studentCode: studentCode.trim() || null,
        trainingProgramId: programId || null,
      });
      toast('success', 'Đã cập nhật hồ sơ sinh viên');
      onSaved();
      onClose();
    } catch (ex) {
      setErr(ex instanceof ApiError ? ex.message : 'Không thể cập nhật hồ sơ.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <Drawer open={Boolean(student)} onClose={onClose} title={`Hồ sơ: ${student?.fullName ?? ''}`}>
      <form className="col gap-16" onSubmit={submit}>
        {err && <div className="banner banner--err">{err}</div>}
        <Input
          label="Mã sinh viên"
          value={studentCode}
          onChange={(e) => setStudentCode(e.target.value)}
          placeholder="VD: SV2024001"
        />
        <Select label="Chương trình đào tạo" value={programId} onChange={(e) => setProgramId(e.target.value)}>
          <option value="">— Chưa gán —</option>
          {programs.map((p) => (
            <option key={p.id} value={p.id}>
              {p.code} — {p.name}
            </option>
          ))}
        </Select>
        <div className="row end gap-12">
          <Button type="button" variant="ghost" onClick={onClose}>
            Hủy
          </Button>
          <Button type="submit" variant="primary" loading={busy}>
            Lưu hồ sơ
          </Button>
        </div>
      </form>
    </Drawer>
  );
}
