import { ArrowLeft, KeyRound, Shield } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { apiClient, extractApiErrorMessage } from '../../../lib/apiClient';

export function ResetPasswordPage() {
  const [params] = useSearchParams();
  const [email, setEmail] = useState(params.get('email') ?? '');
  const [token, setToken] = useState(params.get('token') ?? '');
  const [newPassword, setNewPassword] = useState('');
  const [loading, setLoading] = useState(false);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError(null);
    setMessage(null);
    try {
      const { data } = await apiClient.post<{ message: string }>('/v1/auth/reset-password', {
        email: email.trim(),
        token: token.trim(),
        newPassword,
      });
      setMessage(data.message);
      setNewPassword('');
    } catch (err) {
      setError(extractApiErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex min-h-screen items-center justify-center bg-cl-bg px-4 py-12">
      <div className="w-full max-w-md rounded-2xl border border-cl bg-cl-card p-7 shadow-xl">
        <div className="mb-6 flex items-center gap-2.5">
          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-[#8B5CF6]/15 text-[#8B5CF6]">
            <Shield className="h-5 w-5" />
          </div>
          <div>
            <h1 className="text-xl font-bold text-cl-text">Set New Password</h1>
            <p className="text-xs text-cl-secondary">Confirm your recovery token and choose a strong password</p>
          </div>
        </div>

        {message && (
          <div className="mb-4 rounded-lg border border-[#22C55E]/30 bg-[#22C55E]/10 p-3 text-xs text-[#22C55E]">
            {message}
          </div>
        )}
        {error && (
          <div className="mb-4 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-xs text-red-300">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="mb-1 block text-xs font-semibold text-cl-text">Email</label>
            <input
              type="email"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text"
            />
          </div>
          <div>
            <label className="mb-1 block text-xs font-semibold text-cl-text">Reset Token</label>
            <input
              type="text"
              required
              value={token}
              onChange={(e) => setToken(e.target.value)}
              placeholder="Paste token from your email"
              className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 font-mono text-xs text-cl-text"
            />
          </div>
          <div>
            <label className="mb-1 block text-xs font-semibold text-cl-text">New Password</label>
            <div className="relative">
              <KeyRound className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-cl-secondary" />
              <input
                type="password"
                required
                minLength={12}
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
                placeholder="Min. 12 chars with upper, lower, digit, symbol"
                className="w-full rounded-lg border border-cl bg-cl-bg py-2.5 pl-9 pr-3 text-sm text-cl-text"
              />
            </div>
          </div>

          <button
            type="submit"
            disabled={loading}
            className="w-full rounded-lg bg-[#8B5CF6] py-2.5 text-sm font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-50"
          >
            {loading ? 'Updating password...' : 'Update Password'}
          </button>
        </form>

        <div className="mt-5 text-xs text-cl-secondary">
          <Link to="/login" className="inline-flex items-center gap-1 hover:text-[#8B5CF6]">
            <ArrowLeft className="h-3.5 w-3.5" /> Back to Sign In
          </Link>
        </div>
      </div>
    </div>
  );
}
