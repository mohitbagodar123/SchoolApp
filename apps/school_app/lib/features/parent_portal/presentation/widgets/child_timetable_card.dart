import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

class ChildTimetableCard extends StatelessWidget {
  final List<Map<String, dynamic>> todaySlots;
  final List<Map<String, dynamic>> substitutions;
  final bool isHindi;

  const ChildTimetableCard({
    super.key,
    required this.todaySlots,
    required this.substitutions,
    this.isHindi = false,
  });

  @override
  Widget build(BuildContext context) {
    final subByPeriod = <int, Map<String, dynamic>>{};
    for (final s in substitutions) {
      final p = (s['periodNumber'] as num?)?.toInt();
      if (p != null) subByPeriod[p] = s;
    }

    final sorted = [...todaySlots]
      ..sort((a, b) => ((a['periodNumber'] as num?) ?? 0).compareTo((b['periodNumber'] as num?) ?? 0));

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Icon(Icons.schedule, color: AppColors.secondary, size: 20),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: Text(
                    isHindi ? 'आज की कक्षा समय-सारणी' : "Today's Class Timetable",
                    style: AppTypography.titleMedium,
                  ),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.md),
            if (sorted.isEmpty)
              Text(
                isHindi ? 'आज कोई कक्षा निर्धारित नहीं है।' : 'No classes scheduled for today.',
                style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
              )
            else
              Column(
                children: sorted.map((slot) {
                  final period = (slot['periodNumber'] as num?)?.toInt() ?? 0;
                  final proxy = subByPeriod[period];
                  final subject = (slot['subjectName'] ?? 'Subject').toString();
                  final teacher = proxy != null
                      ? '${proxy['substituteTeacherName']} (Proxy)'
                      : (slot['teacherName'] ?? '').toString();
                  final time = '${slot['startTime'] ?? ''} - ${slot['endTime'] ?? ''}';

                  return Padding(
                    padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                    child: Row(
                      children: [
                        Container(
                          width: 34,
                          height: 34,
                          decoration: BoxDecoration(
                            color: (proxy != null ? AppColors.warning : AppColors.primary).withValues(alpha: 0.12),
                            borderRadius: BorderRadius.circular(AppRadius.sm),
                          ),
                          child: Center(
                            child: Text(
                              'P$period',
                              style: TextStyle(
                                fontSize: 12,
                                fontWeight: FontWeight.bold,
                                color: proxy != null ? AppColors.warning : AppColors.primary,
                              ),
                            ),
                          ),
                        ),
                        const SizedBox(width: AppSpacing.md),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(subject, style: AppTypography.bodyMedium.copyWith(fontWeight: FontWeight.w600)),
                              Text(
                                '$time${teacher.isNotEmpty ? ' • $teacher' : ''}',
                                style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                                overflow: TextOverflow.ellipsis,
                              ),
                            ],
                          ),
                        ),
                        if (proxy != null)
                          Container(
                            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                            decoration: BoxDecoration(
                              color: AppColors.warning.withValues(alpha: 0.15),
                              borderRadius: BorderRadius.circular(AppRadius.pill),
                            ),
                            child: const Text(
                              'PROXY',
                              style: TextStyle(fontSize: 10, fontWeight: FontWeight.bold, color: AppColors.warning),
                            ),
                          ),
                      ],
                    ),
                  );
                }).toList(),
              ),
          ],
        ),
      ),
    );
  }
}
