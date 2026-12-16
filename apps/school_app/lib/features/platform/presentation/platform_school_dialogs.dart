import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../../core/errors/error_presenter.dart';

const kPaymentModes = [
  'None',
  'UPI',
  'BankTransfer',
  'Cash',
  'Cheque',
  'Card',
  'Online',
  'Trial',
];

const kPaymentStatuses = [
  'Paid',
  'Pending',
  'Overdue',
  'Trial',
  'Waived',
];

const kSubscriptionPlans = [
  'Standard',
  'Starter',
  'Enterprise',
  'Custom',
];

const kBillingCycles = [
  'Annual',
  'Quarterly',
  'Monthly',
  'Custom',
];

String formatShortDate(dynamic raw) {
  if (raw == null) return '—';
  final s = raw.toString();
  if (s.length >= 10) return s.substring(0, 10);
  return s.isEmpty ? '—' : s;
}

String formatTimestamp(dynamic raw) {
  if (raw == null) return 'Never';
  final dt = DateTime.tryParse(raw.toString())?.toLocal();
  if (dt == null) return raw.toString();
  final y = dt.year.toString().padLeft(4, '0');
  final m = dt.month.toString().padLeft(2, '0');
  final d = dt.day.toString().padLeft(2, '0');
  final hh = dt.hour.toString().padLeft(2, '0');
  final mm = dt.minute.toString().padLeft(2, '0');
  return '$y-$m-$d $hh:$mm';
}

Future<bool> showSchoolBillingDialog({
  required BuildContext context,
  required VidyalayaApiClient api,
  required Map<String, dynamic> school,
}) async {
  final id = (school['schoolId'] ?? school['id'] ?? '').toString();
  final name = (school['schoolName'] ?? school['name'] ?? 'School').toString();
  if (id.isEmpty) return false;

  final result = await showDialog<bool>(
    context: context,
    builder: (ctx) => _SchoolBillingDialog(
      api: api,
      schoolId: id,
      schoolName: name,
      school: school,
    ),
  );
  return result == true;
}

class _SchoolBillingDialog extends StatefulWidget {
  final VidyalayaApiClient api;
  final String schoolId;
  final String schoolName;
  final Map<String, dynamic> school;

  const _SchoolBillingDialog({
    required this.api,
    required this.schoolId,
    required this.schoolName,
    required this.school,
  });

  @override
  State<_SchoolBillingDialog> createState() => _SchoolBillingDialogState();
}

class _SchoolBillingDialogState extends State<_SchoolBillingDialog>
    with SingleTickerProviderStateMixin {
  late final TabController _tabCtrl;

  // Edit Billing state
  late String _paymentMode;
  late String _paymentStatus;
  late String _plan;
  late String _cycle;
  late final TextEditingController _amountCtrl;
  late final TextEditingController _lastPaidCtrl;
  late final TextEditingController _nextDueCtrl;
  late final TextEditingController _refCtrl;
  late final TextEditingController _notesCtrl;

  // Record Payment state
  late final TextEditingController _payAmountCtrl;
  late String _payMode;
  late final TextEditingController _paidOnCtrl;
  late final TextEditingController _periodCtrl;
  late final TextEditingController _payRefCtrl;
  late final TextEditingController _payNotesCtrl;
  late final TextEditingController _payNextDueCtrl;

  bool _saving = false;
  bool _loadingHistory = true;
  List<Map<String, dynamic>> _payments = [];
  bool _changed = false;

  @override
  void initState() {
    super.initState();
    _tabCtrl = TabController(length: 2, vsync: this);

    final s = widget.school;
    _paymentMode = _pickValid(s['paymentMode']?.toString(), kPaymentModes, 'None');
    _paymentStatus = _pickValid(s['paymentStatus']?.toString(), kPaymentStatuses, 'Pending');
    _plan = _pickValid(s['subscriptionPlan']?.toString(), kSubscriptionPlans, 'Standard');
    _cycle = _pickValid(s['billingCycle']?.toString(), kBillingCycles, 'Annual');

    final amt = (s['subscriptionAmount'] ?? 0).toString();
    _amountCtrl = TextEditingController(text: amt);
    _lastPaidCtrl = TextEditingController(text: _dateOrEmpty(s['lastPaymentDate']));
    _nextDueCtrl = TextEditingController(text: _dateOrEmpty(s['nextDueDate']));
    _refCtrl = TextEditingController(text: (s['paymentReference'] ?? '').toString());
    _notesCtrl = TextEditingController(text: (s['billingNotes'] ?? '').toString());

    final todayStr = DateTime.now().toIso8601String().substring(0, 10);
    _payAmountCtrl = TextEditingController(text: amt == '0' ? '' : amt);
    _payMode = _paymentMode == 'None' ? 'UPI' : _paymentMode;
    _paidOnCtrl = TextEditingController(text: todayStr);
    _periodCtrl = TextEditingController();
    _payRefCtrl = TextEditingController();
    _payNotesCtrl = TextEditingController();
    _payNextDueCtrl = TextEditingController(text: _dateOrEmpty(s['nextDueDate']));

    _loadHistory();
  }

  String _pickValid(String? val, List<String> allowed, String fallback) {
    if (val == null || val.isEmpty) return fallback;
    return allowed.firstWhere(
      (e) => e.toLowerCase() == val.toLowerCase(),
      orElse: () => fallback,
    );
  }

  String _dateOrEmpty(dynamic raw) {
    if (raw == null) return '';
    final str = raw.toString();
    return str.length >= 10 ? str.substring(0, 10) : str;
  }

  @override
  void dispose() {
    _tabCtrl.dispose();
    _amountCtrl.dispose();
    _lastPaidCtrl.dispose();
    _nextDueCtrl.dispose();
    _refCtrl.dispose();
    _notesCtrl.dispose();
    _payAmountCtrl.dispose();
    _paidOnCtrl.dispose();
    _periodCtrl.dispose();
    _payRefCtrl.dispose();
    _payNotesCtrl.dispose();
    _payNextDueCtrl.dispose();
    super.dispose();
  }

  Future<void> _loadHistory() async {
    setState(() => _loadingHistory = true);
    try {
      final list = await widget.api.getPlatformSchoolPayments(widget.schoolId);
      if (!mounted) return;
      setState(() {
        _payments = list.cast<Map<String, dynamic>>();
        _loadingHistory = false;
      });
    } catch (_) {
      if (!mounted) return;
      setState(() => _loadingHistory = false);
    }
  }

  Future<void> _pickDate(TextEditingController ctrl) async {
    final initial = DateTime.tryParse(ctrl.text.trim()) ?? DateTime.now();
    final picked = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: DateTime(2020),
      lastDate: DateTime(2035),
    );
    if (picked != null && mounted) {
      ctrl.text = picked.toIso8601String().substring(0, 10);
    }
  }

  Future<void> _saveBillingSettings() async {
    final amount = double.tryParse(_amountCtrl.text.trim()) ?? 0;
    if (amount < 0) return;

    setState(() => _saving = true);
    try {
      await widget.api.updatePlatformSchoolBilling(
        widget.schoolId,
        paymentMode: _paymentMode,
        paymentStatus: _paymentStatus,
        subscriptionPlan: _plan,
        billingCycle: _cycle,
        subscriptionAmount: amount,
        lastPaymentDate: _lastPaidCtrl.text.trim(),
        nextDueDate: _nextDueCtrl.text.trim(),
        paymentReference: _refCtrl.text.trim(),
        billingNotes: _notesCtrl.text.trim(),
      );
      if (!mounted) return;
      Navigator.pop(context, true);
    } catch (e) {
      if (mounted) {
        setState(() => _saving = false);
        ErrorPresenter.showSnackBar(context, e, fallback: 'Unable to update billing.');
      }
    }
  }

  Future<void> _recordPayment() async {
    final amount = double.tryParse(_payAmountCtrl.text.trim());
    if (amount == null || amount < 0) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Enter a valid non-negative payment amount.')),
      );
      return;
    }
    final paidOn = _paidOnCtrl.text.trim();
    if (paidOn.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Paid On date is required.')),
      );
      return;
    }

    setState(() => _saving = true);
    try {
      await widget.api.recordPlatformSchoolPayment(
        widget.schoolId,
        amount: amount,
        paymentMode: _payMode,
        paymentStatus: 'Paid',
        paidOn: paidOn,
        periodLabel: _periodCtrl.text.trim(),
        referenceNumber: _payRefCtrl.text.trim(),
        notes: _payNotesCtrl.text.trim(),
        nextDueDate: _payNextDueCtrl.text.trim(),
      );
      _changed = true;
      _periodCtrl.clear();
      _payRefCtrl.clear();
      _payNotesCtrl.clear();
      await _loadHistory();
      if (!mounted) return;
      setState(() => _saving = false);
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Payment recorded and school marked Paid.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (mounted) {
        setState(() => _saving = false);
        ErrorPresenter.showSnackBar(context, e, fallback: 'Unable to record payment.');
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Text('Billing & Payments — ${widget.schoolName}'),
      content: SizedBox(
        width: 600,
        height: 470,
        child: Column(
          children: [
            TabBar(
              controller: _tabCtrl,
              tabs: const [
                Tab(text: 'Billing Settings'),
                Tab(text: 'Record & History'),
              ],
            ),
            const SizedBox(height: 12),
            Expanded(
              child: TabBarView(
                controller: _tabCtrl,
                children: [
                  SingleChildScrollView(
                    child: Column(
                      children: [
                        Row(
                          children: [
                            Expanded(
                              child: DropdownButtonFormField<String>(
                                value: _paymentStatus,
                                decoration: const InputDecoration(
                                  labelText: 'Payment Status',
                                  border: OutlineInputBorder(),
                                  isDense: true,
                                ),
                                items: kPaymentStatuses
                                    .map((e) => DropdownMenuItem(value: e, child: Text(e)))
                                    .toList(),
                                onChanged: (v) => setState(() => _paymentStatus = v ?? 'Pending'),
                              ),
                            ),
                            const SizedBox(width: 12),
                            Expanded(
                              child: DropdownButtonFormField<String>(
                                value: _paymentMode,
                                decoration: const InputDecoration(
                                  labelText: 'Payment Mode',
                                  border: OutlineInputBorder(),
                                  isDense: true,
                                ),
                                items: kPaymentModes
                                    .map((e) => DropdownMenuItem(value: e, child: Text(e)))
                                    .toList(),
                                onChanged: (v) => setState(() => _paymentMode = v ?? 'None'),
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 12),
                        Row(
                          children: [
                            Expanded(
                              child: DropdownButtonFormField<String>(
                                value: _plan,
                                decoration: const InputDecoration(
                                  labelText: 'Subscription Plan',
                                  border: OutlineInputBorder(),
                                  isDense: true,
                                ),
                                items: kSubscriptionPlans
                                    .map((e) => DropdownMenuItem(value: e, child: Text(e)))
                                    .toList(),
                                onChanged: (v) => setState(() => _plan = v ?? 'Standard'),
                              ),
                            ),
                            const SizedBox(width: 12),
                            Expanded(
                              child: DropdownButtonFormField<String>(
                                value: _cycle,
                                decoration: const InputDecoration(
                                  labelText: 'Billing Cycle',
                                  border: OutlineInputBorder(),
                                  isDense: true,
                                ),
                                items: kBillingCycles
                                    .map((e) => DropdownMenuItem(value: e, child: Text(e)))
                                    .toList(),
                                onChanged: (v) => setState(() => _cycle = v ?? 'Annual'),
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 12),
                        TextField(
                          controller: _amountCtrl,
                          keyboardType: const TextInputType.numberWithOptions(decimal: true),
                          decoration: const InputDecoration(
                            labelText: 'Subscription Amount (INR)',
                            border: OutlineInputBorder(),
                            isDense: true,
                            prefixText: '₹ ',
                          ),
                        ),
                        const SizedBox(height: 12),
                        Row(
                          children: [
                            Expanded(
                              child: TextField(
                                controller: _lastPaidCtrl,
                                readOnly: true,
                                onTap: () => _pickDate(_lastPaidCtrl),
                                decoration: const InputDecoration(
                                  labelText: 'Last Payment Date',
                                  border: OutlineInputBorder(),
                                  isDense: true,
                                  suffixIcon: Icon(Icons.calendar_today, size: 18),
                                ),
                              ),
                            ),
                            const SizedBox(width: 12),
                            Expanded(
                              child: TextField(
                                controller: _nextDueCtrl,
                                readOnly: true,
                                onTap: () => _pickDate(_nextDueCtrl),
                                decoration: const InputDecoration(
                                  labelText: 'Next Due Date',
                                  border: OutlineInputBorder(),
                                  isDense: true,
                                  suffixIcon: Icon(Icons.calendar_today, size: 18),
                                ),
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 12),
                        TextField(
                          controller: _refCtrl,
                          decoration: const InputDecoration(
                            labelText: 'Payment Reference / UTR / Cheque No.',
                            border: OutlineInputBorder(),
                            isDense: true,
                          ),
                        ),
                        const SizedBox(height: 12),
                        TextField(
                          controller: _notesCtrl,
                          maxLines: 2,
                          decoration: const InputDecoration(
                            labelText: 'Billing Notes',
                            border: OutlineInputBorder(),
                            isDense: true,
                          ),
                        ),
                      ],
                    ),
                  ),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Expanded(
                            child: TextField(
                              controller: _payAmountCtrl,
                              keyboardType: const TextInputType.numberWithOptions(decimal: true),
                              decoration: const InputDecoration(
                                labelText: 'Amount (INR) *',
                                border: OutlineInputBorder(),
                                isDense: true,
                                prefixText: '₹ ',
                              ),
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: DropdownButtonFormField<String>(
                              value: _payMode,
                              decoration: const InputDecoration(
                                labelText: 'Mode *',
                                border: OutlineInputBorder(),
                                isDense: true,
                              ),
                              items: kPaymentModes
                                  .where((m) => m != 'None')
                                  .map((e) => DropdownMenuItem(value: e, child: Text(e)))
                                  .toList(),
                              onChanged: (v) => setState(() => _payMode = v ?? 'UPI'),
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: TextField(
                              controller: _paidOnCtrl,
                              readOnly: true,
                              onTap: () => _pickDate(_paidOnCtrl),
                              decoration: const InputDecoration(
                                labelText: 'Paid On *',
                                border: OutlineInputBorder(),
                                isDense: true,
                              ),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 8),
                      Row(
                        children: [
                          Expanded(
                            child: TextField(
                              controller: _periodCtrl,
                              decoration: const InputDecoration(
                                labelText: 'Period (e.g. AY 2026-27)',
                                border: OutlineInputBorder(),
                                isDense: true,
                              ),
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: TextField(
                              controller: _payRefCtrl,
                              decoration: const InputDecoration(
                                labelText: 'UTR / Ref No.',
                                border: OutlineInputBorder(),
                                isDense: true,
                              ),
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: TextField(
                              controller: _payNextDueCtrl,
                              readOnly: true,
                              onTap: () => _pickDate(_payNextDueCtrl),
                              decoration: const InputDecoration(
                                labelText: 'Next Due Date',
                                border: OutlineInputBorder(),
                                isDense: true,
                              ),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 8),
                      Row(
                        children: [
                          Expanded(
                            child: TextField(
                              controller: _payNotesCtrl,
                              decoration: const InputDecoration(
                                labelText: 'Notes',
                                border: OutlineInputBorder(),
                                isDense: true,
                              ),
                            ),
                          ),
                          const SizedBox(width: 10),
                          FilledButton.icon(
                            onPressed: _saving ? null : _recordPayment,
                            icon: const Icon(Icons.add_card, size: 18),
                            label: const Text('Record Payment'),
                          ),
                        ],
                      ),
                      const SizedBox(height: 12),
                      const Text('Payment History', style: AppTypography.titleSmall),
                      const SizedBox(height: 6),
                      Expanded(
                        child: _loadingHistory
                            ? const Center(child: AppLoader.inline(size: 24))
                            : _payments.isEmpty
                                ? Center(
                                    child: Text(
                                      'No payments recorded yet.',
                                      style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                                    ),
                                  )
                                : ListView.separated(
                                    itemCount: _payments.length,
                                    separatorBuilder: (_, __) => const Divider(height: 1),
                                    itemBuilder: (_, i) {
                                      final p = _payments[i];
                                      return ListTile(
                                        dense: true,
                                        contentPadding: EdgeInsets.zero,
                                        leading: const Icon(Icons.receipt_long, color: AppColors.success),
                                        title: Text(
                                          '₹${p['amount']}  •  ${p['paymentMode']} (${p['paymentStatus']})',
                                          style: AppTypography.bodyMedium,
                                        ),
                                        subtitle: Text(
                                          'Paid ${formatShortDate(p['paidOn'])}'
                                          '${p['periodLabel'] != null ? '  •  ${p['periodLabel']}' : ''}'
                                          '${p['referenceNumber'] != null ? '  •  Ref: ${p['referenceNumber']}' : ''}',
                                          style: AppTypography.bodySmall,
                                        ),
                                      );
                                    },
                                  ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context, _changed),
          child: const Text('Close'),
        ),
        FilledButton(
          onPressed: _saving ? null : _saveBillingSettings,
          child: const Text('Save Billing'),
        ),
      ],
    );
  }
}

Future<void> showSchoolDetailsDialog({
  required BuildContext context,
  required VidyalayaApiClient api,
  required Map<String, dynamic> school,
}) async {
  final id = (school['schoolId'] ?? school['id'] ?? '').toString();
  final name = (school['schoolName'] ?? school['name'] ?? 'School').toString();
  if (id.isEmpty) return;

  await showDialog<void>(
    context: context,
    builder: (ctx) => _SchoolDetailsDialog(api: api, schoolId: id, schoolName: name, school: school),
  );
}

class _SchoolDetailsDialog extends StatefulWidget {
  final VidyalayaApiClient api;
  final String schoolId;
  final String schoolName;
  final Map<String, dynamic> school;

  const _SchoolDetailsDialog({
    required this.api,
    required this.schoolId,
    required this.schoolName,
    required this.school,
  });

  @override
  State<_SchoolDetailsDialog> createState() => _SchoolDetailsDialogState();
}

class _SchoolDetailsDialogState extends State<_SchoolDetailsDialog> {
  bool _loading = true;
  List<Map<String, dynamic>> _logins = [];

  @override
  void initState() {
    super.initState();
    _loadLogins();
  }

  Future<void> _loadLogins() async {
    try {
      final list = await widget.api.getPlatformLogins(schoolId: widget.schoolId, pageSize: 25);
      if (!mounted) return;
      setState(() {
        _logins = list.cast<Map<String, dynamic>>();
        _loading = false;
      });
    } catch (_) {
      if (!mounted) return;
      setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final s = widget.school;
    final suspensionReason = s['suspensionReason']?.toString();

    return AlertDialog(
      title: Text('${widget.schoolName} (${s['code'] ?? ''})'),
      content: SizedBox(
        width: 580,
        height: 440,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Wrap(
              spacing: 16,
              runSpacing: 8,
              children: [
                Text('Email: ${s['contactEmail'] ?? '—'}', style: AppTypography.bodySmall),
                Text('Mobile: ${s['contactMobile'] ?? '—'}', style: AppTypography.bodySmall),
                Text('Board: ${s['board'] ?? '—'}', style: AppTypography.bodySmall),
                Text('Plan: ${s['subscriptionPlan'] ?? 'Standard'} (${s['billingCycle'] ?? 'Annual'})',
                    style: AppTypography.bodySmall),
                Text('Payment: ${s['paymentStatus'] ?? 'Pending'} via ${s['paymentMode'] ?? 'None'}',
                    style: AppTypography.bodySmall),
                Text('Next Due: ${formatShortDate(s['nextDueDate'])}', style: AppTypography.bodySmall),
              ],
            ),
            if (suspensionReason != null && suspensionReason.isNotEmpty) ...[
              const SizedBox(height: 10),
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  color: AppColors.error.withValues(alpha: 0.08),
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(color: AppColors.error.withValues(alpha: 0.3)),
                ),
                child: Text(
                  'Suspended Reason: $suspensionReason',
                  style: AppTypography.bodySmall.copyWith(color: AppColors.error),
                ),
              ),
            ],
            const SizedBox(height: 14),
            const Text('Recent School Logins', style: AppTypography.titleSmall),
            const SizedBox(height: 6),
            Expanded(
              child: _loading
                  ? const Center(child: AppLoader.inline(size: 24))
                  : _logins.isEmpty
                      ? Center(
                          child: Text(
                            'No login events recorded for this school yet.',
                            style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                          ),
                        )
                      : ListView.separated(
                          itemCount: _logins.length,
                          separatorBuilder: (_, __) => const Divider(height: 1),
                          itemBuilder: (_, i) {
                            final l = _logins[i];
                            final action = l['action']?.toString() ?? '';
                            final isSuccess = action.endsWith('SUCCESS');
                            return ListTile(
                              dense: true,
                              contentPadding: EdgeInsets.zero,
                              leading: Icon(
                                isSuccess ? Icons.login : Icons.gpp_bad_outlined,
                                color: isSuccess ? AppColors.success : AppColors.error,
                                size: 20,
                              ),
                              title: Text(
                                '${l['actorLabel'] ?? 'Unknown'} (${l['actorRole'] ?? ''})',
                                style: AppTypography.bodyMedium,
                              ),
                              subtitle: Text(
                                '$action • ${l['platform'] ?? 'Unknown'}'
                                '${l['deviceName'] != null ? ' (${l['deviceName']})' : ''}'
                                ' • ${formatTimestamp(l['timestamp'])}',
                                style: AppTypography.bodySmall,
                              ),
                            );
                          },
                        ),
            ),
          ],
        ),
      ),
      actions: [
        FilledButton(onPressed: () => Navigator.pop(context), child: const Text('Close')),
      ],
    );
  }
}
