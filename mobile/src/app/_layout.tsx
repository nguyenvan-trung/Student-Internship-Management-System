import React from 'react';
import { View } from 'react-native';
import { DarkTheme, Stack, ThemeProvider } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { GestureHandlerRootView } from 'react-native-gesture-handler';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { AuthProvider } from '@/store/auth';
import { OverlayProvider } from '@/components/Overlays';
import { Aurora } from '@/components/Aurora';
import { colors } from '@/theme';

const navTheme = {
  ...DarkTheme,
  colors: { ...DarkTheme.colors, background: 'transparent', card: colors.bg2, primary: colors.primary, text: colors.text, border: colors.border },
};

export default function RootLayout() {
  return (
    <GestureHandlerRootView style={{ flex: 1, backgroundColor: colors.bg }}>
      <SafeAreaProvider>
        <ThemeProvider value={navTheme}>
          <AuthProvider>
            <OverlayProvider>
              <View style={{ flex: 1 }}>
                <Aurora />
                <Stack
                  screenOptions={{
                    headerShown: false,
                    contentStyle: { backgroundColor: 'transparent' },
                    animation: 'fade_from_bottom',
                  }}
                >
                  <Stack.Screen name="index" options={{ animation: 'fade' }} />
                  <Stack.Screen name="login" options={{ animation: 'fade' }} />
                  <Stack.Screen name="(tabs)" options={{ animation: 'fade' }} />
                  <Stack.Screen name="opportunity/[id]" options={{ animation: 'slide_from_right' }} />
                  <Stack.Screen name="application/[id]" options={{ animation: 'slide_from_right' }} />
                  <Stack.Screen name="placement/[id]" options={{ animation: 'slide_from_right' }} />
                  <Stack.Screen name="apply/[opportunityId]" options={{ animation: 'slide_from_bottom' }} />
                  <Stack.Screen name="evaluate/[placementId]" options={{ animation: 'slide_from_bottom' }} />
                  <Stack.Screen name="opportunity-form" options={{ animation: 'slide_from_bottom' }} />
                  <Stack.Screen name="periods" options={{ animation: 'slide_from_right' }} />
                  <Stack.Screen name="audit" options={{ animation: 'slide_from_right' }} />
                </Stack>
              </View>
              <StatusBar style="light" />
            </OverlayProvider>
          </AuthProvider>
        </ThemeProvider>
      </SafeAreaProvider>
    </GestureHandlerRootView>
  );
}
