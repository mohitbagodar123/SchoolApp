import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../models/class_item.dart';
import '../../models/subject_item.dart';
import 'add_subject_dialog.dart';

class SubjectsTabView extends ConsumerStatefulWidget {
  final List<SubjectItem> subjects;
  final List<ClassRoomItem> classes;
  final bool isLoading;
  final VoidCallback onRefresh;

  const SubjectsTabView({
    super.key,
    required this.subjects,
    this.classes = const [],
    required this.isLoading,
    required this.onRefresh,
  });

  @override
  ConsumerState<SubjectsTabView> createState() => _SubjectsTabViewState();
}

class _SubjectsTabViewState extends ConsumerState<SubjectsTabView> {
  bool _showClassCurriculum = false;
  String? _selectedClassId;
  bool _loadingCurriculum = false;
  bool _savingCurriculum = false;

  // Map of subjectId -> isElective for the currently selected class
  final Map<String, bool> _selectedClassSubjects = {};

  @override
  void initState() {
    super.initState();
    if (widget.classes.isNotEmpty) {
      _selectedClassId = widget.classes.first.id;
    }
  }

  Future<void> _openAddSubject(BuildContext context) async {
    final created = await showDialog<bool>(
      context: context,
      builder: (ctx) => const AddSubjectDialog(),
    );
    if (created == true) {
      widget.onRefresh();
    }
  }

  Future<void> _loadClassCurriculum(String classId) async {
    setState(() => _loadingCurriculum = true);
    try {
      final client = ref.read(apiClientProvider);
      final raw = await client.getClassSubjects(classId);
      final next = <String, bool>{};
      for (final item in raw.whereType<Map<String, dynamic>>()) {
        final subjectId = (item['subjectId'] ?? '').toString();
        if (subjectId.isNotEmpty) {
          next[subjectId] = item['isElective'] as bool? ?? false;
        }
      }
      if (mounted) {
        setState(() {
          _selectedClassSubjects
            ..clear()
            ..addAll(next);
          _loadingCurriculum = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() => _loadingCurriculum = false);
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to load curriculum: $e'), backgroundColor: AppColors.error),
        );
      }
    }
  }

  Future<void> _saveClassCurriculum() async {
    if (_selectedClassId == null) return;
    setState(() => _savingCurriculum = true);

    try {
      final client = ref.read(apiClientProvider);
      int order = 1;
      final items = widget.subjects
          .where((s) => _selectedClassSubjects.containsKey(s.id))
          .map((s) => {
                'subjectId': s.id,
                'isElective': _selectedClassSubjects[s.id] ?? s.isElective,
                'displayOrder': order++,
              })
          .toList();

      await client.setClassSubjects(_selectedClassId!, items);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Class curriculum saved.'), backgroundColor: AppColors.success),
        );
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Save failed: $e'), backgroundColor: AppColors.error),
        );
      }
    } finally {
      if (mounted) setState(() => _savingCurriculum = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    if (widget.isLoading) {
      return const Center(child: CircularProgressIndicator());
    }

    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 16, 16, 8),
          child: Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      _showClassCurriculum
                          ? 'Class-Wise Subject Curriculum'
                          : '${widget.subjects.length} Subjects in Catalog',
                      style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: context.textPrimaryColor),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      _showClassCurriculum
                          ? 'Assign which subjects are taught in each class and mark electives.'
                          : 'Standardized curriculum subjects with official CBSE codes.',
                      style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
                    ),
                  ],
                ),
              ),
              if (widget.classes.isNotEmpty) ...[
                SegmentedButton<bool>(
                  segments: const [
                    ButtonSegment(value: false, label: Text('Catalog')),
                    ButtonSegment(value: true, label: Text('Class Mapping')),
                  ],
                  selected: {_showClassCurriculum},
                  onSelectionChanged: (val) {
                    final next = val.first;
                    setState(() => _showClassCurriculum = next);
                    if (next) {
                      _selectedClassId ??= widget.classes.first.id;
                      if (_selectedClassId != null) {
                        _loadClassCurriculum(_selectedClassId!);
                      }
                    }
                  },
                ),
                const SizedBox(width: 12),
              ],
              if (!_showClassCurriculum)
                ElevatedButton.icon(
                  onPressed: () => _openAddSubject(context),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: AppColors.primary,
                    foregroundColor: Colors.white,
                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
                  ),
                  icon: const Icon(Icons.add, size: 18),
                  label: const Text('Add Subject', style: TextStyle(fontWeight: FontWeight.w600)),
                ),
            ],
          ),
        ),
        if (_showClassCurriculum)
          Expanded(child: _buildClassCurriculumView(context))
        else
          Expanded(
            child: widget.subjects.isEmpty
                ? Center(
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        Icon(Icons.menu_book_outlined, size: 56, color: context.textSecondaryColor),
                        const SizedBox(height: 12),
                        Text(
                          'No subjects configured',
                          style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: context.textPrimaryColor),
                        ),
                        const SizedBox(height: 8),
                        Text(
                          'Add subjects to enable marks entry, report cards, and teacher assignments.',
                          style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
                        ),
                        const SizedBox(height: 16),
                        ElevatedButton.icon(
                          onPressed: () => _openAddSubject(context),
                          icon: const Icon(Icons.add),
                          label: const Text('Add First Subject'),
                        ),
                      ],
                    ),
                  )
                : ListView.builder(
                    padding: const EdgeInsets.fromLTRB(16, 8, 16, 24),
                    itemCount: widget.subjects.length,
                    itemBuilder: (context, index) {
                      final item = widget.subjects[index];
                      return _buildSubjectCard(context, item);
                    },
                  ),
          ),
      ],
    );
  }

  Widget _buildClassCurriculumView(BuildContext context) {
    if (widget.classes.isEmpty) {
      return const Center(child: Text('Create classes first to map subjects.'));
    }

    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 8, 16, 8),
          child: Row(
            children: [
              SizedBox(
                width: 260,
                child: DropdownButtonFormField<String>(
                  initialValue: widget.classes.any((c) => c.id == _selectedClassId)
                      ? _selectedClassId
                      : widget.classes.first.id,
                  decoration: const InputDecoration(
                    labelText: 'Select Class',
                    contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                  ),
                  items: widget.classes
                      .map((c) => DropdownMenuItem(value: c.id, child: Text(c.name)))
                      .toList(),
                  onChanged: (val) {
                    if (val == null) return;
                    setState(() => _selectedClassId = val);
                    _loadClassCurriculum(val);
                  },
                ),
              ),
              const SizedBox(width: 12),
              Text(
                '${_selectedClassSubjects.length} of ${widget.subjects.length} subjects enabled',
                style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
              ),
              const Spacer(),
              ElevatedButton.icon(
                onPressed: _savingCurriculum ? null : _saveClassCurriculum,
                style: ElevatedButton.styleFrom(
                  backgroundColor: AppColors.primary,
                  foregroundColor: Colors.white,
                ),
                icon: _savingCurriculum
                    ? const SizedBox(
                        width: 16,
                        height: 16,
                        child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                      )
                    : const Icon(Icons.save_outlined, size: 18),
                label: const Text('Save Class Curriculum'),
              ),
            ],
          ),
        ),
        const Divider(height: 1),
        Expanded(
          child: _loadingCurriculum
              ? const Center(child: CircularProgressIndicator())
              : ListView.builder(
                  padding: const EdgeInsets.fromLTRB(16, 8, 16, 24),
                  itemCount: widget.subjects.length,
                  itemBuilder: (ctx, index) {
                    final sub = widget.subjects[index];
                    final enabled = _selectedClassSubjects.containsKey(sub.id);
                    final isElective = _selectedClassSubjects[sub.id] ?? sub.isElective;

                    return Card(
                      elevation: 0,
                      margin: const EdgeInsets.only(bottom: 8),
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(10),
                        side: BorderSide(
                          color: enabled ? AppColors.primary.withValues(alpha: 0.4) : context.dividerColor,
                        ),
                      ),
                      child: ListTile(
                        leading: Checkbox(
                          value: enabled,
                          onChanged: (val) {
                            setState(() {
                              if (val == true) {
                                _selectedClassSubjects[sub.id] = sub.isElective;
                              } else {
                                _selectedClassSubjects.remove(sub.id);
                              }
                            });
                          },
                        ),
                        title: Text(sub.name, style: const TextStyle(fontWeight: FontWeight.w600)),
                        subtitle: Text('Code: ${sub.code}'),
                        trailing: enabled
                            ? SegmentedButton<bool>(
                                segments: const [
                                  ButtonSegment(value: false, label: Text('Core')),
                                  ButtonSegment(value: true, label: Text('Elective')),
                                ],
                                selected: {isElective},
                                onSelectionChanged: (val) {
                                  setState(() => _selectedClassSubjects[sub.id] = val.first);
                                },
                              )
                            : Text(
                                'Not taught',
                                style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
                              ),
                      ),
                    );
                  },
                ),
        ),
      ],
    );
  }

  Widget _buildSubjectCard(BuildContext context, SubjectItem item) {
    return Card(
      elevation: 0,
      margin: const EdgeInsets.only(bottom: 8),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: context.dividerColor),
      ),
      child: ListTile(
        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
        leading: Container(
          width: 44,
          height: 44,
          alignment: Alignment.center,
          decoration: BoxDecoration(
            color: AppColors.primary.withValues(alpha: 0.1),
            borderRadius: BorderRadius.circular(10),
          ),
          child: const Icon(Icons.menu_book_outlined, color: AppColors.primary),
        ),
        title: Row(
          children: [
            Flexible(
              child: Text(
                item.name,
                style: TextStyle(fontSize: 15, fontWeight: FontWeight.w600, color: context.textPrimaryColor),
                overflow: TextOverflow.ellipsis,
              ),
            ),
            const SizedBox(width: 8),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
              decoration: BoxDecoration(
                color: context.surfaceColor,
                borderRadius: BorderRadius.circular(6),
                border: Border.all(color: context.dividerColor),
              ),
              child: Text(
                item.code,
                style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: context.textSecondaryColor),
              ),
            ),
          ],
        ),
        subtitle: Text(
          item.isElective ? 'Default: Elective' : 'Default: Core / Mandatory',
          style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
        ),
      ),
    );
  }
}
