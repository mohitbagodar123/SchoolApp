import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';

class SessionCloseoutScreen extends ConsumerStatefulWidget {
  const SessionCloseoutScreen({super.key});

  @override
  ConsumerState<SessionCloseoutScreen> createState() => _SessionCloseoutScreenState();
}

class _SessionCloseoutScreenState extends ConsumerState<SessionCloseoutScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabController;
  bool _loading = true;
  bool _busy = false;

  List<dynamic> _years = [];
  List<dynamic> _classes = [];
  String? _sourceYearId;
  String? _targetYearId;
  String? _sourceSectionId;
  String? _targetClassId;
  String? _targetSectionId;
  String _rollStrategy = 'MeritOrder';
  bool _blockOnFeeDues = false;

  Map<String, dynamic>? _readiness;
  Map<String, dynamic>? _promotionBatch;
  Object? _previewError;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 3, vsync: this);
    _loadInitial();
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  Future<void> _loadInitial() async {
    setState(() => _loading = true);
    final api = ref.read(apiClientProvider);
    try {
      final results = await Future.wait([
        api.getAcademicYears(),
        api.getAcademicClasses(),
      ]);
      if (!mounted) return;
      _years = results[0];
      _classes = results[1];

      if (_years.isNotEmpty) {
        final current = _years.cast<Map<String, dynamic>>().firstWhere(
              (y) => y['isCurrent'] == true,
              orElse: () => _years.first as Map<String, dynamic>,
            );
        _sourceYearId ??= current['id'].toString();
        final other = _years.cast<Map<String, dynamic>>().where((y) => y['id'].toString() != _sourceYearId).toList();
        if (other.isEmpty) {
          _targetYearId = null;
        } else if (_targetYearId == null || !other.any((y) => y['id'].toString() == _targetYearId)) {
          _targetYearId = other.first['id'].toString();
        }
      }

      if (_classes.isNotEmpty) {
        final firstClass = _classes.first as Map<String, dynamic>;
        final secs = (firstClass['sections'] as List<dynamic>?) ?? [];
        if (secs.isNotEmpty) {
          _sourceSectionId = (secs.first as Map<String, dynamic>)['id'].toString();
        }
        if (_classes.length > 1) {
          final nextClass = _classes[1] as Map<String, dynamic>;
          _targetClassId = nextClass['id'].toString();
          final nextSecs = (nextClass['sections'] as List<dynamic>?) ?? [];
          if (nextSecs.isNotEmpty) {
            _targetSectionId = (nextSecs.first as Map<String, dynamic>)['id'].toString();
          }
        }
      }

      if (_sourceYearId != null) {
        _readiness = await api.getSessionReadiness(_sourceYearId!);
      }
    } catch (e) {
      if (mounted) {
        ErrorPresenter.showSnackBar(context, e, onRetry: _loadInitial);
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _createNextAcademicYear() async {
    final now = DateTime.now();
    final nextStartYear = now.month >= 4 ? now.year + 1 : now.year;
    final nameController = TextEditingController(text: '$nextStartYear-${(nextStartYear + 1).toString().substring(2)}');
    var startDate = DateTime(nextStartYear, 4, 1);
    var endDate = DateTime(nextStartYear + 1, 3, 31);

    final created = await showDialog<bool>(
      context: context,
      builder: (ctx) {
        final l10n = VidyalayaLocalizations.of(ctx);
        final formKey = GlobalKey<FormState>();
        var submitted = false;
        return StatefulBuilder(
          builder: (ctx, setDialogState) => AlertDialog(
            title: const Text('Create Target Academic Year'),
            content: Form(
              key: formKey,
              autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  TextFormField(
                    controller: nameController,
                    validator: AppValidators.required(l10n),
                    decoration: const InputDecoration(
                      labelText: 'Session Name *',
                      hintText: 'e.g. 2027-28',
                    ),
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: OutlinedButton.icon(
                          onPressed: () async {
                            final picked = await showDatePicker(
                              context: ctx,
                              initialDate: startDate,
                              firstDate: DateTime(2024),
                              lastDate: DateTime(2035),
                            );
                            if (picked != null) {
                              setDialogState(() {
                                startDate = picked;
                                if (endDate.isBefore(startDate)) endDate = startDate;
                              });
                            }
                          },
                          icon: const Icon(Icons.calendar_today, size: 16),
                          label: Text('Start: ${startDate.toIso8601String().split('T').first}'),
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        child: OutlinedButton.icon(
                          onPressed: () async {
                            final picked = await showDatePicker(
                              context: ctx,
                              initialDate: endDate.isBefore(startDate) ? startDate : endDate,
                              firstDate: startDate,
                              lastDate: DateTime(2035),
                            );
                            if (picked != null) setDialogState(() => endDate = picked);
                          },
                          icon: const Icon(Icons.calendar_today, size: 16),
                          label: Text('End: ${endDate.toIso8601String().split('T').first}'),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
            actions: [
              TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Cancel')),
              ElevatedButton(
                onPressed: () async {
                  if (!(formKey.currentState?.validate() ?? false)) {
                    setDialogState(() => submitted = true);
                    return;
                  }
                  final name = nameController.text.trim();
                  try {
                    final res = await ref.read(apiClientProvider).createAcademicYear({
                      'name': name,
                      'startDate': startDate.toIso8601String().split('T').first,
                      'endDate': endDate.toIso8601String().split('T').first,
                      'setAsCurrent': false,
                    });
                    _targetYearId = res['id']?.toString();
                    if (ctx.mounted) Navigator.of(ctx).pop(true);
                  } catch (e) {
                    if (ctx.mounted) {
                      ErrorPresenter.showSnackBar(ctx, e);
                    }
                  }
                },
                child: const Text('Create'),
              ),
            ],
          ),
        );
      },
    );
    nameController.dispose();

    if (created == true) {
      await _loadInitial();
    }
  }

  Future<void> _previewPromotion() async {
    if (_sourceYearId == null || _sourceSectionId == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Select source year and source section.')),
      );
      return;
    }
    if (_targetYearId == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('No Target Academic Year selected. Create the next academic year first.')),
      );
      return;
    }
    if (_sourceYearId == _targetYearId) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Source and Target Academic Years must be different.')),
      );
      return;
    }

    setState(() {
      _busy = true;
      _previewError = null;
    });
    try {
      final batch = await ref.read(apiClientProvider).previewSectionPromotion({
        'sourceAcademicYearId': _sourceYearId,
        'targetAcademicYearId': _targetYearId,
        'sourceSectionId': _sourceSectionId,
        if (_targetClassId != null) 'defaultTargetClassRoomId': _targetClassId,
        if (_targetSectionId != null) 'defaultTargetSectionId': _targetSectionId,
        'rollNumberStrategy': _rollStrategy,
      });
      if (!mounted) return;
      setState(() => _promotionBatch = batch);
    } catch (e) {
      if (mounted) {
        setState(() {
          _previewError = e;
          _promotionBatch = null;
        });
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _executePromotion() async {
    final batchId = _promotionBatch?['id']?.toString();
    if (batchId == null) return;

    setState(() => _busy = true);
    try {
      final res = await ref.read(apiClientProvider).executePromotionBatch(
            batchId,
            blockOnPendingFeeDues: _blockOnFeeDues,
          );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            'Rollover complete: ${res['promotedCount']} promoted, ${res['detainedCount']} detained, ${res['graduatedCount']} graduated.',
          ),
          backgroundColor: AppColors.success,
        ),
      );
      await _previewPromotion();
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _cloneTimetable() async {
    if (_sourceYearId == null || _targetYearId == null) return;
    setState(() => _busy = true);
    try {
      final res = await ref.read(apiClientProvider).cloneTimetableToYear(
            sourceAcademicYearId: _sourceYearId!,
            targetAcademicYearId: _targetYearId!,
          );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Cloned ${res['slotsCopied']} timetable slots (${res['slotsSkipped']} skipped).'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _rolloverLeaveBalances() async {
    final now = DateTime.now();
    setState(() => _busy = true);
    try {
      final res = await ref.read(apiClientProvider).rolloverStaffLeaveBalances(
            sourceYear: now.year,
            targetYear: now.year + 1,
          );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Created ${res['balancesCreated']} leave balances for ${res['targetYear']}.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  List<Map<String, dynamic>> _allSectionOptions() {
    final out = <Map<String, dynamic>>[];
    for (final c in _classes) {
      final cm = c as Map<String, dynamic>;
      final secs = (cm['sections'] as List<dynamic>?) ?? [];
      for (final s in secs) {
        final sm = s as Map<String, dynamic>;
        out.add({
          'classId': cm['id'].toString(),
          'sectionId': sm['id'].toString(),
          'label': '${cm['name']} - ${sm['name']}',
        });
      }
    }
    return out;
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    final isTeacher = auth.isTeacher;
    final sections = _allSectionOptions();
    final decisions = (_promotionBatch?['decisions'] as List<dynamic>?) ?? [];
    final blockers = (_readiness?['blockers'] as List<dynamic>?) ?? [];

    return Scaffold(
      appBar: AppBar(
        title: const Text('Session Closeout & Rollover'),
        bottom: TabBar(
          controller: _tabController,
          tabs: const [
            Tab(text: '1. Readiness'),
            Tab(text: '2. Student Promotion'),
            Tab(text: '3. New Session Setup'),
          ],
        ),
        actions: [
          IconButton(icon: const Icon(Icons.refresh), onPressed: _loadInitial),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : TabBarView(
              controller: _tabController,
              children: [
                // Tab 1: Readiness Checklist
                ListView(
                  padding: const EdgeInsets.all(16),
                  children: [
                    if (_readiness != null)
                      Card(
                        child: ListTile(
                          leading: Icon(
                            _readiness!['isReady'] == true ? Icons.check_circle : Icons.warning_amber_rounded,
                            color: _readiness!['isReady'] == true ? AppColors.success : AppColors.warning,
                            size: 32,
                          ),
                          title: Text(
                            _readiness!['isReady'] == true
                                ? 'Session is ready for closeout!'
                                : 'Action needed before closing session',
                            style: const TextStyle(fontWeight: FontWeight.bold),
                          ),
                          subtitle: Text(
                            'Unapproved Mark Sheets: ${_readiness!['unapprovedMarkSheetsCount']} • '
                            'Published Report Cards: ${_readiness!['totalReportCardsPublished']}',
                          ),
                        ),
                      ),
                    const SizedBox(height: 12),
                    if (blockers.isEmpty)
                      const Card(
                        child: Padding(
                          padding: EdgeInsets.all(16),
                          child: Text('Zero academic blockers found. You can proceed to Student Promotion.'),
                        ),
                      )
                    else
                      ...blockers.map((b) {
                        final bm = b as Map<String, dynamic>;
                        final category = bm['category']?.toString() ?? 'Blocker';
                        final message = bm['message']?.toString() ?? '';
                        final details = (bm['details'] as List<dynamic>? ?? [])
                            .map((d) => d.toString())
                            .where((d) => d.isNotEmpty)
                            .toList();

                        return Card(
                          margin: const EdgeInsets.only(bottom: 10),
                          child: Padding(
                            padding: const EdgeInsets.all(16),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Row(
                                  children: [
                                    const Icon(Icons.error_outline, color: AppColors.warning),
                                    const SizedBox(width: 12),
                                    Expanded(
                                      child: Column(
                                        crossAxisAlignment: CrossAxisAlignment.start,
                                        children: [
                                          Text(
                                            category,
                                            style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 15),
                                          ),
                                          const SizedBox(height: 2),
                                          Text(
                                            message,
                                            style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
                                          ),
                                        ],
                                      ),
                                    ),
                                  ],
                                ),
                                if (details.isNotEmpty) ...[
                                  const Divider(height: 20),
                                  ...details.map(
                                    (line) => Padding(
                                      padding: const EdgeInsets.only(bottom: 6),
                                      child: Row(
                                        crossAxisAlignment: CrossAxisAlignment.start,
                                        children: [
                                          const Text('• ', style: TextStyle(fontWeight: FontWeight.bold)),
                                          Expanded(
                                            child: Text(line, style: const TextStyle(fontSize: 13)),
                                          ),
                                        ],
                                      ),
                                    ),
                                  ),
                                ],
                                const SizedBox(height: 8),
                                Wrap(
                                  spacing: 8,
                                  runSpacing: 8,
                                  children: [
                                    if (category == 'MarkSheets') ...[
                                      OutlinedButton.icon(
                                        onPressed: () => context.go('/marks/entry'),
                                        icon: const Icon(Icons.edit_note_outlined, size: 18),
                                        label: const Text('Go to Marks Entry'),
                                      ),
                                      ElevatedButton.icon(
                                        onPressed: () => context.go('/marks/approval'),
                                        style: ElevatedButton.styleFrom(
                                          backgroundColor: AppColors.primary,
                                          foregroundColor: Colors.white,
                                        ),
                                        icon: const Icon(Icons.fact_check_outlined, size: 18),
                                        label: const Text('Go to Marks Approval'),
                                      ),
                                    ] else if (category == 'ReportCards') ...[
                                      ElevatedButton.icon(
                                        onPressed: () => context.go('/marks/approval'),
                                        style: ElevatedButton.styleFrom(
                                          backgroundColor: AppColors.primary,
                                          foregroundColor: Colors.white,
                                        ),
                                        icon: const Icon(Icons.assignment_turned_in_outlined, size: 18),
                                        label: const Text('Go to Marks & Report Cards'),
                                      ),
                                    ],
                                  ],
                                ),
                              ],
                            ),
                          ),
                        );
                      }),
                  ],
                ),

                // Tab 2: Student Promotion
                Builder(
                  builder: (context) {
                    final targetYears = _years.where((y) => y['id'].toString() != _sourceYearId).toList();
                    final validTargetYearId = targetYears.any((y) => y['id'].toString() == _targetYearId)
                        ? _targetYearId
                        : null;

                    return Column(
                      children: [
                        if (targetYears.isEmpty)
                          Container(
                            width: double.infinity,
                            margin: const EdgeInsets.fromLTRB(12, 12, 12, 0),
                            padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
                            decoration: BoxDecoration(
                              color: AppColors.warning.withValues(alpha: 0.1),
                              borderRadius: BorderRadius.circular(10),
                              border: Border.all(color: AppColors.warning.withValues(alpha: 0.35)),
                            ),
                            child: Row(
                              children: [
                                const Icon(Icons.info_outline, color: AppColors.warning, size: 20),
                                const SizedBox(width: 10),
                                const Expanded(
                                  child: Text(
                                    'Only one academic year exists. Create the next academic year (e.g. 2027-28) to enable Target Year selection and promotion preview.',
                                  ),
                                ),
                                if (!isTeacher) ...[
                                  const SizedBox(width: 10),
                                  FilledButton.tonalIcon(
                                    onPressed: _busy ? null : _createNextAcademicYear,
                                    icon: const Icon(Icons.add, size: 16),
                                    label: const Text('Create Next Year'),
                                  ),
                                ],
                              ],
                            ),
                          ),
                        Padding(
                          padding: const EdgeInsets.all(12),
                          child: Wrap(
                            spacing: 12,
                            runSpacing: 8,
                            crossAxisAlignment: WrapCrossAlignment.center,
                            children: [
                              SizedBox(
                                width: 170,
                                child: DropdownButtonFormField<String>(
                                  key: ValueKey('source_year_$_sourceYearId'),
                                  initialValue: _years.any((y) => y['id'].toString() == _sourceYearId) ? _sourceYearId : null,
                                  isExpanded: true,
                                  decoration: const InputDecoration(labelText: 'Source Year'),
                                  items: _years
                                      .map((y) => DropdownMenuItem<String>(
                                            value: y['id'].toString(),
                                            child: Text((y['name'] ?? '').toString(), overflow: TextOverflow.ellipsis),
                                          ))
                                      .toList(),
                                  onChanged: (v) => setState(() {
                                    _sourceYearId = v;
                                    _previewError = null;
                                    _promotionBatch = null;
                                    if (_targetYearId == v) {
                                      final next = _years.where((y) => y['id'].toString() != v).toList();
                                      _targetYearId = next.isNotEmpty ? next.first['id'].toString() : null;
                                    }
                                  }),
                                ),
                              ),
                              SizedBox(
                                width: 200,
                                child: DropdownButtonFormField<String>(
                                  key: ValueKey('target_year_${targetYears.length}_$validTargetYearId'),
                                  initialValue: validTargetYearId,
                                  isExpanded: true,
                                  decoration: InputDecoration(
                                    labelText: 'Target Year',
                                    hintText: targetYears.isEmpty ? 'Create next year first' : 'Select target year',
                                  ),
                                  items: targetYears
                                      .map((y) => DropdownMenuItem<String>(
                                            value: y['id'].toString(),
                                            child: Text((y['name'] ?? '').toString(), overflow: TextOverflow.ellipsis),
                                          ))
                                      .toList(),
                                  onChanged: targetYears.isEmpty
                                      ? null
                                      : (v) => setState(() => _targetYearId = v),
                                ),
                              ),
                              if (!isTeacher)
                                OutlinedButton.icon(
                                  onPressed: _busy ? null : _createNextAcademicYear,
                                  icon: const Icon(Icons.add, size: 16),
                                  label: const Text('New Year'),
                                ),
                          SizedBox(
                            width: 220,
                            child: DropdownButtonFormField<String>(
                              initialValue: _sourceSectionId,
                              isExpanded: true,
                              decoration: const InputDecoration(labelText: 'From Class/Section'),
                              items: sections
                                  .map((s) => DropdownMenuItem<String>(
                                        value: s['sectionId']?.toString(),
                                        child: Text(s['label']?.toString() ?? '', overflow: TextOverflow.ellipsis),
                                      ))
                                  .toList(),
                              onChanged: (v) => setState(() {
                                _sourceSectionId = v;
                                _previewError = null;
                                _promotionBatch = null;
                              }),
                            ),
                          ),
                          SizedBox(
                            width: 220,
                            child: DropdownButtonFormField<String>(
                              initialValue: _targetSectionId,
                              isExpanded: true,
                              decoration: const InputDecoration(labelText: 'Promote To (blank = Graduate)'),
                              items: <DropdownMenuItem<String>>[
                                const DropdownMenuItem<String>(
                                  value: null,
                                  child: Text('Outgoing / Graduate', overflow: TextOverflow.ellipsis),
                                ),
                                ...sections.map(
                                  (s) => DropdownMenuItem<String>(
                                    value: s['sectionId']?.toString(),
                                    child: Text(s['label']?.toString() ?? '', overflow: TextOverflow.ellipsis),
                                  ),
                                ),
                              ],
                              onChanged: (v) {
                                final match = sections.where((s) => s['sectionId'] == v).firstOrNull;
                                setState(() {
                                  _targetSectionId = v;
                                  _targetClassId = match?['classId'];
                                });
                              },
                            ),
                          ),
                          SizedBox(
                            width: 210,
                            child: DropdownButtonFormField<String>(
                              initialValue: _rollStrategy,
                              isExpanded: true,
                              decoration: const InputDecoration(labelText: 'Roll No. Order'),
                              items: const [
                                DropdownMenuItem(value: 'MeritOrder', child: Text('Merit (Marks Rank)', overflow: TextOverflow.ellipsis)),
                                DropdownMenuItem(value: 'Alphabetical', child: Text('Alphabetical', overflow: TextOverflow.ellipsis)),
                                DropdownMenuItem(value: 'KeepExisting', child: Text('Keep Existing', overflow: TextOverflow.ellipsis)),
                              ],
                              onChanged: (v) => setState(() => _rollStrategy = v ?? 'MeritOrder'),
                            ),
                          ),
                          ElevatedButton.icon(
                            onPressed: _busy ? null : _previewPromotion,
                            icon: const Icon(Icons.preview),
                            label: const Text('Generate Preview'),
                          ),
                          if (!isTeacher && _promotionBatch != null && _promotionBatch!['status'] == 'Draft')
                            ElevatedButton.icon(
                              onPressed: _busy ? null : _executePromotion,
                              icon: const Icon(Icons.done_all),
                              label: const Text('Execute Rollover'),
                            ),
                        ],
                      ),
                    ),
                    if (!isTeacher)
                      SwitchListTile(
                        title: const Text('Block execution if any student has unpaid fee dues'),
                        value: _blockOnFeeDues,
                        onChanged: (v) => setState(() => _blockOnFeeDues = v),
                      ),
                    if (_previewError != null)
                      Padding(
                        padding: const EdgeInsets.symmetric(horizontal: 12),
                        child: ErrorPresenter.buildBanner(
                          context,
                          _previewError!,
                          onRetry: _busy ? null : _previewPromotion,
                          onDismiss: () => setState(() => _previewError = null),
                        ),
                      ),
                    Expanded(
                      child: decisions.isEmpty
                          ? const Center(child: Text('Click "Generate Preview" to calculate merit rank, attendance %, and fee dues.'))
                          : ListView.builder(
                              padding: const EdgeInsets.all(12),
                              itemCount: decisions.length,
                              itemBuilder: (_, i) {
                                final d = decisions[i] as Map<String, dynamic>;
                                final dues = (d['pendingFeeDues'] as num?)?.toDouble() ?? 0;
                                return Card(
                                  child: ListTile(
                                    leading: CircleAvatar(child: Text(d['newRollNumber']?.toString() ?? '-')),
                                    title: Text('${d['studentName']} (${d['admissionNumber']})'),
                                    subtitle: Text(
                                      'Marks: ${d['annualPercentage']}% (Rank #${d['meritRank']}) • '
                                      'Attendance: ${d['attendancePercentage']}%'
                                      '${dues > 0 ? ' • Pending Dues: ₹${dues.toStringAsFixed(0)}' : ''}',
                                    ),
                                    trailing: Chip(label: Text(d['outcome']?.toString() ?? 'Promote')),
                                  ),
                                );
                              },
                            ),
                    ),
                  ],
                );
                  },
                ),

                // Tab 3: New Session Setup
                ListView(
                  padding: const EdgeInsets.all(16),
                  children: [
                    Card(
                      child: ListTile(
                        leading: const Icon(Icons.table_chart),
                        title: const Text('Clone Timetable Slots to New Academic Year'),
                        subtitle: const Text('Copies all class & teacher periods so staff do not rebuild schedules from scratch.'),
                        trailing: ElevatedButton(
                          onPressed: _busy || isTeacher ? null : _cloneTimetable,
                          child: const Text('Clone Timetable'),
                        ),
                      ),
                    ),
                    const SizedBox(height: 12),
                    Card(
                      child: ListTile(
                        leading: const Icon(Icons.event_available),
                        title: const Text('Rollover Staff Leave Balances'),
                        subtitle: const Text('Allocates next year CL/SL/EL quotas and carries forward unused Earned Leave.'),
                        trailing: ElevatedButton(
                          onPressed: _busy || isTeacher ? null : _rolloverLeaveBalances,
                          child: const Text('Rollover Leaves'),
                        ),
                      ),
                    ),
                  ],
                ),
              ],
            ),
    );
  }
}
