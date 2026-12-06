class MonthlyCashflowPoint {
  final int year;
  final int month;
  final String label;
  final double feeCollected;
  final double salariesPaid;
  final double otherExpenses;
  final double netProfit;

  const MonthlyCashflowPoint({
    required this.year,
    required this.month,
    required this.label,
    required this.feeCollected,
    required this.salariesPaid,
    required this.otherExpenses,
    required this.netProfit,
  });

  double get totalOutflow => salariesPaid + otherExpenses;

  factory MonthlyCashflowPoint.fromJson(Map<String, dynamic> json) {
    return MonthlyCashflowPoint(
      year: (json['year'] as num?)?.toInt() ?? 0,
      month: (json['month'] as num?)?.toInt() ?? 1,
      label: json['label']?.toString() ?? '',
      feeCollected: (json['feeCollected'] as num?)?.toDouble() ?? 0.0,
      salariesPaid: (json['salariesPaid'] as num?)?.toDouble() ?? 0.0,
      otherExpenses: (json['otherExpenses'] as num?)?.toDouble() ?? 0.0,
      netProfit: (json['netProfit'] as num?)?.toDouble() ?? 0.0,
    );
  }
}

class ExpenseCategoryTotal {
  final String category;
  final double totalAmount;
  final int count;

  const ExpenseCategoryTotal({
    required this.category,
    required this.totalAmount,
    required this.count,
  });

  factory ExpenseCategoryTotal.fromJson(Map<String, dynamic> json) {
    return ExpenseCategoryTotal(
      category: json['category']?.toString() ?? 'Other',
      totalAmount: (json['totalAmount'] as num?)?.toDouble() ?? 0.0,
      count: (json['count'] as num?)?.toInt() ?? 0,
    );
  }
}

class FinancialGrowthSummary {
  final String period;
  final double totalFeeCollected;
  final double totalSalariesPaid;
  final double totalOtherExpenses;
  final double netProfit;
  final double profitMarginPercent;
  final List<MonthlyCashflowPoint> monthlySeries;
  final List<ExpenseCategoryTotal> categoryBreakdown;

  const FinancialGrowthSummary({
    required this.period,
    required this.totalFeeCollected,
    required this.totalSalariesPaid,
    required this.totalOtherExpenses,
    required this.netProfit,
    required this.profitMarginPercent,
    required this.monthlySeries,
    required this.categoryBreakdown,
  });

  factory FinancialGrowthSummary.fromJson(Map<String, dynamic> json) {
    final rawSeries = json['monthlySeries'] as List<dynamic>? ?? const [];
    final rawCategories = json['categoryBreakdown'] as List<dynamic>? ?? const [];
    return FinancialGrowthSummary(
      period: json['period']?.toString() ?? '6m',
      totalFeeCollected: (json['totalFeeCollected'] as num?)?.toDouble() ?? 0.0,
      totalSalariesPaid: (json['totalSalariesPaid'] as num?)?.toDouble() ?? 0.0,
      totalOtherExpenses: (json['totalOtherExpenses'] as num?)?.toDouble() ?? 0.0,
      netProfit: (json['netProfit'] as num?)?.toDouble() ?? 0.0,
      profitMarginPercent: (json['profitMarginPercent'] as num?)?.toDouble() ?? 0.0,
      monthlySeries: rawSeries
          .whereType<Map<String, dynamic>>()
          .map(MonthlyCashflowPoint.fromJson)
          .toList(),
      categoryBreakdown: rawCategories
          .whereType<Map<String, dynamic>>()
          .map(ExpenseCategoryTotal.fromJson)
          .toList(),
    );
  }
}

class SchoolExpenseItem {
  final String id;
  final String title;
  final String category;
  final double amount;
  final String expenseDate;
  final String paymentMode;
  final String? vendorName;
  final String? referenceNumber;
  final String? notes;
  final bool isVoided;

  const SchoolExpenseItem({
    required this.id,
    required this.title,
    required this.category,
    required this.amount,
    required this.expenseDate,
    required this.paymentMode,
    this.vendorName,
    this.referenceNumber,
    this.notes,
    this.isVoided = false,
  });

  factory SchoolExpenseItem.fromJson(Map<String, dynamic> json) {
    return SchoolExpenseItem(
      id: json['id']?.toString() ?? '',
      title: json['title']?.toString() ?? '',
      category: json['category']?.toString() ?? 'Other',
      amount: (json['amount'] as num?)?.toDouble() ?? 0.0,
      expenseDate: json['expenseDate']?.toString() ?? '',
      paymentMode: json['paymentMode']?.toString() ?? 'Cash',
      vendorName: json['vendorName']?.toString(),
      referenceNumber: json['referenceNumber']?.toString(),
      notes: json['notes']?.toString(),
      isVoided: json['isVoided'] == true,
    );
  }
}
