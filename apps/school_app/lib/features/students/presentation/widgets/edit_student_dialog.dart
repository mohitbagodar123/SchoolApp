import 'dart:typed_data';
import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../../../core/widgets/profile_avatar.dart';
import '../../../master_data/models/class_item.dart';
import '../../../master_data/models/subject_item.dart';
import '../../models/student_item.dart';

class EditStudentDialog extends ConsumerStatefulWidget {
  final StudentDetail student;
  final List<ClassRoomItem> classes;

  const EditStudentDialog({
    super.key,
    required this.student,
    required this.classes,
  });

  @override
  ConsumerState<EditStudentDialog> createState() => _EditStudentDialogState();
}

class _EditStudentDialogState extends ConsumerState<EditStudentDialog> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _firstNameController;
  late final TextEditingController _lastNameController;
  late final TextEditingController _rollNumberController;
  late final TextEditingController _addressController;
  late final TextEditingController _previousSchoolController;

  late DateTime _dateOfBirth;
  late String _gender;
  String? _selectedClassId;
  String? _selectedSectionId;
  late bool _isActive;

  List<SubjectItem> _classElectives = [];
  Set<String> _selectedElectiveIds = {};
  bool _loadingElectives = false;
  bool _isSubmitting = false;
  String? _errorMessage;
  Uint8List? _selectedPhotoBytes;
  String? _selectedPhotoName;

  final List<String> _genders = const ['Male', 'Female', 'Other'];

  @override
  void initState() {
    super.initState();
    final s = widget.student;
    _firstNameController = TextEditingController(text: s.firstName);
    _lastNameController = TextEditingController(text: s.lastName);
    _rollNumberController = TextEditingController(text: s.rollNumber ?? '');
    _addressController = TextEditingController(text: s.address ?? '');
    _previousSchoolController = TextEditingController(text: s.previousSchool ?? '');
    _dateOfBirth = DateTime.tryParse(s.dateOfBirth ?? '') ?? DateTime(2011, 1, 1);
    _gender = (s.gender != null && _genders.contains(s.gender)) ? s.gender! : 'Male';
    _selectedClassId = s.classRoomId;
    _selectedSectionId = s.sectionId;
    _isActive = s.isActive;
    _loadElectivesData();
  }

  @override
  void dispose() {
    _firstNameController.dispose();
    _lastNameController.dispose();
    _rollNumberController.dispose();
    _addressController.dispose();
    _previousSchoolController.dispose();
    super.dispose();
  }

  List<SectionItem> get _availableSections {
    if (_selectedClassId == null) return [];
    final cls = widget.classes.firstWhere(
      (c) => c.id == _selectedClassId,
      orElse: () => const ClassRoomItem(id: '', name: ''),
    );
    return cls.sections;
  }

  Future<void> _loadElectivesData() async {
    setState(() => _loadingElectives = true);
    try {
      final client = ref.read(apiClientProvider);
      final studentElectivesRes = await client.getStudentElectives(widget.student.id);
      final rawIds = (studentElectivesRes['subjectIds'] as List<dynamic>? ?? [])
          .map((e) => e.toString())
          .toSet();
      _selectedElectiveIds = rawIds;

      if (_selectedClassId != null && _selectedClassId!.isNotEmpty) {
        await _loadClassElectives(_selectedClassId!);
      }
    } catch (_) {
      // Non-fatal: student can still be edited even if electives fail to load
    } finally {
      if (mounted) setState(() => _loadingElectives = false);
    }
  }

  Future<void> _loadClassElectives(String classId) async {
    try {
      final client = ref.read(apiClientProvider);
      final rawClassSubjects = await client.getClassSubjects(classId);
      final mapped = rawClassSubjects
          .whereType<Map<String, dynamic>>()
          .map((j) => SubjectItem(
                id: (j['subjectId'] ?? j['id'] ?? '').toString(),
                name: (j['subjectName'] ?? j['name'] ?? '').toString(),
                code: (j['subjectCode'] ?? j['code'] ?? '').toString(),
                isElective: j['isElective'] as bool? ?? false,
                displayOrder: (j['displayOrder'] is num) ? (j['displayOrder'] as num).toInt() : 0,
              ))
          .where((s) => s.isElective)
          .toList();

      if (mapped.isNotEmpty && mounted) {
        setState(() => _classElectives = mapped);
        return;
      }

      final allRaw = await client.getAcademicSubjects();
      final allElectives = allRaw
          .whereType<Map<String, dynamic>>()
          .map((j) => SubjectItem.fromJson(j))
          .where((s) => s.isElective)
          .toList();
      if (mounted) {
        setState(() => _classElectives = allElectives);
      }
    } catch (_) {}
  }

  Future<void> _pickPhoto() async {
    final picked = await FilePicker.pickFiles(type: FileType.image);
    if (picked.isEmpty) return;
    final file = picked.first;
    final bytes = await file.readAsBytes();
    if (bytes.isEmpty || !mounted) return;
    setState(() {
      _selectedPhotoBytes = bytes;
      _selectedPhotoName = file.name;
    });
  }

  Future<void> _pickDob() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _dateOfBirth,
      firstDate: DateTime(1998),
      lastDate: DateTime.now(),
    );
    if (picked != null) {
      setState(() => _dateOfBirth = picked);
    }
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    if (_selectedClassId == null || _selectedSectionId == null) {
      setState(() => _errorMessage = 'Please select both Class and Section.');
      return;
    }

    setState(() {
      _isSubmitting = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      String? uploadedPhotoUrl;
      if (_selectedPhotoBytes != null && _selectedPhotoName != null) {
        uploadedPhotoUrl = await client.uploadProfilePhoto(_selectedPhotoBytes!, _selectedPhotoName!);
      }

      final dobIso =
          '${_dateOfBirth.year.toString().padLeft(4, '0')}-${_dateOfBirth.month.toString().padLeft(2, '0')}-${_dateOfBirth.day.toString().padLeft(2, '0')}';

      await client.updateStudent(widget.student.id, {
        'firstName': _firstNameController.text.trim(),
        'lastName': _lastNameController.text.trim(),
        'dateOfBirth': dobIso,
        'gender': _gender,
        'classRoomId': _selectedClassId,
        'sectionId': _selectedSectionId,
        'rollNumber': _rollNumberController.text.trim().isEmpty ? null : _rollNumberController.text.trim(),
        'address': _addressController.text.trim().isEmpty ? null : _addressController.text.trim(),
        'previousSchool': _previousSchoolController.text.trim().isEmpty ? null : _previousSchoolController.text.trim(),
        if (uploadedPhotoUrl != null) 'photoUrl': uploadedPhotoUrl,
        'isActive': _isActive,
        if (_classElectives.isNotEmpty) 'electiveSubjectIds': _selectedElectiveIds.toList(),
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
    final resolvedPhoto = ref.read(apiClientProvider).resolveMediaUrl(widget.student.photoUrl);

    return Dialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 560, maxHeight: 720),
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
                        child: const Icon(Icons.edit_outlined, color: AppColors.primary, size: 22),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              'Edit Student Profile',
                              style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700, color: context.textPrimaryColor),
                            ),
                            Text(
                              'Admission No: ${widget.student.admissionNumber}',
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
                  const SizedBox(height: 14),
                  Center(
                    child: ProfileAvatar(
                      localImageBytes: _selectedPhotoBytes,
                      resolvedPhotoUrl: _selectedPhotoBytes == null ? resolvedPhoto : null,
                      fallbackText: ProfileAvatar.initialsFromName(widget.student.fullName),
                      radius: 32,
                      onUploadTap: _pickPhoto,
                    ),
                  ),
                  if (_errorMessage != null) ...[
                    const SizedBox(height: 12),
                    Container(
                      padding: const EdgeInsets.all(10),
                      decoration: BoxDecoration(
                        color: AppColors.error.withValues(alpha: 0.08),
                        borderRadius: BorderRadius.circular(8),
                      ),
                      child: Text(_errorMessage!, style: const TextStyle(color: AppColors.error, fontSize: 13)),
                    ),
                  ],
                  const SizedBox(height: 16),
                  Row(
                    children: [
                      Expanded(
                        child: TextFormField(
                          controller: _firstNameController,
                          decoration: const InputDecoration(labelText: 'First Name *'),
                          validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: TextFormField(
                          controller: _lastNameController,
                          decoration: const InputDecoration(labelText: 'Last Name *'),
                          validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: InkWell(
                          onTap: _pickDob,
                          child: InputDecorator(
                            decoration: const InputDecoration(
                              labelText: 'Date of Birth *',
                              prefixIcon: Icon(Icons.cake_outlined),
                            ),
                            child: Text(
                              '${_dateOfBirth.day.toString().padLeft(2, '0')}/${_dateOfBirth.month.toString().padLeft(2, '0')}/${_dateOfBirth.year}',
                            ),
                          ),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          initialValue: _gender,
                          decoration: const InputDecoration(labelText: 'Gender *'),
                          items: _genders.map((g) => DropdownMenuItem(value: g, child: Text(g))).toList(),
                          onChanged: (v) {
                            if (v != null) setState(() => _gender = v);
                          },
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          initialValue: widget.classes.any((c) => c.id == _selectedClassId) ? _selectedClassId : null,
                          decoration: const InputDecoration(labelText: 'Class *'),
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
                            _loadClassElectives(val);
                          },
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          initialValue: _availableSections.any((s) => s.id == _selectedSectionId) ? _selectedSectionId : null,
                          decoration: const InputDecoration(labelText: 'Section *'),
                          items: _availableSections
                              .map((s) => DropdownMenuItem(value: s.id, child: Text('Section ${s.name}')))
                              .toList(),
                          onChanged: (val) => setState(() => _selectedSectionId = val),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _rollNumberController,
                    decoration: const InputDecoration(
                      labelText: 'Roll Number',
                      prefixIcon: Icon(Icons.numbers_outlined),
                    ),
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _addressController,
                    decoration: const InputDecoration(
                      labelText: 'Address',
                      prefixIcon: Icon(Icons.home_outlined),
                    ),
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _previousSchoolController,
                    decoration: const InputDecoration(
                      labelText: 'Previous School',
                      prefixIcon: Icon(Icons.school_outlined),
                    ),
                  ),
                  const SizedBox(height: 8),
                  SwitchListTile.adaptive(
                    contentPadding: EdgeInsets.zero,
                    title: const Text('Active Student'),
                    value: _isActive,
                    onChanged: (val) => setState(() => _isActive = val),
                  ),
                  if (_loadingElectives)
                    const Padding(
                      padding: EdgeInsets.symmetric(vertical: 8),
                      child: LinearProgressIndicator(),
                    )
                  else if (_classElectives.isNotEmpty) ...[
                    const Divider(height: 20),
                    Text(
                      'Elective Subjects',
                      style: TextStyle(fontSize: 13, fontWeight: FontWeight.w700, color: context.textPrimaryColor),
                    ),
                    const SizedBox(height: 6),
                    Wrap(
                      spacing: 8,
                      runSpacing: 6,
                      children: _classElectives.map((sub) {
                        final selected = _selectedElectiveIds.contains(sub.id);
                        return FilterChip(
                          label: Text('${sub.name}${sub.code.isNotEmpty ? ' (${sub.code})' : ''}'),
                          selected: selected,
                          onSelected: (val) {
                            setState(() {
                              if (val) {
                                _selectedElectiveIds.add(sub.id);
                              } else {
                                _selectedElectiveIds.remove(sub.id);
                              }
                            });
                          },
                        );
                      }).toList(),
                    ),
                  ],
                  const SizedBox(height: 20),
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
                        ),
                        child: _isSubmitting
                            ? const SizedBox(
                                width: 18,
                                height: 18,
                                child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                              )
                            : const Text('Save Changes'),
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
