import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Bot, MessageSquarePlus, Send, Sparkles, Trash2, User } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { LoadingSpinner } from '../../../components/ui/FeedbackStates';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import {
  createTutorConversation,
  deleteTutorConversation,
  fetchTutorConversation,
  fetchTutorConversations,
  sendTutorMessage,
} from '../api/tutorApi';

const TOPICS = [
  'General',
  'Network Security',
  'OWASP Top 10',
  'JWT & Auth Hardening',
  'Cloud IAM & RBAC',
] as const;

const QUICK_PROMPTS = [
  'How do I prevent SQL Injection in ASP.NET Core and EF Core?',
  'Why should refresh tokens be stored in HttpOnly SameSite=Strict cookies?',
  'How should I design a deny-by-default firewall ACL for SSH and SQL Server?',
  'What are best practices for least-privilege RBAC and admin audit logging?',
];

export function TutorPage() {
  const queryClient = useQueryClient();
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [topic, setTopic] = useState<string>('General');
  const [input, setInput] = useState('');
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const listQuery = useQuery({
    queryKey: ['tutor-conversations'],
    queryFn: fetchTutorConversations,
  });

  const activeId = selectedId ?? listQuery.data?.[0]?.id ?? null;

  const detailQuery = useQuery({
    queryKey: ['tutor-conversation', activeId],
    queryFn: () => fetchTutorConversation(activeId!),
    enabled: Boolean(activeId),
  });

  const createMutation = useMutation({
    mutationFn: (initialPrompt?: string) =>
      createTutorConversation({
        topic,
        initialPrompt,
      }),
    onSuccess: (created) => {
      setErrorMsg(null);
      setSelectedId(created.id);
      queryClient.setQueryData(['tutor-conversation', created.id], created);
      queryClient.invalidateQueries({ queryKey: ['tutor-conversations'] });
    },
    onError: (err) => setErrorMsg(extractApiErrorMessage(err)),
  });

  const sendMutation = useMutation({
    mutationFn: async (promptText: string) => {
      if (!activeId) {
        const created = await createTutorConversation({ topic, initialPrompt: promptText });
        return { kind: 'created' as const, created };
      }
      const res = await sendTutorMessage(activeId, promptText);
      return { kind: 'sent' as const, res };
    },
    onSuccess: (outcome) => {
      setErrorMsg(null);
      setInput('');
      if (outcome.kind === 'created') {
        setSelectedId(outcome.created.id);
        queryClient.setQueryData(['tutor-conversation', outcome.created.id], outcome.created);
      } else {
        queryClient.invalidateQueries({ queryKey: ['tutor-conversation', outcome.res.conversationId] });
      }
      queryClient.invalidateQueries({ queryKey: ['tutor-conversations'] });
    },
    onError: (err) => setErrorMsg(extractApiErrorMessage(err)),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => deleteTutorConversation(id),
    onSuccess: (_, deletedId) => {
      if (activeId === deletedId) {
        setSelectedId(null);
      }
      queryClient.invalidateQueries({ queryKey: ['tutor-conversations'] });
    },
  });

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    const trimmed = input.trim();
    if (!trimmed || sendMutation.isPending) return;
    sendMutation.mutate(trimmed);
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-[#8B5CF6]/15 text-[#8B5CF6]">
            <Bot className="h-5 w-5" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-cl-text">AI Cybersecurity Tutor</h1>
            <p className="text-sm text-cl-secondary">
              Context-aware defensive mentoring backed by your live CyberLab AI progress.
            </p>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <select
            aria-label="Tutor topic"
            value={topic}
            onChange={(e) => setTopic(e.target.value)}
            className="rounded-lg border border-cl bg-cl-card px-3 py-2 text-xs font-medium text-cl-text focus:border-[#8B5CF6] focus:outline-none"
          >
            {TOPICS.map((t) => (
              <option key={t} value={t}>
                {t}
              </option>
            ))}
          </select>
          <button
            type="button"
            disabled={createMutation.isPending}
            onClick={() => createMutation.mutate(undefined)}
            className="inline-flex items-center gap-1.5 rounded-lg bg-[#8B5CF6] px-3.5 py-2 text-xs font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-60"
          >
            <MessageSquarePlus className="h-4 w-4" />
            New Session
          </button>
        </div>
      </div>

      {errorMsg && (
        <div className="rounded-lg border border-red-500/30 bg-red-500/10 px-4 py-2.5 text-xs text-red-300">
          {errorMsg}
        </div>
      )}

      <div className="grid gap-4 lg:grid-cols-12">
        {/* Conversation Sidebar */}
        <aside className="rounded-xl border border-cl bg-cl-card p-3 lg:col-span-4 xl:col-span-3">
          <p className="mb-2 px-2 text-xs font-semibold uppercase tracking-wider text-cl-secondary">
            Saved Sessions
          </p>
          {listQuery.isLoading ? (
            <LoadingSpinner label="Loading sessions..." />
          ) : !listQuery.data || listQuery.data.length === 0 ? (
            <p className="px-2 py-6 text-center text-xs text-cl-secondary">
              No tutor sessions yet. Start a new session or ask a question below.
            </p>
          ) : (
            <div className="space-y-1.5">
              {listQuery.data.map((conv) => {
                const isSelected = conv.id === activeId;
                return (
                  <div
                    key={conv.id}
                    className={`group flex items-start justify-between gap-2 rounded-lg p-2.5 transition-colors ${
                      isSelected
                        ? 'bg-[#8B5CF6]/15 text-cl-text'
                        : 'hover:bg-cl-elevated text-cl-secondary'
                    }`}
                  >
                    <button
                      type="button"
                      onClick={() => setSelectedId(conv.id)}
                      className="min-w-0 flex-1 text-left"
                    >
                      <p className="truncate text-xs font-semibold text-cl-text">{conv.title}</p>
                      <p className="mt-0.5 text-[11px] text-cl-secondary">
                        {conv.topic} • {conv.messageCount} msgs
                      </p>
                    </button>
                    <button
                      type="button"
                      aria-label="Delete session"
                      onClick={() => deleteMutation.mutate(conv.id)}
                      className="rounded p-1 text-cl-secondary opacity-70 hover:bg-red-500/15 hover:text-red-400"
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </button>
                  </div>
                );
              })}
            </div>
          )}
        </aside>

        {/* Chat Area */}
        <section className="flex min-h-[520px] flex-col rounded-xl border border-cl bg-cl-card lg:col-span-8 xl:col-span-9">
          <div className="flex-1 space-y-4 overflow-y-auto p-5">
            {detailQuery.isLoading ? (
              <LoadingSpinner label="Loading conversation..." />
            ) : !detailQuery.data ? (
              <div className="flex h-full flex-col items-center justify-center py-8 text-center">
                <Sparkles className="h-9 w-9 text-[#8B5CF6]" />
                <h2 className="mt-3 text-base font-bold text-cl-text">
                  Ask Your Defensive Security Mentor
                </h2>
                <p className="mt-1 max-w-md text-xs text-cl-secondary">
                  Pick a starter question or type any cybersecurity question below. Conversations are
                  saved to your CyberLab AI workspace.
                </p>
                <div className="mt-5 grid w-full max-w-xl gap-2 sm:grid-cols-2">
                  {QUICK_PROMPTS.map((qp) => (
                    <button
                      key={qp}
                      type="button"
                      disabled={sendMutation.isPending}
                      onClick={() => sendMutation.mutate(qp)}
                      className="rounded-lg border border-cl bg-cl-bg p-3 text-left text-xs text-cl-text transition-colors hover:border-[#8B5CF6]"
                    >
                      {qp}
                    </button>
                  ))}
                </div>
              </div>
            ) : (
              detailQuery.data.messages.map((msg) => {
                const isUser = msg.role === 'user';
                return (
                  <div
                    key={msg.id}
                    className={`flex gap-3 ${isUser ? 'justify-end' : 'justify-start'}`}
                  >
                    {!isUser && (
                      <div className="mt-1 flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#8B5CF6]/15 text-[#8B5CF6]">
                        <Bot className="h-4 w-4" />
                      </div>
                    )}
                    <div
                      className={`max-w-[82%] rounded-xl px-4 py-3 text-sm ${
                        isUser
                          ? 'bg-[#8B5CF6] text-white'
                          : 'border border-cl bg-cl-bg text-cl-text'
                      }`}
                    >
                      <div className="whitespace-pre-wrap leading-relaxed">{msg.content}</div>
                      <p
                        className={`mt-1.5 text-[10px] ${
                          isUser ? 'text-white/75' : 'text-cl-secondary'
                        }`}
                      >
                        {isUser ? 'You' : msg.modelUsed} •{' '}
                        {new Date(msg.sentAtUtc).toLocaleTimeString()}
                      </p>
                    </div>
                    {isUser && (
                      <div className="mt-1 flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#22C55E]/15 text-[#22C55E]">
                        <User className="h-4 w-4" />
                      </div>
                    )}
                  </div>
                );
              })
            )}
          </div>

          <form onSubmit={handleSubmit} className="border-t border-cl p-3">
            <div className="flex gap-2">
              <input
                type="text"
                value={input}
                onChange={(e) => setInput(e.target.value)}
                placeholder="Ask about OWASP Top 10, firewall ACLs, JWT/CSRF security, or lab concepts..."
                className="flex-1 rounded-lg border border-cl bg-cl-bg px-3.5 py-2.5 text-sm text-cl-text placeholder:text-cl-secondary focus:border-[#8B5CF6] focus:outline-none"
              />
              <button
                type="submit"
                disabled={!input.trim() || sendMutation.isPending}
                className="inline-flex items-center gap-1.5 rounded-lg bg-[#8B5CF6] px-4 py-2.5 text-sm font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-50"
              >
                <Send className="h-4 w-4" />
                {sendMutation.isPending ? 'Thinking...' : 'Send'}
              </button>
            </div>
          </form>
        </section>
      </div>
    </div>
  );
}
