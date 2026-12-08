import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

class MarksStatsBanner extends StatelessWidget {
  final String status;
  final double maxMarks;
  final double passingMarks;
  final double avgMarks;
  final double topMarks;

  const MarksStatsBanner({
    super.key,
    required this.status,
    required this.maxMarks,
    required this.passingMarks,
    required this.avgMarks,
    required this.topMarks,
  });

  Color _getStatusColor(String st) {
    switch (st.toLowerCase()) {
      case 'published':
        return AppColors.success;
      case 'approved':
        return Colors.teal;
      case 'submitted':
        return AppColors.primary;
      case 'draft':
      default:
        return AppColors.warning;
    }
  }

  @override
  Widget build(BuildContext context) {
    final statusColor = _getStatusColor(status);

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
      color: context.surfaceColor,
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Row(
            children: [
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                decoration: BoxDecoration(
                  color: statusColor.withOpacity(0.12),
                  borderRadius: BorderRadius.circular(12),
                  border: Border.all(color: statusColor.withOpacity(0.5)),
                ),
                child: Text(
                  status,
                  style: AppTypography.labelLarge.copyWith(
                    color: statusColor,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ),
              const SizedBox(width: 12),
              Text(
                'Max: ${maxMarks.toInt()} • Pass: ${passingMarks.toInt()}',
                style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.w600),
              ),
            ],
          ),
          Row(
            children: [
              Text(
                'Avg: ${avgMarks.toStringAsFixed(1)}',
                style: AppTypography.labelLarge.copyWith(
                  color: AppColors.primary,
                  fontWeight: FontWeight.bold,
                ),
              ),
              const SizedBox(width: 8),
              Text(
                'Top: ${topMarks.toStringAsFixed(0)}',
                style: AppTypography.labelLarge.copyWith(
                  color: AppColors.success,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
