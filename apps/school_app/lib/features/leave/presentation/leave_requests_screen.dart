import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../../parent_portal/presentation/widgets/parent_child_selector.dart';

class LeaveRequestsScreen extends ConsumerStatefulWidget {
  const LeaveRequestsScreen({super.key});

  @override
  ConsumerState<LeaveRequestsScreen> createState() => _LeaveRequestsScreenState();
}

class _LeaveRequestsScreenState extends ConsumerState<LeaveRequestsScreen> {
  static const _demoSectionId = '01918342-1234-7000-8000-000000000004';
  static const _demoStudentId = '01918342-1234-7000-8000-000000000040';

  List<Map<String, dynamic>> _requests = [];
  List<Map<String, dynamic>> _parentChildren = [];
  List<Map<String, String>> _students = [];
  String _selectedStudentId = _demoStudentId;
  String _selectedSectionId = _demoSectionId;
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _loadRequests();
  }

  Future<void> _loadRequests() async {
    setState(() => _loading = true);
    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        _students = [
          {'id': _demoStudentId, 'sectionId': _demoSectionId, 'name': 'Aarav Sharma'},
        ];
        _requests = [
          {
            'id': 'lv-demo-1',
            'studentId': _demoStudentId,
            'category': 'Medical',
            'reason': 'Mild fever; doctor advised one day rest.',
            'startDate': DateTime.now().add(const Duration(days: 1)).toIso8601String().split('T').first,
            'endDate': DateTime.now().add(const Duration(days: 1)).toIso8601String().split('T').first,
            'status': 'Pending',
          },
        ];
        _loading = false;
      });
      return;
    }

    try {
      final api = ref.read(apiClientProvider);
      final auth = ref.read(authProvider);
      if (auth.isParent) {
        final children = await ref.read(linkedChildrenProvider.future);
        _parentChildren = children;
        if (children.isEmpty) {
          if (!mounted) return;
          setState(() {
            _students = [];
            _requests = [];
            _loading = false;
          });
          return;
        }
        final active = resolveSelectedChild(children, ref.read(selectedChildIdProvider))!;
        final activeId = childIdOf(active);
        if (ref.read(selectedChildIdProvider) != activeId) {
          ref.read(selectedChildIdProvider.notifier).state = activeId;
        }
        _students = children
            .map((c) => {
                  'id': childIdOf(c),
                  'sectionId': (c['sectionId'] ?? _demoSectionId).toString(),
                  'name': childNameOf(c),
                })
            .toList();
        _selectedStudentId = activeId;
        _selectedSectionId = (active['sectionId'] ?? _demoSectionId).toString();
        final items = await api.getLeaveRequests(studentId: _selectedStudentId);
        if (!mounted) return;
        setState(() {
          _requests = items.cast<Map<String, dynamic>>().toList();
          _loading = false;
        });
        return;
      }

      try {
        final rawStudents = await api.searchStudents();
        _students = rawStudents
            .map((s) {
              final m = s as Map<String, dynamic>;
              return {
                'id': m['id'].toString(),
                'sectionId': m['sectionId'].toString(),
                'name': m['fullName']?.toString() ?? 'Student',
              };
            })
            .toList();
        if (_students.isNotEmpty) {
          _selectedStudentId = _students.first['id']!;
          _selectedSectionId = _students.first['sectionId']!;
        }
      } catch (_) {}

      final items = await api.getLeaveRequests();
      if (!mounted) return;
      setState(() {
        _requests = items.cast<Map<String, dynamic>>().toList();
        _loading = false;
      });
    } catch (_) {
      if (!mounted) return;
      setState(() => _loading = false);
    }
  }

  bool _canDecide() {
    final role = ref.read(authProvider).role ?? 'SchoolAdmin';
    return role == 'SchoolAdmin' || role == 'Teacher';
  }

  Future<void> _openApplyDialog() async {
    var category = 'Medical';
    var startDate = DateTime.now().add(const Duration(days: 1));
    var endDate = startDate;
    final reasonCtrl = TextEditingController();

    final submit = await showDialog<bool>(
      context: context,
      builder: (ctx) {
        final l10n = VidyalayaLocalizations.of(ctx);
        final formKey = GlobalKey<FormState>();
        var submitted = false;
        return StatefulBuilder(
          builder: (ctx, setDialogState) => AlertDialog(
            title: Text(l10n.applyLeave),
            content: SizedBox(
              width: 420,
              child: Form(
                key: formKey,
                autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    DropdownButtonFormField<String>(
                      value: category,
                      decoration: const InputDecoration(labelText: 'Leave Category *', border: OutlineInputBorder()),
                      items: const [
                        DropdownMenuItem(value: 'Medical', child: Text('Medical / Health')),
                        DropdownMenuItem(value: 'FamilyEvent', child: Text('Family Event')),
                        DropdownMenuItem(value: 'Other', child: Text('Other')),
                      ],
                      onChanged: (v) {
                        if (v != null) setDialogState(() => category = v);
                      },
                    ),
                    const SizedBox(height: 12),
                    Row(
                      children: [
                        Expanded(
                          child: OutlinedButton.icon(
                            icon: const Icon(Icons.date_range, size: 16),
                            label: Text('From: ${startDate.toIso8601String().split('T').first}'),
                            onPressed: () async {
                              final picked = await showDatePicker(
                                context: ctx,
                                initialDate: startDate,
                                firstDate: DateTime.now(),
                                lastDate: DateTime.now().add(const Duration(days: 60)),
                              );
                              if (picked != null) {
                                setDialogState(() {
                                  startDate = picked;
                                  if (endDate.isBefore(startDate)) endDate = startDate;
                                });
                              }
                            },
                          ),
                        ),
                        const SizedBox(width: 8),
                        Expanded(
                          child: OutlinedButton.icon(
                            icon: const Icon(Icons.date_range, size: 16),
                            label: Text('To: ${endDate.toIso8601String().split('T').first}'),
                            onPressed: () async {
                              final picked = await showDatePicker(
                                context: ctx,
                                initialDate: endDate,
                                firstDate: startDate,
                                lastDate: DateTime.now().add(const Duration(days: 60)),
                              );
                              if (picked != null) setDialogState(() => endDate = picked);
                            },
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 12),
                    TextFormField(
                      controller: reasonCtrl,
                      maxLines: 3,
                      validator: AppValidators.minLength(l10n, 5),
                      decoration: const InputDecoration(labelText: 'Reason / Note *', border: OutlineInputBorder()),
                    ),
                  ],
                ),
              ),
            ),
            actions: [
              TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
              FilledButton(
                onPressed: () {
                  if (!(formKey.currentState?.validate() ?? false)) {
                    setDialogState(() => submitted = true);
                    return;
                  }
                  Navigator.pop(ctx, true);
                },
                child: const Text('Submit'),
              ),
            ],
          ),
        );
      },
    );

    if (submit != true) return;

    final payload = {
      'studentId': _selectedStudentId,
      'sectionId': _selectedSectionId,
      'startDate': startDate.toIso8601String().split('T').first,
      'endDate': endDate.toIso8601String().split('T').first,
      'category': category,
      'reason': reasonCtrl.text.trim(),
    };

    try {
      if (ref.read(authProvider).isDemoMode) {
        setState(() {
          _requests.insert(0, {'id': 'lv-${DateTime.now().millisecondsSinceEpoch}', ...payload, 'status': 'Pending'});
        });
      } else {
        await ref.read(apiClientProvider).submitLeaveRequest(payload);
        await _loadRequests();
      }
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Leave application submitted.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to submit leave request: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  Future<void> _decide(Map<String, dynamic> req, bool approve) async {
    if (ref.read(authProvider).isDemoMode) {
      setState(() => req['status'] = approve ? 'Approved' : 'Rejected');
      return;
    }

    try {
      await ref.read(apiClientProvider).decideLeaveRequest(
        req['id'].toString(),
        isApproved: approve,
        decisionNotes: approve ? 'Approved' : 'Declined',
      );
      await _loadRequests();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Decision failed: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  Color _statusColor(String status) => switch (status) {
        'Approved' => AppColors.success,
        'Rejected' => AppColors.error,
        _ => AppColors.warning,
      };

  String? _studentNameFor(String? studentId) {
    if (studentId == null || studentId.isEmpty) return null;
    for (final s in _students) {
      if (s['id'] == studentId) return s['name'];
    }
    return null;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final canDecide = _canDecide();

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.studentLeaveRequestsTitle, style: AppTypography.titleMedium),
        actions: [
          IconButton(icon: const Icon(Icons.refresh), onPressed: _loadRequests),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: _openApplyDialog,
        icon: const Icon(Icons.event_busy),
        label: Text(l10n.applyLeave),
      ),
      body: Column(
        children: [
          if (ref.watch(authProvider).isParent && _parentChildren.length > 1)
            ParentChildSelector(
              children: _parentChildren,
              selectedChildId: ref.watch(selectedChildIdProvider),
              onSelect: (child) {
                ref.read(selectedChildIdProvider.notifier).state = childIdOf(child);
                _loadRequests();
              },
            ),
          Expanded(
            child: _loading
                ? ListView.builder(
                    padding: const EdgeInsets.all(AppSpacing.lg),
                    itemCount: 5,
                    itemBuilder: (_, __) => const AppSkeletonCard(),
                  )
                : _requests.isEmpty
                    ? AppEmptyState(
                        icon: LucideIcons.calendarCheck,
                        title: 'No student leave requests found.',
                        actionLabel: l10n.applyLeave,
                        onAction: _openApplyDialog,
                      )
                    : ListView.separated(
                        padding: const EdgeInsets.all(16),
                        itemCount: _requests.length,
                        separatorBuilder: (_, __) => const SizedBox(height: 12),
                        itemBuilder: (context, index) {
                          final req = _requests[index];
                          final status = req['status']?.toString() ?? 'Pending';
                          final color = _statusColor(status);
                          final studentName = _studentNameFor(req['studentId']?.toString());

                          return Card(
                            elevation: 0,
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(14),
                              side: BorderSide(color: context.borderColor),
                            ),
                            child: Padding(
                              padding: const EdgeInsets.all(16),
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Wrap(
                                    spacing: 8,
                                    runSpacing: 6,
                                    crossAxisAlignment: WrapCrossAlignment.center,
                                    children: [
                                      Container(
                                        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                                        decoration: BoxDecoration(
                                          color: Colors.teal.withValues(alpha: 0.12),
                                          borderRadius: BorderRadius.circular(20),
                                        ),
                                        child: const Row(
                                          mainAxisSize: MainAxisSize.min,
                                          children: [
                                            Icon(Icons.school_outlined, size: 14, color: Colors.teal),
                                            SizedBox(width: 4),
                                            Text(
                                              'Student Leave',
                                              style: TextStyle(
                                                color: Colors.teal,
                                                fontWeight: FontWeight.w600,
                                                fontSize: 12,
                                              ),
                                            ),
                                          ],
                                        ),
                                      ),
                                      Chip(
                                        label: Text(req['category']?.toString() ?? 'Leave'),
                                        backgroundColor: AppColors.primary.withOpacity(0.1),
                                      ),
                                      Container(
                                        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                                        decoration: BoxDecoration(
                                          color: color.withOpacity(0.12),
                                          borderRadius: BorderRadius.circular(20),
                                        ),
                                        child: Text(
                                          status,
                                          style: TextStyle(color: color, fontWeight: FontWeight.bold, fontSize: 12),
                                        ),
                                      ),
                                      Text(
                                        '${req['startDate']} → ${req['endDate']}',
                                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                                      ),
                                    ],
                                  ),
                                  if (studentName != null && studentName.isNotEmpty) ...[
                                    const SizedBox(height: 8),
                                    Text(
                                      studentName,
                                      style: AppTypography.bodyMedium.copyWith(fontWeight: FontWeight.w600),
                                    ),
                                  ],
                                  const SizedBox(height: 8),
                                  Text(req['reason']?.toString() ?? '', style: AppTypography.bodyMedium),
                                  if (canDecide && status == 'Pending') ...[
                                    const Divider(height: 20),
                                    Row(
                                      mainAxisAlignment: MainAxisAlignment.end,
                                      children: [
                                        OutlinedButton(
                                          onPressed: () => _decide(req, false),
                                          child: const Text('Reject'),
                                        ),
                                        const SizedBox(width: 8),
                                        FilledButton(
                                          onPressed: () => _decide(req, true),
                                          child: const Text('Approve Leave'),
                                        ),
                                      ],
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
    );
  }
}
