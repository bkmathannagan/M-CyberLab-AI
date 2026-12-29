class UserProfile {
  const UserProfile({
    required this.userId,
    required this.email,
    required this.emailConfirmed,
    required this.isActive,
    required this.roles,
    required this.firstName,
    required this.lastName,
    required this.createdAtUtc,
    this.displayName,
    this.bio,
    this.avatarUrl,
    this.organization,
    this.jobTitle,
    this.countryCode,
    this.updatedAtUtc,
  });

  final String userId;
  final String email;
  final bool emailConfirmed;
  final bool isActive;
  final List<String> roles;
  final String firstName;
  final String lastName;
  final String? displayName;
  final String? bio;
  final String? avatarUrl;
  final String? organization;
  final String? jobTitle;
  final String? countryCode;
  final DateTime createdAtUtc;
  final DateTime? updatedAtUtc;

  factory UserProfile.fromJson(Map<String, dynamic> json) {
    return UserProfile(
      userId: json['userId']?.toString() ?? '',
      email: json['email']?.toString() ?? '',
      emailConfirmed: json['emailConfirmed'] == true,
      isActive: json['isActive'] != false,
      roles: ((json['roles'] as List<dynamic>?) ?? const []).map((e) => e.toString()).toList(),
      firstName: json['firstName']?.toString() ?? '',
      lastName: json['lastName']?.toString() ?? '',
      displayName: json['displayName']?.toString(),
      bio: json['bio']?.toString(),
      avatarUrl: json['avatarUrl']?.toString(),
      organization: json['organization']?.toString(),
      jobTitle: json['jobTitle']?.toString(),
      countryCode: json['countryCode']?.toString(),
      createdAtUtc: DateTime.parse(json['createdAtUtc'] as String),
      updatedAtUtc: json['updatedAtUtc'] != null
          ? DateTime.parse(json['updatedAtUtc'] as String)
          : null,
    );
  }
}

class UpdateProfileInput {
  const UpdateProfileInput({
    required this.firstName,
    required this.lastName,
    this.displayName,
    this.bio,
    this.organization,
    this.jobTitle,
    this.countryCode,
  });

  final String firstName;
  final String lastName;
  final String? displayName;
  final String? bio;
  final String? organization;
  final String? jobTitle;
  final String? countryCode;

  Map<String, dynamic> toJson() => {
        'firstName': firstName.trim(),
        'lastName': lastName.trim(),
        if (displayName != null && displayName!.trim().isNotEmpty) 'displayName': displayName!.trim(),
        if (bio != null && bio!.trim().isNotEmpty) 'bio': bio!.trim(),
        if (organization != null && organization!.trim().isNotEmpty)
          'organization': organization!.trim(),
        if (jobTitle != null && jobTitle!.trim().isNotEmpty) 'jobTitle': jobTitle!.trim(),
        if (countryCode != null && countryCode!.trim().isNotEmpty)
          'countryCode': countryCode!.trim().toUpperCase(),
      };
}
