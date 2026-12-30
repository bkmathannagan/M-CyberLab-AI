import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

enum AppLanguage { en, ta }

class AppStrings {
  const AppStrings(this.language);

  final AppLanguage language;

  bool get isTamil => language == AppLanguage.ta;

  String get appName => 'CyberLab AI';
  String get tagline => isTamil
      ? 'கற்றுக்கொள். பயிற்சி செய். பாதுகாத்திடு. முன்னேறு.'
      : 'Learn. Practice. Secure. Evolve.';

  // Navigation
  String get navDashboard => isTamil ? 'முகப்பு' : 'Dashboard';
  String get navCourses => isTamil ? 'பாடநெறிகள்' : 'Courses';
  String get navLabs => isTamil ? 'ஆய்வகங்கள்' : 'Labs';
  String get navQuizzes => isTamil ? 'வினாடி வினா' : 'Quizzes';
  String get navTutor => isTamil ? 'AI வழிகாட்டி' : 'AI Tutor';
  String get navProfile => isTamil ? 'சுயவிவரம்' : 'Profile';
  String get navSettings => isTamil ? 'அமைப்புகள்' : 'Settings';

  // Splash & Auth
  String get checkingSession => isTamil ? 'அமர்வை சரிபார்க்கிறது...' : 'Verifying secure session...';
  String get loginTitle => isTamil ? 'மீண்டும் வருக' : 'Welcome back';
  String get loginSubtitle => isTamil
      ? 'உங்கள் CyberLab AI கணக்கில் உள்நுழையவும்.'
      : 'Sign in to continue your cybersecurity learning.';
  String get registerTitle => isTamil ? 'புதிய கணக்கு உருவாக்கு' : 'Create Account';
  String get registerSubtitle => isTamil
      ? 'CyberLab AI உடன் உங்கள் சைபர் பாதுகாப்பு பயணத்தைத் தொடங்குங்கள்.'
      : 'Join CyberLab AI to learn, practice, and evolve.';
  String get email => isTamil ? 'மின்னஞ்சல்' : 'Email';
  String get password => isTamil ? 'கடவுச்சொல்' : 'Password';
  String get confirmPassword => isTamil ? 'கடவுச்சொல்லை உறுதி செய்' : 'Confirm Password';
  String get firstName => isTamil ? 'முதல் பெயர்' : 'First Name';
  String get lastName => isTamil ? 'கடைசி பெயர்' : 'Last Name';
  String get displayName => isTamil ? 'காட்சிப் பெயர்' : 'Display Name';
  String get passwordHint => isTamil
      ? 'குறைந்தது 12 எழுத்துகள் (பெரிய/சிறிய எழுத்து, எண், குறியீடு)'
      : 'Min. 12 chars with uppercase, lowercase, number, and symbol';
  String get signIn => isTamil ? 'உள்நுழை' : 'Sign In';
  String get createAccount => isTamil ? 'கணக்கு உருவாக்கு' : 'Create Account';
  String get noAccountPrompt => isTamil ? 'கணக்கு இல்லையா? உருவாக்கு' : "Don't have an account? Register";
  String get haveAccountPrompt => isTamil ? 'ஏற்கனவே கணக்கு உள்ளதா? உள்நுழை' : 'Already have an account? Sign In';

  // Dashboard & Courses
  String get welcomeBack => isTamil ? 'நல்வரவு,' : 'Welcome back,';
  String get learningProgress => isTamil ? 'கற்றல் முன்னேற்றம்' : 'Learning Progress';
  String get overallCompletion => isTamil ? 'மொத்த நிறைவு' : 'Overall Completion';
  String get enrolledCourses => isTamil ? 'சேர்ந்த பாடநெறிகள்' : 'Enrolled Courses';
  String get completedLessons => isTamil ? 'முடித்த பாடங்கள்' : 'Completed Lessons';
  String get practiceLabs => isTamil ? 'பயிற்சி ஆய்வகங்கள்' : 'Practice Labs';
  String get quizPerformance => isTamil ? 'வினாடி வினா' : 'Quiz Performance';
  String get courseOverview => isTamil ? 'பாடநெறி சுருக்கம்' : 'Course Overview';
  String get recentActivities => isTamil ? 'சமீபத்திய செயல்பாடுகள்' : 'Recent Activities';
  String get recommendedLearning => isTamil ? 'பரிந்துரைக்கப்பட்ட கற்றல்' : 'Recommended Learning';
  String get noCoursesTitle => isTamil ? 'இன்னும் பாடநெறிகள் இல்லை' : 'No enrolled courses yet';
  String get noCoursesSubtitle => isTamil
      ? 'நீங்கள் சேரும் பாடநெறிகள் இங்கே தோன்றும்.'
      : 'Courses you enroll in will appear here with live progress.';
  String get noRecommendationsTitle => isTamil ? 'இன்னும் பரிந்துரைகள் இல்லை' : 'No recommendations yet';
  String get noRecommendationsSubtitle => isTamil
      ? 'புதிய பாடத்திட்டங்கள் வெளியிடப்பட்டவுடன் இங்கே தோன்றும்.'
      : 'Personalized learning tracks will appear once published.';

  // Profile
  String get profileTitle => isTamil ? 'சுயவிவரம்' : 'Profile';
  String get bio => isTamil ? 'சுய அறிமுகம்' : 'Bio';
  String get organization => isTamil ? 'நிறுவனம்' : 'Organization';
  String get jobTitle => isTamil ? 'பதவி' : 'Job Title';
  String get countryCode => isTamil ? 'நாட்டுக் குறியீடு (எ.கா. IN)' : 'Country Code (e.g. IN)';
  String get saveChanges => isTamil ? 'மாற்றங்களைச் சேமி' : 'Save Changes';
  String get profileSaved => isTamil ? 'சுயவிவரம் புதுப்பிக்கப்பட்டது.' : 'Profile updated successfully.';

  // Settings & Logout
  String get settingsTitle => isTamil ? 'அமைப்புகள்' : 'Settings';
  String get appearance => isTamil ? 'தோற்றம்' : 'Appearance';
  String get darkTheme => isTamil ? 'இருள் தீம்' : 'Dark Theme';
  String get lightTheme => isTamil ? 'ஒளி தீம்' : 'Light Theme';
  String get languageLabel => isTamil ? 'மொழி' : 'Language';
  String get environmentInfo => isTamil ? 'சூழல் விவரம்' : 'Environment';
  String get signOut => isTamil ? 'வெளியேறு' : 'Sign Out';
  String get signOutAll => isTamil ? 'அனைத்து சாதனங்களிலிருந்தும் வெளியேறு' : 'Sign Out All Devices';

  // Common
  String get retry => isTamil ? 'மீண்டும் முயற்சி' : 'Retry';
  String get offlineBanner => isTamil
      ? 'இணைய இணைப்பு இல்லை. உங்கள் பிணையத்தை சரிபார்க்கவும்.'
      : 'You appear to be offline. Please check your connection.';
}

class LanguageNotifier extends Notifier<AppLanguage> {
  static const _storageKey = 'cyberlab_language';

  @override
  AppLanguage build() {
    _loadSaved();
    return AppLanguage.en;
  }

  Future<void> _loadSaved() async {
    final prefs = await SharedPreferences.getInstance();
    final saved = prefs.getString(_storageKey);
    if (saved == 'ta') {
      state = AppLanguage.ta;
    } else if (saved == 'en') {
      state = AppLanguage.en;
    }
  }

  Future<void> setLanguage(AppLanguage lang) async {
    state = lang;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_storageKey, lang == AppLanguage.ta ? 'ta' : 'en');
  }

  Future<void> toggle() =>
      setLanguage(state == AppLanguage.en ? AppLanguage.ta : AppLanguage.en);
}

final languageProvider = NotifierProvider<LanguageNotifier, AppLanguage>(
  LanguageNotifier.new,
);

final stringsProvider = Provider<AppStrings>((ref) {
  final lang = ref.watch(languageProvider);
  return AppStrings(lang);
});
