import 'package:design_system/design_system.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../../parent_portal/presentation/widgets/parent_child_selector.dart';
import 'widgets/counter_payment_dialog.dart';
import 'widgets/fee_class_leaderboard.dart';
import 'widgets/fee_executive_summary.dart';
import 'widgets/fee_invoice_card.dart';
import 'widgets/upi_payment_dialog.dart';

class FeesScreen extends ConsumerStatefulWidget {
  const FeesScreen({super.key});

  @override
  ConsumerState<FeesScreen> createState() => _FeesScreenState();
}

class _FeesScreenState extends ConsumerState<FeesScreen> {
  static const _demoTenantId = '01918342-1234-7000-8000-000000000001';

  // Filters
  String _selectedClass = 'All';
  String _selectedSection = 'All';
  String _selectedMonth = 'April 2026';
  String _selectedStatus = 'All';
  final _searchController = TextEditingController();

  List<Map<String, dynamic>> _invoices = [];
  List<Map<String, dynamic>> _parentChildren = [];
  Map<String, dynamic>? _summary;
  List<Map<String, dynamic>> _classSummaries = [];
  bool _loading = true;

  final List<String> _classList = const [
    'All',
    'Class 10',
    'Class 9',
    'Class 8',
    'Class 7',
    'Class 6',
    'Class 5',
    'Class 4',
    'Class 3',
    'Class 2',
    'Class 1'
  ];

  final List<String> _sectionList = const ['All', 'A', 'B', 'C'];

  final List<String> _monthList = const [
    'All Months',
    'April 2026',
    'May 2026',
    'June 2026',
    'July 2026',
    'August 2026',
    'September 2026',
    'October 2026',
    'November 2026',
    'December 2026',
    'January 2027',
    'February 2027',
    'March 2027',
  ];

  final List<String> _statusList = const ['All', 'Pending', 'Partial', 'Paid'];

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _loadData() async {
    setState(() => _loading = true);
    final auth = ref.read(authProvider);

    if (auth.isDemoMode) {
      _loadDemoData();
      return;
    }

    try {
      final api = ref.read(apiClientProvider);
      final isParent = auth.isParent;

      final classFilter = _selectedClass == 'All' ? null : _selectedClass;
      final termFilter = _selectedMonth == 'All Months' ? null : _selectedMonth;
      final statusFilter = _selectedStatus == 'All' ? null : _selectedStatus;
      final searchFilter = _searchController.text.trim().isEmpty ? null : _searchController.text.trim();

      String? parentStudentId;
      if (isParent) {
        final children = await ref.read(linkedChildrenProvider.future);
        _parentChildren = children;
        if (children.isEmpty) {
          if (!mounted) return;
          setState(() {
            _invoices = [];
            _summary = null;
            _classSummaries = [];
            _loading = false;
          });
          return;
        }
        final active = resolveSelectedChild(children, ref.read(selectedChildIdProvider))!;
        parentStudentId = childIdOf(active);
        if (ref.read(selectedChildIdProvider) != parentStudentId) {
          ref.read(selectedChildIdProvider.notifier).state = parentStudentId;
        }
      }

      final results = await Future.wait([
        api.getFeeInvoices(
          studentId: parentStudentId,
          className: isParent ? null : classFilter,
          termName: termFilter,
          status: statusFilter,
          searchTerm: isParent ? null : searchFilter,
        ),
        api.getFeeSummary(),
        if (!isParent) api.getClassFeeSummaries() else Future.value(<dynamic>[]),
      ]);

      if (!mounted) return;
      setState(() {
        _invoices = (results[0] as List<dynamic>).map((e) => Map<String, dynamic>.from(e as Map)).toList();
        _summary = Map<String, dynamic>.from(results[1] as Map);
        _classSummaries = (results[2] as List<dynamic>).map((e) => Map<String, dynamic>.from(e as Map)).toList();
        _loading = false;
      });
    } catch (_) {
      if (auth.isDemoMode) {
        _loadDemoData();
      } else if (mounted) {
        setState(() => _loading = false);
      }
    }
  }

  void _loadDemoData() {
    setState(() {
      _invoices = [
        {
          'id': 'inv-demo-1',
          'invoiceNumber': 'INV-2026-04-001',
          'studentName': 'Aarav Sharma',
          'admissionNumber': 'ADM-2026-001',
          'className': 'Class 10-A',
          'termName': 'April 2026',
          'dueDate': '2026-04-15',
          'netAmount': 4500.0,
          'paidAmount': 0.0,
          'balanceAmount': 4500.0,
          'status': 'Pending',
          'upiVpa': 'dpsbokaro@sbi',
          'lineItems': [
            {'headName': 'Tuition Fee', 'amount': 3500.0},
            {'headName': 'Computer Lab Fee', 'amount': 600.0},
            {'headName': 'Activity Fee', 'amount': 400.0},
          ],
          'payments': [],
        },
        {
          'id': 'inv-demo-2',
          'invoiceNumber': 'INV-2026-04-002',
          'studentName': 'Priya Patel',
          'admissionNumber': 'ADM-2026-002',
          'className': 'Class 10-A',
          'termName': 'April 2026',
          'dueDate': '2026-04-15',
          'netAmount': 4500.0,
          'paidAmount': 4500.0,
          'balanceAmount': 0.0,
          'status': 'Paid',
          'upiVpa': 'dpsbokaro@sbi',
          'lineItems': [
            {'headName': 'Tuition Fee', 'amount': 3500.0},
            {'headName': 'Computer Lab Fee', 'amount': 600.0},
            {'headName': 'Activity Fee', 'amount': 400.0},
          ],
          'payments': [
            {
              'id': 'pay-demo-1',
              'amount': 4500.0,
              'method': 'Cash',
              'status': 'Succeeded',
              'receiptNumber': 'RCP/2026/00042',
              'paidAt': '2026-04-02T10:15:00Z',
            }
          ],
        },
        {
          'id': 'inv-demo-3',
          'invoiceNumber': 'INV-2026-04-003',
          'studentName': 'Rohan Verma',
          'admissionNumber': 'ADM-2026-003',
          'className': 'Class 10-A',
          'termName': 'April 2026',
          'dueDate': '2026-04-15',
          'netAmount': 4500.0,
          'paidAmount': 2000.0,
          'balanceAmount': 2500.0,
          'status': 'Partial',
          'upiVpa': 'dpsbokaro@sbi',
          'lineItems': [
            {'headName': 'Tuition Fee', 'amount': 3500.0},
            {'headName': 'Computer Lab Fee', 'amount': 600.0},
            {'headName': 'Activity Fee', 'amount': 400.0},
          ],
          'payments': [
            {
              'id': 'pay-demo-2',
              'amount': 2000.0,
              'method': 'UpiIntent',
              'status': 'Succeeded',
              'receiptNumber': 'RCP/2026/00043',
              'paidAt': '2026-04-05T14:20:00Z',
            }
          ],
        },
        {
          'id': 'inv-demo-4',
          'invoiceNumber': 'INV-2026-04-015',
          'studentName': 'Ananya Singh',
          'admissionNumber': 'ADM-2026-015',
          'className': 'Class 9-A',
          'termName': 'April 2026',
          'dueDate': '2026-04-15',
          'netAmount': 4200.0,
          'paidAmount': 2100.0,
          'balanceAmount': 2100.0,
          'status': 'Partial',
          'upiVpa': 'dpsbokaro@sbi',
          'lineItems': [
            {'headName': 'Tuition Fee', 'amount': 3200.0},
            {'headName': 'Computer Lab Fee', 'amount': 600.0},
            {'headName': 'Activity Fee', 'amount': 400.0},
          ],
          'payments': [
            {
              'id': 'pay-demo-3',
              'amount': 2100.0,
              'method': 'NetBanking',
              'status': 'Succeeded',
              'receiptNumber': 'RCP/2026/00044',
              'paidAt': '2026-04-04T11:00:00Z',
            }
          ],
        },
      ];

      _summary = {
        'totalBilled': 17700.0,
        'totalCollected': 8600.0,
        'totalOutstanding': 9100.0,
        'totalInvoices': 4,
        'paidInvoices': 1,
        'pendingInvoices': 3,
      };

      _classSummaries = [
        {'className': 'Class 10-A', 'totalBilled': 13500.0, 'totalCollected': 6500.0, 'collectionPercentage': 48.1},
        {'className': 'Class 9-A', 'totalBilled': 4200.0, 'totalCollected': 2100.0, 'collectionPercentage': 50.0},
        {'className': 'Class 8-A', 'totalBilled': 3800.0, 'totalCollected': 3800.0, 'collectionPercentage': 100.0},
        {'className': 'Class 7-A', 'totalBilled': 3500.0, 'totalCollected': 2800.0, 'collectionPercentage': 80.0},
      ];

      _loading = false;
    });
  }

  List<Map<String, dynamic>> _filteredInvoices() {
    final query = _searchController.text.trim().toLowerCase();

    return _invoices.where((inv) {
      final className = (inv['className'] ?? '').toString();
      final termName = (inv['termName'] ?? '').toString();
      final status = (inv['status'] ?? '').toString();
      final studentName = (inv['studentName'] ?? '').toString().toLowerCase();
      final admissionNumber = (inv['admissionNumber'] ?? '').toString().toLowerCase();
      final invoiceNumber = (inv['invoiceNumber'] ?? '').toString().toLowerCase();

      if (_selectedClass != 'All' && !className.startsWith(_selectedClass)) return false;
      if (_selectedSection != 'All' && !className.endsWith('-$_selectedSection') && !className.endsWith(' $_selectedSection')) return false;
      if (_selectedMonth != 'All Months' && termName != _selectedMonth) return false;
      if (_selectedStatus != 'All' && status.toLowerCase() != _selectedStatus.toLowerCase()) return false;
      if (query.isNotEmpty && !studentName.contains(query) && !admissionNumber.contains(query) && !invoiceNumber.contains(query)) return false;

      return true;
    }).toList();
  }

  bool _canManageFees() {
    return ref.read(authProvider).isAdmin;
  }

  Future<void> _payViaUpi(Map<String, dynamic> inv) async {
    final balance = (inv['balanceAmount'] as num?)?.toDouble() ?? 0;
    if (balance <= 0) return;

    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        inv['paidAmount'] = inv['netAmount'];
        inv['balanceAmount'] = 0.0;
        inv['status'] = 'Paid';
        (inv['payments'] as List<dynamic>).add({
          'id': 'pay-demo-${DateTime.now().millisecondsSinceEpoch}',
          'amount': balance,
          'method': 'UpiIntent',
          'status': 'Succeeded',
          'receiptNumber': 'RCP/2026/000${(inv['payments'] as List).length + 45}',
          'paidAt': DateTime.now().toIso8601String(),
        });
      });
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Demo UPI payment completed and receipt generated!'), backgroundColor: AppColors.success),
      );
      return;
    }

    try {
      final api = ref.read(apiClientProvider);
      final res = await api.initiateUpiPayment(inv['id'].toString(), amount: balance);
      final upiUri = res['upiIntentUri'] as String? ?? 'upi://pay';
      final merchantRef = res['merchantTransactionRef'] as String? ?? 'TXN';
      final amount = (res['amount'] as num?)?.toDouble() ?? balance;
      final auth = ref.read(authProvider);
      final tenantId = GuidOrNull(auth.tenantId) ?? GuidOrNull(_demoTenantId)!;

      if (!mounted) return;
      UpiPaymentDialog.show(
        context: context,
        invoice: inv,
        upiUri: upiUri,
        merchantRef: merchantRef,
        amount: amount,
        onSimulateSuccess: kDebugMode
            ? () async {
                try {
                  await api.confirmDevUpiPayment(
                    tenantId: tenantId,
                    merchantTransactionRef: merchantRef,
                    amount: amount,
                  );
                  await _loadData();
                  if (!mounted) return;
                  ScaffoldMessenger.of(context).showSnackBar(
                    const SnackBar(content: Text('UPI Payment succeeded and verified!'), backgroundColor: AppColors.success),
                  );
                } catch (e) {
                  if (!mounted) return;
                  ScaffoldMessenger.of(context).showSnackBar(
                    SnackBar(content: Text('Verification error: $e'), backgroundColor: AppColors.error),
                  );
                }
              }
            : null,
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('UPI intent failed: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  Future<void> _recordCounterPayment(Map<String, dynamic> inv) async {
    final result = await CounterPaymentDialog.show(context, inv);
    if (result == null) return;

    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        inv['paidAmount'] = (inv['paidAmount'] as num).toDouble() + result.amount;
        final net = (inv['netAmount'] as num).toDouble();
        final paid = (inv['paidAmount'] as num).toDouble();
        inv['balanceAmount'] = (net - paid) > 0 ? (net - paid) : 0.0;
        inv['status'] = (inv['balanceAmount'] as double) <= 0 ? 'Paid' : 'Partial';
        (inv['payments'] as List<dynamic>).add({
          'id': 'pay-demo-${DateTime.now().millisecondsSinceEpoch}',
          'amount': result.amount,
          'method': result.method,
          'status': 'Succeeded',
          'receiptNumber': 'RCP/2026/000${(inv['payments'] as List).length + 50}',
          'paidAt': DateTime.now().toIso8601String(),
          'notes': result.notes,
        });
      });
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Counter payment recorded & receipt issued!'), backgroundColor: AppColors.success),
      );
      return;
    }

    try {
      await ref.read(apiClientProvider).recordOfflineFeePayment(inv['id'].toString(), {
        'amount': result.amount,
        'method': result.method,
        if (result.referenceNo != null) 'referenceNo': result.referenceNo,
        if (result.notes != null) 'notes': result.notes,
      });
      await _loadData();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Payment recorded and bilingual receipt issued.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  Future<void> _sendReminders() async {
    try {
      final res = await ref.read(apiClientProvider).dispatchFeeReminders();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Reminders dispatched: ${res['dispatchedReminders']} SMS/Push queued.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Reminder dispatch failed: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final isParent = ref.watch(authProvider).role == 'Parent';
    final canManage = _canManageFees();
    final filtered = _filteredInvoices();

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(l10n.feesTitle, style: AppTypography.titleMedium),
        actions: [
          IconButton(
            tooltip: 'Refresh',
            icon: const Icon(Icons.refresh),
            onPressed: _loadData,
          ),
          if (canManage)
            IconButton(
              tooltip: 'Send Payment Reminders',
              icon: const Icon(Icons.send_outlined),
              onPressed: _sendReminders,
            ),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : RefreshIndicator(
              onRefresh: _loadData,
              child: ListView(
                children: [
                  if (isParent && _parentChildren.length > 1)
                    ParentChildSelector(
                      children: _parentChildren,
                      selectedChildId: ref.watch(selectedChildIdProvider),
                      onSelect: (child) {
                        ref.read(selectedChildIdProvider.notifier).state = childIdOf(child);
                        _loadData();
                      },
                    ),
                  // 1. Executive Summary Bar (Staff only)
                  if (!isParent) FeeExecutiveSummary(summary: _summary),

                  // 2. Class Progress Leaderboard (Staff only)
                  if (!isParent) ...[
                    Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 4),
                      child: Text('Class Collection Rates', style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.bold)),
                    ),
                    FeeClassLeaderboard(
                      classSummaries: _classSummaries,
                      selectedClass: _selectedClass,
                      onSelectClass: (c) {
                        setState(() => _selectedClass = _selectedClass == c ? 'All' : c);
                      },
                    ),
                  ],

                  // 3. Search and Multi-Filter Controls
                  Container(
                    margin: const EdgeInsets.all(16),
                    padding: const EdgeInsets.all(12),
                    decoration: BoxDecoration(
                      color: AppColors.surface,
                      borderRadius: BorderRadius.circular(16),
                      border: Border.all(color: AppColors.border),
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        // Search Field (Staff only)
                        if (!isParent) ...[
                          TextField(
                            controller: _searchController,
                            decoration: InputDecoration(
                              prefixIcon: const Icon(Icons.search, size: 20),
                              hintText: 'Search by student name, roll number, or invoice #',
                              border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                              contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                              suffixIcon: _searchController.text.isNotEmpty
                                  ? IconButton(
                                      icon: const Icon(Icons.clear, size: 18),
                                      onPressed: () {
                                        _searchController.clear();
                                        setState(() {});
                                      },
                                    )
                                  : null,
                            ),
                            onChanged: (_) => setState(() {}),
                          ),
                          const SizedBox(height: 12),
                        ],

                        // Dropdowns: Class, Section, Month
                        Row(
                          children: [
                            if (!isParent) ...[
                              // Class Dropdown
                              Expanded(
                                flex: 3,
                                child: DropdownButtonFormField<String>(
                                  value: _selectedClass,
                                  decoration: InputDecoration(
                                    labelText: 'Class',
                                    contentPadding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                                    border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                                  ),
                                  items: _classList.map((c) => DropdownMenuItem(value: c, child: Text(c, style: const TextStyle(fontSize: 13)))).toList(),
                                  onChanged: (v) {
                                    if (v != null) setState(() => _selectedClass = v);
                                  },
                                ),
                              ),
                              const SizedBox(width: 8),
                              // Section Dropdown
                              Expanded(
                                flex: 2,
                                child: DropdownButtonFormField<String>(
                                  value: _selectedSection,
                                  decoration: InputDecoration(
                                    labelText: 'Sec',
                                    contentPadding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                                    border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                                  ),
                                  items: _sectionList.map((s) => DropdownMenuItem(value: s, child: Text(s, style: const TextStyle(fontSize: 13)))).toList(),
                                  onChanged: (v) {
                                    if (v != null) setState(() => _selectedSection = v);
                                  },
                                ),
                              ),
                              const SizedBox(width: 8),
                            ],
                            // Month Dropdown
                            Expanded(
                              flex: 4,
                              child: DropdownButtonFormField<String>(
                                value: _selectedMonth,
                                decoration: InputDecoration(
                                  labelText: 'Month',
                                  contentPadding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                                  border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                                ),
                                items: _monthList.map((m) => DropdownMenuItem(value: m, child: Text(m, style: const TextStyle(fontSize: 13)))).toList(),
                                onChanged: (v) {
                                  if (v != null) setState(() => _selectedMonth = v);
                                },
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 12),

                        // Status Filter Chips
                        SingleChildScrollView(
                          scrollDirection: Axis.horizontal,
                          child: Row(
                            children: _statusList.map((st) {
                              final isSelected = _selectedStatus == st;
                              return Padding(
                                padding: const EdgeInsets.only(right: 6),
                                child: FilterChip(
                                  selected: isSelected,
                                  label: Text(st, style: TextStyle(fontSize: 12, fontWeight: isSelected ? FontWeight.bold : FontWeight.normal)),
                                  onSelected: (_) => setState(() => _selectedStatus = st),
                                ),
                              );
                            }).toList(),
                          ),
                        ),
                      ],
                    ),
                  ),

                  // 4. Invoices List / Empty State
                  Padding(
                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 4),
                    child: Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text('Fee Records (${filtered.length})', style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.bold)),
                        Text('${_selectedClass} • ${_selectedMonth}', style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary)),
                      ],
                    ),
                  ),
                  const SizedBox(height: 8),

                  if (filtered.isEmpty)
                    Container(
                      margin: const EdgeInsets.all(24),
                      padding: const EdgeInsets.all(32),
                      decoration: BoxDecoration(
                        color: AppColors.surface,
                        borderRadius: BorderRadius.circular(16),
                        border: Border.all(color: AppColors.border),
                      ),
                      child: Column(
                        children: [
                          const Icon(Icons.receipt_long_outlined, size: 48, color: AppColors.textSecondary),
                          const SizedBox(height: 12),
                          Text('No fee invoices match your filters', style: AppTypography.titleSmall),
                          const SizedBox(height: 4),
                          const Text('Try selecting "All Months" or reset class/status filters.', style: TextStyle(color: AppColors.textSecondary, fontSize: 12)),
                        ],
                      ),
                    )
                  else
                    ...filtered.map((inv) {
                      return Padding(
                        padding: const EdgeInsets.symmetric(horizontal: 16),
                        child: FeeInvoiceCard(
                          invoice: inv,
                          canManage: canManage,
                          onPayViaUpi: () => _payViaUpi(inv),
                          onRecordCounterPayment: () => _recordCounterPayment(inv),
                          onDownloadReceipt: (rcp) {
                            ScaffoldMessenger.of(context).showSnackBar(
                              SnackBar(
                                content: Text('Downloading bilingual receipt $rcp...'),
                                backgroundColor: AppColors.success,
                              ),
                            );
                          },
                        ),
                      );
                    }),
                ],
              ),
            ),
    );
  }

  String? GuidOrNull(String? val) {
    if (val == null) return null;
    return val;
  }
}
