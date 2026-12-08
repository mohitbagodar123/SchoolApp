import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/timetable_item.dart';

class SubstitutionRosterCard extends StatelessWidget {
  final TeacherSubstitutionItem item;
  final String sectionLabel;
  final bool isHindi;
  final VoidCallback onCancel;

  const SubstitutionRosterCard({
    super.key,
    required this.item,
    required this.sectionLabel,
    required this.isHindi,
    required this.onCancel,
  });

  @override
  Widget build(BuildContext context) {
    final isCancelled = item.status == 'Cancelled';

    return Card(
      elevation: 0,
      margin: const EdgeInsets.only(bottom: AppSpacing.sm + 2),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(AppRadius.md),
        side: BorderSide(
          color: isCancelled ? context.borderColor : AppColors.secondary.withValues(alpha: 0.45),
        ),
      ),
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.md + 2),
        child: Row(
          children: [
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
              decoration: BoxDecoration(
                color: isCancelled ? context.dividerColor : AppColors.secondary.withValues(alpha: 0.14),
                borderRadius: BorderRadius.circular(AppRadius.sm),
              ),
              child: Column(
                children: [
                  Text(
                    'P${item.periodNumber}',
                    style: TextStyle(
                      fontWeight: FontWeight.bold,
                      fontSize: 16,
                      color: isCancelled ? context.textSecondaryColor : AppColors.secondary,
                    ),
                  ),
                  Text(
                    isHindi ? 'कालांश' : 'Period',
                    style: const TextStyle(fontSize: 10, color: AppColors.textMuted),
                  ),
                ],
              ),
            ),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Wrap(
                    spacing: AppSpacing.sm,
                    runSpacing: AppSpacing.xs,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      Text(sectionLabel, style: AppTypography.titleSmall),
                      Container(
                        padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                        decoration: BoxDecoration(
                          color: AppColors.primary.withValues(alpha: 0.1),
                          borderRadius: BorderRadius.circular(AppRadius.sm),
                        ),
                        child: Text(
                          item.subjectName,
                          style: const TextStyle(
                            fontSize: 11,
                            fontWeight: FontWeight.bold,
                            color: AppColors.primary,
                          ),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 4),
                  Wrap(
                    spacing: 6,
                    runSpacing: 2,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      Text(
                        item.originalTeacherName,
                        style: const TextStyle(
                          fontSize: 12,
                          color: AppColors.error,
                          decoration: TextDecoration.lineThrough,
                        ),
                      ),
                      const Icon(Icons.arrow_forward_rounded, size: 14, color: AppColors.textMuted),
                      Text(
                        item.substituteTeacherName,
                        style: const TextStyle(
                          fontSize: 13,
                          fontWeight: FontWeight.bold,
                          color: AppColors.success,
                        ),
                      ),
                    ],
                  ),
                  if (item.reason.isNotEmpty) ...[
                    const SizedBox(height: 2),
                    Text(
                      isHindi ? 'कारण: ${item.reason}' : 'Reason: ${item.reason}',
                      style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                    ),
                  ],
                ],
              ),
            ),
            if (!isCancelled)
              IconButton(
                tooltip: isHindi ? 'प्रॉक्सी रद्द करें' : 'Cancel Proxy',
                icon: const Icon(Icons.cancel_outlined, color: AppColors.error),
                onPressed: onCancel,
              )
            else
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                decoration: BoxDecoration(
                  color: context.dividerColor,
                  borderRadius: BorderRadius.circular(AppRadius.sm),
                ),
                child: Text(
                  isHindi ? 'रद्द' : 'Cancelled',
                  style: const TextStyle(fontSize: 11, color: AppColors.textMuted),
                ),
              ),
          ],
        ),
      ),
    );
  }
}
