import { useState, type FormEvent } from 'react';
import { useMutation } from '@tanstack/react-query';
import { Languages, Moon, Shield, Sun } from 'lucide-react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../../../app/providers/AuthProvider';
import { useI18n } from '../../../app/providers/I18nProvider';
import { useTheme } from '../../../app/providers/ThemeProvider';
import { Button } from '../../../components/ui/Button';
import { Card } from '../../../components/ui/Card';
import { Input } from '../../../components/ui/Input';
import { extractApiErrorMessage } from '../../../lib/apiClient';

export function LoginPage() {
  const { login, sessionExpired, clearSessionExpired } = useAuth();
  const { theme, toggleTheme } = useTheme();
  const { language, toggleLanguage, t } = useI18n();
  const navigate = useNavigate();
  const location = useLocation();

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');

  const redirectTo = (location.state as { from?: string } | null)?.from || '/dashboard';

  const loginMutation = useMutation({
    mutationFn: () => login({ email: email.trim(), password }),
    onSuccess: () => {
      clearSessionExpired();
      navigate(redirectTo, { replace: true });
    },
  });

  function handleSubmit(event: FormEvent) {
    event.preventDefault();
    loginMutation.mutate();
  }

  return (
    <div className="flex min-h-screen flex-col bg-cl-bg px-4 py-8 text-cl-text">
      <div className="mx-auto flex w-full max-w-md items-center justify-between">
        <Link to="/" className="flex items-center gap-2">
          <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-[#8B5CF6]/15 text-[#8B5CF6]">
            <Shield className="h-4 w-4" />
          </div>
          <span className="text-sm font-bold">{t.brandName}</span>
        </Link>
        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={toggleLanguage}
            className="inline-flex items-center gap-1 rounded-lg border border-cl bg-cl-card px-2.5 py-1.5 text-xs font-semibold cursor-pointer"
          >
            <Languages className="h-3.5 w-3.5 text-[#8B5CF6]" />
            <span>{language === 'en' ? 'தமிழ்' : 'EN'}</span>
          </button>
          <button
            type="button"
            onClick={toggleTheme}
            aria-label={t.theme.toggle}
            className="rounded-lg border border-cl bg-cl-card p-1.5 cursor-pointer"
          >
            {theme === 'dark' ? (
              <Sun className="h-4 w-4 text-amber-400" />
            ) : (
              <Moon className="h-4 w-4 text-[#8B5CF6]" />
            )}
          </button>
        </div>
      </div>

      <div className="mx-auto my-auto w-full max-w-md py-8">
        <Card className="p-6 sm:p-8">
          <h1 className="text-2xl font-bold text-cl-text">{t.auth.loginTitle}</h1>
          <p className="mt-1 text-sm text-cl-secondary">{t.auth.loginSubtitle}</p>

          {sessionExpired && (
            <div
              role="alert"
              className="mt-4 rounded-lg border border-amber-500/30 bg-amber-500/10 px-3.5 py-2.5 text-xs text-amber-300"
            >
              {t.auth.sessionExpiredBanner}
            </div>
          )}

          {loginMutation.isError && (
            <div
              role="alert"
              className="mt-4 rounded-lg border border-red-500/30 bg-red-500/10 px-3.5 py-2.5 text-xs text-red-400"
            >
              {extractApiErrorMessage(loginMutation.error, 'Sign in failed.')}
            </div>
          )}

          <form onSubmit={handleSubmit} className="mt-6 space-y-4">
            <Input
              label={t.auth.email}
              name="email"
              type="email"
              autoComplete="email"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="you@cyberlab.ai"
            />

            <Input
              label={t.auth.password}
              name="password"
              type="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="••••••••••••"
            />

            <div className="flex justify-end">
              <Link
                to="/forgot-password"
                className="text-xs font-medium text-[#8B5CF6] hover:underline"
              >
                Forgot password?
              </Link>
            </div>

            <Button type="submit" className="w-full" isLoading={loginMutation.isPending}>
              {loginMutation.isPending ? t.auth.signingIn : t.auth.signInButton}
            </Button>
          </form>

          <p className="mt-6 text-center text-xs text-cl-secondary">
            {t.auth.noAccount}{' '}
            <Link to="/register" className="font-semibold text-[#8B5CF6] hover:underline">
              {t.nav.register}
            </Link>
          </p>
        </Card>
      </div>
    </div>
  );
}
