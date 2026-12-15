import React from 'react';
import { Redirect, Tabs } from 'expo-router';
import { useAuth } from '@/store/auth';
import { GlassTabBar, TabDef } from '@/components/TabBar';
import type { UserRole } from '@/api/types';

const ALL: Record<string, TabDef> = {
  home: { name: 'home', label: 'Tổng quan', icon: 'grid-outline', iconActive: 'grid' },
  explore: { name: 'explore', label: 'Vị trí', icon: 'compass-outline', iconActive: 'compass' },
  applications: { name: 'applications', label: 'Hồ sơ', icon: 'document-text-outline', iconActive: 'document-text' },
  placements: { name: 'placements', label: 'Thực tập', icon: 'rocket-outline', iconActive: 'rocket' },
  users: { name: 'users', label: 'Tài khoản', icon: 'people-outline', iconActive: 'people' },
  profile: { name: 'profile', label: 'Cá nhân', icon: 'person-circle-outline', iconActive: 'person-circle' },
};

const BY_ROLE: Record<UserRole, string[]> = {
  Student: ['home', 'explore', 'applications', 'placements', 'profile'],
  InternshipCoordinator: ['home', 'explore', 'applications', 'placements', 'profile'],
  SystemAdministrator: ['home', 'users', 'explore', 'profile'],
  CompanySupervisor: ['home', 'placements', 'profile'],
};

export default function TabsLayout() {
  const { user, ready } = useAuth();
  if (ready && !user) return <Redirect href="/login" />;
  const tabs = (BY_ROLE[user?.role ?? 'Student'] ?? BY_ROLE.Student).map((n) => ALL[n]);
  return (
    <Tabs
      screenOptions={{ headerShown: false, sceneStyle: { backgroundColor: 'transparent' }, animation: 'shift' }}
      tabBar={(props) => <GlassTabBar {...props} tabs={tabs} />}
    >
      {Object.keys(ALL).map((n) => (
        <Tabs.Screen key={n} name={n} />
      ))}
    </Tabs>
  );
}
