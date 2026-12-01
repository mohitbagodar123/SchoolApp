import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/subject_approval_item.dart';

class MarksReviewModal extends StatelessWidget {
  final SubjectApprovalItem item;

  const MarksReviewModal({super.key, required this.item});

  static void show(BuildContext context, SubjectApprovalItem item) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(20)),
      ),
      builder: (ctx) => MarksReviewModal(item: item),
    );
  }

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

  @override
  Widget build(BuildContext context) {
    return DraggableScrollableSheet(
      initialChildSize: 0.75,
      minChildSize: 0.5,
      maxChildSize: 0.95,
      expand: false,
      builder: (_, scrollController) {
        return Column(
          children: [
            Container(
              margin: const EdgeInsets.only(top: 12, bottom: 8),
              width: 40,
              height: 4,
              decoration: BoxDecoration(
                color: AppColors.border,
                borderRadius: BorderRadius.circular(2),
              ),
            ),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 8),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('${item.subjectName} (${item.subjectCode})', style: AppTypography.titleMedium),
                      Text(
                        'Max Marks: ${item.maxMarks.toInt()} • Pass Marks: ${item.passingMarks.toInt()}',
                        style: AppTypography.bodySmall,
                      ),
                    ],
                  ),
                  _buildStatusChip(item.status),
                ],
              ),
            ),
            const Divider(),
            Expanded(
              child: item.entries.isEmpty
                  ? const Center(child: Text('No student marks entered yet.'))
                  : ListView.separated(
                      controller: scrollController,
                      padding: const EdgeInsets.all(16),
                      itemCount: item.entries.length,
                      separatorBuilder: (_, __) => const SizedBox(height: 8),
                      itemBuilder: (context, idx) {
                        final e = item.entries[idx];
                        final name = e['studentName']?.toString() ?? 'Student';
                        final adm = e['admissionNumber']?.toString() ?? 'ADM';
                        final marks = (e['marksObtained'] as num?)?.toDouble();
                        final isAbsent = e['isAbsent'] as bool? ?? false;
                        final isExempt = e['isExempt'] as bool? ?? false;
                        final remarks = e['remarks']?.toString();

                        String scoreText = '-';
                        if (isAbsent) {
                          scoreText = 'AB';
                        } else if (isExempt) {
                          scoreText = 'EX';
                        } else if (marks != null) {
                          scoreText = marks.toStringAsFixed(1);
                        }

                        return Card(
                          elevation: 0,
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(10),
                            side: const BorderSide(color: AppColors.border),
                          ),
                          child: ListTile(
                            leading: CircleAvatar(
                              radius: 16,
                              backgroundColor: AppColors.primary.withOpacity(0.1),
                              child: Text('${idx + 1}', style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 12)),
                            ),
                            title: Text(name, style: AppTypography.titleSmall),
                            subtitle: Text('Adm: $adm${remarks != null ? ' • $remarks' : ''}', style: AppTypography.bodySmall),
                            trailing: Container(
                              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                              decoration: BoxDecoration(
                                color: (marks != null && marks >= item.passingMarks)
                                    ? AppColors.success.withOpacity(0.12)
                                    : AppColors.primary.withOpacity(0.12),
                                borderRadius: BorderRadius.circular(8),
                              ),
                              child: Text(
                                scoreText,
                                style: AppTypography.titleSmall.copyWith(
                                  fontWeight: FontWeight.bold,
                                  color: (marks != null && marks >= item.passingMarks)
                                      ? AppColors.success
                                      : AppColors.primary,
                                ),
                              ),
                            ),
                          ),
                        );
                      },
                    ),
            ),
          ],
        );
      },
    );
  }
}
