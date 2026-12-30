import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/i18n/app_strings.dart';
import '../../../core/theme/app_theme.dart';
import '../data/labs_repository.dart';

class LabsScreen extends ConsumerWidget {
  const LabsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = ref.watch(stringsProvider);
    final labsAsync = ref.watch(labsCatalogProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(strings.navLabs),
        actions: [
          IconButton(
            tooltip: strings.navTutor,
            icon: const Icon(Icons.smart_toy_outlined),
            onPressed: () => context.push('/tutor'),
          ),
          TextButton.icon(
            onPressed: () => context.push('/quizzes'),
            icon: const Icon(Icons.quiz_outlined, size: 18),
            label: Text(strings.navQuizzes),
          ),
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: () => ref.invalidate(labsCatalogProvider),
          ),
        ],
      ),
      body: labsAsync.when(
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
                  onPressed: () => ref.invalidate(labsCatalogProvider),
                  child: Text(strings.retry),
                ),
              ],
            ),
          ),
        ),
        data: (labs) {
          if (labs.isEmpty) {
            return const Center(child: Text('No practice labs published yet.'));
          }
          return RefreshIndicator(
            onRefresh: () async => ref.invalidate(labsCatalogProvider),
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: labs.length,
              separatorBuilder: (_, _) => const SizedBox(height: 12),
              itemBuilder: (context, index) {
                final lab = labs[index];
                return Card(
                  child: InkWell(
                    borderRadius: BorderRadius.circular(12),
                    onTap: () => context.push('/labs/${lab.id}'),
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Chip(
                                label: Text(lab.category, style: const TextStyle(fontSize: 11)),
                                visualDensity: VisualDensity.compact,
                              ),
                              Text(
                                lab.isCompleted
                                    ? 'Completed'
                                    : lab.isStarted
                                        ? '${lab.progressPercentage}%'
                                        : lab.difficulty,
                                style: TextStyle(
                                  fontWeight: FontWeight.w600,
                                  color: lab.isCompleted
                                      ? CyberLabColors.accent
                                      : CyberLabColors.primary,
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 8),
                          Text(
                            lab.title,
                            style: Theme.of(context)
                                .textTheme
                                .titleMedium
                                ?.copyWith(fontWeight: FontWeight.bold),
                          ),
                          const SizedBox(height: 4),
                          Text(
                            lab.summary,
                            maxLines: 2,
                            overflow: TextOverflow.ellipsis,
                          ),
                          const SizedBox(height: 12),
                          LinearProgressIndicator(
                            value: lab.progressPercentage / 100.0,
                            color: CyberLabColors.accent,
                          ),
                          const SizedBox(height: 8),
                          Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Text(
                                '${lab.completedTasksCount}/${lab.taskCount} tasks • ${lab.estimatedMinutes} min',
                                style: Theme.of(context).textTheme.bodySmall,
                              ),
                              Text(
                                '${lab.totalPoints} pts',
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
