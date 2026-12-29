import type { ReactNode } from 'react';

interface CardProps {
  children: ReactNode;
  className?: string;
}

export function Card({ children, className = '' }: CardProps) {
  return (
    <div
      className={`rounded-xl border border-cl bg-cl-card p-5 shadow-sm transition-colors ${className}`}
    >
      {children}
    </div>
  );
}
