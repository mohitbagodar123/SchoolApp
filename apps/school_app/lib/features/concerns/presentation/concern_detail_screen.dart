import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../state/concern_providers.dart';

class ConcernDetailScreen extends ConsumerStatefulWidget {
  final String concernId;
  const ConcernDetailScreen({super.key, required this.concernId});

  @override
  ConsumerState<ConcernDetailScreen> createState() => _ConcernDetailScreenState();
}

class _ConcernDetailScreenState extends ConsumerState<ConcernDetailScreen> {
  final _replyCtrl = TextEditingController();
  bool _isInternalNote = false;
  bool _loading = true;
  bool _sending = false;
  ConcernDetail? _detail;
  String? _error;

  @override
  void initState() {
    super.initState();
    _loadDetail();
  }

  @override
  void dispose() {
    _replyCtrl.dispose();
    super.dispose();
  }

  Future<void> _loadDetail() async {
    final auth = ref.read(authProvider);
    setState(() {
      _loading = true;
      _error = null;
    });

    if (auth.isDemoMode) {
      final now = DateTime.now();
      setState(() {
        _loading = false;
        _detail = ConcernDetail(
          id: widget.concernId,
          ticketNumber: 'CN-261207-DEMO',
          recipientType: 'ClassTeacher',
          category: 'Academic',
          priority: 'Normal',
          status: 'InProgress',
          subject: 'Extra practice worksheet for Maths',
          description: 'Aarav missed two days due to fever; could you share the fractions worksheet?',
          studentName: 'Aarav Sharma',
          parentDisplayName: 'Rajesh Sharma',
          isAnonymous: false,
          isEscalated: false,
          callbackRequested: true,
          callbackMode: 'PhoneCall',
          preferredCallbackSlot: 'Afternoon (12-3 PM)',
          attachmentUrls: const [],
          canParentEscalate: false,
          canParentReopen: false,
          createdAt: now.subtract(const Duration(hours: 6)),
          updatedAt: now.subtract(const Duration(hours: 2)),
          messages: [
            ConcernMessageItem(
              id: 'm1',
              concernId: widget.concernId,
              senderUserId: 'teacher-1',
              senderRole: 'Teacher',
              senderDisplayName: 'Mrs. Verma (Class Teacher)',
              body: 'Sure, I have uploaded the worksheet to Homework Diary and will call you this afternoon.',
              attachmentUrls: const [],
              isInternalNote: false,
              isSystemEvent: false,
              createdAt: now.subtract(const Duration(hours: 2)),
            ),
          ],
        );
      });
      return;
    }

    try {
      final api = ref.read(apiClientProvider);
      final data = await api.getConcernDetail(widget.concernId);
      if (mounted) {
        setState(() {
          _loading = false;
          _detail = ConcernDetail.fromJson(data);
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _loading = false;
          _error = e.toString();
        });
      }
    }
  }

  Future<void> _sendReply() async {
    final body = _replyCtrl.text.trim();
    if (body.isEmpty) return;

    final auth = ref.read(authProvider);
    setState(() => _sending = true);

    try {
      if (auth.isDemoMode && _detail != null) {
        final msg = ConcernMessageItem(
          id: generateUuidV7(),
          concernId: _detail!.id,
          senderUserId: auth.userId ?? 'demo',
          senderRole: auth.role ?? 'Parent',
          senderDisplayName: auth.isParent ? 'Parent' : (auth.role ?? 'Staff'),
          body: body,
          attachmentUrls: const [],
          isInternalNote: !auth.isParent && _isInternalNote,
          isSystemEvent: false,
          createdAt: DateTime.now(),
        );
        setState(() {
          _replyCtrl.clear();
          _detail = ConcernDetail(
            id: _detail!.id,
            ticketNumber: _detail!.ticketNumber,
            recipientType: _detail!.recipientType,
            category: _detail!.category,
            priority: _detail!.priority,
            status: _detail!.status,
            subject: _detail!.subject,
            description: _detail!.description,
            studentId: _detail!.studentId,
            studentName: _detail!.studentName,
            sectionId: _detail!.sectionId,
            parentDisplayName: _detail!.parentDisplayName,
            isAnonymous: _detail!.isAnonymous,
            isEscalated: _detail!.isEscalated,
            callbackRequested: _detail!.callbackRequested,
            callbackMode: _detail!.callbackMode,
            preferredCallbackSlot: _detail!.preferredCallbackSlot,
            callbackScheduledAt: _detail!.callbackScheduledAt,
            callbackNotes: _detail!.callbackNotes,
            attachmentUrls: _detail!.attachmentUrls,
            canParentEscalate: _detail!.canParentEscalate,
            canParentReopen: _detail!.canParentReopen,
            createdAt: _detail!.createdAt,
            updatedAt: DateTime.now(),
            messages: [..._detail!.messages, msg],
          );
        });
        return;
      }

      final api = ref.read(apiClientProvider);
      await api.addConcernMessage(widget.concernId, {
        'body': body,
        'isInternalNote': !auth.isParent && _isInternalNote,
        'operationId': generateUuidV7(),
      });
      _replyCtrl.clear();
      await _loadDetail();
      ref.read(concernsProvider.notifier).load();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to send reply: $e'), backgroundColor: AppColors.error),
        );
      }
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  Future<void> _escalate() async {
    final ctrl = TextEditingController();
    final reason = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(VidyalayaLocalizations.of(ctx).escalateToPrincipal),
        content: TextField(
          controller: ctrl,
          maxLines: 3,
          decoration: const InputDecoration(
            labelText: 'Reason for escalation',
            border: OutlineInputBorder(),
          ),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Cancel')),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, ctrl.text.trim()),
            child: const Text('Escalate'),
          ),
        ],
      ),
    );
    ctrl.dispose();
    if (reason == null || reason.isEmpty) return;

    try {
      await ref.read(apiClientProvider).escalateConcern(widget.concernId, reason);
      await _loadDetail();
      ref.read(concernsProvider.notifier).load();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Escalation failed: $e'), backgroundColor: AppColors.error),
        );
      }
    }
  }

  Future<void> _scheduleCallback() async {
    final now = DateTime.now();
    final pickedDate = await showDatePicker(
      context: context,
      initialDate: now.add(const Duration(days: 1)),
      firstDate: now,
      lastDate: now.add(const Duration(days: 30)),
    );
    if (pickedDate == null || !mounted) return;

    final pickedTime = await showTimePicker(
      context: context,
      initialTime: const TimeOfDay(hour: 11, minute: 0),
    );
    if (pickedTime == null || !mounted) return;

    final scheduledAt = DateTime(
      pickedDate.year,
      pickedDate.month,
      pickedDate.day,
      pickedTime.hour,
      pickedTime.minute,
    );

    try {
      await ref.read(apiClientProvider).scheduleConcernCallback(widget.concernId, {
        'scheduledAt': scheduledAt.toUtc().toIso8601String(),
        'callbackMode': _detail?.callbackMode ?? 'PhoneCall',
      });
      await _loadDetail();
      ref.read(concernsProvider.notifier).load();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to schedule callback: $e'), backgroundColor: AppColors.error),
        );
      }
    }
  }

  Future<void> _updateStatus(String nextStatus) async {
    try {
      await ref.read(apiClientProvider).updateConcernStatus(widget.concernId, nextStatus);
      await _loadDetail();
      ref.read(concernsProvider.notifier).load();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Status update failed: $e'), backgroundColor: AppColors.error),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final auth = ref.watch(authProvider);
    final isParent = auth.isParent;
    final d = _detail;

    return Scaffold(
      appBar: AppBar(
        title: Text(d?.ticketNumber ?? l10n.concernsTitle),
        actions: [
          IconButton(onPressed: _loadDetail, icon: const Icon(Icons.refresh)),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null || d == null
              ? Center(child: Text(_error ?? 'Concern not found'))
              : Column(
                  children: [
                    Expanded(
                      child: ListView(
                        padding: const EdgeInsets.all(16),
                        children: [
                          Card(
                            child: Padding(
                              padding: const EdgeInsets.all(16),
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Wrap(
                                    spacing: 8,
                                    runSpacing: 6,
                                    children: [
                                      Chip(label: Text(d.status)),
                                      Chip(label: Text(d.category)),
                                      Chip(label: Text('To: ${d.recipientType}')),
                                      if (d.isAnonymous) const Chip(label: Text('Anonymous')),
                                      if (d.isEscalated)
                                        Chip(
                                          label: const Text('Escalated'),
                                          backgroundColor: AppColors.error.withValues(alpha: 0.14),
                                        ),
                                    ],
                                  ),
                                  const SizedBox(height: 10),
                                  Text(d.subject, style: AppTypography.titleLarge),
                                  const SizedBox(height: 8),
                                  Text(d.description, style: AppTypography.bodyMedium),
                                  const SizedBox(height: 12),
                                  if (!isParent)
                                    Text('From: ${d.parentDisplayName}', style: AppTypography.bodySmall),
                                  if (d.studentName != null)
                                    Text('Student: ${d.studentName}', style: AppTypography.bodySmall),
                                  if (d.callbackRequested) ...[
                                    const Divider(height: 20),
                                    Row(
                                      children: [
                                        const Icon(Icons.phone_callback, size: 18, color: AppColors.primary),
                                        const SizedBox(width: 8),
                                        Expanded(
                                          child: Text(
                                            d.callbackScheduledAt != null
                                                ? '${d.callbackMode ?? 'PhoneCall'} scheduled: ${d.callbackScheduledAt!.toLocal()}'
                                                : 'Requested ${d.callbackMode ?? 'PhoneCall'} (${d.preferredCallbackSlot ?? 'Anytime'})',
                                            style: AppTypography.bodyMedium.copyWith(color: AppColors.primary),
                                          ),
                                        ),
                                      ],
                                    ),
                                  ],
                                ],
                              ),
                            ),
                          ),
                          const SizedBox(height: 12),
                          Wrap(
                            spacing: 8,
                            runSpacing: 8,
                            children: [
                              if (!isParent && d.status != 'Resolved' && d.status != 'Closed') ...[
                                OutlinedButton.icon(
                                  onPressed: _escalate,
                                  icon: const Icon(Icons.upgrade),
                                  label: Text(l10n.escalateToPrincipal),
                                ),
                                OutlinedButton.icon(
                                  onPressed: _scheduleCallback,
                                  icon: const Icon(Icons.event),
                                  label: Text(l10n.scheduleCallback),
                                ),
                                FilledButton.icon(
                                  onPressed: () => _updateStatus('Resolved'),
                                  icon: const Icon(Icons.check_circle_outline),
                                  label: Text(l10n.markResolved),
                                ),
                              ],
                              if (isParent && d.canParentEscalate)
                                OutlinedButton.icon(
                                  onPressed: _escalate,
                                  icon: const Icon(Icons.priority_high),
                                  label: Text(l10n.escalateToPrincipal),
                                ),
                              if (isParent && d.status == 'Resolved') ...[
                                FilledButton.icon(
                                  onPressed: () => _updateStatus('Closed'),
                                  icon: const Icon(Icons.done_all),
                                  label: Text(l10n.confirmAndClose),
                                ),
                                if (d.canParentReopen)
                                  OutlinedButton.icon(
                                    onPressed: () => _updateStatus('Reopen'),
                                    icon: const Icon(Icons.refresh),
                                    label: Text(l10n.reopenConcern),
                                  ),
                              ],
                            ],
                          ),
                          const SizedBox(height: 16),
                          Text('Timeline', style: AppTypography.titleMedium),
                          const SizedBox(height: 8),
                          for (final msg in d.messages)
                            Container(
                              margin: const EdgeInsets.only(bottom: 10),
                              padding: const EdgeInsets.all(12),
                              decoration: BoxDecoration(
                                color: msg.isSystemEvent
                                    ? AppColors.divider
                                    : msg.isInternalNote
                                        ? AppColors.warning.withValues(alpha: 0.12)
                                        : Theme.of(context).colorScheme.surfaceContainerLow,
                                borderRadius: BorderRadius.circular(10),
                              ),
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Row(
                                    children: [
                                      Text(
                                        msg.isInternalNote
                                            ? '${msg.senderDisplayName} (Internal Note)'
                                            : msg.senderDisplayName,
                                        style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w700),
                                      ),
                                      const Spacer(),
                                      Text(
                                        '${msg.createdAt.toLocal().hour.toString().padLeft(2, '0')}:${msg.createdAt.toLocal().minute.toString().padLeft(2, '0')}',
                                        style: AppTypography.bodySmall,
                                      ),
                                    ],
                                  ),
                                  const SizedBox(height: 4),
                                  Text(msg.body, style: AppTypography.bodyMedium),
                                ],
                              ),
                            ),
                        ],
                      ),
                    ),
                    if (d.status != 'Closed')
                      Container(
                        padding: const EdgeInsets.fromLTRB(16, 8, 16, 16),
                        decoration: BoxDecoration(
                          color: Theme.of(context).colorScheme.surface,
                          border: Border(top: BorderSide(color: Theme.of(context).dividerColor)),
                        ),
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            if (!isParent)
                              CheckboxListTile(
                                dense: true,
                                contentPadding: EdgeInsets.zero,
                                value: _isInternalNote,
                                onChanged: (v) => setState(() => _isInternalNote = v ?? false),
                                title: Text(l10n.internalNoteLabel, style: AppTypography.bodySmall),
                              ),
                            Row(
                              children: [
                                Expanded(
                                  child: TextField(
                                    controller: _replyCtrl,
                                    minLines: 1,
                                    maxLines: 3,
                                    decoration: const InputDecoration(
                                      hintText: 'Write a reply...',
                                      border: OutlineInputBorder(),
                                      isDense: true,
                                    ),
                                  ),
                                ),
                                const SizedBox(width: 8),
                                FilledButton(
                                  onPressed: _sending ? null : _sendReply,
                                  child: _sending
                                      ? const SizedBox(
                                          width: 16,
                                          height: 16,
                                          child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                                        )
                                      : const Icon(Icons.send),
                                ),
                              ],
                            ),
                          ],
                        ),
                      ),
                  ],
                ),
    );
  }
}
