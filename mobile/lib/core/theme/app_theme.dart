import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:shared_preferences/shared_preferences.dart';

class CyberLabColors {
  const CyberLabColors._();

  // Brand dark palette
  static const Color darkBackground = Color(0xFF0B1120);
  static const Color darkCard = Color(0xFF151F32);
  static const Color darkBorder = Color(0xFF23304A);
  static const Color primary = Color(0xFF8B5CF6);
  static const Color accent = Color(0xFF22C55E);
  static const Color darkText = Color(0xFFF8FAFC);
  static const Color darkSecondary = Color(0xFF94A3B8);

  // Light palette counterparts
  static const Color lightBackground = Color(0xFFF8FAFC);
  static const Color lightCard = Color(0xFFFFFFFF);
  static const Color lightBorder = Color(0xFFE2E8F0);
  static const Color lightText = Color(0xFF0F172A);
  static const Color lightSecondary = Color(0xFF475569);
}

class AppTheme {
  const AppTheme._();

  static ThemeData dark() {
    const colorScheme = ColorScheme.dark(
      primary: CyberLabColors.primary,
      secondary: CyberLabColors.accent,
      surface: CyberLabColors.darkCard,
      onPrimary: Colors.white,
      onSecondary: Colors.black,
      onSurface: CyberLabColors.darkText,
    );

    return ThemeData(
      useMaterial3: true,
      brightness: Brightness.dark,
      colorScheme: colorScheme,
      scaffoldBackgroundColor: CyberLabColors.darkBackground,
      appBarTheme: const AppBarTheme(
        backgroundColor: CyberLabColors.darkCard,
        foregroundColor: CyberLabColors.darkText,
        elevation: 0,
        centerTitle: false,
      ),
      cardTheme: CardThemeData(
        color: CyberLabColors.darkCard,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(14),
          side: const BorderSide(color: CyberLabColors.darkBorder),
        ),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: CyberLabColors.darkBackground,
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(10),
          borderSide: const BorderSide(color: CyberLabColors.darkBorder),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(10),
          borderSide: const BorderSide(color: CyberLabColors.darkBorder),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(10),
          borderSide: const BorderSide(color: CyberLabColors.primary, width: 1.5),
        ),
      ),
      navigationBarTheme: const NavigationBarThemeData(
        backgroundColor: CyberLabColors.darkCard,
        indicatorColor: Color(0x338B5CF6),
      ),
    );
  }

  static ThemeData light() {
    const colorScheme = ColorScheme.light(
      primary: CyberLabColors.primary,
      secondary: CyberLabColors.accent,
      surface: CyberLabColors.lightCard,
      onPrimary: Colors.white,
      onSecondary: Colors.white,
      onSurface: CyberLabColors.lightText,
    );

    return ThemeData(
      useMaterial3: true,
      brightness: Brightness.light,
      colorScheme: colorScheme,
      scaffoldBackgroundColor: CyberLabColors.lightBackground,
      appBarTheme: const AppBarTheme(
        backgroundColor: CyberLabColors.lightCard,
        foregroundColor: CyberLabColors.lightText,
        elevation: 0,
        centerTitle: false,
      ),
      cardTheme: CardThemeData(
        color: CyberLabColors.lightCard,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(14),
          side: const BorderSide(color: CyberLabColors.lightBorder),
        ),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: CyberLabColors.lightBackground,
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(10),
          borderSide: const BorderSide(color: CyberLabColors.lightBorder),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(10),
          borderSide: const BorderSide(color: CyberLabColors.lightBorder),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(10),
          borderSide: const BorderSide(color: CyberLabColors.primary, width: 1.5),
        ),
      ),
      navigationBarTheme: const NavigationBarThemeData(
        backgroundColor: CyberLabColors.lightCard,
        indicatorColor: Color(0x268B5CF6),
      ),
    );
  }
}

class ThemeModeNotifier extends Notifier<ThemeMode> {
  static const _storageKey = 'cyberlab_theme_mode';

  @override
  ThemeMode build() {
    _loadSaved();
    return ThemeMode.dark;
  }

  Future<void> _loadSaved() async {
    final prefs = await SharedPreferences.getInstance();
    final saved = prefs.getString(_storageKey);
    if (saved == 'light') {
      state = ThemeMode.light;
    } else if (saved == 'dark') {
      state = ThemeMode.dark;
    }
  }

  Future<void> setThemeMode(ThemeMode mode) async {
    state = mode;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_storageKey, mode == ThemeMode.light ? 'light' : 'dark');
  }

  Future<void> toggle() =>
      setThemeMode(state == ThemeMode.dark ? ThemeMode.light : ThemeMode.dark);
}

final themeModeProvider = NotifierProvider<ThemeModeNotifier, ThemeMode>(
  ThemeModeNotifier.new,
);
