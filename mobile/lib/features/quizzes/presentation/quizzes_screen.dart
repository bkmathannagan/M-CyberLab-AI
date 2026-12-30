import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/i18n/app_strings.dart';
import '../../../core/theme/app_theme.dart';
import '../data/quizzes_repository.dart';

class QuizzesScreen extends ConsumerWidget {
  const QuizzesScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = ref.watch(stringsProvider);
    final quizzesAsync = ref.watch(quizzesCatalogProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(strings.navQuizzes),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: () => ref.invalidate(quizzesCatalogProvider),
          ),
        ],
      ),
      body: quizzesAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (err, _) => Center(
          child: Padding(
            padding: const EdgeInsets.all(24),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text('$err', textAlign: TextAlign.center),
                const SizedBox(height: 12),
                FilledButton(
                  onPressed: () => ref.invalidate(quizzesCatalogProvider),
                  child: Text(strings.retry),
                ),
              ],
            ),
          ),
        ),
        data: (quizzes) {
          if (quizzes.isEmpty) {
            return const Center(child: Text('No quizzes published yet.'));
          }
          return RefreshIndicator(
            onRefresh: () async => ref.invalidate(quizzesCatalogProvider),
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: quizzes.length,
              separatorBuilder: (_, _) => const SizedBox(height: 12),
              itemBuilder: (context, index) {
                final quiz = quizzes[index];
                return Card(
                  child: InkWell(
                    borderRadius: BorderRadius.circular(12),
                    onTap: () => context.push('/quizzes/${quiz.id}'),
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Chip(
                                label: Text(quiz.category, style: const TextStyle(fontSize: 11)),
                                visualDensity: VisualDensity.compact,
                              ),
                              Text(
                                quiz.hasPassed ? 'Passed' : quiz.difficulty,
                                style: TextStyle(
                                  fontWeight: FontWeight.w600,
                                  color: quiz.hasPassed
                                      ? CyberLabColors.accent
                                      : CyberLabColors.primary,
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 8),
                          Text(
                            quiz.title,
                            style: Theme.of(context)
                                .textTheme
                                .titleMedium
                                ?.copyWith(fontWeight: FontWeight.bold),
                          ),
                          const SizedBox(height: 4),
                          Text(
                            quiz.description,
                            maxLines: 2,
                            overflow: TextOverflow.ellipsis,
                          ),
                          const SizedBox(height: 12),
                          Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Text(
                                '${quiz.questionCount} Qs • ${quiz.timeLimitMinutes} min • Pass ${quiz.passingScorePercentage}%',
                                style: Theme.of(context).textTheme.bodySmall,
                              ),
                              if (quiz.bestScorePercentage != null)
                                Text(
                                  'Best: ${quiz.bestScorePercentage!.round()}%',
                                  style: const TextStyle(
                                    color: CyberLabColors.accent,
                                    fontWeight: FontWeight.w600,
                                    fontSize: 12,
                                  ),
                                ),
                            ],
                          ),
                        ],
                      ),
                    ),
                  ),
                );
              },
            ),
          );
        },
      ),
    );
  }
}
