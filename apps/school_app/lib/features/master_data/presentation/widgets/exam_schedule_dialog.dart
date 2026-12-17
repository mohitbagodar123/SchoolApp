import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../../core/state/app_providers.dart';
import '../../models/class_item.dart';
import '../../models/exam_schedule_models.dart';
import '../../models/subject_item.dart';

enum ExamScheduleDialogAction { save, delete }

class ExamScheduleDialogResult {
  final ExamScheduleDialogAction action;
  final Map<String, dynamic>? payload;

  const ExamScheduleDialogResult.save(this.payload)
      : action = ExamScheduleDialogAction.save;

  const ExamScheduleDialogResult.delete()
      : action = ExamScheduleDialogAction.delete,
        payload = null;
}

class ExamScheduleDialog extends ConsumerStatefulWidget {
  final ExamItem exam;
  final List<ClassRoomItem> classes;
  final List<SubjectItem> subjects;
  final ExamSubjectEntry? existingEntry;
  final String? initialClassRoomId;
  final String? initialExamDate;

  const ExamScheduleDialog({
    super.key,
    required this.exam,
    required this.classes,
    required this.subjects,
    this.existingEntry,
    this.initialClassRoomId,
    this.initialExamDate,
  });

  @override
  ConsumerState<ExamScheduleDialog> createState() => _ExamScheduleDialogState();
}

class _ExamScheduleDialogState extends ConsumerState<ExamScheduleDialog> {
  late String _selectedClassId;
  late String _selectedSubjectId;
  late List<SubjectItem> _availableSubjects;
  late DateTime _examDate;
  late String _selectedPresetId;
  late TextEditingController _maxCtrl;
  late TextEditingController _passCtrl;
  late TextEditingController _weightCtrl;
  late TextEditingController _roomCtrl;
  late String _startTime;
  late String _endTime;
  String? _validationError;

  bool get _isEditing => widget.existingEntry != null;

  Future<void> _loadSubjectsForClass(String classId) async {
    final list = await fetchClassSubjectsOrFallback(
      ref.read(apiClientProvider),
      classId,
      widget.subjects,
    );
    if (!mounted) return;
    setState(() {
      _availableSubjects = list;
      if (_availableSubjects.isNotEmpty && !_availableSubjects.any((s) => s.id == _selectedSubjectId)) {
        _selectedSubjectId = _availableSubjects.first.id;
      }
    });
  }

  @override
  void initState() {
    super.initState();
    final existing = widget.existingEntry;

    _selectedClassId = existing?.classRoomId ??
        widget.initialClassRoomId ??
        widget.classes.first.id;
    _availableSubjects = widget.subjects;
    _selectedSubjectId = existing?.subjectId ?? widget.subjects.first.id;
    _loadSubjectsForClass(_selectedClassId);

    final rawDate = existing?.examDate ?? widget.initialExamDate ?? widget.exam.startDate;
    _examDate = DateTime.tryParse(rawDate) ?? DateTime.now();

    _startTime = existing?.startTime ?? ExamTimeslotPreset.morning.startTime;
    _endTime = existing?.endTime ?? ExamTimeslotPreset.morning.endTime;
    final matchedPreset = ExamTimeslotPreset.match(_startTime, _endTime);
    _selectedPresetId = matchedPreset?.id ?? 'custom';

    _maxCtrl = TextEditingController(
      text: existing != null ? _numStr(existing.maxMarks) : '100',
    );
    _passCtrl = TextEditingController(
      text: existing != null ? _numStr(existing.passingMarks) : '33',
    );
    _weightCtrl = TextEditingController(
      text: existing != null ? _numStr(existing.weightage) : '100',
    );
    _roomCtrl = TextEditingController(text: existing?.roomNumber ?? 'Hall A');
  }

  @override
  void dispose() {
    _maxCtrl.dispose();
    _passCtrl.dispose();
    _weightCtrl.dispose();
    _roomCtrl.dispose();
    super.dispose();
  }

  static String _numStr(double v) =>
      v == v.roundToDouble() ? v.toInt().toString() : v.toStringAsFixed(1);

  void _selectPreset(ExamTimeslotPreset preset) {
    setState(() {
      _selectedPresetId = preset.id;
      _startTime = preset.startTime;
      _endTime = preset.endTime;
    });
  }

  Future<void> _pickTime({required bool isStart}) async {
    final initial = parseTimeOfDay(isStart ? _startTime : _endTime) ??
        TimeOfDay(hour: isStart ? 9 : 12, minute: 0);
    final picked = await showTimePicker(context: context, initialTime: initial);
    if (picked == null) return;
    setState(() {
      _selectedPresetId = 'custom';
      if (isStart) {
        _startTime = formatTimeOfDay12h(picked);
      } else {
        _endTime = formatTimeOfDay12h(picked);
      }
    });
  }

  Future<void> _pickDate() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _examDate,
      firstDate: DateTime(2024),
      lastDate: DateTime(2030),
    );
    if (picked != null) {
      setState(() => _examDate = picked);
    }
  }

  void _submit() {
    final maxMarks = double.tryParse(_maxCtrl.text.trim());
    final passMarks = double.tryParse(_passCtrl.text.trim());
    final weightage = double.tryParse(_weightCtrl.text.trim());

    if (maxMarks == null || maxMarks <= 0) {
      setState(() => _validationError = 'Max marks must be greater than 0.');
      return;
    }
    if (passMarks == null || passMarks < 0 || passMarks > maxMarks) {
      setState(() => _validationError = 'Passing marks must be between 0 and max marks.');
      return;
    }
    if (weightage == null || weightage <= 0 || weightage > 100) {
      setState(() => _validationError = 'Weightage must be between 1 and 100.');
      return;
    }

    Navigator.pop(
      context,
      ExamScheduleDialogResult.save({
        'subjectId': _selectedSubjectId,
        'classRoomId': _selectedClassId,
        'maxMarks': maxMarks,
        'passingMarks': passMarks,
        'weightage': weightage,
        'displayOrder': widget.existingEntry?.displayOrder ?? (widget.exam.subjects.length + 1),
        'examDate': formatIsoDate(_examDate),
        'startTime': _startTime.trim(),
        'endTime': _endTime.trim(),
        'roomNumber': _roomCtrl.text.trim(),
      }),
    );
  }

  Future<void> _confirmDelete(VidyalayaLocalizations l10n) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.removeSchedule),
        content: const Text('Remove this subject from the exam schedule?'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: Text(l10n.cancel)),
          FilledButton(
            style: FilledButton.styleFrom(backgroundColor: AppColors.error),
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(l10n.removeSchedule),
          ),
        ],
      ),
    );
    if (confirmed == true && mounted) {
      Navigator.pop(context, const ExamScheduleDialogResult.delete());
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final isoDate = formatIsoDate(_examDate);
    final clashes = checkScheduleClashes(
      existingEntries: widget.exam.subjects,
      editingEntryId: widget.existingEntry?.id,
      classRoomId: _selectedClassId,
      examDate: isoDate,
      startTime: _startTime,
      endTime: _endTime,
      roomNumber: _roomCtrl.text,
    );

    return AlertDialog(
      title: Text(
        _isEditing
            ? '${l10n.editSchedule} • ${widget.exam.name}'
            : '${l10n.scheduleSubject} • ${widget.exam.name}',
        style: AppTypography.titleLarge,
      ),
      content: SizedBox(
        width: 480,
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Expanded(
                    child: DropdownButtonFormField<String>(
                      initialValue: _selectedClassId,
                      isExpanded: true,
                      decoration: const InputDecoration(
                        labelText: 'Class',
                        border: OutlineInputBorder(),
                      ),
                      items: widget.classes
                          .map((c) => DropdownMenuItem(
                                value: c.id,
                                child: Text(c.name, overflow: TextOverflow.ellipsis),
                              ))
                          .toList(),
                      onChanged: (v) {
                        if (v != null) {
                          setState(() => _selectedClassId = v);
                          _loadSubjectsForClass(v);
                        }
                      },
                    ),
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Expanded(
                    child: DropdownButtonFormField<String>(
                      initialValue: _selectedSubjectId,
                      isExpanded: true,
                      decoration: const InputDecoration(
                        labelText: 'Subject',
                        border: OutlineInputBorder(),
                      ),
                      items: _availableSubjects
                          .map((s) => DropdownMenuItem(
                                value: s.id,
                                child: Text(
                                  '${s.name} (${s.code})',
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ))
                          .toList(),
                      onChanged: (v) {
                        if (v != null) setState(() => _selectedSubjectId = v);
                      },
                    ),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.md),
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      icon: const Icon(Icons.event, size: 16),
                      label: Text(formatHumanDate(isoDate)),
                      onPressed: _pickDate,
                    ),
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Expanded(
                    child: TextField(
                      controller: _roomCtrl,
                      onChanged: (_) => setState(() {}),
                      decoration: InputDecoration(
                        labelText: l10n.roomOrHall,
                        border: const OutlineInputBorder(),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.md),
              Text(l10n.timeslot, style: AppTypography.labelLarge),
              const SizedBox(height: AppSpacing.xs),
              Wrap(
                spacing: AppSpacing.sm,
                runSpacing: AppSpacing.xs,
                children: [
                  ChoiceChip(
                    label: Text(l10n.morningSlot),
                    selected: _selectedPresetId == ExamTimeslotPreset.morning.id,
                    onSelected: (_) => _selectPreset(ExamTimeslotPreset.morning),
                  ),
                  ChoiceChip(
                    label: Text(l10n.midDaySlot),
                    selected: _selectedPresetId == ExamTimeslotPreset.midDay.id,
                    onSelected: (_) => _selectPreset(ExamTimeslotPreset.midDay),
                  ),
                  ChoiceChip(
                    label: Text(l10n.afternoonSlot),
                    selected: _selectedPresetId == ExamTimeslotPreset.afternoon.id,
                    onSelected: (_) => _selectPreset(ExamTimeslotPreset.afternoon),
                  ),
                  ChoiceChip(
                    label: Text(l10n.customSlot),
                    selected: _selectedPresetId == 'custom',
                    onSelected: (_) => setState(() => _selectedPresetId = 'custom'),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.sm),
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      icon: const Icon(Icons.schedule, size: 16),
                      label: Text('Start: $_startTime'),
                      onPressed: () => _pickTime(isStart: true),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  Expanded(
                    child: OutlinedButton.icon(
                      icon: const Icon(Icons.schedule, size: 16),
                      label: Text('End: $_endTime'),
                      onPressed: () => _pickTime(isStart: false),
                    ),
                  ),
                ],
              ),
              if (clashes.hasAny) ...[
                const SizedBox(height: AppSpacing.md),
                Container(
                  width: double.infinity,
                  padding: const EdgeInsets.all(AppSpacing.sm),
                  decoration: BoxDecoration(
                    color: AppColors.warning.withValues(alpha: 0.12),
                    borderRadius: BorderRadius.circular(AppRadius.sm),
                    border: Border.all(color: AppColors.warning),
                  ),
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Icon(Icons.warning_amber_rounded, color: AppColors.warning, size: 18),
                      const SizedBox(width: AppSpacing.sm),
                      Expanded(
                        child: Text(
                          [
                            if (clashes.hasClassClash) l10n.clashWarningClass,
                            if (clashes.hasRoomClash) l10n.clashWarningRoom,
                          ].join('\n'),
                          style: AppTypography.bodySmall.copyWith(color: context.textPrimaryColor),
                        ),
                      ),
                    ],
                  ),
                ),
              ],
              const SizedBox(height: AppSpacing.md),
              Row(
                children: [
                  Expanded(
                    child: TextField(
                      controller: _maxCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      decoration: InputDecoration(
                        labelText: '${l10n.maxMarks} *',
                        border: const OutlineInputBorder(),
                      ),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  Expanded(
                    child: TextField(
                      controller: _passCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      decoration: InputDecoration(
                        labelText: '${l10n.passMarks} *',
                        border: const OutlineInputBorder(),
                      ),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  Expanded(
                    child: TextField(
                      controller: _weightCtrl,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      inputFormatters: AppInputFormatters.decimal(),
                      decoration: InputDecoration(
                        labelText: '${l10n.weightage} *',
                        border: const OutlineInputBorder(),
                      ),
                    ),
                  ),
                ],
              ),
              if (_validationError != null) ...[
                const SizedBox(height: AppSpacing.sm),
                Text(
                  _validationError!,
                  style: AppTypography.bodySmall.copyWith(color: AppColors.error),
                ),
              ],
            ],
          ),
        ),
      ),
      actions: [
        if (_isEditing)
          TextButton.icon(
            onPressed: () => _confirmDelete(l10n),
            icon: const Icon(Icons.delete_outline, color: AppColors.error, size: 18),
            label: Text(l10n.removeSchedule, style: const TextStyle(color: AppColors.error)),
          ),
        TextButton(
          onPressed: () => Navigator.pop(context),
          child: Text(l10n.cancel),
        ),
        FilledButton(
          onPressed: _submit,
          child: Text(_isEditing ? l10n.save : l10n.scheduleSubject),
        ),
      ],
    );
  }
}
