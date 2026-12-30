import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../domain/entities/lab_models.dart';

abstract class LabsRepository {
  Future<List<PracticeLabListItem>> fetchCatalog({String? search, String? difficulty});
  Future<PracticeLabDetail> fetchLabDetail(String labId);
  Future<PracticeLabDetail> startLab(String labId);
  Future<LabTaskCompletionResult> completeTask(String labId, String taskId, {String? flag});
  Future<LabSandboxInstance> startSandbox(String labId);
  Future<String> execSandboxCommand(String labId, String command);
  Future<LabSandboxInstance> stopSandbox(String labId);
}

class LabsRepositoryImpl implements LabsRepository {
  LabsRepositoryImpl(this.dio);

  final Dio dio;

  @override
  Future<List<PracticeLabListItem>> fetchCatalog({String? search, String? difficulty}) async {
    try {
      final response = await dio.get<List<dynamic>>(
        '/v1/labs',
        queryParameters: {
          if (search != null && search.trim().isNotEmpty) 'search': search.trim(),
          if (difficulty != null && difficulty.isNotEmpty && difficulty != 'All')
            'difficulty': difficulty,
        },
      );
      return (response.data ?? const [])
          .map((e) => PracticeLabListItem.fromJson(e as Map<String, dynamic>))
          .toList();
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<PracticeLabDetail> fetchLabDetail(String labId) async {
    try {
      final response = await dio.get<Map<String, dynamic>>('/v1/labs/$labId');
      return PracticeLabDetail.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<PracticeLabDetail> startLab(String labId) async {
    try {
      final response = await dio.post<Map<String, dynamic>>('/v1/labs/$labId/start');
      return PracticeLabDetail.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<LabTaskCompletionResult> completeTask(
    String labId,
    String taskId, {
    String? flag,
  }) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/labs/$labId/tasks/$taskId/complete',
        data: {'flag': flag?.trim().isNotEmpty == true ? flag!.trim() : null},
      );
      return LabTaskCompletionResult.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<LabSandboxInstance> startSandbox(String labId) async {
    try {
      final response = await dio.post<Map<String, dynamic>>('/v1/labs/$labId/sandbox/start');
      return LabSandboxInstance.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<String> execSandboxCommand(String labId, String command) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/labs/$labId/sandbox/exec',
        data: {'command': command.trim()},
      );
      return response.data?['outputText'] as String? ?? '';
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<LabSandboxInstance> stopSandbox(String labId) async {
    try {
      final response = await dio.post<Map<String, dynamic>>('/v1/labs/$labId/sandbox/stop');
      return LabSandboxInstance.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

final labsRepositoryProvider = Provider<LabsRepository>((ref) {
  return LabsRepositoryImpl(ref.watch(dioProvider));
});

final labsCatalogProvider = FutureProvider<List<PracticeLabListItem>>((ref) async {
  return ref.watch(labsRepositoryProvider).fetchCatalog();
});

final labDetailProvider = FutureProvider.family<PracticeLabDetail, String>((ref, labId) async {
  return ref.watch(labsRepositoryProvider).fetchLabDetail(labId);
});
