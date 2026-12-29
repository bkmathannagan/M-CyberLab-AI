import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/config/app_config.dart';
import '../../../core/i18n/app_strings.dart';
import '../../../core/theme/app_theme.dart';
import '../../auth/presentation/providers/auth_provider.dart';

class SettingsScreen extends ConsumerWidget {
  const SettingsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final strings = ref.watch(stringsProvider);
    final themeMode = ref.watch(themeModeProvider);
    final language = ref.watch(languageProvider);

    return Scaffold(
      appBar: AppBar(title: Text(strings.settingsTitle)),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Card(
            child: Column(
              children: [
                SwitchListTile(
                  secondary: Icon(
                    themeMode == ThemeMode.dark ? Icons.dark_mode : Icons.light_mode,
                    color: CyberLabColors.primary,
                  ),
                  title: Text(strings.appearance),
                  subtitle: Text(
                    themeMode == ThemeMode.dark ? strings.darkTheme : strings.lightTheme,
                  ),
                  value: themeMode == ThemeMode.dark,
                  onChanged: (isDark) => ref
                      .read(themeModeProvider.notifier)
                      .setThemeMode(isDark ? ThemeMode.dark : ThemeMode.light),
                ),
                const Divider(height: 1),
                ListTile(
                  leading: const Icon(Icons.language, color: CyberLabColors.accent),
                  title: Text(strings.languageLabel),
                  subtitle: Text(language == AppLanguage.ta ? 'தமிழ் (Tamil)' : 'English'),
                  trailing: SegmentedButton<AppLanguage>(
                    segments: const [
                      ButtonSegment(value: AppLanguage.en, label: Text('EN')),
                      ButtonSegment(value: AppLanguage.ta, label: Text('தமிழ்')),
                    ],
                    selected: {language},
                    onSelectionChanged: (selection) {
                      ref.read(languageProvider.notifier).setLanguage(selection.first);
                    },
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 12),
          Card(
            child: ListTile(
              leading: const Icon(Icons.dns_outlined),
              title: Text(strings.environmentInfo),
              subtitle: Text('${AppConfig.environment.name} • ${AppConfig.apiBaseUrl}'),
            ),
          ),
          const SizedBox(height: 20),
          FilledButton.icon(
            onPressed: () async {
              await ref.read(authControllerProvider.notifier).logout();
              if (context.mounted) {
                context.go('/login');
              }
            },
            style: FilledButton.styleFrom(
              backgroundColor: Colors.redAccent,
              foregroundColor: Colors.white,
              padding: const EdgeInsets.symmetric(vertical: 14),
            ),
            icon: const Icon(Icons.logout),
            label: Text(strings.signOut),
          ),
          const SizedBox(height: 10),
          OutlinedButton.icon(
            onPressed: () async {
              await ref.read(authControllerProvider.notifier).logout(revokeAllSessions: true);
              if (context.mounted) {
                context.go('/login');
              }
            },
            icon: const Icon(Icons.devices_outlined),
            label: Text(strings.signOutAll),
          ),
        ],
      ),
    );
  }
}
