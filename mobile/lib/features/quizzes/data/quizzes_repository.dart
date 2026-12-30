import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../domain/entities/quiz_models.dart';

abstract class QuizzesRepository {
  Future<List<QuizListItem>> fetchCatalog({String? search, String? difficulty});
  Future<QuizDetail> fetchQuizDetail(String quizId);
  Future<QuizAttemptResult> submitAttempt(
    String quizId,
    Map<String, String> answersByQuestionId,
  );
}

class QuizzesRepositoryImpl implements QuizzesRepository {
  QuizzesRepositoryImpl(this.dio);

  final Dio dio;

  @override
  Future<List<QuizListItem>> fetchCatalog({String? search, String? difficulty}) async {
    try {
      final response = await dio.get<List<dynamic>>(
        '/v1/quizzes',
        queryParameters: {
          if (search != null && search.trim().isNotEmpty) 'search': search.trim(),
          if (difficulty != null && difficulty.isNotEmpty && difficulty != 'All')
            'difficulty': difficulty,
        },
      );
      return (response.data ?? const [])
          .map((e) => QuizListItem.fromJson(e as Map<String, dynamic>))
          .toList();
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<QuizDetail> fetchQuizDetail(String quizId) async {
    try {
      final response = await dio.get<Map<String, dynamic>>('/v1/quizzes/$quizId');
      return QuizDetail.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<QuizAttemptResult> submitAttempt(
    String quizId,
    Map<String, String> answersByQuestionId,
  ) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/quizzes/$quizId/attempts',
        data: {
          'answers': answersByQuestionId.entries
              .map((e) => {'questionId': e.key, 'selectedOption': e.value})
              .toList(),
        },
      );
      return QuizAttemptResult.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

final quizzesRepositoryProvider = Provider<QuizzesRepository>((ref) {
  return QuizzesRepositoryImpl(ref.watch(dioProvider));
});

final quizzesCatalogProvider = FutureProvider<List<QuizListItem>>((ref) async {
  return ref.watch(quizzesRepositoryProvider).fetchCatalog();
});

final quizDetailProvider = FutureProvider.family<QuizDetail, String>((ref, quizId) async {
  return ref.watch(quizzesRepositoryProvider).fetchQuizDetail(quizId);
});
