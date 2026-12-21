import 'dart:typed_data';
import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/utils/file_download_helper.dart';
import '../../master_data/models/class_item.dart';
import '../models/student_item.dart';
import 'widgets/student_360_sheet.dart';
import 'widgets/bulk_electives_dialog.dart';
import 'widgets/student_admission_dialog.dart';
import 'widgets/student_card.dart';

class StudentsDirectoryScreen extends ConsumerStatefulWidget {
  const StudentsDirectoryScreen({super.key});

  @override
  ConsumerState<StudentsDirectoryScreen> createState() => _StudentsDirectoryScreenState();
}

class _StudentsDirectoryScreenState extends ConsumerState<StudentsDirectoryScreen> {
  final _searchController = TextEditingController();

  static const int _pageSize = 100;

  bool _isLoading = true;
  bool _isLoadingMore = false;
  String? _errorMessage;

  List<ClassRoomItem> _classes = [];
  List<StudentDirectoryItem> _students = [];
  int _totalCount = 0;
  int _currentPage = 1;

  String? _selectedClassId; // null = all
  String? _selectedSectionId; // null = all

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _loadData() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
      _currentPage = 1;
    });

    try {
      final client = ref.read(apiClientProvider);

      final classesFuture = client.getAcademicClasses();
      final studentsFuture = client.searchStudentsPaged(
        query: _searchController.text.trim().isEmpty ? null : _searchController.text.trim(),
        classId: _selectedClassId,
        sectionId: _selectedSectionId,
        page: 1,
        pageSize: _pageSize,
      );

      final rawClasses = await classesFuture;
      final studentsResult = await studentsFuture;

      final classes = rawClasses
          .whereType<Map<String, dynamic>>()
          .map((c) => ClassRoomItem.fromJson(c))
          .toList();

      final students = studentsResult.items
          .whereType<Map<String, dynamic>>()
          .map((s) => StudentDirectoryItem.fromJson(s))
          .toList();

      if (mounted) {
        setState(() {
          _classes = classes;
          _students = students;
          _totalCount = studentsResult.totalCount;
          _currentPage = 1;
          _isLoading = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isLoading = false;
          _errorMessage = ApiErrorMapper.toErrorInfo(
            e,
            fallback: 'Unable to load students.',
          ).message;
        });
      }
    }
  }

  Future<void> _loadMore() async {
    if (_isLoadingMore || _students.length >= _totalCount) return;

    setState(() => _isLoadingMore = true);
    try {
      final nextPage = _currentPage + 1;
      final client = ref.read(apiClientProvider);
      final studentsResult = await client.searchStudentsPaged(
        query: _searchController.text.trim().isEmpty ? null : _searchController.text.trim(),
        classId: _selectedClassId,
        sectionId: _selectedSectionId,
        page: nextPage,
        pageSize: _pageSize,
      );

      final moreStudents = studentsResult.items
          .whereType<Map<String, dynamic>>()
          .map((s) => StudentDirectoryItem.fromJson(s))
          .toList();

      if (mounted) {
        setState(() {
          _students = [..._students, ...moreStudents];
          _totalCount = studentsResult.totalCount;
          _currentPage = nextPage;
          _isLoadingMore = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() => _isLoadingMore = false);
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(ApiErrorMapper.toErrorInfo(e, fallback: 'Unable to load more students.').message),
            backgroundColor: AppColors.error,
          ),
        );
      }
    }
  }

  Future<void> _openAdmissionDialog() async {
    final created = await showDialog<bool>(
      context: context,
      builder: (ctx) => StudentAdmissionDialog(
        classes: _classes,
        initialClassRoomId: _selectedClassId,
        initialSectionId: _selectedSectionId,
      ),
    );

    if (created == true) {
      _loadData();
    }
  }

  String _resolveClassSectionLabel(String? classId, String? sectionId) {
    if (classId == null || classId.isEmpty) return 'Unassigned';
    for (final c in _classes) {
      if (c.id == classId) {
        if (sectionId != null && sectionId.isNotEmpty) {
          for (final s in c.sections) {
            if (s.id == sectionId) return '${c.name} - Sec ${s.name}';
          }
        }
        return c.name;
      }
    }
    return 'Unassigned';
  }

  List<SectionItem> get _availableSections {
    if (_selectedClassId == null) return [];
    final c = _classes.firstWhere(
      (cls) => cls.id == _selectedClassId,
      orElse: () => const ClassRoomItem(id: '', name: ''),
    );
    return c.sections;
  }

  Future<void> _exportUdiseCsv() async {
    if (ref.read(authProvider).isDemoMode) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Demo: UDISE+ DCF student CSV export ready in live mode.')),
      );
      return;
    }

    try {
      final bytes = await ref.read(apiClientProvider).exportUdiseStudentsCsv(
            classRoomId: _selectedClassId,
          );
      final saved = await saveDownloadedBytes(
        'udise-dcf-students.csv',
        Uint8List.fromList(bytes),
      );
      if (!mounted || saved == null) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('UDISE+ student CSV exported.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('UDISE+ export failed: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final isCompact = MediaQuery.sizeOf(context).width < 520;

    return Scaffold(
      backgroundColor: context.backgroundColor,
      appBar: AppBar(
        title: Text(
          l10n.isHindi
              ? (isCompact ? 'विद्यार्थी' : 'विद्यार्थी निर्देशिका एवं प्रवेश')
              : (isCompact ? 'Students' : 'Student Directory & Admissions'),
          style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 18),
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.checklist_rounded),
            tooltip: 'Assign Section Electives',
            onPressed: _classes.isEmpty
                ? null
                : () async {
                    await showDialog<bool>(
                      context: context,
                      builder: (ctx) => BulkElectivesDialog(
                        classes: _classes,
                        initialClassId: _selectedClassId,
                        initialSectionId: _selectedSectionId,
                      ),
                    );
                  },
          ),
          IconButton(
            icon: const Icon(Icons.download_outlined),
            tooltip: 'Export UDISE+ CSV',
            onPressed: _exportUdiseCsv,
          ),
          IconButton(
            icon: const Icon(Icons.refresh),
            tooltip: 'Refresh',
            onPressed: _loadData,
          ),
        ],
      ),
      body: Column(
        children: [
          // Filter & Search Controls Header
          Container(
            color: context.surfaceColor,
            padding: const EdgeInsets.fromLTRB(16, 16, 16, 12),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  children: [
                    Expanded(
                      child: TextField(
                        controller: _searchController,
                        decoration: InputDecoration(
                          hintText: isCompact ? 'Search name, adm. no...' : 'Search by student name, admission number, roll no...',
                          prefixIcon: const Icon(Icons.search),
                          suffixIcon: _searchController.text.isNotEmpty
                              ? IconButton(
                                  icon: const Icon(Icons.clear),
                                  onPressed: () {
                                    _searchController.clear();
                                    _loadData();
                                  },
                                )
                              : null,
                          contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
                          filled: true,
                          fillColor: context.backgroundColor,
                          border: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(10),
                            borderSide: BorderSide(color: context.dividerColor),
                          ),
                        ),
                        onSubmitted: (_) => _loadData(),
                      ),
                    ),
                    const SizedBox(width: 10),
                    ElevatedButton.icon(
                      onPressed: _openAdmissionDialog,
                      style: ElevatedButton.styleFrom(
                        backgroundColor: AppColors.primary,
                        foregroundColor: Colors.white,
                        padding: EdgeInsets.symmetric(horizontal: isCompact ? 12 : 16, vertical: 14),
                        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
                      ),
                      icon: const Icon(Icons.person_add_rounded, size: 18),
                      label: Text(isCompact ? 'Admit' : 'New Admission', style: const TextStyle(fontWeight: FontWeight.bold)),
                    ),
                  ],
                ),
                const SizedBox(height: 12),
                // Class and Section Dropdowns Row
                Row(
                  children: [
                    Expanded(
                      child: DropdownButtonFormField<String?>(
                        value: _selectedClassId,
                        isExpanded: true,
                        decoration: const InputDecoration(
                          labelText: 'Filter by Class',
                          prefixIcon: Icon(Icons.school_outlined, size: 20),
                          contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                          isDense: true,
                        ),
                        items: [
                          const DropdownMenuItem<String?>(
                            value: null,
                            child: Text('All Classes', overflow: TextOverflow.ellipsis),
                          ),
                          ..._classes.map((c) => DropdownMenuItem(value: c.id, child: Text(c.name, overflow: TextOverflow.ellipsis))),
                        ],
                        onChanged: (val) {
                          setState(() {
                            _selectedClassId = val;
                            _selectedSectionId = null;
                          });
                          _loadData();
                        },
                      ),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: DropdownButtonFormField<String?>(
                        value: _selectedSectionId,
                        isExpanded: true,
                        decoration: const InputDecoration(
                          labelText: 'Filter by Section',
                          prefixIcon: Icon(Icons.meeting_room_outlined, size: 20),
                          contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                          isDense: true,
                        ),
                        items: [
                          const DropdownMenuItem<String?>(
                            value: null,
                            child: Text('All Sections', overflow: TextOverflow.ellipsis),
                          ),
                          ..._availableSections.map((s) => DropdownMenuItem(value: s.id, child: Text('Section ${s.name}', overflow: TextOverflow.ellipsis))),
                        ],
                        onChanged: _selectedClassId == null
                            ? null
                            : (val) {
                                setState(() => _selectedSectionId = val);
                                _loadData();
                              },
                      ),
                    ),
                  ],
                ),
              ],
            ),
          ),
          const Divider(height: 1),

          // Quick Count Bar
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 12, 16, 6),
            child: Row(
              children: [
                Text(
                  _totalCount > _students.length
                      ? 'Showing ${_students.length} of $_totalCount Enrolled Student(s)'
                      : '$_totalCount Enrolled Student(s)',
                  style: TextStyle(fontWeight: FontWeight.bold, fontSize: 14, color: context.textPrimaryColor),
                ),
                const Spacer(),
                Text(
                  'Tap any student to view 360° Profile',
                  style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
                ),
              ],
            ),
          ),

          // Students List
          Expanded(
            child: _isLoading
                ? ListView.builder(
                    padding: const EdgeInsets.all(AppSpacing.lg),
                    itemCount: 6,
                    itemBuilder: (_, __) => const AppSkeletonCard(),
                  )
                : _errorMessage != null
                    ? Center(
                        child: Column(
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            const Icon(Icons.error_outline, size: 48, color: AppColors.error),
                            const SizedBox(height: 12),
                            Text(_errorMessage!, style: const TextStyle(color: AppColors.error)),
                            const SizedBox(height: 12),
                            ElevatedButton(onPressed: _loadData, child: const Text('Retry')),
                          ],
                        ),
                      )
                    : _students.isEmpty
                        ? Center(
                            child: Column(
                              mainAxisAlignment: MainAxisAlignment.center,
                              children: [
                                const Icon(Icons.people_outline, size: 56, color: AppColors.textMuted),
                                const SizedBox(height: 12),
                                Text(
                                  'No students found',
                                  style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: context.textPrimaryColor),
                                ),
                                const SizedBox(height: 8),
                                Text(
                                  'Enrol new students or adjust the class/section filters.',
                                  style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
                                ),
                                const SizedBox(height: 16),
                                ElevatedButton.icon(
                                  onPressed: _openAdmissionDialog,
                                  icon: const Icon(Icons.add),
                                  label: const Text('Enrol New Student'),
                                ),
                              ],
                            ),
                          )
                        : ListView.builder(
                            padding: const EdgeInsets.fromLTRB(16, 6, 16, 24),
                            itemCount: _students.length + (_students.length < _totalCount ? 1 : 0),
                            itemBuilder: (context, index) {
                              if (index == _students.length) {
                                final remaining = _totalCount - _students.length;
                                return Padding(
                                  padding: const EdgeInsets.symmetric(vertical: 12),
                                  child: Center(
                                    child: OutlinedButton.icon(
                                      onPressed: _isLoadingMore ? null : _loadMore,
                                      icon: _isLoadingMore
                                          ? const SizedBox(
                                              width: 16,
                                              height: 16,
                                              child: CircularProgressIndicator(strokeWidth: 2),
                                            )
                                          : const Icon(Icons.expand_more),
                                      label: Text(
                                        _isLoadingMore
                                            ? 'Loading...'
                                            : 'Load More ($remaining remaining)',
                                      ),
                                    ),
                                  ),
                                );
                              }
                              final student = _students[index];
                              final label = _resolveClassSectionLabel(student.classRoomId, student.sectionId);
                              return StudentCard(
                                student: student,
                                classSectionLabel: label,
                                onTap: () => Student360Sheet.show(context, student.id, _classes),
                              );
                            },
                          ),
          ),
        ],
      ),
    );
  }
}
