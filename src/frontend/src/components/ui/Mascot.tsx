import * as React from 'react';
import normalSvg from '../../assets/mascot/normal.svg';
import celebrationSvg from '../../assets/mascot/celebration.svg';
import emptyStateSvg from '../../assets/mascot/empty-state.svg';
import encouragementSvg from '../../assets/mascot/encouragement.svg';
import coldStartLoadingSvg from '../../assets/mascot/cold-start-loading.svg';
import { cn } from '../../lib/utils';

export type MascotPose =
  | 'normal'
  | 'celebration'
  | 'empty-state'
  | 'encouragement'
  | 'cold-start-loading';

const poseMap: Record<MascotPose, { src: string; alt: string }> = {
  normal: { src: normalSvg, alt: 'Masar mascot' },
  celebration: { src: celebrationSvg, alt: 'Masar mascot celebrating' },
  'empty-state': { src: emptyStateSvg, alt: 'Masar mascot resting, all caught up' },
  encouragement: { src: encouragementSvg, alt: 'Masar mascot giving a thumbs up' },
  'cold-start-loading': { src: coldStartLoadingSvg, alt: 'Masar mascot waking up the server' },
};

export interface MascotProps {
  pose: MascotPose;
  size?: number;
  halo?: boolean;
  haloVariant?: 'default' | 'landing';
  decorative?: boolean;
  className?: string;
}

/**
 * Renders the OD-3 original Masar mascot with a solid #E2E8F0 halo plate in Dark mode
 * so its #0F172A outline stays legible (14.48:1) against dark canvas surfaces.
 */
export const Mascot: React.FC<MascotProps> = ({
  pose,
  size = 120,
  halo = true,
  haloVariant = 'default',
  decorative = false,
  className,
}) => {
  const { src, alt } = poseMap[pose];

  const img = (
    <img
      src={src}
      alt={decorative ? '' : alt}
      aria-hidden={decorative ? 'true' : undefined}
      width={size}
      height={size}
      className={cn(
        'block shrink-0 select-none',
        pose === 'cold-start-loading' && 'motion-safe:animate-pulse motion-reduce:animate-none'
      )}
    />
  );

  if (!halo) return img;

  if (haloVariant === 'landing') {
    return (
      <span
        className={cn(
          'inline-flex h-[296px] w-[296px] shrink-0 items-center justify-center rounded-full border-2 border-[#67E8F9] bg-white',
          'dark:border-[#334155] dark:bg-[rgba(226,232,240,0.12)]',
          'max-md:h-[200px] max-md:w-[200px]',
          className
        )}
      >
        {img}
      </span>
    );
  }

  return (
    <span
      className={cn(
        'inline-flex items-center justify-center rounded-full p-3',
        'dark:bg-[var(--masar-mascot-halo)] dark:border-2 dark:border-neutral-300',
        className
      )}
    >
      {img}
    </span>
  );
};
