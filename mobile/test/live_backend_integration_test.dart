import 'package:flutter_test/flutter_test.dart';

import 'package:cyberlab_ai_mobile/core/network/dio_client.dart';
import 'package:cyberlab_ai_mobile/core/storage/secure_token_storage.dart';
import 'package:cyberlab_ai_mobile/features/achievements/data/achievements_repository.dart';
import 'package:cyberlab_ai_mobile/features/auth/data/repositories/auth_repository_impl.dart';
import 'package:cyberlab_ai_mobile/features/courses/data/courses_repository.dart';
import 'package:cyberlab_ai_mobile/features/dashboard/data/dashboard_repository.dart';
import 'package:cyberlab_ai_mobile/features/labs/data/labs_repository.dart';
import 'package:cyberlab_ai_mobile/features/organizations/data/organizations_repository.dart';
import 'package:cyberlab_ai_mobile/features/profile/data/profile_repository.dart';
import 'package:cyberlab_ai_mobile/features/profile/domain/entities/user_profile.dart';
import 'package:cyberlab_ai_mobile/features/quizzes/data/quizzes_repository.dart';
import 'package:cyberlab_ai_mobile/features/tutor/data/tutor_repository.dart';

class _TestSecureStorage implements TokenStorage {
  String? _value;

  @override
  Future<void> saveRefreshToken(String refreshToken) async {
    _value = refreshToken;
  }

  @override
  Future<String?> readRefreshToken() async => _value;

  @override
  Future<void> clearRefreshToken() async {
    _value = null;
  }
}

void main() {
  const liveApiBaseUrl = String.fromEnvironment('LIVE_API_BASE_URL', defaultValue: '');

  test(
    'Real backend end-to-end flow: register, login, dashboard, profile, courses, quizzes, labs, refresh rotation, logout',
    () async {
      final tokenStorage = _TestSecureStorage();
      final accessTokenStore = AccessTokenStore();
      var sessionExpiredCalled = false;

      final dio = DioClientFactory.create(
        accessTokenStore: accessTokenStore,
        tokenStorage: tokenStorage,
        baseUrl: liveApiBaseUrl,
        onSessionExpired: () => sessionExpiredCalled = true,
      );

      final authRepo = AuthRepositoryImpl(
        dio: dio,
        accessTokenStore: accessTokenStore,
        tokenStorage: tokenStorage,
      );
      final dashboardRepo = DashboardRepositoryImpl(dio);
      final profileRepo = ProfileRepositoryImpl(dio);

      final uniqueEmail = 'flutter.${DateTime.now().microsecondsSinceEpoch}@cyberlab.ai';
      const password = 'CyberLab!MobileTest2026';

      // 1. Registration
      final registered = await authRepo.register(
        email: uniqueEmail,
        password: password,
        confirmPassword: password,
        firstName: 'Meera',
        lastName: 'Sundar',
        displayName: 'Meera S.',
      );
      expect(registered.accessToken, isNotEmpty);
      expect(registered.refreshToken, isNotEmpty);
      expect(await tokenStorage.readRefreshToken(), equals(registered.refreshToken));

      // 2. Login
      final loggedIn = await authRepo.login(email: uniqueEmail, password: password);
      expect(loggedIn.user.email, equals(uniqueEmail));
      expect(loggedIn.user.roles, contains('PublicUser'));
      final initialRefreshToken = await tokenStorage.readRefreshToken();
      expect(initialRefreshToken, isNotNull);

      // 3. Dashboard Loading (real SQL Server data)
      final dashboard = await dashboardRepo.fetchSummary();
      expect(dashboard.displayName, equals('Meera S.'));
      expect(dashboard.roles, contains('PublicUser'));
      expect(dashboard.recentActivities, isNotEmpty);

      // 4. Profile Retrieval & Update
      final profile = await profileRepo.fetchProfile();
      expect(profile.email, equals(uniqueEmail));

      final updatedProfile = await profileRepo.updateProfile(
        const UpdateProfileInput(
          firstName: 'Meera',
          lastName: 'Sundar',
          displayName: 'Meera Cyber',
          organization: 'CyberLab AI',
          jobTitle: 'Mobile Security Engineer',
          countryCode: 'IN',
        ),
      );
      expect(updatedProfile.displayName, equals('Meera Cyber'));
      expect(updatedProfile.organization, equals('CyberLab AI'));
      expect(updatedProfile.countryCode, equals('IN'));

      // 5. Courses Catalog, Enrollment, Lesson Completion
      final coursesRepo = CoursesRepositoryImpl(dio);
      final catalog = await coursesRepo.fetchCatalog();
      expect(catalog, isNotEmpty);

      final targetCourse = catalog.first;
      await coursesRepo.enroll(targetCourse.id);

      final courseDetail = await coursesRepo.fetchCourseDetail(targetCourse.id);
      expect(courseDetail.isEnrolled, isTrue);
      expect(courseDetail.lessons, isNotEmpty);

      await coursesRepo.setLessonCompletion(targetCourse.id, courseDetail.lessons.first.id, true);

      final updatedDetail = await coursesRepo.fetchCourseDetail(targetCourse.id);
      expect(updatedDetail.completedLessonsCount, equals(1));
      expect(updatedDetail.progressPercentage, greaterThan(0));

      // 6. Quizzes Catalog & Graded Attempt Submission
      final quizzesRepo = QuizzesRepositoryImpl(dio);
      final quizzes = await quizzesRepo.fetchCatalog();
      expect(quizzes, isNotEmpty);

      final quizDetail = await quizzesRepo.fetchQuizDetail(quizzes.first.id);
      expect(quizDetail.questions, isNotEmpty);

      final answers = {for (final q in quizDetail.questions) q.id: 'B'};
      final attemptResult = await quizzesRepo.submitAttempt(quizDetail.id, answers);
      expect(attemptResult.totalQuestions, equals(quizDetail.questions.length));
      expect(attemptResult.review.length, equals(quizDetail.questions.length));

      // 7. Practice Labs Catalog, Start Session & Complete Checklist Task
      final labsRepo = LabsRepositoryImpl(dio);
      final labs = await labsRepo.fetchCatalog();
      expect(labs, isNotEmpty);

      final startedLab = await labsRepo.startLab(labs.first.id);
      expect(startedLab.isStarted, isTrue);
      final checklistTask = startedLab.tasks.firstWhere((t) => !t.requiresFlag);
      final taskRes = await labsRepo.completeTask(startedLab.id, checklistTask.id);
      expect(taskRes.taskCompleted, isTrue);
      expect(taskRes.completedTasksCount, greaterThanOrEqualTo(1));

      // 7a. Phase 4 Live Cyber Range Sandbox Start, Command Exec & Stop
      final sandbox = await labsRepo.startSandbox(startedLab.id);
      expect(sandbox.status, equals('Running'));
      final helpOutput = await labsRepo.execSandboxCommand(startedLab.id, 'help');
      expect(helpOutput, contains('Available Cyber Range Commands'));
      final stoppedSandbox = await labsRepo.stopSandbox(startedLab.id);
      expect(stoppedSandbox.status, equals('Stopped'));

      // 7b. AI Cybersecurity Tutor Conversation & Message Flow
      final tutorRepo = TutorRepositoryImpl(dio);
      final tutorConv = await tutorRepo.createConversation(
        topic: 'OWASP Top 10',
        initialPrompt: 'How do I prevent SQL Injection?',
      );
      expect(tutorConv.messages.length, equals(2));
      final tutorReply = await tutorRepo.sendMessage(
        tutorConv.id,
        'Why use HttpOnly cookies for refresh tokens?',
      );
      expect(tutorReply.assistantMessage.content, isNotEmpty);
      await tutorRepo.deleteConversation(tutorConv.id);

      // 7c. Achievements, Badges & Leaderboard
      final achievementsRepo = AchievementsRepositoryImpl(dio);
      final achievements = await achievementsRepo.fetchSummary();
      expect(achievements.totalPoints, greaterThan(0));
      expect(achievements.badges, isNotEmpty);

      // 7d. Phase 5 Enterprise Organization Workspace & Plan Upgrade
      final orgsRepo = OrganizationsRepositoryImpl(dio);
      final createdOrg = await orgsRepo.createOrganization('Mobile SOC Team');
      expect(createdOrg.planTier, equals('Free'));
      expect(createdOrg.maxSeats, equals(5));
      final upgradedOrg = await orgsRepo.updatePlan(createdOrg.id, 'Pro');
      expect(upgradedOrg.planTier, equals('Pro'));
      expect(upgradedOrg.maxSeats, equals(25));

      // 8. Automatic Refresh Token Rotation via AuthInterceptor on 401
      accessTokenStore.setToken('expired.invalid.jwt');
      final dashboardAfterAutoRefresh = await dashboardRepo.fetchSummary();
      expect(dashboardAfterAutoRefresh.displayName, equals('Meera Cyber'));
      expect(dashboardAfterAutoRefresh.learningProgress.enrolledCoursesCount, equals(1));
      expect(dashboardAfterAutoRefresh.learningProgress.completedLessonsCount, equals(1));
      expect(dashboardAfterAutoRefresh.learningProgress.completedQuizzesCount, greaterThanOrEqualTo(1));
      expect(dashboardAfterAutoRefresh.learningProgress.averageQuizScore, isNotNull);

      final rotatedRefreshToken = await tokenStorage.readRefreshToken();
      expect(rotatedRefreshToken, isNotNull);
      expect(rotatedRefreshToken, isNot(equals(initialRefreshToken)));
      expect(sessionExpiredCalled, isFalse);

      // 9. Logout & Token Revocation
      await authRepo.logout();
      expect(accessTokenStore.token, isNull);
      expect(await tokenStorage.readRefreshToken(), isNull);
      expect(await authRepo.restoreSession(), isNull);

      // 10. Password Reset Request (Forgot Password Flow)
      final resetMsg = await authRepo.forgotPassword(email: uniqueEmail);
      expect(resetMsg, isNotEmpty);
    },
    skip: liveApiBaseUrl.isEmpty
        ? 'Pass --dart-define=LIVE_API_BASE_URL=http://127.0.0.1:5000/api to run live backend tests.'
        : false,
  );
}
