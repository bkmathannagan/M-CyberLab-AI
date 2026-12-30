import { ArrowLeft, CheckCircle2, Shield } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { apiClient, extractApiErrorMessage } from '../../../lib/apiClient';

export function VerifyEmailPage() {
  const [params] = useSearchParams();
  const [userId, setUserId] = useState(params.get('userId') ?? '');
  const [token, setToken] = useState(params.get('token') ?? '');
  const [loading, setLoading] = useState(false);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError(null);
    setMessage(null);
    try {
      const { data } = await apiClient.post<{ message: string }>('/v1/auth/verify-email', {
        userId: userId.trim(),
        token: token.trim(),
      });
      setMessage(data.message);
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
          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-[#22C55E]/15 text-[#22C55E]">
            <Shield className="h-5 w-5" />
          </div>
          <div>
            <h1 className="text-xl font-bold text-cl-text">Verify Email Address</h1>
            <p className="text-xs text-cl-secondary">Confirm your CyberLab AI identity</p>
          </div>
        </div>

        {message && (
          <div className="mb-4 flex items-center gap-2 rounded-lg border border-[#22C55E]/30 bg-[#22C55E]/10 p-3 text-xs text-[#22C55E]">
            <CheckCircle2 className="h-4 w-4 shrink-0" /> {message}
          </div>
        )}
        {error && (
          <div className="mb-4 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-xs text-red-300">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="mb-1 block text-xs font-semibold text-cl-text">User ID</label>
            <input
              required
              value={userId}
              onChange={(e) => setUserId(e.target.value)}
              className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 font-mono text-xs text-cl-text"
            />
          </div>
          <div>
            <label className="mb-1 block text-xs font-semibold text-cl-text">Verification Token</label>
            <input
              required
              value={token}
              onChange={(e) => setToken(e.target.value)}
              className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 font-mono text-xs text-cl-text"
            />
          </div>

          <button
            type="submit"
            disabled={loading}
            className="w-full rounded-lg bg-[#22C55E] py-2.5 text-sm font-semibold text-white hover:bg-[#16A34A] disabled:opacity-50"
          >
            {loading ? 'Verifying...' : 'Confirm Email'}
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
