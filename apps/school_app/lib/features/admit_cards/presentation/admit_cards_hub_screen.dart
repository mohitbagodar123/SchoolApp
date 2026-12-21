import 'dart:typed_data';
import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/utils/file_download_helper.dart';
import '../../../core/widgets/pdf_preview_dialog.dart';
import '../../master_data/models/class_item.dart';
import '../../parent_portal/presentation/widgets/parent_child_selector.dart';
import '../models/admit_card_item.dart';
import '../models/report_card_item.dart';
import 'widgets/admit_card_preview_card.dart';
import 'widgets/id_card_preview_card.dart';
import 'widgets/report_card_preview_card.dart';

class AdmitCardsHubScreen extends ConsumerStatefulWidget {
  const AdmitCardsHubScreen({super.key});

  @override
  ConsumerState<AdmitCardsHubScreen> createState() => _AdmitCardsHubScreenState();
}

class _AdmitCardsHubScreenState extends ConsumerState<AdmitCardsHubScreen>
    with SingleTickerProviderStateMixin {
  late TabController _tabController;

  bool _isLoading = true;

  List<ClassRoomItem> _classes = [];
  List<Map<String, dynamic>> _exams = [];
  List<Map<String, dynamic>> _parentChildren = [];

  String? _selectedExamId;
  String? _selectedClassId;
  String? _selectedSectionId;
  String? _parentStudentId;
  String _searchQuery = '';

  List<StudentAdmitCardItem> _admitCards = [];
  List<StudentIdCardItem> _idCards = [];
  List<StudentReportCardItem> _reportCards = [];
  bool _isPublishingReports = false;
  bool _mobileFiltersExpanded = false;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 3, vsync: this);
    _tabController.addListener(() {
      if (!_tabController.indexIsChanging) {
        setState(() {});
      }
    });
    _loadMetadata();
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  Future<void> _loadMetadata() async {
    setState(() {
      _isLoading = true;
    });

    try {
      final client = ref.read(apiClientProvider);
      final auth = ref.read(authProvider);

      if (auth.isParent) {
        final children = await ref.read(linkedChildrenProvider.future);
        _parentChildren = children;
        final rawExams = await client.getExams();
        _exams = rawExams.whereType<Map<String, dynamic>>().toList();
        if (_selectedExamId == null && _exams.isNotEmpty) {
          _selectedExamId = _exams.first['id']?.toString();
        }
        if (children.isNotEmpty) {
          final active = resolveSelectedChild(children, ref.read(selectedChildIdProvider))!;
          _parentStudentId = childIdOf(active);
          _selectedSectionId = active['sectionId']?.toString();
          if (ref.read(selectedChildIdProvider) != _parentStudentId) {
            ref.read(selectedChildIdProvider.notifier).state = _parentStudentId;
          }
        }
        await _fetchActiveData();
        return;
      }

      final futures = await Future.wait([
        client.getAcademicClasses(),
        client.getExams(),
      ]);

      final rawClasses = futures[0];
      final rawExams = futures[1];

      _classes = rawClasses
          .whereType<Map<String, dynamic>>()
          .map((c) => ClassRoomItem.fromJson(c))
          .toList();

      _exams = rawExams.whereType<Map<String, dynamic>>().toList();

      if (_selectedClassId == null && _classes.isNotEmpty) {
        _selectedClassId = _classes.first.id;
        if (_classes.first.sections.isNotEmpty) {
          _selectedSectionId = _classes.first.sections.first.id;
        }
      }

      if (_selectedExamId == null && _exams.isNotEmpty) {
        _selectedExamId = _exams.first['id']?.toString();
      }

      await _fetchActiveData();
    } catch (_) {
      if (mounted) {
        setState(() {
          _isLoading = false;
          _populateDemoData();
        });
      }
    }
  }

  Future<void> _fetchActiveData() async {
    setState(() => _isLoading = true);
    final client = ref.read(apiClientProvider);

    try {
      if (_selectedSectionId != null && _selectedExamId != null) {
        final rawAdmitCards = await client.getAdmitCardData(
          examId: _selectedExamId!,
          sectionId: _selectedSectionId!,
          studentId: _parentStudentId,
        );
        _admitCards = rawAdmitCards
            .whereType<Map<String, dynamic>>()
            .map((j) => StudentAdmitCardItem.fromJson(j))
            .toList();

        final rawReportCards = await client.getSectionReportCardData(
          examId: _selectedExamId!,
          sectionId: _selectedSectionId!,
          studentId: _parentStudentId,
        );
        _reportCards = rawReportCards
            .whereType<Map<String, dynamic>>()
            .map((j) => StudentReportCardItem.fromJson(j))
            .toList();
      }

      if (_selectedSectionId != null) {
        final rawIdCards = await client.getStudentIdCardsData(
          sectionId: _selectedSectionId!,
          studentId: _parentStudentId,
        );
        _idCards = rawIdCards
            .whereType<Map<String, dynamic>>()
            .map((j) => StudentIdCardItem.fromJson(j))
            .toList();
      }

      if (_admitCards.isEmpty && _idCards.isEmpty && _reportCards.isEmpty && ref.read(authProvider).isDemoMode) {
        _populateDemoData();
      }

      if (mounted) {
        setState(() => _isLoading = false);
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isLoading = false;
          _populateDemoData();
        });
      }
    }
  }

  void _populateDemoData() {
    // High-quality offline demo fallback
    _admitCards = [
      const StudentAdmitCardItem(
        studentId: 'std-001',
        fullName: 'Aarav Sharma',
        rollNumber: '10101',
        admissionNumber: 'DPS/2026/001',
        className: 'Class 10',
        sectionName: 'A',
        examTitle: 'CBSE Secondary School Examination (Class X) - 2026',
        academicYear: '2026-2027',
        schoolName: 'Delhi Public School, R.K. Puram',
        schoolAffiliation: 'Affiliated to CBSE, New Delhi (Affiliation No: 2130048)',
        centerCode: '841021',
        guardianName: 'Dr. Ramesh Sharma',
        photoUrl: null,
        schedule: [
          ExamScheduleItem(
            subjectName: 'English Communicative',
            subjectCode: '101',
            date: '15/02/2027',
            dayOfWeek: 'Monday',
            timeSlot: '10:30 AM - 01:30 PM',
            roomOrHall: 'Room 201',
            maxMarks: 80,
          ),
          ExamScheduleItem(
            subjectName: 'Mathematics Standard',
            subjectCode: '041',
            date: '18/02/2027',
            dayOfWeek: 'Thursday',
            timeSlot: '10:30 AM - 01:30 PM',
            roomOrHall: 'Room 201',
            maxMarks: 80,
          ),
          ExamScheduleItem(
            subjectName: 'Science Theory',
            subjectCode: '086',
            date: '22/02/2027',
            dayOfWeek: 'Monday',
            timeSlot: '10:30 AM - 01:30 PM',
            roomOrHall: 'Room 201',
            maxMarks: 80,
          ),
          ExamScheduleItem(
            subjectName: 'Social Science',
            subjectCode: '087',
            date: '26/02/2027',
            dayOfWeek: 'Friday',
            timeSlot: '10:30 AM - 01:30 PM',
            roomOrHall: 'Room 201',
            maxMarks: 80,
          ),
          ExamScheduleItem(
            subjectName: 'Hindi Course A',
            subjectCode: '002',
            date: '02/03/2027',
            dayOfWeek: 'Tuesday',
            timeSlot: '10:30 AM - 01:30 PM',
            roomOrHall: 'Room 201',
            maxMarks: 80,
          ),
        ],
        instructions: [
          'Candidate must carry this Admit Card with valid School ID Card to the exam center.',
          'Candidates must occupy their designated seats 15 minutes before the commencement of examination.',
          'Electronic gadgets, smart watches, mobile phones, and calculators are strictly prohibited.',
          'Students must wear full official school uniform and carry standard stationary in a transparent pouch.',
        ],
      ),
      const StudentAdmitCardItem(
        studentId: 'std-002',
        fullName: 'Diya Patel',
        rollNumber: '10102',
        admissionNumber: 'DPS/2026/002',
        className: 'Class 10',
        sectionName: 'A',
        examTitle: 'CBSE Secondary School Examination (Class X) - 2026',
        academicYear: '2026-2027',
        schoolName: 'Delhi Public School, R.K. Puram',
        schoolAffiliation: 'Affiliated to CBSE, New Delhi (Affiliation No: 2130048)',
        centerCode: '841021',
        guardianName: 'Suresh Patel',
        photoUrl: null,
        schedule: [
          ExamScheduleItem(
            subjectName: 'English Communicative',
            subjectCode: '101',
            date: '15/02/2027',
            dayOfWeek: 'Monday',
            timeSlot: '10:30 AM - 01:30 PM',
            roomOrHall: 'Room 201',
            maxMarks: 80,
          ),
          ExamScheduleItem(
            subjectName: 'Mathematics Standard',
            subjectCode: '041',
            date: '18/02/2027',
            dayOfWeek: 'Thursday',
            timeSlot: '10:30 AM - 01:30 PM',
            roomOrHall: 'Room 201',
            maxMarks: 80,
          ),
          ExamScheduleItem(
            subjectName: 'Science Theory',
            subjectCode: '086',
            date: '22/02/2027',
            dayOfWeek: 'Monday',
            timeSlot: '10:30 AM - 01:30 PM',
            roomOrHall: 'Room 201',
            maxMarks: 80,
          ),
        ],
        instructions: [
          'Candidate must carry this Admit Card with valid School ID Card to the exam center.',
          'Candidates must occupy their designated seats 15 minutes before the commencement of examination.',
          'Electronic gadgets, smart watches, mobile phones, and calculators are strictly prohibited.',
        ],
      ),
    ];

    _idCards = [
      const StudentIdCardItem(
        studentId: 'std-001',
        fullName: 'Aarav Sharma',
        admissionNumber: 'DPS/2026/001',
        rollNumber: '10101',
        classSection: 'Class 10 - Section A',
        dateOfBirth: '14/05/2011',
        bloodGroup: 'B+',
        emergencyContact: '+91 98765 43210',
        address: 'B-402, Green Valley Apartments, New Delhi 110022',
        schoolName: 'Delhi Public School, R.K. Puram',
        schoolPhone: '+91 11 2617 0000',
        validUntil: '31/03/2027',
      ),
      const StudentIdCardItem(
        studentId: 'std-002',
        fullName: 'Diya Patel',
        admissionNumber: 'DPS/2026/002',
        rollNumber: '10102',
        classSection: 'Class 10 - Section A',
        dateOfBirth: '22/09/2011',
        bloodGroup: 'O+',
        emergencyContact: '+91 98111 22334',
        address: 'Plot 15, Sector 4, R.K. Puram, New Delhi 110022',
        schoolName: 'Delhi Public School, R.K. Puram',
        schoolPhone: '+91 11 2617 0000',
        validUntil: '31/03/2027',
      ),
      const StudentIdCardItem(
        studentId: 'std-003',
        fullName: 'Kabir Singh Verma',
        admissionNumber: 'DPS/2026/003',
        rollNumber: '10103',
        classSection: 'Class 10 - Section A',
        dateOfBirth: '05/12/2010',
        bloodGroup: 'AB+',
        emergencyContact: '+91 97722 88990',
        address: 'Flat 12B, Metro Residency, New Delhi 110016',
        schoolName: 'Delhi Public School, R.K. Puram',
        schoolPhone: '+91 11 2617 0000',
        validUntil: '31/03/2027',
      ),
    ];

    _reportCards = [
      const StudentReportCardItem(
        id: 'rc-001',
        studentId: 'std-001',
        studentName: 'Aarav Sharma',
        admissionNumber: 'DPS/2026/001',
        rollNumber: '10101',
        className: 'Class 10',
        sectionName: 'A',
        schoolName: 'Delhi Public School, R.K. Puram',
        schoolBoard: 'CBSE',
        academicYearName: '2026-2027',
        examName: 'Term 1 Mid-Year Examination',
        subjects: [
          ReportCardSubjectScoreItem(subjectName: 'English Communicative', subjectCode: '101', maxMarks: 100, passingMarks: 33, marksObtained: 92, gradeLabel: 'A1'),
          ReportCardSubjectScoreItem(subjectName: 'Mathematics Standard', subjectCode: '041', maxMarks: 100, passingMarks: 33, marksObtained: 95, gradeLabel: 'A1'),
          ReportCardSubjectScoreItem(subjectName: 'Science', subjectCode: '086', maxMarks: 100, passingMarks: 33, marksObtained: 91, gradeLabel: 'A1'),
        ],
        totalMarksObtained: 278,
        maxPossibleMarks: 300,
        percentage: 92.67,
        overallGrade: 'A1',
        rank: 1,
        attendanceDaysTotal: 110,
        attendanceDaysPresent: 104,
        attendancePercentage: 94.5,
      ),
    ];
  }

  Future<void> _downloadAndSavePdf(
    String fileName,
    Future<List<int>> Function() fetchBytes,
  ) async {
    if (ref.read(authProvider).isDemoMode) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Demo mode: $fileName preview ready.'), backgroundColor: AppColors.primary),
      );
      return;
    }

    if (mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Generating $fileName...'), duration: const Duration(seconds: 2)),
      );
    }

    try {
      final rawBytes = await fetchBytes();
      final bytes = Uint8List.fromList(rawBytes);
      if (bytes.isEmpty) {
        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('PDF is empty or unavailable.'), backgroundColor: AppColors.error),
        );
        return;
      }

      final savedUri = await saveDownloadedBytes(fileName, bytes);
      if (!mounted || savedUri == null) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Saved $fileName'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to download PDF.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  Future<void> _downloadBulkAdmitCards() async {
    final examId = _selectedExamId;
    final sectionId = _selectedSectionId;
    if (examId == null || sectionId == null) return;
    final client = ref.read(apiClientProvider);
    final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
    await _downloadAndSavePdf(
      'admit-cards-section.pdf',
      () => client.downloadAdmitCardPdf(examId: examId, sectionId: sectionId, lang: lang),
    );
  }

  Future<void> _downloadSingleAdmitCard(StudentAdmitCardItem card) async {
    final examId = _selectedExamId;
    final sectionId = _selectedSectionId;
    if (examId == null || sectionId == null) return;
    final client = ref.read(apiClientProvider);
    final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
    final safeAdm = card.admissionNumber.replaceAll(RegExp(r'[^a-zA-Z0-9_-]'), '_');
    await _downloadAndSavePdf(
      'admit-card-$safeAdm.pdf',
      () => client.downloadAdmitCardPdf(
        examId: examId,
        sectionId: sectionId,
        studentId: card.studentId,
        lang: lang,
      ),
    );
  }

  Future<void> _downloadBulkIdCards() async {
    final sectionId = _selectedSectionId;
    if (sectionId == null) return;
    final client = ref.read(apiClientProvider);
    await _downloadAndSavePdf(
      'id-cards-section.pdf',
      () => client.downloadStudentIdCardPdf(sectionId: sectionId),
    );
  }

  Future<void> _downloadSingleIdCard(StudentIdCardItem card) async {
    final sectionId = _selectedSectionId;
    if (sectionId == null) return;
    final client = ref.read(apiClientProvider);
    final safeAdm = card.admissionNumber.replaceAll(RegExp(r'[^a-zA-Z0-9_-]'), '_');
    await _downloadAndSavePdf(
      'id-card-$safeAdm.pdf',
      () => client.downloadStudentIdCardPdf(sectionId: sectionId, studentId: card.studentId),
    );
  }

  Future<void> _downloadBulkReportCards() async {
    final examId = _selectedExamId;
    final sectionId = _selectedSectionId;
    if (examId == null || sectionId == null) return;
    final client = ref.read(apiClientProvider);
    final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
    await _downloadAndSavePdf(
      'report-cards-section.pdf',
      () => client.downloadSectionReportCardPdf(examId: examId, sectionId: sectionId, lang: lang),
    );
  }

  Future<void> _downloadSingleReportCard(StudentReportCardItem card) async {
    final examId = _selectedExamId;
    final sectionId = _selectedSectionId;
    if (examId == null || sectionId == null) return;
    final client = ref.read(apiClientProvider);
    final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
    final safeAdm = card.admissionNumber.replaceAll(RegExp(r'[^a-zA-Z0-9_-]'), '_');
    await _downloadAndSavePdf(
      'report-card-$safeAdm.pdf',
      () => client.downloadSectionReportCardPdf(
        examId: examId,
        sectionId: sectionId,
        studentId: card.studentId,
        lang: lang,
      ),
    );
  }

  Future<void> _publishReportCardsToParents() async {
    final examId = _selectedExamId;
    final sectionId = _selectedSectionId;
    if (examId == null || sectionId == null) return;

    if (ref.read(authProvider).isDemoMode) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Demo mode: Report cards published to parents.'), backgroundColor: AppColors.success),
      );
      return;
    }

    setState(() => _isPublishingReports = true);
    try {
      final client = ref.read(apiClientProvider);
      final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
      final published = await client.generateAndPublishReportCards(
        examId: examId,
        sectionId: sectionId,
        lang: lang,
      );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Published ${published.length} report card(s) to parents.'),
          backgroundColor: AppColors.success,
        ),
      );
      await _fetchActiveData();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to publish report cards.')),
          backgroundColor: AppColors.error,
        ),
      );
    } finally {
      if (mounted) {
        setState(() => _isPublishingReports = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final isHindi = l10n.isHindi;

    final selectedClass = _classes.where((c) => c.id == _selectedClassId).firstOrNull;
    final availableSections = selectedClass?.sections ?? [];

    final filteredAdmitCards = _admitCards.where((c) {
      if (_searchQuery.isEmpty) return true;
      final q = _searchQuery.toLowerCase();
      return c.fullName.toLowerCase().contains(q) ||
          c.rollNumber.toLowerCase().contains(q) ||
          c.admissionNumber.toLowerCase().contains(q);
    }).toList();

    final filteredIdCards = _idCards.where((c) {
      if (_searchQuery.isEmpty) return true;
      final q = _searchQuery.toLowerCase();
      return c.fullName.toLowerCase().contains(q) ||
          c.rollNumber.toLowerCase().contains(q) ||
          c.admissionNumber.toLowerCase().contains(q);
    }).toList();

    final filteredReportCards = _reportCards.where((c) {
      if (_searchQuery.isEmpty) return true;
      final q = _searchQuery.toLowerCase();
      return c.studentName.toLowerCase().contains(q) ||
          c.rollNumber.toLowerCase().contains(q) ||
          c.admissionNumber.toLowerCase().contains(q);
    }).toList();

    final auth = ref.watch(authProvider);
    final isPrincipalOrAdmin = !auth.isParent && !auth.isTeacher;
    final isCompact = MediaQuery.sizeOf(context).width < 700;

    return Scaffold(
      appBar: AppBar(
        toolbarHeight: isCompact ? 48 : kToolbarHeight,
        title: Text(
          isHindi ? 'पत्र एवं रिपोर्ट कार्ड' : 'Cards & Report Cards',
          style: AppTypography.titleLarge.copyWith(fontWeight: FontWeight.bold),
        ),
        bottom: TabBar(
          controller: _tabController,
          isScrollable: isCompact,
          tabAlignment: isCompact ? TabAlignment.start : TabAlignment.fill,
          labelColor: context.primaryColor,
          unselectedLabelColor: context.textSecondaryColor,
          indicatorColor: context.primaryColor,
          tabs: isCompact
              ? [
                  _compactTab(
                    Icons.badge_outlined,
                    isHindi ? 'प्रवेश पत्र' : 'Admit Cards',
                  ),
                  _compactTab(
                    Icons.credit_card_outlined,
                    isHindi ? 'पहचान पत्र' : 'ID Cards',
                  ),
                  _compactTab(
                    Icons.assessment_outlined,
                    isHindi ? 'रिपोर्ट कार्ड' : 'Report Cards',
                  ),
                ]
              : [
                  Tab(
                    icon: const Icon(Icons.badge_outlined),
                    text: isHindi ? 'प्रवेश पत्र (Hall Tickets)' : 'Exam Admit Cards',
                  ),
                  Tab(
                    icon: const Icon(Icons.credit_card_outlined),
                    text: isHindi ? 'छात्र पहचान पत्र' : 'Student ID Cards',
                  ),
                  Tab(
                    icon: const Icon(Icons.assessment_outlined),
                    text: isHindi ? 'रिपोर्ट कार्ड' : 'Report Cards',
                  ),
                ],
        ),
      ),
      body: Column(
        children: [
          if (ref.watch(authProvider).isParent && _parentChildren.length > 1)
            ParentChildSelector(
              children: _parentChildren,
              selectedChildId: ref.watch(selectedChildIdProvider),
              onSelect: (child) {
                final id = childIdOf(child);
                ref.read(selectedChildIdProvider.notifier).state = id;
                setState(() {
                  _parentStudentId = id;
                  _selectedSectionId = child['sectionId']?.toString();
                });
                _fetchActiveData();
              },
            ),
          // Filter Toolbar
          _buildFilterToolbar(
            context: context,
            isCompact: isCompact,
            isHindi: isHindi,
            isParent: auth.isParent,
            isPrincipalOrAdmin: isPrincipalOrAdmin,
            selectedClass: selectedClass,
            availableSections: availableSections,
            hasReportCards: filteredReportCards.isNotEmpty,
          ),

          // Main View Tabs
          Expanded(
            child: _isLoading
                ? const AppLoader.page()
                : TabBarView(
                    controller: _tabController,
                    children: [
                      // Tab 1: Admit Cards
                      filteredAdmitCards.isEmpty
                          ? Center(
                              child: Text(
                                isHindi ? 'कोई प्रवेश पत्र नहीं मिला' : 'No Admit Cards found for this selection.',
                                style: AppTypography.bodyMedium,
                              ),
                            )
                          : ListView.builder(
                              padding: const EdgeInsets.all(16),
                              itemCount: filteredAdmitCards.length,
                              itemBuilder: (context, index) {
                                final card = filteredAdmitCards[index];
                                return AdmitCardPreviewCard(
                                  card: card,
                                  onPreviewPdf: () {
                                    final examId = _selectedExamId;
                                    final sectionId = _selectedSectionId;
                                    if (examId == null || sectionId == null) return;
                                    final client = ref.read(apiClientProvider);
                                    final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
                                    final safeAdm = card.admissionNumber.replaceAll(RegExp(r'[^a-zA-Z0-9_-]'), '_');
                                    showPdfPreviewDialog(
                                      context,
                                      title: '${card.fullName} • Admit Card',
                                      fileName: 'admit-card-$safeAdm.pdf',
                                      fetchPdfBytes: () => client.downloadAdmitCardPdf(
                                        examId: examId,
                                        sectionId: sectionId,
                                        studentId: card.studentId,
                                        lang: lang,
                                      ),
                                    );
                                  },
                                  onDownloadPdf: () => _downloadSingleAdmitCard(card),
                                );
                              },
                            ),

                      // Tab 2: ID Cards
                      filteredIdCards.isEmpty
                          ? Center(
                              child: Text(
                                isHindi ? 'कोई पहचान पत्र नहीं मिला' : 'No Student ID Cards found for this selection.',
                                style: AppTypography.bodyMedium,
                              ),
                            )
                          : LayoutBuilder(
                              builder: (context, constraints) {
                                // Responsive grid on wide screens, list on small
                                final crossAxisCount = constraints.maxWidth > 800 ? 2 : 1;
                                return GridView.builder(
                                  padding: const EdgeInsets.all(16),
                                  gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                                    crossAxisCount: crossAxisCount,
                                    mainAxisExtent: 340,
                                    crossAxisSpacing: 16,
                                    mainAxisSpacing: 16,
                                  ),
                                  itemCount: filteredIdCards.length,
                                  itemBuilder: (context, index) {
                                    final card = filteredIdCards[index];
                                    return IdCardPreviewCard(
                                      card: card,
                                      onPreviewPdf: () {
                                        final sectionId = _selectedSectionId;
                                        if (sectionId == null) return;
                                        final client = ref.read(apiClientProvider);
                                        final safeAdm = card.admissionNumber.replaceAll(RegExp(r'[^a-zA-Z0-9_-]'), '_');
                                        showPdfPreviewDialog(
                                          context,
                                          title: '${card.fullName} • ID Card',
                                          fileName: 'id-card-$safeAdm.pdf',
                                          fetchPdfBytes: () => client.downloadStudentIdCardPdf(
                                            sectionId: sectionId,
                                            studentId: card.studentId,
                                          ),
                                        );
                                      },
                                      onDownloadPdf: () => _downloadSingleIdCard(card),
                                    );
                                  },
                                );
                              },
                            ),

                      // Tab 3: Report Cards
                      filteredReportCards.isEmpty
                          ? Center(
                              child: Text(
                                auth.isParent
                                    ? (isHindi
                                        ? 'इस परीक्षा के लिए रिपोर्ट कार्ड अभी प्रकाशित नहीं हुआ है।'
                                        : 'Report card not published yet for this exam.')
                                    : (isHindi
                                        ? 'इस चयन के लिए कोई रिपोर्ट कार्ड नहीं मिला।'
                                        : 'No Report Cards found for this selection.'),
                                style: AppTypography.bodyMedium,
                              ),
                            )
                          : ListView.builder(
                              padding: const EdgeInsets.all(16),
                              itemCount: filteredReportCards.length,
                              itemBuilder: (context, index) {
                                final card = filteredReportCards[index];
                                return ReportCardPreviewCard(
                                  card: card,
                                  onPreviewPdf: () {
                                    final examId = _selectedExamId;
                                    final sectionId = _selectedSectionId;
                                    if (examId == null || sectionId == null) return;
                                    final client = ref.read(apiClientProvider);
                                    final lang = VidyalayaLocalizations.of(context).isHindi ? 'hi' : 'en';
                                    final safeAdm = card.admissionNumber.replaceAll(RegExp(r'[^a-zA-Z0-9_-]'), '_');
                                    showPdfPreviewDialog(
                                      context,
                                      title: '${card.studentName} • Report Card',
                                      fileName: 'report-card-$safeAdm.pdf',
                                      fetchPdfBytes: () => client.downloadSectionReportCardPdf(
                                        examId: examId,
                                        sectionId: sectionId,
                                        studentId: card.studentId,
                                        lang: lang,
                                      ),
                                    );
                                  },
                                  onDownloadPdf: () => _downloadSingleReportCard(card),
                                );
                              },
                            ),
                    ],
                  ),
          ),
        ],
      ),
    );
  }

  Tab _compactTab(IconData icon, String label) {
    return Tab(
      height: 40,
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 17),
          const SizedBox(width: 6),
          Text(label),
        ],
      ),
    );
  }

  String _selectionSummary(
    ClassRoomItem? selectedClass,
    List<SectionItem> availableSections,
    bool isHindi,
  ) {
    final parts = <String>[];
    if (_tabController.index != 1 && _exams.isNotEmpty) {
      final exam = _exams.where((e) => e['id']?.toString() == _selectedExamId).firstOrNull;
      final examName = exam?['name']?.toString();
      if (examName != null && examName.isNotEmpty) parts.add(examName);
    }
    if (selectedClass != null) {
      final sec = availableSections.where((s) => s.id == _selectedSectionId).firstOrNull;
      parts.add(sec != null ? '${selectedClass.name} • ${sec.name}' : selectedClass.name);
    }
    if (_searchQuery.isNotEmpty) {
      parts.add('"$_searchQuery"');
    }
    if (parts.isEmpty) {
      return isHindi ? 'फ़िल्टर' : 'Filters';
    }
    return parts.join(' · ');
  }

  void _openBulkPreview(BuildContext context, bool isHindi) {
    final examId = _selectedExamId;
    final sectionId = _selectedSectionId;
    final client = ref.read(apiClientProvider);
    final lang = isHindi ? 'hi' : 'en';

    if (_tabController.index == 0) {
      if (examId == null || sectionId == null) return;
      showPdfPreviewDialog(
        context,
        title: isHindi ? 'प्रवेश पत्र पूर्वावलोकन' : 'Admit Cards Preview',
        fileName: 'admit-cards-section.pdf',
        fetchPdfBytes: () => client.downloadAdmitCardPdf(examId: examId, sectionId: sectionId, lang: lang),
      );
    } else if (_tabController.index == 1) {
      if (sectionId == null) return;
      showPdfPreviewDialog(
        context,
        title: isHindi ? 'पहचान पत्र पूर्वावलोकन' : 'Section ID Cards Preview',
        fileName: 'id-cards-section.pdf',
        fetchPdfBytes: () => client.downloadStudentIdCardPdf(sectionId: sectionId),
      );
    } else {
      if (examId == null || sectionId == null) return;
      showPdfPreviewDialog(
        context,
        title: isHindi ? 'रिपोर्ट कार्ड पूर्वावलोकन' : 'Report Cards Preview',
        fileName: 'report-cards-section.pdf',
        fetchPdfBytes: () => client.downloadSectionReportCardPdf(examId: examId, sectionId: sectionId, lang: lang),
      );
    }
  }

  void _downloadBulkActiveTab() {
    if (_tabController.index == 0) {
      _downloadBulkAdmitCards();
    } else if (_tabController.index == 1) {
      _downloadBulkIdCards();
    } else {
      _downloadBulkReportCards();
    }
  }

  Widget _buildFilterToolbar({
    required BuildContext context,
    required bool isCompact,
    required bool isHindi,
    required bool isParent,
    required bool isPrincipalOrAdmin,
    required ClassRoomItem? selectedClass,
    required List<SectionItem> availableSections,
    required bool hasReportCards,
  }) {
    final filterControls = _buildFilterControls(
      isCompact: isCompact,
      isHindi: isHindi,
      isParent: isParent,
      availableSections: availableSections,
    );

    if (!isCompact) {
      return Container(
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
        decoration: BoxDecoration(
          color: context.backgroundColor,
          border: Border(bottom: BorderSide(color: context.borderColor)),
        ),
        child: Wrap(
          spacing: 12,
          runSpacing: 8,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            ...filterControls,
            ..._buildBulkActionButtons(
              context: context,
              isHindi: isHindi,
              isPrincipalOrAdmin: isPrincipalOrAdmin,
              hasReportCards: hasReportCards,
            ),
          ],
        ),
      );
    }

    final disableReportActions = _tabController.index == 2 && !hasReportCards;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
      decoration: BoxDecoration(
        color: context.backgroundColor,
        border: Border(bottom: BorderSide(color: context.borderColor)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              Expanded(
                child: InkWell(
                  borderRadius: BorderRadius.circular(8),
                  onTap: () => setState(() => _mobileFiltersExpanded = !_mobileFiltersExpanded),
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                    decoration: BoxDecoration(
                      color: context.surfaceColor,
                      borderRadius: BorderRadius.circular(8),
                      border: Border.all(
                        color: _mobileFiltersExpanded ? context.primaryColor : context.borderColor,
                      ),
                    ),
                    child: Row(
                      children: [
                        Icon(Icons.tune, size: 17, color: context.primaryColor),
                        const SizedBox(width: 8),
                        Expanded(
                          child: Text(
                            _selectionSummary(selectedClass, availableSections, isHindi),
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w600),
                          ),
                        ),
                        Icon(
                          _mobileFiltersExpanded ? Icons.expand_less : Icons.expand_more,
                          size: 18,
                          color: context.textSecondaryColor,
                        ),
                      ],
                    ),
                  ),
                ),
              ),
              const SizedBox(width: 6),
              IconButton(
                onPressed: disableReportActions ? null : () => _openBulkPreview(context, isHindi),
                icon: const Icon(Icons.visibility_outlined, size: 20),
                tooltip: isHindi ? 'पूर्वावलोकन' : 'Preview PDF',
                visualDensity: VisualDensity.compact,
              ),
              IconButton(
                onPressed: disableReportActions ? null : _downloadBulkActiveTab,
                icon: Icon(Icons.download_outlined, size: 20, color: context.primaryColor),
                tooltip: isHindi ? 'सभी PDF डाउनलोड करें' : 'Download All PDF',
                visualDensity: VisualDensity.compact,
              ),
              if (_tabController.index == 2 && isPrincipalOrAdmin)
                IconButton(
                  onPressed: (_isPublishingReports || !hasReportCards)
                      ? null
                      : _publishReportCardsToParents,
                  icon: _isPublishingReports
                      ? const SizedBox(
                          width: 16,
                          height: 16,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        )
                      : const Icon(Icons.send_outlined, size: 19),
                  tooltip: isHindi ? 'अभिभावकों को भेजें' : 'Publish to Parents',
                  visualDensity: VisualDensity.compact,
                ),
            ],
          ),
          if (_mobileFiltersExpanded) ...[
            const SizedBox(height: 10),
            Wrap(
              spacing: 10,
              runSpacing: 8,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: filterControls,
            ),
          ],
        ],
      ),
    );
  }

  List<Widget> _buildFilterControls({
    required bool isCompact,
    required bool isHindi,
    required bool isParent,
    required List<SectionItem> availableSections,
  }) {
    return [
      if ((_tabController.index == 0 || _tabController.index == 2) && _exams.isNotEmpty)
        DropdownButton<String>(
          value: _selectedExamId,
          hint: Text(isHindi ? 'परीक्षा चुनें' : 'Select Exam'),
          items: _exams.map((ex) {
            return DropdownMenuItem<String>(
              value: ex['id']?.toString(),
              child: Text(ex['name']?.toString() ?? 'Exam'),
            );
          }).toList(),
          onChanged: (val) {
            if (val != null) {
              setState(() => _selectedExamId = val);
              _fetchActiveData();
            }
          },
        ),
      if (!isParent && _classes.isNotEmpty)
        DropdownButton<String>(
          value: _selectedClassId,
          hint: Text(isHindi ? 'कक्षा चुनें' : 'Select Class'),
          items: _classes.map((c) {
            return DropdownMenuItem<String>(
              value: c.id,
              child: Text(c.name),
            );
          }).toList(),
          onChanged: (val) {
            if (val != null) {
              setState(() {
                _selectedClassId = val;
                final cls = _classes.firstWhere((c) => c.id == val);
                _selectedSectionId = cls.sections.isNotEmpty ? cls.sections.first.id : null;
              });
              _fetchActiveData();
            }
          },
        ),
      if (!isParent && availableSections.isNotEmpty)
        DropdownButton<String>(
          value: _selectedSectionId,
          hint: Text(isHindi ? 'अनुभाग' : 'Section'),
          items: availableSections.map((s) {
            return DropdownMenuItem<String>(
              value: s.id,
              child: Text('Section ${s.name}'),
            );
          }).toList(),
          onChanged: (val) {
            if (val != null) {
              setState(() => _selectedSectionId = val);
              _fetchActiveData();
            }
          },
        ),
      SizedBox(
        width: isCompact ? double.infinity : 200,
        height: 38,
        child: TextField(
          decoration: InputDecoration(
            hintText: isHindi ? 'छात्र खोजें...' : 'Filter candidate...',
            prefixIcon: const Icon(Icons.search, size: 18),
            contentPadding: const EdgeInsets.symmetric(vertical: 0, horizontal: 8),
            border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
          ),
          onChanged: (v) => setState(() => _searchQuery = v),
        ),
      ),
    ];
  }

  List<Widget> _buildBulkActionButtons({
    required BuildContext context,
    required bool isHindi,
    required bool isPrincipalOrAdmin,
    required bool hasReportCards,
  }) {
    if (_tabController.index == 0) {
      return [
        OutlinedButton.icon(
          onPressed: () => _openBulkPreview(context, isHindi),
          icon: const Icon(Icons.visibility_outlined, size: 18),
          label: Text(isHindi ? 'पूर्वावलोकन' : 'Preview'),
        ),
        FilledButton.icon(
          onPressed: _downloadBulkAdmitCards,
          icon: const Icon(Icons.print, size: 18),
          label: Text(isHindi ? 'सभी प्रवेश पत्र (PDF)' : 'Print All Admit Cards (PDF)'),
          style: FilledButton.styleFrom(backgroundColor: AppColors.primary),
        ),
      ];
    }
    if (_tabController.index == 1) {
      return [
        OutlinedButton.icon(
          onPressed: () => _openBulkPreview(context, isHindi),
          icon: const Icon(Icons.visibility_outlined, size: 18),
          label: Text(isHindi ? 'पूर्वावलोकन' : 'Preview'),
        ),
        FilledButton.icon(
          onPressed: _downloadBulkIdCards,
          icon: const Icon(Icons.badge, size: 18),
          label: Text(isHindi ? 'सभी पहचान पत्र (PDF)' : 'Print Section ID Cards (PDF)'),
          style: FilledButton.styleFrom(backgroundColor: AppColors.primary),
        ),
      ];
    }
    return [
      OutlinedButton.icon(
        onPressed: !hasReportCards ? null : () => _openBulkPreview(context, isHindi),
        icon: const Icon(Icons.visibility_outlined, size: 18),
        label: Text(isHindi ? 'पूर्वावलोकन' : 'Preview'),
      ),
      FilledButton.icon(
        onPressed: !hasReportCards ? null : _downloadBulkReportCards,
        icon: const Icon(Icons.print, size: 18),
        label: Text(isHindi ? 'सभी रिपोर्ट कार्ड (PDF)' : 'Print All Report Cards (PDF)'),
        style: FilledButton.styleFrom(backgroundColor: AppColors.primary),
      ),
      if (isPrincipalOrAdmin)
        OutlinedButton.icon(
          onPressed: (_isPublishingReports || !hasReportCards)
              ? null
              : _publishReportCardsToParents,
          icon: _isPublishingReports
              ? const SizedBox(
                  width: 16,
                  height: 16,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : const Icon(Icons.send_outlined, size: 18),
          label: Text(isHindi ? 'अभिभावकों को भेजें' : 'Publish to Parents'),
        ),
    ];
  }
}
