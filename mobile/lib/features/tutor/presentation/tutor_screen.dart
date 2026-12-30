import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/i18n/app_strings.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../data/tutor_repository.dart';

class TutorScreen extends ConsumerStatefulWidget {
  const TutorScreen({super.key});

  @override
  ConsumerState<TutorScreen> createState() => _TutorScreenState();
}

class _TutorScreenState extends ConsumerState<TutorScreen> {
  final TextEditingController _controller = TextEditingController();
  String? _activeConversationId;
  bool _sending = false;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Future<void> _sendPrompt([String? preset]) async {
    final text = (preset ?? _controller.text).trim();
    if (text.isEmpty || _sending) return;

    setState(() => _sending = true);
    try {
      final repo = ref.read(tutorRepositoryProvider);
      if (_activeConversationId == null) {
        final created = await repo.createConversation(initialPrompt: text);
        _activeConversationId = created.id;
      } else {
        await repo.sendMessage(_activeConversationId!, text);
      }
      _controller.clear();
      ref.invalidate(tutorConversationsProvider);
      if (_activeConversationId != null) {
        ref.invalidate(tutorConversationDetailProvider(_activeConversationId!));
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final strings = ref.watch(stringsProvider);
    final listAsync = ref.watch(tutorConversationsProvider);

    final effectiveId = _activeConversationId ?? listAsync.asData?.value.firstOrNull?.id;
    final detailAsync =
        effectiveId != null ? ref.watch(tutorConversationDetailProvider(effectiveId)) : null;

    return Scaffold(
      appBar: AppBar(
        title: Text(strings.navTutor),
        actions: [
          IconButton(
            tooltip: 'New Session',
            icon: const Icon(Icons.add_comment_outlined),
            onPressed: () async {
              final created = await ref.read(tutorRepositoryProvider).createConversation();
              setState(() => _activeConversationId = created.id);
              ref.invalidate(tutorConversationsProvider);
            },
          ),
        ],
      ),
      body: Column(
        children: [
          Expanded(
            child: detailAsync == null
                ? Center(
                    child: Padding(
                      padding: const EdgeInsets.all(24),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          const Icon(Icons.smart_toy_outlined,
                              size: 48, color: CyberLabColors.primary),
                          const SizedBox(height: 12),
                          Text(
                            'CyberLab AI Mentor',
                            style: Theme.of(context)
                                .textTheme
                                .titleMedium
                                ?.copyWith(fontWeight: FontWeight.bold),
                          ),
                          const SizedBox(height: 8),
                          const Text(
                            'Ask about OWASP Top 10, firewall hardening, JWT/CSRF defense, or lab concepts.',
                            textAlign: TextAlign.center,
                          ),
                          const SizedBox(height: 16),
                          OutlinedButton(
                            onPressed: _sending
                                ? null
                                : () => _sendPrompt(
                                      'How do I prevent SQL Injection in ASP.NET Core?',
                                    ),
                            child: const Text('Ask: How to prevent SQL Injection?'),
                          ),
                        ],
                      ),
                    ),
                  )
                : detailAsync.when(
                    loading: () => const Center(child: CircularProgressIndicator()),
                    error: (err, _) => Center(child: Text('$err')),
                    data: (conv) => ListView.builder(
                      padding: const EdgeInsets.all(16),
                      itemCount: conv.messages.length,
                      itemBuilder: (context, index) {
                        final msg = conv.messages[index];
                        final isUser = msg.role == 'user';
                        return Align(
                          alignment: isUser ? Alignment.centerRight : Alignment.centerLeft,
                          child: Container(
                            margin: const EdgeInsets.only(bottom: 10),
                            padding: const EdgeInsets.all(12),
                            constraints: const BoxConstraints(maxWidth: 320),
                            decoration: BoxDecoration(
                              color: isUser
                                  ? CyberLabColors.primary
                                  : Theme.of(context).colorScheme.surfaceContainerHighest,
                              borderRadius: BorderRadius.circular(12),
                            ),
                            child: Text(
                              msg.content,
                              style: TextStyle(color: isUser ? Colors.white : null),
                            ),
                          ),
                        );
                      },
                    ),
                  ),
          ),
          SafeArea(
            top: false,
            child: Padding(
              padding: const EdgeInsets.fromLTRB(12, 8, 12, 12),
              child: Row(
                children: [
                  Expanded(
                    child: TextField(
                      controller: _controller,
                      decoration: const InputDecoration(
                        hintText: 'Ask CyberLab AI Tutor...',
                        border: OutlineInputBorder(),
                        isDense: true,
                      ),
                      onSubmitted: (_) => _sendPrompt(),
                    ),
                  ),
                  const SizedBox(width: 8),
                  FilledButton(
                    onPressed: _sending ? null : _sendPrompt,
                    child: _sending
                        ? const SizedBox(
                            height: 16,
                            width: 16,
                            child: CircularProgressIndicator(strokeWidth: 2),
                          )
                        : const Icon(Icons.send, size: 18),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}
