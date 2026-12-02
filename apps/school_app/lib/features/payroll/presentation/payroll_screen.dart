import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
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

  Future<void> _generateCurrentMonth() async {
    final now = DateTime.now();
    try {
      final detail = await ref.read(apiClientProvider).generatePayrollRun(now.year, now.month);
      if (!mounted) return;
      setState(() => _selectedRunDetail = detail);
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Draft payroll generated.'), backgroundColor: AppColors.success),
      );
      await _loadData();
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

    final saved = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlg) => AlertDialog(
          title: Text(existing == null ? 'Configure Staff Salary' : 'Edit Salary: ${existing['staffName']}'),
          content: SizedBox(
            width: 420,
            child: SingleChildScrollView(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  if (existing == null)
                    DropdownButtonFormField<String>(
                      initialValue: selectedStaffId,
                      decoration: const InputDecoration(labelText: 'Staff Member'),
                      items: _staffList.map((s) {
                        final m = s as Map<String, dynamic>;
                        return DropdownMenuItem<String>(
                          value: m['id'].toString(),
                          child: Text('${m['fullName']} (${m['employeeCode']} • ${m['role']})'),
                        );
                      }).toList(),
                      onChanged: (v) => setDlg(() => selectedStaffId = v),
                    ),
                  const SizedBox(height: 8),
                  TextField(
                    controller: basicCtrl,
                    keyboardType: TextInputType.number,
                    decoration: const InputDecoration(labelText: 'Basic Salary (₹)'),
                  ),
                  TextField(
                    controller: hraCtrl,
                    keyboardType: TextInputType.number,
                    decoration: const InputDecoration(labelText: 'HRA (₹)'),
                  ),
                  TextField(
                    controller: otherAllowCtrl,
                    keyboardType: TextInputType.number,
                    decoration: const InputDecoration(labelText: 'Other Allowances (₹)'),
                  ),
                  const Divider(height: 20),
                  TextField(
                    controller: pfCtrl,
                    keyboardType: TextInputType.number,
                    decoration: const InputDecoration(labelText: 'PF Deduction (₹)'),
                  ),
                  TextField(
                    controller: ptCtrl,
                    keyboardType: TextInputType.number,
                    decoration: const InputDecoration(labelText: 'Professional Tax (₹)'),
                  ),
                  TextField(
                    controller: tdsCtrl,
                    keyboardType: TextInputType.number,
                    decoration: const InputDecoration(labelText: 'TDS (₹)'),
                  ),
                  TextField(
                    controller: otherDedCtrl,
                    keyboardType: TextInputType.number,
                    decoration: const InputDecoration(labelText: 'Other Deductions (₹)'),
                  ),
                  const Divider(height: 20),
                  TextField(
                    controller: bankCtrl,
                    decoration: const InputDecoration(labelText: 'Bank Account Last 4 (optional)'),
                  ),
                  TextField(
                    controller: ifscCtrl,
                    decoration: const InputDecoration(labelText: 'IFSC Code (optional)'),
                  ),
                ],
              ),
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            ElevatedButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Save')),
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
          ? const Center(child: CircularProgressIndicator())
          : TabBarView(
              controller: _tabController,
              children: [
                Column(
                  children: [
                    Padding(
                      padding: const EdgeInsets.all(12),
                      child: Row(
                        children: [
                          ElevatedButton.icon(
                            onPressed: _generateCurrentMonth,
                            icon: const Icon(Icons.calculate),
                            label: const Text('Generate Current Month'),
                          ),
                          const SizedBox(width: 12),
                          if (summary != null && summary['status'] == 'Draft')
                            OutlinedButton.icon(
                              onPressed: () => _finalizeRun(summary['id'].toString()),
                              icon: const Icon(Icons.lock),
                              label: const Text('Finalize Run'),
                            ),
                        ],
                      ),
                    ),
                    if (summary != null)
                      Padding(
                        padding: const EdgeInsets.symmetric(horizontal: 12),
                        child: Card(
                          child: ListTile(
                            title: Text('Payroll ${summary['month']}/${summary['year']} (${summary['status']})'),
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
                                return Card(
                                  child: ListTile(
                                    leading: ProfileAvatar(
                                      resolvedPhotoUrl: null,
                                      fallbackText: ProfileAvatar.initialsFromName(name),
                                      radius: 20,
                                    ),
                                    title: Text('$name (${item['employeeCode']})'),
                                    subtitle: Text(
                                      'Payable Days: ${item['payableDays']} • LOP: ₹${item['lopDeduction']} • Fixed Ded: ₹${item['fixedDeductions']}',
                                    ),
                                    trailing: Text(
                                      '₹${item['netPayable']}',
                                      style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 16),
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
