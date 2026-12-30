import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../domain/entities/organization_models.dart';

class OrganizationsRepositoryImpl {
  OrganizationsRepositoryImpl(this.dio);

  final Dio dio;

  Future<List<OrganizationListItem>> fetchMine() async {
    try {
      final response = await dio.get<List<dynamic>>('/v1/organizations/mine');
      return (response.data ?? const [])
          .map((e) => OrganizationListItem.fromJson(e as Map<String, dynamic>))
          .toList();
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<OrganizationDetail> createOrganization(String name, {String? domain}) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/organizations',
        data: {
          'name': name.trim(),
          if (domain != null && domain.trim().isNotEmpty) 'domain': domain.trim(),
        },
      );
      return OrganizationDetail.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<OrganizationDetail> updatePlan(String orgId, String planTier) async {
    try {
      final response = await dio.put<Map<String, dynamic>>(
        '/v1/organizations/$orgId/plan',
        data: {'planTier': planTier},
      );
      return OrganizationDetail.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

final organizationsRepositoryProvider = Provider<OrganizationsRepositoryImpl>((ref) {
  return OrganizationsRepositoryImpl(ref.watch(dioProvider));
});
