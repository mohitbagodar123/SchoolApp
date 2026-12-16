import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../models/class_item.dart';
import '../../models/staff_item.dart';
import '../../models/subject_item.dart';

class TeacherAllocationDialog extends ConsumerStatefulWidget {
  final StaffItem staff;
  final List<ClassRoomItem> classes;
  final List<SubjectItem> subjects;

  const TeacherAllocationDialog({
    super.key,
    required this.staff,
    required this.classes,
    required this.subjects,
  });

  @override
  ConsumerState<TeacherAllocationDialog> createState() => _TeacherAllocationDialogState();
}

class _TeacherAllocationDialogState extends ConsumerState<TeacherAllocationDialog> {
  final _formKey = GlobalKey<FormState>();

  String? _selectedSectionId;
  String? _selectedSubjectId;
  bool _isClassTeacher = false;
  late List<SubjectItem> _availableSubjects;

  bool _isSubmitting = false;
  String? _errorMessage;

  @override
  void initState() {
    super.initState();
    _availableSubjects = widget.subjects;
    // Default to first section if available
    for (final c in widget.classes) {
      if (c.sections.isNotEmpty) {
        _selectedSectionId = c.sections.first.id;
        _loadSubjectsForSection(c.sections.first.id);
        break;
      }
    }
  }

  String? _findClassIdForSection(String sectionId) {
    for (final c in widget.classes) {
      if (c.sections.any((s) => s.id == sectionId)) {
        return c.id;
      }
    }
    return null;
  }

  Future<void> _loadSubjectsForSection(String sectionId) async {
    final classId = _findClassIdForSection(sectionId);
    if (classId == null) return;
    final list = await fetchClassSubjectsOrFallback(ref.read(apiClientProvider), classId, widget.subjects);
    if (!mounted) return;
    setState(() {
      _availableSubjects = list;
      if (_selectedSubjectId != null && !_availableSubjects.any((s) => s.id == _selectedSubjectId)) {
        _selectedSubjectId = null;
      }
    });
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    if (_selectedSectionId == null) {
      setState(() => _errorMessage = 'Please select a classroom / section');
      return;
    }

    setState(() {
      _isSubmitting = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      await client.assignTeacher(widget.staff.id, {
        'sectionId': _selectedSectionId,
        'subjectId': _selectedSubjectId,
        'isClassTeacher': _isClassTeacher,
      });

      if (mounted) {
        Navigator.of(context).pop(true);
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isSubmitting = false;
          _errorMessage = e.toString().replaceAll('Exception:', '').trim();
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    // Flatten sections for dropdown
    final List<Map<String, String>> sectionOptions = [];
    for (final c in widget.classes) {
      for (final s in c.sections) {
        sectionOptions.add({
          'id': s.id,
          'label': '${c.name} - Sec ${s.name}${s.roomNumber.isNotEmpty ? ' (${s.roomNumber})' : ''}',
        });
      }
    }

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
                          color: AppColors.secondary.withValues(alpha: 0.1),
                          shape: BoxShape.circle,
                        ),
                        child: const Icon(Icons.assignment_ind_rounded, color: AppColors.secondary, size: 24),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              'Allocate Classroom / Subject',
                              style: TextStyle(fontSize: 17, fontWeight: FontWeight.w700, color: context.textPrimaryColor),
                            ),
                            Text(
                              '${widget.staff.fullName} (${widget.staff.employeeCode})',
                              style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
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
                  if (_errorMessage != null) ...[
                    Container(
                      padding: const EdgeInsets.all(12),
                      decoration: BoxDecoration(
                        color: AppColors.error.withValues(alpha: 0.1),
                        borderRadius: BorderRadius.circular(8),
                        border: Border.all(color: AppColors.error.withValues(alpha: 0.3)),
                      ),
                      child: Text(
                        _errorMessage!,
                        style: const TextStyle(color: AppColors.error, fontSize: 13),
                      ),
                    ),
                    const SizedBox(height: 16),
                  ],
                  DropdownButtonFormField<String>(
                    value: _selectedSectionId,
                    decoration: const InputDecoration(
                      labelText: 'Class & Section *',
                      prefixIcon: Icon(Icons.meeting_room_outlined),
                    ),
                    items: sectionOptions.map((opt) {
                      return DropdownMenuItem<String>(
                        value: opt['id'],
                        child: Text(opt['label']!),
                      );
                    }).toList(),
                    onChanged: (val) {
                      if (val != null) {
                        setState(() => _selectedSectionId = val);
                        _loadSubjectsForSection(val);
                      }
                    },
                    validator: (v) => v == null ? 'Please select a section' : null,
                  ),
                  const SizedBox(height: 16),
                  DropdownButtonFormField<String?>(
                    value: _selectedSubjectId,
                    decoration: const InputDecoration(
                      labelText: 'Subject (Optional for purely Class Teacher role)',
                      prefixIcon: Icon(Icons.menu_book_outlined),
                    ),
                    items: [
                      DropdownMenuItem<String?>(
                        value: null,
                        child: Text('None / General Administration', style: TextStyle(color: context.textSecondaryColor)),
                      ),
                      ..._availableSubjects.map((sub) {
                        return DropdownMenuItem<String?>(
                          value: sub.id,
                          child: Text('${sub.name}${sub.code.isNotEmpty ? ' [${sub.code}]' : ''}'),
                        );
                      }),
                    ],
                    onChanged: (val) {
                      setState(() => _selectedSubjectId = val);
                    },
                  ),
                  const SizedBox(height: 16),
                  Container(
                    padding: const EdgeInsets.all(12),
                    decoration: BoxDecoration(
                      color: _isClassTeacher ? AppColors.primary.withValues(alpha: 0.05) : Colors.transparent,
                      borderRadius: BorderRadius.circular(8),
                      border: Border.all(
                        color: _isClassTeacher ? AppColors.primary.withValues(alpha: 0.3) : context.dividerColor,
                      ),
                    ),
                    child: SwitchListTile.adaptive(
                      contentPadding: EdgeInsets.zero,
                      value: _isClassTeacher,
                      title: Text(
                        'Designate as Primary Class Teacher',
                        style: TextStyle(fontSize: 14, fontWeight: FontWeight.w600, color: context.textPrimaryColor),
                      ),
                      subtitle: Text(
                        'Class teacher oversees attendance, leave approvals, and student report card comments.',
                        style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
                      ),
                      onChanged: (val) => setState(() => _isClassTeacher = val),
                    ),
                  ),
                  const SizedBox(height: 24),
                  Row(
                    mainAxisAlignment: MainAxisAlignment.end,
                    children: [
                      TextButton(
                        onPressed: _isSubmitting ? null : () => Navigator.of(context).pop(false),
                        child: const Text('Cancel'),
                      ),
                      const SizedBox(width: 12),
                      ElevatedButton(
                        onPressed: _isSubmitting ? null : _submit,
                        style: ElevatedButton.styleFrom(
                          backgroundColor: AppColors.primary,
                          foregroundColor: Colors.white,
                          padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
                          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                        ),
                        child: _isSubmitting
                            ? const SizedBox(
                                width: 20,
                                height: 20,
                                child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                              )
                            : const Text('Confirm Allocation'),
                      ),
                    ],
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
