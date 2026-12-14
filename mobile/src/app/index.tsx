import React from 'react';
import { ActivityIndicator, View } from 'react-native';
import { Redirect } from 'expo-router';
import { useAuth } from '@/store/auth';

export default function Index() {
  const { ready, user } = useAuth();
  if (!ready)
    return (
      <View style={{ flex: 1, alignItems: 'center', justifyContent: 'center' }}>
        <ActivityIndicator color="#A78BFA" />
      </View>
    );
  return <Redirect href={user ? '/home' : '/login'} />;
}
