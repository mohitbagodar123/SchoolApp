import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

class HomeworkStreakCard extends StatelessWidget {
  final List<Map<String, dynamic>> assignments;
  final String studentId;
  final bool isHindi;
  final VoidCallback onOpenHomework;

  const HomeworkStreakCard({
    super.key,
    required this.assignments,
    required this.studentId,
    required this.onOpenHomework,
    this.isHindi = false,
  });

  @override
  Widget build(BuildContext context) {
    final total = assignments.length;
    var completed = 0;
    var dueSoon = 0;
    final today = DateTime.now();

    for (final hw in assignments) {
      final completions = (hw['completions'] as List<dynamic>? ?? []);
      if (completions.any((c) => c is Map && c['isCompleted'] == true && (c['studentId'] == null || c['studentId'].toString() == studentId))) {
        completed++;
      } else {
        final due = DateTime.tryParse((hw['dueDate'] ?? '').toString());
        if (due != null && due.difference(today).inDays <= 1) {
          dueSoon++;
        }
      }
    }

    final ratio = total > 0 ? completed / total : 0.0;

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Icon(Icons.menu_book, color: AppColors.primary, size: 20),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: Text(
                    isHindi ? 'गृहकार्य प्रगति' : 'Homework Progress',
                    style: AppTypography.titleMedium,
                  ),
                ),
                TextButton(
                  onPressed: onOpenHomework,
                  child: Text(isHindi ? 'सभी देखें' : 'Open Diary'),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.sm),
            if (total == 0)
              Text(
                isHindi ? 'कोई गृहकार्य लंबित नहीं है।' : 'No homework assignments posted yet.',
                style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
              )
            else ...[
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Text(
                    isHindi ? '$completed / $total पूर्ण' : '$completed of $total completed',
                    style: AppTypography.bodyMedium.copyWith(fontWeight: FontWeight.w600),
                  ),
                  if (dueSoon > 0)
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                      decoration: BoxDecoration(
                        color: AppColors.warning.withValues(alpha: 0.15),
                        borderRadius: BorderRadius.circular(AppRadius.pill),
                      ),
                      child: Text(
                        isHindi ? '$dueSoon शीघ्र देय' : '$dueSoon due soon',
                        style: const TextStyle(fontSize: 11, fontWeight: FontWeight.w600, color: AppColors.warning),
                      ),
                    ),
                ],
              ),
              const SizedBox(height: AppSpacing.sm),
              ClipRRect(
                borderRadius: BorderRadius.circular(AppRadius.pill),
                child: LinearProgressIndicator(
                  value: ratio,
                  minHeight: 8,
                  backgroundColor: context.backgroundColor,
                  valueColor: const AlwaysStoppedAnimation<Color>(AppColors.success),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
