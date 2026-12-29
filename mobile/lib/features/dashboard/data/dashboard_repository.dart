import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../domain/entities/dashboard_summary.dart';

abstract class DashboardRepository {
  Future<DashboardSummary> fetchSummary();
}

class DashboardRepositoryImpl implements DashboardRepository {
  DashboardRepositoryImpl(this.dio);

  final Dio dio;

  @override
  Future<DashboardSummary> fetchSummary() async {
    try {
      final response = await dio.get<Map<String, dynamic>>('/v1/dashboard');
      return DashboardSummary.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

final dashboardRepositoryProvider = Provider<DashboardRepository>((ref) {
  return DashboardRepositoryImpl(ref.watch(dioProvider));
});

final dashboardSummaryProvider = FutureProvider<DashboardSummary>((ref) async {
  return ref.watch(dashboardRepositoryProvider).fetchSummary();
});
