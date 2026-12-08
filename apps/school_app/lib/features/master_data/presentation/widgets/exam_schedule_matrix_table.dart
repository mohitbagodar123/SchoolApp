import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/class_item.dart';
import '../../models/exam_schedule_models.dart';
import '../../models/subject_item.dart';

class ExamScheduleMatrixTable extends StatelessWidget {
  final ExamItem exam;
  final List<ClassRoomItem> classes;
  final List<SubjectItem> subjects;
  final void Function(String? isoDate, String classRoomId) onAddCell;
  final void Function(ExamSubjectEntry entry) onEditEntry;

  const ExamScheduleMatrixTable({
    super.key,
    required this.exam,
    required this.classes,
    required this.subjects,
    required this.onAddCell,
    required this.onEditEntry,
  });

  String _resolveSubjectName(ExamSubjectEntry entry) {
    for (final s in subjects) {
      if (s.id == entry.subjectId) return s.name;
    }
    return entry.subjectName;
  }

  String _resolveSubjectCode(ExamSubjectEntry entry) {
    for (final s in subjects) {
      if (s.id == entry.subjectId) return s.code;
    }
    return entry.subjectCode;
  }

  @override
  Widget build(BuildContext context) {
    if (classes.isEmpty) {
      return const Center(
        child: Text('No classes configured yet. Add classes in Classes & Sections first.'),
      );
    }

    final isCompact = MediaQuery.sizeOf(context).width < 600;
    final dateColWidth = isCompact ? 116.0 : 140.0;
    final classColWidth = isCompact ? 164.0 : 196.0;

    final rows = <String?>[
      ...exam.scheduleDates,
      if (exam.hasUnscheduledEntries) null,
    ];

    if (rows.isEmpty) {
      return const Center(child: Text('No exam dates configured.'));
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
            child: Table(
              defaultColumnWidth: FixedColumnWidth(classColWidth),
              columnWidths: {
                0: FixedColumnWidth(dateColWidth),
              },
              border: TableBorder(
                horizontalInside: BorderSide(color: context.borderColor),
                verticalInside: BorderSide(color: context.borderColor),
              ),
              children: [
                _buildHeaderRow(context),
                ...rows.map((isoDate) => _buildDateRow(context, isoDate)),
              ],
            ),
          ),
        ),
      ),
    );
  }

  TableRow _buildHeaderRow(BuildContext context) {
    return TableRow(
      decoration: BoxDecoration(
        color: AppColors.primary.withValues(alpha: 0.08),
      ),
      children: [
        const Padding(
          padding: EdgeInsets.symmetric(horizontal: 12, vertical: 14),
          child: Text('Date / Day', style: AppTypography.labelLarge),
        ),
        ...classes.map(
          (cls) => Padding(
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 14),
            child: Row(
              children: [
                Expanded(
                  child: Text(
                    cls.name,
                    style: AppTypography.labelLarge,
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                  decoration: BoxDecoration(
                    color: context.surfaceColor,
                    borderRadius: BorderRadius.circular(AppRadius.pill),
                    border: Border.all(color: context.borderColor),
                  ),
                  child: Text(
                    '${exam.countForClass(cls.id)}',
                    style: AppTypography.bodySmall.copyWith(
                      fontWeight: FontWeight.w600,
                      color: AppColors.primary,
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
      ],
    );
  }

  TableRow _buildDateRow(BuildContext context, String? isoDate) {
    final isUnscheduled = isoDate == null;
    return TableRow(
      children: [
        Container(
          color: isUnscheduled
              ? AppColors.warning.withValues(alpha: 0.08)
              : AppColors.primary.withValues(alpha: 0.04),
          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 12),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                formatHumanDate(isoDate),
                style: AppTypography.titleSmall.copyWith(
                  color: isUnscheduled ? AppColors.warning : context.textPrimaryColor,
                ),
              ),
              if (!isUnscheduled) ...[
                const SizedBox(height: 2),
                Text(
                  isoDate,
                  style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                ),
              ],
            ],
          ),
        ),
        ...classes.map((cls) {
          final entries = exam.entriesForCell(isoDate, cls.id);
          return Padding(
            padding: const EdgeInsets.all(8),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                ...entries.map(
                  (entry) => Padding(
                    padding: const EdgeInsets.only(bottom: 6),
                    child: _ExamSlotCard(
                      subjectName: _resolveSubjectName(entry),
                      subjectCode: _resolveSubjectCode(entry),
                      entry: entry,
                      onTap: () => onEditEntry(entry),
                    ),
                  ),
                ),
                _AddCellButton(
                  compact: entries.isNotEmpty,
                  onTap: () => onAddCell(isoDate, cls.id),
                ),
              ],
            ),
          );
        }),
      ],
    );
  }
}

class _ExamSlotCard extends StatelessWidget {
  final String subjectName;
  final String subjectCode;
  final ExamSubjectEntry entry;
  final VoidCallback onTap;

  const _ExamSlotCard({
    required this.subjectName,
    required this.subjectCode,
    required this.entry,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Material(
      color: AppColors.primaryLight.withValues(alpha: 0.08),
      borderRadius: BorderRadius.circular(AppRadius.sm),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(AppRadius.sm),
        child: Container(
          padding: const EdgeInsets.all(8),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(AppRadius.sm),
            border: Border.all(color: AppColors.primaryLight.withValues(alpha: 0.3)),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Expanded(
                    child: Text(
                      subjectName,
                      style: AppTypography.titleSmall.copyWith(color: AppColors.primaryDark),
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                  const SizedBox(width: 4),
                  Text(
                    subjectCode,
                    style: AppTypography.bodySmall.copyWith(
                      fontSize: 11,
                      fontWeight: FontWeight.w600,
                      color: AppColors.primary,
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 4),
              Row(
                children: [
                  Icon(Icons.schedule, size: 12, color: context.textSecondaryColor),
                  const SizedBox(width: 4),
                  Expanded(
                    child: Text(
                      entry.timeslotLabel,
                      style: AppTypography.bodySmall.copyWith(fontSize: 11),
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 2),
              Row(
                children: [
                  if (entry.roomNumber != null) ...[
                    const Icon(Icons.meeting_room_outlined, size: 12, color: AppColors.textMuted),
                    const SizedBox(width: 3),
                    Expanded(
                      child: Text(
                        entry.roomNumber!,
                        style: AppTypography.bodySmall.copyWith(fontSize: 11, color: AppColors.textMuted),
                        overflow: TextOverflow.ellipsis,
                      ),
                    ),
                  ] else
                    const Spacer(),
                  Text(
                    entry.marksLabel,
                    style: AppTypography.bodySmall.copyWith(
                      fontSize: 11,
                      fontWeight: FontWeight.w600,
                      color: context.textSecondaryColor,
                    ),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _AddCellButton extends StatelessWidget {
  final bool compact;
  final VoidCallback onTap;

  const _AddCellButton({required this.compact, required this.onTap});

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(AppRadius.sm),
      child: Container(
        padding: EdgeInsets.symmetric(vertical: compact ? 4 : 14, horizontal: 8),
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(AppRadius.sm),
          border: Border.all(
            color: context.borderColor,
            style: BorderStyle.solid,
          ),
          color: context.backgroundColor,
        ),
        child: Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const Icon(Icons.add, size: 14, color: AppColors.textMuted),
            if (!compact) ...[
              const SizedBox(width: 4),
              Text(
                'Schedule',
                style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
