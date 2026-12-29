import { Mascot } from '../ui/Mascot';

export function ColdStartBanner({ message = 'Waking up the server… This can take up to 30 seconds on free-tier hosting.' }: { message?: string }) {
  return (
    <div
      role="status"
      aria-live="polite"
      className="flex items-center gap-3 rounded-xl border border-accent-200 bg-accent-50 p-3 text-b3 text-accent-900 dark:border-accent-700 dark:bg-accent-900/20 dark:text-accent-100"
    >
      <Mascot pose="cold-start-loading" size={48} decorative className="p-1.5" />
      <div className="min-w-0 space-y-0.5 text-start">
        <p className="font-semibold">Starting Masar API</p>
        <p className="text-caption opacity-90">{message}</p>
      </div>
    </div>
  );
}
