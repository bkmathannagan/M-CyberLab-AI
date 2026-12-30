import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../domain/entities/tutor_models.dart';

abstract class TutorRepository {
  Future<List<TutorConversationListItem>> fetchConversations();
  Future<TutorConversationDetail> fetchConversation(String conversationId);
  Future<TutorConversationDetail> createConversation({
    String topic = 'General',
    String? initialPrompt,
  });
  Future<SendTutorMessageResult> sendMessage(String conversationId, String content);
  Future<void> deleteConversation(String conversationId);
}

class TutorRepositoryImpl implements TutorRepository {
  TutorRepositoryImpl(this.dio);

  final Dio dio;

  @override
  Future<List<TutorConversationListItem>> fetchConversations() async {
    try {
      final response = await dio.get<List<dynamic>>('/v1/tutor/conversations');
      return (response.data ?? const [])
          .map((e) => TutorConversationListItem.fromJson(e as Map<String, dynamic>))
          .toList();
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<TutorConversationDetail> fetchConversation(String conversationId) async {
    try {
      final response = await dio.get<Map<String, dynamic>>(
        '/v1/tutor/conversations/$conversationId',
      );
      return TutorConversationDetail.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<TutorConversationDetail> createConversation({
    String topic = 'General',
    String? initialPrompt,
  }) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/tutor/conversations',
        data: {
          'topic': topic,
          if (initialPrompt != null && initialPrompt.trim().isNotEmpty)
            'initialPrompt': initialPrompt.trim(),
        },
      );
      return TutorConversationDetail.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<SendTutorMessageResult> sendMessage(String conversationId, String content) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/tutor/conversations/$conversationId/messages',
        data: {'content': content.trim()},
      );
      return SendTutorMessageResult.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<void> deleteConversation(String conversationId) async {
    try {
      await dio.delete<void>('/v1/tutor/conversations/$conversationId');
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

final tutorRepositoryProvider = Provider<TutorRepository>((ref) {
  return TutorRepositoryImpl(ref.watch(dioProvider));
});

final tutorConversationsProvider = FutureProvider<List<TutorConversationListItem>>((ref) async {
  return ref.watch(tutorRepositoryProvider).fetchConversations();
});

final tutorConversationDetailProvider =
    FutureProvider.family<TutorConversationDetail, String>((ref, id) async {
  return ref.watch(tutorRepositoryProvider).fetchConversation(id);
});
