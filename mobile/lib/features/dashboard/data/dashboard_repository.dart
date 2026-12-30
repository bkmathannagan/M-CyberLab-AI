import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/storage/offline_cache_service.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../domain/entities/dashboard_summary.dart';

abstract class DashboardRepository {
  Future<DashboardSummary> fetchSummary();
}

class DashboardRepositoryImpl implements DashboardRepository {
  DashboardRepositoryImpl(this.dio, {this.cache});

  final Dio dio;
  final OfflineCacheService? cache;

  static const _cacheKey = 'dashboard_summary';

  @override
  Future<DashboardSummary> fetchSummary() async {
    try {
      final response = await dio.get<Map<String, dynamic>>('/v1/dashboard');
      final data = response.data!;
      if (cache != null) {
        try {
          await cache!.writeJson(_cacheKey, data);
        } catch (_) {
          // Ignore cache write errors in test environments without SharedPreferences plugin
        }
      }
      return DashboardSummary.fromJson(data);
    } on DioException catch (e) {
      final apiErr = ApiException.fromDio(e);
      if (apiErr.isOffline && cache != null) {
        final cached = await cache!.readJsonMap(_cacheKey);
        if (cached != null) {
          return DashboardSummary.fromJson(cached);
        }
      }
      throw apiErr;
    }
  }
}

final offlineCacheProvider = Provider<OfflineCacheService>((ref) => OfflineCacheService());

final dashboardRepositoryProvider = Provider<DashboardRepository>((ref) {
  return DashboardRepositoryImpl(
    ref.watch(dioProvider),
    cache: ref.watch(offlineCacheProvider),
  );
});

final dashboardSummaryProvider = FutureProvider<DashboardSummary>((ref) async {
  return ref.watch(dashboardRepositoryProvider).fetchSummary();
});
