import 'dart:typed_data';
import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../../core/state/app_providers.dart';
import '../../../../core/widgets/profile_avatar.dart';
import '../../../master_data/models/class_item.dart';
import '../../../master_data/models/subject_item.dart';

class StudentAdmissionDialog extends ConsumerStatefulWidget {
  final List<ClassRoomItem> classes;
  final String? initialClassRoomId;
  final String? initialSectionId;

  const StudentAdmissionDialog({
    super.key,
    required this.classes,
    this.initialClassRoomId,
    this.initialSectionId,
  });

  @override
  ConsumerState<StudentAdmissionDialog> createState() => _StudentAdmissionDialogState();
}

class _StudentAdmissionDialogState extends ConsumerState<StudentAdmissionDialog> {
  final _formKey = GlobalKey<FormState>();

  // Student fields
  final _admNumberController = TextEditingController();
  final _firstNameController = TextEditingController();
  final _lastNameController = TextEditingController();
  final _rollNumberController = TextEditingController();
  final _addressController = TextEditingController();
  final _previousSchoolController = TextEditingController();

  DateTime _dateOfBirth = DateTime(2011, 1, 1);
  String _gender = 'Male';
  String? _selectedClassId;
  String? _selectedSectionId;

  // Guardian fields
  final _guardianFirstNameController = TextEditingController();
  final _guardianLastNameController = TextEditingController();
  final _guardianMobileController = TextEditingController();
  final _guardianEmailController = TextEditingController();
  String _guardianRelationship = 'Father';

  bool _isSubmitting = false;
  String? _errorMessage;
  Uint8List? _selectedPhotoBytes;
  String? _selectedPhotoName;

  final List<String> _genders = const ['Male', 'Female', 'Other'];
  final List<String> _relationships = const ['Father', 'Mother', 'Guardian'];
  List<SubjectItem> _classElectives = [];
  final Set<String> _selectedElectiveIds = {};

  @override
  void initState() {
    super.initState();
    // Auto-generate suggested admission number based on timestamp
    final randomSuffix = (DateTime.now().millisecondsSinceEpoch % 900) + 100;
    _admNumberController.text = 'ADM-2026-$randomSuffix';

    _selectedClassId = widget.initialClassRoomId ??
        (widget.classes.isNotEmpty ? widget.classes.first.id : null);

    _updateSectionsForSelectedClass();
    if (_selectedClassId != null) {
      _loadClassElectives(_selectedClassId!);
    }
  }

  Future<void> _loadClassElectives(String classId) async {
    final allForClass = await fetchClassSubjectsOrFallback(
      ref.read(apiClientProvider),
      classId,
      const [],
    );
    if (!mounted) return;
    setState(() {
      _classElectives = allForClass.where((s) => s.isElective).toList();
      _selectedElectiveIds.removeWhere((id) => !_classElectives.any((e) => e.id == id));
    });
  }

  void _updateSectionsForSelectedClass() {
    if (_selectedClassId == null) {
      _selectedSectionId = null;
      return;
    }

    final currentClass = widget.classes.firstWhere(
      (c) => c.id == _selectedClassId,
      orElse: () => widget.classes.first,
    );

    if (currentClass.sections.isNotEmpty) {
      if (widget.initialSectionId != null &&
          currentClass.sections.any((s) => s.id == widget.initialSectionId)) {
        _selectedSectionId = widget.initialSectionId;
      } else {
        _selectedSectionId = currentClass.sections.first.id;
      }
    } else {
      _selectedSectionId = null;
    }
  }

  @override
  void dispose() {
    _admNumberController.dispose();
    _firstNameController.dispose();
    _lastNameController.dispose();
    _rollNumberController.dispose();
    _addressController.dispose();
    _previousSchoolController.dispose();
    _guardianFirstNameController.dispose();
    _guardianLastNameController.dispose();
    _guardianMobileController.dispose();
    _guardianEmailController.dispose();
    super.dispose();
  }

  Future<void> _selectDateOfBirth() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _dateOfBirth,
      firstDate: DateTime(2000),
      lastDate: DateTime.now(),
    );
    if (picked != null) {
      setState(() => _dateOfBirth = picked);
    }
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

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    if (_selectedClassId == null || _selectedSectionId == null) {
      setState(() => _errorMessage = 'Please select class and section');
      return;
    }

    setState(() {
      _isSubmitting = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);

      final dobFormatted =
          '${_dateOfBirth.year.toString().padLeft(4, '0')}-${_dateOfBirth.month.toString().padLeft(2, '0')}-${_dateOfBirth.day.toString().padLeft(2, '0')}';

      // 1. Create Student
      final studentRes = await client.createStudent({
        'admissionNumber': _admNumberController.text.trim(),
        'firstName': _firstNameController.text.trim(),
        'lastName': _lastNameController.text.trim(),
        'dateOfBirth': dobFormatted,
        'gender': _gender,
        'classRoomId': _selectedClassId,
        'sectionId': _selectedSectionId,
        'rollNumber': _rollNumberController.text.trim().isEmpty ? null : _rollNumberController.text.trim(),
        'address': _addressController.text.trim().isEmpty ? null : _addressController.text.trim(),
        'previousSchool': _previousSchoolController.text.trim().isEmpty ? null : _previousSchoolController.text.trim(),
        if (_selectedElectiveIds.isNotEmpty) 'electiveSubjectIds': _selectedElectiveIds.toList(),
      });

      final studentId = studentRes['id']?.toString();

      if (studentId != null && _selectedPhotoBytes != null && _selectedPhotoName != null) {
        final uploadedUrl = await client.uploadProfilePhoto(_selectedPhotoBytes!, _selectedPhotoName!);
        await client.updateStudentPhoto(studentId, uploadedUrl);
      }

      // 2. Link Guardian if mobile provided
      String? onboardingPin;
      if (studentId != null && _guardianMobileController.text.trim().isNotEmpty) {
        final guardianRes = await client.linkGuardian(studentId, {
          'mobile': _guardianMobileController.text.trim(),
          'firstName': _guardianFirstNameController.text.trim().isNotEmpty
              ? _guardianFirstNameController.text.trim()
              : _lastNameController.text.trim(),
          'lastName': _guardianLastNameController.text.trim().isNotEmpty
              ? _guardianLastNameController.text.trim()
              : _lastNameController.text.trim(),
          'relationship': _guardianRelationship,
          'email': _guardianEmailController.text.trim().isEmpty ? null : _guardianEmailController.text.trim(),
          'address': _addressController.text.trim().isEmpty ? null : _addressController.text.trim(),
          'isPrimaryContact': true,
          'canPickUp': true,
        }).catchError((_) => <String, dynamic>{}); // non-blocking
        onboardingPin = guardianRes['onboardingPin']?.toString();
      }

      if (mounted) {
        if (onboardingPin != null && onboardingPin.isNotEmpty) {
          await showDialog<void>(
            context: context,
            builder: (ctx) => AlertDialog(
              title: const Text('Parent Login PIN Generated'),
              content: SelectableText(
                'Share these credentials with the parent:\n\n'
                'Mobile: ${_guardianMobileController.text.trim()}\n'
                'Temporary 6-Digit PIN: $onboardingPin\n\n'
                'They will be prompted to set a new PIN on first sign-in.',
              ),
              actions: [
                ElevatedButton(
                  onPressed: () => Navigator.of(ctx).pop(),
                  child: const Text('Done'),
                ),
              ],
            ),
          );
        }
        if (mounted) {
          Navigator.of(context).pop(true);
        }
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
    final currentClass = widget.classes.firstWhere(
      (c) => c.id == _selectedClassId,
      orElse: () => widget.classes.isNotEmpty
          ? widget.classes.first
          : const ClassRoomItem(id: '', name: 'None'),
    );

    return Dialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 620),
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: SingleChildScrollView(
            child: Form(
              key: _formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  // Dialog Title
                  Row(
                    children: [
                      Container(
                        padding: const EdgeInsets.all(8),
                        decoration: BoxDecoration(
                          color: AppColors.primary.withValues(alpha: 0.1),
                          shape: BoxShape.circle,
                        ),
                        child: const Icon(Icons.person_add_alt_1_rounded, color: AppColors.primary, size: 24),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Text(
                          'New Student Enrolment / Admission',
                          style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700, color: context.textPrimaryColor),
                        ),
                      ),
                      IconButton(
                        icon: Icon(Icons.close, color: context.textSecondaryColor),
                        onPressed: () => Navigator.of(context).pop(false),
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),
                  Center(
                    child: Column(
                      children: [
                        ProfileAvatar(
                          resolvedPhotoUrl: null,
                          localImageBytes: _selectedPhotoBytes,
                          fallbackText: ProfileAvatar.initialsFromName(
                            '${_firstNameController.text} ${_lastNameController.text}',
                          ),
                          radius: 34,
                          onUploadTap: _pickPhoto,
                        ),
                        const SizedBox(height: 6),
                        TextButton.icon(
                          onPressed: _pickPhoto,
                          icon: const Icon(Icons.photo_camera_outlined, size: 16),
                          label: Text(_selectedPhotoBytes == null ? 'Choose Student Photo' : 'Change Photo'),
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(height: 12),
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

                  // Section 1: Basic Information
                  const Text(
                    '1. Student Information',
                    style: TextStyle(fontSize: 14, fontWeight: FontWeight.bold, color: AppColors.primary),
                  ),
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      Expanded(
                        child: TextFormField(
                          controller: _admNumberController,
                          inputFormatters: AppInputFormatters.code,
                          decoration: const InputDecoration(
                            labelText: 'Admission No *',
                            hintText: 'ADM-2026-004',
                            prefixIcon: Icon(Icons.badge_outlined),
                          ),
                          validator: AppValidators.code(VidyalayaLocalizations.of(context)),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: TextFormField(
                          controller: _rollNumberController,
                          keyboardType: TextInputType.number,
                          inputFormatters: AppInputFormatters.digitsOnly(maxLength: 5),
                          decoration: const InputDecoration(
                            labelText: 'Roll Number',
                            hintText: 'e.g. 15',
                            prefixIcon: Icon(Icons.format_list_numbered),
                          ),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: TextFormField(
                          controller: _firstNameController,
                          decoration: const InputDecoration(
                            labelText: 'First Name *',
                            prefixIcon: Icon(Icons.person_outline),
                          ),
                          validator: AppValidators.required(VidyalayaLocalizations.of(context)),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: TextFormField(
                          controller: _lastNameController,
                          decoration: const InputDecoration(
                            labelText: 'Last Name *',
                            prefixIcon: Icon(Icons.person_outline),
                          ),
                          validator: AppValidators.required(VidyalayaLocalizations.of(context)),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: InkWell(
                          onTap: _selectDateOfBirth,
                          child: InputDecorator(
                            decoration: const InputDecoration(
                              labelText: 'Date of Birth *',
                              prefixIcon: Icon(Icons.calendar_today_outlined),
                            ),
                            child: Text(
                              '${_dateOfBirth.day}/${_dateOfBirth.month}/${_dateOfBirth.year}',
                              style: TextStyle(fontSize: 14, color: context.textPrimaryColor),
                            ),
                          ),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          value: _gender,
                          decoration: const InputDecoration(
                            labelText: 'Gender *',
                            prefixIcon: Icon(Icons.wc_outlined),
                          ),
                          items: _genders.map((g) => DropdownMenuItem(value: g, child: Text(g))).toList(),
                          onChanged: (val) {
                            if (val != null) setState(() => _gender = val);
                          },
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),

                  // Section 2: Class & Section Placement
                  const Text(
                    '2. Classroom Placement',
                    style: TextStyle(fontSize: 14, fontWeight: FontWeight.bold, color: AppColors.primary),
                  ),
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          value: _selectedClassId,
                          decoration: const InputDecoration(
                            labelText: 'Academic Class *',
                            prefixIcon: Icon(Icons.school_outlined),
                          ),
                          items: widget.classes.map((c) => DropdownMenuItem(value: c.id, child: Text(c.name))).toList(),
                          onChanged: (val) {
                            setState(() {
                              _selectedClassId = val;
                              _updateSectionsForSelectedClass();
                            });
                            if (val != null) {
                              _loadClassElectives(val);
                            }
                          },
                          validator: (v) => v == null ? 'Required' : null,
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          value: _selectedSectionId,
                          decoration: const InputDecoration(
                            labelText: 'Section *',
                            prefixIcon: Icon(Icons.meeting_room_outlined),
                          ),
                          items: currentClass.sections.map((s) {
                            return DropdownMenuItem(
                              value: s.id,
                              child: Text('Section ${s.name} (${s.roomNumber})'),
                            );
                          }).toList(),
                          onChanged: (val) {
                            setState(() => _selectedSectionId = val);
                          },
                          validator: (v) => v == null ? 'Required' : null,
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _addressController,
                    decoration: const InputDecoration(
                      labelText: 'Residential Address',
                      hintText: 'Sector 4, Bokaro Steel City',
                      prefixIcon: Icon(Icons.home_outlined),
                    ),
                  ),
                  if (_classElectives.isNotEmpty) ...[
                    const SizedBox(height: 12),
                    Text(
                      'Elective Subjects',
                      style: TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: context.textPrimaryColor),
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
                  const SizedBox(height: 16),

                  // Section 3: Parent / Guardian Contact
                  const Text(
                    '3. Primary Guardian Contact',
                    style: TextStyle(fontSize: 14, fontWeight: FontWeight.bold, color: AppColors.primary),
                  ),
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      Expanded(
                        child: TextFormField(
                          controller: _guardianFirstNameController,
                          decoration: const InputDecoration(
                            labelText: 'Guardian Name',
                            hintText: 'e.g. Ramesh Sharma',
                            prefixIcon: Icon(Icons.family_restroom_outlined),
                          ),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          value: _guardianRelationship,
                          decoration: const InputDecoration(
                            labelText: 'Relationship',
                            prefixIcon: Icon(Icons.favorite_outline),
                          ),
                          items: _relationships.map((r) => DropdownMenuItem(value: r, child: Text(r))).toList(),
                          onChanged: (val) {
                            if (val != null) setState(() => _guardianRelationship = val);
                          },
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: TextFormField(
                          controller: _guardianMobileController,
                          keyboardType: TextInputType.phone,
                          inputFormatters: AppInputFormatters.indianMobile,
                          decoration: const InputDecoration(
                            labelText: 'Guardian Mobile *',
                            hintText: '10-digit mobile number',
                            prefixIcon: Icon(Icons.phone_outlined),
                          ),
                          validator: AppValidators.indianMobile(VidyalayaLocalizations.of(context)),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: TextFormField(
                          controller: _guardianEmailController,
                          keyboardType: TextInputType.emailAddress,
                          validator: AppValidators.email(VidyalayaLocalizations.of(context), isRequired: false),
                          decoration: const InputDecoration(
                            labelText: 'Guardian Email',
                            prefixIcon: Icon(Icons.email_outlined),
                          ),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 24),

                  // Action Buttons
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
                            : const Text('Complete Admission'),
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
