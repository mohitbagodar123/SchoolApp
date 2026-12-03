import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../core/state/app_providers.dart';

class PlatformSchoolsScreen extends ConsumerStatefulWidget {
  const PlatformSchoolsScreen({super.key});

  @override
  ConsumerState<PlatformSchoolsScreen> createState() => _PlatformSchoolsScreenState();
}

class _PlatformSchoolsScreenState extends ConsumerState<PlatformSchoolsScreen> {
  bool _isLoading = true;
  String? _error;
  List<Map<String, dynamic>> _schools = [];

  @override
  void initState() {
    super.initState();
    _loadSchools();
  }

  Future<void> _loadSchools() async {
    setState(() {
      _isLoading = true;
      _error = null;
    });
    try {
      final list = await ref.read(apiClientProvider).getPlatformSchools();
      if (!mounted) return;
      setState(() {
        _schools = list.cast<Map<String, dynamic>>();
        _isLoading = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _error = 'Unable to load onboarded schools.';
        _isLoading = false;
      });
    }
  }

  Future<void> _toggleSchoolStatus(Map<String, dynamic> school) async {
    final id = school['id']?.toString() ?? '';
    final status = (school['status'] as String? ?? 'Active').toLowerCase();
    if (id.isEmpty) return;

    final api = ref.read(apiClientProvider);
    try {
      if (status == 'active') {
        await api.suspendPlatformSchool(id, 'Suspended by Platform Operator');
      } else {
        await api.reactivatePlatformSchool(id);
      }
      await _loadSchools();
    } catch (_) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Failed to update school status.'),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: const Text('Platform Schools Console', style: AppTypography.titleMedium),
        actions: [
          IconButton(
            tooltip: 'Refresh',
            icon: const Icon(Icons.refresh),
            onPressed: _loadSchools,
          ),
          IconButton(
            tooltip: 'Sign Out',
            icon: const Icon(Icons.logout),
            onPressed: () => ref.read(authProvider.notifier).logout(),
          ),
        ],
      ),
      body: Padding(
        padding: const EdgeInsets.all(24),
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 1080),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text('Onboarded Schools', style: AppTypography.displayLarge),
                          const SizedBox(height: 4),
                          Text(
                            'Signed in as Platform Operator (${auth.identifier ?? 'SuperAdmin'})',
                            style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                          ),
                        ],
                      ),
                    ),
                    FilledButton.icon(
                      icon: const Icon(Icons.add_business),
                      label: const Text('Onboard New School'),
                      onPressed: () async {
                        await context.push('/admin/onboard');
                        _loadSchools();
                      },
                    ),
                  ],
                ),
                const SizedBox(height: 24),
                Expanded(
                  child: _isLoading
                      ? const Center(child: AppLoader.inline(size: 32))
                      : _error != null
                          ? Center(
                              child: Column(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  Text(_error!, style: const TextStyle(color: AppColors.error)),
                                  const SizedBox(height: 12),
                                  OutlinedButton(onPressed: _loadSchools, child: const Text('Retry')),
                                ],
                              ),
                            )
                          : _schools.isEmpty
                              ? Center(
                                  child: Column(
                                    mainAxisSize: MainAxisSize.min,
                                    children: [
                                      const Icon(Icons.apartment_outlined, size: 48, color: AppColors.textSecondary),
                                      const SizedBox(height: 12),
                                      const Text('No schools onboarded yet.', style: AppTypography.titleMedium),
                                      const SizedBox(height: 12),
                                      FilledButton.icon(
                                        icon: const Icon(Icons.add),
                                        label: const Text('Onboard First School'),
                                        onPressed: () => context.push('/admin/onboard'),
                                      ),
                                    ],
                                  ),
                                )
                              : ListView.separated(
                                  itemCount: _schools.length,
                                  separatorBuilder: (_, __) => const SizedBox(height: 12),
                                  itemBuilder: (context, index) {
                                    final s = _schools[index];
                                    final isActive = (s['status'] as String? ?? 'Active').toLowerCase() == 'active';
                                    return Card(
                                      elevation: 0,
                                      shape: RoundedRectangleBorder(
                                        borderRadius: BorderRadius.circular(14),
                                        side: const BorderSide(color: AppColors.border),
                                      ),
                                      child: ListTile(
                                        contentPadding: const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
                                        leading: CircleAvatar(
                                          backgroundColor: (isActive ? AppColors.success : AppColors.warning).withValues(alpha: 0.12),
                                          child: Icon(
                                            Icons.school,
                                            color: isActive ? AppColors.success : AppColors.warning,
                                          ),
                                        ),
                                        title: Text('${s['name'] ?? 'School'} (${s['code'] ?? ''})', style: AppTypography.titleMedium),
                                        subtitle: Text(
                                          '${s['board'] ?? 'CBSE'} • Max Students: ${s['maxStudents'] ?? '-'} • Contact: ${s['contactEmail'] ?? '-'}',
                                          style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                                        ),
                                        trailing: Row(
                                          mainAxisSize: MainAxisSize.min,
                                          children: [
                                            Container(
                                              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                                              decoration: BoxDecoration(
                                                color: (isActive ? AppColors.success : AppColors.error).withValues(alpha: 0.12),
                                                borderRadius: BorderRadius.circular(20),
                                              ),
                                              child: Text(
                                                s['status']?.toString() ?? 'Active',
                                                style: AppTypography.bodySmall.copyWith(
                                                  color: isActive ? AppColors.success : AppColors.error,
                                                  fontWeight: FontWeight.w600,
                                                ),
                                              ),
                                            ),
                                            const SizedBox(width: 12),
                                            OutlinedButton(
                                              onPressed: () => _toggleSchoolStatus(s),
                                              child: Text(isActive ? 'Suspend' : 'Reactivate'),
                                            ),
                                          ],
                                        ),
                                      ),
                                    );
                                  },
                                ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
