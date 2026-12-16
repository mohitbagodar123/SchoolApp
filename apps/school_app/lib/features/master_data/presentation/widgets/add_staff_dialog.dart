import 'dart:typed_data';
import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../../core/state/app_providers.dart';
import '../../../../core/widgets/profile_avatar.dart';
import '../../models/staff_item.dart';
import 'staff_credentials_dialog.dart';

class AddStaffDialog extends ConsumerStatefulWidget {
  final StaffItem? existingStaff;

  const AddStaffDialog({super.key, this.existingStaff});

  @override
  ConsumerState<AddStaffDialog> createState() => _AddStaffDialogState();
}

class _AddStaffDialogState extends ConsumerState<AddStaffDialog> {
  final _formKey = GlobalKey<FormState>();
  final _employeeCodeController = TextEditingController();
  final _firstNameController = TextEditingController();
  final _lastNameController = TextEditingController();
  final _emailController = TextEditingController();
  final _mobileController = TextEditingController();
  final _designationController = TextEditingController();
  final _tempPasswordController = TextEditingController();

  String _selectedRole = 'Teacher';
  bool _createLoginAccount = true;
  bool _isSubmitting = false;
  String? _errorMessage;
  Uint8List? _selectedPhotoBytes;
  String? _selectedPhotoName;

  final List<String> _roles = const ['Teacher', 'SchoolAdmin', 'Principal', 'Accountant'];

  bool get _isEditing => widget.existingStaff != null;

  @override
  void initState() {
    super.initState();
    final existing = widget.existingStaff;
    if (existing != null) {
      _employeeCodeController.text = existing.employeeCode;
      _firstNameController.text = existing.firstName;
      _lastNameController.text = existing.lastName;
      _emailController.text = existing.email;
      _mobileController.text = existing.mobile;
      _designationController.text = existing.designation ?? '';
      if (_roles.contains(existing.role)) {
        _selectedRole = existing.role;
      }
      _createLoginAccount = false;
    }
  }

  @override
  void dispose() {
    _employeeCodeController.dispose();
    _firstNameController.dispose();
    _lastNameController.dispose();
    _emailController.dispose();
    _mobileController.dispose();
    _designationController.dispose();
    _tempPasswordController.dispose();
    super.dispose();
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

    setState(() {
      _isSubmitting = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      if (_isEditing) {
        final staffId = widget.existingStaff!.id;
        String? uploadedUrl;
        if (_selectedPhotoBytes != null && _selectedPhotoName != null) {
          uploadedUrl = await client.uploadProfilePhoto(_selectedPhotoBytes!, _selectedPhotoName!);
        }
        await client.updateStaff(staffId, {
          'employeeCode': _employeeCodeController.text.trim(),
          'firstName': _firstNameController.text.trim(),
          'lastName': _lastNameController.text.trim(),
          'email': _emailController.text.trim(),
          'mobile': _mobileController.text.trim(),
          'role': _selectedRole,
          'designation': _designationController.text.trim().isEmpty ? null : _designationController.text.trim(),
          if (uploadedUrl != null) 'photoUrl': uploadedUrl,
        });
        if (mounted) {
          Navigator.of(context).pop(true);
        }
        return;
      }

      final staffRes = await client.createStaff({
        'employeeCode': _employeeCodeController.text.trim(),
        'firstName': _firstNameController.text.trim(),
        'lastName': _lastNameController.text.trim(),
        'email': _emailController.text.trim(),
        'mobile': _mobileController.text.trim(),
        'role': _selectedRole,
        'designation': _designationController.text.trim().isEmpty ? null : _designationController.text.trim(),
        'createLoginAccount': _createLoginAccount,
        if (_createLoginAccount && _tempPasswordController.text.trim().isNotEmpty)
          'temporaryPassword': _tempPasswordController.text.trim(),
      });

      final staffId = staffRes['id']?.toString();
      if (staffId != null && _selectedPhotoBytes != null && _selectedPhotoName != null) {
        final uploadedUrl = await client.uploadProfilePhoto(_selectedPhotoBytes!, _selectedPhotoName!);
        await client.updateStaffPhoto(staffId, uploadedUrl);
      }

      if (mounted) {
        final creds = staffRes['credentials'];
        if (creds is Map<String, dynamic>) {
          await showIssuedStaffCredentialsDialog(
            context,
            staffName: '${_firstNameController.text.trim()} ${_lastNameController.text.trim()}'.trim(),
            credentials: creds,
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
    return Dialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 520),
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
                        child: Icon(
                          _isEditing ? Icons.edit_outlined : Icons.person_add_rounded,
                          color: AppColors.primary,
                          size: 24,
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Text(
                          _isEditing ? 'Edit Staff / Teacher' : 'Add Staff / Teacher',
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
                          label: Text(_selectedPhotoBytes == null ? 'Choose Profile Photo' : 'Change Photo'),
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
                      child: Row(
                        children: [
                          const Icon(Icons.error_outline, color: AppColors.error, size: 20),
                          const SizedBox(width: 8),
                          Expanded(
                            child: Text(
                              _errorMessage!,
                              style: const TextStyle(color: AppColors.error, fontSize: 13),
                            ),
                          ),
                        ],
                      ),
                    ),
                    const SizedBox(height: 16),
                  ],
                  Row(
                    children: [
                      Expanded(
                        child: TextFormField(
                          controller: _employeeCodeController,
                          inputFormatters: AppInputFormatters.code,
                          decoration: const InputDecoration(
                            labelText: 'Employee Code *',
                            hintText: 'e.g. EMP005',
                            prefixIcon: Icon(Icons.badge_outlined),
                          ),
                          validator: AppValidators.code(VidyalayaLocalizations.of(context)),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          value: _selectedRole,
                          decoration: const InputDecoration(
                            labelText: 'Role *',
                            prefixIcon: Icon(Icons.security_outlined),
                          ),
                          items: _roles.map((r) => DropdownMenuItem(value: r, child: Text(r))).toList(),
                          onChanged: (val) {
                            if (val != null) setState(() => _selectedRole = val);
                          },
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 14),
                  Row(
                    children: [
                      Expanded(
                        child: TextFormField(
                          controller: _firstNameController,
                          decoration: const InputDecoration(
                            labelText: 'First Name *',
                            prefixIcon: Icon(Icons.person_outline),
                          ),
                          validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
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
                          validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 14),
                  TextFormField(
                    controller: _emailController,
                    keyboardType: TextInputType.emailAddress,
                    decoration: const InputDecoration(
                      labelText: 'Email Address *',
                      prefixIcon: Icon(Icons.email_outlined),
                    ),
                    validator: AppValidators.email(VidyalayaLocalizations.of(context)),
                  ),
                  const SizedBox(height: 14),
                  TextFormField(
                    controller: _mobileController,
                    keyboardType: TextInputType.phone,
                    inputFormatters: AppInputFormatters.indianMobile,
                    decoration: const InputDecoration(
                      labelText: 'Mobile Number *',
                      hintText: '10-digit mobile number',
                      prefixIcon: Icon(Icons.phone_outlined),
                    ),
                    validator: AppValidators.indianMobile(VidyalayaLocalizations.of(context)),
                  ),
                  const SizedBox(height: 14),
                  TextFormField(
                    controller: _designationController,
                    decoration: const InputDecoration(
                      labelText: 'Designation / Subject Specialization',
                      hintText: 'e.g. PGT Physics, TGT Hindi',
                      prefixIcon: Icon(Icons.work_outline),
                    ),
                  ),
                  if (!_isEditing) ...[
                    const SizedBox(height: 12),
                    SwitchListTile(
                      contentPadding: EdgeInsets.zero,
                      title: const Text('Create login credentials'),
                      subtitle: const Text('Allow this staff member to sign in on Staff Login'),
                      value: _createLoginAccount,
                      onChanged: (v) => setState(() => _createLoginAccount = v),
                    ),
                    if (_createLoginAccount) ...[
                      const SizedBox(height: 8),
                      TextFormField(
                        controller: _tempPasswordController,
                        obscureText: true,
                        decoration: const InputDecoration(
                          labelText: 'Temporary Password (optional)',
                          hintText: 'Leave blank to auto-generate',
                          prefixIcon: Icon(Icons.vpn_key_outlined),
                        ),
                        validator: (v) {
                          if (!_createLoginAccount || v == null || v.trim().isEmpty) return null;
                          if (v.trim().length < 8) return 'Must be at least 8 characters';
                          return null;
                        },
                      ),
                    ],
                  ],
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
                            : Text(_isEditing ? 'Update Staff Member' : 'Save Staff Member'),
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
