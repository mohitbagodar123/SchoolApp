import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/timetable_item.dart';
import 'timetable_slot_card.dart';
import 'timetable_style.dart';

class TimetableMobileTimeline extends StatelessWidget {
  final int selectedDay;
  final int todayWeekday;
  final TimeOfDay nowTime;
  final bool isHindi;
  final List<TimetablePeriodInfo> periods;
  final List<TimetableDayInfo> days;
  final ValueChanged<int> onSelectDay;
  final VoidCallback onSwitchToWeekView;
  final TimetableSlotItem? Function(int dayOfWeek, int periodNumber) findSlot;
  final TeacherSubstitutionItem? Function(int dayOfWeek, int periodNumber) findSubstitution;
  final void Function(int dayOfWeek, int periodNumber, TimetableSlotItem? existing) onEditSlot;
  final void Function(TimetableSlotItem slot) onAssignProxy;

  const TimetableMobileTimeline({
    super.key,
    required this.selectedDay,
    required this.todayWeekday,
    required this.nowTime,
    required this.isHindi,
    this.periods = TimetableStyle.periods,
    this.days = TimetableStyle.days,
    required this.onSelectDay,
    required this.onSwitchToWeekView,
    required this.findSlot,
    required this.findSubstitution,
    required this.onEditSlot,
    required this.onAssignProxy,
  });

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        _buildDayPillBar(context),
        const Divider(height: 1),
        Expanded(
          child: ListView.builder(
            padding: const EdgeInsets.all(AppSpacing.lg),
            itemCount: periods.length,
            itemBuilder: (context, index) {
              final period = periods[index];
              final slot = findSlot(selectedDay, period.periodNumber);
              final sub = findSubstitution(selectedDay, period.periodNumber);
              final isToday = selectedDay == todayWeekday;
              final isCurrent = isToday && period.isActiveAt(nowTime);

              return Column(
                children: [
                  Padding(
                    padding: const EdgeInsets.only(bottom: AppSpacing.md),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        _buildTimeRail(context, period, isCurrent),
                        const SizedBox(width: AppSpacing.sm),
                        Expanded(
                          child: TimetableSlotCard(
                            slot: slot,
                            substitution: sub,
                            isToday: isToday,
                            isCurrentPeriod: isCurrent,
                            isHindi: isHindi,
                            onTapEdit: () => onEditSlot(selectedDay, period.periodNumber, slot),
                            onTapProxy: slot != null ? () => onAssignProxy(slot) : null,
                          ),
                        ),
                      ],
                    ),
                  ),
                  if (period.breakAfterEn != null) ...[
                    BreakDividerBand(period: period, isHindi: isHindi),
                    const SizedBox(height: AppSpacing.md),
                  ],
                ],
              );
            },
          ),
        ),
      ],
    );
  }

  Widget _buildDayPillBar(BuildContext context) {
    return Container(
      color: context.surfaceColor,
      padding: const EdgeInsets.fromLTRB(AppSpacing.lg, AppSpacing.sm, AppSpacing.sm, AppSpacing.sm),
      child: Row(
        children: [
          Expanded(
            child: SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              child: Row(
                children: days.map((d) {
                  final isSelected = d.dayOfWeek == selectedDay;
                  final isToday = d.dayOfWeek == todayWeekday;
                  return Padding(
                    padding: const EdgeInsets.only(right: AppSpacing.sm),
                    child: InkWell(
                      borderRadius: BorderRadius.circular(AppRadius.pill),
                      onTap: () => onSelectDay(d.dayOfWeek),
                      child: Container(
                        constraints: const BoxConstraints(minHeight: 44, minWidth: 56),
                        padding: const EdgeInsets.symmetric(horizontal: AppSpacing.md, vertical: AppSpacing.sm),
                        decoration: BoxDecoration(
                          color: isSelected ? context.primaryColor : context.backgroundColor,
                          borderRadius: BorderRadius.circular(AppRadius.pill),
                          border: Border.all(
                            color: isSelected
                                ? context.primaryColor
                                : (isToday ? context.primaryColor.withValues(alpha: 0.45) : context.borderColor),
                          ),
                        ),
                        alignment: Alignment.center,
                        child: Row(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            Text(
                              d.shortLabel(isHindi),
                              style: TextStyle(
                                fontSize: 13,
                                fontWeight: isSelected || isToday ? FontWeight.bold : FontWeight.w500,
                                color: isSelected ? Colors.white : context.textPrimaryColor,
                              ),
                            ),
                            if (isToday) ...[
                              const SizedBox(width: 4),
                              Container(
                                width: 6,
                                height: 6,
                                decoration: BoxDecoration(
                                  color: isSelected ? Colors.white : context.primaryColor,
                                  shape: BoxShape.circle,
                                ),
                              ),
                            ],
                          ],
                        ),
                      ),
                    ),
                  );
                }).toList(),
              ),
            ),
          ),
          IconButton(
            tooltip: isHindi ? 'साप्ताहिक ग्रिड' : 'Week Grid',
            icon: Icon(Icons.grid_view_rounded, color: context.primaryColor),
            onPressed: onSwitchToWeekView,
          ),
        ],
      ),
    );
  }

  Widget _buildTimeRail(BuildContext context, TimetablePeriodInfo period, bool isCurrent) {
    return SizedBox(
      width: 78,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Text(
                'P${period.periodNumber}',
                style: AppTypography.titleSmall.copyWith(
                  color: isCurrent ? context.primaryColor : context.textPrimaryColor,
                ),
              ),
              if (isCurrent) ...[
                const SizedBox(width: 4),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 5, vertical: 1),
                  decoration: BoxDecoration(
                    color: context.primaryColor,
                    borderRadius: BorderRadius.circular(AppRadius.pill),
                  ),
                  child: Text(
                    isHindi ? 'अभी' : 'NOW',
                    style: const TextStyle(fontSize: 8, fontWeight: FontWeight.bold, color: Colors.white),
                  ),
                ),
              ],
            ],
          ),
          const SizedBox(height: 2),
          Text(
            period.timeRange,
            style: AppTypography.bodySmall.copyWith(fontSize: 11),
          ),
        ],
      ),
    );
  }
}
