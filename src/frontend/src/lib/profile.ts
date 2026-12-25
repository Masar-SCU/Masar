export function calculateWeeklyProgress(
  minutesCompletedThisWeek: number,
  hoursPerWeek: number
): number {
  if (
    !Number.isFinite(minutesCompletedThisWeek)
    || !Number.isFinite(hoursPerWeek)
  ) {
    return 0;
  }

  const weeklyMinutes = Math.max(0, hoursPerWeek * 60);
  if (weeklyMinutes <= 0) {
    return 0;
  }

  const percentage =
    (Math.max(0, minutesCompletedThisWeek) / weeklyMinutes) * 100;
  return Number.isFinite(percentage)
    ? Math.max(0, Math.min(100, Math.round(percentage)))
    : 0;
}
