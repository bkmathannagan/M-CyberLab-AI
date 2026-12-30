import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../domain/entities/course_models.dart';

abstract class CoursesRepository {
  Future<List<CourseListItem>> fetchCatalog({String? search, String? difficulty});
  Future<CourseDetail> fetchCourseDetail(String courseId);
  Future<void> enroll(String courseId);
  Future<void> unenroll(String courseId);
  Future<void> setLessonCompletion(String courseId, String lessonId, bool isCompleted);
}

class CoursesRepositoryImpl implements CoursesRepository {
  CoursesRepositoryImpl(this.dio);

  final Dio dio;

  @override
  Future<List<CourseListItem>> fetchCatalog({String? search, String? difficulty}) async {
    try {
      final response = await dio.get<List<dynamic>>(
        '/v1/courses',
        queryParameters: {
          if (search != null && search.trim().isNotEmpty) 'search': search.trim(),
          if (difficulty != null && difficulty.isNotEmpty && difficulty != 'All')
            'difficulty': difficulty,
        },
      );
      return (response.data ?? const [])
          .map((e) => CourseListItem.fromJson(e as Map<String, dynamic>))
          .toList();
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<CourseDetail> fetchCourseDetail(String courseId) async {
    try {
      final response = await dio.get<Map<String, dynamic>>('/v1/courses/$courseId');
      return CourseDetail.fromJson(response.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<void> enroll(String courseId) async {
    try {
      await dio.post<void>('/v1/courses/$courseId/enroll');
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<void> unenroll(String courseId) async {
    try {
      await dio.delete<void>('/v1/courses/$courseId/enroll');
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<void> setLessonCompletion(String courseId, String lessonId, bool isCompleted) async {
    try {
      await dio.put<void>(
        '/v1/courses/$courseId/lessons/$lessonId/progress',
        data: {'isCompleted': isCompleted},
      );
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

final coursesRepositoryProvider = Provider<CoursesRepository>((ref) {
  return CoursesRepositoryImpl(ref.watch(dioProvider));
});

final coursesCatalogProvider = FutureProvider<List<CourseListItem>>((ref) async {
  return ref.watch(coursesRepositoryProvider).fetchCatalog();
});

final courseDetailProvider = FutureProvider.family<CourseDetail, String>((ref, courseId) async {
  return ref.watch(coursesRepositoryProvider).fetchCourseDetail(courseId);
});
