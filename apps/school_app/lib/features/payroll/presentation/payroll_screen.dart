import 'dart:typed_data';

import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/utils/file_download_helper.dart';
import '../../../core/widgets/pdf_preview_dialog.dart';
import '../../../core/widgets/profile_avatar.dart';

class PayrollScreen extends ConsumerStatefulWidget {
  const PayrollScreen({super.key});

  @override
  ConsumerState<PayrollScreen> createState() => _PayrollScreenState();
}

class _PayrollScreenState extends ConsumerState<PayrollScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabController;
  bool _loading = true;
  bool _generating = false;
  int _selectedYear = DateTime.now().year;
  int _selectedMonth = DateTime.now().month;

  static const _monthNames = [
    'January',
    'February',
    'March',
    'April',
    'May',
    'June',
    'July',
    'August',
    'September',
    'October',
    'November',
    'December',
  ];

  String _monthName(int month) =>
      (month >= 1 && month <= 12) ? _monthNames[month - 1] : 'Month $month';
  List<dynamic> _runs = [];
  List<dynamic> _structures = [];
  List<dynamic> _staffList = [];
  Map<String, dynamic>? _selectedRunDetail;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
    _loadData();
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  Future<void> _loadData() async {
    setState(() => _loading = true);
    final api = ref.read(apiClientProvider);
    try {
      final results = await Future.wait([
        api.getPayrollRuns(),
        api.getSalaryStructures(),
        api.getStaffList(),
      ]);
      if (!mounted) return;
      setState(() {
        _runs = results[0];
        _structures = results[1];
        _staffList = results[2];
      });
      if (_runs.isNotEmpty && _selectedRunDetail == null) {
        final firstId = (_runs.first as Map<String, dynamic>)['id'].toString();
        await _loadRunDetail(firstId);
      }
    } catch (e) {
      if (mounted) {
        ErrorPresenter.showSnackBar(context, e, onRetry: _loadData);
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _loadRunDetail(String runId) async {
    try {
      final detail = await ref.read(apiClientProvider).getPayrollRunDetail(runId);
      if (mounted) setState(() => _selectedRunDetail = detail);
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _generateSelectedMonth() async {
    if (_generating) return;
    setState(() => _generating = true);
    try {
      final detail = await ref.read(apiClientProvider).generatePayrollRun(_selectedYear, _selectedMonth);
      if (!mounted) return;
      setState(() => _selectedRunDetail = detail);
      final count = (detail['lineItems'] as List<dynamic>?)?.length ?? 0;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Generated draft payroll for ${_monthName(_selectedMonth)} $_selectedYear ($count staff included).'),
          backgroundColor: AppColors.success,
        ),
      );
      await _loadData();
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    } finally {
      if (mounted) setState(() => _generating = false);
    }
  }

  Future<void> _showAdjustmentDialog(String runId, Map<String, dynamic> item) async {
    final existingAdj = (item['manualAdjustment'] as num?)?.toDouble() ?? 0.0;
    var isDeduction = existingAdj <= 0;
    final amountCtrl = TextEditingController(
      text: existingAdj == 0 ? '' : existingAdj.abs().toStringAsFixed(0),
    );
    final reasonCtrl = TextEditingController(
      text: item['adjustmentReason']?.toString() ?? (isDeduction ? 'Salary advance recovery' : ''),
    );
    final l10n = VidyalayaLocalizations.of(context);
    final formKey = GlobalKey<FormState>();
    var submitted = false;

    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlg) => AlertDialog(
          title: Text('Advance / Adjustment: ${item['staffName']}'),
          content: SizedBox(
            width: 400,
            child: Form(
              key: formKey,
              autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  SegmentedButton<bool>(
                    segments: const [
                      ButtonSegment<bool>(
                        value: true,
                        icon: Icon(Icons.remove_circle_outline, size: 16),
                        label: Text('Advance / Deduction (-)'),
                      ),
                      ButtonSegment<bool>(
                        value: false,
                        icon: Icon(Icons.add_circle_outline, size: 16),
                        label: Text('Bonus / Addition (+)'),
                      ),
                    ],
                    selected: {isDeduction},
                    onSelectionChanged: (sel) {
                      setDlg(() {
                        isDeduction = sel.first;
                        if (reasonCtrl.text.trim().isEmpty ||
                            reasonCtrl.text == 'Salary advance recovery' ||
                            reasonCtrl.text == 'Bonus / reimbursement') {
                          reasonCtrl.text = isDeduction ? 'Salary advance recovery' : 'Bonus / reimbursement';
                        }
                      });
                    },
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: amountCtrl,
                    keyboardType: const TextInputType.numberWithOptions(decimal: true),
                    inputFormatters: AppInputFormatters.decimal(),
                    decoration: const InputDecoration(
                      labelText: 'Amount (₹) *',
                      prefixIcon: Icon(Icons.currency_rupee),
                    ),
                    validator: AppValidators.positiveNumber(l10n),
                  ),
                  const SizedBox(height: 10),
                  TextFormField(
                    controller: reasonCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Reason / Note *',
                      hintText: 'e.g. Salary advance recovery (Oct)',
                    ),
                    validator: AppValidators.required(l10n),
                  ),
                ],
              ),
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (!formKey.currentState!.validate()) {
                  setDlg(() => submitted = true);
                  return;
                }
                Navigator.pop(ctx, true);
              },
              child: const Text('Apply'),
            ),
          ],
        ),
      ),
    );

    if (confirmed != true) return;
    final rawAmount = double.parse(amountCtrl.text.trim());
    final signedAmount = isDeduction ? -rawAmount : rawAmount;

    try {
      await ref.read(apiClientProvider).adjustPayrollLineItem(
            runId,
            item['id'].toString(),
            adjustment: signedAmount,
            reason: reasonCtrl.text.trim(),
          );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Payroll adjustment applied.'), backgroundColor: AppColors.success),
      );
      await _loadRunDetail(runId);
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _downloadCsv(String runId, int month, int year) async {
    try {
      final bytes = Uint8List.fromList(await ref.read(apiClientProvider).downloadPayrollCsvBytes(runId));
      if (bytes.isEmpty || !mounted) return;
      final saved = await saveDownloadedBytes('payroll-$year-${month.toString().padLeft(2, '0')}.csv', bytes);
      if (!mounted || saved == null) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Payroll CSV exported.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _downloadPayslip(String runId, String staffId, String employeeCode) async {
    final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
    try {
      final bytes = Uint8List.fromList(
        await ref.read(apiClientProvider).downloadStaffPayslipPdfBytes(runId, staffId, lang: lang),
      );
      if (bytes.isEmpty || !mounted) return;
      final safeCode = employeeCode.replaceAll(RegExp(r'[^a-zA-Z0-9._-]'), '_');
      final saved = await saveDownloadedBytes('payslip-$safeCode.pdf', bytes);
      if (!mounted || saved == null) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Saved payslip for $employeeCode'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _finalizeRun(String runId) async {
    try {
      await ref.read(apiClientProvider).finalizePayrollRun(runId);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Payroll finalized and locked.'), backgroundColor: AppColors.success),
      );
      await _loadRunDetail(runId);
      await _loadData();
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _showConfigureSalaryDialog({Map<String, dynamic>? existing}) async {
    String? selectedStaffId = existing?['staffId']?.toString();
    if (selectedStaffId == null && _staffList.isNotEmpty) {
      selectedStaffId = (_staffList.first as Map<String, dynamic>)['id']?.toString();
    }

    final basicCtrl = TextEditingController(text: (existing?['basicSalary'] ?? 20000).toString());
    final hraCtrl = TextEditingController(text: (existing?['hraAmount'] ?? 5000).toString());
    final otherAllowCtrl = TextEditingController(text: (existing?['otherAllowances'] ?? 0).toString());
    final pfCtrl = TextEditingController(text: (existing?['pfDeduction'] ?? 0).toString());
    final ptCtrl = TextEditingController(text: (existing?['professionalTax'] ?? 0).toString());
    final tdsCtrl = TextEditingController(text: (existing?['tdsDeduction'] ?? 0).toString());
    final otherDedCtrl = TextEditingController(text: (existing?['otherDeductions'] ?? 0).toString());
    final bankCtrl = TextEditingController(text: existing?['bankAccountLast4']?.toString() ?? '');
    final ifscCtrl = TextEditingController(text: existing?['ifscCode']?.toString() ?? '');

    final l10n = VidyalayaLocalizations.of(context);
    final salaryFormKey = GlobalKey<FormState>();
    var salarySubmitted = false;
    final saved = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlg) => AlertDialog(
          title: Text(existing == null ? 'Configure Staff Salary' : 'Edit Salary: ${existing['staffName']}'),
          content: SizedBox(
            width: 420,
            child: SingleChildScrollView(
              child: Form(
                key: salaryFormKey,
                autovalidateMode:
                    salarySubmitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    if (existing == null)
                      DropdownButtonFormField<String>(
                        initialValue: selectedStaffId,
                        isExpanded: true,
                        validator: AppValidators.requiredSelection<String>(l10n),
                        decoration: const InputDecoration(labelText: 'Staff Member *'),
                        items: _staffList.map((s) {
                          final m = s as Map<String, dynamic>;
                          return DropdownMenuItem<String>(
                            value: m['id'].toString(),
                            child: Text(
                              '${m['fullName']} (${m['employeeCode']} • ${m['role']})',
                              overflow: TextOverflow.ellipsis,
                            ),
                          );
                        }).toList(),
                        onChanged: (v) => setDlg(() => selectedStaffId = v),
                      ),
                    const SizedBox(height: 8),
                    TextFormField(
                      controller: basicCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      validator: AppValidators.positiveNumber(l10n),
                      decoration: const InputDecoration(labelText: 'Basic Salary (₹) *'),
                    ),
                    TextFormField(
                      controller: hraCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      validator: AppValidators.nonNegativeNumber(l10n),
                      decoration: const InputDecoration(labelText: 'HRA (₹) *'),
                    ),
                    TextFormField(
                      controller: otherAllowCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      validator: AppValidators.nonNegativeNumber(l10n),
                      decoration: const InputDecoration(labelText: 'Other Allowances (₹) *'),
                    ),
                    const Divider(height: 20),
                    TextFormField(
                      controller: pfCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      validator: AppValidators.nonNegativeNumber(l10n),
                      decoration: const InputDecoration(labelText: 'PF Deduction (₹) *'),
                    ),
                    TextFormField(
                      controller: ptCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      validator: AppValidators.nonNegativeNumber(l10n),
                      decoration: const InputDecoration(labelText: 'Professional Tax (₹) *'),
                    ),
                    TextFormField(
                      controller: tdsCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      validator: AppValidators.nonNegativeNumber(l10n),
                      decoration: const InputDecoration(labelText: 'TDS (₹) *'),
                    ),
                    TextFormField(
                      controller: otherDedCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      validator: AppValidators.nonNegativeNumber(l10n),
                      decoration: const InputDecoration(labelText: 'Other Deductions (₹) *'),
                    ),
                    const Divider(height: 20),
                    TextFormField(
                      controller: bankCtrl,
                      inputFormatters: AppInputFormatters.digitsOnly(maxLength: 4),
                      validator: (v) {
                        final t = v?.trim() ?? '';
                        if (t.isEmpty) return null;
                        return t.length == 4 ? null : l10n.valMinLength(4);
                      },
                      decoration: const InputDecoration(labelText: 'Bank Account Last 4 (optional)'),
                    ),
                    TextFormField(
                      controller: ifscCtrl,
                      inputFormatters: AppInputFormatters.code,
                      decoration: const InputDecoration(labelText: 'IFSC Code (optional)'),
                    ),
                  ],
                ),
              ),
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            ElevatedButton(
              onPressed: () {
                if (!(salaryFormKey.currentState?.validate() ?? false)) {
                  setDlg(() => salarySubmitted = true);
                  return;
                }
                Navigator.pop(ctx, true);
              },
              child: const Text('Save'),
            ),
          ],
        ),
      ),
    );

    if (saved != true || selectedStaffId == null) return;

    final now = DateTime.now();
    final effectiveFrom =
        '${now.year.toString().padLeft(4, '0')}-${now.month.toString().padLeft(2, '0')}-${now.day.toString().padLeft(2, '0')}';

    try {
      await ref.read(apiClientProvider).upsertSalaryStructure({
        'staffId': selectedStaffId,
        'effectiveFrom': effectiveFrom,
        'basicSalary': double.tryParse(basicCtrl.text.trim()) ?? 0,
        'hraAmount': double.tryParse(hraCtrl.text.trim()) ?? 0,
        'otherAllowances': double.tryParse(otherAllowCtrl.text.trim()) ?? 0,
        'pfDeduction': double.tryParse(pfCtrl.text.trim()) ?? 0,
        'professionalTax': double.tryParse(ptCtrl.text.trim()) ?? 0,
        'tdsDeduction': double.tryParse(tdsCtrl.text.trim()) ?? 0,
        'otherDeductions': double.tryParse(otherDedCtrl.text.trim()) ?? 0,
        if (bankCtrl.text.trim().isNotEmpty) 'bankAccountLast4': bankCtrl.text.trim(),
        if (ifscCtrl.text.trim().isNotEmpty) 'ifscCode': ifscCtrl.text.trim(),
      });
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Salary structure saved.'), backgroundColor: AppColors.success),
      );
      await _loadData();
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  @override
  Widget build(BuildContext context) {
    final summary = _selectedRunDetail?['summary'] as Map<String, dynamic>?;
    final items = (_selectedRunDetail?['lineItems'] as List<dynamic>?) ?? [];

    return Scaffold(
      appBar: AppBar(
        title: const Text('Staff Payroll & Accounts'),
        bottom: TabBar(
          controller: _tabController,
          tabs: const [
            Tab(text: 'Monthly Runs'),
            Tab(text: 'Salary Structures'),
          ],
        ),
        actions: [
          IconButton(icon: const Icon(Icons.refresh), onPressed: _loadData),
        ],
      ),
      body: _loading
          ? const AppLoader.page()
          : TabBarView(
              controller: _tabController,
              children: [
                Column(
                  children: [
                    Padding(
                      padding: const EdgeInsets.all(12),
                      child: Wrap(
                        spacing: 10,
                        runSpacing: 8,
                        crossAxisAlignment: WrapCrossAlignment.center,
                        children: [
                          DropdownButton<int>(
                            value: _selectedMonth,
                            items: List.generate(
                              12,
                              (i) => DropdownMenuItem(value: i + 1, child: Text(_monthNames[i])),
                            ),
                            onChanged: (v) {
                              if (v != null) setState(() => _selectedMonth = v);
                            },
                          ),
                          DropdownButton<int>(
                            value: _selectedYear,
                            items: [DateTime.now().year - 1, DateTime.now().year, DateTime.now().year + 1]
                                .map((y) => DropdownMenuItem(value: y, child: Text('$y')))
                                .toList(),
                            onChanged: (v) {
                              if (v != null) setState(() => _selectedYear = v);
                            },
                          ),
                          ElevatedButton.icon(
                            onPressed: _generating ? null : _generateSelectedMonth,
                            icon: _generating
                                ? const SizedBox(
                                    width: 16,
                                    height: 16,
                                    child: CircularProgressIndicator(strokeWidth: 2),
                                  )
                                : const Icon(Icons.calculate),
                            label: Text(_generating ? 'Generating...' : 'Generate Payroll'),
                          ),
                          if (_runs.length > 1)
                            DropdownButton<String>(
                              value: summary?['id']?.toString(),
                              hint: const Text('Select Run'),
                              items: _runs.map((r) {
                                final rm = r as Map<String, dynamic>;
                                return DropdownMenuItem<String>(
                                  value: rm['id'].toString(),
                                  child: Text('${_monthName((rm['month'] as num?)?.toInt() ?? 0)} ${rm['year']} (${rm['status']})'),
                                );
                              }).toList(),
                              onChanged: (id) {
                                if (id != null) _loadRunDetail(id);
                              },
                            ),
                          if (summary != null && summary['status'] == 'Draft')
                            OutlinedButton.icon(
                              onPressed: () => _finalizeRun(summary['id'].toString()),
                              icon: const Icon(Icons.lock),
                              label: const Text('Finalize Run'),
                            ),
                          if (summary != null)
                            OutlinedButton.icon(
                              onPressed: () => _downloadCsv(
                                summary['id'].toString(),
                                (summary['month'] as num?)?.toInt() ?? _selectedMonth,
                                (summary['year'] as num?)?.toInt() ?? _selectedYear,
                              ),
                              icon: const Icon(Icons.download),
                              label: const Text('Export CSV'),
                            ),
                        ],
                      ),
                    ),
                    if (_staffList.length > _structures.length)
                      Padding(
                        padding: const EdgeInsets.fromLTRB(12, 0, 12, 8),
                        child: Material(
                          color: AppColors.warning.withValues(alpha: 0.12),
                          borderRadius: BorderRadius.circular(10),
                          child: ListTile(
                            dense: true,
                            leading: const Icon(Icons.info_outline, color: AppColors.warning),
                            title: Text(
                              '${_staffList.length - _structures.length} active staff member(s) have no salary structure configured and are excluded from payroll runs.',
                              style: const TextStyle(fontSize: 12),
                            ),
                            trailing: TextButton(
                              onPressed: () => _tabController.animateTo(1),
                              child: const Text('Configure'),
                            ),
                          ),
                        ),
                      ),
                    if (summary != null)
                      Padding(
                        padding: const EdgeInsets.symmetric(horizontal: 12),
                        child: Card(
                          child: ListTile(
                            title: Text('Payroll ${_monthName((summary['month'] as num?)?.toInt() ?? 0)} ${summary['year']} (${summary['status']})'),
                            subtitle: Text(
                              'Staff: ${summary['totalStaffCount']} • Gross: ₹${summary['totalGrossPay']} • Net: ₹${summary['totalNetPay']}',
                            ),
                          ),
                        ),
                      ),
                    Expanded(
                      child: items.isEmpty
                          ? const Center(child: Text('No payroll line items. Configure salary structures and generate a run.'))
                          : ListView.builder(
                              padding: const EdgeInsets.all(12),
                              itemCount: items.length,
                              itemBuilder: (_, i) {
                                final item = items[i] as Map<String, dynamic>;
                                final name = item['staffName']?.toString() ?? '';
                                final empCode = item['employeeCode']?.toString() ?? '';
                                final adj = (item['manualAdjustment'] as num?)?.toDouble() ?? 0.0;
                                final adjReason = item['adjustmentReason']?.toString() ?? '';
                                final isDraft = summary?['status'] == 'Draft';
                                final runId = summary?['id']?.toString() ?? '';
                                return Card(
                                  child: ListTile(
                                    leading: ProfileAvatar(
                                      resolvedPhotoUrl: null,
                                      fallbackText: ProfileAvatar.initialsFromName(name),
                                      radius: 20,
                                    ),
                                    title: Text('$name ($empCode)'),
                                    subtitle: Text(
                                      'Payable Days: ${item['payableDays']} • LOP: ₹${item['lopDeduction']} • Fixed Ded: ₹${item['fixedDeductions']}'
                                      '${adj != 0 ? '\nAdjustment: ${adj > 0 ? '+' : ''}₹${adj.toStringAsFixed(0)} ($adjReason)' : ''}',
                                    ),
                                    isThreeLine: adj != 0,
                                    trailing: Row(
                                      mainAxisSize: MainAxisSize.min,
                                      children: [
                                        Text(
                                          '₹${item['netPayable']}',
                                          style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 16),
                                        ),
                                        if (isDraft && runId.isNotEmpty)
                                          IconButton(
                                            tooltip: 'Advance / Adjustment',
                                            icon: const Icon(Icons.tune, size: 20),
                                            onPressed: () => _showAdjustmentDialog(runId, item),
                                          ),
                                        if (runId.isNotEmpty) ...[
                                          IconButton(
                                            tooltip: 'Preview Payslip PDF',
                                            icon: const Icon(Icons.visibility_outlined, size: 20),
                                            onPressed: () {
                                              final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
                                              final safeCode = empCode.replaceAll(RegExp(r'[^a-zA-Z0-9._-]'), '_');
                                              showPdfPreviewDialog(
                                                context,
                                                title: 'Payslip • ${item['staffName'] ?? empCode}',
                                                fileName: 'payslip-$safeCode.pdf',
                                                fetchPdfBytes: () => ref.read(apiClientProvider).downloadStaffPayslipPdfBytes(
                                                      runId,
                                                      item['staffId'].toString(),
                                                      lang: lang,
                                                    ),
                                              );
                                            },
                                          ),
                                          IconButton(
                                            tooltip: 'Download Payslip PDF',
                                            icon: const Icon(Icons.picture_as_pdf_outlined, size: 20),
                                            onPressed: () => _downloadPayslip(
                                              runId,
                                              item['staffId'].toString(),
                                              empCode,
                                            ),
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
                Column(
                  children: [
                    Padding(
                      padding: const EdgeInsets.all(12),
                      child: Row(
                        children: [
                          ElevatedButton.icon(
                            onPressed: _staffList.isEmpty ? null : () => _showConfigureSalaryDialog(),
                            icon: const Icon(Icons.add),
                            label: const Text('Configure Staff Salary'),
                          ),
                        ],
                      ),
                    ),
                    Expanded(
                      child: _structures.isEmpty
                          ? const Center(child: Text('No salary structures configured yet. Tap "Configure Staff Salary" above.'))
                          : ListView.builder(
                              padding: const EdgeInsets.symmetric(horizontal: 12),
                              itemCount: _structures.length,
                              itemBuilder: (_, i) {
                                final s = _structures[i] as Map<String, dynamic>;
                                final name = s['staffName']?.toString() ?? '';
                                return Card(
                                  child: ListTile(
                                    leading: ProfileAvatar(
                                      resolvedPhotoUrl: null,
                                      fallbackText: ProfileAvatar.initialsFromName(name),
                                      radius: 20,
                                    ),
                                    title: Text('$name (${s['employeeCode']})'),
                                    subtitle: Text(
                                      'Role: ${s['role']} • Basic: ₹${s['basicSalary']} • HRA: ₹${s['hraAmount']} • Ded: ₹${s['totalFixedDeductions']}',
                                    ),
                                    trailing: Row(
                                      mainAxisSize: MainAxisSize.min,
                                      children: [
                                        Text(
                                          'Gross: ₹${s['grossSalary']}',
                                          style: const TextStyle(fontWeight: FontWeight.bold),
                                        ),
                                        IconButton(
                                          icon: const Icon(Icons.edit),
                                          tooltip: 'Edit Salary Structure',
                                          onPressed: () => _showConfigureSalaryDialog(existing: s),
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
              ],
            ),
    );
  }
}
