import type { InputHTMLAttributes } from 'react';

interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  label: string;
  hint?: string;
  error?: string;
}

export function Input({ label, hint, error, id, className = '', ...rest }: InputProps) {
  const inputId = id || rest.name;

  return (
    <div className="space-y-1.5">
      <label htmlFor={inputId} className="block text-sm font-medium text-cl-text">
        {label}
      </label>
      <input
        id={inputId}
        className={`w-full rounded-lg border bg-cl-bg px-3.5 py-2.5 text-sm text-cl-text placeholder:text-cl-secondary/70 focus:outline-none focus:ring-2 focus:ring-[#8B5CF6] ${
          error ? 'border-red-500' : 'border-cl'
        } ${className}`}
        {...rest}
      />
      {hint && !error && <p className="text-xs text-cl-secondary">{hint}</p>}
      {error && (
        <p role="alert" className="text-xs text-red-400">
          {error}
        </p>
      )}
    </div>
  );
}
