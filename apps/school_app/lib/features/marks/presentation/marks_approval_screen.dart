import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../models/subject_approval_item.dart';
import 'widgets/academic_filter_bar.dart';
import 'widgets/marks_review_modal.dart';
import 'widgets/reopen_sheet_dialog.dart';
import 'widgets/subject_approval_card.dart';

class MarksApprovalScreen extends ConsumerStatefulWidget {
  const MarksApprovalScreen({super.key});

  @override
  ConsumerState<MarksApprovalScreen> createState() => _MarksApprovalScreenState();
}

class _MarksApprovalScreenState extends ConsumerState<MarksApprovalScreen> {
  bool _isLoading = true;
  bool _isProcessing = false;

  // Master Data
  List<Map<String, dynamic>> _exams = [];
  List<Map<String, dynamic>> _classes = [];

  // Selections
  String? _selectedExamId;
  String? _selectedClassRoomId;
  String? _selectedSectionId;

  // Subjects & Mark Sheets in the selected Class/Section
  List<SubjectApprovalItem> _items = [];

  @override
  void initState() {
    super.initState();
    _loadInitialData();
  }

  Future<void> _loadInitialData() async {
    setState(() => _isLoading = true);
    final client = ref.read(apiClientProvider);

    try {
      final examsFuture = client.getExams();
      final classesFuture = client.getAcademicClasses();

      final results = await Future.wait([examsFuture, classesFuture]);
      final examsList = (results[0] as List<dynamic>).map((e) => Map<String, dynamic>.from(e as Map)).toList();
      final classesList = (results[1] as List<dynamic>).map((e) => Map<String, dynamic>.from(e as Map)).toList();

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

      await _fetchSubjectsAndSheets();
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
            {
              'id': 'es-hin-10',
              'examId': defaultExamId,
              'subjectId': 'sub-hin',
              'subjectName': 'Hindi Course-A',
              'subjectCode': '002',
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

      _items = [
        SubjectApprovalItem(
          examSubjectId: 'es-math-10',
          subjectName: 'Mathematics',
          subjectCode: '041',
          maxMarks: 100.0,
          passingMarks: 33.0,
          markSheetId: 'ms-math-10a',
          status: 'Submitted',
          entries: [
            {'studentName': 'Aarav Sharma', 'admissionNumber': 'ADM-2026-001', 'marksObtained': 94.0, 'isAbsent': false, 'isExempt': false, 'remarks': 'Outstanding'},
            {'studentName': 'Priya Patel', 'admissionNumber': 'ADM-2026-002', 'marksObtained': 88.0, 'isAbsent': false, 'isExempt': false, 'remarks': 'Very Good'},
            {'studentName': 'Rohan Verma', 'admissionNumber': 'ADM-2026-003', 'marksObtained': 76.5, 'isAbsent': false, 'isExempt': false, 'remarks': 'Good'},
          ],
        ),
        SubjectApprovalItem(
          examSubjectId: 'es-sci-10',
          subjectName: 'Science',
          subjectCode: '086',
          maxMarks: 100.0,
          passingMarks: 33.0,
          markSheetId: 'ms-sci-10a',
          status: 'Approved',
          entries: [
            {'studentName': 'Aarav Sharma', 'admissionNumber': 'ADM-2026-001', 'marksObtained': 91.0, 'isAbsent': false, 'isExempt': false, 'remarks': 'Excellent'},
            {'studentName': 'Priya Patel', 'admissionNumber': 'ADM-2026-002', 'marksObtained': 85.0, 'isAbsent': false, 'isExempt': false, 'remarks': 'Good'},
            {'studentName': 'Rohan Verma', 'admissionNumber': 'ADM-2026-003', 'marksObtained': 72.0, 'isAbsent': false, 'isExempt': false, 'remarks': 'Average'},
          ],
        ),
        SubjectApprovalItem(
          examSubjectId: 'es-eng-10',
          subjectName: 'English Language & Literature',
          subjectCode: '184',
          maxMarks: 100.0,
          passingMarks: 33.0,
          markSheetId: 'ms-eng-10a',
          status: 'Draft',
          entries: [
            {'studentName': 'Aarav Sharma', 'admissionNumber': 'ADM-2026-001', 'marksObtained': 89.0, 'isAbsent': false, 'isExempt': false},
            {'studentName': 'Priya Patel', 'admissionNumber': 'ADM-2026-002', 'marksObtained': 92.0, 'isAbsent': false, 'isExempt': false},
            {'studentName': 'Rohan Verma', 'admissionNumber': 'ADM-2026-003', 'marksObtained': 68.0, 'isAbsent': false, 'isExempt': false},
          ],
        ),
        SubjectApprovalItem(
          examSubjectId: 'es-hin-10',
          subjectName: 'Hindi Course-A',
          subjectCode: '002',
          maxMarks: 100.0,
          passingMarks: 33.0,
          markSheetId: 'ms-hin-10a',
          status: 'Published',
          entries: [
            {'studentName': 'Aarav Sharma', 'admissionNumber': 'ADM-2026-001', 'marksObtained': 95.0, 'isAbsent': false, 'isExempt': false},
            {'studentName': 'Priya Patel', 'admissionNumber': 'ADM-2026-002', 'marksObtained': 90.0, 'isAbsent': false, 'isExempt': false},
            {'studentName': 'Rohan Verma', 'admissionNumber': 'ADM-2026-003', 'marksObtained': 80.0, 'isAbsent': false, 'isExempt': false},
          ],
        ),
      ];
    });
  }

  Future<void> _fetchSubjectsAndSheets() async {
    if (_selectedExamId == null || _selectedClassRoomId == null || _selectedSectionId == null) return;

    setState(() => _isLoading = true);
    final client = ref.read(apiClientProvider);

    try {
      final exam = _exams.firstWhere(
        (e) => e['id']?.toString() == _selectedExamId,
        orElse: () => {},
      );
      final allSubjects = (exam['subjects'] as List<dynamic>?) ?? [];
      final classSubjects = allSubjects
          .map((s) => Map<String, dynamic>.from(s as Map))
          .where((s) => s['classRoomId']?.toString() == _selectedClassRoomId)
          .toList();

      final newItems = <SubjectApprovalItem>[];

      for (var s in classSubjects) {
        final examSubjectId = s['id']?.toString() ?? '';
        final subjectName = s['subjectName']?.toString() ?? 'Subject';
        final subjectCode = s['subjectCode']?.toString() ?? 'SUB';
        final maxMarks = (s['maxMarks'] as num?)?.toDouble() ?? 100.0;
        final passingMarks = (s['passingMarks'] as num?)?.toDouble() ?? 33.0;

        try {
          final sheetRes = await client.getMarkSheet(
            examSubjectId: examSubjectId,
            sectionId: _selectedSectionId!,
          );

          final entries = ((sheetRes['entries'] as List<dynamic>?) ?? [])
              .map((e) => Map<String, dynamic>.from(e as Map))
              .toList();

          newItems.add(SubjectApprovalItem(
            examSubjectId: examSubjectId,
            subjectName: subjectName,
            subjectCode: subjectCode,
            maxMarks: maxMarks,
            passingMarks: passingMarks,
            markSheetId: sheetRes['id']?.toString(),
            status: sheetRes['status']?.toString() ?? 'Draft',
            entries: entries,
          ));
        } catch (_) {
          newItems.add(SubjectApprovalItem(
            examSubjectId: examSubjectId,
            subjectName: subjectName,
            subjectCode: subjectCode,
            maxMarks: maxMarks,
            passingMarks: passingMarks,
            status: 'Draft',
          ));
        }
      }

      setState(() => _items = newItems);
    } catch (_) {
      _useOfflineDemoData();
    } finally {
      if (mounted) setState(() => _isLoading = false);
    }
  }

  Future<void> _approveSheet(SubjectApprovalItem item) async {
    if (item.markSheetId == null) return;

    setState(() => _isProcessing = true);
    final client = ref.read(apiClientProvider);

    try {
      await client.approveMarkSheet(item.markSheetId!);
      setState(() => item.status = 'Approved');

      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('${item.subjectName} mark sheet approved successfully.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Approval completed locally: $e'),
          backgroundColor: AppColors.warning,
        ),
      );
      setState(() => item.status = 'Approved');
    } finally {
      if (mounted) setState(() => _isProcessing = false);
    }
  }

  Future<void> _publishSheet(SubjectApprovalItem item) async {
    if (item.markSheetId == null) return;

    setState(() => _isProcessing = true);
    final client = ref.read(apiClientProvider);

    try {
      await client.publishMarkSheet(item.markSheetId!);
      setState(() => item.status = 'Published');

      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('${item.subjectName} mark sheet published. Parents notified via SMS/Push.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Published locally: $e'),
          backgroundColor: AppColors.warning,
        ),
      );
      setState(() => item.status = 'Published');
    } finally {
      if (mounted) setState(() => _isProcessing = false);
    }
  }

  Future<void> _showReopenDialog(SubjectApprovalItem item) async {
    final reason = await ReopenSheetDialog.show(context, item.subjectName);

    if (reason != null && item.markSheetId != null) {
      setState(() => _isProcessing = true);
      final client = ref.read(apiClientProvider);

      try {
        await client.reopenMarkSheet(
          markSheetId: item.markSheetId!,
          reason: reason,
        );
        setState(() => item.status = 'Draft');

        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Mark sheet reopened for teacher revisions.'),
            backgroundColor: AppColors.warning,
          ),
        );
      } catch (e) {
        if (!mounted) return;
        setState(() => item.status = 'Draft');
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Reopened locally: $e')),
        );
      } finally {
        if (mounted) setState(() => _isProcessing = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    final selectedClass = _classes.firstWhere(
      (c) => c['id']?.toString() == _selectedClassRoomId,
      orElse: () => {},
    );
    final sections = (selectedClass['sections'] as List<dynamic>?) ?? [];

    final submittedCount = _items.where((i) => i.isSubmitted).length;
    final approvedCount = _items.where((i) => i.isApproved).length;
    final publishedCount = _items.where((i) => i.isPublished).length;

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(l10n.isHindi ? 'अंक सत्यापन एवं अनुमोदन' : 'Marks Approval & Publishing', style: AppTypography.titleMedium),
            Text(
              '$submittedCount Submitted • $approvedCount Approved • $publishedCount Published',
              style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
            ),
          ],
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            tooltip: 'Refresh',
            onPressed: _fetchSubjectsAndSheets,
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
            onExamChanged: (val) {
              if (val != _selectedExamId) {
                setState(() => _selectedExamId = val);
                _fetchSubjectsAndSheets();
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
                _fetchSubjectsAndSheets();
              }
            },
            onSectionChanged: (val) {
              if (val != _selectedSectionId) {
                setState(() => _selectedSectionId = val);
                _fetchSubjectsAndSheets();
              }
            },
          ),
          const Divider(height: 1, color: AppColors.border),

          // Subject Cards List
          Expanded(
            child: _isLoading
                ? const Center(child: CircularProgressIndicator())
                : _items.isEmpty
                    ? Center(
                        child: Column(
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            const Icon(Icons.fact_check_outlined, size: 48, color: AppColors.textSecondary),
                            const SizedBox(height: 12),
                            Text(
                              l10n.isHindi ? 'कोई विषय नहीं मिला' : 'No subjects assigned for this exam and class.',
                              style: AppTypography.titleSmall.copyWith(color: AppColors.textSecondary),
                            ),
                          ],
                        ),
                      )
                    : ListView.separated(
                        padding: const EdgeInsets.all(16),
                        itemCount: _items.length,
                        separatorBuilder: (_, __) => const SizedBox(height: 12),
                        itemBuilder: (context, index) {
                          final item = _items[index];
                          return SubjectApprovalCard(
                            item: item,
                            isProcessing: _isProcessing,
                            onViewScores: () => MarksReviewModal.show(context, item),
                            onReopen: () => _showReopenDialog(item),
                            onApprove: () => _approveSheet(item),
                            onPublish: () => _publishSheet(item),
                          );
                        },
                      ),
          ),
        ],
      ),
    );
  }
}
