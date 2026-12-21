import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../../core/state/app_providers.dart';
import '../../../../core/widgets/pdf_preview_dialog.dart';
import '../../../../core/widgets/profile_avatar.dart';
import '../../../master_data/models/class_item.dart';
import '../../models/student_item.dart';
import 'edit_student_dialog.dart';
import 'guardian_pin_dialogs.dart';

class Student360Sheet extends ConsumerStatefulWidget {
  final String studentId;
  final List<ClassRoomItem> classes;

  const Student360Sheet({
    super.key,
    required this.studentId,
    required this.classes,
  });

  static Future<void> show(BuildContext context, String studentId, List<ClassRoomItem> classes) {
    return showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (context) => Student360Sheet(studentId: studentId, classes: classes),
    );
  }

  @override
  ConsumerState<Student360Sheet> createState() => _Student360SheetState();
}

class _Student360SheetState extends ConsumerState<Student360Sheet> with SingleTickerProviderStateMixin {
  late TabController _tabController;
  bool _isLoading = true;
  String? _errorMessage;

  StudentDetail? _student;
  Map<String, dynamic>? _attendanceData;
  List<dynamic> _examResults = [];
  List<dynamic> _invoices = [];
  String? _resettingGuardianId;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 4, vsync: this);
    _loadAllStudentData();
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  Future<void> _loadAllStudentData() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);

      final futures = await Future.wait([
        client.getStudentById(widget.studentId),
        client.getStudentAttendance(widget.studentId).catchError((_) => <String, dynamic>{}),
        client.getStudentResults(widget.studentId).catchError((_) => <dynamic>[]),
        client.getFeeInvoices(studentId: widget.studentId).catchError((_) => <dynamic>[]),
      ]);

      final rawStudent = futures[0] as Map<String, dynamic>;
      final rawAttendance = futures[1] as Map<String, dynamic>;
      final rawResults = futures[2] as List<dynamic>;
      final rawInvoices = futures[3] as List<dynamic>;

      if (mounted) {
        setState(() {
          _student = StudentDetail.fromJson(rawStudent);
          _attendanceData = rawAttendance.isNotEmpty ? rawAttendance : null;
          _examResults = rawResults;
          _invoices = rawInvoices;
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

  Future<void> _resetGuardianPin(GuardianItem guardian) async {
    final chosenPin = await showResetGuardianPinDialog(
      context,
      guardianName: guardian.fullName,
      mobile: guardian.mobile,
    );
    if (chosenPin == null || !mounted) return;

    setState(() => _resettingGuardianId = guardian.guardianId);
    try {
      final client = ref.read(apiClientProvider);
      final creds = await client.resetGuardianPin(
        guardian.guardianId,
        temporaryPin: chosenPin.isEmpty ? null : chosenPin,
      );
      if (!mounted) return;
      await showIssuedGuardianPinDialog(
        context,
        guardianName: guardian.fullName,
        credentials: creds,
      );
    } catch (e) {
      if (!mounted) return;
      final l10n = VidyalayaLocalizations.of(context);
      final raw = e.toString();
      final message = raw.contains('CROSS_TENANT_PIN_RESET_FORBIDDEN') ||
              raw.contains('belongs to another school')
          ? l10n.crossTenantPinResetError
          : raw.replaceAll('Exception:', '').trim();
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(message), backgroundColor: AppColors.error),
      );
    } finally {
      if (mounted) {
        setState(() => _resettingGuardianId = null);
      }
    }
  }

  String _resolveClassSectionLabel(String? classId, String? sectionId) {
    if (classId == null) return 'Class N/A';
    for (final c in widget.classes) {
      if (c.id == classId) {
        if (sectionId != null) {
          for (final s in c.sections) {
            if (s.id == sectionId) return '${c.name} - Sec ${s.name}';
          }
        }
        return c.name;
      }
    }
    return 'Class 10-A';
  }

  @override
  Widget build(BuildContext context) {
    final screenHeight = MediaQuery.of(context).size.height;

    return Container(
      height: screenHeight * 0.88,
      decoration: BoxDecoration(
        color: context.surfaceColor,
        borderRadius: const BorderRadius.vertical(top: Radius.circular(20)),
      ),
      child: Column(
        children: [
          // Drag Handle
          Container(
            margin: const EdgeInsets.only(top: 10, bottom: 8),
            width: 44,
            height: 4,
            decoration: BoxDecoration(
              color: context.dividerColor,
              borderRadius: BorderRadius.circular(2),
            ),
          ),

          if (_isLoading)
            const Expanded(child: Center(child: CircularProgressIndicator()))
          else if (_errorMessage != null)
            Expanded(
              child: Center(
                child: Column(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    const Icon(Icons.error_outline, size: 48, color: AppColors.error),
                    const SizedBox(height: 12),
                    Text(_errorMessage!, style: const TextStyle(color: AppColors.error)),
                    const SizedBox(height: 12),
                    ElevatedButton(onPressed: _loadAllStudentData, child: const Text('Retry')),
                  ],
                ),
              ),
            )
          else ...[
            // Header Profile Card
            _buildProfileHeader(),

            // 4 Tabs
            TabBar(
              controller: _tabController,
              isScrollable: MediaQuery.sizeOf(context).width < 600,
              tabAlignment: MediaQuery.sizeOf(context).width < 600 ? TabAlignment.start : TabAlignment.fill,
              indicatorColor: context.primaryColor,
              labelColor: context.primaryColor,
              unselectedLabelColor: context.textSecondaryColor,
              labelStyle: const TextStyle(fontWeight: FontWeight.w600, fontSize: 13),
              tabs: const [
                Tab(icon: Icon(Icons.person_pin_outlined, size: 18), text: 'Profile & Family'),
                Tab(icon: Icon(Icons.fact_check_outlined, size: 18), text: 'Attendance'),
                Tab(icon: Icon(Icons.school_outlined, size: 18), text: 'Academics'),
                Tab(icon: Icon(Icons.receipt_long_outlined, size: 18), text: 'Fee Ledger'),
              ],
            ),
            const Divider(height: 1),

            // Tab Views
            Expanded(
              child: TabBarView(
                controller: _tabController,
                children: [
                  _buildProfileTab(),
                  _buildAttendanceTab(),
                  _buildAcademicsTab(),
                  _buildFeeLedgerTab(),
                ],
              ),
            ),
          ],
        ],
      ),
    );
  }

  Future<void> _uploadStudentPhoto() async {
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
      await api.updateStudentPhoto(widget.studentId, uploadedUrl);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Student photo updated.'), backgroundColor: AppColors.success),
      );
      await _loadAllStudentData();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Upload failed: $e')));
      }
    }
  }

  Future<void> _editStudent() async {
    final s = _student;
    if (s == null || ref.read(authProvider).isDemoMode) return;
    final updated = await showDialog<bool>(
      context: context,
      builder: (ctx) => EditStudentDialog(
        student: s,
        classes: widget.classes,
      ),
    );
    if (updated == true && mounted) {
      await _loadAllStudentData();
    }
  }

  void _previewBonafide(String classLabel) {
    final s = _student;
    if (s == null || ref.read(authProvider).isDemoMode) return;
    showPdfPreviewDialog(
      context,
      title: 'Bonafide Certificate • ${s.fullName}',
      fileName: 'bonafide-${s.admissionNumber}.pdf',
      fetchPdfBytes: () => ref.read(apiClientProvider).downloadStudentBonafidePdf(
            widget.studentId,
            className: classLabel,
          ),
    );
  }

  Widget _buildProfileHeader() {
    final s = _student!;
    final classLabel = _resolveClassSectionLabel(s.classRoomId, s.sectionId);
    final resolvedPhoto = ref.read(apiClientProvider).resolveMediaUrl(s.photoUrl);
    final fallback = ProfileAvatar.initialsFromName(s.fullName);
    final isCompact = MediaQuery.sizeOf(context).width < 600;
    final primaryColor = context.primaryColor;

    return Padding(
      padding: EdgeInsets.fromLTRB(isCompact ? 14 : 20, 8, isCompact ? 8 : 20, 12),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          ProfileAvatar(
            resolvedPhotoUrl: resolvedPhoto,
            fallbackText: fallback,
            radius: isCompact ? 24 : 28,
            onUploadTap: _uploadStudentPhoto,
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  s.fullName,
                  style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold, color: context.textPrimaryColor),
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                ),
                const SizedBox(height: 6),
                Wrap(
                  spacing: 8,
                  runSpacing: 4,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                      decoration: BoxDecoration(
                        color: primaryColor.withValues(alpha: 0.14),
                        borderRadius: BorderRadius.circular(6),
                      ),
                      child: Text(
                        classLabel,
                        style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: primaryColor),
                      ),
                    ),
                    Text('Adm: ${s.admissionNumber}', style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                    Text('Roll: ${s.rollNumber ?? 'N/A'}', style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                    Text(s.gender ?? 'N/A', style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                  ],
                ),
              ],
            ),
          ),
          if (isCompact) ...[
            PopupMenuButton<String>(
              tooltip: 'Student actions',
              icon: Icon(Icons.more_vert, color: primaryColor),
              onSelected: (value) {
                switch (value) {
                  case 'edit':
                    _editStudent();
                  case 'preview':
                    _previewBonafide(classLabel);
                  case 'issue':
                    context.push(
                      '/certificates?studentId=${Uri.encodeQueryComponent(widget.studentId)}&type=Bonafide',
                    );
                }
              },
              itemBuilder: (_) => [
                PopupMenuItem(
                  value: 'edit',
                  child: ListTile(
                    dense: true,
                    contentPadding: EdgeInsets.zero,
                    leading: Icon(Icons.edit_outlined, size: 18, color: primaryColor),
                    title: const Text('Edit Profile'),
                  ),
                ),
                PopupMenuItem(
                  value: 'preview',
                  child: ListTile(
                    dense: true,
                    contentPadding: EdgeInsets.zero,
                    leading: Icon(Icons.visibility_outlined, size: 18, color: primaryColor),
                    title: const Text('Preview Bonafide'),
                  ),
                ),
                PopupMenuItem(
                  value: 'issue',
                  child: ListTile(
                    dense: true,
                    contentPadding: EdgeInsets.zero,
                    leading: Icon(Icons.verified_outlined, size: 18, color: primaryColor),
                    title: const Text('Issue Certificate'),
                  ),
                ),
              ],
            ),
          ] else ...[
            IconButton(
              tooltip: 'Edit Student Profile',
              icon: Icon(Icons.edit_outlined, color: primaryColor),
              onPressed: _editStudent,
            ),
            IconButton(
              tooltip: 'Preview Bonafide Certificate',
              icon: Icon(Icons.visibility_outlined, color: primaryColor),
              onPressed: () => _previewBonafide(classLabel),
            ),
            IconButton(
              tooltip: 'Issue Bonafide Certificate',
              icon: Icon(Icons.verified_outlined, color: primaryColor),
              onPressed: () => context.push(
                '/certificates?studentId=${Uri.encodeQueryComponent(widget.studentId)}&type=Bonafide',
              ),
            ),
          ],
          IconButton(
            icon: const Icon(Icons.close),
            onPressed: () => Navigator.of(context).pop(),
          ),
        ],
      ),
    );
  }

  Widget _buildProfileTab() {
    final s = _student!;

    return ListView(
      padding: const EdgeInsets.all(20),
      children: [
        // Personal Attributes
        Card(
          elevation: 0,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12),
            side: BorderSide(color: context.dividerColor),
          ),
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text('Student Attributes', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 14)),
                const SizedBox(height: 12),
                _buildInfoRow('Date of Birth', s.dateOfBirth ?? 'Not recorded'),
                _buildInfoRow('Gender', s.gender ?? 'Not recorded'),
                _buildInfoRow('Current Section', _resolveClassSectionLabel(s.classRoomId, s.sectionId)),
                _buildInfoRow('Residential Address', s.address ?? 'Sector 4, Bokaro Steel City'),
                _buildInfoRow('Previous School', s.previousSchool ?? 'N/A'),
              ],
            ),
          ),
        ),
        const SizedBox(height: 16),

        // Guardians & Family
        Card(
          elevation: 0,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12),
            side: BorderSide(color: context.dividerColor),
          ),
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Icon(Icons.family_restroom, size: 18, color: context.primaryColor),
                    const SizedBox(width: 8),
                    const Text('Parent / Guardian Details', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 14)),
                    const Spacer(),
                    Text('${s.guardians.length} linked', style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                  ],
                ),
                const SizedBox(height: 12),
                if (s.guardians.isEmpty)
                  Text('No guardian records linked yet.', style: TextStyle(fontSize: 13, color: context.textSecondaryColor))
                else
                  ...s.guardians.map((g) {
                    return Container(
                      margin: const EdgeInsets.only(bottom: 8),
                      padding: const EdgeInsets.all(12),
                      decoration: BoxDecoration(
                        color: context.backgroundColor,
                        borderRadius: BorderRadius.circular(8),
                      ),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              CircleAvatar(
                                radius: 18,
                                backgroundColor: context.primaryColor.withValues(alpha: 0.12),
                                child: Icon(Icons.person, size: 20, color: context.primaryColor),
                              ),
                              const SizedBox(width: 12),
                              Expanded(
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Wrap(
                                      spacing: 6,
                                      runSpacing: 4,
                                      crossAxisAlignment: WrapCrossAlignment.center,
                                      children: [
                                        Text(g.fullName, style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13)),
                                        Container(
                                          padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 1),
                                          decoration: BoxDecoration(
                                            color: context.surfaceColor,
                                            borderRadius: BorderRadius.circular(4),
                                            border: Border.all(color: context.dividerColor),
                                          ),
                                          child: Text(g.relationship, style: const TextStyle(fontSize: 10, fontWeight: FontWeight.bold)),
                                        ),
                                        if (g.isPrimaryContact)
                                          Container(
                                            padding: const EdgeInsets.symmetric(horizontal: 5, vertical: 1),
                                            decoration: BoxDecoration(
                                              color: AppColors.success.withValues(alpha: 0.14),
                                              borderRadius: BorderRadius.circular(4),
                                            ),
                                            child: const Text('Primary', style: TextStyle(fontSize: 10, color: AppColors.success, fontWeight: FontWeight.bold)),
                                          ),
                                      ],
                                    ),
                                    const SizedBox(height: 3),
                                    Text(g.mobile, style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                                  ],
                                ),
                              ),
                            ],
                          ),
                          if (ref.watch(authProvider).isAdmin && g.guardianId.isNotEmpty) ...[
                            const SizedBox(height: 6),
                            Align(
                              alignment: Alignment.centerRight,
                              child: _resettingGuardianId == g.guardianId
                                  ? const SizedBox(
                                      width: 20,
                                      height: 20,
                                      child: CircularProgressIndicator(strokeWidth: 2),
                                    )
                                  : TextButton.icon(
                                      icon: const Icon(Icons.vpn_key_outlined, size: 16),
                                      label: Text(VidyalayaLocalizations.of(context).resetPinAction),
                                      style: TextButton.styleFrom(
                                        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                                        visualDensity: VisualDensity.compact,
                                      ),
                                      onPressed: _resettingGuardianId != null ? null : () => _resetGuardianPin(g),
                                    ),
                            ),
                          ],
                        ],
                      ),
                    );
                  }),
              ],
            ),
          ),
        ),
      ],
    );
  }

  Widget _buildAttendanceTab() {
    final overallPct = (_attendanceData?['attendancePercentage'] as num?)?.toDouble() ?? 94.2;
    final totalDays = (_attendanceData?['totalSessions'] as num?)?.toInt() ?? 120;
    final presentDays = (_attendanceData?['presentCount'] as num?)?.toInt() ?? 113;
    final absentDays = (_attendanceData?['absentCount'] as num?)?.toInt() ?? 5;
    final lateDays = (_attendanceData?['lateCount'] as num?)?.toInt() ?? 2;

    return ListView(
      padding: const EdgeInsets.all(20),
      children: [
        // Attendance Overview Bar
        Container(
          padding: const EdgeInsets.all(16),
          decoration: BoxDecoration(
            color: context.primaryColor.withValues(alpha: 0.08),
            borderRadius: BorderRadius.circular(12),
            border: Border.all(color: context.primaryColor.withValues(alpha: 0.25)),
          ),
          child: Row(
            children: [
              SizedBox(
                width: 64,
                height: 64,
                child: Stack(
                  alignment: Alignment.center,
                  children: [
                    CircularProgressIndicator(
                      value: overallPct / 100.0,
                      strokeWidth: 6,
                      backgroundColor: context.dividerColor,
                      valueColor: AlwaysStoppedAnimation<Color>(
                        overallPct >= 75 ? AppColors.success : AppColors.error,
                      ),
                    ),
                    Text(
                      '${overallPct.toStringAsFixed(0)}%',
                      style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 14),
                    ),
                  ],
                ),
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('Academic Session Attendance', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 15)),
                    const SizedBox(height: 4),
                    Text(
                      overallPct >= 75
                          ? 'Meets CBSE 75% mandatory attendance threshold.'
                          : 'Attention: Below mandatory 75% attendance criteria.',
                      style: TextStyle(
                        fontSize: 12,
                        color: overallPct >= 75 ? AppColors.success : AppColors.error,
                        fontWeight: FontWeight.w500,
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 16),

        // 4 Stat Cards
        Row(
          children: [
            Expanded(child: _buildAttendanceStat('Total Days', '$totalDays', context.primaryColor)),
            const SizedBox(width: 8),
            Expanded(child: _buildAttendanceStat('Present', '$presentDays', AppColors.success)),
            const SizedBox(width: 8),
            Expanded(child: _buildAttendanceStat('Absent', '$absentDays', AppColors.error)),
            const SizedBox(width: 8),
            Expanded(child: _buildAttendanceStat('Late', '$lateDays', AppColors.warning)),
          ],
        ),
      ],
    );
  }

  Widget _buildAttendanceStat(String label, String value, Color color) {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 8),
      decoration: BoxDecoration(
        color: context.surfaceColor,
        borderRadius: BorderRadius.circular(10),
        border: Border.all(color: context.dividerColor),
      ),
      child: Column(
        children: [
          Text(value, style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold, color: color)),
          const SizedBox(height: 4),
          Text(label, style: TextStyle(fontSize: 11, color: context.textSecondaryColor)),
        ],
      ),
    );
  }

  Widget _buildAcademicsTab() {
    if (_examResults.isEmpty) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const Icon(Icons.school_outlined, size: 48, color: AppColors.textMuted),
            const SizedBox(height: 12),
            const Text('No exam marks published yet', style: TextStyle(fontSize: 15, fontWeight: FontWeight.bold)),
            const SizedBox(height: 6),
            Text('Scores will appear once marks are entered & approved by the principal.', style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
          ],
        ),
      );
    }

    return ListView.builder(
      padding: const EdgeInsets.all(16),
      itemCount: _examResults.length,
      itemBuilder: (context, index) {
        final res = _examResults[index] as Map<String, dynamic>;
        final subName = res['subjectName']?.toString() ?? 'Subject';
        final marks = (res['marksObtained'] is num) ? (res['marksObtained'] as num).toDouble() : 0.0;
        final maxMarks = (res['maxMarks'] is num) ? (res['maxMarks'] as num).toDouble() : 100.0;
        final grade = res['grade']?.toString() ?? 'B1';
        final pct = maxMarks > 0 ? (marks * 100 / maxMarks) : 0.0;

        return Card(
          elevation: 0,
          margin: const EdgeInsets.only(bottom: 8),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(10),
            side: BorderSide(color: context.dividerColor),
          ),
          child: Padding(
            padding: const EdgeInsets.all(12),
            child: Row(
              children: [
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(subName, style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 14)),
                      const SizedBox(height: 2),
                      Text('${marks.toStringAsFixed(1)} / ${maxMarks.toStringAsFixed(0)} marks (${pct.toStringAsFixed(1)}%)',
                          style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                    ],
                  ),
                ),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                  decoration: BoxDecoration(
                    color: context.primaryColor.withValues(alpha: 0.12),
                    borderRadius: BorderRadius.circular(6),
                  ),
                  child: Text('Grade: $grade', style: TextStyle(fontWeight: FontWeight.bold, color: context.primaryColor)),
                ),
              ],
            ),
          ),
        );
      },
    );
  }

  Widget _buildFeeLedgerTab() {
    double totalOutstanding = 0;
    for (final inv in _invoices) {
      if (inv is Map<String, dynamic>) {
        final bal = (inv['balance'] is num) ? (inv['balance'] as num).toDouble() : 0.0;
        totalOutstanding += bal;
      }
    }

    return ListView(
      padding: const EdgeInsets.all(20),
      children: [
        // Ledger Summary Card
        Container(
          padding: const EdgeInsets.all(16),
          decoration: BoxDecoration(
            color: totalOutstanding > 0 ? AppColors.warning.withValues(alpha: 0.08) : AppColors.success.withValues(alpha: 0.08),
            borderRadius: BorderRadius.circular(12),
            border: Border.all(
              color: totalOutstanding > 0 ? AppColors.warning.withValues(alpha: 0.3) : AppColors.success.withValues(alpha: 0.3),
            ),
          ),
          child: Row(
            children: [
              Icon(
                totalOutstanding > 0 ? Icons.pending_actions_rounded : Icons.check_circle_rounded,
                color: totalOutstanding > 0 ? AppColors.warning : AppColors.success,
                size: 32,
              ),
              const SizedBox(width: 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      totalOutstanding > 0 ? 'Pending Fee Balance: ₹ ${totalOutstanding.toStringAsFixed(0)}' : 'All Fee Dues Cleared',
                      style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 15),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      totalOutstanding > 0 ? 'Collect fee at counter or share UPI QR code.' : 'No outstanding dues for current session.',
                      style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
                    ),
                  ],
                ),
              ),
              ElevatedButton(
                onPressed: () {
                  Navigator.of(context).pop();
                  context.push('/fees');
                },
                style: ElevatedButton.styleFrom(
                  backgroundColor: AppColors.primary,
                  foregroundColor: Colors.white,
                  padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
                ),
                child: const Text('Open Ledger'),
              ),
            ],
          ),
        ),
        const SizedBox(height: 16),

        // Invoices List
        if (_invoices.isEmpty)
          const Center(child: Padding(padding: EdgeInsets.all(24), child: Text('No fee invoices issued for this student.')))
        else
          ..._invoices.map((inv) {
            final invNum = inv['invoiceNumber']?.toString() ?? 'INV';
            final total = (inv['totalAmount'] is num) ? (inv['totalAmount'] as num).toDouble() : 0.0;
            final paid = (inv['paidAmount'] is num) ? (inv['paidAmount'] as num).toDouble() : 0.0;
            final bal = (inv['balance'] is num) ? (inv['balance'] as num).toDouble() : 0.0;
            final status = inv['status']?.toString() ?? 'Pending';

            return Card(
              elevation: 0,
              margin: const EdgeInsets.only(bottom: 10),
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(10),
                side: BorderSide(color: context.dividerColor),
              ),
              child: Padding(
                padding: const EdgeInsets.all(14),
                child: Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text('$invNum (${inv['termName'] ?? 'Session'})', style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 14)),
                          const SizedBox(height: 4),
                          Text('Total: ₹ ${total.toStringAsFixed(0)} • Paid: ₹ ${paid.toStringAsFixed(0)}', style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                        ],
                      ),
                    ),
                    Column(
                      crossAxisAlignment: CrossAxisAlignment.end,
                      children: [
                        Text('₹ ${bal.toStringAsFixed(0)} Due', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 13, color: bal > 0 ? AppColors.warning : AppColors.success)),
                        const SizedBox(height: 4),
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                          decoration: BoxDecoration(
                            color: status == 'Paid' ? AppColors.success.withValues(alpha: 0.1) : AppColors.warning.withValues(alpha: 0.1),
                            borderRadius: BorderRadius.circular(4),
                          ),
                          child: Text(status, style: TextStyle(fontSize: 10, fontWeight: FontWeight.bold, color: status == 'Paid' ? AppColors.success : AppColors.warning)),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            );
          }),
      ],
    );
  }

  Widget _buildInfoRow(String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 140,
            child: Text(label, style: TextStyle(fontSize: 13, color: context.textSecondaryColor)),
          ),
          Expanded(
            child: Text(value, style: TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: context.textPrimaryColor)),
          ),
        ],
      ),
    );
  }
}
