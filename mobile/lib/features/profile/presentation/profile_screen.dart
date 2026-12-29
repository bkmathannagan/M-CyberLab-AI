import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/i18n/app_strings.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/cyberlab_widgets.dart';
import '../../auth/presentation/providers/auth_provider.dart';
import '../../dashboard/data/dashboard_repository.dart';
import '../data/profile_repository.dart';
import '../domain/entities/user_profile.dart';

class ProfileScreen extends ConsumerStatefulWidget {
  const ProfileScreen({super.key});

  @override
  ConsumerState<ProfileScreen> createState() => _ProfileScreenState();
}

class _ProfileScreenState extends ConsumerState<ProfileScreen> {
  final _formKey = GlobalKey<FormState>();
  final _firstNameController = TextEditingController();
  final _lastNameController = TextEditingController();
  final _displayNameController = TextEditingController();
  final _bioController = TextEditingController();
  final _organizationController = TextEditingController();
  final _jobTitleController = TextEditingController();
  final _countryCodeController = TextEditingController();

  bool _hydrated = false;
  bool _saving = false;
  String? _statusMessage;
  String? _errorMessage;

  @override
  void dispose() {
    _firstNameController.dispose();
    _lastNameController.dispose();
    _displayNameController.dispose();
    _bioController.dispose();
    _organizationController.dispose();
    _jobTitleController.dispose();
    _countryCodeController.dispose();
    super.dispose();
  }

  void _populateFields(UserProfile profile) {
    if (_hydrated) return;
    _hydrated = true;
    _firstNameController.text = profile.firstName;
    _lastNameController.text = profile.lastName;
    _displayNameController.text = profile.displayName ?? '';
    _bioController.text = profile.bio ?? '';
    _organizationController.text = profile.organization ?? '';
    _jobTitleController.text = profile.jobTitle ?? '';
    _countryCodeController.text = profile.countryCode ?? '';
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;

    setState(() {
      _saving = true;
      _statusMessage = null;
      _errorMessage = null;
    });

    try {
      final updated = await ref.read(profileRepositoryProvider).updateProfile(
            UpdateProfileInput(
              firstName: _firstNameController.text,
              lastName: _lastNameController.text,
              displayName: _displayNameController.text,
              bio: _bioController.text,
              organization: _organizationController.text,
              jobTitle: _jobTitleController.text,
              countryCode: _countryCodeController.text,
            ),
          );

      ref.read(authControllerProvider.notifier).updateUserDisplay(
            firstName: updated.firstName,
            lastName: updated.lastName,
            displayName: updated.displayName,
          );
      ref.invalidate(userProfileProvider);
      ref.invalidate(dashboardSummaryProvider);

      if (mounted) {
        setState(() => _statusMessage = ref.read(stringsProvider).profileSaved);
      }
    } on ApiException catch (e) {
      if (mounted) {
        setState(() => _errorMessage = e.message);
      }
    } finally {
      if (mounted) {
        setState(() => _saving = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final strings = ref.watch(stringsProvider);
    final profileAsync = ref.watch(userProfileProvider);

    return Scaffold(
      appBar: AppBar(title: Text(strings.profileTitle)),
      body: profileAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (err, _) {
          final apiErr = err is ApiException ? err : null;
          return Padding(
            padding: const EdgeInsets.all(20),
            child: ErrorBanner(
              message: apiErr?.isOffline == true
                  ? strings.offlineBanner
                  : (apiErr?.message ?? err.toString()),
              isOffline: apiErr?.isOffline == true,
              onRetry: () {
                _hydrated = false;
                ref.invalidate(userProfileProvider);
              },
              retryLabel: strings.retry,
            ),
          );
        },
        data: (profile) {
          _populateFields(profile);
          return SingleChildScrollView(
            padding: const EdgeInsets.all(16),
            child: Form(
              key: _formKey,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Card(
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(profile.email, style: Theme.of(context).textTheme.titleSmall),
                          const SizedBox(height: 8),
                          Wrap(
                            spacing: 6,
                            children: profile.roles
                                .map((r) => Chip(label: Text(r), visualDensity: VisualDensity.compact))
                                .toList(),
                          ),
                        ],
                      ),
                    ),
                  ),
                  const SizedBox(height: 12),
                  if (_statusMessage != null) ...[
                    Container(
                      padding: const EdgeInsets.all(12),
                      decoration: BoxDecoration(
                        color: CyberLabColors.accent.withValues(alpha: 0.14),
                        borderRadius: BorderRadius.circular(10),
                      ),
                      child: Text(
                        _statusMessage!,
                        style: const TextStyle(color: CyberLabColors.accent),
                      ),
                    ),
                    const SizedBox(height: 12),
                  ],
                  if (_errorMessage != null) ...[
                    ErrorBanner(message: _errorMessage!),
                    const SizedBox(height: 12),
                  ],
                  TextFormField(
                    controller: _firstNameController,
                    decoration: InputDecoration(labelText: strings.firstName),
                    validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _lastNameController,
                    decoration: InputDecoration(labelText: strings.lastName),
                    validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _displayNameController,
                    decoration: InputDecoration(labelText: strings.displayName),
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _bioController,
                    maxLines: 3,
                    decoration: InputDecoration(labelText: strings.bio),
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _organizationController,
                    decoration: InputDecoration(labelText: strings.organization),
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _jobTitleController,
                    decoration: InputDecoration(labelText: strings.jobTitle),
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _countryCodeController,
                    maxLength: 2,
                    decoration: InputDecoration(labelText: strings.countryCode),
                  ),
                  const SizedBox(height: 16),
                  FilledButton(
                    onPressed: _saving ? null : _save,
                    style: FilledButton.styleFrom(
                      padding: const EdgeInsets.symmetric(vertical: 14),
                    ),
                    child: _saving
                        ? const SizedBox(
                            width: 20,
                            height: 20,
                            child: CircularProgressIndicator(strokeWidth: 2),
                          )
                        : Text(strings.saveChanges),
                  ),
                ],
              ),
            ),
          );
        },
      ),
    );
  }
}
