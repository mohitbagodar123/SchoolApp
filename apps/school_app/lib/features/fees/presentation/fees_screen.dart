import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/utils/file_download_helper.dart';
import '../../../core/widgets/pdf_preview_dialog.dart';
import '../../master_data/models/class_item.dart';
import '../../parent_portal/presentation/widgets/parent_child_selector.dart';
import 'widgets/cash_counter_session_dialog.dart';
import 'widgets/counter_payment_dialog.dart';
import 'widgets/fee_class_leaderboard.dart';
import 'widgets/fee_executive_summary.dart';
import 'widgets/fee_invoice_card.dart';
import 'widgets/fee_structure_editor_dialog.dart';
import 'widgets/fee_structures_tab_view.dart';
import 'widgets/upi_approvals_tab.dart';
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
  List<Map<String, dynamic>> _structures = [];
  List<ClassRoomItem> _classes = [];
  List<Map<String, dynamic>> _academicYears = [];
  List<Map<String, dynamic>> _pendingUpiVerifications = [];
  bool _loading = true;
  Object? _loadError;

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
    setState(() {
      _loading = true;
      _loadError = null;
    });
    final auth = ref.read(authProvider);

    if (auth.isDemoMode) {
      if (auth.isParent) {
        final demoChildren = await ref.read(linkedChildrenProvider.future);
        _parentChildren = demoChildren;
        if (demoChildren.isNotEmpty) {
          final active = resolveSelectedChild(demoChildren, ref.read(selectedChildIdProvider))!;
          final activeId = childIdOf(active);
          if (ref.read(selectedChildIdProvider) != activeId) {
            ref.read(selectedChildIdProvider.notifier).state = activeId;
          }
        }
      }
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

      final canManage = _canManageFees();
      final results = await Future.wait([
        api.getFeeInvoices(
          studentId: parentStudentId,
          className: isParent ? null : classFilter,
          termName: termFilter,
          status: statusFilter,
          searchTerm: isParent ? null : searchFilter,
        ),
        api.getFeeSummary().catchError((_) => <String, dynamic>{}),
        if (!isParent)
          api.getClassFeeSummaries().catchError((_) => <dynamic>[])
        else
          Future.value(<dynamic>[]),
        if (canManage)
          api.getFeeStructures().catchError((_) => <dynamic>[])
        else
          Future.value(<dynamic>[]),
        if (canManage)
          api.getAcademicClasses().catchError((_) => <dynamic>[])
        else
          Future.value(<dynamic>[]),
        if (canManage)
          api.getAcademicYears().catchError((_) => <dynamic>[])
        else
          Future.value(<dynamic>[]),
        if (canManage)
          api.getPendingUpiVerifications().catchError((_) => <dynamic>[])
        else
          Future.value(<dynamic>[]),
      ]);

      if (!mounted) return;
      final summaryMap = Map<String, dynamic>.from(results[1] as Map);
      setState(() {
        _invoices = (results[0] as List<dynamic>).map((e) => Map<String, dynamic>.from(e as Map)).toList();
        _summary = summaryMap.isEmpty ? null : summaryMap;
        _classSummaries = (results[2] as List<dynamic>).map((e) => Map<String, dynamic>.from(e as Map)).toList();
        _structures = (results[3] as List<dynamic>).map((e) => Map<String, dynamic>.from(e as Map)).toList();
        _classes = (results[4] as List<dynamic>)
            .whereType<Map<String, dynamic>>()
            .map(ClassRoomItem.fromJson)
            .toList();
        _academicYears = (results[5] as List<dynamic>).map((e) => Map<String, dynamic>.from(e as Map)).toList();
        _pendingUpiVerifications = (results[6] as List<dynamic>).map((e) => Map<String, dynamic>.from(e as Map)).toList();
        _loading = false;
      });
    } catch (e) {
      if (auth.isDemoMode) {
        _loadDemoData();
      } else if (mounted) {
        setState(() {
          _loading = false;
          _loadError = e;
        });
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

      _academicYears = [
        {'id': 'ay-demo-2026', 'name': '2026-27'},
      ];

      _classes = const [
        ClassRoomItem(
          id: 'cls-demo-10',
          name: 'Class 10',
          sections: [
            SectionItem(id: 'sec-demo-10a', classRoomId: 'cls-demo-10', name: 'A'),
            SectionItem(id: 'sec-demo-10b', classRoomId: 'cls-demo-10', name: 'B'),
          ],
        ),
        ClassRoomItem(
          id: 'cls-demo-9',
          name: 'Class 9',
          sections: [
            SectionItem(id: 'sec-demo-9a', classRoomId: 'cls-demo-9', name: 'A'),
          ],
        ),
        ClassRoomItem(
          id: 'cls-demo-8',
          name: 'Class 8',
          sections: [
            SectionItem(id: 'sec-demo-8a', classRoomId: 'cls-demo-8', name: 'A'),
          ],
        ),
      ];

      _structures = [
        {
          'id': 'struct-demo-10',
          'academicYearId': 'ay-demo-2026',
          'classRoomId': 'cls-demo-10',
          'className': 'Class 10',
          'termName': 'April 2026',
          'dueDate': '2026-04-15',
          'upiVpa': 'dpsbokaro@sbi',
          'totalAmount': 4500.0,
          'isActive': true,
          'items': [
            {'headName': 'Tuition Fee', 'category': 'Tuition', 'amount': 3500.0, 'isMandatory': true},
            {'headName': 'Computer Lab Fee', 'category': 'Lab', 'amount': 600.0, 'isMandatory': true},
            {'headName': 'Activity & Sports Fee', 'category': 'Activity', 'amount': 400.0, 'isMandatory': true},
          ],
        },
        {
          'id': 'struct-demo-9',
          'academicYearId': 'ay-demo-2026',
          'classRoomId': 'cls-demo-9',
          'className': 'Class 9',
          'termName': 'April 2026',
          'dueDate': '2026-04-15',
          'upiVpa': 'dpsbokaro@sbi',
          'totalAmount': 4200.0,
          'isActive': true,
          'items': [
            {'headName': 'Tuition Fee', 'category': 'Tuition', 'amount': 3200.0, 'isMandatory': true},
            {'headName': 'Computer Lab Fee', 'category': 'Lab', 'amount': 600.0, 'isMandatory': true},
            {'headName': 'Activity & Sports Fee', 'category': 'Activity', 'amount': 400.0, 'isMandatory': true},
          ],
        },
      ];

      _loading = false;
    });
  }

  List<Map<String, dynamic>> _filteredInvoices() {
    final query = _searchController.text.trim().toLowerCase();
    final auth = ref.read(authProvider);
    final activeDemoChildName = (auth.isDemoMode && auth.isParent && _parentChildren.isNotEmpty)
        ? childNameOf(resolveSelectedChild(_parentChildren, ref.read(selectedChildIdProvider))!).toLowerCase()
        : null;

    return _invoices.where((inv) {
      final className = (inv['className'] ?? '').toString();
      final termName = (inv['termName'] ?? '').toString();
      final status = (inv['status'] ?? '').toString();
      final studentName = (inv['studentName'] ?? '').toString().toLowerCase();
      final admissionNumber = (inv['admissionNumber'] ?? '').toString().toLowerCase();
      final invoiceNumber = (inv['invoiceNumber'] ?? '').toString().toLowerCase();

      if (activeDemoChildName != null && studentName != activeDemoChildName) return false;
      if (_selectedClass != 'All' && !className.startsWith(_selectedClass)) return false;
      if (_selectedSection != 'All' && !className.endsWith('-$_selectedSection') && !className.endsWith(' $_selectedSection')) return false;
      if (_selectedMonth != 'All Months' && termName != _selectedMonth) return false;
      if (_selectedStatus != 'All' && status.toLowerCase() != _selectedStatus.toLowerCase()) return false;
      if (query.isNotEmpty && !studentName.contains(query) && !admissionNumber.contains(query) && !invoiceNumber.contains(query)) return false;

      return true;
    }).toList();
  }

  bool _canManageFees() {
    final auth = ref.read(authProvider);
    return auth.isAdmin || auth.role?.toLowerCase() == 'accountant';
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
      final paymentId = res['paymentId']?.toString() ?? '';
      final upiUri = res['upiIntentUri'] as String? ?? 'upi://pay';
      final merchantRef = res['merchantTransactionRef'] as String? ?? 'TXN';
      final amount = (res['amount'] as num?)?.toDouble() ?? balance;

      if (!mounted) return;
      await _openUpiDialog(
        inv,
        paymentId: paymentId,
        upiUri: upiUri,
        merchantRef: merchantRef,
        amount: amount,
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to initiate UPI payment.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _resumePendingUpi(Map<String, dynamic> inv, Map<String, dynamic> pendingPayment) async {
    final paymentId = pendingPayment['id']?.toString() ?? '';
    final upiUri = pendingPayment['upiIntentUri'] as String? ?? 'upi://pay';
    final merchantRef = pendingPayment['merchantTransactionRef'] as String? ?? 'TXN';
    final amount = (pendingPayment['amount'] as num?)?.toDouble() ??
        (inv['balanceAmount'] as num?)?.toDouble() ??
        0.0;
    if (paymentId.isEmpty) return;

    await _openUpiDialog(
      inv,
      paymentId: paymentId,
      upiUri: upiUri,
      merchantRef: merchantRef,
      amount: amount,
    );
  }

  Future<void> _openUpiDialog(
    Map<String, dynamic> inv, {
    required String paymentId,
    required String upiUri,
    required String merchantRef,
    required double amount,
  }) async {
    final api = ref.read(apiClientProvider);
    final auth = ref.read(authProvider);
    final tenantId = GuidOrNull(auth.tenantId) ?? GuidOrNull(_demoTenantId)!;

    await UpiPaymentDialog.show(
      context: context,
      invoice: inv,
      upiUri: upiUri,
      merchantRef: merchantRef,
      amount: amount,
      onSubmitUtr: (utrNumber, notes) async {
        try {
          await api.submitUpiUtr(paymentId, utrNumber, notes: notes);
          await _loadData();
          if (!mounted) return;
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(
              content: Text('UTR submitted! The school will verify and issue your receipt.'),
              backgroundColor: AppColors.success,
            ),
          );
        } catch (e) {
          if (mounted) {
            ScaffoldMessenger.of(context).showSnackBar(
              SnackBar(
                content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to submit UTR.')),
                backgroundColor: AppColors.error,
              ),
            );
          }
          rethrow;
        }
      },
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
                  SnackBar(
                    content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to verify UPI payment.')),
                    backgroundColor: AppColors.error,
                  ),
                );
              }
            }
          : null,
    );
  }

  Future<void> _verifyUpiPayment(String paymentId, bool approved, String? reason) async {
    try {
      await ref.read(apiClientProvider).verifyUpiPayment(
            paymentId,
            approved: approved,
            rejectionReason: reason,
          );
      await _loadData();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(approved ? 'UPI payment approved and receipt issued!' : 'UPI payment rejected.'),
          backgroundColor: approved ? AppColors.success : AppColors.warning,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to verify UPI payment.')),
          backgroundColor: AppColors.error,
        ),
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
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to record counter payment.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _downloadReceipt(String paymentId, String receiptNumber) async {
    final auth = ref.read(authProvider);
    if (auth.isDemoMode) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Demo mode: connect to backend to download PDF for $receiptNumber.'),
        ),
      );
      return;
    }

    if (paymentId.isEmpty) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Payment reference missing for receipt download.'),
          backgroundColor: AppColors.error,
        ),
      );
      return;
    }

    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final lang = isHindi ? 'hi' : 'en';
    final safeBase = receiptNumber.replaceAll(RegExp(r'[^a-zA-Z0-9._-]'), '_');
    final fileName = '${safeBase.isEmpty ? 'fee-receipt' : safeBase}.pdf';

    try {
      final bytes = Uint8List.fromList(
        await ref.read(apiClientProvider).downloadFeeReceiptPdf(paymentId, lang: lang),
      );
      if (bytes.isEmpty) {
        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Receipt PDF is empty or unavailable.'),
            backgroundColor: AppColors.error,
          ),
        );
        return;
      }

      final savedPath = await saveDownloadedBytes(fileName, bytes);
      if (!mounted || savedPath == null) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Saved receipt $fileName'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to download receipt PDF.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _sendReminders() async {
    if (ref.read(authProvider).isDemoMode) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Demo: Payment reminders queued for due invoices.'),
          backgroundColor: AppColors.success,
        ),
      );
      return;
    }

    try {
      final res = await ref.read(apiClientProvider).dispatchFeeReminders();
      if (!mounted) return;
      final queued = (res['remindersQueued'] as num?)?.toInt() ??
          (res['dispatchedReminders'] as num?)?.toInt() ??
          0;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            queued == 0
                ? 'No due or overdue invoices found for payment reminders.'
                : 'Reminders dispatched: $queued app notification(s) queued.',
          ),
          backgroundColor: queued == 0 ? AppColors.info : AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to send payment reminders.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  String _formatDateOnly(DateTime dt) =>
      '${dt.year.toString().padLeft(4, '0')}-${dt.month.toString().padLeft(2, '0')}-${dt.day.toString().padLeft(2, '0')}';

  Future<void> _openCounterShiftDialog() async {
    await showDialog<void>(
      context: context,
      builder: (_) => CashCounterSessionDialog(
        api: ref.read(apiClientProvider),
        isDemoMode: ref.read(authProvider).isDemoMode,
      ),
    );
  }

  Future<void> _applyOverdueLateFees() async {
    if (ref.read(authProvider).isDemoMode) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Demo: Evaluated overdue invoices for late fees.'),
          backgroundColor: AppColors.success,
        ),
      );
      return;
    }

    try {
      final res = await ref.read(apiClientProvider).applyOverdueLateFees();
      await _loadData();
      if (!mounted) return;
      final updated = (res['updatedInvoices'] as num?)?.toInt() ?? 0;
      final added = (res['totalLateFeeAdded'] as num?)?.toDouble() ?? 0;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            updated == 0
                ? 'No overdue invoices eligible for late fees.'
                : 'Late fees applied to $updated invoice(s) (+₹${added.toStringAsFixed(0)}).',
          ),
          backgroundColor: updated == 0 ? AppColors.info : AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to apply overdue late fees.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _createFeeStructure(FeeStructureEditorResult res) async {
    final total = res.items.fold<double>(0, (sum, i) => sum + ((i['amount'] as num?)?.toDouble() ?? 0));
    final dueStr = _formatDateOnly(res.dueDate);

    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        _structures.insert(0, {
          'id': 'struct-demo-${DateTime.now().millisecondsSinceEpoch}',
          'academicYearId': res.academicYearId,
          'classRoomId': res.classRoomId,
          'className': res.className,
          'termName': res.termName,
          'dueDate': dueStr,
          'upiVpa': res.upiVpa,
          'totalAmount': total,
          'isActive': true,
          'items': res.items,
        });
      });
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Fee structure created for ${res.className}.'), backgroundColor: AppColors.success),
      );
      return;
    }

    try {
      await ref.read(apiClientProvider).createFeeStructure({
        'academicYearId': res.academicYearId,
        'classRoomId': res.classRoomId,
        'className': res.className,
        'termName': res.termName,
        'dueDate': dueStr,
        'upiVpa': res.upiVpa,
        'items': res.items,
      });
      await _loadData();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Fee structure created for ${res.className}.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to create fee structure.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _updateFeeStructure(String id, FeeStructureEditorResult res) async {
    final total = res.items.fold<double>(0, (sum, i) => sum + ((i['amount'] as num?)?.toDouble() ?? 0));
    final dueStr = _formatDateOnly(res.dueDate);

    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        final idx = _structures.indexWhere((s) => s['id'].toString() == id);
        if (idx >= 0) {
          _structures[idx] = {
            ..._structures[idx],
            'termName': res.termName,
            'dueDate': dueStr,
            'upiVpa': res.upiVpa,
            'isActive': res.isActive,
            'totalAmount': total,
            'items': res.items,
          };
        }
      });
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Fee structure updated.'), backgroundColor: AppColors.success),
      );
      return;
    }

    try {
      await ref.read(apiClientProvider).updateFeeStructure(id, {
        'termName': res.termName,
        'dueDate': dueStr,
        'upiVpa': res.upiVpa,
        'isActive': res.isActive,
        'items': res.items,
      });
      await _loadData();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Fee structure updated.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to update fee structure.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _deleteFeeStructure(String id) async {
    if (ref.read(authProvider).isDemoMode) {
      setState(() => _structures.removeWhere((s) => s['id'].toString() == id));
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Fee structure removed.'), backgroundColor: AppColors.success),
      );
      return;
    }

    try {
      await ref.read(apiClientProvider).deleteFeeStructure(id);
      await _loadData();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Fee structure removed.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to remove fee structure.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _publishFeeStructure(String structureId, String? sectionId, double concession) async {
    if (ref.read(authProvider).isDemoMode) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Demo: Fee invoices published to students in class.'),
          backgroundColor: AppColors.success,
        ),
      );
      return;
    }

    try {
      final api = ref.read(apiClientProvider);
      final created = sectionId == null
          ? await api.publishFeeStructureToClass(structureId, concession: concession)
          : await api.publishFeeStructureToSection(structureId, sectionId, concession: concession);
      await _loadData();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Published ${created.length} new fee invoice(s).'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to publish fee invoices.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final isParent = ref.watch(authProvider).role == 'Parent';
    final canManage = _canManageFees();
    final filtered = _filteredInvoices();

    final scaffold = Scaffold(
      appBar: AppBar(
        title: Text(l10n.feesTitle, style: AppTypography.titleMedium),
        actions: [
          IconButton(
            tooltip: 'Refresh',
            icon: const Icon(Icons.refresh),
            onPressed: _loadData,
          ),
          if (canManage) ...[
            IconButton(
              tooltip: 'Cash Counter Shift',
              icon: const Icon(Icons.point_of_sale_outlined),
              onPressed: _openCounterShiftDialog,
            ),
            IconButton(
              tooltip: 'Apply Overdue Late Fees',
              icon: const Icon(Icons.schedule_outlined),
              onPressed: _applyOverdueLateFees,
            ),
            IconButton(
              tooltip: 'Send Payment Reminders',
              icon: const Icon(Icons.send_outlined),
              onPressed: _sendReminders,
            ),
          ],
        ],
        bottom: canManage
            ? TabBar(
                tabs: [
                  const Tab(icon: Icon(Icons.receipt_long_outlined, size: 18), text: 'Invoices & Collections'),
                  const Tab(icon: Icon(Icons.tune_outlined, size: 18), text: 'Fee Structures'),
                  Tab(
                    icon: const Icon(Icons.verified_outlined, size: 18),
                    text: _pendingUpiVerifications.isEmpty
                        ? 'UPI Approvals'
                        : 'UPI Approvals (${_pendingUpiVerifications.length})',
                  ),
                ],
              )
            : null,
      ),
      body: canManage
          ? TabBarView(
              children: [
                _buildInvoicesTab(isParent, canManage, filtered),
                FeeStructuresTabView(
                  structures: _structures,
                  classes: _classes,
                  academicYears: _academicYears,
                  isLoading: _loading,
                  onRefresh: _loadData,
                  onCreateStructure: _createFeeStructure,
                  onUpdateStructure: _updateFeeStructure,
                  onDeleteStructure: _deleteFeeStructure,
                  onPublishInvoices: _publishFeeStructure,
                ),
                UpiApprovalsTabView(
                  verifications: _pendingUpiVerifications,
                  isLoading: _loading,
                  onRefresh: _loadData,
                  onVerify: _verifyUpiPayment,
                ),
              ],
            )
          : _buildInvoicesTab(isParent, canManage, filtered),
    );

    if (canManage) {
      return DefaultTabController(length: 3, child: scaffold);
    }
    return scaffold;
  }

  Widget _buildInvoicesTab(bool isParent, bool canManage, List<Map<String, dynamic>> filtered) {
    return _loading
        ? const AppLoader.page()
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
                      color: context.surfaceColor,
                      borderRadius: BorderRadius.circular(16),
                      border: Border.all(color: context.borderColor),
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
                              hintText: 'Search name, roll no, invoice #',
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
                        LayoutBuilder(
                          builder: (context, constraints) {
                            final classDropdown = DropdownButtonFormField<String>(
                              value: _selectedClass,
                              isExpanded: true,
                              decoration: InputDecoration(
                                labelText: 'Class',
                                contentPadding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                                border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                              ),
                              items: _classList
                                  .map((c) => DropdownMenuItem(
                                        value: c,
                                        child: Text(c, overflow: TextOverflow.ellipsis, style: const TextStyle(fontSize: 13)),
                                      ))
                                  .toList(),
                              onChanged: (v) {
                                if (v != null) setState(() => _selectedClass = v);
                              },
                            );
                            final sectionDropdown = DropdownButtonFormField<String>(
                              value: _selectedSection,
                              isExpanded: true,
                              decoration: InputDecoration(
                                labelText: 'Sec',
                                contentPadding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                                border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                              ),
                              items: _sectionList
                                  .map((s) => DropdownMenuItem(
                                        value: s,
                                        child: Text(s, overflow: TextOverflow.ellipsis, style: const TextStyle(fontSize: 13)),
                                      ))
                                  .toList(),
                              onChanged: (v) {
                                if (v != null) setState(() => _selectedSection = v);
                              },
                            );
                            final monthDropdown = DropdownButtonFormField<String>(
                              value: _selectedMonth,
                              isExpanded: true,
                              decoration: InputDecoration(
                                labelText: 'Month',
                                contentPadding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                                border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                              ),
                              items: _monthList
                                  .map((m) => DropdownMenuItem(
                                        value: m,
                                        child: Text(m, overflow: TextOverflow.ellipsis, style: const TextStyle(fontSize: 13)),
                                      ))
                                  .toList(),
                              onChanged: (v) {
                                if (v != null) setState(() => _selectedMonth = v);
                              },
                            );

                            if (!isParent && constraints.maxWidth < 480) {
                              return Column(
                                children: [
                                  Row(
                                    children: [
                                      Expanded(flex: 3, child: classDropdown),
                                      const SizedBox(width: 8),
                                      Expanded(flex: 2, child: sectionDropdown),
                                    ],
                                  ),
                                  const SizedBox(height: 8),
                                  monthDropdown,
                                ],
                              );
                            }

                            return Row(
                              children: [
                                if (!isParent) ...[
                                  Expanded(flex: 3, child: classDropdown),
                                  const SizedBox(width: 8),
                                  Expanded(flex: 2, child: sectionDropdown),
                                  const SizedBox(width: 8),
                                ],
                                Expanded(flex: 4, child: monthDropdown),
                              ],
                            );
                          },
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
                        Text('${_selectedClass} • ${_selectedMonth}', style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
                      ],
                    ),
                  ),
                  const SizedBox(height: 8),

                  if (_loadError != null && filtered.isEmpty)
                    Padding(
                      padding: const EdgeInsets.all(24),
                      child: ErrorPresenter.buildStateCard(
                        context,
                        _loadError!,
                        onRetry: _loadData,
                      ),
                    )
                  else if (filtered.isEmpty)
                    Builder(
                      builder: (tabContext) {
                        final hasUnpublishedStructures = _invoices.isEmpty &&
                            _structures.isNotEmpty &&
                            _selectedClass == 'All' &&
                            _selectedMonth == 'All Months' &&
                            _selectedStatus == 'All' &&
                            _searchController.text.trim().isEmpty;

                        return Container(
                          margin: const EdgeInsets.all(24),
                          padding: const EdgeInsets.all(32),
                          decoration: BoxDecoration(
                            color: context.surfaceColor,
                            borderRadius: BorderRadius.circular(16),
                            border: Border.all(color: context.borderColor),
                          ),
                          child: Column(
                            children: [
                              Icon(Icons.receipt_long_outlined, size: 48, color: context.textSecondaryColor),
                              const SizedBox(height: 12),
                              Text(
                                hasUnpublishedStructures
                                    ? 'No fee invoices published yet'
                                    : 'No fee invoices match your filters',
                                style: AppTypography.titleSmall,
                                textAlign: TextAlign.center,
                              ),
                              const SizedBox(height: 4),
                              Text(
                                hasUnpublishedStructures
                                    ? 'You have ${_structures.length} fee structure(s) saved. Open Fee Structures and click "Publish Invoices" to generate student invoices.'
                                    : 'Try selecting "All Months" or reset class/status filters.',
                                style: TextStyle(color: context.textSecondaryColor, fontSize: 12),
                                textAlign: TextAlign.center,
                              ),
                              if (hasUnpublishedStructures && canManage) ...[
                                const SizedBox(height: 16),
                                FilledButton.icon(
                                  onPressed: () => DefaultTabController.maybeOf(tabContext)?.animateTo(1),
                                  icon: const Icon(Icons.tune, size: 16),
                                  label: const Text('Go to Fee Structures'),
                                ),
                              ],
                            ],
                          ),
                        );
                      },
                    )
                  else
                    ...filtered.map((inv) {
                      return Padding(
                        padding: const EdgeInsets.symmetric(horizontal: 16),
                        child: FeeInvoiceCard(
                          invoice: inv,
                          canManage: canManage,
                          canPayViaUpi: ref.watch(authProvider).isParent || ref.watch(authProvider).role == 'SchoolAdmin',
                          onPayViaUpi: () => _payViaUpi(inv),
                          onResumeUpi: (pending) => _resumePendingUpi(inv, pending),
                          onRecordCounterPayment: () => _recordCounterPayment(inv),
                          onPreviewReceipt: (paymentId, receiptNo) {
                            if (ref.read(authProvider).isDemoMode) return;
                            final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
                            final safeBase = receiptNo.replaceAll(RegExp(r'[^a-zA-Z0-9._-]'), '_');
                            final fileName = '${safeBase.isEmpty ? 'fee-receipt' : safeBase}.pdf';
                            showPdfPreviewDialog(
                              context,
                              title: 'Fee Receipt • $receiptNo',
                              fileName: fileName,
                              fetchPdfBytes: () => ref.read(apiClientProvider).downloadFeeReceiptPdf(paymentId, lang: lang),
                            );
                          },
                          onDownloadReceipt: (paymentId, receiptNo) => _downloadReceipt(paymentId, receiptNo),
                        ),
                      );
                    }),
                ],
              ),
            );
  }

  String? GuidOrNull(String? val) {
    if (val == null) return null;
    return val;
  }
}
