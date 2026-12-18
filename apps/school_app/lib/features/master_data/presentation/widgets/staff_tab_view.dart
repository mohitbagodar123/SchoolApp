import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../../../core/widgets/profile_avatar.dart';
import '../../models/class_item.dart';
import '../../models/staff_item.dart';
import '../../models/subject_item.dart';
import 'add_staff_dialog.dart';
import 'staff_credentials_dialog.dart';
import 'teacher_allocation_dialog.dart';

class StaffTabView extends ConsumerStatefulWidget {
  final List<ClassRoomItem> classes;
  final List<SubjectItem> subjects;

  const StaffTabView({
    super.key,
    required this.classes,
    required this.subjects,
  });

  @override
  ConsumerState<StaffTabView> createState() => _StaffTabViewState();
}

class _StaffTabViewState extends ConsumerState<StaffTabView> {
  final _searchController = TextEditingController();
  String _selectedRole = 'All';
  bool _isLoading = true;
  String? _errorMessage;
  List<StaffItem> _staffList = [];

  final List<String> _roleFilters = const ['All', 'Teacher', 'SchoolAdmin', 'Principal', 'Accountant'];

  @override
  void initState() {
    super.initState();
    _loadStaff();
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _loadStaff() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      final rawStaff = await client.getStaffList(
        role: _selectedRole,
        query: _searchController.text.trim().isEmpty ? null : _searchController.text.trim(),
      );

      final list = rawStaff
          .whereType<Map<String, dynamic>>()
          .map((json) => StaffItem.fromJson(json))
          .toList();

      if (mounted) {
        setState(() {
          _staffList = list;
          _isLoading = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isLoading = false;
          _errorMessage = e.toString().replaceAll('Exception:', '').trim();
        });
      }
    }
  }

  Future<void> _openAddStaff() async {
    final created = await showDialog<bool>(
      context: context,
      builder: (context) => const AddStaffDialog(),
    );
    if (created == true) {
      _loadStaff();
    }
  }

  Future<void> _openEditStaff(StaffItem staff) async {
    final updated = await showDialog<bool>(
      context: context,
      builder: (context) => AddStaffDialog(existingStaff: staff),
    );
    if (updated == true) {
      _loadStaff();
    }
  }

  Future<void> _openAllocation(StaffItem staff) async {
    final updated = await showDialog<bool>(
      context: context,
      builder: (context) => TeacherAllocationDialog(
        staff: staff,
        classes: widget.classes,
        subjects: widget.subjects,
      ),
    );
    if (updated == true) {
      _loadStaff();
    }
  }

  Future<void> _issueCredentials(StaffItem staff) async {
    final chosenPassword = await showResetStaffCredentialsDialog(
      context,
      staffName: staff.fullName,
    );
    if (chosenPassword == null || !mounted) return;

    try {
      final client = ref.read(apiClientProvider);
      final creds = await client.issueStaffCredentials(
        staff.id,
        temporaryPassword: chosenPassword.isEmpty ? null : chosenPassword,
      );
      if (!mounted) return;
      await showIssuedStaffCredentialsDialog(
        context,
        staffName: staff.fullName,
        credentials: creds,
      );
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to issue credentials: $e'), backgroundColor: AppColors.error),
        );
      }
    }
  }

  Future<void> _removeAllocation(String assignmentId) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Remove Allocation'),
        content: const Text('Are you sure you want to remove this classroom/subject assignment?'),
        actions: [
          TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Cancel')),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: AppColors.error, foregroundColor: Colors.white),
            onPressed: () => Navigator.of(ctx).pop(true),
            child: const Text('Remove'),
          ),
        ],
      ),
    );

    if (confirmed == true) {
      try {
        final client = ref.read(apiClientProvider);
        await client.removeTeachingAssignment(assignmentId);
        _loadStaff();
      } catch (e) {
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Failed: $e'), backgroundColor: AppColors.error),
          );
        }
      }
    }
  }

  Future<void> _deleteStaff(StaffItem staff) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Deactivate Staff Member'),
        content: Text('Are you sure you want to deactivate ${staff.fullName} (${staff.employeeCode})?'),
        actions: [
          TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Cancel')),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: AppColors.error, foregroundColor: Colors.white),
            onPressed: () => Navigator.of(ctx).pop(true),
            child: const Text('Deactivate'),
          ),
        ],
      ),
    );

    if (confirmed == true) {
      try {
        final client = ref.read(apiClientProvider);
        await client.deleteStaff(staff.id);
        _loadStaff();
      } catch (e) {
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Failed: $e'), backgroundColor: AppColors.error),
          );
        }
      }
    }
  }

  String _resolveSectionLabel(String sectionId) {
    for (final c in widget.classes) {
      for (final s in c.sections) {
        if (s.id == sectionId) {
          return '${c.name} - ${s.name}';
        }
      }
    }
    return 'Section';
  }

  String _resolveSubjectName(String? subjectId) {
    if (subjectId == null) return 'General';
    for (final sub in widget.subjects) {
      if (sub.id == subjectId) {
        return sub.name;
      }
    }
    return 'Subject';
  }

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        // Filter and Search Header
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 16, 16, 8),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  Expanded(
                    child: TextField(
                      controller: _searchController,
                      decoration: InputDecoration(
                        hintText: 'Search by name, employee code, email, mobile...',
                        prefixIcon: const Icon(Icons.search),
                        suffixIcon: _searchController.text.isNotEmpty
                            ? IconButton(
                                icon: const Icon(Icons.clear),
                                onPressed: () {
                                  _searchController.clear();
                                  _loadStaff();
                                },
                              )
                            : null,
                        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                        filled: true,
                        fillColor: context.surfaceColor,
                        border: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(12),
                          borderSide: BorderSide(color: context.dividerColor),
                        ),
                      ),
                      onSubmitted: (_) => _loadStaff(),
                    ),
                  ),
                  const SizedBox(width: 12),
                  ElevatedButton.icon(
                    onPressed: _openAddStaff,
                    style: ElevatedButton.styleFrom(
                      backgroundColor: AppColors.primary,
                      foregroundColor: Colors.white,
                      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 14),
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                    ),
                    icon: const Icon(Icons.person_add_rounded, size: 20),
                    label: const Text('Add Staff', style: TextStyle(fontWeight: FontWeight.w600)),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              // Role Filter Chips
              SingleChildScrollView(
                scrollDirection: Axis.horizontal,
                child: Row(
                  children: _roleFilters.map((role) {
                    final isSelected = _selectedRole == role;
                    return Padding(
                      padding: const EdgeInsets.only(right: 8),
                      child: FilterChip(
                        selected: isSelected,
                        label: Text(role == 'All' ? 'All Roles (${_staffList.length})' : role),
                        labelStyle: TextStyle(
                          color: isSelected ? Colors.white : context.textPrimaryColor,
                          fontWeight: isSelected ? FontWeight.w600 : FontWeight.normal,
                          fontSize: 13,
                        ),
                        selectedColor: AppColors.primary,
                        backgroundColor: context.surfaceColor,
                        side: BorderSide(
                          color: isSelected ? AppColors.primary : context.dividerColor,
                        ),
                        onSelected: (val) {
                          if (val) {
                            setState(() => _selectedRole = role);
                            _loadStaff();
                          }
                        },
                      ),
                    );
                  }).toList(),
                ),
              ),
            ],
          ),
        ),
        // Staff List View
        Expanded(
          child: _isLoading
              ? const Center(child: CircularProgressIndicator())
              : _errorMessage != null
                  ? Center(
                      child: Column(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          const Icon(Icons.error_outline, color: AppColors.error, size: 48),
                          const SizedBox(height: 12),
                          Text(_errorMessage!, style: const TextStyle(color: AppColors.error)),
                          const SizedBox(height: 12),
                          ElevatedButton(onPressed: _loadStaff, child: const Text('Retry')),
                        ],
                      ),
                    )
                  : _staffList.isEmpty
                      ? Center(
                          child: Column(
                            mainAxisAlignment: MainAxisAlignment.center,
                            children: [
                              Icon(Icons.people_outline, size: 56, color: context.textSecondaryColor),
                              const SizedBox(height: 12),
                              Text(
                                'No staff members found',
                                style: TextStyle(fontSize: 16, fontWeight: FontWeight.w600, color: context.textPrimaryColor),
                              ),
                              const SizedBox(height: 8),
                              Text(
                                'Tap "Add Staff" to create teachers, admins, or accountants.',
                                style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
                              ),
                              const SizedBox(height: 16),
                              ElevatedButton.icon(
                                onPressed: _openAddStaff,
                                icon: const Icon(Icons.add),
                                label: const Text('Add Staff Member'),
                              ),
                            ],
                          ),
                        )
                      : ListView.builder(
                          padding: const EdgeInsets.fromLTRB(16, 8, 16, 24),
                          itemCount: _staffList.length,
                          itemBuilder: (context, index) {
                            final staff = _staffList[index];
                            return _buildStaffCard(staff);
                          },
                        ),
        ),
      ],
    );
  }

  Future<void> _uploadStaffPhoto(StaffItem staff) async {
    final picked = await FilePicker.pickFiles(
      type: FileType.image,
    );
    if (picked.isEmpty) return;
    final file = picked.first;
    final bytes = await file.readAsBytes();
    if (bytes.isEmpty) return;

    try {
      final api = ref.read(apiClientProvider);
      final uploadedUrl = await api.uploadProfilePhoto(bytes, file.name);
      await api.updateStaffPhoto(staff.id, uploadedUrl);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Staff photo updated.'), backgroundColor: AppColors.success),
      );
      await _loadStaff();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Upload failed: $e')));
      }
    }
  }

  Widget _buildStaffCard(StaffItem staff) {
    final initials = ProfileAvatar.initialsFromName('${staff.firstName} ${staff.lastName}');
    final resolvedPhoto = ref.read(apiClientProvider).resolveMediaUrl(staff.photoUrl);

    return Card(
      elevation: 0,
      margin: const EdgeInsets.only(bottom: 12),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(14),
        side: BorderSide(color: context.dividerColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Top Row: Avatar, Name, Role Badge, Menu
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                ProfileAvatar(
                  resolvedPhotoUrl: resolvedPhoto,
                  fallbackText: initials.toUpperCase(),
                  radius: 24,
                  onUploadTap: () => _uploadStaffPhoto(staff),
                ),
                const SizedBox(width: 14),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Flexible(
                            child: Text(
                              staff.fullName,
                              style: TextStyle(fontSize: 16, fontWeight: FontWeight.w700, color: context.textPrimaryColor),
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
                              staff.employeeCode,
                              style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: context.textSecondaryColor),
                            ),
                          ),
                        ],
                      ),
                      if (staff.designation != null && staff.designation!.isNotEmpty) ...[
                        const SizedBox(height: 2),
                        Text(
                          staff.designation!,
                          style: const TextStyle(fontSize: 13, color: AppColors.primary, fontWeight: FontWeight.w500),
                        ),
                      ],
                      const SizedBox(height: 6),
                      Wrap(
                        spacing: 12,
                        runSpacing: 4,
                        children: [
                          Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              Icon(Icons.email_outlined, size: 14, color: context.textSecondaryColor),
                              const SizedBox(width: 4),
                              Text(staff.email, style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                            ],
                          ),
                          Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              Icon(Icons.phone_outlined, size: 14, color: context.textSecondaryColor),
                              const SizedBox(width: 4),
                              Text(staff.mobile, style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                            ],
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
                PopupMenuButton<String>(
                  icon: Icon(Icons.more_vert, color: context.textSecondaryColor),
                  onSelected: (val) {
                    if (val == 'edit') _openEditStaff(staff);
                    if (val == 'allocate') _openAllocation(staff);
                    if (val == 'credentials') _issueCredentials(staff);
                    if (val == 'delete') _deleteStaff(staff);
                  },
                  itemBuilder: (ctx) => [
                    const PopupMenuItem(
                      value: 'edit',
                      child: Row(
                        children: [
                          Icon(Icons.edit_outlined, size: 18, color: AppColors.primary),
                          SizedBox(width: 8),
                          Text('Edit Staff Details'),
                        ],
                      ),
                    ),
                    const PopupMenuItem(
                      value: 'allocate',
                      child: Row(
                        children: [
                          Icon(Icons.assignment_ind_outlined, size: 18, color: AppColors.primary),
                          SizedBox(width: 8),
                          Text('Allocate Class / Subject'),
                        ],
                      ),
                    ),
                    const PopupMenuItem(
                      value: 'credentials',
                      child: Row(
                        children: [
                          Icon(Icons.vpn_key_outlined, size: 18, color: AppColors.primary),
                          SizedBox(width: 8),
                          Text('Issue / Reset Login Password'),
                        ],
                      ),
                    ),
                    const PopupMenuItem(
                      value: 'delete',
                      child: Row(
                        children: [
                          Icon(Icons.person_remove_outlined, size: 18, color: AppColors.error),
                          SizedBox(width: 8),
                          Text('Deactivate Staff', style: TextStyle(color: AppColors.error)),
                        ],
                      ),
                    ),
                  ],
                ),
              ],
            ),
            // Teaching Assignments List
            if (staff.teachingAssignments.isNotEmpty) ...[
              const Divider(height: 24),
              Row(
                children: [
                  Icon(Icons.school_outlined, size: 16, color: context.textSecondaryColor),
                  const SizedBox(width: 6),
                  Expanded(
                    child: Text(
                      'Classroom & Subject Allocations:',
                      overflow: TextOverflow.ellipsis,
                      style: TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: context.textSecondaryColor),
                    ),
                  ),
                  const SizedBox(width: 8),
                  InkWell(
                    onTap: () => _openAllocation(staff),
                    borderRadius: BorderRadius.circular(4),
                    child: Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                      child: Text(
                        '+ Add Allocation',
                        style: TextStyle(fontSize: 12, fontWeight: FontWeight.bold, color: context.primaryColor),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 8),
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: staff.teachingAssignments.map((assignment) {
                  final sectionLabel = _resolveSectionLabel(assignment.sectionId);
                  final subjectLabel = _resolveSubjectName(assignment.subjectId);

                  return Container(
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                    decoration: BoxDecoration(
                      color: assignment.isClassTeacher
                          ? (context.isDarkMode ? AppColors.warning.withValues(alpha: 0.16) : const Color(0xFFFFF8E1))
                          : context.surfaceColor,
                      borderRadius: BorderRadius.circular(8),
                      border: Border.all(
                        color: assignment.isClassTeacher
                            ? const Color(0xFFFFB300)
                            : context.dividerColor,
                      ),
                    ),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        if (assignment.isClassTeacher) ...[
                          const Icon(Icons.star_rounded, size: 16, color: Color(0xFFF57F17)),
                          const SizedBox(width: 4),
                          Text(
                            'Class Teacher: ',
                            style: TextStyle(
                              fontSize: 12,
                              fontWeight: FontWeight.bold,
                              color: context.isDarkMode ? AppColors.secondaryLight : const Color(0xFFE65100),
                            ),
                          ),
                        ],
                        Flexible(
                          child: Text(
                            '$sectionLabel ($subjectLabel)',
                            style: TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: context.textPrimaryColor),
                          ),
                        ),
                        const SizedBox(width: 6),
                        InkWell(
                          onTap: () => _removeAllocation(assignment.id),
                          child: Icon(Icons.close, size: 14, color: context.textSecondaryColor),
                        ),
                      ],
                    ),
                  );
                }).toList(),
              ),
            ] else if (staff.role == 'Teacher') ...[
              const SizedBox(height: 12),
              OutlinedButton.icon(
                onPressed: () => _openAllocation(staff),
                style: OutlinedButton.styleFrom(
                  padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                  side: BorderSide(color: context.primaryColor),
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                ),
                icon: Icon(Icons.assignment_ind_outlined, size: 16, color: context.primaryColor),
                label: Text('Allocate Class / Subject', style: TextStyle(fontSize: 12, color: context.primaryColor)),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
