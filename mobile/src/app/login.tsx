import React, { useEffect, useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, StyleSheet, Text, View } from 'react-native';
import { router } from 'expo-router';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { LinearGradient } from 'expo-linear-gradient';
import { Ionicons } from '@expo/vector-icons';
import Animated, {
  Easing,
  FadeIn,
  FadeInDown,
  FadeInUp,
  LinearTransition,
  useAnimatedStyle,
  useSharedValue,
  withRepeat,
  withSequence,
  withSpring,
  withTiming,
  ZoomIn,
} from 'react-native-reanimated';
import { useAuth } from '@/store/auth';
import { demoAccounts } from '@/api/mock';
import { ApiError } from '@/api/types';
import { Field } from '@/components/Field';
import { Glass, GradientButton, PressableScale } from '@/components/primitives';
import { colors, radius, roleMeta, type } from '@/theme';
import { haptic } from '@/lib/platform';

function Logo() {
  const spin = useSharedValue(0);
  const float = useSharedValue(0);
  useEffect(() => {
    spin.value = withRepeat(withTiming(1, { duration: 6000, easing: Easing.linear }), -1);
    float.value = withRepeat(withTiming(1, { duration: 2200, easing: Easing.inOut(Easing.sin) }), -1, true);
  }, [spin, float]);
  const ring = useAnimatedStyle(() => ({ transform: [{ rotate: `${spin.value * 360}deg` }] }));
  const lift = useAnimatedStyle(() => ({ transform: [{ translateY: -6 * float.value }] }));
  return (
    <Animated.View entering={ZoomIn.springify().damping(12)} style={[{ alignItems: 'center', justifyContent: 'center', width: 112, height: 112 }, lift]}>
      <Animated.View style={[StyleSheet.absoluteFill, { borderRadius: 40, overflow: 'hidden' }, ring]}>
        <LinearGradient colors={['#8B5CF6', '#22D3EE', '#F472B6', '#8B5CF6']} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={{ flex: 1 }} />
      </Animated.View>
      <View style={styles.logoInner}>
        <Ionicons name="school" size={46} color="#fff" />
      </View>
    </Animated.View>
  );
}

function AnimatedTitle({ text }: { text: string }) {
  return (
    <View style={{ flexDirection: 'row', marginTop: 22 }} accessibilityLabel={text} accessible>
      {text.split('').map((ch, i) => (
        <Animated.Text key={i} entering={FadeInDown.delay(250 + i * 55).springify().damping(10)} style={[type.hero, { fontSize: 40 }]}>
          {ch}
        </Animated.Text>
      ))}
    </View>
  );
}

export default function Login() {
  const insets = useSafeAreaInsets();
  const { login, mode, baseUrl, setConnection } = useAuth();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState<string | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [url, setUrl] = useState(baseUrl);
  const shake = useSharedValue(0);
  const shakeStyle = useAnimatedStyle(() => ({ transform: [{ translateX: shake.value }] }));

  useEffect(() => setUrl(baseUrl), [baseUrl]);

  const doLogin = async (e: string, p: string, key: string) => {
    if (!e.trim() || !p) {
      setError(new ApiError(400, { code: 'validation_failed', message: 'Nhập email và mật khẩu để tiếp tục.', errors: { ...(e.trim() ? {} : { email: ['Vui lòng nhập email.'] }), ...(p ? {} : { password: ['Vui lòng nhập mật khẩu.'] }) } }));
      shake.value = withSequence(withTiming(-12, { duration: 50 }), withTiming(12, { duration: 50 }), withTiming(-8, { duration: 50 }), withSpring(0));
      haptic.error();
      return;
    }
    if (mode === 'live' && url !== baseUrl) setConnection('live', url);
    setError(null);
    setLoading(key);
    try {
      await login(e, p);
      haptic.success();
      router.replace('/home');
    } catch (err) {
      setError(err instanceof ApiError ? err : new ApiError(0, { code: 'unknown', message: String(err) }));
      shake.value = withSequence(withTiming(-12, { duration: 50 }), withTiming(12, { duration: 50 }), withTiming(-8, { duration: 50 }), withSpring(0));
      haptic.error();
    } finally {
      setLoading(null);
    }
  };

  return (
    <KeyboardAvoidingView style={{ flex: 1 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
      <ScrollView
        contentContainerStyle={{ paddingTop: insets.top + 40, paddingBottom: insets.bottom + 40, paddingHorizontal: 22, alignItems: 'center' }}
        keyboardShouldPersistTaps="handled"
        showsVerticalScrollIndicator={false}
      >
        <View style={{ width: '100%', maxWidth: 460, alignItems: 'center' }}>
          <Logo />
          <AnimatedTitle text="InternHub" />
          <Animated.Text entering={FadeIn.delay(900)} style={[type.small, { textAlign: 'center', marginTop: 8, fontSize: 15 }]}>
            Hệ thống quản lý thực tập sinh viên
          </Animated.Text>

          {/* Connection mode */}
          <Animated.View entering={FadeInUp.delay(700).springify()} style={styles.segment}>
            {(['demo', 'live'] as const).map((m) => (
              <PressableScale
                key={m}
                hapticStyle="select"
                onPress={() => setConnection(m, url)}
                style={[styles.segItem, mode === m && styles.segActive]}
                accessibilityRole="button"
                accessibilityState={{ selected: mode === m }}
              >
                <Ionicons name={m === 'demo' ? 'sparkles' : 'server-outline'} size={15} color={mode === m ? '#fff' : colors.textMuted} />
                <Text style={{ color: mode === m ? '#fff' : colors.textMuted, fontWeight: '700', marginLeft: 6 }}>
                  {m === 'demo' ? 'Chế độ Demo' : 'Máy chủ thật'}
                </Text>
              </PressableScale>
            ))}
          </Animated.View>
          {mode === 'live' && (
            <Animated.View entering={FadeInDown.springify()} layout={LinearTransition} style={{ width: '100%', marginTop: 14 }}>
              <Field
                label="Địa chỉ API"
                icon="link-outline"
                value={url}
                onChangeText={setUrl}
                onBlur={() => setConnection('live', url)}
                autoCapitalize="none"
                autoCorrect={false}
                keyboardType="url"
                hint="Ví dụ: http://192.168.1.10:5033 (máy thật dùng IP LAN của máy chạy backend)"
              />
            </Animated.View>
          )}

          {/* Quick role login */}
          <Animated.Text entering={FadeIn.delay(900)} layout={LinearTransition} style={[type.tiny, { alignSelf: 'flex-start', marginTop: 28, marginBottom: 10 }]}>
            ĐĂNG NHẬP NHANH TÀI KHOẢN DEMO
          </Animated.Text>
          <Animated.View layout={LinearTransition} style={{ flexDirection: 'row', gap: 10, width: '100%' }}>
            {demoAccounts.map((a, i) => {
              const meta = roleMeta[a.role];
              return (
                <Animated.View key={a.email} entering={FadeInUp.delay(950 + i * 120).springify()} style={{ flex: 1 }}>
                  <PressableScale onPress={() => doLogin(a.email, a.password, a.email)} accessibilityRole="button" accessibilityLabel={`Đăng nhập với vai trò ${a.label}`}>
                    <Glass style={styles.roleCard} glow={meta.color}>
                      <LinearGradient colors={meta.gradient} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }} style={styles.roleIcon}>
                        {loading === a.email ? <Ionicons name="hourglass" size={20} color="#fff" /> : <Ionicons name={meta.icon} size={22} color="#fff" />}
                      </LinearGradient>
                      <Text style={[type.h3, { marginTop: 10, fontSize: 14 }]}>{a.label}</Text>
                    </Glass>
                  </PressableScale>
                </Animated.View>
              );
            })}
          </Animated.View>

          {/* Form */}
          <Animated.View entering={FadeInUp.delay(1200).springify()} layout={LinearTransition} style={[{ width: '100%', marginTop: 24 }, shakeStyle]}>
            <Glass style={{ padding: 20, gap: 14 }}>
              <Field
                label="Email trường cấp"
                icon="mail-outline"
                value={email}
                onChangeText={setEmail}
                autoCapitalize="none"
                autoCorrect={false}
                keyboardType="email-address"
                textContentType="username"
                error={error?.fieldError('email')}
              />
              <Field
                label="Mật khẩu"
                icon="lock-closed-outline"
                value={password}
                onChangeText={setPassword}
                secureToggle
                textContentType="password"
                onSubmitEditing={() => doLogin(email, password, 'form')}
                error={error?.fieldError('password')}
              />
              {error && !error.errors && (
                <Animated.View entering={FadeInDown.springify()} style={styles.errorBox}>
                  <Ionicons name="alert-circle" size={18} color={colors.red} />
                  <Text style={{ color: colors.red, flex: 1, marginLeft: 8 }}>{error.message}</Text>
                </Animated.View>
              )}
              <GradientButton title="Đăng nhập" icon="arrow-forward" loading={loading === 'form'} onPress={() => doLogin(email, password, 'form')} style={{ marginTop: 4 }} />
            </Glass>
          </Animated.View>

          <Animated.Text entering={FadeIn.delay(1500)} style={[type.small, { textAlign: 'center', marginTop: 22, lineHeight: 20, color: colors.textMuted }]}>
            {mode === 'demo'
              ? 'Chế độ Demo chạy dữ liệu mẫu ngay trên máy — không cần backend.'
              : 'Quên mật khẩu? Liên hệ Quản trị hệ thống để được cấp lại.'}
          </Animated.Text>
        </View>
      </ScrollView>
    </KeyboardAvoidingView>
  );
}

const styles = StyleSheet.create({
  logoInner: {
    width: 100,
    height: 100,
    borderRadius: 35,
    backgroundColor: '#13142E',
    alignItems: 'center',
    justifyContent: 'center',
  },
  segment: {
    flexDirection: 'row',
    marginTop: 28,
    padding: 4,
    borderRadius: radius.pill,
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.border,
  },
  segItem: { flexDirection: 'row', alignItems: 'center', paddingVertical: 9, paddingHorizontal: 16, borderRadius: radius.pill },
  segActive: { backgroundColor: 'rgba(139,92,246,0.55)' },
  roleCard: { alignItems: 'center', paddingVertical: 16, paddingHorizontal: 6 },
  roleIcon: { width: 46, height: 46, borderRadius: 16, alignItems: 'center', justifyContent: 'center' },
  errorBox: { flexDirection: 'row', alignItems: 'center', padding: 12, borderRadius: 12, backgroundColor: 'rgba(251,113,133,0.12)' },
});
