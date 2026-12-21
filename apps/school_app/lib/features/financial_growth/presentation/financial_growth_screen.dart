import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../models/financial_growth_models.dart';
import 'widgets/profit_growth_chart.dart';

class FinancialGrowthScreen extends ConsumerStatefulWidget {
  const FinancialGrowthScreen({super.key});

  @override
  ConsumerState<FinancialGrowthScreen> createState() => _FinancialGrowthScreenState();
}

class _FinancialGrowthScreenState extends ConsumerState<FinancialGrowthScreen> {
  static const List<String> _categories = [
    'Utilities',
    'Maintenance',
    'Supplies',
    'Transport',
    'Events',
    'Rent',
    'Other',
  ];

  static const List<String> _paymentModes = [
    'Cash',
    'UPI',
    'BankTransfer',
    'Cheque',
  ];

  String _period = '6m';
  bool _isLoading = true;
  FinancialGrowthSummary? _summary;
  List<SchoolExpenseItem> _expenses = [];

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  Future<void> _loadData() async {
    setState(() => _isLoading = true);

    if (ref.read(authProvider).isDemoMode) {
      _populateDemoData();
      setState(() => _isLoading = false);
      return;
    }

    try {
      final client = ref.read(apiClientProvider);
      final results = await Future.wait([
        client.getFinancialGrowth(period: _period),
        client.getSchoolExpenses(),
      ]);

      final growthJson = results[0] as Map<String, dynamic>;
      final expensesJson = results[1] as List<dynamic>;

      if (!mounted) return;
      setState(() {
        _summary = FinancialGrowthSummary.fromJson(growthJson);
        _expenses = expensesJson
            .whereType<Map<String, dynamic>>()
            .map(SchoolExpenseItem.fromJson)
            .toList();
        _isLoading = false;
      });
    } catch (e) {
      if (!mounted) return;
      if (ref.read(authProvider).isDemoMode) {
        _populateDemoData();
      } else {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to load financial data.')),
            backgroundColor: AppColors.error,
          ),
        );
      }
      setState(() => _isLoading = false);
    }
  }

  void _populateDemoData() {
    const series = [
      MonthlyCashflowPoint(year: 2026, month: 7, label: 'Jul 26', feeCollected: 420000, salariesPaid: 240000, otherExpenses: 55000, netProfit: 125000),
      MonthlyCashflowPoint(year: 2026, month: 8, label: 'Aug 26', feeCollected: 380000, salariesPaid: 242000, otherExpenses: 48000, netProfit: 90000),
      MonthlyCashflowPoint(year: 2026, month: 9, label: 'Sep 26', feeCollected: 465000, salariesPaid: 245000, otherExpenses: 62000, netProfit: 158000),
      MonthlyCashflowPoint(year: 2026, month: 10, label: 'Oct 26', feeCollected: 510000, salariesPaid: 245000, otherExpenses: 70000, netProfit: 195000),
      MonthlyCashflowPoint(year: 2026, month: 11, label: 'Nov 26', feeCollected: 430000, salariesPaid: 248000, otherExpenses: 52000, netProfit: 130000),
      MonthlyCashflowPoint(year: 2026, month: 12, label: 'Dec 26', feeCollected: 540000, salariesPaid: 250000, otherExpenses: 61000, netProfit: 229000),
    ];

    _summary = const FinancialGrowthSummary(
      period: '6m',
      totalFeeCollected: 2745000,
      totalSalariesPaid: 1470000,
      totalOtherExpenses: 348000,
      netProfit: 927000,
      profitMarginPercent: 33.77,
      monthlySeries: series,
      categoryBreakdown: [
        ExpenseCategoryTotal(category: 'Utilities', totalAmount: 125000, count: 6),
        ExpenseCategoryTotal(category: 'Transport', totalAmount: 98000, count: 4),
        ExpenseCategoryTotal(category: 'Maintenance', totalAmount: 75000, count: 3),
        ExpenseCategoryTotal(category: 'Supplies', totalAmount: 50000, count: 5),
      ],
    );

    _expenses = const [
      SchoolExpenseItem(id: 'exp-1', title: 'Electricity & Generator Fuel', category: 'Utilities', amount: 24500, expenseDate: '2026-12-03', paymentMode: 'UPI', vendorName: 'JBVNL / HPCL'),
      SchoolExpenseItem(id: 'exp-2', title: 'Bus Diesel & Servicing', category: 'Transport', amount: 32000, expenseDate: '2026-12-01', paymentMode: 'BankTransfer', vendorName: 'City Fleet Motors'),
      SchoolExpenseItem(id: 'exp-3', title: 'Science Lab Consumables', category: 'Supplies', amount: 14800, expenseDate: '2026-11-24', paymentMode: 'Cash', vendorName: 'Apex Scientific'),
    ];
  }

  String _formatCurrency(double amount) {
    final neg = amount < 0;
    final absVal = amount.abs().round();
    final str = absVal.toString();
    if (str.length <= 3) return '${neg ? '-' : ''}₹$str';
    final last3 = str.substring(str.length - 3);
    final rest = str.substring(0, str.length - 3);
    final formattedRest = rest.replaceAllMapped(RegExp(r'(\d)(?=(\d{2})+$)'), (m) => '${m[1]},');
    return '${neg ? '-' : ''}₹$formattedRest,$last3';
  }

  Future<void> _showRecordExpenseDialog() async {
    final titleCtrl = TextEditingController();
    final amountCtrl = TextEditingController();
    final vendorCtrl = TextEditingController();
    final refCtrl = TextEditingController();
    final notesCtrl = TextEditingController();
    String selectedCategory = _categories.first;
    String selectedMode = _paymentModes.first;
    DateTime selectedDate = DateTime.now();

    final l10n = VidyalayaLocalizations.of(context);
    final formKey = GlobalKey<FormState>();
    var submitted = false;
    final saved = await showDialog<bool>(
      context: context,
      builder: (dialogCtx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: const Text('Record School Expense'),
          content: SizedBox(
            width: 420,
            child: SingleChildScrollView(
              child: Form(
                key: formKey,
                autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    TextFormField(
                      controller: titleCtrl,
                      validator: AppValidators.required(l10n),
                      decoration: const InputDecoration(
                        labelText: 'Expense Title *',
                        hintText: 'e.g. Electricity Bill, Bus Fuel',
                        border: OutlineInputBorder(),
                      ),
                    ),
                    const SizedBox(height: 12),
                    Row(
                      children: [
                        Expanded(
                          child: DropdownButtonFormField<String>(
                            value: selectedCategory,
                            decoration: const InputDecoration(
                              labelText: 'Category',
                              border: OutlineInputBorder(),
                            ),
                            items: _categories
                                .map((c) => DropdownMenuItem(value: c, child: Text(c)))
                                .toList(),
                            onChanged: (v) {
                              if (v != null) setDialogState(() => selectedCategory = v);
                            },
                          ),
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: TextFormField(
                            controller: amountCtrl,
                            keyboardType: const TextInputType.numberWithOptions(decimal: true),
                            inputFormatters: AppInputFormatters.decimal(),
                            validator: AppValidators.positiveNumber(l10n),
                            decoration: const InputDecoration(
                              labelText: 'Amount (₹) *',
                              border: OutlineInputBorder(),
                            ),
                          ),
                        ),
                      ],
                    ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          value: selectedMode,
                          decoration: const InputDecoration(
                            labelText: 'Payment Mode',
                            border: OutlineInputBorder(),
                          ),
                          items: _paymentModes
                              .map((m) => DropdownMenuItem(value: m, child: Text(m)))
                              .toList(),
                          onChanged: (v) {
                            if (v != null) setDialogState(() => selectedMode = v);
                          },
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: OutlinedButton.icon(
                          onPressed: () async {
                            final picked = await showDatePicker(
                              context: ctx,
                              initialDate: selectedDate,
                              firstDate: DateTime(2020),
                              lastDate: DateTime(2035),
                            );
                            if (picked != null) {
                              setDialogState(() => selectedDate = picked);
                            }
                          },
                          icon: const Icon(Icons.calendar_today_outlined, size: 16),
                          label: Text(
                            '${selectedDate.year}-${selectedDate.month.toString().padLeft(2, '0')}-${selectedDate.day.toString().padLeft(2, '0')}',
                          ),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  TextField(
                    controller: vendorCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Vendor / Payee (optional)',
                      border: OutlineInputBorder(),
                    ),
                  ),
                  const SizedBox(height: 12),
                  TextField(
                    controller: refCtrl,
                    decoration: const InputDecoration(
                      labelText: 'Bill / Receipt No (optional)',
                      border: OutlineInputBorder(),
                    ),
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: notesCtrl,
                    maxLines: 2,
                    decoration: const InputDecoration(
                      labelText: 'Notes (optional)',
                      border: OutlineInputBorder(),
                    ),
                  ),
                ],
                ),
              ),
            ),
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.of(dialogCtx).pop(false),
              child: const Text('Cancel'),
            ),
            FilledButton(
              onPressed: () async {
                if (!(formKey.currentState?.validate() ?? false)) {
                  setDialogState(() => submitted = true);
                  return;
                }
                final title = titleCtrl.text.trim();
                final amount = double.parse(amountCtrl.text.trim());

                final dateStr =
                    '${selectedDate.year}-${selectedDate.month.toString().padLeft(2, '0')}-${selectedDate.day.toString().padLeft(2, '0')}';

                if (ref.read(authProvider).isDemoMode) {
                  setState(() {
                    _expenses = [
                      SchoolExpenseItem(
                        id: 'exp-${DateTime.now().millisecondsSinceEpoch}',
                        title: title,
                        category: selectedCategory,
                        amount: amount,
                        expenseDate: dateStr,
                        paymentMode: selectedMode,
                        vendorName: vendorCtrl.text.trim(),
                      ),
                      ..._expenses,
                    ];
                  });
                  if (dialogCtx.mounted) Navigator.of(dialogCtx).pop(true);
                  return;
                }

                try {
                  await ref.read(apiClientProvider).recordSchoolExpense(
                        title: title,
                        category: selectedCategory,
                        amount: amount,
                        expenseDate: dateStr,
                        paymentMode: selectedMode,
                        vendorName: vendorCtrl.text.trim(),
                        referenceNumber: refCtrl.text.trim(),
                        notes: notesCtrl.text.trim(),
                      );
                  if (dialogCtx.mounted) Navigator.of(dialogCtx).pop(true);
                } catch (e) {
                  if (ctx.mounted) {
                    ScaffoldMessenger.of(ctx).showSnackBar(
                      SnackBar(
                        content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to record expense.')),
                        backgroundColor: AppColors.error,
                      ),
                    );
                  }
                }
              },
              child: const Text('Save Expense'),
            ),
          ],
        ),
      ),
    );

    if (saved == true && !ref.read(authProvider).isDemoMode) {
      await _loadData();
    }
  }

  Future<void> _voidExpense(SchoolExpenseItem item) async {
    final confirm = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Void Expense?'),
        content: Text('Mark "${item.title}" (${_formatCurrency(item.amount)}) as voided? It will be excluded from profit totals.'),
        actions: [
          TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Cancel')),
          FilledButton(
            style: FilledButton.styleFrom(backgroundColor: AppColors.error),
            onPressed: () => Navigator.of(ctx).pop(true),
            child: const Text('Void'),
          ),
        ],
      ),
    );

    if (confirm != true) return;

    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        _expenses = _expenses.where((e) => e.id != item.id).toList();
      });
      return;
    }

    try {
      await ref.read(apiClientProvider).voidSchoolExpense(item.id, reason: 'Voided by Principal');
      await _loadData();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to void expense.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final summary = _summary;
    final isProfit = (summary?.netProfit ?? 0) >= 0;

    final isCompact = MediaQuery.sizeOf(context).width < 520;

    return Scaffold(
      appBar: AppBar(
        title: Text(
          isHindi
              ? 'वित्तीय विकास एवं खर्च'
              : (isCompact ? 'Financial Growth' : 'Financial Growth & Expenses'),
          style: AppTypography.titleLarge.copyWith(
            fontWeight: FontWeight.bold,
            fontSize: isCompact ? 18 : null,
          ),
          overflow: TextOverflow.ellipsis,
        ),
        actions: [
          Padding(
            padding: const EdgeInsets.only(right: 12),
            child: FilledButton.icon(
              onPressed: _showRecordExpenseDialog,
              style: isCompact
                  ? FilledButton.styleFrom(
                      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                      visualDensity: VisualDensity.compact,
                    )
                  : null,
              icon: const Icon(Icons.add, size: 18),
              label: Text(
                isHindi
                    ? (isCompact ? 'खर्च' : 'खर्च दर्ज करें')
                    : (isCompact ? 'Expense' : 'Record Expense'),
              ),
            ),
          ),
        ],
      ),
      body: _isLoading
          ? const AppLoader.page()
          : RefreshIndicator(
              onRefresh: _loadData,
              child: ListView(
                padding: const EdgeInsets.all(16),
                children: [
                  // Period Selector
                  Wrap(
                    spacing: 8,
                    runSpacing: 8,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      ChoiceChip(
                        label: Text(isHindi ? '6 महीने' : '6 Months'),
                        selected: _period == '6m',
                        onSelected: (_) {
                          setState(() => _period = '6m');
                          _loadData();
                        },
                      ),
                      ChoiceChip(
                        label: Text(isHindi ? '12 महीने' : '12 Months'),
                        selected: _period == '12m',
                        onSelected: (_) {
                          setState(() => _period = '12m');
                          _loadData();
                        },
                      ),
                      ChoiceChip(
                        label: Text(isHindi ? 'वर्तमान वित्त वर्ष (अप्रैल–मार्च)' : 'Current FY (Apr–Mar)'),
                        selected: _period == 'fy',
                        onSelected: (_) {
                          setState(() => _period = 'fy');
                          _loadData();
                        },
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),

                  // 4 KPI Cards
                  if (summary != null)
                    LayoutBuilder(
                      builder: (context, constraints) {
                        final cols = constraints.maxWidth > 900 ? 4 : (constraints.maxWidth >= 340 ? 2 : 1);
                        final cardWidth = (constraints.maxWidth - (cols - 1) * 12) / cols;
                        return Wrap(
                          spacing: 12,
                          runSpacing: 12,
                          children: [
                            _KpiCard(
                              width: cardWidth,
                              title: isHindi ? 'कुल शुल्क संग्रह' : 'Fee Collected',
                              value: _formatCurrency(summary.totalFeeCollected),
                              icon: Icons.currency_rupee,
                              color: AppColors.success,
                            ),
                            _KpiCard(
                              width: cardWidth,
                              title: isHindi ? 'कुल वेतन भुगतान' : 'Salaries Paid',
                              value: _formatCurrency(summary.totalSalariesPaid),
                              icon: Icons.groups_outlined,
                              color: context.primaryColor,
                            ),
                            _KpiCard(
                              width: cardWidth,
                              title: isHindi ? 'अन्य विद्यालय खर्च' : 'Other Expenses',
                              value: _formatCurrency(summary.totalOtherExpenses),
                              icon: Icons.receipt_long_outlined,
                              color: AppColors.warning,
                            ),
                            _KpiCard(
                              width: cardWidth,
                              title: isProfit
                                  ? (isHindi ? 'शुद्ध लाभ (Profit)' : 'Net Profit')
                                  : (isHindi ? 'शुद्ध घाटा (Loss)' : 'Net Loss'),
                              value: _formatCurrency(summary.netProfit),
                              subtitle: '${summary.profitMarginPercent.toStringAsFixed(1)}% margin',
                              icon: isProfit ? Icons.trending_up : Icons.trending_down,
                              color: isProfit ? AppColors.success : AppColors.error,
                            ),
                          ],
                        );
                      },
                    ),
                  const SizedBox(height: 16),

                  // Chart Card
                  Card(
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
                          Text(
                            isHindi ? 'मासिक आय बनाम व्यय एवं लाभ' : 'Monthly Fee Inflow vs. Salaries & Expenses',
                            style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold),
                          ),
                          const SizedBox(height: 12),
                          ProfitGrowthChart(
                            series: summary?.monthlySeries ?? const [],
                            isHindi: isHindi,
                          ),
                        ],
                      ),
                    ),
                  ),
                  const SizedBox(height: 16),

                  // Category Breakdown + Expenses Ledger
                  if (summary != null && summary.categoryBreakdown.isNotEmpty) ...[
                    Card(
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
                            Text(
                              isHindi ? 'श्रेणी के अनुसार खर्च' : 'Expense Breakdown by Category',
                              style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold),
                            ),
                            const SizedBox(height: 10),
                            Wrap(
                              spacing: 10,
                              runSpacing: 8,
                              children: summary.categoryBreakdown.map((c) {
                                return Chip(
                                  avatar: const Icon(Icons.label_outline, size: 16),
                                  label: Text('${c.category}: ${_formatCurrency(c.totalAmount)} (${c.count})'),
                                );
                              }).toList(),
                            ),
                          ],
                        ),
                      ),
                    ),
                    const SizedBox(height: 16),
                  ],

                  // Recent School Expenses Ledger
                  Card(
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
                          Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Text(
                                isHindi ? 'विद्यालय खर्च रजिस्टर' : 'School Expenses Ledger',
                                style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold),
                              ),
                              Text(
                                '${_expenses.length} entries',
                                style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                              ),
                            ],
                          ),
                          const Divider(height: 20),
                          if (_expenses.isEmpty)
                            Padding(
                              padding: const EdgeInsets.symmetric(vertical: 20),
                              child: Center(
                                child: Text(
                                  isHindi ? 'अभी कोई खर्च दर्ज नहीं है।' : 'No expenses recorded yet. Click "Record Expense" to add one.',
                                  style: AppTypography.bodyMedium.copyWith(color: context.textSecondaryColor),
                                ),
                              ),
                            )
                          else
                            ListView.separated(
                              shrinkWrap: true,
                              physics: const NeverScrollableScrollPhysics(),
                              itemCount: _expenses.length,
                              separatorBuilder: (_, __) => const Divider(height: 1),
                              itemBuilder: (_, index) {
                                final item = _expenses[index];
                                return ListTile(
                                  contentPadding: EdgeInsets.zero,
                                  leading: CircleAvatar(
                                    backgroundColor: AppColors.warning.withValues(alpha: 0.12),
                                    child: const Icon(Icons.receipt_outlined, color: AppColors.warning, size: 20),
                                  ),
                                  title: Text(item.title, style: const TextStyle(fontWeight: FontWeight.w600)),
                                  subtitle: Text(
                                    '${item.category} • ${item.expenseDate} • ${item.paymentMode}${item.vendorName != null ? ' • ${item.vendorName}' : ''}',
                                  ),
                                  trailing: Row(
                                    mainAxisSize: MainAxisSize.min,
                                    children: [
                                      Text(
                                        _formatCurrency(item.amount),
                                        style: AppTypography.titleSmall.copyWith(
                                          fontWeight: FontWeight.bold,
                                          color: AppColors.error,
                                        ),
                                      ),
                                      const SizedBox(width: 4),
                                      IconButton(
                                        tooltip: 'Void expense',
                                        icon: const Icon(Icons.block_outlined, size: 18),
                                        onPressed: () => _voidExpense(item),
                                      ),
                                    ],
                                  ),
                                );
                              },
                            ),
                        ],
                      ),
                    ),
                  ),
                ],
              ),
            ),
    );
  }
}

class _KpiCard extends StatelessWidget {
  final double width;
  final String title;
  final String value;
  final String? subtitle;
  final IconData icon;
  final Color color;

  const _KpiCard({
    required this.width,
    required this.title,
    required this.value,
    this.subtitle,
    required this.icon,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: width,
      child: Card(
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(14),
          side: BorderSide(color: context.borderColor),
        ),
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Row(
            children: [
              Container(
                width: 42,
                height: 42,
                decoration: BoxDecoration(
                  color: color.withValues(alpha: 0.12),
                  borderRadius: BorderRadius.circular(10),
                ),
                child: Icon(icon, color: color),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      title,
                      style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                    Text(
                      value,
                      style: AppTypography.titleMedium.copyWith(
                        fontWeight: FontWeight.bold,
                        color: color,
                      ),
                    ),
                    if (subtitle != null)
                      Text(
                        subtitle!,
                        style: AppTypography.bodySmall.copyWith(fontSize: 11, color: context.textSecondaryColor),
                      ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
