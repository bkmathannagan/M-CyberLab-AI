import { useMutation, useQueryClient } from '@tanstack/react-query';
import { BookOpen, ClipboardCheck, GraduationCap, Plus, Terminal, Trash2 } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { Card } from '../../../components/ui/Card';
import { apiClient, extractApiErrorMessage } from '../../../lib/apiClient';

interface DraftQuestion {
  prompt: string;
  optionA: string;
  optionB: string;
  optionC: string;
  optionD: string;
  correctOption: 'A' | 'B' | 'C' | 'D';
  explanation: string;
}

interface DraftTask {
  title: string;
  instructions: string;
  hint: string;
  requiresFlag: boolean;
  expectedFlag: string;
  points: number;
}

export function InstructorStudioPage() {
  const queryClient = useQueryClient();
  const [activeTab, setActiveTab] = useState<'quiz' | 'lab'>('quiz');
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  // Quiz form state
  const [quizTitle, setQuizTitle] = useState('');
  const [quizDesc, setQuizDesc] = useState('');
  const [quizCategory, setQuizCategory] = useState('Web Security');
  const [quizDifficulty, setQuizDifficulty] = useState<'Beginner' | 'Intermediate' | 'Advanced'>('Beginner');
  const [passingScore, setPassingScore] = useState(70);
  const [timeLimit, setTimeLimit] = useState(15);
  const [questions, setQuestions] = useState<DraftQuestion[]>([
    {
      prompt: '',
      optionA: '',
      optionB: '',
      optionC: '',
      optionD: '',
      correctOption: 'A',
      explanation: '',
    },
  ]);

  // Practice Lab form state
  const [labTitle, setLabTitle] = useState('');
  const [labSummary, setLabSummary] = useState('');
  const [labScenario, setLabScenario] = useState('# Scenario\nDescribe the defensive challenge and environment here.');
  const [labCategory, setLabCategory] = useState('Network Defense');
  const [labDifficulty, setLabDifficulty] = useState<'Beginner' | 'Intermediate' | 'Advanced'>('Beginner');
  const [labMinutes, setLabMinutes] = useState(25);
  const [tasks, setTasks] = useState<DraftTask[]>([
    {
      title: '',
      instructions: '',
      hint: '',
      requiresFlag: false,
      expectedFlag: '',
      points: 50,
    },
  ]);

  const createQuizMutation = useMutation({
    mutationFn: async () => {
      const { data } = await apiClient.post('/v1/quizzes', {
        title: quizTitle.trim(),
        description: quizDesc.trim(),
        category: quizCategory.trim(),
        difficulty: quizDifficulty,
        passingScorePercentage: passingScore,
        timeLimitMinutes: timeLimit,
        isPublished: true,
        questions: questions.map((q, idx) => ({
          orderIndex: idx + 1,
          prompt: q.prompt.trim(),
          optionA: q.optionA.trim(),
          optionB: q.optionB.trim(),
          optionC: q.optionC.trim(),
          optionD: q.optionD.trim(),
          correctOption: q.correctOption,
          explanation: q.explanation.trim(),
        })),
      });
      return data;
    },
    onSuccess: () => {
      setBanner({ type: 'success', text: `Published quiz "${quizTitle}" successfully!` });
      setQuizTitle('');
      setQuizDesc('');
      setQuestions([
        {
          prompt: '',
          optionA: '',
          optionB: '',
          optionC: '',
          optionD: '',
          correctOption: 'A',
          explanation: '',
        },
      ]);
      queryClient.invalidateQueries({ queryKey: ['quizzes'] });
    },
    onError: (err) => setBanner({ type: 'error', text: extractApiErrorMessage(err) }),
  });

  const createLabMutation = useMutation({
    mutationFn: async () => {
      const { data } = await apiClient.post('/v1/labs', {
        title: labTitle.trim(),
        summary: labSummary.trim(),
        scenarioMarkdown: labScenario.trim(),
        category: labCategory.trim(),
        difficulty: labDifficulty,
        estimatedMinutes: labMinutes,
        isPublished: true,
        tasks: tasks.map((t, idx) => ({
          orderIndex: idx + 1,
          title: t.title.trim(),
          instructions: t.instructions.trim(),
          hint: t.hint.trim() || null,
          requiresFlag: t.requiresFlag,
          expectedFlag: t.requiresFlag ? t.expectedFlag.trim() : null,
          points: t.points,
        })),
      });
      return data;
    },
    onSuccess: () => {
      setBanner({ type: 'success', text: `Published practice lab "${labTitle}" successfully!` });
      setLabTitle('');
      setLabSummary('');
      setTasks([
        {
          title: '',
          instructions: '',
          hint: '',
          requiresFlag: false,
          expectedFlag: '',
          points: 50,
        },
      ]);
      queryClient.invalidateQueries({ queryKey: ['labs'] });
    },
    onError: (err) => setBanner({ type: 'error', text: extractApiErrorMessage(err) }),
  });

  const handleQuizSubmit = (e: FormEvent) => {
    e.preventDefault();
    setBanner(null);
    createQuizMutation.mutate();
  };

  const handleLabSubmit = (e: FormEvent) => {
    e.preventDefault();
    setBanner(null);
    createLabMutation.mutate();
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-3">
          <div className="rounded-xl bg-[#8B5CF6]/15 p-2.5 text-[#8B5CF6]">
            <GraduationCap className="h-5 w-5" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-cl-text">Instructor Studio</h1>
            <p className="text-sm text-cl-secondary">
              Author and publish cybersecurity quizzes, virtual practice labs, and courses.
            </p>
          </div>
        </div>
        <Link
          to="/courses"
          className="inline-flex items-center gap-1.5 rounded-lg border border-cl bg-cl-card px-3.5 py-2 text-xs font-semibold text-cl-text hover:border-[#8B5CF6]"
        >
          <BookOpen className="h-4 w-4 text-[#8B5CF6]" /> Manage Courses & Lessons
        </Link>
      </div>

      {banner && (
        <div
          className={`rounded-lg border px-4 py-3 text-xs font-medium ${
            banner.type === 'success'
              ? 'border-[#22C55E]/30 bg-[#22C55E]/10 text-[#22C55E]'
              : 'border-red-500/30 bg-red-500/10 text-red-300'
          }`}
        >
          {banner.text}
        </div>
      )}

      {/* Tabs */}
      <div className="flex gap-2 border-b border-cl pb-2">
        <button
          type="button"
          onClick={() => setActiveTab('quiz')}
          className={`inline-flex items-center gap-2 rounded-lg px-4 py-2 text-xs font-semibold transition-colors ${
            activeTab === 'quiz'
              ? 'bg-[#8B5CF6] text-white'
              : 'bg-cl-card text-cl-secondary hover:text-cl-text'
          }`}
        >
          <ClipboardCheck className="h-4 w-4" /> Create Quiz
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('lab')}
          className={`inline-flex items-center gap-2 rounded-lg px-4 py-2 text-xs font-semibold transition-colors ${
            activeTab === 'lab'
              ? 'bg-[#8B5CF6] text-white'
              : 'bg-cl-card text-cl-secondary hover:text-cl-text'
          }`}
        >
          <Terminal className="h-4 w-4" /> Create Practice Lab
        </button>
      </div>

      {activeTab === 'quiz' ? (
        <form onSubmit={handleQuizSubmit} className="space-y-5">
          <Card className="grid gap-4 sm:grid-cols-2">
            <div className="sm:col-span-2">
              <label className="mb-1 block text-xs font-semibold text-cl-text">Quiz Title</label>
              <input
                required
                value={quizTitle}
                onChange={(e) => setQuizTitle(e.target.value)}
                placeholder="e.g. Zero-Trust Identity & JWT Defense"
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text focus:border-[#8B5CF6] focus:outline-none"
              />
            </div>
            <div className="sm:col-span-2">
              <label className="mb-1 block text-xs font-semibold text-cl-text">Description</label>
              <textarea
                required
                rows={2}
                value={quizDesc}
                onChange={(e) => setQuizDesc(e.target.value)}
                placeholder="Summarize what this assessment validates..."
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text focus:border-[#8B5CF6] focus:outline-none"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-cl-text">Category</label>
              <input
                required
                value={quizCategory}
                onChange={(e) => setQuizCategory(e.target.value)}
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text focus:border-[#8B5CF6] focus:outline-none"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-cl-text">Difficulty</label>
              <select
                value={quizDifficulty}
                onChange={(e) => setQuizDifficulty(e.target.value as 'Beginner' | 'Intermediate' | 'Advanced')}
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text focus:border-[#8B5CF6] focus:outline-none"
              >
                <option value="Beginner">Beginner</option>
                <option value="Intermediate">Intermediate</option>
                <option value="Advanced">Advanced</option>
              </select>
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-cl-text">Passing Score (%)</label>
              <input
                type="number"
                min={1}
                max={100}
                value={passingScore}
                onChange={(e) => setPassingScore(Number(e.target.value))}
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text focus:border-[#8B5CF6] focus:outline-none"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-cl-text">Time Limit (min)</label>
              <input
                type="number"
                min={1}
                max={240}
                value={timeLimit}
                onChange={(e) => setTimeLimit(Number(e.target.value))}
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text focus:border-[#8B5CF6] focus:outline-none"
              />
            </div>
          </Card>

          <div className="space-y-4">
            <div className="flex items-center justify-between">
              <h2 className="text-sm font-bold text-cl-text">Questions ({questions.length})</h2>
              <button
                type="button"
                onClick={() =>
                  setQuestions((prev) => [
                    ...prev,
                    {
                      prompt: '',
                      optionA: '',
                      optionB: '',
                      optionC: '',
                      optionD: '',
                      correctOption: 'A',
                      explanation: '',
                    },
                  ])
                }
                className="inline-flex items-center gap-1 rounded-lg border border-cl bg-cl-card px-3 py-1.5 text-xs font-semibold text-[#8B5CF6] hover:border-[#8B5CF6]"
              >
                <Plus className="h-3.5 w-3.5" /> Add Question
              </button>
            </div>

            {questions.map((q, idx) => (
              <Card key={idx} className="space-y-3">
                <div className="flex items-center justify-between">
                  <span className="text-xs font-bold text-[#8B5CF6]">Question {idx + 1}</span>
                  {questions.length > 1 && (
                    <button
                      type="button"
                      onClick={() => setQuestions((prev) => prev.filter((_, i) => i !== idx))}
                      className="text-xs text-red-400 hover:underline"
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </button>
                  )}
                </div>
                <input
                  required
                  value={q.prompt}
                  onChange={(e) =>
                    setQuestions((prev) =>
                      prev.map((item, i) => (i === idx ? { ...item, prompt: e.target.value } : item)),
                    )
                  }
                  placeholder="Enter question prompt..."
                  className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text"
                />
                <div className="grid gap-2 sm:grid-cols-2">
                  {(['optionA', 'optionB', 'optionC', 'optionD'] as const).map((field, fIdx) => (
                    <input
                      key={field}
                      required
                      value={q[field]}
                      onChange={(e) =>
                        setQuestions((prev) =>
                          prev.map((item, i) => (i === idx ? { ...item, [field]: e.target.value } : item)),
                        )
                      }
                      placeholder={`Option ${String.fromCharCode(65 + fIdx)}`}
                      className="rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text"
                    />
                  ))}
                </div>
                <div className="grid gap-2 sm:grid-cols-3">
                  <select
                    value={q.correctOption}
                    onChange={(e) =>
                      setQuestions((prev) =>
                        prev.map((item, i) =>
                          i === idx ? { ...item, correctOption: e.target.value as 'A' | 'B' | 'C' | 'D' } : item,
                        ),
                      )
                    }
                    className="rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text"
                  >
                    <option value="A">Correct: Option A</option>
                    <option value="B">Correct: Option B</option>
                    <option value="C">Correct: Option C</option>
                    <option value="D">Correct: Option D</option>
                  </select>
                  <input
                    value={q.explanation}
                    onChange={(e) =>
                      setQuestions((prev) =>
                        prev.map((item, i) => (i === idx ? { ...item, explanation: e.target.value } : item)),
                      )
                    }
                    placeholder="Explanation shown after grading..."
                    className="rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text sm:col-span-2"
                  />
                </div>
              </Card>
            ))}
          </div>

          <button
            type="submit"
            disabled={createQuizMutation.isPending}
            className="rounded-lg bg-[#8B5CF6] px-5 py-2.5 text-sm font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-50"
          >
            {createQuizMutation.isPending ? 'Publishing...' : 'Publish Quiz'}
          </button>
        </form>
      ) : (
        <form onSubmit={handleLabSubmit} className="space-y-5">
          <Card className="grid gap-4 sm:grid-cols-2">
            <div className="sm:col-span-2">
              <label className="mb-1 block text-xs font-semibold text-cl-text">Lab Title</label>
              <input
                required
                value={labTitle}
                onChange={(e) => setLabTitle(e.target.value)}
                placeholder="e.g. Cloud IAM Least-Privilege Audit"
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text"
              />
            </div>
            <div className="sm:col-span-2">
              <label className="mb-1 block text-xs font-semibold text-cl-text">Summary</label>
              <input
                required
                value={labSummary}
                onChange={(e) => setLabSummary(e.target.value)}
                placeholder="One-line summary shown in the Practice Labs catalog"
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text"
              />
            </div>
            <div className="sm:col-span-2">
              <label className="mb-1 block text-xs font-semibold text-cl-text">Scenario Briefing (Markdown)</label>
              <textarea
                required
                rows={4}
                value={labScenario}
                onChange={(e) => setLabScenario(e.target.value)}
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 font-mono text-xs text-cl-text"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-cl-text">Category</label>
              <input
                required
                value={labCategory}
                onChange={(e) => setLabCategory(e.target.value)}
                className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text"
              />
            </div>
            <div className="grid grid-cols-2 gap-2">
              <div>
                <label className="mb-1 block text-xs font-semibold text-cl-text">Difficulty</label>
                <select
                  value={labDifficulty}
                  onChange={(e) => setLabDifficulty(e.target.value as 'Beginner' | 'Intermediate' | 'Advanced')}
                  className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text"
                >
                  <option value="Beginner">Beginner</option>
                  <option value="Intermediate">Intermediate</option>
                  <option value="Advanced">Advanced</option>
                </select>
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-cl-text">Est. Minutes</label>
                <input
                  type="number"
                  min={5}
                  max={600}
                  value={labMinutes}
                  onChange={(e) => setLabMinutes(Number(e.target.value))}
                  className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-sm text-cl-text"
                />
              </div>
            </div>
          </Card>

          <div className="space-y-4">
            <div className="flex items-center justify-between">
              <h2 className="text-sm font-bold text-cl-text">Lab Objectives ({tasks.length})</h2>
              <button
                type="button"
                onClick={() =>
                  setTasks((prev) => [
                    ...prev,
                    {
                      title: '',
                      instructions: '',
                      hint: '',
                      requiresFlag: false,
                      expectedFlag: '',
                      points: 50,
                    },
                  ])
                }
                className="inline-flex items-center gap-1 rounded-lg border border-cl bg-cl-card px-3 py-1.5 text-xs font-semibold text-[#8B5CF6] hover:border-[#8B5CF6]"
              >
                <Plus className="h-3.5 w-3.5" /> Add Objective
              </button>
            </div>

            {tasks.map((task, idx) => (
              <Card key={idx} className="space-y-3">
                <div className="flex items-center justify-between">
                  <span className="text-xs font-bold text-[#8B5CF6]">Objective {idx + 1}</span>
                  {tasks.length > 1 && (
                    <button
                      type="button"
                      onClick={() => setTasks((prev) => prev.filter((_, i) => i !== idx))}
                      className="text-xs text-red-400"
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </button>
                  )}
                </div>
                <div className="grid gap-2 sm:grid-cols-3">
                  <input
                    required
                    value={task.title}
                    onChange={(e) =>
                      setTasks((prev) =>
                        prev.map((item, i) => (i === idx ? { ...item, title: e.target.value } : item)),
                      )
                    }
                    placeholder="Objective title"
                    className="rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text sm:col-span-2"
                  />
                  <input
                    type="number"
                    min={5}
                    max={500}
                    value={task.points}
                    onChange={(e) =>
                      setTasks((prev) =>
                        prev.map((item, i) => (i === idx ? { ...item, points: Number(e.target.value) } : item)),
                      )
                    }
                    placeholder="Points"
                    className="rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text"
                  />
                </div>
                <textarea
                  required
                  rows={2}
                  value={task.instructions}
                  onChange={(e) =>
                    setTasks((prev) =>
                      prev.map((item, i) => (i === idx ? { ...item, instructions: e.target.value } : item)),
                    )
                  }
                  placeholder="Step-by-step instructions..."
                  className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text"
                />
                <div className="grid gap-2 sm:grid-cols-2">
                  <input
                    value={task.hint}
                    onChange={(e) =>
                      setTasks((prev) =>
                        prev.map((item, i) => (i === idx ? { ...item, hint: e.target.value } : item)),
                      )
                    }
                    placeholder="Optional hint"
                    className="rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text"
                  />
                  <label className="flex items-center gap-2 text-xs text-cl-text">
                    <input
                      type="checkbox"
                      checked={task.requiresFlag}
                      onChange={(e) =>
                        setTasks((prev) =>
                          prev.map((item, i) =>
                            i === idx ? { ...item, requiresFlag: e.target.checked } : item,
                          ),
                        )
                      }
                    />
                    Requires Flag Verification (stored as SHA-256 hash)
                  </label>
                </div>
                {task.requiresFlag && (
                  <input
                    required
                    value={task.expectedFlag}
                    onChange={(e) =>
                      setTasks((prev) =>
                        prev.map((item, i) => (i === idx ? { ...item, expectedFlag: e.target.value } : item)),
                      )
                    }
                    placeholder="Expected flag e.g. CYBERLAB{least-privilege}"
                    className="w-full rounded-lg border border-cl bg-cl-bg px-3 py-2 font-mono text-xs text-cl-text"
                  />
                )}
              </Card>
            ))}
          </div>

          <button
            type="submit"
            disabled={createLabMutation.isPending}
            className="rounded-lg bg-[#8B5CF6] px-5 py-2.5 text-sm font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-50"
          >
            {createLabMutation.isPending ? 'Publishing...' : 'Publish Practice Lab'}
          </button>
        </form>
      )}
    </div>
  );
}
