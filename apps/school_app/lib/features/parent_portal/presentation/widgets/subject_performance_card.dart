import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

class SubjectPerformanceCard extends StatelessWidget {
  final List<Map<String, dynamic>> results;
  final bool isHindi;

  const SubjectPerformanceCard({
    super.key,
    required this.results,
    this.isHindi = false,
  });

  @override
  Widget build(BuildContext context) {
    // Group by subjectName preserving order; compute latest & trend if >1 exam
    final bySubject = <String, List<Map<String, dynamic>>>{};
    for (final r in results) {
      final sub = (r['subjectName'] ?? 'Subject').toString();
      bySubject.putIfAbsent(sub, () => []).add(r);
    }

    String? focusSubject;
    double lowestPct = 101;
    for (final entry in bySubject.entries) {
      final latest = entry.value.last;
      final pct = (latest['percentage'] as num?)?.toDouble() ?? 0;
      if (pct < lowestPct) {
        lowestPct = pct;
        focusSubject = entry.key;
      }
    }

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Icon(Icons.insights, color: AppColors.primary, size: 20),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: Text(
                    isHindi ? 'विषयवार प्रगति विश्लेषण' : 'Subject Performance & Trends',
                    style: AppTypography.titleMedium,
                  ),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.md),
            if (bySubject.isEmpty)
              Text(
                isHindi
                    ? 'प्रकाशित परीक्षा परिणाम उपलब्ध होने पर यहाँ दिखेंगे।'
                    : 'Subject-wise scores will appear here once exam marks are published.',
                style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
              )
            else ...[
              if (focusSubject != null && lowestPct < 75) ...[
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: AppSpacing.md, vertical: AppSpacing.sm),
                  margin: const EdgeInsets.only(bottom: AppSpacing.md),
                  decoration: BoxDecoration(
                    color: AppColors.warning.withValues(alpha: 0.1),
                    borderRadius: BorderRadius.circular(AppRadius.sm),
                    border: Border.all(color: AppColors.warning.withValues(alpha: 0.3)),
                  ),
                  child: Row(
                    children: [
                      const Icon(Icons.lightbulb_outline, color: AppColors.warning, size: 18),
                      const SizedBox(width: AppSpacing.sm),
                      Expanded(
                        child: Text(
                          isHindi
                              ? 'ध्यान देने योग्य विषय: $focusSubject (${lowestPct.toStringAsFixed(0)}%)'
                              : 'Focus area: $focusSubject (${lowestPct.toStringAsFixed(0)}%)',
                          style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w600),
                        ),
                      ),
                    ],
                  ),
                ),
              ],
              ...bySubject.entries.map((entry) {
                final items = entry.value;
                final latest = items.last;
                final pct = ((latest['percentage'] as num?)?.toDouble() ?? 0).clamp(0.0, 100.0);
                final grade = (latest['gradeLabel'] ?? '-').toString();
                final prevPct = items.length > 1 ? (items[items.length - 2]['percentage'] as num?)?.toDouble() : null;
                final delta = prevPct != null ? pct - prevPct : null;
                final barColor = pct >= 80
                    ? AppColors.success
                    : (pct >= 60 ? AppColors.primary : AppColors.warning);

                return Padding(
                  padding: const EdgeInsets.only(bottom: AppSpacing.md),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Expanded(
                            child: Text(
                              entry.key,
                              style: AppTypography.bodyMedium.copyWith(fontWeight: FontWeight.w500),
                              overflow: TextOverflow.ellipsis,
                            ),
                          ),
                          if (delta != null && delta.abs() >= 0.5) ...[
                            Text(
                              '${delta >= 0 ? '+' : ''}${delta.toStringAsFixed(0)}%',
                              style: TextStyle(
                                fontSize: 11,
                                fontWeight: FontWeight.w600,
                                color: delta >= 0 ? AppColors.success : AppColors.error,
                              ),
                            ),
                            const SizedBox(width: AppSpacing.sm),
                          ],
                          Text(
                            '${pct.toStringAsFixed(0)}% ($grade)',
                            style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.bold),
                          ),
                        ],
                      ),
                      const SizedBox(height: 6),
                      ClipRRect(
                        borderRadius: BorderRadius.circular(AppRadius.pill),
                        child: LinearProgressIndicator(
                          value: pct / 100.0,
                          minHeight: 7,
                          backgroundColor: context.backgroundColor,
                          valueColor: AlwaysStoppedAnimation<Color>(barColor),
                        ),
                      ),
                    ],
                  ),
                );
              }),
            ],
          ],
        ),
      ),
    );
  }
}
