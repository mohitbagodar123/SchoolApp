import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/errors/error_presenter.dart';
import '../../../../core/state/app_providers.dart';
import '../../../master_data/models/staff_item.dart';
import '../../../master_data/models/subject_item.dart';
import '../../models/timetable_item.dart';

class SlotEditDialog extends ConsumerStatefulWidget {
  final String academicYearId;
  final String classRoomId;
  final String sectionId;
  final int dayOfWeek;
  final int periodNumber;
  final TimetableSlotItem? existingSlot;
  final List<SubjectItem> subjects;
  final List<StaffItem> teachers;
  final String? defaultStartTime;
  final String? defaultEndTime;

  const SlotEditDialog({
    super.key,
    required this.academicYearId,
    required this.classRoomId,
    required this.sectionId,
    required this.dayOfWeek,
    required this.periodNumber,
    this.existingSlot,
    required this.subjects,
    required this.teachers,
    this.defaultStartTime,
    this.defaultEndTime,
  });

  @override
  ConsumerState<SlotEditDialog> createState() => _SlotEditDialogState();
}

class _SlotEditDialogState extends ConsumerState<SlotEditDialog> {
  final _formKey = GlobalKey<FormState>();

  String? _selectedSubjectId;
  String? _selectedTeacherId;
  late List<SubjectItem> _availableSubjects;
  final _startTimeController = TextEditingController();
  final _endTimeController = TextEditingController();
  final _roomNumberController = TextEditingController();

  bool _isSubmitting = false;
  Object? _error;

  @override
  void initState() {
    super.initState();
    _availableSubjects = widget.subjects;
    if (widget.existingSlot != null) {
      _selectedSubjectId = widget.existingSlot!.subjectId;
      _selectedTeacherId = widget.existingSlot!.teacherStaffId;
      _startTimeController.text = widget.existingSlot!.startTime;
      _endTimeController.text = widget.existingSlot!.endTime;
      _roomNumberController.text = widget.existingSlot!.roomNumber ?? '';
    } else {
      if (_availableSubjects.isNotEmpty) _selectedSubjectId = _availableSubjects.first.id;
      if (widget.teachers.isNotEmpty) _selectedTeacherId = widget.teachers.first.id;
      _startTimeController.text =
          widget.defaultStartTime ?? _getDefaultStartTime(widget.periodNumber);
      _endTimeController.text =
          widget.defaultEndTime ?? _getDefaultEndTime(widget.periodNumber);
      _roomNumberController.text = 'Room 101';
    }
    _loadClassSubjects();
  }

  Future<void> _loadClassSubjects() async {
    if (widget.classRoomId.isEmpty) return;
    final list = await fetchClassSubjectsOrFallback(
      ref.read(apiClientProvider),
      widget.classRoomId,
      widget.subjects,
    );
    if (!mounted) return;
    setState(() {
      _availableSubjects = list;
      if (_availableSubjects.isNotEmpty &&
          (_selectedSubjectId == null || !_availableSubjects.any((s) => s.id == _selectedSubjectId))) {
        _selectedSubjectId = _availableSubjects.first.id;
      }
    });
  }

  String _getDefaultStartTime(int period) {
    switch (period) {
      case 1:
        return '08:30';
      case 2:
        return '09:15';
      case 3:
        return '10:15';
      case 4:
        return '11:00';
      case 5:
        return '12:30';
      case 6:
        return '01:15';
      case 7:
        return '02:00';
      case 8:
        return '02:45';
      default:
        return '08:30';
    }
  }

  String _getDefaultEndTime(int period) {
    switch (period) {
      case 1:
        return '09:15';
      case 2:
        return '10:00';
      case 3:
        return '11:00';
      case 4:
        return '11:45';
      case 5:
        return '01:15';
      case 6:
        return '02:00';
      case 7:
        return '02:45';
      case 8:
        return '03:30';
      default:
        return '09:15';
    }
  }

  @override
  void dispose() {
    _startTimeController.dispose();
    _endTimeController.dispose();
    _roomNumberController.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    if (_selectedSubjectId == null || _selectedTeacherId == null) {
      setState(
        () => _error = const ApiErrorInfo(
          category: ApiErrorCategory.validation,
          message: 'Please select a subject and a teacher',
        ),
      );
      return;
    }

    setState(() {
      _isSubmitting = true;
      _error = null;
    });

    try {
      final selectedSub = _availableSubjects.firstWhere((s) => s.id == _selectedSubjectId);
      final selectedTeacher = widget.teachers.firstWhere((t) => t.id == _selectedTeacherId);

      final client = ref.read(apiClientProvider);
      await client.upsertTimetableSlot({
        if (widget.existingSlot != null) 'id': widget.existingSlot!.id,
        'academicYearId': widget.academicYearId,
        'classRoomId': widget.classRoomId,
        'sectionId': widget.sectionId,
        'dayOfWeek': widget.dayOfWeek,
        'periodNumber': widget.periodNumber,
        'startTime': _startTimeController.text.trim(),
        'endTime': _endTimeController.text.trim(),
        'subjectId': selectedSub.id,
        'subjectName': selectedSub.name,
        'subjectCode': selectedSub.code,
        'teacherStaffId': selectedTeacher.id,
        'teacherName': selectedTeacher.fullName,
        'roomNumber': _roomNumberController.text.trim().isEmpty ? null : _roomNumberController.text.trim(),
      });

      if (mounted) {
        Navigator.of(context).pop(true);
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isSubmitting = false;
          _error = e;
        });
      }
    }
  }

  Future<void> _deleteSlot() async {
    if (widget.existingSlot == null) return;

    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Clear Period Slot'),
        content: const Text('Are you sure you want to clear this period schedule?'),
        actions: [
          TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Cancel')),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: AppColors.error, foregroundColor: Colors.white),
            onPressed: () => Navigator.of(ctx).pop(true),
            child: const Text('Clear Slot'),
          ),
        ],
      ),
    );

    if (confirmed == true) {
      setState(() => _isSubmitting = true);
      try {
        final client = ref.read(apiClientProvider);
        await client.deleteTimetableSlot(widget.existingSlot!.id);
        if (mounted) {
          Navigator.of(context).pop(true);
        }
      } catch (e) {
        if (mounted) {
          setState(() {
            _isSubmitting = false;
            _error = e;
          });
        }
      }
    }
  }

  String _getDayName(int day) {
    const names = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
    if (day >= 1 && day <= 6) return names[day - 1];
    return 'Monday';
  }

  @override
  Widget build(BuildContext context) {
    return Dialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 480),
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: SingleChildScrollView(
            child: Form(
              key: _formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    children: [
                      Container(
                        padding: const EdgeInsets.all(8),
                        decoration: BoxDecoration(
                          color: AppColors.primary.withValues(alpha: 0.1),
                          shape: BoxShape.circle,
                        ),
                        child: const Icon(Icons.access_time_rounded, color: AppColors.primary, size: 24),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              '${_getDayName(widget.dayOfWeek)} • Period ${widget.periodNumber}',
                              style: TextStyle(fontSize: 17, fontWeight: FontWeight.bold, color: context.textPrimaryColor),
                            ),
                            Text(
                              'Assign curriculum subject and teacher',
                              style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
                            ),
                          ],
                        ),
                      ),
                      IconButton(
                        icon: Icon(Icons.close, color: context.textSecondaryColor),
                        onPressed: () => Navigator.of(context).pop(false),
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),
                  if (_error != null) ...[
                    ErrorPresenter.buildBanner(
                      context,
                      _error!,
                      onDismiss: () => setState(() => _error = null),
                    ),
                    const SizedBox(height: 16),
                  ],

                  // Subject Dropdown
                  DropdownButtonFormField<String>(
                    value: _selectedSubjectId,
                    decoration: const InputDecoration(
                      labelText: 'Subject *',
                      prefixIcon: Icon(Icons.menu_book_outlined),
                    ),
                    items: _availableSubjects.map((s) {
                      return DropdownMenuItem(
                        value: s.id,
                        child: Text('${s.name}${s.code.isNotEmpty ? ' [${s.code}]' : ''}'),
                      );
                    }).toList(),
                    onChanged: (val) {
                      if (val != null) setState(() => _selectedSubjectId = val);
                    },
                    validator: (v) => v == null ? 'Required' : null,
                  ),
                  const SizedBox(height: 14),

                  // Teacher Dropdown
                  DropdownButtonFormField<String>(
                    value: _selectedTeacherId,
                    decoration: const InputDecoration(
                      labelText: 'Teacher *',
                      prefixIcon: Icon(Icons.school_outlined),
                    ),
                    items: widget.teachers.map((t) {
                      return DropdownMenuItem(
                        value: t.id,
                        child: Text('${t.fullName} (${t.employeeCode})'),
                      );
                    }).toList(),
                    onChanged: (val) {
                      if (val != null) setState(() => _selectedTeacherId = val);
                    },
                    validator: (v) => v == null ? 'Required' : null,
                  ),
                  const SizedBox(height: 14),

                  // Timing Row
                  Row(
                    children: [
                      Expanded(
                        child: TextFormField(
                          controller: _startTimeController,
                          decoration: const InputDecoration(
                            labelText: 'Start Time',
                            hintText: '08:30',
                            prefixIcon: Icon(Icons.schedule),
                          ),
                          validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: TextFormField(
                          controller: _endTimeController,
                          decoration: const InputDecoration(
                            labelText: 'End Time',
                            hintText: '09:15',
                            prefixIcon: Icon(Icons.schedule),
                          ),
                          validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 14),

                  // Room Number
                  TextFormField(
                    controller: _roomNumberController,
                    decoration: const InputDecoration(
                      labelText: 'Room / Laboratory',
                      hintText: 'e.g. Room 101 or Physics Lab',
                      prefixIcon: Icon(Icons.meeting_room_outlined),
                    ),
                  ),
                  const SizedBox(height: 24),

                  // Action Buttons
                  SizedBox(
                    width: double.infinity,
                    child: Wrap(
                      alignment: widget.existingSlot != null
                          ? WrapAlignment.spaceBetween
                          : WrapAlignment.end,
                      spacing: 8,
                      runSpacing: 8,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        if (widget.existingSlot != null)
                          TextButton.icon(
                            onPressed: _isSubmitting ? null : _deleteSlot,
                            icon: const Icon(Icons.delete_outline, size: 18, color: AppColors.error),
                            label: const Text('Clear', style: TextStyle(color: AppColors.error)),
                          ),
                        Wrap(
                          spacing: 8,
                          runSpacing: 8,
                          crossAxisAlignment: WrapCrossAlignment.center,
                          children: [
                            TextButton(
                              onPressed: _isSubmitting ? null : () => Navigator.of(context).pop(false),
                              child: const Text('Cancel'),
                            ),
                            ElevatedButton(
                              onPressed: _isSubmitting ? null : _submit,
                              style: ElevatedButton.styleFrom(
                                backgroundColor: AppColors.primary,
                                foregroundColor: Colors.white,
                                padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
                                shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                              ),
                              child: _isSubmitting
                                  ? const SizedBox(
                                      width: 20,
                                      height: 20,
                                      child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                                    )
                                  : const Text('Save Period'),
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
