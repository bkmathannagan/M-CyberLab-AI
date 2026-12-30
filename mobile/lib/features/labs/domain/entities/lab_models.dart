class PracticeLabListItem {
  const PracticeLabListItem({
    required this.id,
    this.courseId,
    required this.title,
    required this.slug,
    required this.summary,
    required this.category,
    required this.difficulty,
    required this.estimatedMinutes,
    required this.taskCount,
    required this.totalPoints,
    required this.isStarted,
    required this.isCompleted,
    required this.completedTasksCount,
    required this.progressPercentage,
  });

  final String id;
  final String? courseId;
  final String title;
  final String slug;
  final String summary;
  final String category;
  final String difficulty;
  final int estimatedMinutes;
  final int taskCount;
  final int totalPoints;
  final bool isStarted;
  final bool isCompleted;
  final int completedTasksCount;
  final int progressPercentage;

  factory PracticeLabListItem.fromJson(Map<String, dynamic> json) {
    return PracticeLabListItem(
      id: json['id'] as String,
      courseId: json['courseId'] as String?,
      title: json['title'] as String? ?? '',
      slug: json['slug'] as String? ?? '',
      summary: json['summary'] as String? ?? '',
      category: json['category'] as String? ?? '',
      difficulty: json['difficulty'] as String? ?? 'Beginner',
      estimatedMinutes: (json['estimatedMinutes'] as num?)?.toInt() ?? 0,
      taskCount: (json['taskCount'] as num?)?.toInt() ?? 0,
      totalPoints: (json['totalPoints'] as num?)?.toInt() ?? 0,
      isStarted: json['isStarted'] as bool? ?? false,
      isCompleted: json['isCompleted'] as bool? ?? false,
      completedTasksCount: (json['completedTasksCount'] as num?)?.toInt() ?? 0,
      progressPercentage: (json['progressPercentage'] as num?)?.toInt() ?? 0,
    );
  }
}

class LabTaskItem {
  const LabTaskItem({
    required this.id,
    required this.orderIndex,
    required this.title,
    required this.instructions,
    this.hint,
    required this.requiresFlag,
    required this.points,
    required this.isCompleted,
  });

  final String id;
  final int orderIndex;
  final String title;
  final String instructions;
  final String? hint;
  final bool requiresFlag;
  final int points;
  final bool isCompleted;

  factory LabTaskItem.fromJson(Map<String, dynamic> json) {
    return LabTaskItem(
      id: json['id'] as String,
      orderIndex: (json['orderIndex'] as num?)?.toInt() ?? 0,
      title: json['title'] as String? ?? '',
      instructions: json['instructions'] as String? ?? '',
      hint: json['hint'] as String?,
      requiresFlag: json['requiresFlag'] as bool? ?? false,
      points: (json['points'] as num?)?.toInt() ?? 0,
      isCompleted: json['isCompleted'] as bool? ?? false,
    );
  }
}

class PracticeLabDetail {
  const PracticeLabDetail({
    required this.id,
    this.courseId,
    required this.title,
    required this.slug,
    required this.summary,
    required this.scenarioMarkdown,
    required this.category,
    required this.difficulty,
    required this.estimatedMinutes,
    required this.isStarted,
    required this.isCompleted,
    required this.earnedPoints,
    required this.totalPoints,
    required this.completedTasksCount,
    required this.totalTasksCount,
    required this.progressPercentage,
    required this.tasks,
  });

  final String id;
  final String? courseId;
  final String title;
  final String slug;
  final String summary;
  final String scenarioMarkdown;
  final String category;
  final String difficulty;
  final int estimatedMinutes;
  final bool isStarted;
  final bool isCompleted;
  final int earnedPoints;
  final int totalPoints;
  final int completedTasksCount;
  final int totalTasksCount;
  final int progressPercentage;
  final List<LabTaskItem> tasks;

  factory PracticeLabDetail.fromJson(Map<String, dynamic> json) {
    return PracticeLabDetail(
      id: json['id'] as String,
      courseId: json['courseId'] as String?,
      title: json['title'] as String? ?? '',
      slug: json['slug'] as String? ?? '',
      summary: json['summary'] as String? ?? '',
      scenarioMarkdown: json['scenarioMarkdown'] as String? ?? '',
      category: json['category'] as String? ?? '',
      difficulty: json['difficulty'] as String? ?? 'Beginner',
      estimatedMinutes: (json['estimatedMinutes'] as num?)?.toInt() ?? 0,
      isStarted: json['isStarted'] as bool? ?? false,
      isCompleted: json['isCompleted'] as bool? ?? false,
      earnedPoints: (json['earnedPoints'] as num?)?.toInt() ?? 0,
      totalPoints: (json['totalPoints'] as num?)?.toInt() ?? 0,
      completedTasksCount: (json['completedTasksCount'] as num?)?.toInt() ?? 0,
      totalTasksCount: (json['totalTasksCount'] as num?)?.toInt() ?? 0,
      progressPercentage: (json['progressPercentage'] as num?)?.toInt() ?? 0,
      tasks: (json['tasks'] as List<dynamic>? ?? const [])
          .map((e) => LabTaskItem.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}

class LabTaskCompletionResult {
  const LabTaskCompletionResult({
    required this.labId,
    required this.taskId,
    required this.taskCompleted,
    required this.labCompleted,
    required this.completedTasksCount,
    required this.totalTasksCount,
    required this.earnedPoints,
    required this.totalPoints,
    required this.progressPercentage,
  });

  final String labId;
  final String taskId;
  final bool taskCompleted;
  final bool labCompleted;
  final int completedTasksCount;
  final int totalTasksCount;
  final int earnedPoints;
  final int totalPoints;
  final int progressPercentage;

  factory LabTaskCompletionResult.fromJson(Map<String, dynamic> json) {
    return LabTaskCompletionResult(
      labId: json['labId'] as String,
      taskId: json['taskId'] as String,
      taskCompleted: json['taskCompleted'] as bool? ?? false,
      labCompleted: json['labCompleted'] as bool? ?? false,
      completedTasksCount: (json['completedTasksCount'] as num?)?.toInt() ?? 0,
      totalTasksCount: (json['totalTasksCount'] as num?)?.toInt() ?? 0,
      earnedPoints: (json['earnedPoints'] as num?)?.toInt() ?? 0,
      totalPoints: (json['totalPoints'] as num?)?.toInt() ?? 0,
      progressPercentage: (json['progressPercentage'] as num?)?.toInt() ?? 0,
    );
  }
}

class LabSandboxCommandItem {
  const LabSandboxCommandItem({
    required this.id,
    required this.commandText,
    required this.outputText,
    required this.exitCode,
    required this.executedAtUtc,
  });

  final String id;
  final String commandText;
  final String outputText;
  final int exitCode;
  final String executedAtUtc;

  factory LabSandboxCommandItem.fromJson(Map<String, dynamic> json) => LabSandboxCommandItem(
        id: json['id'] as String? ?? '',
        commandText: json['commandText'] as String? ?? '',
        outputText: json['outputText'] as String? ?? '',
        exitCode: (json['exitCode'] as num?)?.toInt() ?? 0,
        executedAtUtc: json['executedAtUtc'] as String? ?? '',
      );
}

class LabSandboxInstance {
  const LabSandboxInstance({
    required this.id,
    required this.practiceLabId,
    required this.status,
    required this.runtimeMode,
    required this.hostname,
    required this.targetIp,
    required this.expiresAtUtc,
    required this.commandCount,
    required this.suggestedCommands,
    required this.recentCommands,
  });

  final String id;
  final String practiceLabId;
  final String status;
  final String runtimeMode;
  final String hostname;
  final String targetIp;
  final String expiresAtUtc;
  final int commandCount;
  final List<String> suggestedCommands;
  final List<LabSandboxCommandItem> recentCommands;

  factory LabSandboxInstance.fromJson(Map<String, dynamic> json) => LabSandboxInstance(
        id: json['id'] as String? ?? '',
        practiceLabId: json['practiceLabId'] as String? ?? '',
        status: json['status'] as String? ?? 'Running',
        runtimeMode: json['runtimeMode'] as String? ?? 'VirtualRange',
        hostname: json['hostname'] as String? ?? '',
        targetIp: json['targetIp'] as String? ?? '',
        expiresAtUtc: json['expiresAtUtc'] as String? ?? '',
        commandCount: (json['commandCount'] as num?)?.toInt() ?? 0,
        suggestedCommands: (json['suggestedCommands'] as List<dynamic>? ?? const [])
            .map((e) => e.toString())
            .toList(),
        recentCommands: (json['recentCommands'] as List<dynamic>? ?? const [])
            .map((e) => LabSandboxCommandItem.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}
