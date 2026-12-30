import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Play, Power, Server, Terminal } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import {
  execLabSandboxCommand,
  fetchActiveSandbox,
  startLabSandbox,
  stopLabSandbox,
} from '../api/labsApi';

interface CyberRangeTerminalProps {
  labId: string;
}

export function CyberRangeTerminal({ labId }: CyberRangeTerminalProps) {
  const queryClient = useQueryClient();
  const [command, setCommand] = useState('');
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const sandboxQuery = useQuery({
    queryKey: ['lab-sandbox', labId],
    queryFn: () => fetchActiveSandbox(labId),
    enabled: Boolean(labId),
  });

  const startMutation = useMutation({
    mutationFn: () => startLabSandbox(labId),
    onSuccess: (instance) => {
      setErrorMsg(null);
      queryClient.setQueryData(['lab-sandbox', labId], instance);
      queryClient.invalidateQueries({ queryKey: ['lab', labId] });
      queryClient.invalidateQueries({ queryKey: ['labs'] });
    },
    onError: (err) => setErrorMsg(extractApiErrorMessage(err)),
  });

  const execMutation = useMutation({
    mutationFn: (cmd: string) => execLabSandboxCommand(labId, cmd),
    onSuccess: () => {
      setErrorMsg(null);
      setCommand('');
      queryClient.invalidateQueries({ queryKey: ['lab-sandbox', labId] });
    },
    onError: (err) => setErrorMsg(extractApiErrorMessage(err)),
  });

  const stopMutation = useMutation({
    mutationFn: () => stopLabSandbox(labId),
    onSuccess: () => {
      setErrorMsg(null);
      queryClient.setQueryData(['lab-sandbox', labId], null);
    },
    onError: (err) => setErrorMsg(extractApiErrorMessage(err)),
  });

  const handleExec = (e: FormEvent) => {
    e.preventDefault();
    const trimmed = command.trim();
    if (!trimmed || execMutation.isPending) return;
    execMutation.mutate(trimmed);
  };

  const sandbox = sandboxQuery.data;

  return (
    <div className="rounded-xl border border-cl bg-cl-card p-5">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-2.5">
          <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-[#22C55E]/15 text-[#22C55E]">
            <Server className="h-4 w-4" />
          </div>
          <div>
            <h2 className="text-sm font-bold text-cl-text">Live Cyber Range Sandbox</h2>
            {sandbox ? (
              <p className="font-mono text-[11px] text-[#22C55E]">
                {sandbox.hostname} ({sandbox.targetIp}) • {sandbox.runtimeMode} • Expires{' '}
                {new Date(sandbox.expiresAtUtc).toLocaleTimeString()}
              </p>
            ) : (
              <p className="text-xs text-cl-secondary">
                Launch an isolated ephemeral target environment to run inspection commands and capture flags.
              </p>
            )}
          </div>
        </div>

        <div className="flex items-center gap-2">
          {!sandbox ? (
            <button
              type="button"
              disabled={startMutation.isPending}
              onClick={() => startMutation.mutate()}
              className="inline-flex items-center gap-1.5 rounded-lg bg-[#22C55E] px-3.5 py-2 text-xs font-semibold text-white hover:bg-[#16A34A] disabled:opacity-60"
            >
              <Play className="h-3.5 w-3.5" />
              {startMutation.isPending ? 'Provisioning...' : 'Launch Cyber Range'}
            </button>
          ) : (
            <button
              type="button"
              disabled={stopMutation.isPending}
              onClick={() => stopMutation.mutate()}
              className="inline-flex items-center gap-1.5 rounded-lg bg-red-500/15 px-3 py-1.5 text-xs font-semibold text-red-400 hover:bg-red-500/25 disabled:opacity-60"
            >
              <Power className="h-3.5 w-3.5" /> Stop Sandbox
            </button>
          )}
        </div>
      </div>

      {errorMsg && (
        <p className="mt-3 rounded-lg border border-red-500/30 bg-red-500/10 px-3 py-2 text-xs text-red-300">
          {errorMsg}
        </p>
      )}

      {sandbox && (
        <div className="mt-4 space-y-3">
          {/* Quick Command Chips */}
          <div className="flex flex-wrap items-center gap-1.5">
            <span className="text-[11px] font-medium text-cl-secondary">Quick cmds:</span>
            {sandbox.suggestedCommands.map((cmd) => (
              <button
                key={cmd}
                type="button"
                disabled={execMutation.isPending}
                onClick={() => execMutation.mutate(cmd)}
                className="rounded-md border border-cl bg-cl-bg px-2 py-1 font-mono text-[11px] text-[#8B5CF6] hover:border-[#8B5CF6]"
              >
                {cmd}
              </button>
            ))}
          </div>

          {/* Terminal Console */}
          <div className="max-h-80 overflow-y-auto rounded-lg border border-slate-800 bg-[#050914] p-4 font-mono text-xs leading-relaxed text-slate-200">
            {sandbox.recentCommands.map((entry) => (
              <div key={entry.id} className="mb-3 last:mb-0">
                <div className="text-[#22C55E]">
                  cyberlab-analyst@{sandbox.hostname}:~$ <span className="text-white">{entry.commandText}</span>
                </div>
                <pre
                  className={`mt-1 whitespace-pre-wrap break-words ${
                    entry.exitCode === 0 ? 'text-slate-300' : 'text-red-400'
                  }`}
                >
                  {entry.outputText}
                </pre>
              </div>
            ))}
          </div>

          {/* Command Prompt Input */}
          <form onSubmit={handleExec} className="flex gap-2">
            <div className="relative flex-1">
              <Terminal className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-[#22C55E]" />
              <input
                type="text"
                value={command}
                onChange={(e) => setCommand(e.target.value)}
                placeholder="Type a command (e.g. help, ls, cat /etc/firewall/rules.conf, verify-acl)..."
                className="w-full rounded-lg border border-cl bg-[#050914] py-2 pl-9 pr-3 font-mono text-xs text-white placeholder:text-slate-500 focus:border-[#8B5CF6] focus:outline-none"
              />
            </div>
            <button
              type="submit"
              disabled={!command.trim() || execMutation.isPending}
              className="rounded-lg bg-[#8B5CF6] px-4 py-2 text-xs font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-50"
            >
              {execMutation.isPending ? 'Running...' : 'Run'}
            </button>
          </form>
        </div>
      )}
    </div>
  );
}
