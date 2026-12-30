import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/i18n/app_strings.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/cyberlab_widgets.dart';
import '../../dashboard/data/dashboard_repository.dart';
import '../data/courses_repository.dart';

class CourseDetailScreen extends ConsumerStatefulWidget {
  const CourseDetailScreen({super.key, required this.courseId});

  final String courseId;

  @override
  ConsumerState<CourseDetailScreen> createState() => _CourseDetailScreenState();
}

class _CourseDetailScreenState extends ConsumerState<CourseDetailScreen> {
  String? _selectedLessonId;
  bool _busy = false;

  Future<void> _toggleEnrollment(bool currentlyEnrolled) async {
    setState(() => _busy = true);
    try {
      final repo = ref.read(coursesRepositoryProvider);
      if (currentlyEnrolled) {
        await repo.unenroll(widget.courseId);
      } else {
        await repo.enroll(widget.courseId);
      }
      ref.invalidate(courseDetailProvider(widget.courseId));
      ref.invalidate(coursesCatalogProvider);
      ref.invalidate(dashboardSummaryProvider);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _toggleLesson(String lessonId, bool nextCompleted) async {
    setState(() => _busy = true);
    try {
      await ref.read(coursesRepositoryProvider).setLessonCompletion(
            widget.courseId,
            lessonId,
            nextCompleted,
          );
      ref.invalidate(courseDetailProvider(widget.courseId));
      ref.invalidate(coursesCatalogProvider);
      ref.invalidate(dashboardSummaryProvider);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final strings = ref.watch(stringsProvider);
    final detailAsync = ref.watch(courseDetailProvider(widget.courseId));

    return Scaffold(
      appBar: AppBar(title: Text(strings.courseOverview)),
      body: detailAsync.when(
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
              onRetry: () => ref.invalidate(courseDetailProvider(widget.courseId)),
              retryLabel: strings.retry,
            ),
          );
        },
        data: (course) {
          final activeLesson = course.lessons.isEmpty
              ? null
              : course.lessons.firstWhere(
                  (l) => l.id == _selectedLessonId,
                  orElse: () => course.lessons.first,
                );

          return ListView(
            padding: const EdgeInsets.all(16),
            children: [
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Wrap(
                        spacing: 8,
                        children: [
                          Chip(label: Text(course.difficulty), visualDensity: VisualDensity.compact),
                          Chip(label: Text(course.category), visualDensity: VisualDensity.compact),
                        ],
                      ),
                      const SizedBox(height: 8),
                      Text(
                        course.title,
                        style: Theme.of(context).textTheme.titleLarge?.copyWith(fontWeight: FontWeight.bold),
                      ),
                      const SizedBox(height: 6),
                      Text(course.description, style: Theme.of(context).textTheme.bodyMedium),
                      const SizedBox(height: 14),
                      FilledButton(
                        onPressed: _busy ? null : () => _toggleEnrollment(course.isEnrolled),
                        child: Text(
                          course.isEnrolled
                              ? (strings.isTamil ? 'விலகு' : 'Unenroll')
                              : (strings.isTamil ? 'இப்போது சேர்' : 'Enroll Now'),
                        ),
                      ),
                    ],
                  ),
                ),
              ),
              if (course.isEnrolled) ...[
                const SizedBox(height: 12),
                LearningProgressCard(
                  title: strings.learningProgress,
                  subtitle: '${course.completedLessonsCount}/${course.totalLessonsCount} lessons',
                  percentage: course.progressPercentage,
                ),
              ],
              const SizedBox(height: 16),
              Text(
                strings.isTamil ? 'பாடங்கள்' : 'Lessons',
                style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.bold),
              ),
              const SizedBox(height: 8),
              ...course.lessons.map((lesson) {
                final isSelected = activeLesson?.id == lesson.id;
                return Card(
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(12),
                    side: BorderSide(
                      color: isSelected
                          ? CyberLabColors.primary
                          : Theme.of(context).dividerColor.withValues(alpha: 0.3),
                    ),
                  ),
                  child: ListTile(
                    onTap: () => setState(() => _selectedLessonId = lesson.id),
                    leading: Icon(
                      lesson.isCompleted ? Icons.check_circle : Icons.radio_button_unchecked,
                      color: lesson.isCompleted ? CyberLabColors.accent : null,
                    ),
                    title: Text('${lesson.orderIndex}. ${lesson.title}'),
                    subtitle: Text('${lesson.estimatedMinutes} min • ${lesson.summary}'),
                    trailing: course.isEnrolled
                        ? IconButton(
                            onPressed: _busy
                                ? null
                                : () => _toggleLesson(lesson.id, !lesson.isCompleted),
                            icon: Icon(
                              lesson.isCompleted ? Icons.undo : Icons.done_all,
                              color: CyberLabColors.primary,
                            ),
                          )
                        : null,
                  ),
                );
              }),
              if (activeLesson != null) ...[
                const SizedBox(height: 16),
                Card(
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          activeLesson.title,
                          style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.bold),
                        ),
                        const SizedBox(height: 10),
                        Text(
                          activeLesson.contentMarkdown,
                          style: Theme.of(context).textTheme.bodyMedium,
                        ),
                      ],
                    ),
                  ),
                ),
              ],
            ],
          );
        },
      ),
    );
  }
}
