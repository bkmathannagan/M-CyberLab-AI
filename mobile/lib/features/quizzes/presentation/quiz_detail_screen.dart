import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../dashboard/data/dashboard_repository.dart';
import '../data/quizzes_repository.dart';
import '../domain/entities/quiz_models.dart';

class QuizDetailScreen extends ConsumerStatefulWidget {
  const QuizDetailScreen({super.key, required this.quizId});

  final String quizId;

  @override
  ConsumerState<QuizDetailScreen> createState() => _QuizDetailScreenState();
}

class _QuizDetailScreenState extends ConsumerState<QuizDetailScreen> {
  final Map<String, String> _selected = {};
  QuizAttemptResult? _result;
  bool _submitting = false;

  Future<void> _submit() async {
    setState(() => _submitting = true);
    try {
      final res = await ref
          .read(quizzesRepositoryProvider)
          .submitAttempt(widget.quizId, _selected);
      ref.invalidate(quizDetailProvider(widget.quizId));
      ref.invalidate(quizzesCatalogProvider);
      ref.invalidate(dashboardSummaryProvider);
      if (mounted) {
        setState(() => _result = res);
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final quizAsync = ref.watch(quizDetailProvider(widget.quizId));

    return Scaffold(
      appBar: AppBar(title: const Text('Assessment')),
      body: quizAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (err, _) => Center(child: Text('$err')),
        data: (quiz) {
          final reviewByQuestionId = {
            for (final r in _result?.review ?? const <QuestionReview>[]) r.questionId: r,
          };
          final allAnswered = quiz.questions.isNotEmpty &&
              quiz.questions.every((q) => _selected.containsKey(q.id));

          return ListView(
            padding: const EdgeInsets.all(16),
            children: [
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        quiz.title,
                        style: Theme.of(context)
                            .textTheme
                            .titleLarge
                            ?.copyWith(fontWeight: FontWeight.bold),
                      ),
                      const SizedBox(height: 6),
                      Text(quiz.description),
                      const SizedBox(height: 8),
                      Text(
                        '${quiz.questions.length} questions • Pass ${quiz.passingScorePercentage}% • ${quiz.timeLimitMinutes} min',
                        style: Theme.of(context).textTheme.bodySmall,
                      ),
                    ],
                  ),
                ),
              ),
              if (_result != null) ...[
                const SizedBox(height: 12),
                Card(
                  color: _result!.passed
                      ? CyberLabColors.accent.withValues(alpha: 0.15)
                      : Colors.amber.withValues(alpha: 0.15),
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Expanded(
                          child: Text(
                            '${_result!.passed ? 'Passed!' : 'Keep Practicing'} — '
                            '${_result!.scorePercentage.round()}% (${_result!.correctAnswers}/${_result!.totalQuestions})',
                            style: const TextStyle(fontWeight: FontWeight.bold),
                          ),
                        ),
                        TextButton(
                          onPressed: () {
                            setState(() {
                              _result = null;
                              _selected.clear();
                            });
                          },
                          child: const Text('Retake'),
                        ),
                      ],
                    ),
                  ),
                ),
              ],
              const SizedBox(height: 12),
              ...quiz.questions.map((q) {
                final options = [
                  ('A', q.optionA),
                  ('B', q.optionB),
                  ('C', q.optionC),
                  ('D', q.optionD),
                ];
                final review = reviewByQuestionId[q.id];

                return Card(
                  margin: const EdgeInsets.only(bottom: 12),
                  child: Padding(
                    padding: const EdgeInsets.all(14),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Q${q.orderIndex}. ${q.prompt}',
                          style: const TextStyle(fontWeight: FontWeight.w600),
                        ),
                        const SizedBox(height: 10),
                        ...options.map((entry) {
                          final key = entry.$1;
                          final text = entry.$2;
                          final isSelected = _selected[q.id] == key;
                          final isCorrectOpt = review?.correctOption == key;

                          return Padding(
                            padding: const EdgeInsets.only(bottom: 6),
                            child: OutlinedButton(
                              style: OutlinedButton.styleFrom(
                                alignment: Alignment.centerLeft,
                                side: BorderSide(
                                  color: review != null
                                      ? (isCorrectOpt
                                          ? CyberLabColors.accent
                                          : isSelected
                                              ? Colors.red
                                              : Colors.grey)
                                      : (isSelected ? CyberLabColors.primary : Colors.grey),
                                  width: isSelected || isCorrectOpt ? 2 : 1,
                                ),
                              ),
                              onPressed: _result != null
                                  ? null
                                  : () => setState(() => _selected[q.id] = key),
                              child: Padding(
                                padding: const EdgeInsets.symmetric(vertical: 8),
                                child: Text('$key. $text'),
                              ),
                            ),
                          );
                        }),
                        if (review != null && review.explanation.isNotEmpty) ...[
                          const SizedBox(height: 6),
                          Text(
                            'Explanation: ${review.explanation}',
                            style: Theme.of(context).textTheme.bodySmall,
                          ),
                        ],
                      ],
                    ),
                  ),
                );
              }),
              if (_result == null)
                SizedBox(
                  width: double.infinity,
                  child: FilledButton(
                    onPressed: (!allAnswered || _submitting) ? null : _submit,
                    child: Text(_submitting ? 'Grading...' : 'Submit Quiz'),
                  ),
                ),
            ],
          );
        },
      ),
    );
  }
}
