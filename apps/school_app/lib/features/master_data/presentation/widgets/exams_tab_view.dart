import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../models/class_item.dart';
import '../../models/subject_item.dart';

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
  List<Map<String, dynamic>> _exams = const [];
  List<Map<String, dynamic>> _academicYears = const [];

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
      setState(() {
        _exams = (results[0]).whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
        _academicYears = (results[1]).whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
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

  Future<void> _openCreateExamDialog() async {
    if (_academicYears.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('No academic year found for this school.'), backgroundColor: AppColors.warning),
      );
      return;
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

    final created = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: const Text('Create School Exam'),
          content: SizedBox(
            width: 420,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                DropdownButtonFormField<String>(
                  initialValue: selectedYearId,
                  decoration: const InputDecoration(labelText: 'Academic Year', border: OutlineInputBorder()),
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
                TextField(
                  controller: nameCtrl,
                  decoration: const InputDecoration(
                    labelText: 'Exam Name (e.g., Half Yearly Exam)',
                    border: OutlineInputBorder(),
                  ),
                ),
                const SizedBox(height: 12),
                TextField(
                  controller: codeCtrl,
                  decoration: const InputDecoration(
                    labelText: 'Exam Code (e.g., HY-2026)',
                    border: OutlineInputBorder(),
                  ),
                ),
                const SizedBox(height: 12),
                Row(
                  children: [
                    Expanded(
                      child: OutlinedButton.icon(
                        icon: const Icon(Icons.date_range, size: 16),
                        label: Text('Start: ${startDate.toIso8601String().split('T').first}'),
                        onPressed: () async {
                          final picked = await showDatePicker(
                            context: ctx,
                            initialDate: startDate,
                            firstDate: DateTime(2024),
                            lastDate: DateTime(2030),
                          );
                          if (picked != null) setDialogState(() => startDate = picked);
                        },
                      ),
                    ),
                    const SizedBox(width: 8),
                    Expanded(
                      child: OutlinedButton.icon(
                        icon: const Icon(Icons.date_range, size: 16),
                        label: Text('End: ${endDate.toIso8601String().split('T').first}'),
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
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (nameCtrl.text.trim().isEmpty || codeCtrl.text.trim().isEmpty) return;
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
      await ref.read(apiClientProvider).createExam({
        'academicYearId': selectedYearId,
        'termId': null,
        'name': nameCtrl.text.trim(),
        'code': codeCtrl.text.trim().toUpperCase(),
        'startDate': startDate.toIso8601String().split('T').first,
        'endDate': endDate.toIso8601String().split('T').first,
      });
      await _loadExams();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Exam created successfully.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to create exam.')), backgroundColor: AppColors.error),
      );
    }
  }

  Future<void> _openAddSubjectDialog(Map<String, dynamic> exam) async {
    if (widget.classes.isEmpty || widget.subjects.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Please create Classes and Subjects first.'), backgroundColor: AppColors.warning),
      );
      return;
    }

    var selectedClassId = widget.classes.first.id;
    var selectedSubjectId = widget.subjects.first.id;
    final maxCtrl = TextEditingController(text: '100');
    final passCtrl = TextEditingController(text: '33');
    final weightCtrl = TextEditingController(text: '100');
    final startTimeCtrl = TextEditingController(text: '09:00 AM');
    final endTimeCtrl = TextEditingController(text: '12:00 PM');
    final roomCtrl = TextEditingController(text: 'Hall A');
    var examDate = DateTime.tryParse(exam['startDate']?.toString() ?? '') ?? DateTime.now();

    final added = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: Text('Add Subject to ${exam['name']}'),
          content: SizedBox(
            width: 440,
            child: SingleChildScrollView(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  DropdownButtonFormField<String>(
                    initialValue: selectedClassId,
                    decoration: const InputDecoration(labelText: 'Class', border: OutlineInputBorder()),
                    items: widget.classes
                        .map((c) => DropdownMenuItem(value: c.id, child: Text(c.name)))
                        .toList(),
                    onChanged: (v) {
                      if (v != null) setDialogState(() => selectedClassId = v);
                    },
                  ),
                  const SizedBox(height: 12),
                  DropdownButtonFormField<String>(
                    initialValue: selectedSubjectId,
                    decoration: const InputDecoration(labelText: 'Subject', border: OutlineInputBorder()),
                    items: widget.subjects
                        .map((s) => DropdownMenuItem(value: s.id, child: Text('${s.name} (${s.code})')))
                        .toList(),
                    onChanged: (v) {
                      if (v != null) setDialogState(() => selectedSubjectId = v);
                    },
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: TextField(
                          controller: maxCtrl,
                          keyboardType: TextInputType.number,
                          decoration: const InputDecoration(labelText: 'Max Marks', border: OutlineInputBorder()),
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        child: TextField(
                          controller: passCtrl,
                          keyboardType: TextInputType.number,
                          decoration: const InputDecoration(labelText: 'Pass Marks', border: OutlineInputBorder()),
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        child: TextField(
                          controller: weightCtrl,
                          keyboardType: TextInputType.number,
                          decoration: const InputDecoration(labelText: 'Weightage %', border: OutlineInputBorder()),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: OutlinedButton.icon(
                          icon: const Icon(Icons.event, size: 16),
                          label: Text('Exam Date: ${examDate.toIso8601String().split('T').first}'),
                          onPressed: () async {
                            final picked = await showDatePicker(
                              context: ctx,
                              initialDate: examDate,
                              firstDate: DateTime(2024),
                              lastDate: DateTime(2030),
                            );
                            if (picked != null) setDialogState(() => examDate = picked);
                          },
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        child: TextField(
                          controller: roomCtrl,
                          decoration: const InputDecoration(labelText: 'Room / Hall', border: OutlineInputBorder()),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: TextField(
                          controller: startTimeCtrl,
                          decoration: const InputDecoration(labelText: 'Start Time', border: OutlineInputBorder()),
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        child: TextField(
                          controller: endTimeCtrl,
                          decoration: const InputDecoration(labelText: 'End Time', border: OutlineInputBorder()),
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
              onPressed: () => Navigator.pop(ctx, true),
              child: const Text('Add Subject'),
            ),
          ],
        ),
      ),
    );

    if (added != true) return;

    try {
      await ref.read(apiClientProvider).addExamSubject(exam['id'].toString(), {
        'subjectId': selectedSubjectId,
        'classRoomId': selectedClassId,
        'maxMarks': double.tryParse(maxCtrl.text.trim()) ?? 100,
        'passingMarks': double.tryParse(passCtrl.text.trim()) ?? 33,
        'weightage': double.tryParse(weightCtrl.text.trim()) ?? 100,
        'displayOrder': ((exam['subjects'] as List?)?.length ?? 0) + 1,
        'examDate': examDate.toIso8601String().split('T').first,
        'startTime': startTimeCtrl.text.trim(),
        'endTime': endTimeCtrl.text.trim(),
        'roomNumber': roomCtrl.text.trim(),
      });
      await _loadExams();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Exam subject mapped successfully.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to map exam subject.')), backgroundColor: AppColors.error),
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

    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 16, 16, 8),
          child: Row(
            children: [
              const Expanded(
                child: Text(
                  'School Examinations & Subject Mapping',
                  style: AppTypography.titleMedium,
                ),
              ),
              FilledButton.icon(
                onPressed: _openCreateExamDialog,
                icon: const Icon(Icons.add),
                label: const Text('Create Exam'),
              ),
            ],
          ),
        ),
        Expanded(
          child: _exams.isEmpty
              ? const Center(child: Text('No exams configured yet. Click "Create Exam" to add one.'))
              : ListView.separated(
                  padding: const EdgeInsets.all(16),
                  itemCount: _exams.length,
                  separatorBuilder: (_, __) => const SizedBox(height: 12),
                  itemBuilder: (context, index) {
                    final exam = _exams[index];
                    final subjects = (exam['subjects'] as List<dynamic>? ?? [])
                        .whereType<Map>()
                        .map((s) => Map<String, dynamic>.from(s))
                        .toList();

                    return Card(
                      elevation: 0,
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(14),
                        side: const BorderSide(color: AppColors.border),
                      ),
                      child: Padding(
                        padding: const EdgeInsets.all(16),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Row(
                              children: [
                                Expanded(
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      Text(exam['name']?.toString() ?? 'Exam', style: AppTypography.titleMedium),
                                      const SizedBox(height: 4),
                                      Text(
                                        'Code: ${exam['code']} • ${exam['startDate']} to ${exam['endDate']}',
                                        style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                                      ),
                                    ],
                                  ),
                                ),
                                Chip(label: Text(exam['status']?.toString() ?? 'Draft')),
                                const SizedBox(width: 8),
                                OutlinedButton.icon(
                                  onPressed: () => _openAddSubjectDialog(exam),
                                  icon: const Icon(Icons.add, size: 16),
                                  label: const Text('Add Subject'),
                                ),
                              ],
                            ),
                            if (subjects.isNotEmpty) ...[
                              const Divider(height: 20),
                              Wrap(
                                spacing: 8,
                                runSpacing: 8,
                                children: subjects.map((s) {
                                  final clsName = widget.classes
                                      .where((c) => c.id == s['classRoomId']?.toString())
                                      .map((c) => c.name)
                                      .firstOrNull ?? 'Class';
                                  final subName = widget.subjects
                                      .where((sub) => sub.id == s['subjectId']?.toString())
                                      .map((sub) => sub.name)
                                      .firstOrNull ?? 'Subject';
                                  final scheduleParts = [
                                    if ((s['examDate']?.toString() ?? '').isNotEmpty) s['examDate'].toString(),
                                    if ((s['startTime']?.toString() ?? '').isNotEmpty) s['startTime'].toString(),
                                    if ((s['roomNumber']?.toString() ?? '').isNotEmpty) s['roomNumber'].toString(),
                                  ];
                                  final schedSuffix = scheduleParts.isEmpty ? '' : ' • ${scheduleParts.join(' | ')}';
                                  return Chip(
                                    label: Text('$clsName • $subName (${s['passingMarks']}/${s['maxMarks']})$schedSuffix'),
                                  );
                                }).toList(),
                              ),
                            ],
                          ],
                        ),
                      ),
                    );
                  },
                ),
        ),
      ],
    );
  }
}
