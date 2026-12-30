class OrganizationListItem {
  const OrganizationListItem({
    required this.id,
    required this.name,
    required this.slug,
    required this.planTier,
    required this.maxSeats,
    required this.activeMembersCount,
    required this.currentUserOrgRole,
  });

  final String id;
  final String name;
  final String slug;
  final String planTier;
  final int maxSeats;
  final int activeMembersCount;
  final String currentUserOrgRole;

  factory OrganizationListItem.fromJson(Map<String, dynamic> json) => OrganizationListItem(
        id: json['id'] as String? ?? '',
        name: json['name'] as String? ?? '',
        slug: json['slug'] as String? ?? '',
        planTier: json['planTier'] as String? ?? 'Free',
        maxSeats: (json['maxSeats'] as num?)?.toInt() ?? 5,
        activeMembersCount: (json['activeMembersCount'] as num?)?.toInt() ?? 0,
        currentUserOrgRole: json['currentUserOrgRole'] as String? ?? 'Member',
      );
}

class OrganizationDetail {
  const OrganizationDetail({
    required this.id,
    required this.name,
    required this.slug,
    required this.planTier,
    required this.maxSeats,
    required this.activeMembersCount,
    required this.teamTotalPoints,
  });

  final String id;
  final String name;
  final String slug;
  final String planTier;
  final int maxSeats;
  final int activeMembersCount;
  final int teamTotalPoints;

  factory OrganizationDetail.fromJson(Map<String, dynamic> json) => OrganizationDetail(
        id: json['id'] as String? ?? '',
        name: json['name'] as String? ?? '',
        slug: json['slug'] as String? ?? '',
        planTier: json['planTier'] as String? ?? 'Free',
        maxSeats: (json['maxSeats'] as num?)?.toInt() ?? 5,
        activeMembersCount: (json['activeMembersCount'] as num?)?.toInt() ?? 0,
        teamTotalPoints: (json['teamTotalPoints'] as num?)?.toInt() ?? 0,
      );
}
