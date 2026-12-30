import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/theme/app_theme.dart';
import '../data/achievements_repository.dart';

class AchievementsScreen extends ConsumerWidget {
  const AchievementsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final asyncData = ref.watch(achievementsSummaryProvider);

    return Scaffold(
      appBar: AppBar(
        title: const Text('Achievements'),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: () => ref.invalidate(achievementsSummaryProvider),
          ),
        ],
      ),
      body: asyncData.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (err, _) => Center(child: Text('$err')),
        data: (summary) => ListView(
          padding: const EdgeInsets.all(16),
          children: [
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          '${summary.totalPoints} XP',
                          style: Theme.of(context).textTheme.headlineSmall?.copyWith(
                                fontWeight: FontWeight.bold,
                                color: CyberLabColors.accent,
                              ),
                        ),
                        Text(
                          '${summary.earnedBadgesCount}/${summary.totalBadgesCount} badges earned',
                        ),
                      ],
                    ),
                    const Icon(Icons.emoji_events, size: 36, color: CyberLabColors.primary),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
            Text(
              'Badges',
              style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.bold),
            ),
            const SizedBox(height: 8),
            ...summary.badges.map(
              (b) => Card(
                margin: const EdgeInsets.only(bottom: 8),
                child: ListTile(
                  leading: Icon(
                    b.earned ? Icons.verified : Icons.lock_outline,
                    color: b.earned ? CyberLabColors.accent : Colors.grey,
                  ),
                  title: Text(b.name, style: const TextStyle(fontWeight: FontWeight.w600)),
                  subtitle: Text(b.description),
                  trailing: Text('${b.currentProgress}/${b.targetProgress}'),
                ),
              ),
            ),
            const SizedBox(height: 16),
            Text(
              'Certificates (${summary.certificates.length})',
              style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.bold),
            ),
            const SizedBox(height: 8),
            if (summary.certificates.isEmpty)
              const Card(
                child: Padding(
                  padding: EdgeInsets.all(16),
                  child: Text('Complete any Course or Practice Lab to earn a verifiable certificate.'),
                ),
              )
            else
              ...summary.certificates.map(
                (c) => Card(
                  margin: const EdgeInsets.only(bottom: 8),
                  child: ListTile(
                    leading: const Icon(Icons.workspace_premium, color: CyberLabColors.accent),
                    title: Text(c.title, style: const TextStyle(fontWeight: FontWeight.w600)),
                    subtitle: Text('ID: ${c.verificationCode}'),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}
