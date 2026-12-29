import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../domain/entities/user_profile.dart';

abstract class ProfileRepository {
  Future<UserProfile> fetchProfile();
  Future<UserProfile> updateProfile(UpdateProfileInput input);
}

class ProfileRepositoryImpl implements ProfileRepository {
  ProfileRepositoryImpl(this.dio);

  final Dio dio;

  @override
  Future<UserProfile> fetchProfile() async {
    try {
      final response = await dio.get<Map<String, dynamic>>('/v1/users/profile');
      return UserProfile.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<UserProfile> updateProfile(UpdateProfileInput input) async {
    try {
      final response = await dio.put<Map<String, dynamic>>(
        '/v1/users/profile',
        data: input.toJson(),
      );
      return UserProfile.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

final profileRepositoryProvider = Provider<ProfileRepository>((ref) {
  return ProfileRepositoryImpl(ref.watch(dioProvider));
});

final userProfileProvider = FutureProvider<UserProfile>((ref) async {
  return ref.watch(profileRepositoryProvider).fetchProfile();
});
