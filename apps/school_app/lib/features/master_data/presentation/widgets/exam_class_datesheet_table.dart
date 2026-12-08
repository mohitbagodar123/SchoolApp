import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';
import '../../models/class_item.dart';
import '../../models/exam_schedule_models.dart';
import '../../models/subject_item.dart';

class ExamClassDateSheetTable extends StatelessWidget {
  final ExamItem exam;
  final ClassRoomItem classRoom;
  final List<SubjectItem> subjects;
  final VoidCallback onAddForClass;
  final void Function(ExamSubjectEntry entry) onEditEntry;
  final void Function(ExamSubjectEntry entry) onDeleteEntry;

  const ExamClassDateSheetTable({
    super.key,
    required this.exam,
    required this.classRoom,
    required this.subjects,
    required this.onAddForClass,
    required this.onEditEntry,
    required this.onDeleteEntry,
  });

  String _resolveSubjectName(ExamSubjectEntry entry) {
    for (final s in subjects) {
      if (s.id == entry.subjectId) return '${s.name} (${s.code})';
    }
    return '${entry.subjectName} (${entry.subjectCode})';
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final entries = exam.entriesForClass(classRoom.id);

    if (entries.isEmpty) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.xl),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(Icons.event_note_outlined, size: 48, color: AppColors.textMuted),
              const SizedBox(height: AppSpacing.md),
              Text(l10n.noExamSubjectsYet, style: AppTypography.titleMedium),
              const SizedBox(height: AppSpacing.md),
              FilledButton.icon(
                onPressed: onAddForClass,
                icon: const Icon(Icons.add),
                label: Text('${l10n.scheduleSubject} (${classRoom.name})'),
              ),
            ],
          ),
        ),
      );
    }

    return Scrollbar(
      thumbVisibility: true,
      child: SingleChildScrollView(
        scrollDirection: Axis.horizontal,
        padding: const EdgeInsets.fromLTRB(16, 8, 16, 20),
        child: SingleChildScrollView(
          child: Container(
            decoration: BoxDecoration(
              color: context.surfaceColor,
              borderRadius: BorderRadius.circular(AppRadius.md),
              border: Border.all(color: context.borderColor),
            ),
            clipBehavior: Clip.antiAlias,
            child: DataTable(
              headingRowColor: WidgetStatePropertyAll(
                AppColors.primary.withValues(alpha: 0.08),
              ),
              columns: [
                const DataColumn(label: Text('Date & Day', style: AppTypography.labelLarge)),
                DataColumn(label: Text(l10n.timeslot, style: AppTypography.labelLarge)),
                const DataColumn(label: Text('Subject', style: AppTypography.labelLarge)),
                const DataColumn(label: Text('Pass / Max', style: AppTypography.labelLarge)),
                DataColumn(label: Text(l10n.weightage, style: AppTypography.labelLarge)),
                DataColumn(label: Text(l10n.roomOrHall, style: AppTypography.labelLarge)),
                const DataColumn(label: Text('Actions', style: AppTypography.labelLarge)),
              ],
              rows: entries.map((entry) {
                return DataRow(
                  cells: [
                    DataCell(
                      Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          Text(formatHumanDate(entry.examDate), style: AppTypography.titleSmall),
                          if (entry.examDate != null)
                            Text(
                              entry.examDate!,
                              style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                            ),
                        ],
                      ),
                    ),
                    DataCell(
                      Container(
                        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                        decoration: BoxDecoration(
                          color: AppColors.primaryLight.withValues(alpha: 0.1),
                          borderRadius: BorderRadius.circular(AppRadius.pill),
                        ),
                        child: Text(
                          entry.timeslotLabel,
                          style: AppTypography.bodySmall.copyWith(
                            fontWeight: FontWeight.w600,
                            color: context.isDarkMode ? AppColors.primaryLight : AppColors.primaryDark,
                          ),
                        ),
                      ),
                    ),
                    DataCell(Text(_resolveSubjectName(entry), style: AppTypography.bodyMedium)),
                    DataCell(Text(entry.marksLabel, style: AppTypography.bodyMedium)),
                    DataCell(Text('${entry.weightage.toStringAsFixed(0)}%', style: AppTypography.bodyMedium)),
                    DataCell(Text(entry.roomNumber ?? '—', style: AppTypography.bodyMedium)),
                    DataCell(
                      Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          IconButton(
                            tooltip: l10n.editSchedule,
                            icon: const Icon(Icons.edit_outlined, size: 18, color: AppColors.primary),
                            onPressed: () => onEditEntry(entry),
                          ),
                          IconButton(
                            tooltip: l10n.removeSchedule,
                            icon: const Icon(Icons.delete_outline, size: 18, color: AppColors.error),
                            onPressed: () => onDeleteEntry(entry),
                          ),
                        ],
                      ),
                    ),
                  ],
                );
              }).toList(),
            ),
          ),
        ),
      ),
    );
  }
}
