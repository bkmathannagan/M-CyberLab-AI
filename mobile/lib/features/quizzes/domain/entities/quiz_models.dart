class QuizListItem {
  const QuizListItem({
    required this.id,
    this.courseId,
    required this.title,
    required this.description,
    required this.category,
    required this.difficulty,
    required this.passingScorePercentage,
    required this.timeLimitMinutes,
    required this.questionCount,
    required this.attemptsCount,
    this.bestScorePercentage,
    required this.hasPassed,
  });

  final String id;
  final String? courseId;
  final String title;
  final String description;
  final String category;
  final String difficulty;
  final int passingScorePercentage;
  final int timeLimitMinutes;
  final int questionCount;
  final int attemptsCount;
  final double? bestScorePercentage;
  final bool hasPassed;

  factory QuizListItem.fromJson(Map<String, dynamic> json) {
    return QuizListItem(
      id: json['id'] as String,
      courseId: json['courseId'] as String?,
      title: json['title'] as String? ?? '',
      description: json['description'] as String? ?? '',
      category: json['category'] as String? ?? '',
      difficulty: json['difficulty'] as String? ?? 'Beginner',
      passingScorePercentage: (json['passingScorePercentage'] as num?)?.toInt() ?? 70,
      timeLimitMinutes: (json['timeLimitMinutes'] as num?)?.toInt() ?? 15,
      questionCount: (json['questionCount'] as num?)?.toInt() ?? 0,
      attemptsCount: (json['attemptsCount'] as num?)?.toInt() ?? 0,
      bestScorePercentage: (json['bestScorePercentage'] as num?)?.toDouble(),
      hasPassed: json['hasPassed'] as bool? ?? false,
    );
  }
}

class QuizQuestionPublic {
  const QuizQuestionPublic({
    required this.id,
    required this.orderIndex,
    required this.prompt,
    required this.optionA,
    required this.optionB,
    required this.optionC,
    required this.optionD,
  });

  final String id;
  final int orderIndex;
  final String prompt;
  final String optionA;
  final String optionB;
  final String optionC;
  final String optionD;

  factory QuizQuestionPublic.fromJson(Map<String, dynamic> json) {
    return QuizQuestionPublic(
      id: json['id'] as String,
      orderIndex: (json['orderIndex'] as num?)?.toInt() ?? 0,
      prompt: json['prompt'] as String? ?? '',
      optionA: json['optionA'] as String? ?? '',
      optionB: json['optionB'] as String? ?? '',
      optionC: json['optionC'] as String? ?? '',
      optionD: json['optionD'] as String? ?? '',
    );
  }
}

class QuizAttemptSummary {
  const QuizAttemptSummary({
    required this.id,
    required this.correctAnswers,
    required this.totalQuestions,
    required this.scorePercentage,
    required this.passed,
    required this.submittedAtUtc,
  });

  final String id;
  final int correctAnswers;
  final int totalQuestions;
  final double scorePercentage;
  final bool passed;
  final String submittedAtUtc;

  factory QuizAttemptSummary.fromJson(Map<String, dynamic> json) {
    return QuizAttemptSummary(
      id: json['id'] as String,
      correctAnswers: (json['correctAnswers'] as num?)?.toInt() ?? 0,
      totalQuestions: (json['totalQuestions'] as num?)?.toInt() ?? 0,
      scorePercentage: (json['scorePercentage'] as num?)?.toDouble() ?? 0,
      passed: json['passed'] as bool? ?? false,
      submittedAtUtc: json['submittedAtUtc'] as String? ?? '',
    );
  }
}

class QuizDetail {
  const QuizDetail({
    required this.id,
    this.courseId,
    required this.title,
    required this.description,
    required this.category,
    required this.difficulty,
    required this.passingScorePercentage,
    required this.timeLimitMinutes,
    required this.questions,
    required this.recentAttempts,
  });

  final String id;
  final String? courseId;
  final String title;
  final String description;
  final String category;
  final String difficulty;
  final int passingScorePercentage;
  final int timeLimitMinutes;
  final List<QuizQuestionPublic> questions;
  final List<QuizAttemptSummary> recentAttempts;

  factory QuizDetail.fromJson(Map<String, dynamic> json) {
    return QuizDetail(
      id: json['id'] as String,
      courseId: json['courseId'] as String?,
      title: json['title'] as String? ?? '',
      description: json['description'] as String? ?? '',
      category: json['category'] as String? ?? '',
      difficulty: json['difficulty'] as String? ?? 'Beginner',
      passingScorePercentage: (json['passingScorePercentage'] as num?)?.toInt() ?? 70,
      timeLimitMinutes: (json['timeLimitMinutes'] as num?)?.toInt() ?? 15,
      questions: (json['questions'] as List<dynamic>? ?? const [])
          .map((e) => QuizQuestionPublic.fromJson(e as Map<String, dynamic>))
          .toList(),
      recentAttempts: (json['recentAttempts'] as List<dynamic>? ?? const [])
          .map((e) => QuizAttemptSummary.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}

class QuestionReview {
  const QuestionReview({
    required this.questionId,
    required this.selectedOption,
    required this.correctOption,
    required this.isCorrect,
    required this.explanation,
  });

  final String questionId;
  final String selectedOption;
  final String correctOption;
  final bool isCorrect;
  final String explanation;

  factory QuestionReview.fromJson(Map<String, dynamic> json) {
    return QuestionReview(
      questionId: json['questionId'] as String,
      selectedOption: json['selectedOption'] as String? ?? '',
      correctOption: json['correctOption'] as String? ?? '',
      isCorrect: json['isCorrect'] as bool? ?? false,
      explanation: json['explanation'] as String? ?? '',
    );
  }
}

class QuizAttemptResult {
  const QuizAttemptResult({
    required this.attemptId,
    required this.quizId,
    required this.correctAnswers,
    required this.totalQuestions,
    required this.scorePercentage,
    required this.passed,
    required this.submittedAtUtc,
    required this.review,
  });

  final String attemptId;
  final String quizId;
  final int correctAnswers;
  final int totalQuestions;
  final double scorePercentage;
  final bool passed;
  final String submittedAtUtc;
  final List<QuestionReview> review;

  factory QuizAttemptResult.fromJson(Map<String, dynamic> json) {
    return QuizAttemptResult(
      attemptId: json['attemptId'] as String,
      quizId: json['quizId'] as String,
      correctAnswers: (json['correctAnswers'] as num?)?.toInt() ?? 0,
      totalQuestions: (json['totalQuestions'] as num?)?.toInt() ?? 0,
      scorePercentage: (json['scorePercentage'] as num?)?.toDouble() ?? 0,
      passed: json['passed'] as bool? ?? false,
      submittedAtUtc: json['submittedAtUtc'] as String? ?? '',
      review: (json['review'] as List<dynamic>? ?? const [])
          .map((e) => QuestionReview.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}
