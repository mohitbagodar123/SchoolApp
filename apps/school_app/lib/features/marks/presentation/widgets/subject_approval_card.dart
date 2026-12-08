import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';
import '../../models/subject_approval_item.dart';

class SubjectApprovalCard extends StatelessWidget {
  final SubjectApprovalItem item;
  final bool isProcessing;
  final VoidCallback onViewScores;
  final VoidCallback onReopen;
  final VoidCallback onApprove;
  final VoidCallback onPublish;

  const SubjectApprovalCard({
    super.key,
    required this.item,
    required this.isProcessing,
    required this.onViewScores,
    required this.onReopen,
    required this.onApprove,
    required this.onPublish,
  });

  Widget _buildStatusChip(String status) {
    Color color;
    switch (status.toLowerCase()) {
      case 'published':
        color = AppColors.success;
        break;
      case 'approved':
        color = Colors.teal;
        break;
      case 'submitted':
        color = AppColors.primary;
        break;
      case 'draft':
      default:
        color = AppColors.warning;
        break;
    }

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
      decoration: BoxDecoration(
        color: color.withOpacity(0.12),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: color.withOpacity(0.5)),
      ),
      child: Text(
        status,
        style: AppTypography.labelLarge.copyWith(
          color: color,
          fontWeight: FontWeight.bold,
        ),
      ),
    );
  }

  Widget _buildMetric(BuildContext context, String label, String value) {
    return Column(
      children: [
        Text(value, style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.bold)),
        const SizedBox(height: 2),
        Text(label, style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor, fontSize: 11)),
      ],
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: context.borderColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Header Row: Subject Name & Status Chip
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        '${item.subjectName} (${item.subjectCode})',
                        style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold),
                      ),
                      Text(
                        'Max Marks: ${item.maxMarks.toInt()} • Pass Marks: ${item.passingMarks.toInt()}',
                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                      ),
                    ],
                  ),
                ),
                _buildStatusChip(item.status),
              ],
            ),
            const SizedBox(height: 12),

            // Analytics Statistics row
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: context.surfaceColor,
                borderRadius: BorderRadius.circular(10),
                border: Border.all(color: context.borderColor),
              ),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceAround,
                children: [
                  _buildMetric(context, 'Evaluated', '${item.entries.length}'),
                  _buildMetric(context, 'Average', '${item.averageScore.toStringAsFixed(1)}/${item.maxMarks.toInt()}'),
                  _buildMetric(context, 'Highest', item.highestScore.toStringAsFixed(0)),
                  _buildMetric(context, 'Pass Rate', '${item.passPercentage.toStringAsFixed(0)}%'),
                ],
              ),
            ),
            const SizedBox(height: 12),

            // Action Buttons
            Wrap(
              spacing: 8,
              runSpacing: 8,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                // View Student Scores
                OutlinedButton.icon(
                  onPressed: onViewScores,
                  icon: const Icon(Icons.visibility_outlined, size: 16),
                  label: const Text('View Scores'),
                  style: OutlinedButton.styleFrom(
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                  ),
                ),

                // Reopen button if submitted or approved
                if (item.isSubmitted || item.isApproved)
                  TextButton.icon(
                    onPressed: isProcessing ? null : onReopen,
                    icon: const Icon(Icons.replay, size: 16, color: AppColors.warning),
                    label: const Text('Reopen', style: TextStyle(color: AppColors.warning)),
                  ),

                // Approve button
                if (item.isSubmitted)
                  FilledButton.icon(
                    onPressed: isProcessing ? null : onApprove,
                    icon: const Icon(Icons.check_circle_outline, size: 16),
                    label: const Text('Approve'),
                    style: FilledButton.styleFrom(
                      backgroundColor: Colors.teal,
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
                    ),
                  ),

                // Publish button
                if (item.isApproved)
                  FilledButton.icon(
                    onPressed: isProcessing ? null : onPublish,
                    icon: const Icon(Icons.campaign_outlined, size: 16),
                    label: Text(l10n.approveAndPublish),
                    style: FilledButton.styleFrom(
                      backgroundColor: AppColors.success,
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
                    ),
                  ),

                if (item.isPublished)
                  Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      const Icon(Icons.verified, color: AppColors.success, size: 18),
                      const SizedBox(width: 4),
                      Text('Live to Parents', style: AppTypography.labelLarge.copyWith(color: AppColors.success)),
                    ],
                  ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}
