import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

class AttendanceCalendarCard extends StatelessWidget {
  final List<Map<String, dynamic>> history;
  final bool isHindi;

  const AttendanceCalendarCard({
    super.key,
    required this.history,
    this.isHindi = false,
  });

  @override
  Widget build(BuildContext context) {
    final now = DateTime.now();
    final daysInMonth = DateUtils.getDaysInMonth(now.year, now.month);
    final firstWeekday = DateTime(now.year, now.month, 1).weekday; // 1=Mon..7=Sun

    final statusByDay = <int, String>{};
    for (final item in history) {
      final parsed = DateTime.tryParse((item['date'] ?? '').toString());
      if (parsed != null && parsed.year == now.year && parsed.month == now.month) {
        statusByDay[parsed.day] = (item['status'] ?? 'Present').toString();
      }
    }

    const weekdays = ['M', 'T', 'W', 'T', 'F', 'S', 'S'];
    final totalCells = (firstWeekday - 1) + daysInMonth;

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Icon(Icons.calendar_month, color: AppColors.success, size: 20),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: Text(
                    isHindi ? 'मासिक उपस्थिति कैलेंडर' : 'Monthly Attendance Calendar',
                    style: AppTypography.titleMedium,
                  ),
                ),
                Text(
                  '${now.year}-${now.month.toString().padLeft(2, '0')}',
                  style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.md),
            Row(
              children: weekdays
                  .map(
                    (w) => Expanded(
                      child: Center(
                        child: Text(
                          w,
                          style: AppTypography.bodySmall.copyWith(
                            color: AppColors.textMuted,
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                      ),
                    ),
                  )
                  .toList(),
            ),
            const SizedBox(height: AppSpacing.sm),
            GridView.builder(
              shrinkWrap: true,
              physics: const NeverScrollableScrollPhysics(),
              gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                crossAxisCount: 7,
                mainAxisSpacing: 6,
                crossAxisSpacing: 6,
                childAspectRatio: 1.25,
              ),
              itemCount: totalCells,
              itemBuilder: (context, index) {
                if (index < firstWeekday - 1) return const SizedBox.shrink();
                final day = index - (firstWeekday - 1) + 1;
                final status = statusByDay[day];
                final isSunday = DateTime(now.year, now.month, day).weekday == DateTime.sunday;

                Color bg = context.backgroundColor;
                Color fg = isSunday ? AppColors.textMuted : context.textPrimaryColor;
                if (status == 'Present') {
                  bg = AppColors.success.withValues(alpha: 0.16);
                  fg = AppColors.success;
                } else if (status == 'Absent') {
                  bg = AppColors.error.withValues(alpha: 0.16);
                  fg = AppColors.error;
                } else if (status == 'Late' || status == 'HalfDay') {
                  bg = AppColors.warning.withValues(alpha: 0.18);
                  fg = AppColors.warning;
                } else if (status == 'Excused') {
                  bg = AppColors.primary.withValues(alpha: 0.16);
                  fg = AppColors.primary;
                }

                return Container(
                  decoration: BoxDecoration(
                    color: bg,
                    borderRadius: BorderRadius.circular(AppRadius.sm),
                    border: day == now.day ? Border.all(color: AppColors.primary, width: 1.5) : null,
                  ),
                  child: Center(
                    child: Text(
                      '$day',
                      style: TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: fg),
                    ),
                  ),
                );
              },
            ),
            const SizedBox(height: AppSpacing.md),
            Wrap(
              spacing: AppSpacing.md,
              runSpacing: 4,
              children: [
                _LegendDot(color: AppColors.success, label: isHindi ? 'उपस्थित' : 'Present'),
                _LegendDot(color: AppColors.error, label: isHindi ? 'अनुपस्थित' : 'Absent'),
                _LegendDot(color: AppColors.warning, label: isHindi ? 'विलंब' : 'Late'),
                _LegendDot(color: AppColors.primary, label: isHindi ? 'अवकाश' : 'Excused'),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _LegendDot extends StatelessWidget {
  final Color color;
  final String label;

  const _LegendDot({required this.color, required this.label});

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(width: 8, height: 8, decoration: BoxDecoration(color: color, shape: BoxShape.circle)),
        const SizedBox(width: 4),
        Text(label, style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
      ],
    );
  }
}
