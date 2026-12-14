import React, { useEffect, useState } from 'react';
import { Platform, StyleSheet, Text, TextInput, TextInputProps, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import Animated, {
  FadeInDown,
  FadeOut,
  interpolate,
  interpolateColor,
  useAnimatedStyle,
  useSharedValue,
  withSequence,
  withSpring,
  withTiming,
} from 'react-native-reanimated';
import { colors, IconName, radius } from '@/theme';

type Props = TextInputProps & {
  label: string;
  icon?: IconName;
  error?: string;
  hint?: string;
  secureToggle?: boolean;
};

/** Floating-label input with focus glow and a shake on error. */
export function Field({ label, icon, error, hint, secureToggle, value, multiline, style, ...rest }: Props) {
  const [focused, setFocused] = useState(false);
  const [hidden, setHidden] = useState(!!secureToggle);
  const f = useSharedValue(0);
  const up = useSharedValue(value ? 1 : 0);
  const shake = useSharedValue(0);

  useEffect(() => {
    f.value = withTiming(focused ? 1 : 0, { duration: 200 });
    up.value = withSpring(focused || !!value ? 1 : 0, { damping: 18, stiffness: 220 });
  }, [focused, value, f, up]);

  useEffect(() => {
    if (error) shake.value = withSequence(withTiming(-8, { duration: 50 }), withTiming(8, { duration: 50 }), withTiming(-5, { duration: 50 }), withTiming(0, { duration: 50 }));
  }, [error, shake]);

  const box = useAnimatedStyle(() => ({
    borderColor: error ? colors.red : interpolateColor(f.value, [0, 1], [colors.border, '#8B5CF6']),
    backgroundColor: interpolateColor(f.value, [0, 1], ['rgba(255,255,255,0.05)', 'rgba(139,92,246,0.10)']),
    transform: [{ translateX: shake.value }],
  }));
  const lbl = useAnimatedStyle(() => ({
    transform: [{ translateY: interpolate(up.value, [0, 1], [0, multiline ? -14 : -11]) }, { scale: interpolate(up.value, [0, 1], [1, 0.78]) }],
    color: error ? colors.red : interpolateColor(f.value, [0, 1], [colors.textMuted, '#C4B5FD']),
  }));

  return (
    <View style={style as object}>
      <Animated.View style={[styles.box, multiline && { minHeight: 120, alignItems: 'flex-start', paddingTop: 22 }, box]}>
        {icon && <Ionicons name={icon} size={19} color={focused ? '#C4B5FD' : colors.textMuted} style={{ marginRight: 10, marginTop: multiline ? 2 : 0 }} />}
        <View style={{ flex: 1, justifyContent: 'center' }}>
          <View pointerEvents="none" style={multiline ? styles.labelWrapTop : styles.labelWrap}>
            <Animated.Text style={[styles.label, { transformOrigin: 'left' } as object, lbl]} numberOfLines={1}>
              {label}
            </Animated.Text>
          </View>
          <TextInput

            value={value}
            multiline={multiline}
            placeholderTextColor={colors.textMuted}
            selectionColor="#A78BFA"
            secureTextEntry={hidden}
            accessibilityLabel={label}
            onFocus={(e) => {
              setFocused(true);
              rest.onFocus?.(e);
            }}
            onBlur={(e) => {
              setFocused(false);
              rest.onBlur?.(e);
            }}
            style={[styles.input, multiline && { minHeight: 90, textAlignVertical: 'top', paddingTop: 6 }, Platform.OS === 'web' && ({ outlineStyle: 'none' } as object)]}
            {...rest}
          />
        </View>
        {secureToggle && (
          <Ionicons
            name={hidden ? 'eye-outline' : 'eye-off-outline'}
            size={20}
            color={colors.textMuted}
            onPress={() => setHidden((h) => !h)}
            accessibilityLabel={hidden ? 'Hiện mật khẩu' : 'Ẩn mật khẩu'}
            style={{ padding: 4 }}
          />
        )}
      </Animated.View>
      {error ? (
        <Animated.View entering={FadeInDown.springify()} exiting={FadeOut} style={styles.msgRow}>
          <Ionicons name="alert-circle" size={14} color={colors.red} />
          <Text style={[styles.msg, { color: colors.red }]}>{error}</Text>
        </Animated.View>
      ) : hint ? (
        <Text style={[styles.msg, { marginLeft: 4, marginTop: 6 }]}>{hint}</Text>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  box: {
    flexDirection: 'row',
    alignItems: 'center',
    minHeight: 60,
    borderRadius: radius.md,
    borderWidth: 1.5,
    paddingHorizontal: 16,
  },
  labelWrap: { position: 'absolute', left: 0, right: 0, top: 0, bottom: 0, justifyContent: 'center' },
  labelWrapTop: { position: 'absolute', left: 0, right: 0, top: -2 },
  label: { fontSize: 15, fontWeight: '500' },
  input: { color: colors.text, fontSize: 16, paddingTop: 16, paddingBottom: 6, minHeight: 50 },
  msgRow: { flexDirection: 'row', alignItems: 'center', gap: 6, marginTop: 6, marginLeft: 4 },
  msg: { fontSize: 12.5, color: colors.textMuted },
});
