import { useState } from 'react';
import { useNavigate } from 'react-router';
import { AlertTriangle, BarChart3, Building2, CheckCircle2, Download, ExternalLink, Filter, Trophy, Users } from 'lucide-react';
import { api } from '@/api/endpoints';
import { ApiError, type EvaluationGroupSummary } from '@/api/types';
import { useAsync } from '@/lib/data';
import { fmtDate, fmtDateTime } from '@/lib/format';
import { Button, Card, EmptyState, ErrorState, Input, PageHeader, Pill, SectionTitle, Select, SkeletonRows } from '@/components/ui';
import { BarList, Donut } from '@/components/charts';
import { useOverlay } from '@/components/overlay';

export default function Reports() {
  const nav = useNavigate();
  const { toast } = useOverlay();

  const [periodId, setPeriodId] = useState('');
  const [companyId, setCompanyId] = useState('');
  const [programId, setProgramId] = useState('');
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');
  const [exporting, setExporting] = useState<string | null>(null);

  const periodsQ = useAsync(() => api.periods.list(), []);
  const companiesQ = useAsync(() => api.companies.list(), []);
  const programsQ = useAsync(() => api.programs.list(), []);

  const filter = {
    periodId: periodId || undefined,
    companyId: companyId || undefined,
    trainingProgramId: programId || undefined,
    fromUtc: fromDate ? new Date(`${fromDate}T00:00:00Z`).toISOString() : undefined,
    toUtc: toDate ? new Date(`${toDate}T23:59:59Z`).toISOString() : undefined,
  };

  const reportQ = useAsync(
    () => api.reports.dashboard(filter),
    [periodId, companyId, programId, fromDate, toDate],
  );

  const doExport = async (fmt: 'csv' | 'json' | 'xml') => {
    setExporting(fmt);
    try {
      const { blob, filename } = await api.reports.exportFile(fmt, filter);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = filename;
      a.click();
      URL.revokeObjectURL(url);
      toast('success', `Đã xuất báo cáo ${fmt.toUpperCase()}`, filename);
    } catch (ex) {
      toast('error', ex instanceof ApiError ? ex.message : 'Không thể xuất báo cáo.');
    } finally {
      setExporting(null);
    }
  };

  const r = reportQ.data;

  return (
    <>
      <PageHeader
        eyebrow="Báo cáo SSI-04 · S05–S10"
        title="Báo cáo & Tổng hợp Dashboard"
        subtitle="Tổng hợp toàn bộ dữ liệu theo bộ lọc (không giới hạn 1 trang), tỷ lệ có nơi thực tập/hoàn thành, điểm TB theo nhóm và nhật ký muộn."
        actions={
          <div className="row gap-8 wrap">
            <Button size="sm" variant="ghost" icon={Download} loading={exporting === 'csv'} onClick={() => doExport('csv')}>
              Xuất CSV
            </Button>
            <Button size="sm" variant="ghost" icon={Download} loading={exporting === 'json'} onClick={() => doExport('json')}>
              Xuất JSON
            </Button>
            <Button size="sm" variant="ghost" icon={Download} loading={exporting === 'xml'} onClick={() => doExport('xml')}>
              Xuất XML
            </Button>
          </div>
        }
      />

      <Card className="pad" style={{ marginBottom: 20 }}>
        <SectionTitle title="Bộ lọc báo cáo (S09)" icon={Filter} />
        <div className="grid grid-3" style={{ gap: 14 }}>
          <Select label="Kỳ thực tập" value={periodId} onChange={(e) => setPeriodId(e.target.value)}>
            <option value="">Tất cả các kỳ</option>
            {(periodsQ.data ?? []).map((p) => (
              <option key={p.id} value={p.id}>
                {p.name}
              </option>
            ))}
          </Select>

          <Select label="Doanh nghiệp" value={companyId} onChange={(e) => setCompanyId(e.target.value)}>
            <option value="">Tất cả doanh nghiệp</option>
            {(companiesQ.data ?? []).map((c) => (
              <option key={c.id} value={c.id}>
                {c.code} — {c.name}
              </option>
            ))}
          </Select>

          <Select label="Chương trình đào tạo" value={programId} onChange={(e) => setProgramId(e.target.value)}>
            <option value="">Tất cả chương trình</option>
            {(programsQ.data ?? []).map((p) => (
              <option key={p.id} value={p.id}>
                {p.code} — {p.name}
              </option>
            ))}
          </Select>

          <Input label="Từ ngày" type="date" value={fromDate} onChange={(e) => setFromDate(e.target.value)} />
          <Input label="Đến ngày" type="date" value={toDate} onChange={(e) => setToDate(e.target.value)} />
          <div className="row end" style={{ alignItems: 'flex-end' }}>
            <Button
              variant="ghost"
              onClick={() => {
                setPeriodId('');
                setCompanyId('');
                setProgramId('');
                setFromDate('');
                setToDate('');
              }}
            >
              Xóa bộ lọc
            </Button>
          </div>
        </div>
      </Card>

      {reportQ.error ? (
        <Card className="pad">
          <ErrorState error={reportQ.error} onRetry={reportQ.reload} />
        </Card>
      ) : !r ? (
        <Card className="pad">
          <SkeletonRows rows={6} />
        </Card>
      ) : (
        <div className="col gap-20">
          {/* S06: KPIs & Rates with Numerator/Denominator & Zero-Denominator handling */}
          <div className="grid grid-4" style={{ gap: 16 }}>
            <KpiBox
              icon={Users}
              title="Tỷ lệ có nơi thực tập (S06)"
              value={r.placementRate.isDenominatorZero ? '0% (Mẫu số = 0)' : `${r.placementRate.percentage}%`}
              sub={`Tử số: ${r.placementRate.numerator} SV / Mẫu số: ${r.placementRate.denominator} SV`}
            />
            <KpiBox
              icon={CheckCircle2}
              title="Tỷ lệ hoàn thành (S06)"
              value={r.completionRate.isDenominatorZero ? '0% (Mẫu số = 0)' : `${r.completionRate.percentage}%`}
              sub={`Hoàn tất: ${r.completionRate.numerator} / Tổng đợt: ${r.completionRate.denominator}`}
            />
            <KpiBox
              icon={Trophy}
              title="Điểm TB đánh giá (S07)"
              value={r.totalEvaluations === 0 ? 'Chưa có' : `${r.averageTotalScore.toFixed(2)} / 10`}
              sub={`${r.totalEvaluations} phiếu · Đạt: ${r.passCount} · Không đạt: ${r.failCount}`}
            />
            <KpiBox
              icon={Building2}
              title="Doanh nghiệp & Nhật ký muộn (S08)"
              value={`${r.participatingCompanyCount} DN`}
              sub={`${r.totalPlacements} đợt thực tập · ${r.lateProgressEntryCount} nhật ký muộn`}
            />
          </div>

          {/* Two Chart Types (Donut + Horizontal Bar) required by SSI-04 Report Specification */}
          <div className="grid grid-2" style={{ gap: 20 }}>
            <Card className="pad">
              <SectionTitle title="Biểu đồ 1: Phân bổ trạng thái đợt thực tập (Donut)" icon={BarChart3} />
              <Donut
                label="Phân bổ trạng thái đợt thực tập"
                data={[
                  { label: 'Hoàn tất', value: r.completedPlacements, color: '#059669' },
                  { label: 'Đang thực tập / Chờ đánh giá', value: r.activePlacements, color: '#0891B2' },
                  {
                    label: 'Chờ xác nhận',
                    value: Math.max(0, r.totalPlacements - r.completedPlacements - r.activePlacements - r.cancelledPlacements),
                    color: '#D97706',
                  },
                  { label: 'Đã hủy', value: r.cancelledPlacements, color: '#E11D48' },
                ]}
                center={
                  <div>
                    <div style={{ fontSize: 26, fontWeight: 800 }}>{r.totalPlacements}</div>
                    <div className="small dim">Đợt thực tập</div>
                  </div>
                }
              />
            </Card>

            <Card className="pad">
              <SectionTitle title="Biểu đồ 2: Lượt thực tập theo doanh nghiệp (Bar Chart)" icon={Building2} />
              {r.placementsByCompany.length === 0 ? (
                <div className="small dim">Chưa có dữ liệu doanh nghiệp trong bộ lọc.</div>
              ) : (
                <BarList
                  label="Số lượt thực tập theo doanh nghiệp"
                  data={r.placementsByCompany.map((c, idx) => ({
                    label: `${c.companyName} (${c.companyCode})`,
                    value: c.placementCount,
                    color: idx % 2 === 0 ? '#18181B' : '#0891B2',
                    icon: Building2,
                  }))}
                />
              )}
            </Card>
          </div>

          {/* S07: Score comparison tables */}
          <div className="grid grid-2" style={{ gap: 20 }}>
            <EvalGroupCard title="So sánh điểm theo Doanh nghiệp (S07)" rows={r.evaluationsByCompany} />
            <EvalGroupCard title="So sánh điểm theo Nguồn đánh giá / Chương trình (S07)" rows={[...r.evaluationsByEvaluatorRole, ...r.evaluationsByProgram]} />
          </div>

          {/* S08: Participating Companies */}
          <Card className="pad">
            <SectionTitle title={`Doanh nghiệp tham gia (${r.participatingCompanyCount})`} icon={Building2} />
            {r.placementsByCompany.length === 0 ? (
              <EmptyState icon={Building2} title="Chưa có doanh nghiệp nào trong bộ lọc" text="Thử mở rộng khoảng ngày hoặc bỏ bớt bộ lọc." />
            ) : (
              <div className="table-wrap">
                <table className="table">
                  <thead>
                    <tr>
                      <th>Mã DN</th>
                      <th>Doanh nghiệp</th>
                      <th>Sức chứa</th>
                      <th>Tổng lượt thực tập</th>
                      <th>Đang thực tập</th>
                      <th>Đã hoàn thành</th>
                    </tr>
                  </thead>
                  <tbody>
                    {r.placementsByCompany.map((c) => (
                      <tr key={c.companyCode + c.companyName}>
                        <td>
                          <Pill color="#18181B">{c.companyCode}</Pill>
                        </td>
                        <td style={{ fontWeight: 700 }}>{c.companyName}</td>
                        <td>{c.capacity}</td>
                        <td>{c.placementCount}</td>
                        <td>{c.activePlacementCount}</td>
                        <td>{c.completedPlacementCount}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </Card>

          {/* S08 & S09: Late Progress Entries with drill-down link */}
          <Card className="pad">
            <SectionTitle title={`Nhật ký tiến độ nộp sau hạn (${r.lateProgressEntryCount})`} icon={AlertTriangle} />
            {r.lateProgressEntries.length === 0 ? (
              <EmptyState icon={CheckCircle2} title="Không có nhật ký nộp muộn" text="Tất cả nhật ký trong bộ lọc đều nộp đúng hạn." />
            ) : (
              <div className="table-wrap">
                <table className="table">
                  <thead>
                    <tr>
                      <th>Sinh viên</th>
                      <th>Tuần</th>
                      <th>Ngày ghi</th>
                      <th>Hạn nộp</th>
                      <th>Thời điểm nộp</th>
                      <th style={{ textAlign: 'right' }}>Chi tiết</th>
                    </tr>
                  </thead>
                  <tbody>
                    {r.lateProgressEntries.map((e) => (
                      <tr key={e.entryId}>
                        <td>
                          <strong>{e.studentName}</strong> {e.studentCode && <span className="small dim">({e.studentCode})</span>}
                        </td>
                        <td>{e.weekNumber ? `Tuần ${e.weekNumber}` : '—'}</td>
                        <td>{fmtDate(e.entryDate)}</td>
                        <td>{e.dueDateUtc ? fmtDateTime(e.dueDateUtc) : '—'}</td>
                        <td>
                          <Pill color="#E11D48">{fmtDateTime(e.submittedAtUtc)}</Pill>
                        </td>
                        <td style={{ textAlign: 'right' }}>
                          <Button size="sm" variant="ghost" icon={ExternalLink} onClick={() => nav(`/placements/${e.placementId}`)}>
                            Mở đợt
                          </Button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </Card>
        </div>
      )}
    </>
  );
}

function KpiBox({ icon: Icon, title, value, sub }: { icon: typeof Users; title: string; value: string; sub: string }) {
  return (
    <Card className="pad">
      <div className="row between" style={{ marginBottom: 8 }}>
        <span className="small dim" style={{ fontWeight: 600 }}>
          {title}
        </span>
        <Icon size={17} />
      </div>
      <div style={{ fontSize: 22, fontWeight: 800, marginBottom: 4 }}>{value}</div>
      <div className="small dim">{sub}</div>
    </Card>
  );
}

function EvalGroupCard({ title, rows }: { title: string; rows: EvaluationGroupSummary[] }) {
  return (
    <Card className="pad">
      <SectionTitle title={title} icon={BarChart3} />
      {rows.length === 0 ? (
        <div className="small dim">Chưa có phiếu đánh giá nào trong bộ lọc.</div>
      ) : (
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Nhóm</th>
                <th>Số phiếu</th>
                <th>Điểm TB</th>
                <th>Đạt / Không đạt</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((g, idx) => (
                <tr key={`${g.groupKey}-${idx}`}>
                  <td style={{ fontWeight: 600 }}>{g.groupName}</td>
                  <td>{g.evaluationCount}</td>
                  <td>
                    <Pill color="#18181B">{g.averageTotalScore.toFixed(2)}</Pill>
                  </td>
                  <td>
                    {g.passCount} / {g.failCount}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </Card>
  );
}
