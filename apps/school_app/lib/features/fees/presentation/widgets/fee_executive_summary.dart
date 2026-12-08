import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

class FeeExecutiveSummary extends StatelessWidget {
  final Map<String, dynamic>? summary;

  const FeeExecutiveSummary({super.key, required this.summary});

  @override
  Widget build(BuildContext context) {
    final billed = (summary?['totalBilled'] as num?)?.toDouble() ?? 0.0;
    final collected = (summary?['totalCollected'] as num?)?.toDouble() ?? 0.0;
    final outstanding = (summary?['totalOutstanding'] as num?)?.toDouble() ?? 0.0;
    final invoicesCount = (summary?['totalInvoices'] as num?)?.toInt() ?? 0;
    final pct = billed > 0 ? (collected / billed) * 100 : 0.0;

    return Container(
      margin: const EdgeInsets.fromLTRB(16, 12, 16, 8),
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: context.surfaceColor,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: context.borderColor),
      ),
      child: Column(
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Total Billed', style: TextStyle(color: context.textSecondaryColor, fontSize: 12)),
                  const SizedBox(height: 2),
                  Text('₹ ${billed.toStringAsFixed(0)}', style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold)),
                ],
              ),
              Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('Collected', style: TextStyle(color: AppColors.success, fontSize: 12, fontWeight: FontWeight.bold)),
                  const SizedBox(height: 2),
                  Text('₹ ${collected.toStringAsFixed(0)}', style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold, color: AppColors.success)),
                ],
              ),
              Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('Outstanding', style: TextStyle(color: AppColors.error, fontSize: 12, fontWeight: FontWeight.bold)),
                  const SizedBox(height: 2),
                  Text('₹ ${outstanding.toStringAsFixed(0)}', style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold, color: AppColors.error)),
                ],
              ),
              Column(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: [
                  Text('Invoices', style: TextStyle(color: context.textSecondaryColor, fontSize: 12)),
                  const SizedBox(height: 2),
                  Text('$invoicesCount', style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold)),
                ],
              ),
            ],
          ),
          const SizedBox(height: 12),
          ClipRRect(
            borderRadius: BorderRadius.circular(6),
            child: LinearProgressIndicator(
              value: (pct / 100).clamp(0.0, 1.0),
              minHeight: 8,
              backgroundColor: context.borderColor,
              valueColor: const AlwaysStoppedAnimation<Color>(AppColors.success),
            ),
          ),
          const SizedBox(height: 6),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text('${pct.toStringAsFixed(1)}% Recovery', style: const TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: AppColors.success)),
              Text('School Target: 100%', style: TextStyle(fontSize: 11, color: context.textSecondaryColor)),
            ],
          ),
        ],
      ),
    );
  }
}
