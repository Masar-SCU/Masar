import assert from 'node:assert';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { cn } from '../src/lib/utils.ts';
import { calculateWeeklyProgress } from '../src/lib/profile.ts';

console.log('--- Verifying cn() tailwind-merge configuration ---');

const customFontSizes = [
  'h1',
  'h2',
  'h3',
  'h4',
  'b1',
  'b2',
  'b3',
  'body',
  'small',
  'label',
  'button',
  'caption',
];

assert.strictEqual(cn('text-white', 'text-button'), 'text-white text-button');
assert.strictEqual(cn('text-button', 'text-white'), 'text-button text-white');
assert.strictEqual(cn('text-h3', 'text-neutral-text'), 'text-h3 text-neutral-text');

for (const token of customFontSizes) {
  const sizeClass = `text-${token}`;
  assert.strictEqual(
    cn('text-brand-700', sizeClass),
    `text-brand-700 ${sizeClass}`,
    `${sizeClass} must not drop text-brand-700`
  );
  assert.strictEqual(
    cn(sizeClass, 'text-neutral-text'),
    `${sizeClass} text-neutral-text`,
    `text-neutral-text must not drop ${sizeClass}`
  );
}

assert.strictEqual(cn('text-small', 'text-button'), 'text-button');
assert.strictEqual(cn('text-white', 'text-brand-700'), 'text-brand-700');

console.log('✓ All custom fontSize and text color merge checks passed.');

assert.strictEqual(calculateWeeklyProgress(-10, 5), 0);
assert.strictEqual(calculateWeeklyProgress(150, 0), 0);
assert.strictEqual(calculateWeeklyProgress(150, -5), 0);
assert.strictEqual(calculateWeeklyProgress(Number.NaN, 5), 0);
assert.strictEqual(calculateWeeklyProgress(150, Number.POSITIVE_INFINITY), 0);
assert.strictEqual(calculateWeeklyProgress(Number.POSITIVE_INFINITY, 5), 0);
assert.strictEqual(calculateWeeklyProgress(999999, 1), 100);
assert.strictEqual(calculateWeeklyProgress(150, 5), 50);

const profileSource = readFileSync(
  resolve(process.cwd(), 'src/components/profile/ProfilePage.tsx'),
  'utf8'
);
const profileSectionSource = readFileSync(
  resolve(process.cwd(), 'src/components/profile/ProfileSection.tsx'),
  'utf8'
);
const appLayoutSource = readFileSync(
  resolve(process.cwd(), 'src/components/layout/AppLayout.tsx'),
  'utf8'
);

assert.ok(profileSource.includes('text-neutral-text'));
assert.ok(profileSource.includes('dark:text-brand-300'));
assert.ok(profileSource.includes('dark:text-warning-300'));
assert.ok(profileSource.includes('dark:bg-brand-950'));
assert.ok(profileSource.includes("document.documentElement.setAttribute('dir'"));
assert.ok(profileSource.includes("document.documentElement.setAttribute('lang'"));
assert.ok(profileSource.includes('/api/skills?search='));
assert.ok(profileSource.includes('trimmedUrl !== savedUrl'));
assert.ok(!profileSource.includes('bg-white'));
assert.ok(profileSectionSource.includes('text-neutral-text'));
assert.ok(profileSectionSource.includes('border-neutral-border'));
assert.ok(!profileSectionSource.includes('hover:border-neutral-200'));
assert.ok(appLayoutSource.includes('bg-neutral-surface'));
assert.ok(appLayoutSource.includes('border-neutral-border'));
assert.ok(!appLayoutSource.includes('bg-white'));

console.log('✓ Profile dark-mode, RTL, catalogue search, evidence blur, and progress guards verified.');
