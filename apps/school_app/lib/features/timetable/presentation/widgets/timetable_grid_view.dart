import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';
import '../../../master_data/models/staff_item.dart';
import '../../../master_data/models/subject_item.dart';
import '../../models/timetable_item.dart';
import 'slot_edit_dialog.dart';
import 'substitution_assign_dialog.dart';
import 'timetable_desktop_matrix.dart';
import 'timetable_mobile_timeline.dart';

class TimetableGridView extends StatefulWidget {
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

  @override
  State<TimetableGridView> createState() => _TimetableGridViewState();
}

class _TimetableGridViewState extends State<TimetableGridView> {
  static const double _desktopBreakpoint = 900;

  late int _selectedMobileDay;
  bool _forceWeekViewOnMobile = false;

  @override
  void initState() {
    super.initState();
    final weekday = DateTime.now().weekday;
    _selectedMobileDay = (weekday >= 1 && weekday <= 6) ? weekday : 1;
  }

  Future<void> _openEditSlot(int dayOfWeek, int periodNumber, TimetableSlotItem? existing) async {
    final updated = await showDialog<bool>(
      context: context,
      builder: (ctx) => SlotEditDialog(
        academicYearId: widget.academicYearId,
        classRoomId: widget.classRoomId,
        sectionId: widget.sectionId,
        dayOfWeek: dayOfWeek,
        periodNumber: periodNumber,
        existingSlot: existing,
        subjects: widget.subjects,
        teachers: widget.teachers,
      ),
    );

    if (updated == true) {
      widget.onRefresh();
    }
  }

  Future<void> _openSubstitution(TimetableSlotItem slot) async {
    final assigned = await showDialog<bool>(
      context: context,
      builder: (ctx) => SubstitutionAssignDialog(
        sectionId: widget.sectionId,
        classSectionLabel: widget.classSectionLabel,
        periodNumber: slot.periodNumber,
        subjectName: slot.subjectName,
        originalTeacherStaffId: slot.teacherStaffId,
        originalTeacherName: slot.teacherName,
        timetableSlotId: slot.id,
      ),
    );

    if (assigned == true) {
      widget.onRefresh();
    }
  }

  TimetableSlotItem? _findSlot(int dayOfWeek, int periodNumber) {
    for (final s in widget.slots) {
      if (s.dayOfWeek == dayOfWeek && s.periodNumber == periodNumber) {
        return s;
      }
    }
    return null;
  }

  TeacherSubstitutionItem? _findTodaySubstitution(int dayOfWeek, int periodNumber) {
    if (dayOfWeek != DateTime.now().weekday) return null;

    for (final sub in widget.substitutions) {
      if (sub.sectionId == widget.sectionId &&
          sub.periodNumber == periodNumber &&
          sub.status == 'Assigned') {
        return sub;
      }
    }
    return null;
  }

  @override
  Widget build(BuildContext context) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final todayWeekday = DateTime.now().weekday;
    final nowTime = TimeOfDay.now();

    return LayoutBuilder(
      builder: (context, constraints) {
        final isDesktop = constraints.maxWidth >= _desktopBreakpoint;
        if (isDesktop || _forceWeekViewOnMobile) {
          return Column(
            children: [
              if (!isDesktop)
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: AppSpacing.lg, vertical: AppSpacing.xs),
                  color: context.surfaceColor,
                  alignment: Alignment.centerRight,
                  child: TextButton.icon(
                    onPressed: () => setState(() => _forceWeekViewOnMobile = false),
                    icon: const Icon(Icons.view_day_outlined, size: 16),
                    label: Text(isHindi ? 'दैनिक दृश्य' : 'Day View'),
                  ),
                ),
              Expanded(
                child: TimetableDesktopMatrix(
                  isHindi: isHindi,
                  todayWeekday: todayWeekday,
                  nowTime: nowTime,
                  findSlot: _findSlot,
                  findSubstitution: _findTodaySubstitution,
                  onEditSlot: _openEditSlot,
                  onAssignProxy: _openSubstitution,
                ),
              ),
            ],
          );
        }

        return TimetableMobileTimeline(
          selectedDay: _selectedMobileDay,
          todayWeekday: todayWeekday,
          nowTime: nowTime,
          isHindi: isHindi,
          onSelectDay: (day) => setState(() => _selectedMobileDay = day),
          onSwitchToWeekView: () => setState(() => _forceWeekViewOnMobile = true),
          findSlot: _findSlot,
          findSubstitution: _findTodaySubstitution,
          onEditSlot: _openEditSlot,
          onAssignProxy: _openSubstitution,
        );
      },
    );
  }
}
