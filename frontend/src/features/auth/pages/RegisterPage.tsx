import { useState, type FormEvent } from 'react';
import { useMutation } from '@tanstack/react-query';
import { Languages, Moon, Shield, Sun } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../../../app/providers/AuthProvider';
import { useI18n } from '../../../app/providers/I18nProvider';
import { useTheme } from '../../../app/providers/ThemeProvider';
import { Button } from '../../../components/ui/Button';
import { Card } from '../../../components/ui/Card';
import { Input } from '../../../components/ui/Input';
import { extractApiErrorMessage } from '../../../lib/apiClient';

export function RegisterPage() {
  const { register } = useAuth();
  const { theme, toggleTheme } = useTheme();
  const { language, toggleLanguage, t } = useI18n();
  const navigate = useNavigate();

  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [clientError, setClientError] = useState<string | null>(null);

  const registerMutation = useMutation({
    mutationFn: () =>
      register({
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        displayName: displayName.trim() || undefined,
        email: email.trim(),
        password,
        confirmPassword,
      }),
    onSuccess: () => {
      navigate('/dashboard', { replace: true });
    },
  });

  function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setClientError(null);

    if (password !== confirmPassword) {
      setClientError('Passwords do not match.');
      return;
    }

    registerMutation.mutate();
  }

  return (
    <div className="flex min-h-screen flex-col bg-cl-bg px-4 py-8 text-cl-text">
      <div className="mx-auto flex w-full max-w-lg items-center justify-between">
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

      <div className="mx-auto my-auto w-full max-w-lg py-8">
        <Card className="p-6 sm:p-8">
          <h1 className="text-2xl font-bold text-cl-text">{t.auth.registerTitle}</h1>
          <p className="mt-1 text-sm text-cl-secondary">{t.auth.registerSubtitle}</p>

          {(clientError || registerMutation.isError) && (
            <div
              role="alert"
              className="mt-4 rounded-lg border border-red-500/30 bg-red-500/10 px-3.5 py-2.5 text-xs text-red-400"
            >
              {clientError || extractApiErrorMessage(registerMutation.error, 'Registration failed.')}
            </div>
          )}

          <form onSubmit={handleSubmit} className="mt-6 space-y-4">
            <div className="grid gap-4 sm:grid-cols-2">
              <Input
                label={t.auth.firstName}
                name="firstName"
                required
                value={firstName}
                onChange={(e) => setFirstName(e.target.value)}
                placeholder="Ada"
              />
              <Input
                label={t.auth.lastName}
                name="lastName"
                required
                value={lastName}
                onChange={(e) => setLastName(e.target.value)}
                placeholder="Lovelace"
              />
            </div>

            <Input
              label={t.auth.displayName}
              name="displayName"
              value={displayName}
              onChange={(e) => setDisplayName(e.target.value)}
              placeholder="Ada L."
            />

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
              autoComplete="new-password"
              required
              minLength={12}
              hint={t.auth.passwordHint}
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="••••••••••••"
            />

            <Input
              label={t.auth.confirmPassword}
              name="confirmPassword"
              type="password"
              autoComplete="new-password"
              required
              minLength={12}
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              placeholder="••••••••••••"
            />

            <Button type="submit" className="w-full" isLoading={registerMutation.isPending}>
              {registerMutation.isPending ? t.auth.creatingAccount : t.auth.createAccountButton}
            </Button>
          </form>

          <p className="mt-6 text-center text-xs text-cl-secondary">
            {t.auth.haveAccount}{' '}
            <Link to="/login" className="font-semibold text-[#8B5CF6] hover:underline">
              {t.nav.login}
            </Link>
          </p>
        </Card>
      </div>
    </div>
  );
}
