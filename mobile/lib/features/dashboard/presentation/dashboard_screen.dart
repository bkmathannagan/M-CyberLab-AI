import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/i18n/app_strings.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/cyberlab_widgets.dart';
import '../data/dashboard_repository.dart';

class DashboardScreen extends ConsumerWidget {
  const DashboardScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = ref.watch(stringsProvider);
    final summaryAsync = ref.watch(dashboardSummaryProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(strings.navDashboard),
        actions: [
          IconButton(
            onPressed: () => ref.invalidate(dashboardSummaryProvider),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: () => ref.refresh(dashboardSummaryProvider.future),
        child: summaryAsync.when(
          loading: () => const Center(child: CircularProgressIndicator()),
          error: (err, _) {
            final apiErr = err is ApiException ? err : null;
            return ListView(
              padding: const EdgeInsets.all(20),
              children: [
                ErrorBanner(
                  message: apiErr?.isOffline == true
                      ? strings.offlineBanner
                      : (apiErr?.message ?? err.toString()),
                  isOffline: apiErr?.isOffline == true,
                  onRetry: () => ref.invalidate(dashboardSummaryProvider),
                  retryLabel: strings.retry,
                ),
              ],
            );
          },
          data: (summary) {
            final progress = summary.learningProgress;
            return ListView(
              padding: const EdgeInsets.all(16),
              children: [
                // Welcome Card
                Card(
                  child: Padding(
                    padding: const EdgeInsets.all(18),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          strings.tagline,
                          style: Theme.of(context).textTheme.labelSmall?.copyWith(
                                color: CyberLabColors.accent,
                                fontWeight: FontWeight.w700,
                              ),
                        ),
                        const SizedBox(height: 6),
                        Text(
                          '${strings.welcomeBack} ${summary.displayName}',
                          style: Theme.of(context).textTheme.titleLarge?.copyWith(
                                fontWeight: FontWeight.bold,
                              ),
                        ),
                        const SizedBox(height: 8),
                        Wrap(
                          spacing: 6,
                          children: summary.roles
                              .map(
                                (r) => Chip(
                                  label: Text(r),
                                  visualDensity: VisualDensity.compact,
                                ),
                              )
                              .toList(),
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 12),

                // Learning Progress Widget
                LearningProgressCard(
                  title: strings.learningProgress,
                  subtitle: strings.overallCompletion,
                  percentage: progress.overallPercentage,
                ),
                const SizedBox(height: 12),

                // KPI Grid
                GridView.count(
                  crossAxisCount: 2,
                  shrinkWrap: true,
                  physics: const NeverScrollableScrollPhysics(),
                  mainAxisSpacing: 10,
                  crossAxisSpacing: 10,
                  childAspectRatio: 1.5,
                  children: [
                    KpiStatCard(
                      label: strings.enrolledCourses,
                      value: '${progress.enrolledCoursesCount}',
                      icon: Icons.menu_book_outlined,
                    ),
                    KpiStatCard(
                      label: strings.completedLessons,
                      value: '${progress.completedLessonsCount}/${progress.totalLessonsCount}',
                      icon: Icons.check_circle_outline,
                      accentColor: CyberLabColors.accent,
                    ),
                    KpiStatCard(
                      label: strings.practiceLabs,
                      value: '${progress.completedLabsCount}/${progress.totalLabsCount}',
                      icon: Icons.science_outlined,
                    ),
                    KpiStatCard(
                      label: strings.quizPerformance,
                      value: progress.averageQuizScore != null
                          ? '${progress.averageQuizScore!.toStringAsFixed(0)}%'
                          : '—',
                      icon: Icons.emoji_events_outlined,
                      accentColor: CyberLabColors.accent,
                    ),
                  ],
                ),
                const SizedBox(height: 16),

                // Course Overview Section
                Text(
                  strings.courseOverview,
                  style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.bold),
                ),
                const SizedBox(height: 8),
                if (summary.enrolledCourses.isEmpty)
                  EmptyPlaceholder(
                    icon: Icons.menu_book_outlined,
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
                const SizedBox(height: 16),

                // Recent Activities
                Text(
                  strings.recentActivities,
                  style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.bold),
                ),
                const SizedBox(height: 8),
                ...summary.recentActivities.map(
                  (a) => Card(
                    child: ListTile(
                      leading: const Icon(Icons.bolt_outlined, color: CyberLabColors.accent),
                      title: Text(a.title, style: Theme.of(context).textTheme.titleSmall),
                      subtitle: Text(a.description),
                    ),
                  ),
                ),
              ],
            );
          },
        ),
      ),
    );
  }
}
