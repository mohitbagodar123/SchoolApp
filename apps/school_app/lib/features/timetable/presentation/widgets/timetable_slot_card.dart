import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/timetable_item.dart';
import 'timetable_style.dart';

class TimetableSlotCard extends StatelessWidget {
  final TimetableSlotItem? slot;
  final TeacherSubstitutionItem? substitution;
  final bool isToday;
  final bool isCurrentPeriod;
  final bool isHindi;
  final VoidCallback onTapEdit;
  final VoidCallback? onTapProxy;

  const TimetableSlotCard({
    super.key,
    required this.slot,
    required this.substitution,
    required this.isToday,
    required this.isCurrentPeriod,
    required this.isHindi,
    required this.onTapEdit,
    this.onTapProxy,
  });

  @override
  Widget build(BuildContext context) {
    final currentSlot = slot;
    if (currentSlot == null) {
      return _EmptySlotCard(
        isToday: isToday,
        isCurrentPeriod: isCurrentPeriod,
        isHindi: isHindi,
        onTap: onTapEdit,
      );
    }

    final isDark = context.isDarkMode;
    final hasProxy = substitution != null;
    final subjectStyle = TimetableStyle.subjectColor(
      currentSlot.subjectCode.isNotEmpty ? currentSlot.subjectCode : currentSlot.subjectName,
      isDark: isDark,
    );
    final cardBg = hasProxy
        ? AppColors.secondary.withValues(alpha: isDark ? 0.18 : 0.10)
        : subjectStyle.background;
    final accentColor = hasProxy ? AppColors.secondary : subjectStyle.accent;
    final primaryColor = isDark ? AppColors.primaryLight : AppColors.primary;
    final borderColor = isCurrentPeriod
        ? primaryColor
        : (hasProxy ? AppColors.secondary.withValues(alpha: 0.5) : context.borderColor);

    return Material(
      color: cardBg,
      borderRadius: BorderRadius.circular(AppRadius.md),
      child: InkWell(
        borderRadius: BorderRadius.circular(AppRadius.md),
        onTap: onTapEdit,
        child: Container(
          constraints: const BoxConstraints(minHeight: 108),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(AppRadius.md),
            border: Border.all(color: borderColor, width: isCurrentPeriod ? 2 : 1),
          ),
          child: ClipRRect(
            borderRadius: BorderRadius.circular(AppRadius.md - 1),
            child: IntrinsicHeight(
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Container(width: 4, color: accentColor),
                  Expanded(
                    child: Padding(
                      padding: const EdgeInsets.all(AppSpacing.sm + 2),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: [
                          _buildHeader(context, currentSlot, hasProxy),
                          const SizedBox(height: AppSpacing.xs),
                          _buildTeacherRow(context, currentSlot, substitution),
                          const SizedBox(height: AppSpacing.xs),
                          _buildFooter(context, currentSlot),
                        ],
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget _buildHeader(BuildContext context, TimetableSlotItem currentSlot, bool hasProxy) {
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Expanded(
          child: Text(
            currentSlot.subjectName,
            style: AppTypography.titleSmall.copyWith(
              color: context.textPrimaryColor,
              height: isHindi ? 1.35 : 1.2,
            ),
            maxLines: 2,
            overflow: TextOverflow.ellipsis,
          ),
        ),
        if (hasProxy) ...[
          const SizedBox(width: 4),
          _StatusBadge(
            label: isHindi ? 'प्रतिस्थापन' : 'PROXY',
            color: AppColors.secondary,
          ),
        ] else if (isCurrentPeriod) ...[
          const SizedBox(width: 4),
          _StatusBadge(
            label: isHindi ? 'अभी' : 'NOW',
            color: AppColors.primary,
          ),
        ],
      ],
    );
  }

  Widget _buildTeacherRow(
    BuildContext context,
    TimetableSlotItem currentSlot,
    TeacherSubstitutionItem? activeSub,
  ) {
    if (activeSub != null) {
      return Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            currentSlot.teacherName,
            style: AppTypography.bodySmall.copyWith(
              color: AppColors.textMuted,
              decoration: TextDecoration.lineThrough,
            ),
            maxLines: 1,
            overflow: TextOverflow.ellipsis,
          ),
          Row(
            children: [
              const Icon(Icons.swap_horiz_rounded, size: 14, color: AppColors.secondary),
              const SizedBox(width: 4),
              Expanded(
                child: Text(
                  activeSub.substituteTeacherName,
                  style: AppTypography.bodySmall.copyWith(
                    color: context.textPrimaryColor,
                    fontWeight: FontWeight.bold,
                  ),
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                ),
              ),
            ],
          ),
        ],
      );
    }

    return Row(
      children: [
        Icon(Icons.person_outline, size: 14, color: context.textSecondaryColor),
        const SizedBox(width: 4),
        Expanded(
          child: Text(
            currentSlot.teacherName,
            style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
            maxLines: 1,
            overflow: TextOverflow.ellipsis,
          ),
        ),
      ],
    );
  }

  Widget _buildFooter(BuildContext context, TimetableSlotItem currentSlot) {
    return Row(
      children: [
        Container(
          padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
          decoration: BoxDecoration(
            color: context.surfaceColor.withValues(alpha: 0.85),
            borderRadius: BorderRadius.circular(AppRadius.sm),
            border: Border.all(color: context.borderColor),
          ),
          child: Text(
            currentSlot.roomNumber?.isNotEmpty == true
                ? currentSlot.roomNumber!
                : (isHindi ? 'कक्ष' : 'Room'),
            style: TextStyle(fontSize: 10, color: context.textSecondaryColor),
          ),
        ),
        const Spacer(),
        if (onTapProxy != null)
          InkWell(
            borderRadius: BorderRadius.circular(AppRadius.sm),
            onTap: onTapProxy,
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 6),
              child: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(
                    Icons.swap_horiz_rounded,
                    size: 13,
                    color: context.isDarkMode ? AppColors.primaryLight : AppColors.primary,
                  ),
                  const SizedBox(width: 3),
                  Text(
                    isHindi ? 'प्रॉक्सी' : 'Proxy',
                    style: TextStyle(
                      fontSize: 11,
                      fontWeight: FontWeight.w600,
                      color: context.isDarkMode ? AppColors.primaryLight : AppColors.primary,
                    ),
                  ),
                ],
              ),
            ),
          ),
      ],
    );
  }
}

class _EmptySlotCard extends StatelessWidget {
  final bool isToday;
  final bool isCurrentPeriod;
  final bool isHindi;
  final VoidCallback onTap;

  const _EmptySlotCard({
    required this.isToday,
    required this.isCurrentPeriod,
    required this.isHindi,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Material(
      color: isToday ? AppColors.primary.withValues(alpha: 0.02) : context.surfaceColor,
      borderRadius: BorderRadius.circular(AppRadius.md),
      child: InkWell(
        borderRadius: BorderRadius.circular(AppRadius.md),
        onTap: onTap,
        child: Container(
          constraints: const BoxConstraints(minHeight: 108),
          padding: const EdgeInsets.all(AppSpacing.md),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(AppRadius.md),
            border: Border.all(
              color: isCurrentPeriod ? AppColors.primary : context.borderColor,
              width: isCurrentPeriod ? 2 : 1,
            ),
          ),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Icon(
                Icons.add_circle_outline_rounded,
                size: 22,
                color: AppColors.textMuted.withValues(alpha: 0.7),
              ),
              const SizedBox(height: AppSpacing.xs),
              Text(
                isHindi ? 'कक्षा जोड़ें' : 'Assign Class',
                style: AppTypography.bodySmall.copyWith(
                  color: AppColors.textMuted,
                  fontWeight: FontWeight.w500,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _StatusBadge extends StatelessWidget {
  final String label;
  final Color color;

  const _StatusBadge({required this.label, required this.color});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
      decoration: BoxDecoration(
        color: color,
        borderRadius: BorderRadius.circular(AppRadius.pill),
      ),
      child: Text(
        label,
        style: const TextStyle(
          fontSize: 9,
          fontWeight: FontWeight.bold,
          color: Colors.white,
        ),
      ),
    );
  }
}
