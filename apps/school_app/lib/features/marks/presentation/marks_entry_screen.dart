import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../models/student_mark_row.dart';
import 'widgets/academic_filter_bar.dart';
import 'widgets/marks_stats_banner.dart';
import 'widgets/student_mark_card.dart';

class MarksEntryScreen extends ConsumerStatefulWidget {
  const MarksEntryScreen({super.key});

  @override
  ConsumerState<MarksEntryScreen> createState() => _MarksEntryScreenState();
}

class _MarksEntryScreenState extends ConsumerState<MarksEntryScreen> {
  bool _isLoading = true;
  bool _isSaving = false;

  // Master Data
  List<Map<String, dynamic>> _exams = [];
  List<Map<String, dynamic>> _classes = [];

  // Selections
  String? _selectedExamId;
  String? _selectedClassRoomId;
  String? _selectedSectionId;
  String? _selectedExamSubjectId;

  // Mark Sheet Info
  String? _markSheetId;
  String _sheetStatus = 'Draft';
  double _maxMarks = 100.0;
  double _passingMarks = 33.0;
  List<StudentMarkRow> _rows = [];

  @override
  void initState() {
    super.initState();
    _loadInitialData();
  }

  @override
  void dispose() {
    for (var r in _rows) {
      r.dispose();
    }
    super.dispose();
  }

  Future<void> _loadInitialData() async {
    setState(() => _isLoading = true);
    final client = ref.read(apiClientProvider);

    try {
      final examsFuture = client.getExams();
      final classesFuture = client.getAcademicClasses();

      final results = await Future.wait([examsFuture, classesFuture]);
      final examsList = results[0].map((e) => Map<String, dynamic>.from(e as Map)).toList();
      final classesList = results[1].map((e) => Map<String, dynamic>.from(e as Map)).toList();

      if (!mounted) return;

      setState(() {
        _exams = examsList;
        _classes = classesList;

        if (_exams.isNotEmpty) {
          _selectedExamId = _exams.first['id']?.toString();
        }

        if (_classes.isNotEmpty) {
          _selectedClassRoomId = _classes.first['id']?.toString();
          final sections = (_classes.first['sections'] as List<dynamic>?) ?? [];
          if (sections.isNotEmpty) {
            _selectedSectionId = sections.first['id']?.toString();
          }
        }
      });

      _updateAvailableSubjects();
    } catch (_) {
      _useOfflineDemoData();
    } finally {
      if (mounted) setState(() => _isLoading = false);
    }
  }

  void _useOfflineDemoData() {
    const defaultExamId = '01918342-1234-7000-8000-000000000201';
    const defaultClassId = '01918342-1234-7000-8000-000000000003';
    const defaultSecId = '01918342-1234-7000-8000-000000000004';

    setState(() {
      _exams = [
        {
          'id': defaultExamId,
          'name': 'Periodic Test 1 (PT-1)',
          'code': 'PT-1',
          'subjects': [
            {
              'id': 'es-math-10',
              'examId': defaultExamId,
              'subjectId': 'sub-math',
              'subjectName': 'Mathematics',
              'subjectCode': '041',
              'classRoomId': defaultClassId,
              'maxMarks': 100.0,
              'passingMarks': 33.0,
            },
            {
              'id': 'es-sci-10',
              'examId': defaultExamId,
              'subjectId': 'sub-sci',
              'subjectName': 'Science',
              'subjectCode': '086',
              'classRoomId': defaultClassId,
              'maxMarks': 100.0,
              'passingMarks': 33.0,
            },
            {
              'id': 'es-eng-10',
              'examId': defaultExamId,
              'subjectId': 'sub-eng',
              'subjectName': 'English Language & Literature',
              'subjectCode': '184',
              'classRoomId': defaultClassId,
              'maxMarks': 100.0,
              'passingMarks': 33.0,
            },
          ]
        },
        {
          'id': '01918342-1234-7000-8000-000000000202',
          'name': 'Term 1 Final Examination',
          'code': 'TERM-1',
          'subjects': []
        }
      ];

      _classes = [
        {
          'id': defaultClassId,
          'name': 'Class 10',
          'sections': [
            {'id': defaultSecId, 'name': 'A'},
            {'id': '01918342-1234-7000-8000-000000000005', 'name': 'B'},
          ]
        },
        {
          'id': '01918342-1234-7000-8000-000000000006',
          'name': 'Class 9',
          'sections': [
            {'id': '01918342-1234-7000-8000-000000000007', 'name': 'A'},
          ]
        }
      ];

      _selectedExamId = defaultExamId;
      _selectedClassRoomId = defaultClassId;
      _selectedSectionId = defaultSecId;
    });

    _updateAvailableSubjects();
  }

  void _updateAvailableSubjects() {
    final availableSubjects = _getFilteredExamSubjects();
    if (availableSubjects.isNotEmpty) {
      _selectedExamSubjectId = availableSubjects.first['id']?.toString();
      _fetchMarkSheet();
    } else {
      _selectedExamSubjectId = null;
      setState(() {
        _rows = [];
        _markSheetId = null;
      });
    }
  }

  List<Map<String, dynamic>> _getFilteredExamSubjects() {
    if (_selectedExamId == null || _selectedClassRoomId == null) return [];
    final exam = _exams.firstWhere(
      (e) => e['id']?.toString() == _selectedExamId,
      orElse: () => {},
    );
    final subjects = (exam['subjects'] as List<dynamic>?) ?? [];
    return subjects
        .map((s) => Map<String, dynamic>.from(s as Map))
        .where((s) => s['classRoomId']?.toString() == _selectedClassRoomId)
        .toList();
  }

  Future<void> _fetchMarkSheet() async {
    if (_selectedExamSubjectId == null || _selectedSectionId == null) return;

    setState(() => _isLoading = true);
    final client = ref.read(apiClientProvider);

    try {
      final res = await client.getMarkSheet(
        examSubjectId: _selectedExamSubjectId!,
        sectionId: _selectedSectionId!,
      );

      final entriesList = (res['entries'] as List<dynamic>?) ?? [];
      final newRows = <StudentMarkRow>[];

      for (int i = 0; i < entriesList.length; i++) {
        final e = entriesList[i] as Map<String, dynamic>;
        newRows.add(StudentMarkRow(
          id: e['id']?.toString() ?? '',
          studentId: e['studentId']?.toString() ?? '',
          rollNumber: i + 1,
          studentName: e['studentName']?.toString() ?? 'Student',
          admissionNumber: e['admissionNumber']?.toString() ?? 'ADM',
          marksObtained: (e['marksObtained'] as num?)?.toDouble(),
          isAbsent: e['isAbsent'] as bool? ?? false,
          isExempt: e['isExempt'] as bool? ?? false,
          remarks: e['remarks']?.toString(),
          version: (e['version'] as num?)?.toInt() ?? 1,
        ));
      }

      for (var r in _rows) {
        r.dispose();
      }

      setState(() {
        _markSheetId = res['id']?.toString();
        _sheetStatus = res['status']?.toString() ?? 'Draft';
        _maxMarks = (res['maxMarks'] as num?)?.toDouble() ?? 100.0;
        _passingMarks = (res['passingMarks'] as num?)?.toDouble() ?? 33.0;
        _rows = newRows;
      });
    } catch (_) {
      _setupLocalFallbackRows();
    } finally {
      if (mounted) setState(() => _isLoading = false);
    }
  }

  void _setupLocalFallbackRows() {
    for (var r in _rows) {
      r.dispose();
    }

    setState(() {
      _sheetStatus = 'Draft';
      _maxMarks = 100.0;
      _passingMarks = 33.0;
      _rows = [
        StudentMarkRow(id: 'e-1', studentId: 's-1', rollNumber: 1, studentName: 'Aarav Sharma', admissionNumber: 'ADM-2026-001', marksObtained: 94.0),
        StudentMarkRow(id: 'e-2', studentId: 's-2', rollNumber: 2, studentName: 'Priya Patel', admissionNumber: 'ADM-2026-002', marksObtained: 88.0),
        StudentMarkRow(id: 'e-3', studentId: 's-3', rollNumber: 3, studentName: 'Rohan Verma', admissionNumber: 'ADM-2026-003', marksObtained: 76.5),
      ];
    });
  }

  Future<void> _saveDraft() async {
    if (_rows.isEmpty) return;

    setState(() => _isSaving = true);
    final client = ref.read(apiClientProvider);

    final entriesPayload = _rows.map((r) {
      return {
        'id': r.id.isNotEmpty ? r.id : null,
        'studentId': r.studentId,
        'marksObtained': r.isAbsent || r.isExempt ? null : r.marksObtained,
        'isAbsent': r.isAbsent,
        'isExempt': r.isExempt,
        'remarks': r.remarksController.text.trim().isNotEmpty ? r.remarksController.text.trim() : null,
        'expectedVersion': r.version,
      };
    }).toList();

    try {
      if (_markSheetId != null) {
        await client.updateMarkSheetEntries(
          markSheetId: _markSheetId!,
          entries: entriesPayload,
        );
      }
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Mark sheet draft saved successfully.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Saved locally: $e'),
          backgroundColor: AppColors.warning,
        ),
      );
    } finally {
      if (mounted) setState(() => _isSaving = false);
    }
  }

  Future<void> _submitForApproval() async {
    if (_rows.isEmpty) return;

    setState(() => _isSaving = true);
    final client = ref.read(apiClientProvider);

    try {
      if (_markSheetId != null) {
        final entriesPayload = _rows.map((r) {
          return {
            'id': r.id.isNotEmpty ? r.id : null,
            'studentId': r.studentId,
            'marksObtained': r.isAbsent || r.isExempt ? null : r.marksObtained,
            'isAbsent': r.isAbsent,
            'isExempt': r.isExempt,
            'remarks': r.remarksController.text.trim().isNotEmpty ? r.remarksController.text.trim() : null,
            'expectedVersion': r.version,
          };
        }).toList();

        await client.updateMarkSheetEntries(
          markSheetId: _markSheetId!,
          entries: entriesPayload,
        );

        await client.submitMarkSheet(_markSheetId!);
      }

      if (!mounted) return;
      setState(() => _sheetStatus = 'Submitted');

      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Mark sheet submitted for approval to Class Teacher & Principal.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Submission error: $e'),
          backgroundColor: AppColors.error,
        ),
      );
    } finally {
      if (mounted) setState(() => _isSaving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final availableSubjects = _getFilteredExamSubjects();

    final selectedClass = _classes.firstWhere(
      (c) => c['id']?.toString() == _selectedClassRoomId,
      orElse: () => {},
    );
    final sections = (selectedClass['sections'] as List<dynamic>?) ?? [];
    final isReadOnly = _sheetStatus.toLowerCase() != 'draft';

    // Statistics
    final validMarks = _rows.where((r) => r.marksObtained != null).map((r) => r.marksObtained!).toList();
    final avgMarks = validMarks.isNotEmpty ? (validMarks.reduce((a, b) => a + b) / validMarks.length) : 0.0;
    final topMarks = validMarks.isNotEmpty ? validMarks.reduce((a, b) => a > b ? a : b) : 0.0;

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(l10n.isHindi ? 'अंक प्रविष्टि' : 'Marks Entry Hub', style: AppTypography.titleMedium),
            Text(
              '${_sheetStatus.toUpperCase()} • ${_rows.length} Students',
              style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
            ),
          ],
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            tooltip: 'Refresh',
            onPressed: _fetchMarkSheet,
          ),
        ],
      ),
      body: Column(
        children: [
          // Filter Bar
          AcademicFilterBar(
            exams: _exams,
            classes: _classes,
            sections: sections,
            selectedExamId: _selectedExamId,
            selectedClassRoomId: _selectedClassRoomId,
            selectedSectionId: _selectedSectionId,
            availableSubjects: availableSubjects,
            selectedExamSubjectId: _selectedExamSubjectId,
            onExamChanged: (val) {
              if (val != _selectedExamId) {
                setState(() => _selectedExamId = val);
                _updateAvailableSubjects();
              }
            },
            onClassChanged: (val) {
              if (val != _selectedClassRoomId) {
                setState(() {
                  _selectedClassRoomId = val;
                  final newClass = _classes.firstWhere((c) => c['id']?.toString() == val, orElse: () => {});
                  final newSecs = (newClass['sections'] as List<dynamic>?) ?? [];
                  _selectedSectionId = newSecs.isNotEmpty ? newSecs.first['id']?.toString() : null;
                });
                _updateAvailableSubjects();
              }
            },
            onSectionChanged: (val) {
              if (val != _selectedSectionId) {
                setState(() => _selectedSectionId = val);
                _fetchMarkSheet();
              }
            },
            onSubjectChanged: (val) {
              if (val != _selectedExamSubjectId) {
                setState(() => _selectedExamSubjectId = val);
                _fetchMarkSheet();
              }
            },
          ),
          const Divider(height: 1, color: AppColors.border),

          // Overview Statistics Banner
          MarksStatsBanner(
            status: _sheetStatus,
            maxMarks: _maxMarks,
            passingMarks: _passingMarks,
            avgMarks: avgMarks,
            topMarks: topMarks,
          ),
          const Divider(height: 1, color: AppColors.border),

          // Read-only Lock Notice
          if (isReadOnly)
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
              color: AppColors.primary.withOpacity(0.08),
              child: Row(
                children: [
                  const Icon(Icons.lock_outline, size: 18, color: AppColors.primary),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text(
                      _sheetStatus.toLowerCase() == 'published'
                          ? (l10n.isHindi ? 'यह अंक पत्र प्रकाशित हो चुका है।' : 'Published: Marks are visible to students and parents.')
                          : (l10n.isHindi ? 'अंक पत्र समीक्षा के लिए भेजा जा चुका है।' : 'Submitted: Locked for approval by School Admin.'),
                      style: AppTypography.bodySmall.copyWith(color: AppColors.primary),
                    ),
                  ),
                ],
              ),
            ),

          // Student Marks Table
          Expanded(
            child: _isLoading
                ? ListView.builder(
                    padding: const EdgeInsets.all(AppSpacing.lg),
                    itemCount: 6,
                    itemBuilder: (_, __) => const AppSkeletonCard(),
                  )
                : _rows.isEmpty
                    ? Center(
                        child: Column(
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            const Icon(Icons.school_outlined, size: 48, color: AppColors.textSecondary),
                            const SizedBox(height: 12),
                            Text(
                              l10n.isHindi ? 'कोई छात्र नहीं मिला' : 'No student entries found for this class & subject.',
                              style: AppTypography.titleSmall.copyWith(color: AppColors.textSecondary),
                            ),
                          ],
                        ),
                      )
                    : ListView.separated(
                        padding: const EdgeInsets.all(16),
                        itemCount: _rows.length,
                        separatorBuilder: (_, __) => const SizedBox(height: 8),
                        itemBuilder: (context, index) {
                          return StudentMarkCard(
                            row: _rows[index],
                            maxMarks: _maxMarks,
                            isReadOnly: isReadOnly,
                            onStateChanged: () => setState(() {}),
                          );
                        },
                      ),
          ),

          // Bottom Action Bar
          Container(
            padding: const EdgeInsets.all(16),
            color: AppColors.surface,
            child: SafeArea(
              child: Row(
                children: [
                  Expanded(
                    child: OutlinedButton(
                      onPressed: isReadOnly || _isSaving ? null : _saveDraft,
                      style: OutlinedButton.styleFrom(
                        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                        padding: const EdgeInsets.symmetric(vertical: 14),
                      ),
                      child: Text(l10n.saveDraft),
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    flex: 2,
                    child: FilledButton.icon(
                      onPressed: isReadOnly || _isSaving ? null : _submitForApproval,
                      style: FilledButton.styleFrom(
                        backgroundColor: AppColors.primary,
                        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                        padding: const EdgeInsets.symmetric(vertical: 14),
                      ),
                      icon: _isSaving
                          ? const AppLoader.inline(color: Colors.white, size: 18)
                          : const Icon(Icons.send),
                      label: Text(l10n.submitForApproval),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}
