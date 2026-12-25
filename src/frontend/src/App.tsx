import { lazy, Suspense } from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AppLayout } from './components/layout/AppLayout';
import { ProfilePage } from './components/profile/ProfilePage';
import { Input, Button } from './components/ui';

const DesignSystemShowcase =
  import.meta.env.DEV || import.meta.env.VITE_ENABLE_DESIGN_SYSTEM !== 'false'
    ? lazy(() =>
        import('./components/DesignSystemShowcase').then((m) => ({
          default: m.DesignSystemShowcase,
        }))
      )
    : null;

function LoginPage() {
  return (
    <div className="min-h-screen flex items-center justify-center bg-neutral-background px-4">
      <div className="bg-neutral-surface p-8 rounded-lg shadow-sm border border-neutral-border w-full max-w-md space-y-6">
        <div className="text-center space-y-1">
          <div className="w-10 h-10 mx-auto rounded-lg bg-brand-600 text-white flex items-center justify-center font-bold text-xl mb-3">
            M
          </div>
          <h1 className="text-h2 font-bold text-neutral-900">Sign in to Masar</h1>
          <p className="text-b2 text-neutral-600">Enter your university credentials to continue</p>
        </div>

        <form className="space-y-4" onSubmit={(e) => e.preventDefault()}>
          <Input
            label="University Email"
            type="email"
            placeholder="student@suez.edu.eg"
            helperText="Use your official Suez Canal University student email."
            required
          />
          <Input
            label="Password"
            type="password"
            placeholder="••••••••"
            required
          />
          <Button type="submit" variant="primary" className="w-full">
            Sign In
          </Button>
        </form>
      </div>
    </div>
  );
}

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage />} />

        {/* Authenticated Routes wrapped in AppLayout */}
        <Route element={<AppLayout />}>
          <Route path="/" element={<Navigate to="/path" replace />} />
          <Route path="/path" element={<div className="text-neutral-600">Path Page (Slice 2/3)</div>} />
          <Route path="/profile" element={<ProfilePage />} />
          <Route path="/gap-analysis" element={<div className="text-neutral-600">Gap Analysis Page (Slice 2)</div>} />
          <Route path="/mentor" element={<div className="text-neutral-600">AI Mentor Page (Slice 7)</div>} />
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
        </Route>
      </Routes>
    </BrowserRouter>
  );
}