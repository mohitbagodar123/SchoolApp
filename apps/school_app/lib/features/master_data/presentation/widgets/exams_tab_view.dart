import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../../core/state/app_providers.dart';
import '../../models/class_item.dart';
import '../../models/exam_schedule_models.dart';
import '../../models/subject_item.dart';
import 'exam_class_datesheet_table.dart';
import 'exam_schedule_dialog.dart';
import 'exam_schedule_matrix_table.dart';

class ExamsTabView extends ConsumerStatefulWidget {
  final List<ClassRoomItem> classes;
  final List<SubjectItem> subjects;

  const ExamsTabView({
    super.key,
    required this.classes,
    required this.subjects,
  });

  @override
  ConsumerState<ExamsTabView> createState() => _ExamsTabViewState();
}

class _ExamsTabViewState extends ConsumerState<ExamsTabView> {
  bool _loading = true;
  String? _error;
  List<ExamItem> _exams = const [];
  List<Map<String, dynamic>> _academicYears = const [];
  String? _selectedExamId;
  String? _selectedClassId; // null => All Classes Matrix

  @override
  void initState() {
    super.initState();
    _loadExams();
  }

  Future<void> _loadExams() async {
    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final api = ref.read(apiClientProvider);
      final results = await Future.wait([
        api.getExams(),
        api.getAcademicYears().catchError((_) => <dynamic>[]),
      ]);

      if (!mounted) return;
      final parsedExams = results[0]
          .whereType<Map>()
          .map((e) => ExamItem.fromJson(Map<String, dynamic>.from(e)))
          .toList();

      String? nextExamId = _selectedExamId;
      if (nextExamId == null || !parsedExams.any((e) => e.id == nextExamId)) {
        nextExamId = parsedExams.isNotEmpty ? parsedExams.first.id : null;
      }

      setState(() {
        _exams = parsedExams;
        _selectedExamId = nextExamId;
        _academicYears = results[1]
            .whereType<Map>()
            .map((e) => Map<String, dynamic>.from(e))
            .toList();
        _loading = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _loading = false;
        _error = ApiErrorMapper.toUserMessage(e, fallback: 'Unable to load exams.');
      });
    }
  }

  ExamItem? get _activeExam {
    if (_exams.isEmpty) return null;
    for (final e in _exams) {
      if (e.id == _selectedExamId) return e;
    }
    return _exams.first;
  }

  ClassRoomItem? get _activeClass {
    if (_selectedClassId == null) return null;
    for (final c in widget.classes) {
      if (c.id == _selectedClassId) return c;
    }
    return null;
  }

  Future<bool> _promptCreateAcademicYear() async {
    final now = DateTime.now();
    final startYear = now.month >= 4 ? now.year : now.year - 1;
    final nameCtrl = TextEditingController(text: '$startYear-${startYear + 1}');
    var startDate = DateTime(startYear, 4, 1);
    var endDate = DateTime(startYear + 1, 3, 31);
    var isSaving = false;

    String fmt(DateTime d) =>
        '${d.year}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

    final created = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: const Text('Setup Academic Year'),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const Text(
                'No academic year is configured for this school yet. Create an active academic year to schedule exams.',
              ),
              const SizedBox(height: 12),
              TextField(
                controller: nameCtrl,
                decoration: const InputDecoration(
                  labelText: 'Academic Year Name',
                  hintText: 'e.g. 2026-2027',
                ),
              ),
              const SizedBox(height: 10),
              Text('Period: ${fmt(startDate)} to ${fmt(endDate)}',
                  style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
            ],
          ),
          actions: [
            TextButton(
              onPressed: isSaving ? null : () => Navigator.of(ctx).pop(false),
              child: const Text('Cancel'),
            ),
            FilledButton(
              onPressed: isSaving
                  ? null
                  : () async {
                      final name = nameCtrl.text.trim();
                      if (name.isEmpty) return;
                      setDialogState(() => isSaving = true);
                      try {
                        final createdYear = await ref.read(apiClientProvider).createAcademicYear({
                          'name': name,
                          'startDate': fmt(startDate),
                          'endDate': fmt(endDate),
                          'setAsCurrent': true,
                        });
                        if (mounted) {
                          setState(() {
                            _academicYears = [Map<String, dynamic>.from(createdYear)];
                          });
                        }
                        if (ctx.mounted) Navigator.of(ctx).pop(true);
                      } catch (e) {
                        setDialogState(() => isSaving = false);
                        if (mounted) {
                          ScaffoldMessenger.of(context).showSnackBar(
                            SnackBar(
                              content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to create academic year.')),
                              backgroundColor: AppColors.error,
                            ),
                          );
                        }
                      }
                    },
              child: Text(isSaving ? 'Creating...' : 'Create & Continue'),
            ),
          ],
        ),
      ),
    );
    nameCtrl.dispose();
    return created == true;
  }

  Future<void> _openCreateExamDialog() async {
    if (_academicYears.isEmpty) {
      final created = await _promptCreateAcademicYear();
      if (!created || _academicYears.isEmpty || !mounted) {
        return;
      }
    }

    var selectedYearId = (_academicYears.firstWhere(
      (y) => y['isCurrent'] == true,
      orElse: () => _academicYears.first,
    )['id'])
        .toString();
    final nameCtrl = TextEditingController();
    final codeCtrl = TextEditingController();
    var startDate = DateTime.now().add(const Duration(days: 7));
    var endDate = DateTime.now().add(const Duration(days: 14));

    final l10n = VidyalayaLocalizations.of(context);
    final formKey = GlobalKey<FormState>();
    var submitted = false;
    final created = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: const Text('Create School Exam'),
          content: SizedBox(
            width: 420,
            child: Form(
              key: formKey,
              autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  DropdownButtonFormField<String>(
                    initialValue: selectedYearId,
                    validator: AppValidators.requiredSelection<String>(l10n),
                    decoration: const InputDecoration(
                      labelText: 'Academic Year *',
                      border: OutlineInputBorder(),
                    ),
                    items: _academicYears
                        .map((y) => DropdownMenuItem(
                              value: y['id'].toString(),
                              child: Text(y['name']?.toString() ?? 'Academic Year'),
                            ))
                        .toList(),
                    onChanged: (v) {
                      if (v != null) setDialogState(() => selectedYearId = v);
                    },
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: nameCtrl,
                    validator: AppValidators.required(l10n),
                    decoration: const InputDecoration(
                      labelText: 'Exam Name (e.g., Half Yearly Exam) *',
                      border: OutlineInputBorder(),
                    ),
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: codeCtrl,
                    inputFormatters: AppInputFormatters.code,
                    validator: AppValidators.code(l10n),
                    decoration: const InputDecoration(
                      labelText: 'Exam Code (e.g., HY-2026) *',
                      border: OutlineInputBorder(),
                    ),
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: OutlinedButton.icon(
                          icon: const Icon(Icons.date_range, size: 16),
                          label: Text('Start: ${formatIsoDate(startDate)}'),
                          onPressed: () async {
                            final picked = await showDatePicker(
                              context: ctx,
                              initialDate: startDate,
                              firstDate: DateTime(2024),
                              lastDate: DateTime(2030),
                            );
                            if (picked != null) {
                              setDialogState(() {
                                startDate = picked;
                                if (endDate.isBefore(startDate)) endDate = startDate;
                              });
                            }
                          },
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        child: OutlinedButton.icon(
                          icon: const Icon(Icons.date_range, size: 16),
                          label: Text('End: ${formatIsoDate(endDate)}'),
                          onPressed: () async {
                            final picked = await showDatePicker(
                              context: ctx,
                              initialDate: endDate.isBefore(startDate) ? startDate : endDate,
                              firstDate: startDate,
                              lastDate: DateTime(2030),
                            );
                            if (picked != null) setDialogState(() => endDate = picked);
                          },
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (!(formKey.currentState?.validate() ?? false)) {
                  setDialogState(() => submitted = true);
                  return;
                }
                Navigator.pop(ctx, true);
              },
              child: const Text('Create'),
            ),
          ],
        ),
      ),
    );

    if (created != true) return;

    try {
      final createdExam = await ref.read(apiClientProvider).createExam({
        'academicYearId': selectedYearId,
        'termId': null,
        'name': nameCtrl.text.trim(),
        'code': codeCtrl.text.trim().toUpperCase(),
        'startDate': formatIsoDate(startDate),
        'endDate': formatIsoDate(endDate),
      });
      _selectedExamId = createdExam['id']?.toString();
      await _loadExams();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Exam created successfully.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to create exam.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _openScheduleDialog({
    required ExamItem exam,
    ExamSubjectEntry? existingEntry,
    String? initialClassRoomId,
    String? initialExamDate,
  }) async {
    if (widget.classes.isEmpty || widget.subjects.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Please create Classes and Subjects first.'),
          backgroundColor: AppColors.warning,
        ),
      );
      return;
    }

    final result = await showDialog<ExamScheduleDialogResult>(
      context: context,
      builder: (ctx) => ExamScheduleDialog(
        exam: exam,
        classes: widget.classes,
        subjects: widget.subjects,
        existingEntry: existingEntry,
        initialClassRoomId: initialClassRoomId ?? _selectedClassId,
        initialExamDate: initialExamDate,
      ),
    );

    if (result == null) return;

    final api = ref.read(apiClientProvider);
    try {
      if (result.action == ExamScheduleDialogAction.delete && existingEntry != null) {
        await api.deleteExamSubject(exam.id, existingEntry.id);
        await _loadExams();
        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Exam subject removed.'), backgroundColor: AppColors.success),
        );
        return;
      }

      final payload = result.payload;
      if (payload == null) return;

      if (existingEntry != null) {
        await api.updateExamSubject(exam.id, existingEntry.id, payload);
      } else {
        await api.addExamSubject(exam.id, payload);
      }

      await _loadExams();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(existingEntry != null
              ? 'Exam schedule updated.'
              : 'Exam subject scheduled successfully.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to update exam schedule.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _deleteEntryDirectly(ExamItem exam, ExamSubjectEntry entry) async {
    final l10n = VidyalayaLocalizations.of(context);
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.removeSchedule),
        content: Text('Remove ${entry.subjectName} from ${formatHumanDate(entry.examDate)}?'),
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

    if (confirmed != true) return;

    try {
      await ref.read(apiClientProvider).deleteExamSubject(exam.id, entry.id);
      await _loadExams();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Exam subject removed.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to remove exam subject.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) return const Center(child: CircularProgressIndicator());
    if (_error != null) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Text(_error!, style: const TextStyle(color: AppColors.error)),
            const SizedBox(height: 12),
            ElevatedButton(onPressed: _loadExams, child: const Text('Retry')),
          ],
        ),
      );
    }

    final l10n = VidyalayaLocalizations.of(context);
    final activeExam = _activeExam;

    if (activeExam == null) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const Icon(Icons.assignment_outlined, size: 48, color: AppColors.textMuted),
            const SizedBox(height: AppSpacing.md),
            const Text('No exams configured yet.', style: AppTypography.titleMedium),
            const SizedBox(height: AppSpacing.md),
            FilledButton.icon(
              onPressed: _openCreateExamDialog,
              icon: const Icon(Icons.add),
              label: const Text('Create Exam'),
            ),
          ],
        ),
      );
    }

    final activeClass = _activeClass;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        _buildExamHeaderBar(activeExam),
        _buildClassFilterStrip(activeExam, l10n),
        Expanded(
          child: activeClass == null
              ? ExamScheduleMatrixTable(
                  exam: activeExam,
                  classes: widget.classes,
                  subjects: widget.subjects,
                  onAddCell: (isoDate, classRoomId) => _openScheduleDialog(
                    exam: activeExam,
                    initialClassRoomId: classRoomId,
                    initialExamDate: isoDate,
                  ),
                  onEditEntry: (entry) => _openScheduleDialog(
                    exam: activeExam,
                    existingEntry: entry,
                  ),
                )
              : ExamClassDateSheetTable(
                  exam: activeExam,
                  classRoom: activeClass,
                  subjects: widget.subjects,
                  onAddForClass: () => _openScheduleDialog(
                    exam: activeExam,
                    initialClassRoomId: activeClass.id,
                  ),
                  onEditEntry: (entry) => _openScheduleDialog(
                    exam: activeExam,
                    existingEntry: entry,
                  ),
                  onDeleteEntry: (entry) => _deleteEntryDirectly(activeExam, entry),
                ),
        ),
      ],
    );
  }

  Widget _buildExamHeaderBar(ExamItem activeExam) {
    final isWide = MediaQuery.sizeOf(context).width >= 768;

    final examDropdown = DropdownButtonFormField<String>(
      initialValue: activeExam.id,
      isExpanded: true,
      decoration: const InputDecoration(
        labelText: 'Examination',
        border: OutlineInputBorder(),
        contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 10),
      ),
      items: _exams
          .map((e) => DropdownMenuItem(
                value: e.id,
                child: Text('${e.name} (${e.code})', overflow: TextOverflow.ellipsis),
              ))
          .toList(),
      onChanged: (v) {
        if (v != null) setState(() => _selectedExamId = v);
      },
    );

    final metaChips = Wrap(
      spacing: 8,
      runSpacing: 6,
      crossAxisAlignment: WrapCrossAlignment.center,
      children: [
        Chip(
          visualDensity: VisualDensity.compact,
          avatar: const Icon(Icons.date_range, size: 15, color: AppColors.primary),
          label: Text('${activeExam.startDate} → ${activeExam.endDate}', style: AppTypography.bodySmall),
        ),
        Chip(
          visualDensity: VisualDensity.compact,
          backgroundColor: AppColors.primaryLight.withValues(alpha: 0.1),
          label: Text(
            activeExam.status,
            style: AppTypography.bodySmall.copyWith(
              fontWeight: FontWeight.w600,
              color: AppColors.primaryDark,
            ),
          ),
        ),
        Text(
          '${activeExam.subjects.length} scheduled',
          style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
        ),
      ],
    );

    final createBtn = FilledButton.icon(
      onPressed: _openCreateExamDialog,
      icon: const Icon(Icons.add, size: 18),
      label: const Text('Create Exam'),
    );

    return Container(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 10),
      decoration: BoxDecoration(
        color: context.surfaceColor,
        border: Border(bottom: BorderSide(color: context.dividerColor)),
      ),
      child: isWide
          ? Row(
              children: [
                SizedBox(width: 280, child: examDropdown),
                const SizedBox(width: AppSpacing.md),
                Expanded(child: metaChips),
                const SizedBox(width: AppSpacing.md),
                createBtn,
              ],
            )
          : Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  children: [
                    Expanded(child: examDropdown),
                    const SizedBox(width: AppSpacing.sm),
                    createBtn,
                  ],
                ),
                const SizedBox(height: AppSpacing.sm),
                metaChips,
              ],
            ),
    );
  }

  Widget _buildClassFilterStrip(ExamItem activeExam, VidyalayaLocalizations l10n) {
    return Container(
      padding: const EdgeInsets.fromLTRB(16, 10, 16, 8),
      color: context.backgroundColor,
      child: Row(
        children: [
          Expanded(
            child: SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              child: Row(
                children: [
                  ChoiceChip(
                    label: Text(l10n.allClasses),
                    selected: _selectedClassId == null,
                    onSelected: (_) => setState(() => _selectedClassId = null),
                  ),
                  const SizedBox(width: 8),
                  ...widget.classes.map((cls) {
                    final count = activeExam.countForClass(cls.id);
                    return Padding(
                      padding: const EdgeInsets.only(right: 8),
                      child: ChoiceChip(
                        label: Text('${cls.name} ($count)'),
                        selected: _selectedClassId == cls.id,
                        onSelected: (_) => setState(() => _selectedClassId = cls.id),
                      ),
                    );
                  }),
                ],
              ),
            ),
          ),
          const SizedBox(width: AppSpacing.sm),
          OutlinedButton.icon(
            onPressed: () => _openScheduleDialog(exam: activeExam),
            icon: const Icon(Icons.add, size: 16),
            label: Text(l10n.scheduleSubject),
          ),
        ],
      ),
    );
  }
}
