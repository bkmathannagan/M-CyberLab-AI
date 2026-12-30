import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/i18n/app_strings.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/cyberlab_widgets.dart';
import '../../dashboard/data/dashboard_repository.dart';
import '../data/courses_repository.dart';

class CoursesScreen extends ConsumerStatefulWidget {
  const CoursesScreen({super.key});

  @override
  ConsumerState<CoursesScreen> createState() => _CoursesScreenState();
}

class _CoursesScreenState extends ConsumerState<CoursesScreen> {
  String _selectedDifficulty = 'All';

  @override
  Widget build(BuildContext context, ) {
    final strings = ref.watch(stringsProvider);
    final catalogAsync = ref.watch(coursesCatalogProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(strings.courseOverview),
        actions: [
          IconButton(
            onPressed: () => ref.invalidate(coursesCatalogProvider),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: Column(
        children: [
          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            padding: const EdgeInsets.fromLTRB(16, 12, 16, 4),
            child: Row(
              children: ['All', 'Beginner', 'Intermediate', 'Advanced'].map((level) {
                final selected = _selectedDifficulty == level;
                return Padding(
                  padding: const EdgeInsets.only(right: 8),
                  child: ChoiceChip(
                    label: Text(level),
                    selected: selected,
                    onSelected: (_) => setState(() => _selectedDifficulty = level),
                  ),
                );
              }).toList(),
            ),
          ),
          Expanded(
            child: RefreshIndicator(
              onRefresh: () => ref.refresh(coursesCatalogProvider.future),
              child: catalogAsync.when(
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
                        onRetry: () => ref.invalidate(coursesCatalogProvider),
                        retryLabel: strings.retry,
                      ),
                    ],
                  );
                },
                data: (courses) {
                  final filtered = _selectedDifficulty == 'All'
                      ? courses
                      : courses.where((c) => c.difficulty == _selectedDifficulty).toList();

                  if (filtered.isEmpty) {
                    return ListView(
                      padding: const EdgeInsets.all(16),
                      children: [
                        EmptyPlaceholder(
                          icon: Icons.school_outlined,
                          title: strings.noCoursesTitle,
                          subtitle: strings.noCoursesSubtitle,
                        ),
                      ],
                    );
                  }

                  return ListView.builder(
                    padding: const EdgeInsets.all(16),
                    itemCount: filtered.length,
                    itemBuilder: (context, index) {
                      final course = filtered[index];
                      return Card(
                        margin: const EdgeInsets.only(bottom: 12),
                        child: InkWell(
                          borderRadius: BorderRadius.circular(14),
                          onTap: () => context.push('/courses/${course.id}'),
                          child: Padding(
                            padding: const EdgeInsets.all(16),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Row(
                                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                                  children: [
                                    Chip(
                                      label: Text(course.difficulty),
                                      visualDensity: VisualDensity.compact,
                                    ),
                                    Text(
                                      course.category,
                                      style: Theme.of(context).textTheme.labelSmall,
                                    ),
                                  ],
                                ),
                                const SizedBox(height: 8),
                                Text(
                                  course.title,
                                  style: Theme.of(context).textTheme.titleMedium?.copyWith(
                                        fontWeight: FontWeight.bold,
                                      ),
                                ),
                                const SizedBox(height: 4),
                                Text(
                                  course.summary,
                                  maxLines: 2,
                                  overflow: TextOverflow.ellipsis,
                                  style: Theme.of(context).textTheme.bodySmall,
                                ),
                                const SizedBox(height: 12),
                                Row(
                                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                                  children: [
                                    Text(
                                      '${course.lessonCount} lessons • ${course.estimatedDurationMinutes}m',
                                      style: Theme.of(context).textTheme.labelSmall,
                                    ),
                                    if (course.isEnrolled)
                                      Text(
                                        '${course.progressPercentage}%',
                                        style: Theme.of(context).textTheme.labelMedium?.copyWith(
                                              color: CyberLabColors.accent,
                                              fontWeight: FontWeight.bold,
                                            ),
                                      )
                                    else
                                      FilledButton.tonal(
                                        onPressed: () async {
                                          await ref.read(coursesRepositoryProvider).enroll(course.id);
                                          ref.invalidate(coursesCatalogProvider);
                                          ref.invalidate(dashboardSummaryProvider);
                                          if (context.mounted) {
                                            context.push('/courses/${course.id}');
                                          }
                                        },
                                        child: Text(strings.isTamil ? 'சேர்' : 'Enroll'),
                                      ),
                                  ],
                                ),
                              ],
                            ),
                          ),
                        ),
                      );
                    },
                  );
                },
              ),
            ),
          ),
        ],
      ),
    );
  }
}
