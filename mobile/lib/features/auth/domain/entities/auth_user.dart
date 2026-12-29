class AuthUser {
  const AuthUser({
    required this.id,
    required this.email,
    required this.emailConfirmed,
    required this.isActive,
    required this.firstName,
    required this.lastName,
    required this.roles,
    this.displayName,
  });

  final String id;
  final String email;
  final bool emailConfirmed;
  final bool isActive;
  final String firstName;
  final String lastName;
  final String? displayName;
  final List<String> roles;

  String get fullName =>
      (displayName != null && displayName!.trim().isNotEmpty)
          ? displayName!.trim()
          : '$firstName $lastName'.trim();

  factory AuthUser.fromJson(Map<String, dynamic> json) {
    final rawRoles = (json['roles'] as List<dynamic>?) ?? const [];
    return AuthUser(
      id: json['id']?.toString() ?? '',
      email: json['email']?.toString() ?? '',
      emailConfirmed: json['emailConfirmed'] == true,
      isActive: json['isActive'] != false,
      firstName: json['firstName']?.toString() ?? '',
      lastName: json['lastName']?.toString() ?? '',
      displayName: json['displayName']?.toString(),
      roles: rawRoles.map((e) => e.toString()).toList(),
    );
  }
}

class AuthSession {
  const AuthSession({
    required this.accessToken,
    required this.refreshToken,
    required this.accessTokenExpiresAtUtc,
    required this.refreshTokenExpiresAtUtc,
    required this.user,
  });

  final String accessToken;
  final String refreshToken;
  final DateTime accessTokenExpiresAtUtc;
  final DateTime refreshTokenExpiresAtUtc;
  final AuthUser user;

  factory AuthSession.fromJson(Map<String, dynamic> json) {
    return AuthSession(
      accessToken: json['accessToken']?.toString() ?? '',
      refreshToken: json['refreshToken']?.toString() ?? '',
      accessTokenExpiresAtUtc: DateTime.parse(json['accessTokenExpiresAtUtc'] as String),
      refreshTokenExpiresAtUtc: DateTime.parse(json['refreshTokenExpiresAtUtc'] as String),
      user: AuthUser.fromJson(json['user'] as Map<String, dynamic>),
    );
  }
}
