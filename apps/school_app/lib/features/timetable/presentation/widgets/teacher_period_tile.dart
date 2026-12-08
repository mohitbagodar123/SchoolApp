import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/timetable_item.dart';
import 'timetable_style.dart';

class TeacherCurrentClassCard extends StatelessWidget {
  final TimetablePeriodInfo period;
  final TimetableSlotItem slot;
  final String sectionLabel;
  final bool isLive;
  final bool isHindi;

  const TeacherCurrentClassCard({
    super.key,
    required this.period,
    required this.slot,
    required this.sectionLabel,
    required this.isLive,
    required this.isHindi,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      margin: const EdgeInsets.only(bottom: AppSpacing.md),
      padding: const EdgeInsets.all(AppSpacing.lg),
      decoration: BoxDecoration(
        color: AppColors.primary.withValues(alpha: 0.06),
        borderRadius: BorderRadius.circular(AppRadius.md),
        border: Border.all(color: AppColors.primary.withValues(alpha: 0.35)),
      ),
      child: Row(
        children: [
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
            decoration: BoxDecoration(
              color: isLive ? AppColors.primary : AppColors.secondary,
              borderRadius: BorderRadius.circular(AppRadius.pill),
            ),
            child: Text(
              isLive
                  ? (isHindi ? 'अभी चल रही कक्षा' : 'IN PROGRESS')
                  : (isHindi ? 'अगली कक्षा' : 'UP NEXT'),
              style: const TextStyle(fontSize: 10, fontWeight: FontWeight.bold, color: Colors.white),
            ),
          ),
          const SizedBox(width: AppSpacing.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  '${slot.subjectName} • $sectionLabel',
                  style: AppTypography.titleSmall,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                ),
                const SizedBox(height: 2),
                Text(
                  'P${period.periodNumber} (${period.timeRange}) • ${slot.roomNumber ?? (isHindi ? 'कक्ष' : 'Room')}',
                  style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class TeacherPeriodTile extends StatelessWidget {
  final TimetablePeriodInfo period;
  final TimetableSlotItem? slot;
  final String? sectionLabel;
  final bool isCurrent;
  final bool isHindi;

  const TeacherPeriodTile({
    super.key,
    required this.period,
    required this.slot,
    required this.sectionLabel,
    required this.isCurrent,
    required this.isHindi,
  });

  @override
  Widget build(BuildContext context) {
    final currentSlot = slot;
    final subjectStyle = currentSlot != null
        ? TimetableStyle.subjectColor(
            currentSlot.subjectCode.isNotEmpty ? currentSlot.subjectCode : currentSlot.subjectName,
            isDark: context.isDarkMode,
          )
        : null;

    return Container(
      margin: const EdgeInsets.only(bottom: AppSpacing.sm),
      decoration: BoxDecoration(
        color: currentSlot != null ? subjectStyle!.background : context.surfaceColor,
        borderRadius: BorderRadius.circular(AppRadius.md),
        border: Border.all(
          color: isCurrent ? AppColors.primary : context.borderColor,
          width: isCurrent ? 2 : 1,
        ),
      ),
      child: ClipRRect(
        borderRadius: BorderRadius.circular(AppRadius.md - 1),
        child: IntrinsicHeight(
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Container(
                width: 4,
                color: currentSlot != null ? subjectStyle!.accent : AppColors.success,
              ),
              Expanded(
                child: Padding(
                  padding: const EdgeInsets.all(AppSpacing.md),
                  child: Row(
                    children: [
                      SizedBox(
                        width: 82,
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            Text(
                              'P${period.periodNumber}',
                              style: AppTypography.titleSmall.copyWith(
                                color: isCurrent ? AppColors.primary : context.textPrimaryColor,
                              ),
                            ),
                            const SizedBox(height: 2),
                            Text(
                              period.timeRange,
                              style: AppTypography.bodySmall.copyWith(fontSize: 11),
                            ),
                          ],
                        ),
                      ),
                      const SizedBox(width: AppSpacing.md),
                      if (currentSlot != null) ...[
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            mainAxisAlignment: MainAxisAlignment.center,
                            children: [
                              Text(
                                currentSlot.subjectName,
                                style: AppTypography.titleSmall,
                                maxLines: 2,
                                overflow: TextOverflow.ellipsis,
                              ),
                              const SizedBox(height: 2),
                              Text(
                                '${sectionLabel ?? 'Class'} • ${currentSlot.roomNumber ?? (isHindi ? 'कक्ष' : 'Room')}',
                                style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(width: AppSpacing.sm),
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                          decoration: BoxDecoration(
                            color: context.surfaceColor.withValues(alpha: 0.9),
                            borderRadius: BorderRadius.circular(AppRadius.pill),
                            border: Border.all(color: context.borderColor),
                          ),
                          child: Text(
                            isCurrent
                                ? (isHindi ? 'अभी' : 'NOW')
                                : (isHindi ? 'शिक्षण' : 'Teaching'),
                            style: TextStyle(
                              fontSize: 11,
                              fontWeight: FontWeight.bold,
                              color: isCurrent ? AppColors.primary : subjectStyle!.accent,
                            ),
                          ),
                        ),
                      ] else ...[
                        Expanded(
                          child: Text(
                            isHindi ? 'खाली कालांश — प्रॉक्सी के लिए उपलब्ध' : 'Free Period — Available for Proxy',
                            style: AppTypography.bodySmall.copyWith(
                              color: AppColors.success,
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                        ),
                        const SizedBox(width: AppSpacing.sm),
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                          decoration: BoxDecoration(
                            color: AppColors.success.withValues(alpha: 0.12),
                            borderRadius: BorderRadius.circular(AppRadius.pill),
                          ),
                          child: Text(
                            isHindi ? 'खाली' : 'Free',
                            style: const TextStyle(
                              fontSize: 11,
                              fontWeight: FontWeight.bold,
                              color: AppColors.success,
                            ),
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
