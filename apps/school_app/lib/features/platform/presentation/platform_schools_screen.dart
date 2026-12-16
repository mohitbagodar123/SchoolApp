import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import 'platform_school_dialogs.dart';

class PlatformSchoolsScreen extends ConsumerStatefulWidget {
  const PlatformSchoolsScreen({super.key});

  @override
  ConsumerState<PlatformSchoolsScreen> createState() => _PlatformSchoolsScreenState();
}

class _PlatformSchoolsScreenState extends ConsumerState<PlatformSchoolsScreen> {
  bool _isLoading = true;
  String? _error;
  Map<String, dynamic>? _overview;
  List<Map<String, dynamic>> _schools = [];
  List<Map<String, dynamic>> _logins = [];
  int _activeTab = 0; // 0 = Schools, 1 = Recent Logins
  String _searchQuery = '';
  String _statusFilter = 'All';
  String _paymentFilter = 'All';
  String _loginActionFilter = 'All';

  final _searchCtrl = TextEditingController();

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  @override
  void dispose() {
    _searchCtrl.dispose();
    super.dispose();
  }

  Future<void> _loadData() async {
    setState(() {
      _isLoading = true;
      _error = null;
    });

    final api = ref.read(apiClientProvider);
    try {
      final results = await Future.wait<dynamic>([
        api.getPlatformOverview().catchError((_) => <String, dynamic>{}),
        api.getPlatformSchoolsSummary(),
        api.getPlatformLogins(pageSize: 100).catchError((_) => <dynamic>[]),
      ]);
      if (!mounted) return;
      final overviewMap = results[0] as Map<String, dynamic>;
      final schoolsList = results[1] as List<dynamic>;
      final loginsList = results[2] as List<dynamic>;
      setState(() {
        _overview = overviewMap.isEmpty ? null : overviewMap;
        _schools = schoolsList.cast<Map<String, dynamic>>();
        _logins = loginsList.cast<Map<String, dynamic>>();
        _isLoading = false;
      });
    } catch (_) {
      if (!mounted) return;
      setState(() {
        _error = 'Unable to load platform console data.';
        _isLoading = false;
      });
    }
  }

  List<Map<String, dynamic>> get _filteredSchools {
    final q = _searchQuery.trim().toLowerCase();
    return _schools.where((s) {
      final status = (s['status'] as String? ?? 'Active');
      if (_statusFilter != 'All' && status.toLowerCase() != _statusFilter.toLowerCase()) {
        return false;
      }
      if (_paymentFilter != 'All') {
        final isOverdue = s['isPaymentOverdue'] == true;
        final payStatus = (s['paymentStatus'] as String? ?? 'Pending').toLowerCase();
        if (_paymentFilter == 'Overdue') {
          if (!isOverdue && payStatus != 'overdue') return false;
        } else if (payStatus != _paymentFilter.toLowerCase()) {
          return false;
        }
      }
      if (q.isEmpty) return true;
      final name = (s['schoolName'] ?? s['name'] ?? '').toString().toLowerCase();
      final code = (s['code'] ?? '').toString().toLowerCase();
      final board = (s['board'] ?? '').toString().toLowerCase();
      return name.contains(q) || code.contains(q) || board.contains(q);
    }).toList();
  }

  List<Map<String, dynamic>> get _filteredLogins {
    final q = _searchQuery.trim().toLowerCase();
    return _logins.where((l) {
      final action = (l['action'] ?? '').toString();
      if (_loginActionFilter == 'Success' && !action.endsWith('SUCCESS')) return false;
      if (_loginActionFilter == 'Failed' && action != 'LOGIN_FAILED') return false;
      if (_loginActionFilter == 'Blocked' && action != 'LOGIN_BLOCKED_SUSPENDED') return false;
      if (q.isEmpty) return true;
      final actor = (l['actorLabel'] ?? '').toString().toLowerCase();
      final school = (l['schoolName'] ?? '').toString().toLowerCase();
      final code = (l['schoolCode'] ?? '').toString().toLowerCase();
      final role = (l['actorRole'] ?? '').toString().toLowerCase();
      return actor.contains(q) || school.contains(q) || code.contains(q) || role.contains(q);
    }).toList();
  }

  Future<void> _handleSuspendOrReactivate(Map<String, dynamic> school) async {
    final id = (school['schoolId'] ?? school['id'] ?? '').toString();
    final name = (school['schoolName'] ?? school['name'] ?? 'School').toString();
    final isActive = (school['status'] as String? ?? 'Active').toLowerCase() == 'active';
    if (id.isEmpty) return;

    final api = ref.read(apiClientProvider);
    if (!isActive) {
      try {
        await api.reactivatePlatformSchool(id);
        await _loadData();
        _showSnack('Reactivated $name.', isError: false);
      } catch (e) {
        if (mounted) ErrorPresenter.showSnackBar(context, e, fallback: 'Failed to reactivate school.');
      }
      return;
    }

    final l10n = VidyalayaLocalizations.of(context);
    final reasonCtrl = TextEditingController();
    final formKey = GlobalKey<FormState>();
    var submitted = false;
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlgState) => AlertDialog(
          title: Text('Suspend $name?'),
          content: Form(
            key: formKey,
            autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text('Users of a suspended school will be blocked from normal operations until reactivated.'),
                const SizedBox(height: 16),
                TextFormField(
                  controller: reasonCtrl,
                  maxLines: 2,
                  autofocus: true,
                  validator: AppValidators.minLength(l10n, 5),
                  decoration: const InputDecoration(
                    labelText: 'Suspension Reason *',
                    hintText: 'e.g., Subscription overdue / Administrative hold',
                    border: OutlineInputBorder(),
                  ),
                ),
              ],
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            FilledButton(
              style: FilledButton.styleFrom(backgroundColor: AppColors.error),
              onPressed: () {
                if (!(formKey.currentState?.validate() ?? false)) {
                  setDlgState(() => submitted = true);
                  return;
                }
                Navigator.pop(ctx, true);
              },
              child: const Text('Suspend School'),
            ),
          ],
        ),
      ),
    );

    final reason = reasonCtrl.text.trim();
    reasonCtrl.dispose();
    if (confirmed != true || reason.isEmpty) return;

    try {
      await api.suspendPlatformSchool(id, reason);
      await _loadData();
      _showSnack('Suspended $name.', isError: false);
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e, fallback: 'Failed to suspend school.');
    }
  }

  Future<void> _showEditLimitsDialog(Map<String, dynamic> school) async {
    final id = (school['schoolId'] ?? school['id'] ?? '').toString();
    final name = (school['schoolName'] ?? school['name'] ?? 'School').toString();
    if (id.isEmpty) return;

    final l10n = VidyalayaLocalizations.of(context);
    final maxStudentsCtrl = TextEditingController(text: (school['maxStudents'] ?? 1500).toString());
    final formKey = GlobalKey<FormState>();
    var submitted = false;

    final saved = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlgState) => AlertDialog(
          title: Text('Edit Limits — $name'),
          content: Form(
            key: formKey,
            autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                TextFormField(
                  controller: maxStudentsCtrl,
                  keyboardType: TextInputType.number,
                  inputFormatters: AppInputFormatters.digitsOnly(maxLength: 6),
                  validator: AppValidators.numberRange(l10n, 10, 50000),
                  decoration: const InputDecoration(
                    labelText: 'Max Students *',
                    border: OutlineInputBorder(),
                    prefixIcon: Icon(Icons.groups_outlined),
                  ),
                ),
              ],
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (!(formKey.currentState?.validate() ?? false)) {
                  setDlgState(() => submitted = true);
                  return;
                }
                Navigator.pop(ctx, true);
              },
              child: const Text('Save Limits'),
            ),
          ],
        ),
      ),
    );

    final maxStudents = int.tryParse(maxStudentsCtrl.text.trim());
    maxStudentsCtrl.dispose();

    if (saved != true || maxStudents == null) return;

    try {
      await ref.read(apiClientProvider).updatePlatformSchoolLimits(
            id,
            maxStudents: maxStudents,
          );
      await _loadData();
      _showSnack('Updated limits for $name.', isError: false);
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e, fallback: 'Unable to update limits.');
    }
  }

  Future<void> _showResetPrincipalPasswordDialog(Map<String, dynamic> school) async {
    final id = (school['schoolId'] ?? school['id'] ?? '').toString();
    final name = (school['schoolName'] ?? school['name'] ?? 'School').toString();
    if (id.isEmpty) return;

    final l10n = VidyalayaLocalizations.of(context);
    final customPassCtrl = TextEditingController();
    final formKey = GlobalKey<FormState>();
    var submitted = false;
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlgState) => AlertDialog(
          title: Text('Reset Principal Password — $name'),
          content: Form(
            key: formKey,
            autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text(
                  'Generates a new temporary password and forces the Principal to set a new password on their next login.',
                ),
                const SizedBox(height: 16),
                TextFormField(
                  controller: customPassCtrl,
                  validator: AppValidators.minLength(l10n, 8, isRequired: false),
                  decoration: const InputDecoration(
                    labelText: 'Custom Temporary Password (optional)',
                    hintText: 'Leave blank to auto-generate',
                    border: OutlineInputBorder(),
                  ),
                ),
              ],
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (!(formKey.currentState?.validate() ?? false)) {
                  setDlgState(() => submitted = true);
                  return;
                }
                Navigator.pop(ctx, true);
              },
              child: const Text('Reset Password'),
            ),
          ],
        ),
      ),
    );

    final tempPass = customPassCtrl.text.trim();
    customPassCtrl.dispose();
    if (confirmed != true) return;

    try {
      final res = await ref.read(apiClientProvider).resetSchoolPrincipalPassword(
            id,
            temporaryPassword: tempPass.isEmpty ? null : tempPass,
          );
      if (!mounted) return;
      final email = res['principalEmail']?.toString() ?? '';
      final generated = res['temporaryPassword']?.toString() ?? '';

      await showDialog<void>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: const Row(
            children: [
              Icon(Icons.lock_reset, color: AppColors.success),
              SizedBox(width: 8),
              Text('New Principal Credentials'),
            ],
          ),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              SelectableText('Email: $email', style: AppTypography.bodyMedium),
              const SizedBox(height: 6),
              SelectableText('Temporary Password: $generated', style: AppTypography.titleMedium),
            ],
          ),
          actions: [
            TextButton.icon(
              icon: const Icon(Icons.copy, size: 18),
              label: const Text('Copy'),
              onPressed: () {
                Clipboard.setData(ClipboardData(text: 'Email: $email\nTemporary Password: $generated'));
                ScaffoldMessenger.of(ctx).showSnackBar(
                  const SnackBar(content: Text('Credentials copied to clipboard.')),
                );
              },
            ),
            FilledButton(onPressed: () => Navigator.pop(ctx), child: const Text('Done')),
          ],
        ),
      );
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e, fallback: 'Unable to reset Principal password.');
    }
  }

  void _showSnack(String message, {required bool isError}) {
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(message),
        backgroundColor: isError ? AppColors.error : AppColors.success,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    final filtered = _filteredSchools;

    return Scaffold(
      appBar: AppBar(
        title: const Text('Platform Schools Console', style: AppTypography.titleMedium),
        actions: [
          IconButton(
            tooltip: 'Refresh',
            icon: const Icon(Icons.refresh),
            onPressed: _loadData,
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
            constraints: const BoxConstraints(maxWidth: 1120),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text('Platform Operations', style: AppTypography.displayLarge),
                          const SizedBox(height: 4),
                          Text(
                            'Signed in as Platform Operator (${auth.identifier ?? 'SuperAdmin'})',
                            style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                          ),
                        ],
                      ),
                    ),
                    FilledButton.icon(
                      icon: const Icon(Icons.add_business),
                      label: const Text('Onboard New School'),
                      onPressed: () async {
                        await context.push('/admin/onboard');
                        _loadData();
                      },
                    ),
                  ],
                ),
                const SizedBox(height: 20),

                if (_overview != null) ...[
                  Wrap(
                    spacing: 12,
                    runSpacing: 12,
                    children: [
                      _OverviewStatCard(
                        label: 'Total Schools',
                        value: '${_overview!['totalSchools'] ?? _schools.length}',
                        icon: Icons.apartment,
                        color: AppColors.primary,
                      ),
                      _OverviewStatCard(
                        label: 'Active Schools',
                        value: '${_overview!['activeSchools'] ?? 0}',
                        icon: Icons.verified,
                        color: AppColors.success,
                      ),
                      _OverviewStatCard(
                        label: 'Suspended',
                        value: '${_overview!['suspendedSchools'] ?? 0}',
                        icon: Icons.pause_circle_outline,
                        color: AppColors.warning,
                      ),
                      _OverviewStatCard(
                        label: 'Total Students',
                        value: '${_overview!['totalStudents'] ?? 0}',
                        icon: Icons.groups,
                        color: AppColors.primary,
                      ),
                      _OverviewStatCard(
                        label: 'Paid Schools',
                        value: '${_overview!['paidSchools'] ?? 0}',
                        icon: Icons.payments_outlined,
                        color: AppColors.success,
                      ),
                      _OverviewStatCard(
                        label: 'Pending / Overdue',
                        value: '${(_overview!['pendingPaymentSchools'] ?? 0) + (_overview!['overdueSchools'] ?? 0)}',
                        icon: Icons.warning_amber_rounded,
                        color: AppColors.error,
                      ),
                      _OverviewStatCard(
                        label: 'Active Users (30d)',
                        value: '${_overview!['activeUsersLast30Days'] ?? 0}',
                        icon: Icons.person_outline,
                        color: AppColors.primary,
                      ),
                      _OverviewStatCard(
                        label: 'Logins (24h)',
                        value: '${_overview!['loginsLast24Hours'] ?? 0}',
                        icon: Icons.login,
                        color: AppColors.success,
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),
                ],

                SegmentedButton<int>(
                  segments: [
                    ButtonSegment(
                      value: 0,
                      icon: const Icon(Icons.apartment),
                      label: Text('Schools (${_schools.length})'),
                    ),
                    ButtonSegment(
                      value: 1,
                      icon: const Icon(Icons.login),
                      label: Text('Recent Logins (${_logins.length})'),
                    ),
                  ],
                  selected: {_activeTab},
                  onSelectionChanged: (sel) => setState(() => _activeTab = sel.first),
                ),
                const SizedBox(height: 14),

                // Search & Filters
                Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    SizedBox(
                      width: 340,
                      child: TextField(
                        controller: _searchCtrl,
                        onChanged: (v) => setState(() => _searchQuery = v),
                        decoration: InputDecoration(
                          hintText: _activeTab == 0
                              ? 'Search by school name, code, or board...'
                              : 'Search logins by user, school, or role...',
                          prefixIcon: const Icon(Icons.search),
                          isDense: true,
                          border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                          suffixIcon: _searchQuery.isNotEmpty
                              ? IconButton(
                                  icon: const Icon(Icons.clear),
                                  onPressed: () {
                                    _searchCtrl.clear();
                                    setState(() => _searchQuery = '');
                                  },
                                )
                              : null,
                        ),
                      ),
                    ),
                    if (_activeTab == 0) ...[
                      for (final status in const ['All', 'Active', 'Suspended'])
                        ChoiceChip(
                          label: Text(status),
                          selected: _statusFilter == status,
                          onSelected: (_) => setState(() => _statusFilter = status),
                        ),
                      const SizedBox(width: 8),
                      for (final pay in const ['All', 'Paid', 'Pending', 'Overdue', 'Trial'])
                        ChoiceChip(
                          label: Text('Pay: $pay'),
                          selected: _paymentFilter == pay,
                          onSelected: (_) => setState(() => _paymentFilter = pay),
                        ),
                    ] else ...[
                      for (final act in const ['All', 'Success', 'Failed', 'Blocked'])
                        ChoiceChip(
                          label: Text(act),
                          selected: _loginActionFilter == act,
                          onSelected: (_) => setState(() => _loginActionFilter = act),
                        ),
                    ],
                  ],
                ),
                const SizedBox(height: 16),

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
                                  OutlinedButton(onPressed: _loadData, child: const Text('Retry')),
                                ],
                              ),
                            )
                          : _activeTab == 1
                              ? _buildLoginsList()
                              : filtered.isEmpty
                              ? Center(
                                  child: Column(
                                    mainAxisSize: MainAxisSize.min,
                                    children: [
                                      Icon(Icons.apartment_outlined, size: 48, color: context.textSecondaryColor),
                                      const SizedBox(height: 12),
                                      Text(
                                        _schools.isEmpty
                                            ? 'No schools onboarded yet.'
                                            : 'No schools match your filter.',
                                        style: AppTypography.titleMedium,
                                      ),
                                      if (_schools.isEmpty) ...[
                                        const SizedBox(height: 12),
                                        FilledButton.icon(
                                          icon: const Icon(Icons.add),
                                          label: const Text('Onboard First School'),
                                          onPressed: () => context.push('/admin/onboard'),
                                        ),
                                      ],
                                    ],
                                  ),
                                )
                              : ListView.separated(
                                  itemCount: filtered.length,
                                  separatorBuilder: (_, __) => const SizedBox(height: 12),
                                  itemBuilder: (context, index) {
                                    final s = filtered[index];
                                    final isActive = (s['status'] as String? ?? 'Active').toLowerCase() == 'active';
                                    final schoolName = (s['schoolName'] ?? s['name'] ?? 'School').toString();
                                    final code = (s['code'] ?? '').toString();
                                    final board = (s['board'] ?? 'CBSE').toString();
                                    final studentCount = s['studentCount'] ?? 0;
                                    final maxStudents = s['maxStudents'] ?? 1500;
                                    final staffCount = s['staffCount'] ?? 0;
                                    final activeUsers30d = s['activeUsers30d'] ?? s['activeUserCount'] ?? 0;
                                    final payStatus = (s['paymentStatus'] ?? 'Pending').toString();
                                    final payMode = (s['paymentMode'] ?? 'None').toString();
                                    final isOverdue = s['isPaymentOverdue'] == true;
                                    final effectivePayLabel = isOverdue && payStatus.toLowerCase() != 'overdue'
                                        ? '$payStatus (Overdue)'
                                        : payStatus;
                                    final payColor = payStatus.toLowerCase() == 'paid' || payStatus.toLowerCase() == 'waived'
                                        ? AppColors.success
                                        : isOverdue || payStatus.toLowerCase() == 'overdue'
                                            ? AppColors.error
                                            : AppColors.warning;
                                    final suspensionReason = s['suspensionReason']?.toString();

                                    return Card(
                                      elevation: 0,
                                      shape: RoundedRectangleBorder(
                                        borderRadius: BorderRadius.circular(14),
                                        side: BorderSide(color: context.borderColor),
                                      ),
                                      child: Padding(
                                        padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 14),
                                        child: Column(
                                          crossAxisAlignment: CrossAxisAlignment.start,
                                          children: [
                                            Row(
                                              children: [
                                                CircleAvatar(
                                                  backgroundColor: (isActive ? AppColors.success : AppColors.warning).withValues(alpha: 0.12),
                                                  child: Icon(
                                                    Icons.school,
                                                    color: isActive ? AppColors.success : AppColors.warning,
                                                  ),
                                                ),
                                                const SizedBox(width: 16),
                                                Expanded(
                                                  child: Column(
                                                    crossAxisAlignment: CrossAxisAlignment.start,
                                                    children: [
                                                      Wrap(
                                                        spacing: 8,
                                                        runSpacing: 4,
                                                        crossAxisAlignment: WrapCrossAlignment.center,
                                                        children: [
                                                          Text('$schoolName ($code)', style: AppTypography.titleMedium),
                                                          _StatusPill(
                                                            label: s['status']?.toString() ?? 'Active',
                                                            color: isActive ? AppColors.success : AppColors.error,
                                                          ),
                                                          _StatusPill(
                                                            label: '$effectivePayLabel • $payMode',
                                                            color: payColor,
                                                          ),
                                                        ],
                                                      ),
                                                      const SizedBox(height: 4),
                                                      Text(
                                                        '$board • $studentCount/$maxStudents students • $staffCount staff • '
                                                        '$activeUsers30d active (30d) • Last login: ${formatTimestamp(s['lastActivityAt'])}',
                                                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                                                      ),
                                                      if (s['nextDueDate'] != null)
                                                        Text(
                                                          'Plan: ${s['subscriptionPlan'] ?? 'Standard'} (${s['billingCycle'] ?? 'Annual'})'
                                                          ' • Next due: ${formatShortDate(s['nextDueDate'])}',
                                                          style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                                                        ),
                                                    ],
                                                  ),
                                                ),
                                                const SizedBox(width: 8),
                                                Wrap(
                                                  spacing: 8,
                                                  runSpacing: 8,
                                                  children: [
                                                    OutlinedButton.icon(
                                                      icon: const Icon(Icons.payments_outlined, size: 16),
                                                      label: const Text('Billing'),
                                                      onPressed: () async {
                                                        final updated = await showSchoolBillingDialog(
                                                          context: context,
                                                          api: ref.read(apiClientProvider),
                                                          school: s,
                                                        );
                                                        if (updated) _loadData();
                                                      },
                                                    ),
                                                    OutlinedButton.icon(
                                                      icon: const Icon(Icons.info_outline, size: 16),
                                                      label: const Text('Details'),
                                                      onPressed: () => showSchoolDetailsDialog(
                                                        context: context,
                                                        api: ref.read(apiClientProvider),
                                                        school: s,
                                                      ),
                                                    ),
                                                    OutlinedButton.icon(
                                                      icon: const Icon(Icons.tune, size: 16),
                                                      label: const Text('Limits'),
                                                      onPressed: () => _showEditLimitsDialog(s),
                                                    ),
                                                    OutlinedButton.icon(
                                                      icon: const Icon(Icons.lock_reset, size: 16),
                                                      label: const Text('Reset Principal'),
                                                      onPressed: () => _showResetPrincipalPasswordDialog(s),
                                                    ),
                                                    OutlinedButton(
                                                      onPressed: () => _handleSuspendOrReactivate(s),
                                                      child: Text(isActive ? 'Disable' : 'Enable'),
                                                    ),
                                                  ],
                                                ),
                                              ],
                                            ),
                                            if (!isActive && suspensionReason != null && suspensionReason.isNotEmpty) ...[
                                              const SizedBox(height: 8),
                                              Text(
                                                'Disabled reason: $suspensionReason',
                                                style: AppTypography.bodySmall.copyWith(color: AppColors.error),
                                              ),
                                            ],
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

  Widget _buildLoginsList() {
    final logins = _filteredLogins;
    if (logins.isEmpty) {
      return Center(
        child: Text(
          'No login events match your filter.',
          style: AppTypography.bodyMedium.copyWith(color: context.textSecondaryColor),
        ),
      );
    }

    return ListView.separated(
      itemCount: logins.length,
      separatorBuilder: (_, __) => const SizedBox(height: 8),
      itemBuilder: (context, index) {
        final l = logins[index];
        final action = (l['action'] ?? '').toString();
        final isSuccess = action.endsWith('SUCCESS');
        final isBlocked = action == 'LOGIN_BLOCKED_SUSPENDED';
        final color = isSuccess ? AppColors.success : (isBlocked ? AppColors.warning : AppColors.error);

        return Card(
          elevation: 0,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12),
            side: BorderSide(color: context.borderColor),
          ),
          child: ListTile(
            leading: CircleAvatar(
              backgroundColor: color.withValues(alpha: 0.12),
              child: Icon(
                isSuccess ? Icons.login : (isBlocked ? Icons.block : Icons.gpp_bad_outlined),
                color: color,
                size: 20,
              ),
            ),
            title: Wrap(
              spacing: 8,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                Text('${l['actorLabel'] ?? 'Unknown'}', style: AppTypography.titleSmall),
                _StatusPill(label: l['actorRole']?.toString() ?? '', color: AppColors.primary),
                _StatusPill(label: action, color: color),
              ],
            ),
            subtitle: Text(
              '${l['schoolName'] ?? 'Platform'} (${l['schoolCode'] ?? ''})'
              ' • ${l['platform'] ?? 'Unknown'}'
              '${l['deviceName'] != null ? ' (${l['deviceName']})' : ''}'
              '${l['reason'] != null ? ' • Reason: ${l['reason']}' : ''}',
              style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
            ),
            trailing: Text(
              formatTimestamp(l['timestamp']),
              style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
            ),
          ),
        );
      },
    );
  }
}

class _StatusPill extends StatelessWidget {
  final String label;
  final Color color;

  const _StatusPill({required this.label, required this.color});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 2),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.12),
        borderRadius: BorderRadius.circular(20),
      ),
      child: Text(
        label,
        style: AppTypography.bodySmall.copyWith(
          color: color,
          fontWeight: FontWeight.w600,
        ),
      ),
    );
  }
}

class _OverviewStatCard extends StatelessWidget {
  final String label;
  final String value;
  final IconData icon;
  final Color color;

  const _OverviewStatCard({
    required this.label,
    required this.value,
    required this.icon,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 204,
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: context.surfaceColor,
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: context.borderColor),
      ),
      child: Row(
        children: [
          Container(
            padding: const EdgeInsets.all(10),
            decoration: BoxDecoration(
              color: color.withValues(alpha: 0.1),
              borderRadius: BorderRadius.circular(10),
            ),
            child: Icon(icon, color: color, size: 20),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(value, style: AppTypography.titleMedium),
                Text(label, style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
