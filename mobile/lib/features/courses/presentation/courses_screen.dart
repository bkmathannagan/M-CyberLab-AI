import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/i18n/app_strings.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/cyberlab_widgets.dart';
import '../../dashboard/data/dashboard_repository.dart';

/// Dedicated Courses tab displaying live Learning Progress, Enrolled Courses, and Recommended Learning.
class CoursesScreen extends ConsumerWidget {
  const CoursesScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = ref.watch(stringsProvider);
    final summaryAsync = ref.watch(dashboardSummaryProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(strings.courseOverview),
        actions: [
          IconButton(
            onPressed: () => ref.invalidate(dashboardSummaryProvider),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: summaryAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (err, _) {
          final apiErr = err is ApiException ? err : null;
          return Padding(
            padding: const EdgeInsets.all(20),
            child: ErrorBanner(
              message: apiErr?.isOffline == true
                  ? strings.offlineBanner
                  : (apiErr?.message ?? err.toString()),
              isOffline: apiErr?.isOffline == true,
              onRetry: () => ref.invalidate(dashboardSummaryProvider),
              retryLabel: strings.retry,
            ),
          );
        },
        data: (summary) {
          return ListView(
            padding: const EdgeInsets.all(16),
            children: [
              LearningProgressCard(
                title: strings.learningProgress,
                subtitle: strings.overallCompletion,
                percentage: summary.learningProgress.overallPercentage,
              ),
              const SizedBox(height: 16),
              Text(
                strings.enrolledCourses,
                style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.bold),
              ),
              const SizedBox(height: 8),
              if (summary.enrolledCourses.isEmpty)
                EmptyPlaceholder(
                  icon: Icons.school_outlined,
                  title: strings.noCoursesTitle,
                  subtitle: strings.noCoursesSubtitle,
                )
              else
                ...summary.enrolledCourses.map(
                  (c) => Card(
                    child: ListTile(
                      title: Text(c.title),
                      subtitle: Text(c.category),
                      trailing: Text('${c.progressPercentage}%'),
                    ),
                  ),
                ),
              const SizedBox(height: 20),
              Text(
                strings.recommendedLearning,
                style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.bold),
              ),
              const SizedBox(height: 8),
              if (summary.recommendedLearning.isEmpty)
                EmptyPlaceholder(
                  icon: Icons.explore_outlined,
                  title: strings.noRecommendationsTitle,
                  subtitle: strings.noRecommendationsSubtitle,
                )
              else
                ...summary.recommendedLearning.map(
                  (r) => Card(
                    child: ListTile(
                      title: Text(r.title),
                      subtitle: Text(r.category),
                      trailing: Chip(label: Text(r.difficulty)),
                    ),
                  ),
                ),
            ],
          );
        },
      ),
    );
  }
}
