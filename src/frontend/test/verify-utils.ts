import assert from 'node:assert';
import { cn } from '../src/lib/utils.ts';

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
