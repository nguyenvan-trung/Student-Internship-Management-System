import React from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { router } from 'expo-router';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import type { ApplicationResponse, OpportunityResponse, PlacementResponse } from '@/api/types';
import { applicationStatus, colors, fieldIcon, hashGradient, opportunityStatus, placementStatus, type } from '@/theme';
import { fmtDate, relative, shortId } from '@/lib/format';
import { Badge, Bar, Glass, PressableScale } from './primitives';

export function CompanyMark({ name, field, size = 48 }: { name: string; field: string; size?: number }) {
  const g = hashGradient(name);
  return (
    <LinearGradient colors={g} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={{ width: size, height: size, borderRadius: size * 0.3, alignItems: 'center', justifyContent: 'center' }}>
      <Ionicons name={fieldIcon(field)} size={size * 0.48} color="#fff" />
    </LinearGradient>
  );
}

export function OpportunityCard({ o, showStatus, index = 0 }: { o: OpportunityResponse; showStatus?: boolean; index?: number }) {
  const fill = o.quota ? o.acceptedCount / o.quota : 0;
  const hot = o.remainingSlots === 1 && o.status === 'Published';
  return (
    <PressableScale onPress={() => router.push(`/opportunity/${o.id}`)} accessibilityRole="button" accessibilityLabel={`${o.title}, ${o.organization}`}>
      <Glass style={styles.card}>
        <View style={styles.row}>
          <CompanyMark name={o.organization} field={o.field} />
          <View style={{ flex: 1, marginLeft: 14 }}>
            <Text style={type.h3} numberOfLines={2}>
              {o.title}
            </Text>
            <Text style={[type.small, { marginTop: 3 }]}>{o.organization}</Text>
          </View>
        </View>
        <View style={[styles.row, { marginTop: 14, gap: 8, flexWrap: 'wrap' }]}>
          <Tag icon="location-outline" text={o.location} />
          <Tag icon="pricetag-outline" text={o.field} />
          {showStatus && <Badge meta={opportunityStatus[o.status]} size="sm" />}
          {hot && <Tag icon="flame" text="Sắp hết chỉ tiêu" color={colors.pink} />}
        </View>
        <View style={{ marginTop: 14 }}>
          <View style={[styles.row, { justifyContent: 'space-between', marginBottom: 6 }]}>
            <Text style={type.small}>
              Đã nhận {o.acceptedCount}/{o.quota}
            </Text>
            <Text style={{ color: o.remainingSlots > 0 ? colors.green : colors.red, fontWeight: '700', fontSize: 13 }}>
              {o.remainingSlots > 0 ? `Còn ${o.remainingSlots} chỗ` : 'Hết chỉ tiêu'}
            </Text>
          </View>
          <Bar progress={fill} delay={index * 80} colors={fill >= 1 ? ['#FB7185', '#E11D48'] : ['#8B5CF6', '#22D3EE']} />
        </View>
      </Glass>
    </PressableScale>
  );
}

export function Tag({ icon, text, color = colors.textDim }: { icon: React.ComponentProps<typeof Ionicons>['name']; text: string; color?: string }) {
  return (
    <View style={[styles.tag, color !== colors.textDim && { backgroundColor: color + '1f', borderColor: color + '55' }]}>
      <Ionicons name={icon} size={12} color={color} />
      <Text style={{ color, fontSize: 12, fontWeight: '600', marginLeft: 4 }}>{text}</Text>
    </View>
  );
}

export function ApplicationCard({ a, opp, showStudent }: { a: ApplicationResponse; opp?: OpportunityResponse; showStudent?: boolean }) {
  const meta = applicationStatus[a.status];
  return (
    <PressableScale onPress={() => router.push(`/application/${a.id}`)} accessibilityRole="button">
      <Glass style={styles.card}>
        <View style={[styles.accent, { backgroundColor: meta.color }]} />
        <View style={styles.row}>
          {opp ? <CompanyMark name={opp.organization} field={opp.field} size={42} /> : <View style={{ width: 42 }} />}
          <View style={{ flex: 1, marginLeft: 12 }}>
            <Text style={type.h3} numberOfLines={1}>
              {opp?.title ?? 'Vị trí thực tập'}
            </Text>
            <Text style={[type.small, { marginTop: 2 }]} numberOfLines={1}>
              {showStudent ? `Sinh viên #${shortId(a.studentId)} · ` : ''}
              {opp?.organization ?? ''}
            </Text>
          </View>
          <Ionicons name="chevron-forward" size={18} color={colors.textMuted} />
        </View>
        <View style={[styles.row, { marginTop: 14, justifyContent: 'space-between' }]}>
          <Badge meta={meta} />
          <Text style={type.small}>{a.submittedAtUtc ? `Nộp ${relative(a.submittedAtUtc)}` : `Tạo ${fmtDate(a.createdAtUtc)}`}</Text>
        </View>
      </Glass>
    </PressableScale>
  );
}

export function PlacementCard({ p, opp, showStudent }: { p: PlacementResponse; opp?: OpportunityResponse; showStudent?: boolean }) {
  const meta = placementStatus[p.status];
  return (
    <PressableScale onPress={() => router.push(`/placement/${p.id}`)} accessibilityRole="button">
      <Glass style={styles.card}>
        <View style={[styles.accent, { backgroundColor: meta.color }]} />
        <View style={styles.row}>
          {opp ? <CompanyMark name={opp.organization} field={opp.field} size={42} /> : <View style={{ width: 42 }} />}
          <View style={{ flex: 1, marginLeft: 12 }}>
            <Text style={type.h3} numberOfLines={1}>
              {opp?.organization ?? 'Đơn vị thực tập'}
            </Text>
            <Text style={[type.small, { marginTop: 2 }]} numberOfLines={1}>
              {showStudent ? `SV #${shortId(p.studentId)} · ` : ''}
              {opp?.title ?? ''}
            </Text>
          </View>
          <Ionicons name="chevron-forward" size={18} color={colors.textMuted} />
        </View>
        <View style={[styles.row, { marginTop: 14, justifyContent: 'space-between' }]}>
          <Badge meta={meta} />
          <Text style={type.small} numberOfLines={1}>
            {p.supervisorName ? `👤 ${p.supervisorName}` : 'Chưa có người hướng dẫn'}
          </Text>
        </View>
      </Glass>
    </PressableScale>
  );
}

const styles = StyleSheet.create({
  card: { padding: 16 },
  row: { flexDirection: 'row', alignItems: 'center' },
  tag: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 9,
    paddingVertical: 4,
    borderRadius: 999,
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.border,
  },
  accent: { position: 'absolute', left: 0, top: 16, bottom: 16, width: 3, borderTopRightRadius: 3, borderBottomRightRadius: 3 },
});
