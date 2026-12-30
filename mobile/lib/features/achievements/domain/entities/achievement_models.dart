class BadgeItem {
  const BadgeItem({
    required this.code,
    required this.name,
    required this.description,
    required this.earned,
    required this.currentProgress,
    required this.targetProgress,
  });

  final String code;
  final String name;
  final String description;
  final bool earned;
  final int currentProgress;
  final int targetProgress;

  factory BadgeItem.fromJson(Map<String, dynamic> json) => BadgeItem(
        code: json['code'] as String? ?? '',
        name: json['name'] as String? ?? '',
        description: json['description'] as String? ?? '',
        earned: json['earned'] as bool? ?? false,
        currentProgress: (json['currentProgress'] as num?)?.toInt() ?? 0,
        targetProgress: (json['targetProgress'] as num?)?.toInt() ?? 1,
      );
}

class CertificateItem {
  const CertificateItem({
    required this.id,
    required this.title,
    required this.recipientName,
    required this.verificationCode,
    required this.issuedAtUtc,
  });

  final String id;
  final String title;
  final String recipientName;
  final String verificationCode;
  final String issuedAtUtc;

  factory CertificateItem.fromJson(Map<String, dynamic> json) => CertificateItem(
        id: json['id'] as String? ?? '',
        title: json['title'] as String? ?? '',
        recipientName: json['recipientName'] as String? ?? '',
        verificationCode: json['verificationCode'] as String? ?? '',
        issuedAtUtc: json['issuedAtUtc'] as String? ?? '',
      );
}

class LeaderboardEntry {
  const LeaderboardEntry({
    required this.rank,
    required this.displayName,
    required this.totalPoints,
    required this.completedLabs,
    required this.passedQuizzes,
  });

  final int rank;
  final String displayName;
  final int totalPoints;
  final int completedLabs;
  final int passedQuizzes;

  factory LeaderboardEntry.fromJson(Map<String, dynamic> json) => LeaderboardEntry(
        rank: (json['rank'] as num?)?.toInt() ?? 0,
        displayName: json['displayName'] as String? ?? '',
        totalPoints: (json['totalPoints'] as num?)?.toInt() ?? 0,
        completedLabs: (json['completedLabs'] as num?)?.toInt() ?? 0,
        passedQuizzes: (json['passedQuizzes'] as num?)?.toInt() ?? 0,
      );
}

class AchievementsSummary {
  const AchievementsSummary({
    required this.totalPoints,
    required this.earnedBadgesCount,
    required this.totalBadgesCount,
    required this.badges,
    required this.certificates,
    required this.leaderboard,
    required this.unreadNotificationsCount,
  });

  final int totalPoints;
  final int earnedBadgesCount;
  final int totalBadgesCount;
  final List<BadgeItem> badges;
  final List<CertificateItem> certificates;
  final List<LeaderboardEntry> leaderboard;
  final int unreadNotificationsCount;

  factory AchievementsSummary.fromJson(Map<String, dynamic> json) => AchievementsSummary(
        totalPoints: (json['totalPoints'] as num?)?.toInt() ?? 0,
        earnedBadgesCount: (json['earnedBadgesCount'] as num?)?.toInt() ?? 0,
        totalBadgesCount: (json['totalBadgesCount'] as num?)?.toInt() ?? 0,
        badges: (json['badges'] as List<dynamic>? ?? const [])
            .map((e) => BadgeItem.fromJson(e as Map<String, dynamic>))
            .toList(),
        certificates: (json['certificates'] as List<dynamic>? ?? const [])
            .map((e) => CertificateItem.fromJson(e as Map<String, dynamic>))
            .toList(),
        leaderboard: (json['leaderboard'] as List<dynamic>? ?? const [])
            .map((e) => LeaderboardEntry.fromJson(e as Map<String, dynamic>))
            .toList(),
        unreadNotificationsCount: (json['unreadNotificationsCount'] as num?)?.toInt() ?? 0,
      );
}
