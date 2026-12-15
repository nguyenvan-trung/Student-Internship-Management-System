import { lazy, Suspense, type ReactNode } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router';
import { MotionConfig } from 'motion/react';
import { AuthProvider } from '@/lib/auth';
import { OverlayProvider } from '@/components/overlay';
import { AppShell, Aurora, Protected, RoleGate } from '@/components/Layout';
import { SkeletonCards } from '@/components/ui';
import type { UserRole } from '@/api/types';

const Login = lazy(() => import('@/pages/Login'));
const Dashboard = lazy(() => import('@/pages/Dashboard'));
const Opportunities = lazy(() => import('@/pages/Opportunities'));
const OpportunityDetail = lazy(() => import('@/pages/OpportunityDetail'));
const Applications = lazy(() => import('@/pages/Applications'));
const ApplicationDetail = lazy(() => import('@/pages/ApplicationDetail'));
const Placements = lazy(() => import('@/pages/Placements'));
const PlacementDetail = lazy(() => import('@/pages/PlacementDetail'));
const Periods = lazy(() => import('@/pages/Periods'));
const Users = lazy(() => import('@/pages/Users'));
const Audit = lazy(() => import('@/pages/Audit'));
const Profile = lazy(() => import('@/pages/Profile'));

const S: UserRole = 'Student';
const C: UserRole = 'InternshipCoordinator';
const A: UserRole = 'SystemAdministrator';

const gate = (roles: UserRole[], el: ReactNode) => <RoleGate roles={roles}>{el}</RoleGate>;

export default function App() {
  return (
    <MotionConfig reducedMotion="user">
      <BrowserRouter>
        <AuthProvider>
          <OverlayProvider>
            <Aurora />
            <Suspense fallback={<div style={{ padding: 32, position: 'relative' }}><SkeletonCards count={6} /></div>}>
              <Routes>
                <Route path="/login" element={<Login />} />
                <Route
                  element={
                    <Protected>
                      <AppShell />
                    </Protected>
                  }
                >
                  <Route index element={<Dashboard />} />
                  <Route path="opportunities" element={<Opportunities />} />
                  <Route path="opportunities/:id" element={<OpportunityDetail />} />
                  <Route path="applications" element={gate([S, C], <Applications />)} />
                  <Route path="applications/:id" element={gate([S, C], <ApplicationDetail />)} />
                  <Route path="placements" element={gate([S, C], <Placements />)} />
                  <Route path="placements/:id" element={gate([S, C], <PlacementDetail />)} />
                  <Route path="periods" element={gate([C, A], <Periods />)} />
                  <Route path="users" element={gate([A], <Users />)} />
                  <Route path="audit" element={gate([C, A], <Audit />)} />
                  <Route path="profile" element={<Profile />} />
                </Route>
                <Route path="*" element={<Navigate to="/" replace />} />
              </Routes>
            </Suspense>
          </OverlayProvider>
        </AuthProvider>
      </BrowserRouter>
    </MotionConfig>
  );
}
