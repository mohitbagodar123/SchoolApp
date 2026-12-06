import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/widgets/profile_avatar.dart';
import '../../../core/widgets/signature_capture_dialog.dart';

class PrincipalStaffBoardScreen extends ConsumerStatefulWidget {
  const PrincipalStaffBoardScreen({super.key});

  @override
  ConsumerState<PrincipalStaffBoardScreen> createState() => _PrincipalStaffBoardScreenState();
}

class _PrincipalStaffBoardScreenState extends ConsumerState<PrincipalStaffBoardScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabController;
  bool _loading = true;
  Map<String, dynamic>? _board;
  List<dynamic> _overrides = [];
  List<dynamic> _leaves = [];
  DateTime _selectedDate = DateTime.now();

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 3, vsync: this);
    _loadData();
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  String _fmtDate(DateTime d) =>
      '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

  Future<void> _loadData() async {
    setState(() => _loading = true);
    final api = ref.read(apiClientProvider);
    try {
      final results = await Future.wait([
        api.getDailyStaffPresenceBoard(date: _fmtDate(_selectedDate)),
        api.getStaffOverrideRequests(status: 'Pending'),
        api.getStaffLeaveRequests(status: 'Pending', onlyMine: false),
      ]);
      if (!mounted) return;
      setState(() {
        _board = results[0] as Map<String, dynamic>;
        _overrides = results[1] as List<dynamic>;
        _leaves = results[2] as List<dynamic>;
      });
    } catch (e) {
      if (mounted) {
        ErrorPresenter.showSnackBar(context, e, onRetry: _loadData);
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _decideOverride(String id, bool approve) async {
    try {
      await ref.read(apiClientProvider).decideStaffOverrideRequest(id, approve: approve);
      if (!mounted) return;
      await _loadData();
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _decideLeave(String id, bool approve) async {
    try {
      await ref.read(apiClientProvider).decideStaffLeave(id, isApproved: approve);
      if (!mounted) return;
      await _loadData();
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _manualMarkDialog(Map<String, dynamic> staff) async {
    String status = 'Present';
    final reasonCtrl = TextEditingController();
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlg) => AlertDialog(
          title: Text('Manual Mark: ${staff['fullName']}'),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              DropdownButtonFormField<String>(
                value: status,
                isExpanded: true,
                items: const [
                  DropdownMenuItem(value: 'Present', child: Text('Present')),
                  DropdownMenuItem(value: 'Late', child: Text('Late')),
                  DropdownMenuItem(value: 'HalfDay', child: Text('Half-Day')),
                  DropdownMenuItem(value: 'OnDuty', child: Text('On-Duty (OD)')),
                  DropdownMenuItem(value: 'Absent', child: Text('Absent')),
                ],
                onChanged: (v) => setDlg(() => status = v ?? 'Present'),
              ),
              const SizedBox(height: 12),
              TextField(
                controller: reasonCtrl,
                decoration: const InputDecoration(labelText: 'Audit Reason'),
              ),
            ],
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            ElevatedButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Save')),
          ],
        ),
      ),
    );
    if (ok != true || reasonCtrl.text.trim().isEmpty) return;
    try {
      await ref.read(apiClientProvider).manualMarkStaffAttendance({
        'staffId': staff['staffId'],
        'date': _fmtDate(_selectedDate),
        'status': status,
        'reason': reasonCtrl.text.trim(),
      });
      if (!mounted) return;
      await _loadData();
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  @override
  Widget build(BuildContext context) {
    final staffList = (_board?['staff'] as List<dynamic>?) ?? [];

    return Scaffold(
      appBar: AppBar(
        title: const Text('Staff Presence & Approvals'),
        bottom: TabBar(
          controller: _tabController,
          tabs: [
            const Tab(text: 'Daily Board'),
            Tab(text: 'Overrides (${_overrides.length})'),
            Tab(text: 'Leaves (${_leaves.length})'),
          ],
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.calendar_today),
            onPressed: () async {
              final picked = await showDatePicker(
                context: context,
                initialDate: _selectedDate,
                firstDate: DateTime.now().subtract(const Duration(days: 60)),
                lastDate: DateTime.now().add(const Duration(days: 7)),
              );
              if (picked != null) {
                setState(() => _selectedDate = picked);
                await _loadData();
              }
            },
          ),
          IconButton(icon: const Icon(Icons.refresh), onPressed: _loadData),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : TabBarView(
              controller: _tabController,
              children: [
                Column(
                  children: [
                    if (_board != null)
                      Padding(
                        padding: const EdgeInsets.all(12),
                        child: Wrap(
                          spacing: 8,
                          runSpacing: 8,
                          children: [
                            _StatChip('Present', _board!['presentCount'], AppColors.success),
                            _StatChip('Late', _board!['lateCount'], AppColors.warning),
                            _StatChip('Half-Day', _board!['halfDayCount'], Colors.orange),
                            _StatChip('On Leave', _board!['onLeaveCount'], Colors.blue),
                            _StatChip('Absent', _board!['absentCount'], AppColors.error),
                            _StatChip('Pending', _board!['pendingReviewCount'], Colors.purple),
                          ],
                        ),
                      ),
                    Expanded(
                      child: ListView.builder(
                        padding: const EdgeInsets.symmetric(horizontal: 12),
                        itemCount: staffList.length,
                        itemBuilder: (_, i) {
                          final s = staffList[i] as Map<String, dynamic>;
                          final resolvedPhoto = ref.read(apiClientProvider).resolveMediaUrl(s['photoUrl']?.toString());
                          final name = s['fullName']?.toString() ?? '';
                          return Card(
                            child: ListTile(
                              leading: ProfileAvatar(
                                resolvedPhotoUrl: resolvedPhoto,
                                fallbackText: ProfileAvatar.initialsFromName(name),
                                radius: 20,
                              ),
                              title: Text('$name (${s['employeeCode']})'),
                              subtitle: Text('${s['role']} • Status: ${s['status']}'),
                              trailing: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  IconButton(
                                    icon: const Icon(Icons.draw_outlined),
                                    tooltip: 'Set Digital Signature',
                                    onPressed: () async {
                                      final staffId = s['staffId']?.toString();
                                      if (staffId == null || staffId.isEmpty) return;
                                      final res = await showDialog<SignatureCaptureResult>(
                                        context: context,
                                        builder: (_) => SignatureCaptureDialog(title: 'Signature: $name'),
                                      );
                                      if (res == null || !mounted) return;
                                      try {
                                        await ref.read(apiClientProvider).uploadStaffSignature(staffId, res.bytes, res.fileName);
                                        if (context.mounted) {
                                          ScaffoldMessenger.of(context).showSnackBar(
                                            SnackBar(content: Text('Signature saved for $name.'), backgroundColor: AppColors.success),
                                          );
                                        }
                                      } catch (e) {
                                        if (context.mounted) ErrorPresenter.showSnackBar(context, e);
                                      }
                                    },
                                  ),
                                  IconButton(
                                    icon: const Icon(Icons.edit),
                                    tooltip: 'Manual Override',
                                    onPressed: () => _manualMarkDialog(s),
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
                _overrides.isEmpty
                    ? const Center(child: Text('No pending override requests.'))
                    : ListView.builder(
                        padding: const EdgeInsets.all(12),
                        itemCount: _overrides.length,
                        itemBuilder: (_, i) {
                          final o = _overrides[i] as Map<String, dynamic>;
                          return Card(
                            child: ListTile(
                              title: Text('${o['staffName']} — ${o['requestType']}'),
                              subtitle: Text('${o['date']}\n${o['reason']}'),
                              isThreeLine: true,
                              trailing: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  IconButton(
                                    icon: const Icon(Icons.check_circle, color: AppColors.success),
                                    onPressed: () => _decideOverride(o['id'].toString(), true),
                                  ),
                                  IconButton(
                                    icon: const Icon(Icons.cancel, color: AppColors.error),
                                    onPressed: () => _decideOverride(o['id'].toString(), false),
                                  ),
                                ],
                              ),
                            ),
                          );
                        },
                      ),
                _leaves.isEmpty
                    ? const Center(child: Text('No pending staff leave requests.'))
                    : ListView.builder(
                        padding: const EdgeInsets.all(12),
                        itemCount: _leaves.length,
                        itemBuilder: (_, i) {
                          final l = _leaves[i] as Map<String, dynamic>;
                          return Card(
                            child: ListTile(
                              title: Text('${l['staffName']} — ${l['leaveType']} (${l['days']}d)'),
                              subtitle: Text('${l['startDate']} to ${l['endDate']}\n${l['reason']}'),
                              isThreeLine: true,
                              trailing: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  IconButton(
                                    icon: const Icon(Icons.check_circle, color: AppColors.success),
                                    onPressed: () => _decideLeave(l['id'].toString(), true),
                                  ),
                                  IconButton(
                                    icon: const Icon(Icons.cancel, color: AppColors.error),
                                    onPressed: () => _decideLeave(l['id'].toString(), false),
                                  ),
                                ],
                              ),
                            ),
                          );
                        },
                      ),
              ],
            ),
    );
  }
}

class _StatChip extends StatelessWidget {
  final String label;
  final dynamic count;
  final Color color;

  const _StatChip(this.label, this.count, this.color);

  @override
  Widget build(BuildContext context) {
    return Chip(
      backgroundColor: color.withValues(alpha: 0.12),
      label: Text('$label: ${count ?? 0}', style: TextStyle(color: color, fontWeight: FontWeight.w600)),
    );
  }
}
