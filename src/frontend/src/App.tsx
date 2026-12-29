import { lazy, Suspense } from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AppLayout } from './components/layout/AppLayout';
import { ProfilePage } from './components/profile/ProfilePage';
import { LoginPage } from './components/auth/LoginPage';
import { RegisterPage } from './components/auth/RegisterPage';
import { RequireAuth } from './components/auth/RequireAuth';

const DesignSystemShowcase =
  import.meta.env.DEV || import.meta.env.VITE_ENABLE_DESIGN_SYSTEM !== 'false'
    ? lazy(() =>
        import('./components/DesignSystemShowcase').then((m) => ({
          default: m.DesignSystemShowcase,
        }))
      )
    : null;

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />

        {/* Public design system showcase (kept outside RequireAuth for UX QA) */}
        {DesignSystemShowcase && (
          <Route
            path="/design-system"
            element={
              <Suspense fallback={null}>
                <DesignSystemShowcase />
              </Suspense>
            }
          />
        )}

        {/* Authenticated Routes wrapped in RequireAuth + AppLayout */}
        <Route element={<RequireAuth />}>
          <Route element={<AppLayout />}>
            <Route path="/" element={<Navigate to="/path" replace />} />
            <Route path="/path" element={<div className="text-neutral-muted p-6">Path Page (Slice 2/3)</div>} />
            <Route path="/profile" element={<ProfilePage />} />
            <Route path="/gap-analysis" element={<div className="text-neutral-muted p-6">Gap Analysis Page (Slice 2)</div>} />
            <Route path="/mentor" element={<div className="text-neutral-muted p-6">AI Mentor Page (Slice 7)</div>} />
          </Route>
        </Route>
      </Routes>
    </BrowserRouter>
  );
}