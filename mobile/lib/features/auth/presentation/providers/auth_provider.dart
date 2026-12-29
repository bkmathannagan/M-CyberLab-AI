import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/network/dio_client.dart';
import '../../../../core/storage/secure_token_storage.dart';
import '../../data/repositories/auth_repository_impl.dart';
import '../../domain/entities/auth_user.dart';
import '../../domain/repositories/auth_repository.dart';

enum AuthStatus {
  initializing,
  authenticated,
  unauthenticated,
}

class AuthState {
  const AuthState({
    required this.status,
    this.user,
    this.errorMessage,
    this.isOffline = false,
  });

  final AuthStatus status;
  final AuthUser? user;
  final String? errorMessage;
  final bool isOffline;

  bool get isAuthenticated => status == AuthStatus.authenticated && user != null;

  AuthState copyWith({
    AuthStatus? status,
    AuthUser? user,
    bool clearUser = false,
    String? errorMessage,
    bool clearError = false,
    bool? isOffline,
  }) {
    return AuthState(
      status: status ?? this.status,
      user: clearUser ? null : (user ?? this.user),
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
      isOffline: isOffline ?? this.isOffline,
    );
  }
}

final accessTokenStoreProvider = Provider<AccessTokenStore>((ref) {
  return AccessTokenStore();
});

final tokenStorageProvider = Provider<TokenStorage>((ref) {
  return SecureTokenStorage();
});

final dioProvider = Provider<Dio>((ref) {
  final accessTokenStore = ref.watch(accessTokenStoreProvider);
  final tokenStorage = ref.watch(tokenStorageProvider);

  return DioClientFactory.create(
    accessTokenStore: accessTokenStore,
    tokenStorage: tokenStorage,
    onSessionExpired: () {
      ref.read(authControllerProvider.notifier).markSessionExpired();
    },
  );
});

final authRepositoryProvider = Provider<AuthRepository>((ref) {
  return AuthRepositoryImpl(
    dio: ref.watch(dioProvider),
    accessTokenStore: ref.watch(accessTokenStoreProvider),
    tokenStorage: ref.watch(tokenStorageProvider),
  );
});

class AuthController extends Notifier<AuthState> {
  @override
  AuthState build() {
    return const AuthState(status: AuthStatus.initializing);
  }

  Future<void> initialize() async {
    state = const AuthState(status: AuthStatus.initializing);
    try {
      final session = await ref.read(authRepositoryProvider).restoreSession();
      if (session != null) {
        state = AuthState(status: AuthStatus.authenticated, user: session.user);
      } else {
        state = const AuthState(status: AuthStatus.unauthenticated);
      }
    } on ApiException catch (e) {
      state = AuthState(
        status: AuthStatus.unauthenticated,
        errorMessage: e.message,
        isOffline: e.isOffline,
      );
    } catch (_) {
      state = const AuthState(status: AuthStatus.unauthenticated);
    }
  }

  Future<void> login({
    required String email,
    required String password,
  }) async {
    state = state.copyWith(clearError: true, isOffline: false);
    final session = await ref.read(authRepositoryProvider).login(
          email: email,
          password: password,
        );
    state = AuthState(status: AuthStatus.authenticated, user: session.user);
  }

  Future<void> register({
    required String email,
    required String password,
    required String confirmPassword,
    required String firstName,
    required String lastName,
    String? displayName,
  }) async {
    state = state.copyWith(clearError: true, isOffline: false);
    final session = await ref.read(authRepositoryProvider).register(
          email: email,
          password: password,
          confirmPassword: confirmPassword,
          firstName: firstName,
          lastName: lastName,
          displayName: displayName,
        );
    state = AuthState(status: AuthStatus.authenticated, user: session.user);
  }

  Future<void> logout({bool revokeAllSessions = false}) async {
    await ref.read(authRepositoryProvider).logout(revokeAllSessions: revokeAllSessions);
    state = const AuthState(status: AuthStatus.unauthenticated);
  }

  void markSessionExpired() {
    state = const AuthState(
      status: AuthStatus.unauthenticated,
      errorMessage: 'Your session expired. Please sign in again.',
    );
  }

  void updateUserDisplay({
    required String firstName,
    required String lastName,
    String? displayName,
  }) {
    final current = state.user;
    if (current == null) return;
    state = state.copyWith(
      user: AuthUser(
        id: current.id,
        email: current.email,
        emailConfirmed: current.emailConfirmed,
        isActive: current.isActive,
        firstName: firstName,
        lastName: lastName,
        displayName: displayName,
        roles: current.roles,
      ),
    );
  }
}

final authControllerProvider = NotifierProvider<AuthController, AuthState>(
  AuthController.new,
);
