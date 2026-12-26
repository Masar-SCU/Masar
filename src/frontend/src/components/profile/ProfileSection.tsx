import type { PropsWithChildren } from "react";
import { Card, CardContent } from "../ui";

interface ProfileSectionProps extends PropsWithChildren {
  title: string;
  className?: string;
}

export function ProfileSection({
  title,
  children,
  className = "",
}: ProfileSectionProps) {
  return (
    <Card
      className={`profile-panel rounded-2xl border-2 border-neutral-border shadow-none hover:border-neutral-border ${className}`}
    >
      <CardContent className="space-y-4 p-4 pt-4 sm:p-5 sm:pt-5">
        <h2 className="text-sm font-bold leading-5 text-neutral-text">
          {title}
        </h2>
        {children}
      </CardContent>
    </Card>
  );
}
