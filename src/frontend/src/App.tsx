import { lazy, Suspense, useEffect, useRef, useState } from 'react';
import { BrowserRouter, Routes, Route, Navigate, useNavigate } from 'react-router-dom';
import { ChevronLeft, ChevronRight } from 'lucide-react';
import { AppLayout } from './components/layout/AppLayout';
import { ProfilePage } from './components/profile/ProfilePage';
import { Input, Button } from './components/ui';
import { Mascot } from './components/ui/Mascot';
import { ThemeToggle } from './components/ui/ThemeToggle';
import { AUTH_TOKEN_KEY, LEGACY_AUTH_TOKEN_KEY } from './lib/constants';
import { getAccessToken } from './lib/api';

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

function RegisterPage() {
  return (
    <div className="flex min-h-screen items-center justify-center bg-neutral-background px-4">
      <div className="rounded-xl border border-neutral-border bg-neutral-surface p-8 text-center shadow-sm">
        <h1 className="text-h2 font-bold text-neutral-text">Create your Masar account</h1>
      </div>
    </div>
  );
}

function LandingPage() {
  const navigate = useNavigate();
  const tracksRef = useRef<HTMLDivElement>(null);
  const [language, setLanguage] = useState<'EN' | 'AR'>(() =>
    localStorage.getItem('masar-language') === 'العربية (RTL)' ? 'AR' : 'EN'
  );

  useEffect(() => {
    const isArabic = language === 'AR';
    document.documentElement.setAttribute('dir', isArabic ? 'rtl' : 'ltr');
    document.documentElement.setAttribute('lang', isArabic ? 'ar' : 'en');
  }, [language]);

  const changeLanguage = () => {
    const next = language === 'EN' ? 'AR' : 'EN';
    setLanguage(next);
    localStorage.setItem('masar-language', next === 'AR' ? 'العربية (RTL)' : 'English (LTR)');
  };

  const scrollTracks = (direction: -1 | 1) => {
    tracksRef.current?.scrollBy({ left: direction * 180, behavior: 'smooth' });
  };

  const tracks = [
    'BACKEND .NET',
    'FRONTEND / FULL-STACK',
    'DATA ENG',
    'AI / ML',
    'DEVOPS / CLOUD',
    'CYBERSECURITY',
  ];

  return (
    <main className="relative h-[100svh] min-h-[620px] overflow-hidden bg-neutral-background text-neutral-text">
      <header className="absolute inset-x-0 top-0 z-20 flex h-[64px] items-center justify-between px-[32px] md:h-[88px] md:px-[64px]">
        <div className="flex items-center gap-2" aria-label="Masar">
          <Mascot pose="normal" size={25} halo={false} decorative className="md:w-[32px] md:h-[32px]" />
          <span className="text-[22px] font-black leading-none tracking-tight text-brand-700 dark:text-brand-400 md:text-[25px]">
            masar
          </span>
        </div>

        <div className="flex items-center gap-2 text-[11px] font-bold text-neutral-muted md:gap-3 md:text-[12px]">
          <ThemeToggle className="border-0 bg-transparent px-0 py-0 shadow-none dark:bg-transparent dark:shadow-none" />
          <button
            type="button"
            onClick={changeLanguage}
            className="flex items-center gap-1 rounded-sm px-1 py-1 text-neutral-muted hover:text-neutral-text focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600"
            aria-label={language === 'EN' ? 'Switch to Arabic' : 'Switch to English'}
          >
            LANGUAGE: {language}
          </button>
        </div>
      </header>

      <section className="absolute inset-x-0 bottom-[136px] top-[64px] flex items-center justify-center px-4 md:bottom-[52px] md:top-[88px] md:px-8">
        <div className="flex w-full max-w-[780px] flex-col items-center gap-7 md:h-[370px] md:flex-row md:items-center md:justify-between md:gap-[52px]">
          <div className="flex h-[208px] w-[208px] shrink-0 items-center justify-center rounded-full border border-[#69D2F0] bg-[#E6F7F5] md:h-[292px] md:w-[292px] dark:border-0 dark:bg-[#244A73]/55">
            <Mascot pose="normal" size={176} halo={false} decorative className="h-[176px] w-[176px] md:h-[240px] md:w-[240px]" />
          </div>

          <div className="flex w-full max-w-[390px] flex-col items-center text-center md:max-w-[390px] md:items-stretch">
            <h1 className="max-w-[355px] text-[24px] font-black leading-[1.25] text-neutral-text md:max-w-[390px] md:text-[31px] md:leading-[1.18]">
              The clear, bite-sized way<br className="hidden md:block" /> to build your CS career.
            </h1>
            <p className="mt-5 max-w-[390px] text-[14px] leading-[1.55] text-neutral-muted md:mt-5 md:text-[14px]">
              Map your skills, close real gaps, and reach market readiness — 5
              <br className="hidden md:block" /> minutes a day.
            </p>

            <div className="mt-7 flex w-full flex-col gap-3 md:mt-5 md:gap-3.5">
              <Button
                size="lg"
                onClick={() => navigate('/register')}
                className="h-[52px] w-full rounded-xl border-2 border-brand-800 bg-[#0F766E] px-4 text-[14px] text-white shadow-[0_5px_0_#042F2E] md:h-[52px]"
              >
                Get Started
              </Button>
              <Button
                variant="secondary"
                size="lg"
                onClick={() => navigate('/login')}
                className="h-[52px] w-full rounded-xl border-[#64748B] bg-neutral-surface px-4 text-[14px] text-brand-700 shadow-[0_5px_0_var(--masar-lip-neutral)] dark:border-brand-500 dark:text-brand-300 dark:shadow-[0_5px_0_#0F766E] md:h-[52px]"
              >
                I already have an account
              </Button>
            </div>
          </div>
        </div>
      </section>

      <nav
        aria-label="Career tracks"
        className="absolute inset-x-0 bottom-0 flex h-[136px] items-start overflow-hidden border-t border-neutral-border bg-neutral-surface px-4 pt-[48px] md:h-[52px] md:items-center md:px-8 md:pt-0"
      >
        <div className="mx-auto flex w-full max-w-[680px] items-center">
          <button
            type="button"
            onClick={() => scrollTracks(-1)}
            className="mr-2 hidden h-8 w-8 shrink-0 items-center justify-center rounded text-neutral-muted hover:text-neutral-text focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 md:flex"
            aria-label="Previous career tracks"
          >
            <ChevronLeft className="h-4 w-4" aria-hidden="true" />
          </button>
          <div ref={tracksRef} className="flex min-w-0 flex-1 gap-7 overflow-x-auto scroll-smooth md:justify-between md:gap-5 [&::-webkit-scrollbar]:hidden">
            {tracks.map((track) => (
              <span
                key={track}
                className={`shrink-0 text-[12px] font-black ${
                  track === 'BACKEND .NET'
                    ? 'text-brand-700 dark:text-brand-400'
                    : 'text-neutral-muted'
                }`}
              >
                {track}
              </span>
            ))}
          </div>
          <button
            type="button"
            onClick={() => scrollTracks(1)}
            className="ml-2 hidden h-8 w-8 shrink-0 items-center justify-center rounded text-neutral-muted hover:text-neutral-text focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 md:flex"
            aria-label="Next career tracks"
          >
            <ChevronRight className="h-4 w-4" aria-hidden="true" />
          </button>
        </div>
      </nav>
    </main>
  );
}

function LandingRoute() {
  const isAuthenticated =
    getAccessToken() !== null ||
    (typeof window !== 'undefined' &&
      (localStorage.getItem(AUTH_TOKEN_KEY) !== null ||
        localStorage.getItem(LEGACY_AUTH_TOKEN_KEY) !== null));

  return isAuthenticated ? <Navigate to="/path" replace /> : <LandingPage />;
}

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
        <Route path="/" element={<LandingRoute />} />

        {/* Authenticated Routes wrapped in AppLayout */}
        <Route element={<AppLayout />}>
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