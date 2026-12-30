class CourseListItem {
  const CourseListItem({
    required this.id,
    required this.title,
    required this.slug,
    required this.summary,
    required this.category,
    required this.difficulty,
    required this.estimatedDurationMinutes,
    required this.isPublished,
    required this.lessonCount,
    required this.isEnrolled,
    required this.completedLessonsCount,
    required this.progressPercentage,
  });

  final String id;
  final String title;
  final String slug;
  final String summary;
  final String category;
  final String difficulty;
  final int estimatedDurationMinutes;
  final bool isPublished;
  final int lessonCount;
  final bool isEnrolled;
  final int completedLessonsCount;
  final int progressPercentage;

  factory CourseListItem.fromJson(Map<String, dynamic> json) {
    return CourseListItem(
      id: json['id']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      slug: json['slug']?.toString() ?? '',
      summary: json['summary']?.toString() ?? '',
      category: json['category']?.toString() ?? '',
      difficulty: json['difficulty']?.toString() ?? 'Beginner',
      estimatedDurationMinutes: (json['estimatedDurationMinutes'] as num?)?.toInt() ?? 0,
      isPublished: json['isPublished'] != false,
      lessonCount: (json['lessonCount'] as num?)?.toInt() ?? 0,
      isEnrolled: json['isEnrolled'] == true,
      completedLessonsCount: (json['completedLessonsCount'] as num?)?.toInt() ?? 0,
      progressPercentage: (json['progressPercentage'] as num?)?.toInt() ?? 0,
    );
  }
}

class LessonModel {
  const LessonModel({
    required this.id,
    required this.courseId,
    required this.title,
    required this.summary,
    required this.contentMarkdown,
    required this.orderIndex,
    required this.estimatedMinutes,
    required this.isPublished,
    required this.isCompleted,
    this.completedAtUtc,
  });

  final String id;
  final String courseId;
  final String title;
  final String summary;
  final String contentMarkdown;
  final int orderIndex;
  final int estimatedMinutes;
  final bool isPublished;
  final bool isCompleted;
  final DateTime? completedAtUtc;

  factory LessonModel.fromJson(Map<String, dynamic> json) {
    return LessonModel(
      id: json['id']?.toString() ?? '',
      courseId: json['courseId']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      summary: json['summary']?.toString() ?? '',
      contentMarkdown: json['contentMarkdown']?.toString() ?? '',
      orderIndex: (json['orderIndex'] as num?)?.toInt() ?? 0,
      estimatedMinutes: (json['estimatedMinutes'] as num?)?.toInt() ?? 15,
      isPublished: json['isPublished'] != false,
      isCompleted: json['isCompleted'] == true,
      completedAtUtc: json['completedAtUtc'] != null
          ? DateTime.parse(json['completedAtUtc'] as String)
          : null,
    );
  }
}

class CourseDetail {
  const CourseDetail({
    required this.id,
    required this.title,
    required this.slug,
    required this.summary,
    required this.description,
    required this.category,
    required this.difficulty,
    required this.estimatedDurationMinutes,
    required this.isPublished,
    required this.isEnrolled,
    required this.completedLessonsCount,
    required this.totalLessonsCount,
    required this.progressPercentage,
    required this.lessons,
  });

  final String id;
  final String title;
  final String slug;
  final String summary;
  final String description;
  final String category;
  final String difficulty;
  final int estimatedDurationMinutes;
  final bool isPublished;
  final bool isEnrolled;
  final int completedLessonsCount;
  final int totalLessonsCount;
  final int progressPercentage;
  final List<LessonModel> lessons;

  factory CourseDetail.fromJson(Map<String, dynamic> json) {
    return CourseDetail(
      id: json['id']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      slug: json['slug']?.toString() ?? '',
      summary: json['summary']?.toString() ?? '',
      description: json['description']?.toString() ?? '',
      category: json['category']?.toString() ?? '',
      difficulty: json['difficulty']?.toString() ?? 'Beginner',
      estimatedDurationMinutes: (json['estimatedDurationMinutes'] as num?)?.toInt() ?? 0,
      isPublished: json['isPublished'] != false,
      isEnrolled: json['isEnrolled'] == true,
      completedLessonsCount: (json['completedLessonsCount'] as num?)?.toInt() ?? 0,
      totalLessonsCount: (json['totalLessonsCount'] as num?)?.toInt() ?? 0,
      progressPercentage: (json['progressPercentage'] as num?)?.toInt() ?? 0,
      lessons: ((json['lessons'] as List<dynamic>?) ?? const [])
          .map((e) => LessonModel.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}
