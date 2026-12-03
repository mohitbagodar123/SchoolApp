import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/widgets/profile_avatar.dart';
import '../../master_data/models/class_item.dart';
import '../../parent_portal/presentation/widgets/parent_child_selector.dart';

class AttendanceHistoryRecord {
  final DateTime date;
  final String status;
  final String? remarks;

  const AttendanceHistoryRecord({
    required this.date,
    required this.status,
    this.remarks,
  });
}

class AttendanceHistoryScreen extends ConsumerStatefulWidget {
  final String? studentId;
  final String studentName;
  final String admissionNumber;
  final int rollNumber;
  final String className;
  final String sectionName;

  const AttendanceHistoryScreen({
    super.key,
    this.studentId,
    this.studentName = 'Aarav Sharma',
    this.admissionNumber = '2026/001',
    this.rollNumber = 1,
    this.className = 'Class 10',
    this.sectionName = 'Section A',
  });

  @override
  ConsumerState<AttendanceHistoryScreen> createState() => _AttendanceHistoryScreenState();
}

class _AttendanceHistoryScreenState extends ConsumerState<AttendanceHistoryScreen> {
  bool _loading = true;
  bool _loadingAttendance = false;

  List<ClassRoomItem> _classes = [];
  String? _selectedClassId;
  String? _selectedSectionId;
  List<Map<String, dynamic>> _students = [];
  Map<String, dynamic>? _selectedStudent;
  List<Map<String, dynamic>> _parentChildren = [];

  List<AttendanceHistoryRecord> _history = [];
  int _totalDays = 0;
  int _presentDays = 0;
  int _absentDays = 0;
  int _lateDays = 0;
  double _percentage = 100.0;

  @override
  void initState() {
    super.initState();
    _loadInitial();
  }

  Future<void> _loadInitial() async {
    final auth = ref.read(authProvider);
    if (auth.isDemoMode) {
      if (auth.isParent) {
        final children = await ref.read(linkedChildrenProvider.future);
        _parentChildren = children;
      }
      _loadDemoHistory();
      return;
    }

    setState(() => _loading = true);
    try {
      final api = ref.read(apiClientProvider);

      if (auth.isParent) {
        final children = await ref.read(linkedChildrenProvider.future);
        _parentChildren = children;
        if (children.isNotEmpty) {
          final active = resolveSelectedChild(children, ref.read(selectedChildIdProvider))!;
          final activeId = childIdOf(active);
          if (ref.read(selectedChildIdProvider) != activeId) {
            ref.read(selectedChildIdProvider.notifier).state = activeId;
          }
          _selectedStudent = active;
          await _loadStudentAttendance(activeId);
        }
        if (mounted) setState(() => _loading = false);
        return;
      }

      // Staff / Principal / Admin: load classes & students
      final classesRaw = await api.getAcademicClasses();
      _classes = classesRaw
          .whereType<Map<String, dynamic>>()
          .map(ClassRoomItem.fromJson)
          .toList();

      await _loadStudentsForSelection(initialStudentId: widget.studentId);
      if (mounted) setState(() => _loading = false);
    } catch (_) {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _loadStudentsForSelection({String? initialStudentId}) async {
    final api = ref.read(apiClientProvider);
    final raw = await api.searchStudents(
      classId: _selectedClassId,
      sectionId: _selectedSectionId,
    );
    final list = raw.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();

    Map<String, dynamic>? picked;
    if (initialStudentId != null && initialStudentId.isNotEmpty) {
      picked = list.where((s) => (s['id'] ?? s['studentId']).toString() == initialStudentId).firstOrNull;
    }
    picked ??= list.isNotEmpty ? list.first : null;

    if (!mounted) return;
    setState(() {
      _students = list;
      _selectedStudent = picked;
    });

    if (picked != null) {
      await _loadStudentAttendance((picked['id'] ?? picked['studentId']).toString());
    } else {
      setState(() {
        _history = [];
        _totalDays = 0;
        _presentDays = 0;
        _absentDays = 0;
        _lateDays = 0;
        _percentage = 100.0;
      });
    }
  }

  Future<void> _loadStudentAttendance(String studentId) async {
    setState(() => _loadingAttendance = true);
    try {
      final api = ref.read(apiClientProvider);
      final data = await api.getStudentAttendance(studentId);
      final rawHistory = (data['recentHistory'] as List<dynamic>? ?? []);
      final parsedHistory = rawHistory.whereType<Map>().map((e) {
        final dt = DateTime.tryParse((e['date'] ?? '').toString()) ?? DateTime.now();
        return AttendanceHistoryRecord(
          date: dt,
          status: (e['status'] ?? 'Present').toString(),
          remarks: e['remarks']?.toString(),
        );
      }).toList();

      if (!mounted) return;
      setState(() {
        _totalDays = (data['totalSessions'] as num?)?.toInt() ?? 0;
        _presentDays = (data['presentCount'] as num?)?.toInt() ?? 0;
        _absentDays = (data['absentCount'] as num?)?.toInt() ?? 0;
        _lateDays = (data['lateCount'] as num?)?.toInt() ?? 0;
        _percentage = (data['attendancePercentage'] as num?)?.toDouble() ?? 100.0;
        _history = parsedHistory;
        _loadingAttendance = false;
      });
    } catch (_) {
      if (mounted) setState(() => _loadingAttendance = false);
    }
  }

  void _loadDemoHistory() {
    setState(() {
      _loading = false;
      _totalDays = 180;
      _presentDays = 166;
      _absentDays = 10;
      _lateDays = 4;
      _percentage = (166 / 180) * 100.0;
      _history = [
        AttendanceHistoryRecord(date: DateTime.now(), status: 'Present'),
        AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 1)), status: 'Present'),
        AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 2)), status: 'Late', remarks: 'School Bus Route 4 delay'),
        AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 3)), status: 'Absent', remarks: 'Viral fever - Parent notified'),
        AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 4)), status: 'Present'),
        AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 7)), status: 'Present'),
        AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 8)), status: 'HalfDay', remarks: 'Dental appointment at 12:30 PM'),
        AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 9)), status: 'Present'),
        AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 10)), status: 'Present'),
        AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 11)), status: 'Present'),
      ];
    });
  }

  String _resolveClassName(Map<String, dynamic>? s) {
    if (s == null) return widget.className;
    final direct = s['className']?.toString();
    if (direct != null && direct.isNotEmpty) return direct;
    final classId = (s['currentClassRoomId'] ?? s['classRoomId'] ?? '').toString();
    final match = _classes.where((c) => c.id == classId).firstOrNull;
    return match?.name ?? widget.className;
  }

  String _resolveSectionName(Map<String, dynamic>? s) {
    if (s == null) return widget.sectionName;
    final direct = s['sectionName']?.toString();
    if (direct != null && direct.isNotEmpty) return 'Section $direct';
    final classId = (s['currentClassRoomId'] ?? s['classRoomId'] ?? '').toString();
    final secId = (s['currentSectionId'] ?? s['sectionId'] ?? '').toString();
    final cls = _classes.where((c) => c.id == classId).firstOrNull;
    final sec = cls?.sections.where((x) => x.id == secId).firstOrNull;
    return sec != null ? 'Section ${sec.name}' : widget.sectionName;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final auth = ref.watch(authProvider);
    final s = _selectedStudent;

    final studentName = s != null
        ? (s['fullName'] ?? '${s['firstName'] ?? ''} ${s['lastName'] ?? ''}').toString().trim()
        : widget.studentName;
    final admNo = (s?['admissionNumber'] ?? widget.admissionNumber).toString();
    final rollNo = (s?['rollNumber'] ?? widget.rollNumber).toString();
    final classLabel = _resolveClassName(s);
    final sectionLabel = _resolveSectionName(s);
    final gender = s?['gender']?.toString();
    final dob = s?['dateOfBirth']?.toString();
    final resolvedPhoto = ref.read(apiClientProvider).resolveMediaUrl(s?['photoUrl']?.toString());

    final selectedClass = _classes.where((c) => c.id == _selectedClassId).firstOrNull;
    final availableSections = selectedClass?.sections ?? const <SectionItem>[];

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(
          l10n.isHindi ? 'छात्र विवरण एवं उपस्थिति इतिहास' : 'Student Profile & Attendance History',
          style: AppTypography.titleMedium,
        ),
        actions: [
          IconButton(
            tooltip: 'Refresh',
            icon: const Icon(Icons.refresh),
            onPressed: _loadInitial,
          ),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : SingleChildScrollView(
              padding: const EdgeInsets.all(16),
              child: Center(
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 840),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      // Parent multi-child selector
                      if (auth.isParent && _parentChildren.length > 1)
                        ParentChildSelector(
                          children: _parentChildren,
                          selectedChildId: ref.watch(selectedChildIdProvider),
                          padding: const EdgeInsets.only(bottom: 12),
                          onSelect: (child) {
                            final id = childIdOf(child);
                            ref.read(selectedChildIdProvider.notifier).state = id;
                            setState(() => _selectedStudent = child);
                            if (!auth.isDemoMode) {
                              _loadStudentAttendance(id);
                            }
                          },
                        ),

                      // Staff / Principal Class, Section & Student Filter Bar
                      if (!auth.isParent && !auth.isDemoMode) ...[
                        Card(
                          elevation: 0,
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(14),
                            side: const BorderSide(color: AppColors.border),
                          ),
                          child: Padding(
                            padding: const EdgeInsets.all(12),
                            child: Wrap(
                              spacing: 12,
                              runSpacing: 12,
                              children: [
                                SizedBox(
                                  width: 170,
                                  child: DropdownButtonFormField<String?>(
                                    value: _selectedClassId,
                                    isExpanded: true,
                                    decoration: const InputDecoration(
                                      labelText: 'Class',
                                      isDense: true,
                                      border: OutlineInputBorder(),
                                    ),
                                    items: [
                                      const DropdownMenuItem<String?>(value: null, child: Text('All Classes')),
                                      ..._classes.map((c) => DropdownMenuItem<String?>(value: c.id, child: Text(c.name))),
                                    ],
                                    onChanged: (v) {
                                      setState(() {
                                        _selectedClassId = v;
                                        _selectedSectionId = null;
                                      });
                                      _loadStudentsForSelection();
                                    },
                                  ),
                                ),
                                SizedBox(
                                  width: 160,
                                  child: DropdownButtonFormField<String?>(
                                    value: availableSections.any((x) => x.id == _selectedSectionId) ? _selectedSectionId : null,
                                    isExpanded: true,
                                    decoration: const InputDecoration(
                                      labelText: 'Section',
                                      isDense: true,
                                      border: OutlineInputBorder(),
                                    ),
                                    items: [
                                      const DropdownMenuItem<String?>(value: null, child: Text('All Sections')),
                                      ...availableSections.map((sec) => DropdownMenuItem<String?>(
                                            value: sec.id,
                                            child: Text('Section ${sec.name}'),
                                          )),
                                    ],
                                    onChanged: (v) {
                                      setState(() => _selectedSectionId = v);
                                      _loadStudentsForSelection();
                                    },
                                  ),
                                ),
                                SizedBox(
                                  width: 280,
                                  child: DropdownButtonFormField<String>(
                                    value: _students.any((st) => (st['id'] ?? st['studentId']).toString() == (s?['id'] ?? s?['studentId'])?.toString())
                                        ? (s?['id'] ?? s?['studentId']).toString()
                                        : null,
                                    isExpanded: true,
                                    decoration: const InputDecoration(
                                      labelText: 'Student',
                                      isDense: true,
                                      border: OutlineInputBorder(),
                                    ),
                                    items: _students.map((st) {
                                      final id = (st['id'] ?? st['studentId']).toString();
                                      final fullName = (st['fullName'] ?? '${st['firstName'] ?? ''} ${st['lastName'] ?? ''}').toString().trim();
                                      final adm = (st['admissionNumber'] ?? '').toString();
                                      return DropdownMenuItem<String>(
                                        value: id,
                                        child: Text('$fullName ($adm)', overflow: TextOverflow.ellipsis),
                                      );
                                    }).toList(),
                                    onChanged: (v) {
                                      if (v == null) return;
                                      final match = _students.where((st) => (st['id'] ?? st['studentId']).toString() == v).firstOrNull;
                                      if (match != null) {
                                        setState(() => _selectedStudent = match);
                                        _loadStudentAttendance(v);
                                      }
                                    },
                                  ),
                                ),
                              ],
                            ),
                          ),
                        ),
                        const SizedBox(height: 16),
                      ],

                      if (_loadingAttendance)
                        const Padding(
                          padding: EdgeInsets.symmetric(vertical: 32),
                          child: Center(child: CircularProgressIndicator()),
                        )
                      else ...[
                        // 1. Student Identity Profile Card
                        Card(
                          elevation: 0,
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(16),
                            side: const BorderSide(color: AppColors.border),
                          ),
                          child: Padding(
                            padding: const EdgeInsets.all(20),
                            child: Row(
                              children: [
                                ProfileAvatar(
                                  resolvedPhotoUrl: resolvedPhoto,
                                  fallbackText: ProfileAvatar.initialsFromName(studentName),
                                  radius: 30,
                                ),
                                const SizedBox(width: 16),
                                Expanded(
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      Wrap(
                                        spacing: 8,
                                        runSpacing: 4,
                                        crossAxisAlignment: WrapCrossAlignment.center,
                                        children: [
                                          Text(studentName.isEmpty ? 'Student' : studentName, style: AppTypography.titleLarge),
                                          Container(
                                            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                                            decoration: BoxDecoration(
                                              color: AppColors.primary.withValues(alpha: 0.1),
                                              borderRadius: BorderRadius.circular(8),
                                            ),
                                            child: Text(
                                              'Roll #$rollNo',
                                              style: const TextStyle(fontSize: 12, fontWeight: FontWeight.bold, color: AppColors.primary),
                                            ),
                                          ),
                                        ],
                                      ),
                                      const SizedBox(height: 4),
                                      Text(
                                        '$classLabel • $sectionLabel • Adm No: $admNo',
                                        style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                                      ),
                                      if (dob != null || gender != null) ...[
                                        const SizedBox(height: 4),
                                        Text(
                                          [
                                            if (dob != null && dob.isNotEmpty) 'DOB: $dob',
                                            if (gender != null && gender.isNotEmpty) 'Gender: $gender',
                                          ].join(' • '),
                                          style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted, fontSize: 11),
                                        ),
                                      ],
                                    ],
                                  ),
                                ),
                              ],
                            ),
                          ),
                        ),
                        const SizedBox(height: 20),

                        // 2. Attendance Compliance & CBSE 75% Gauge
                        Card(
                          elevation: 0,
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(16),
                            side: const BorderSide(color: AppColors.border),
                          ),
                          child: Padding(
                            padding: const EdgeInsets.all(20),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Row(
                                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                                  children: [
                                    Column(
                                      crossAxisAlignment: CrossAxisAlignment.start,
                                      children: [
                                        const Text('Cumulative Attendance', style: AppTypography.titleSmall),
                                        const SizedBox(height: 4),
                                        Text(
                                          '$_presentDays present out of $_totalDays recorded sessions',
                                          style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                                        ),
                                      ],
                                    ),
                                    Text(
                                      '${_percentage.toStringAsFixed(1)}%',
                                      style: AppTypography.displayLarge.copyWith(
                                        fontSize: 26,
                                        color: _percentage >= 75.0 ? AppColors.success : AppColors.error,
                                      ),
                                    ),
                                  ],
                                ),
                                const SizedBox(height: 12),
                                ClipRRect(
                                  borderRadius: BorderRadius.circular(6),
                                  child: LinearProgressIndicator(
                                    value: (_percentage / 100.0).clamp(0.0, 1.0),
                                    minHeight: 8,
                                    backgroundColor: AppColors.border,
                                    valueColor: AlwaysStoppedAnimation<Color>(
                                      _percentage >= 75.0 ? AppColors.success : AppColors.error,
                                    ),
                                  ),
                                ),
                                const SizedBox(height: 12),
                                Container(
                                  padding: const EdgeInsets.all(12),
                                  decoration: BoxDecoration(
                                    color: (_percentage >= 75.0 ? AppColors.success : AppColors.error).withValues(alpha: 0.08),
                                    borderRadius: BorderRadius.circular(12),
                                    border: Border.all(
                                      color: (_percentage >= 75.0 ? AppColors.success : AppColors.error).withValues(alpha: 0.3),
                                    ),
                                  ),
                                  child: Row(
                                    children: [
                                      Icon(
                                        _percentage >= 75.0 ? Icons.check_circle : Icons.warning_amber_rounded,
                                        color: _percentage >= 75.0 ? AppColors.success : AppColors.error,
                                        size: 20,
                                      ),
                                      const SizedBox(width: 8),
                                      Expanded(
                                        child: Text(
                                          _percentage >= 75.0
                                              ? 'Eligible: Attendance satisfies the mandatory CBSE 75% requirement.'
                                              : 'Warning: Attendance is below the mandatory CBSE 75% threshold.',
                                          style: AppTypography.bodySmall.copyWith(
                                            color: _percentage >= 75.0 ? AppColors.success : AppColors.error,
                                            fontWeight: FontWeight.bold,
                                          ),
                                        ),
                                      ),
                                    ],
                                  ),
                                ),
                                const SizedBox(height: 16),
                                Row(
                                  children: [
                                    Expanded(child: _MetricItem(label: 'Total Sessions', value: '$_totalDays', color: AppColors.primary)),
                                    Expanded(child: _MetricItem(label: 'Present', value: '$_presentDays', color: AppColors.success)),
                                    Expanded(child: _MetricItem(label: 'Absent', value: '$_absentDays', color: AppColors.error)),
                                    Expanded(child: _MetricItem(label: 'Late', value: '$_lateDays', color: AppColors.warning)),
                                  ],
                                ),
                              ],
                            ),
                          ),
                        ),
                        const SizedBox(height: 24),

                        // 3. Past Daily Attendance Log
                        Text(
                          l10n.isHindi ? 'दैनिक उपस्थिति इतिहास' : 'Daily Attendance Log',
                          style: AppTypography.titleMedium,
                        ),
                        const SizedBox(height: 12),
                        if (_history.isEmpty)
                          Card(
                            elevation: 0,
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(12),
                              side: const BorderSide(color: AppColors.border),
                            ),
                            child: const Padding(
                              padding: EdgeInsets.all(24),
                              child: Center(
                                child: Text(
                                  'No attendance sessions recorded for this student yet.',
                                  style: TextStyle(color: AppColors.textSecondary),
                                ),
                              ),
                            ),
                          )
                        else
                          ListView.separated(
                            shrinkWrap: true,
                            physics: const NeverScrollableScrollPhysics(),
                            itemCount: _history.length,
                            separatorBuilder: (_, __) => const SizedBox(height: 8),
                            itemBuilder: (context, index) {
                              final item = _history[index];
                              final isPresent = item.status == 'Present';
                              final isAbsent = item.status == 'Absent';
                              final isLate = item.status == 'Late';

                              final color = isPresent
                                  ? AppColors.success
                                  : (isAbsent ? AppColors.error : (isLate ? AppColors.warning : Colors.blue));

                              return Card(
                                elevation: 0,
                                shape: RoundedRectangleBorder(
                                  borderRadius: BorderRadius.circular(12),
                                  side: const BorderSide(color: AppColors.border),
                                ),
                                child: ListTile(
                                  leading: CircleAvatar(
                                    radius: 18,
                                    backgroundColor: color.withValues(alpha: 0.12),
                                    child: Icon(
                                      isPresent
                                          ? Icons.check
                                          : (isAbsent ? Icons.close : (isLate ? Icons.access_time : Icons.timelapse)),
                                      color: color,
                                      size: 18,
                                    ),
                                  ),
                                  title: Text(
                                    '${item.date.day.toString().padLeft(2, '0')}/${item.date.month.toString().padLeft(2, '0')}/${item.date.year}',
                                    style: AppTypography.titleSmall,
                                  ),
                                  subtitle: item.remarks != null && item.remarks!.isNotEmpty
                                      ? Text(item.remarks!, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary))
                                      : null,
                                  trailing: Container(
                                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                                    decoration: BoxDecoration(
                                      color: color.withValues(alpha: 0.1),
                                      borderRadius: BorderRadius.circular(12),
                                      border: Border.all(color: color.withValues(alpha: 0.5)),
                                    ),
                                    child: Text(
                                      item.status,
                                      style: AppTypography.labelLarge.copyWith(color: color, fontWeight: FontWeight.bold),
                                    ),
                                  ),
                                ),
                              );
                            },
                          ),
                      ],
                    ],
                  ),
                ),
              ),
            ),
    );
  }
}

class _MetricItem extends StatelessWidget {
  final String label;
  final String value;
  final Color color;

  const _MetricItem({
    required this.label,
    required this.value,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 8),
      child: Column(
        children: [
          Text(value, style: AppTypography.titleLarge.copyWith(color: color, fontWeight: FontWeight.bold)),
          const SizedBox(height: 2),
          Text(label, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary, fontSize: 11)),
        ],
      ),
    );
  }
}
