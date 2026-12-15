import React, { useEffect, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import Animated, { FadeInDown, FadeOutUp } from 'react-native-reanimated';
import { countdown } from '@/lib/format';
import { colors } from '@/theme';

function Unit({ value, label }: { value: number; label: string }) {
  const v = String(value).padStart(2, '0');
  return (
    <View style={styles.unit}>
      <View style={styles.digitBox}>
        {/* Each new value slides in from above, the old one slides out: a mini split-flap */}
        <Animated.Text key={v} entering={FadeInDown.duration(280)} exiting={FadeOutUp.duration(200)} style={styles.digit}>
          {v}
        </Animated.Text>
      </View>
      <Text style={styles.label}>{label}</Text>
    </View>
  );
}

export function Countdown({ to }: { to: string }) {
  const [c, setC] = useState(() => countdown(to));
  useEffect(() => {
    const t = setInterval(() => setC(countdown(to)), 1000);
    return () => clearInterval(t);
  }, [to]);
  if (c.done) return <Text style={{ color: colors.red, fontWeight: '700' }}>Đã hết hạn nộp hồ sơ</Text>;
  return (
    <View style={{ flexDirection: 'row', gap: 8 }} accessibilityLabel={`Còn ${c.days} ngày ${c.hours} giờ ${c.minutes} phút`}>
      <Unit value={c.days} label="ngày" />
      <Unit value={c.hours} label="giờ" />
      <Unit value={c.minutes} label="phút" />
      <Unit value={c.seconds} label="giây" />
    </View>
  );
}

const styles = StyleSheet.create({
  unit: { alignItems: 'center' },
  digitBox: {
    width: 54,
    height: 56,
    borderRadius: 14,
    backgroundColor: 'rgba(255,255,255,0.08)',
    borderWidth: 1,
    borderColor: colors.border,
    alignItems: 'center',
    justifyContent: 'center',
    overflow: 'hidden',
  },
  digit: { position: 'absolute', color: colors.text, fontSize: 26, fontWeight: '800', fontVariant: ['tabular-nums'] },
  label: { color: colors.textMuted, fontSize: 11, marginTop: 6, fontWeight: '600' },
});
