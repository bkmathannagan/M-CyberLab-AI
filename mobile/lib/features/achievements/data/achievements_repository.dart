import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../domain/entities/achievement_models.dart';

abstract class AchievementsRepository {
  Future<AchievementsSummary> fetchSummary();
  Future<void> markAllNotificationsRead();
}

class AchievementsRepositoryImpl implements AchievementsRepository {
  AchievementsRepositoryImpl(this.dio);

  final Dio dio;

  @override
  Future<AchievementsSummary> fetchSummary() async {
    try {
      final response = await dio.get<Map<String, dynamic>>('/v1/achievements');
      return AchievementsSummary.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<void> markAllNotificationsRead() async {
    try {
      await dio.put<void>('/v1/notifications/read-all');
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

final achievementsRepositoryProvider = Provider<AchievementsRepository>((ref) {
  return AchievementsRepositoryImpl(ref.watch(dioProvider));
});

final achievementsSummaryProvider = FutureProvider<AchievementsSummary>((ref) async {
  return ref.watch(achievementsRepositoryProvider).fetchSummary();
});
