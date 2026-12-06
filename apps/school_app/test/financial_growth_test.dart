import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:l10n/l10n.dart';
import 'package:school_app/features/financial_growth/models/financial_growth_models.dart';
import 'package:school_app/features/financial_growth/presentation/widgets/profit_growth_chart.dart';

void main() {
  test('FinancialGrowthSummary.fromJson parses monthly cashflow and categories', () {
    final summary = FinancialGrowthSummary.fromJson({
      'period': '6m',
      'totalFeeCollected': 500000,
      'totalSalariesPaid': 250000,
      'totalOtherExpenses': 50000,
      'netProfit': 200000,
      'profitMarginPercent': 40.0,
      'monthlySeries': [
        {
          'year': 2026,
          'month': 12,
          'label': 'Dec 26',
          'feeCollected': 500000,
          'salariesPaid': 250000,
          'otherExpenses': 50000,
          'netProfit': 200000,
        }
      ],
      'categoryBreakdown': [
        {'category': 'Utilities', 'totalAmount': 50000, 'count': 2}
      ],
    });

    expect(summary.netProfit, 200000);
    expect(summary.profitMarginPercent, 40.0);
    expect(summary.monthlySeries.length, 1);
    expect(summary.monthlySeries.first.totalOutflow, 300000);
    expect(summary.categoryBreakdown.first.category, 'Utilities');
  });

  testWidgets('ProfitGrowthChart renders legend, summary strip, and CustomPaint', (tester) async {
    const series = [
      MonthlyCashflowPoint(
        year: 2026,
        month: 11,
        label: 'Nov 26',
        feeCollected: 400000,
        salariesPaid: 220000,
        otherExpenses: 40000,
        netProfit: 140000,
      ),
      MonthlyCashflowPoint(
        year: 2026,
        month: 12,
        label: 'Dec 26',
        feeCollected: 500000,
        salariesPaid: 230000,
        otherExpenses: 50000,
        netProfit: 220000,
      ),
    ];

    await tester.pumpWidget(
      const MaterialApp(
        localizationsDelegates: [
          VidyalayaLocalizations.delegate,
          GlobalMaterialLocalizations.delegate,
          GlobalWidgetsLocalizations.delegate,
          GlobalCupertinoLocalizations.delegate,
        ],
        supportedLocales: [Locale('en'), Locale('hi')],
        home: Scaffold(
          body: Padding(
            padding: EdgeInsets.all(16),
            child: ProfitGrowthChart(series: series),
          ),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Fee Collected'), findsOneWidget);
    expect(find.text('Salaries + Expenses'), findsOneWidget);
    expect(find.text('Net Profit'), findsOneWidget);
    expect(find.byType(CustomPaint), findsWidgets);
  });
}
