import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../../master_data/models/class_item.dart';
import '../../../master_data/models/subject_item.dart';

class BulkElectivesDialog extends ConsumerStatefulWidget {
  final List<ClassRoomItem> classes;
  final String? initialClassId;
  final String? initialSectionId;

  const BulkElectivesDialog({
    super.key,
    required this.classes,
    this.initialClassId,
    this.initialSectionId,
  });

  @override
  ConsumerState<BulkElectivesDialog> createState() => _BulkElectivesDialogState();
}

class _BulkElectivesDialogState extends ConsumerState<BulkElectivesDialog> {
  String? _selectedClassId;
  String? _selectedSectionId;
  String? _selectedSubjectId;

  List<SubjectItem> _electives = [];
  List<Map<String, dynamic>> _students = [];
  Set<String> _selectedStudentIds = {};

  bool _isLoading = false;
  bool _isSaving = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    if (widget.classes.isNotEmpty) {
      _selectedClassId = widget.initialClassId ?? widget.classes.first.id;
      final secs = _availableSections;
      _selectedSectionId = widget.initialSectionId ?? (secs.isNotEmpty ? secs.first.id : null);
      _loadSectionData();
    }
  }

  List<SectionItem> get _availableSections {
    if (_selectedClassId == null) return [];
    final cls = widget.classes.firstWhere(
      (c) => c.id == _selectedClassId,
      orElse: () => const ClassRoomItem(id: '', name: ''),
    );
    return cls.sections;
  }

  Future<void> _loadSectionData() async {
    if (_selectedClassId == null || _selectedSectionId == null) return;
    setState(() {
      _isLoading = true;
      _error = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      final classSubjectsRaw = await client.getClassSubjects(_selectedClassId!);
      var electives = classSubjectsRaw
          .whereType<Map<String, dynamic>>()
          .map((j) => SubjectItem(
                id: (j['subjectId'] ?? j['id'] ?? '').toString(),
                name: (j['subjectName'] ?? j['name'] ?? '').toString(),
                code: (j['subjectCode'] ?? j['code'] ?? '').toString(),
                isElective: j['isElective'] as bool? ?? false,
              ))
          .where((s) => s.isElective)
          .toList();

      if (electives.isEmpty) {
        final allRaw = await client.getAcademicSubjects();
        electives = allRaw
            .whereType<Map<String, dynamic>>()
            .map((j) => SubjectItem.fromJson(j))
            .where((s) => s.isElective)
            .toList();
      }

      final sectionRes = await client.getSectionElectives(_selectedSectionId!);
      final studentsRaw = (sectionRes['students'] as List<dynamic>? ?? [])
          .whereType<Map<String, dynamic>>()
          .toList();

      final nextSubjectId = electives.any((e) => e.id == _selectedSubjectId)
          ? _selectedSubjectId
          : (electives.isNotEmpty ? electives.first.id : null);

      final selected = <String>{};
      if (nextSubjectId != null) {
        for (final st in studentsRaw) {
          final subs = (st['subjectIds'] as List<dynamic>? ?? []).map((x) => x.toString()).toSet();
          if (subs.contains(nextSubjectId)) {
            selected.add((st['studentId'] ?? '').toString());
          }
        }
      }

      if (mounted) {
        setState(() {
          _electives = electives;
          _selectedSubjectId = nextSubjectId;
          _students = studentsRaw;
          _selectedStudentIds = selected;
          _isLoading = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isLoading = false;
          _error = e.toString().replaceAll('Exception:', '').trim();
        });
      }
    }
  }

  void _onSubjectChanged(String? subjectId) {
    if (subjectId == null) return;
    final selected = <String>{};
    for (final st in _students) {
      final subs = (st['subjectIds'] as List<dynamic>? ?? []).map((x) => x.toString()).toSet();
      if (subs.contains(subjectId)) {
        selected.add((st['studentId'] ?? '').toString());
      }
    }
    setState(() {
      _selectedSubjectId = subjectId;
      _selectedStudentIds = selected;
    });
  }

  Future<void> _save() async {
    if (_selectedSectionId == null || _selectedSubjectId == null) return;
    setState(() {
      _isSaving = true;
      _error = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      await client.bulkSetSectionElectives(
        _selectedSectionId!,
        _selectedSubjectId!,
        _selectedStudentIds.toList(),
      );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Section elective selections saved.'),
          backgroundColor: AppColors.success,
        ),
      );
      await _loadSectionData();
    } catch (e) {
      if (mounted) {
        setState(() => _error = e.toString().replaceAll('Exception:', '').trim());
      }
    } finally {
      if (mounted) setState(() => _isSaving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Dialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 620, maxHeight: 680),
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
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
                    child: const Icon(Icons.checklist_rounded, color: AppColors.primary),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Assign Section Electives',
                          style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700, color: context.textPrimaryColor),
                        ),
                        Text(
                          'Select an elective paper and check the students enrolled in it.',
                          style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
                        ),
                      ],
                    ),
                  ),
                  IconButton(
                    icon: Icon(Icons.close, color: context.textSecondaryColor),
                    onPressed: () => Navigator.of(context).pop(true),
                  ),
                ],
              ),
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                    child: DropdownButtonFormField<String>(
                      initialValue: _selectedClassId,
                      decoration: const InputDecoration(labelText: 'Class'),
                      items: widget.classes
                          .map((c) => DropdownMenuItem(value: c.id, child: Text(c.name)))
                          .toList(),
                      onChanged: (val) {
                        if (val == null) return;
                        setState(() {
                          _selectedClassId = val;
                          final secs = _availableSections;
                          _selectedSectionId = secs.isNotEmpty ? secs.first.id : null;
                        });
                        _loadSectionData();
                      },
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: DropdownButtonFormField<String>(
                      initialValue: _availableSections.any((s) => s.id == _selectedSectionId) ? _selectedSectionId : null,
                      decoration: const InputDecoration(labelText: 'Section'),
                      items: _availableSections
                          .map((s) => DropdownMenuItem(value: s.id, child: Text('Section ${s.name}')))
                          .toList(),
                      onChanged: (val) {
                        if (val == null) return;
                        setState(() => _selectedSectionId = val);
                        _loadSectionData();
                      },
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<String>(
                initialValue: _electives.any((e) => e.id == _selectedSubjectId) ? _selectedSubjectId : null,
                decoration: const InputDecoration(labelText: 'Elective Subject'),
                items: _electives
                    .map((e) => DropdownMenuItem(
                          value: e.id,
                          child: Text('${e.name}${e.code.isNotEmpty ? ' (${e.code})' : ''}'),
                        ))
                    .toList(),
                onChanged: _onSubjectChanged,
              ),
              if (_error != null) ...[
                const SizedBox(height: 10),
                Text(_error!, style: const TextStyle(color: AppColors.error, fontSize: 13)),
              ],
              const SizedBox(height: 12),
              if (_electives.isEmpty && !_isLoading)
                Expanded(
                  child: Center(
                    child: Text(
                      'No elective subjects configured for this class.',
                      style: TextStyle(color: context.textSecondaryColor),
                    ),
                  ),
                )
              else if (_isLoading)
                const Expanded(child: Center(child: CircularProgressIndicator()))
              else
                Expanded(
                  child: _students.isEmpty
                      ? Center(
                          child: Text('No active students in this section.', style: TextStyle(color: context.textSecondaryColor)),
                        )
                      : ListView.builder(
                          itemCount: _students.length,
                          itemBuilder: (ctx, i) {
                            final st = _students[i];
                            final id = (st['studentId'] ?? '').toString();
                            final name = (st['fullName'] ?? '').toString();
                            final adm = (st['admissionNumber'] ?? '').toString();
                            final roll = st['rollNumber']?.toString();
                            final checked = _selectedStudentIds.contains(id);
                            return CheckboxListTile(
                              value: checked,
                              title: Text(name, style: const TextStyle(fontWeight: FontWeight.w600)),
                              subtitle: Text('Adm: $adm${roll != null && roll.isNotEmpty ? ' • Roll: $roll' : ''}'),
                              onChanged: (val) {
                                setState(() {
                                  if (val == true) {
                                    _selectedStudentIds.add(id);
                                  } else {
                                    _selectedStudentIds.remove(id);
                                  }
                                });
                              },
                            );
                          },
                        ),
                ),
              const SizedBox(height: 16),
              Row(
                mainAxisAlignment: MainAxisAlignment.end,
                children: [
                  TextButton(
                    onPressed: _isSaving ? null : () => Navigator.of(context).pop(true),
                    child: const Text('Close'),
                  ),
                  const SizedBox(width: 12),
                  ElevatedButton(
                    onPressed: (_isSaving || _selectedSubjectId == null || _students.isEmpty) ? null : _save,
                    style: ElevatedButton.styleFrom(
                      backgroundColor: AppColors.primary,
                      foregroundColor: Colors.white,
                    ),
                    child: _isSaving
                        ? const SizedBox(
                            width: 18,
                            height: 18,
                            child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                          )
                        : Text('Save (${_selectedStudentIds.length} Selected)'),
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
