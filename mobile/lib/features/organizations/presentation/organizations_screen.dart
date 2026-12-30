import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../data/organizations_repository.dart';
import '../domain/entities/organization_models.dart';

final myOrganizationsProvider = FutureProvider<List<OrganizationListItem>>((ref) async {
  return ref.watch(organizationsRepositoryProvider).fetchMine();
});

class OrganizationsScreen extends ConsumerStatefulWidget {
  const OrganizationsScreen({super.key});

  @override
  ConsumerState<OrganizationsScreen> createState() => _OrganizationsScreenState();
}

class _OrganizationsScreenState extends ConsumerState<OrganizationsScreen> {
  final _nameController = TextEditingController();
  bool _creating = false;

  @override
  void dispose() {
    _nameController.dispose();
    super.dispose();
  }

  Future<void> _createOrg() async {
    final name = _nameController.text.trim();
    if (name.length < 2) return;
    setState(() => _creating = true);
    try {
      await ref.read(organizationsRepositoryProvider).createOrganization(name);
      _nameController.clear();
      ref.invalidate(myOrganizationsProvider);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Created workspace "$name".')),
        );
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    } finally {
      if (mounted) setState(() => _creating = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final orgsAsync = ref.watch(myOrganizationsProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Organizations')),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text(
                    'Create Organization Workspace',
                    style: TextStyle(fontWeight: FontWeight.bold),
                  ),
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      Expanded(
                        child: TextField(
                          controller: _nameController,
                          decoration: const InputDecoration(
                            hintText: 'e.g. SOC Academy Team',
                            border: OutlineInputBorder(),
                            isDense: true,
                          ),
                        ),
                      ),
                      const SizedBox(width: 8),
                      FilledButton(
                        onPressed: _creating ? null : _createOrg,
                        child: Text(_creating ? '...' : 'Create'),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),
          orgsAsync.when(
            loading: () => const Center(child: CircularProgressIndicator()),
            error: (err, _) => Center(child: Text('$err')),
            data: (orgs) {
              if (orgs.isEmpty) {
                return const Card(
                  child: Padding(
                    padding: EdgeInsets.all(20),
                    child: Text('No organization workspaces yet. Create one above!'),
                  ),
                );
              }
              return Column(
                children: orgs
                    .map(
                      (o) => Card(
                        margin: const EdgeInsets.only(bottom: 10),
                        child: ListTile(
                          leading: const Icon(Icons.business, color: CyberLabColors.primary),
                          title: Text(o.name, style: const TextStyle(fontWeight: FontWeight.w600)),
                          subtitle: Text(
                            '${o.activeMembersCount}/${o.maxSeats} seats • Role: ${o.currentUserOrgRole}',
                          ),
                          trailing: Chip(
                            label: Text(o.planTier, style: const TextStyle(fontSize: 11)),
                          ),
                        ),
                      ),
                    )
                    .toList(),
              );
            },
          ),
        ],
      ),
    );
  }
}
