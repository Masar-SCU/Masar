import React, { useState } from "react";
import { Outlet, NavLink, useNavigate } from "react-router-dom";
import { User, Target, Map, Bot, LogOut, Menu, X } from "lucide-react";
import { AUTH_TOKEN_KEY, LEGACY_AUTH_TOKEN_KEY } from "../../lib/constants.ts";
import { api, setAccessToken } from "../../lib/api.ts";

export const AppLayout: React.FC = () => {
  const navigate = useNavigate();
  const [sidebarOpen, setSidebarOpen] = useState(false);

  const handleLogout = async () => {
    try {
      // Revoke the server-side refresh session and invalidate HttpOnly cookie
      await api.post("/api/auth/logout");
    } catch {
      // Client cleanup must proceed even if network or server revocation fails
    } finally {
      setAccessToken(null);
      localStorage.removeItem(AUTH_TOKEN_KEY);
      localStorage.removeItem(LEGACY_AUTH_TOKEN_KEY);
      navigate("/login");
    }
  };

  const navItems = [
    { name: "Path", path: "/path", icon: Map },
    { name: "Career", path: "/gap-analysis", icon: Target },
    { name: "Mentor", path: "/mentor", icon: Bot },
    { name: "Profile", path: "/profile", icon: User },
  ];

  return (
    <div className="flex h-screen overflow-hidden bg-neutral-background">
      {/* Mobile Overlay */}
      {sidebarOpen && (
        <div
          className="fixed inset-0 z-40 bg-black/30 md:hidden"
          onClick={() => setSidebarOpen(false)}
        />
      )}

      <header className="fixed inset-x-0 top-0 z-30 flex h-14 items-center justify-between border-b border-neutral-border bg-neutral-surface px-4 md:hidden">
        <button
          type="button"
          onClick={() => setSidebarOpen(true)}
          className="rounded p-1 text-neutral-text focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600"
          aria-label="Open navigation"
        >
          <Menu size={22} />
        </button>
        <span className="font-bold text-brand-700 dark:text-brand-300">
          masar
        </span>
        <div className="flex h-8 w-8 items-center justify-center rounded-full bg-brand-50 text-xs font-semibold text-brand-700 dark:bg-brand-950 dark:text-brand-300">
          OT
        </div>
      </header>

      {/* Sidebar */}
      <aside
        className={`
          fixed md:static
          inset-y-0 start-0
          z-50
          w-20 lg:w-[180px]
          bg-neutral-surface
          border-e border-neutral-border
          flex flex-col
          transform transition-transform duration-300
          ${
            sidebarOpen
              ? "translate-x-0"
              : "ltr:-translate-x-full rtl:translate-x-full md:translate-x-0"
          }
        `}
      >
        {/* Logo */}
        <div className="flex min-h-16 items-center justify-center gap-2 px-2 lg:justify-start lg:px-5">
          <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-brand-600 text-sm font-bold text-white">
            M
          </div>
          <h1 className="hidden font-bold text-brand-700 dark:text-brand-300 lg:block">
            masar
          </h1>

          {/* Close button - Mobile only */}
          <button
            type="button"
            onClick={() => setSidebarOpen(false)}
            className="absolute end-2 top-5 text-neutral-muted hover:text-neutral-text md:hidden"
            aria-label="Close navigation"
          >
            <X size={22} />
          </button>
        </div>

        {/* Navigation */}
        <nav
          className="flex-1 space-y-2 px-2 py-4 lg:space-y-1 lg:px-3"
          aria-label="Main navigation"
        >
          {navItems.map((item) => {
            const Icon = item.icon;

            return (
              <NavLink
                key={item.path}
                to={item.path}
                onClick={() => setSidebarOpen(false)}
                className={({ isActive }) =>
                  `flex flex-col items-center justify-center gap-1 rounded-xl border px-1 py-2 text-[10px] font-bold uppercase transition-colors lg:flex-row lg:justify-start lg:gap-3 lg:px-3 lg:py-2.5 lg:text-xs ${
                    isActive
                      ? "border-brand-600 bg-brand-50 text-brand-700 dark:bg-brand-950 dark:text-brand-300"
                      : "border-transparent text-neutral-muted hover:bg-neutral-100 hover:text-neutral-text dark:hover:bg-neutral-800"
                  }`
                }
              >
                <Icon size={18} aria-hidden="true" />
                {item.name}
              </NavLink>
            );
          })}
        </nav>

        {/* Logout */}
        <div className="border-t border-neutral-border p-2 lg:p-3">
          <button
            type="button"
            onClick={handleLogout}
            className="flex w-full flex-col items-center justify-center gap-1 rounded-xl px-1 py-2 text-[10px] font-bold uppercase text-error-700 transition-colors hover:bg-error-bg dark:text-error-400 dark:hover:bg-error-900/20 lg:flex-row lg:justify-start lg:gap-3 lg:px-3 lg:py-2.5 lg:text-xs"
          >
            <LogOut size={18} />
            Sign Out
          </button>
        </div>
      </aside>

      {/* Shared main landmark for all routed application pages */}
      <main className="min-w-0 flex-1 overflow-y-auto pt-14 md:pt-0">
        <Outlet context={{ onLogout: handleLogout }} />
      </main>
    </div>
  );
};
