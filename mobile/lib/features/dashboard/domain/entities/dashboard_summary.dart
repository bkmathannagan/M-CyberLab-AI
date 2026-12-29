class LearningProgress {
  const LearningProgress({
    required this.overallPercentage,
    required this.enrolledCoursesCount,
    required this.completedLessonsCount,
    required this.totalLessonsCount,
    required this.completedLabsCount,
    required this.totalLabsCount,
    required this.completedQuizzesCount,
    this.averageQuizScore,
  });

  final int overallPercentage;
  final int enrolledCoursesCount;
  final int completedLessonsCount;
  final int totalLessonsCount;
  final int completedLabsCount;
  final int totalLabsCount;
  final double? averageQuizScore;
  final int completedQuizzesCount;

  factory LearningProgress.fromJson(Map<String, dynamic> json) {
    return LearningProgress(
      overallPercentage: (json['overallPercentage'] as num?)?.toInt() ?? 0,
      enrolledCoursesCount: (json['enrolledCoursesCount'] as num?)?.toInt() ?? 0,
      completedLessonsCount: (json['completedLessonsCount'] as num?)?.toInt() ?? 0,
      totalLessonsCount: (json['totalLessonsCount'] as num?)?.toInt() ?? 0,
      completedLabsCount: (json['completedLabsCount'] as num?)?.toInt() ?? 0,
      totalLabsCount: (json['totalLabsCount'] as num?)?.toInt() ?? 0,
      averageQuizScore: (json['averageQuizScore'] as num?)?.toDouble(),
      completedQuizzesCount: (json['completedQuizzesCount'] as num?)?.toInt() ?? 0,
    );
  }
}

class CourseSummary {
  const CourseSummary({
    required this.id,
    required this.title,
    required this.category,
    required this.progressPercentage,
  });

  final String id;
  final String title;
  final String category;
  final int progressPercentage;

  factory CourseSummary.fromJson(Map<String, dynamic> json) {
    return CourseSummary(
      id: json['id']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      category: json['category']?.toString() ?? '',
      progressPercentage: (json['progressPercentage'] as num?)?.toInt() ?? 0,
    );
  }
}

class ActivityItem {
  const ActivityItem({
    required this.id,
    required this.type,
    required this.title,
    required this.description,
    required this.occurredAtUtc,
  });

  final String id;
  final String type;
  final String title;
  final String description;
  final DateTime occurredAtUtc;

  factory ActivityItem.fromJson(Map<String, dynamic> json) {
    return ActivityItem(
      id: json['id']?.toString() ?? '',
      type: json['type']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      description: json['description']?.toString() ?? '',
      occurredAtUtc: DateTime.parse(json['occurredAtUtc'] as String),
    );
  }
}

class RecommendationItem {
  const RecommendationItem({
    required this.id,
    required this.title,
    required this.category,
    required this.difficulty,
  });

  final String id;
  final String title;
  final String category;
  final String difficulty;

  factory RecommendationItem.fromJson(Map<String, dynamic> json) {
    return RecommendationItem(
      id: json['id']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      category: json['category']?.toString() ?? '',
      difficulty: json['difficulty']?.toString() ?? '',
    );
  }
}

class DashboardSummary {
  const DashboardSummary({
    required this.userId,
    required this.displayName,
    required this.email,
    required this.roles,
    required this.learningProgress,
    required this.enrolledCourses,
    required this.recentActivities,
    required this.recommendedLearning,
    this.lastLoginAtUtc,
  });

  final String userId;
  final String displayName;
  final String email;
  final List<String> roles;
  final DateTime? lastLoginAtUtc;
  final LearningProgress learningProgress;
  final List<CourseSummary> enrolledCourses;
  final List<ActivityItem> recentActivities;
  final List<RecommendationItem> recommendedLearning;

  factory DashboardSummary.fromJson(Map<String, dynamic> json) {
    return DashboardSummary(
      userId: json['userId']?.toString() ?? '',
      displayName: json['displayName']?.toString() ?? '',
      email: json['email']?.toString() ?? '',
      roles: ((json['roles'] as List<dynamic>?) ?? const []).map((e) => e.toString()).toList(),
      lastLoginAtUtc: json['lastLoginAtUtc'] != null
          ? DateTime.parse(json['lastLoginAtUtc'] as String)
          : null,
      learningProgress: LearningProgress.fromJson(
        json['learningProgress'] as Map<String, dynamic>,
      ),
      enrolledCourses: ((json['enrolledCourses'] as List<dynamic>?) ?? const [])
          .map((e) => CourseSummary.fromJson(e as Map<String, dynamic>))
          .toList(),
      recentActivities: ((json['recentActivities'] as List<dynamic>?) ?? const [])
          .map((e) => ActivityItem.fromJson(e as Map<String, dynamic>))
          .toList(),
      recommendedLearning: ((json['recommendedLearning'] as List<dynamic>?) ?? const [])
          .map((e) => RecommendationItem.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}
