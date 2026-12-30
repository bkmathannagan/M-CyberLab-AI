import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../dashboard/data/dashboard_repository.dart';
import '../data/labs_repository.dart';
import '../domain/entities/lab_models.dart';

class LabDetailScreen extends ConsumerStatefulWidget {
  const LabDetailScreen({super.key, required this.labId});

  final String labId;

  @override
  ConsumerState<LabDetailScreen> createState() => _LabDetailScreenState();
}

class _LabDetailScreenState extends ConsumerState<LabDetailScreen> {
  final Map<String, TextEditingController> _flagControllers = {};
  final TextEditingController _cmdController = TextEditingController();
  final Set<String> _revealedHints = {};
  final List<({String cmd, String out})> _terminalLog = [];
  LabSandboxInstance? _sandbox;
  bool _busy = false;
  bool _sandboxBusy = false;

  @override
  void dispose() {
    for (final c in _flagControllers.values) {
      c.dispose();
    }
    _cmdController.dispose();
    super.dispose();
  }

  TextEditingController _controllerFor(String taskId) {
    return _flagControllers.putIfAbsent(taskId, TextEditingController.new);
  }

  Future<void> _startLab() async {
    setState(() => _busy = true);
    try {
      await ref.read(labsRepositoryProvider).startLab(widget.labId);
      ref.invalidate(labDetailProvider(widget.labId));
      ref.invalidate(labsCatalogProvider);
      ref.invalidate(dashboardSummaryProvider);
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _launchSandbox() async {
    setState(() => _sandboxBusy = true);
    try {
      final instance = await ref.read(labsRepositoryProvider).startSandbox(widget.labId);
      if (mounted) {
        setState(() {
          _sandbox = instance;
          _terminalLog
            ..clear()
            ..addAll(
              instance.recentCommands.map((c) => (cmd: c.commandText, out: c.outputText)),
            );
        });
      }
      ref.invalidate(labDetailProvider(widget.labId));
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    } finally {
      if (mounted) setState(() => _sandboxBusy = false);
    }
  }

  Future<void> _execCommand([String? preset]) async {
    final cmd = (preset ?? _cmdController.text).trim();
    if (cmd.isEmpty || _sandboxBusy) return;
    setState(() => _sandboxBusy = true);
    try {
      final output = await ref.read(labsRepositoryProvider).execSandboxCommand(widget.labId, cmd);
      if (mounted) {
        setState(() {
          _terminalLog.add((cmd: cmd, out: output));
          _cmdController.clear();
        });
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    } finally {
      if (mounted) setState(() => _sandboxBusy = false);
    }
  }

  Future<void> _stopSandbox() async {
    setState(() => _sandboxBusy = true);
    try {
      await ref.read(labsRepositoryProvider).stopSandbox(widget.labId);
      if (mounted) {
        setState(() {
          _sandbox = null;
          _terminalLog.clear();
        });
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    } finally {
      if (mounted) setState(() => _sandboxBusy = false);
    }
  }

  Future<void> _completeTask(String taskId, {bool requiresFlag = false}) async {
    setState(() => _busy = true);
    try {
      final flag = requiresFlag ? _controllerFor(taskId).text : null;
      final res = await ref
          .read(labsRepositoryProvider)
          .completeTask(widget.labId, taskId, flag: flag);
      ref.invalidate(labDetailProvider(widget.labId));
      ref.invalidate(labsCatalogProvider);
      ref.invalidate(dashboardSummaryProvider);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(
              res.labCompleted
                  ? 'Lab completed! ${res.earnedPoints}/${res.totalPoints} pts'
                  : 'Task verified (${res.completedTasksCount}/${res.totalTasksCount})',
            ),
          ),
        );
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final labAsync = ref.watch(labDetailProvider(widget.labId));

    return Scaffold(
      appBar: AppBar(title: const Text('Practice Lab')),
      body: labAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (err, _) => Center(child: Text('$err')),
        data: (lab) => ListView(
          padding: const EdgeInsets.all(16),
          children: [
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      lab.title,
                      style: Theme.of(context)
                          .textTheme
                          .titleLarge
                          ?.copyWith(fontWeight: FontWeight.bold),
                    ),
                    const SizedBox(height: 6),
                    Text(lab.summary),
                    const SizedBox(height: 12),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text('${lab.completedTasksCount}/${lab.totalTasksCount} tasks'),
                        Text(
                          '${lab.earnedPoints}/${lab.totalPoints} pts',
                          style: const TextStyle(
                            color: CyberLabColors.accent,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 6),
                    LinearProgressIndicator(
                      value: lab.progressPercentage / 100.0,
                      color: CyberLabColors.accent,
                    ),
                    if (!lab.isStarted) ...[
                      const SizedBox(height: 12),
                      SizedBox(
                        width: double.infinity,
                        child: FilledButton.icon(
                          onPressed: _busy ? null : _startLab,
                          icon: const Icon(Icons.play_arrow),
                          label: const Text('Start Lab Session'),
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),
            // Live Cyber Range Sandbox Terminal Card
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Row(
                          children: [
                            const Icon(Icons.terminal, color: CyberLabColors.accent),
                            const SizedBox(width: 8),
                            Text(
                              'Live Cyber Range',
                              style: Theme.of(context)
                                  .textTheme
                                  .titleSmall
                                  ?.copyWith(fontWeight: FontWeight.bold),
                            ),
                          ],
                        ),
                        if (_sandbox == null)
                          FilledButton(
                            onPressed: _sandboxBusy ? null : _launchSandbox,
                            child: Text(_sandboxBusy ? 'Starting...' : 'Launch'),
                          )
                        else
                          TextButton(
                            onPressed: _sandboxBusy ? null : _stopSandbox,
                            child: const Text('Stop', style: TextStyle(color: Colors.redAccent)),
                          ),
                      ],
                    ),
                    if (_sandbox != null) ...[
                      const SizedBox(height: 6),
                      Text(
                        '${_sandbox!.hostname} (${_sandbox!.targetIp})',
                        style: const TextStyle(
                          fontFamily: 'monospace',
                          fontSize: 11,
                          color: CyberLabColors.accent,
                        ),
                      ),
                      const SizedBox(height: 8),
                      Wrap(
                        spacing: 6,
                        runSpacing: 6,
                        children: _sandbox!.suggestedCommands
                            .map(
                              (cmd) => ActionChip(
                                label: Text(cmd, style: const TextStyle(fontSize: 11)),
                                onPressed: _sandboxBusy ? null : () => _execCommand(cmd),
                              ),
                            )
                            .toList(),
                      ),
                      const SizedBox(height: 8),
                      Container(
                        width: double.infinity,
                        padding: const EdgeInsets.all(12),
                        decoration: BoxDecoration(
                          color: const Color(0xFF050914),
                          borderRadius: BorderRadius.circular(8),
                        ),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: _terminalLog
                              .map(
                                (entry) => Padding(
                                  padding: const EdgeInsets.only(bottom: 8),
                                  child: SelectableText(
                                    '\$ ${entry.cmd}\n${entry.out}',
                                    style: const TextStyle(
                                      fontFamily: 'monospace',
                                      fontSize: 11,
                                      color: Colors.greenAccent,
                                    ),
                                  ),
                                ),
                              )
                              .toList(),
                        ),
                      ),
                      const SizedBox(height: 8),
                      Row(
                        children: [
                          Expanded(
                            child: TextField(
                              controller: _cmdController,
                              decoration: const InputDecoration(
                                hintText: 'Enter command (e.g. help, verify-acl)',
                                border: OutlineInputBorder(),
                                isDense: true,
                              ),
                              onSubmitted: (_) => _execCommand(),
                            ),
                          ),
                          const SizedBox(width: 8),
                          FilledButton(
                            onPressed: _sandboxBusy ? null : _execCommand,
                            child: const Text('Run'),
                          ),
                        ],
                      ),
                    ],
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      'Scenario Briefing',
                      style: Theme.of(context)
                          .textTheme
                          .titleSmall
                          ?.copyWith(fontWeight: FontWeight.bold),
                    ),
                    const SizedBox(height: 8),
                    SelectableText(
                      lab.scenarioMarkdown,
                      style: const TextStyle(fontFamily: 'monospace', fontSize: 12),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
            Text(
              'Objectives',
              style: Theme.of(context)
                  .textTheme
                  .titleMedium
                  ?.copyWith(fontWeight: FontWeight.bold),
            ),
            const SizedBox(height: 8),
            ...lab.tasks.map((task) {
              final hintVisible = _revealedHints.contains(task.id);
              return Card(
                margin: const EdgeInsets.only(bottom: 12),
                child: Padding(
                  padding: const EdgeInsets.all(14),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Icon(
                            task.isCompleted ? Icons.check_circle : Icons.radio_button_unchecked,
                            color: task.isCompleted
                                ? CyberLabColors.accent
                                : CyberLabColors.primary,
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: Text(
                              '${task.orderIndex}. ${task.title}',
                              style: const TextStyle(fontWeight: FontWeight.w600),
                            ),
                          ),
                          Text(
                            '+${task.points} pts',
                            style: const TextStyle(
                              color: CyberLabColors.accent,
                              fontWeight: FontWeight.w600,
                              fontSize: 12,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 8),
                      Text(task.instructions),
                      if (task.hint != null && task.hint!.isNotEmpty) ...[
                        const SizedBox(height: 6),
                        TextButton(
                          onPressed: () {
                            setState(() {
                              if (hintVisible) {
                                _revealedHints.remove(task.id);
                              } else {
                                _revealedHints.add(task.id);
                              }
                            });
                          },
                          child: Text(hintVisible ? 'Hide Hint' : 'Show Hint'),
                        ),
                        if (hintVisible)
                          Padding(
                            padding: const EdgeInsets.only(bottom: 6),
                            child: Text(
                              task.hint!,
                              style: const TextStyle(fontSize: 12, fontStyle: FontStyle.italic),
                            ),
                          ),
                      ],
                      if (!task.isCompleted) ...[
                        const SizedBox(height: 8),
                        if (task.requiresFlag)
                          Padding(
                            padding: const EdgeInsets.only(bottom: 8),
                            child: TextField(
                              controller: _controllerFor(task.id),
                              decoration: const InputDecoration(
                                labelText: 'Enter Flag (e.g. CYBERLAB{...})',
                                border: OutlineInputBorder(),
                                isDense: true,
                              ),
                            ),
                          ),
                        SizedBox(
                          width: double.infinity,
                          child: FilledButton(
                            onPressed: _busy
                                ? null
                                : () => _completeTask(task.id, requiresFlag: task.requiresFlag),
                            child: Text(
                              task.requiresFlag ? 'Submit Flag' : 'Mark Complete',
                            ),
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
              );
            }),
          ],
        ),
      ),
    );
  }
}
