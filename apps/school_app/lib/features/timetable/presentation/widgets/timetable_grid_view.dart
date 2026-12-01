import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../master_data/models/staff_item.dart';
import '../../../master_data/models/subject_item.dart';
import '../../models/timetable_item.dart';
import 'slot_edit_dialog.dart';
import 'substitution_assign_dialog.dart';

class TimetableGridView extends ConsumerWidget {
  final String academicYearId;
  final String classRoomId;
  final String sectionId;
  final String classSectionLabel;
  final List<TimetableSlotItem> slots;
  final List<TeacherSubstitutionItem> substitutions;
  final List<SubjectItem> subjects;
  final List<StaffItem> teachers;
  final VoidCallback onRefresh;

  const TimetableGridView({
    super.key,
    required this.academicYearId,
    required this.classRoomId,
    required this.sectionId,
    required this.classSectionLabel,
    required this.slots,
    required this.substitutions,
    required this.subjects,
    required this.teachers,
    required this.onRefresh,
  });

  Future<void> _openEditSlot(BuildContext context, int dayOfWeek, int periodNumber, TimetableSlotItem? existing) async {
    final updated = await showDialog<bool>(
      context: context,
      builder: (ctx) => SlotEditDialog(
        academicYearId: academicYearId,
        classRoomId: classRoomId,
        sectionId: sectionId,
        dayOfWeek: dayOfWeek,
        periodNumber: periodNumber,
        existingSlot: existing,
        subjects: subjects,
        teachers: teachers,
      ),
    );

    if (updated == true) {
      onRefresh();
    }
  }

  Future<void> _openSubstitution(BuildContext context, TimetableSlotItem slot) async {
    final assigned = await showDialog<bool>(
      context: context,
      builder: (ctx) => SubstitutionAssignDialog(
        sectionId: sectionId,
        classSectionLabel: classSectionLabel,
        periodNumber: slot.periodNumber,
        subjectName: slot.subjectName,
        originalTeacherStaffId: slot.teacherStaffId,
        originalTeacherName: slot.teacherName,
        timetableSlotId: slot.id,
      ),
    );

    if (assigned == true) {
      onRefresh();
    }
  }

  TimetableSlotItem? _findSlot(int dayOfWeek, int periodNumber) {
    for (final s in slots) {
      if (s.dayOfWeek == dayOfWeek && s.periodNumber == periodNumber) {
        return s;
      }
    }
    return null;
  }

  TeacherSubstitutionItem? _findSubstitution(int periodNumber) {
    for (final sub in substitutions) {
      if (sub.sectionId == sectionId && sub.periodNumber == periodNumber && sub.status == 'Assigned') {
        return sub;
      }
    }
    return null;
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    const days = [
      {'name': 'Monday', 'day': 1},
      {'name': 'Tuesday', 'day': 2},
      {'name': 'Wednesday', 'day': 3},
      {'name': 'Thursday', 'day': 4},
      {'name': 'Friday', 'day': 5},
      {'name': 'Saturday', 'day': 6},
    ];

    const periods = [
      {'period': 1, 'time': '08:30 - 09:15'},
      {'period': 2, 'time': '09:15 - 10:00'},
      {'period': 3, 'time': '10:15 - 11:00'},
      {'period': 4, 'time': '11:00 - 11:45'},
      {'period': 5, 'time': '12:30 - 01:15'},
      {'period': 6, 'time': '01:15 - 02:00'},
      {'period': 7, 'time': '02:00 - 02:45'},
      {'period': 8, 'time': '02:45 - 03:30'},
    ];

    return SingleChildScrollView(
      scrollDirection: Axis.horizontal,
      padding: const EdgeInsets.all(16),
      child: SingleChildScrollView(
        child: Table(
          defaultColumnWidth: const FixedColumnWidth(160),
          columnWidths: const {
            0: FixedColumnWidth(110), // Period time column
          },
          border: TableBorder.all(color: AppColors.divider, width: 1),
          children: [
            // Header Row: Days
            TableRow(
              decoration: const BoxDecoration(color: AppColors.surface),
              children: [
                Container(
                  padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 8),
                  alignment: Alignment.center,
                  child: const Text('Period / Day', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 13, color: AppColors.textPrimary)),
                ),
                ...days.map((d) {
                  return Container(
                    padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 8),
                    alignment: Alignment.center,
                    child: Text(d['name'] as String, style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13, color: AppColors.primary)),
                  );
                }),
              ],
            ),
            // Period Rows
            ...periods.map((p) {
              final periodNum = p['period'] as int;
              final timeStr = p['time'] as String;

              return TableRow(
                children: [
                  // Period Header Cell
                  Container(
                    padding: const EdgeInsets.all(10),
                    alignment: Alignment.center,
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        Text('Period $periodNum', style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13, color: AppColors.textPrimary)),
                        const SizedBox(height: 2),
                        Text(timeStr, style: const TextStyle(fontSize: 10, color: AppColors.textSecondary)),
                      ],
                    ),
                  ),
                  // Day Cells (Mon..Sat)
                  ...days.map((d) {
                    final dayNum = d['day'] as int;
                    final slot = _findSlot(dayNum, periodNum);
                    final sub = _findSubstitution(periodNum);

                    return _buildSlotCell(context, dayNum, periodNum, slot, sub);
                  }),
                ],
              );
            }),
          ],
        ),
      ),
    );
  }

  Widget _buildSlotCell(BuildContext context, int dayNum, int periodNum, TimetableSlotItem? slot, TeacherSubstitutionItem? substitution) {
    if (slot == null) {
      return InkWell(
        onTap: () => _openEditSlot(context, dayNum, periodNum, null),
        child: Container(
          height: 94,
          padding: const EdgeInsets.all(8),
          alignment: Alignment.center,
          color: Colors.transparent,
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Icon(Icons.add_circle_outline, size: 20, color: AppColors.textMuted.withValues(alpha: 0.5)),
              const SizedBox(height: 2),
              const Text('Assign', style: TextStyle(fontSize: 10, color: AppColors.textMuted)),
            ],
          ),
        ),
      );
    }

    final hasProxy = substitution != null && substitution.periodNumber == periodNum;

    return InkWell(
      onTap: () => _openEditSlot(context, dayNum, periodNum, slot),
      child: Container(
        height: 94,
        padding: const EdgeInsets.all(8),
        color: hasProxy ? const Color(0xFFFFFBEB) : AppColors.surface,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisAlignment: MainAxisAlignment.spaceBetween,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(
                    slot.subjectName,
                    style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13, color: AppColors.textPrimary),
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
                if (hasProxy)
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 1),
                    decoration: BoxDecoration(
                      color: const Color(0xFFF59E0B),
                      borderRadius: BorderRadius.circular(4),
                    ),
                    child: const Text('PROXY', style: TextStyle(fontSize: 9, fontWeight: FontWeight.bold, color: Colors.white)),
                  ),
              ],
            ),
            Row(
              children: [
                const Icon(Icons.person_outline, size: 14, color: AppColors.textSecondary),
                const SizedBox(width: 4),
                Expanded(
                  child: Text(
                    hasProxy ? '${substitution.substituteTeacherName} (Proxy)' : slot.teacherName,
                    style: TextStyle(
                      fontSize: 11,
                      color: hasProxy ? const Color(0xFFB45309) : AppColors.textSecondary,
                      fontWeight: hasProxy ? FontWeight.bold : FontWeight.normal,
                    ),
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
              ],
            ),
            Row(
              children: [
                Text(slot.roomNumber ?? 'Room', style: const TextStyle(fontSize: 10, color: AppColors.textMuted)),
                const Spacer(),
                InkWell(
                  onTap: () => _openSubstitution(context, slot),
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 5, vertical: 2),
                    decoration: BoxDecoration(
                      color: AppColors.primary.withValues(alpha: 0.08),
                      borderRadius: BorderRadius.circular(4),
                    ),
                    child: const Text(
                      'Proxy',
                      style: TextStyle(fontSize: 9, fontWeight: FontWeight.bold, color: AppColors.primary),
                    ),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}
