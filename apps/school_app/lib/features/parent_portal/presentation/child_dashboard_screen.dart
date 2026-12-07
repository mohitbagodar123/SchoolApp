import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import 'widgets/attendance_calendar_card.dart';
import 'widgets/child_timetable_card.dart';
import 'widgets/homework_streak_card.dart';
import 'widgets/subject_performance_card.dart';

class ChildProfile {
  final String id;
  final String sectionId;
  final String name;
  final String className;
  final String admissionNumber;
  final String rollNumber;
  final String todayStatus;
  final double attendancePercentage;
  final String latestExamGrade;
  final List<Map<String, dynamic>> attendanceHistory;
  final List<Map<String, dynamic>> subjectResults;
  final List<Map<String, dynamic>> todaySlots;
  final List<Map<String, dynamic>> substitutions;
  final List<Map<String, dynamic>> homeworkAssignments;

  const ChildProfile({
    required this.id,
    this.sectionId = '',
    required this.name,
    required this.className,
    required this.admissionNumber,
    required this.rollNumber,
    required this.todayStatus,
    required this.attendancePercentage,
    required this.latestExamGrade,
    this.attendanceHistory = const [],
    this.subjectResults = const [],
    this.todaySlots = const [],
    this.substitutions = const [],
    this.homeworkAssignments = const [],
  });
}

class ChildDashboardScreen extends ConsumerStatefulWidget {
  const ChildDashboardScreen({super.key});

  @override
  ConsumerState<ChildDashboardScreen> createState() => _ChildDashboardScreenState();
}

class _ChildDashboardScreenState extends ConsumerState<ChildDashboardScreen> {
  static const List<ChildProfile> _demoChildren = [
    ChildProfile(
      id: 'c-1',
      name: 'Aarav Sharma',
      className: 'Class 10 - Section A',
      admissionNumber: '2026/001',
      rollNumber: '01',
      todayStatus: 'Present',
      attendancePercentage: 94.2,
      latestExamGrade: 'A1 (92.4%)',
    ),
    ChildProfile(
      id: 'c-2',
      name: 'Ananya Sharma',
      className: 'Class 6 - Section B',
      admissionNumber: '2026/142',
      rollNumber: '14',
      todayStatus: 'Present',
      attendancePercentage: 96.0,
      latestExamGrade: 'A1 (95.0%)',
    ),
  ];

  List<ChildProfile> _children = [];
  List<Map<String, dynamic>> _notices = [];
  int _selectedChildIndex = 0;
  bool _loading = false;

  @override
  void initState() {
    super.initState();
    final auth = ref.read(authProvider);
    if (auth.isDemoMode) {
      _children = _demoChildren;
    } else {
      _loading = true;
      _loadLiveChildren();
    }
  }

  Future<void> _loadLiveChildren() async {
    final auth = ref.read(authProvider);
    if (auth.isDemoMode) return;

    setState(() => _loading = true);
    try {
      final api = ref.read(apiClientProvider);
      List<dynamic> rawChildren = [];

      if (auth.isParent) {
        rawChildren = await api.getLinkedChildren(auth.mobile ?? '');
      } else {
        rawChildren = await api.searchStudents();
      }

      final sectionLabelMap = <String, String>{};
      final classLabelMap = <String, String>{};
      try {
        final classesRaw = await api.getAcademicClasses();
        for (final c in classesRaw.whereType<Map>()) {
          final classId = (c['id'] ?? '').toString();
          final className = (c['name'] ?? '').toString();
          if (classId.isNotEmpty && className.isNotEmpty) {
            classLabelMap[classId] = className;
          }
          for (final s in (c['sections'] as List<dynamic>? ?? []).whereType<Map>()) {
            final secId = (s['id'] ?? '').toString();
            final secName = (s['name'] ?? '').toString();
            if (secId.isNotEmpty && className.isNotEmpty) {
              sectionLabelMap[secId] = secName.isNotEmpty ? '$className - Section $secName' : className;
            }
          }
        }
      } catch (_) {}

      final today = DateTime.now();
      final todayIso = '${today.year}-${today.month.toString().padLeft(2, '0')}-${today.day.toString().padLeft(2, '0')}';

      final profiles = <ChildProfile>[];
      for (final raw in rawChildren) {
        final m = raw as Map<String, dynamic>;
        final id = (m['studentId'] ?? m['id']).toString();
        final sectionId = (m['sectionId'] ?? '').toString();
        final classRoomId = (m['classRoomId'] ?? '').toString();
        final name = (m['fullName'] ?? '${m['firstName'] ?? ''} ${m['lastName'] ?? ''}').toString().trim();
        final adm = (m['admissionNumber'] ?? '-').toString();
        final roll = (m['rollNumber'] ?? '-').toString();
        final resolvedClassName = (m['className']?.toString().trim().isNotEmpty == true)
            ? m['className'].toString()
            : (sectionLabelMap[sectionId] ?? classLabelMap[classRoomId] ?? 'Enrolled Student');

        var attPct = 100.0;
        var todayStatus = 'Present';
        var attHistory = <Map<String, dynamic>>[];
        try {
          final att = await api.getStudentAttendance(id);
          attPct = (att['attendancePercentage'] as num?)?.toDouble() ?? 100.0;
          final history = (att['recentHistory'] as List<dynamic>?) ?? [];
          attHistory = history.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
          if (attHistory.isNotEmpty) {
            todayStatus = (attHistory.first['status'] ?? 'Present').toString();
          }
        } catch (_) {}

        var latestGrade = 'No results yet';
        try {
          final cards = await api.getReportCards(id);
          if (cards.isNotEmpty) {
            final first = cards.first as Map<String, dynamic>;
            final grade = first['overallGrade']?.toString() ?? '-';
            final pct = ((first['percentage'] as num?)?.toDouble() ?? 0).toStringAsFixed(1);
            latestGrade = '$grade ($pct%)';
          }
        } catch (_) {}

        var subjectResults = <Map<String, dynamic>>[];
        try {
          final rawRes = await api.getStudentResults(id);
          subjectResults = rawRes.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
        } catch (_) {}

        var todaySlots = <Map<String, dynamic>>[];
        var substitutions = <Map<String, dynamic>>[];
        var homework = <Map<String, dynamic>>[];
        if (sectionId.isNotEmpty) {
          try {
            final slotsRaw = await api.getSectionTimetable(sectionId);
            todaySlots = slotsRaw
                .whereType<Map>()
                .map((e) => Map<String, dynamic>.from(e))
                .where((s) => (s['dayOfWeek'] as num?)?.toInt() == today.weekday)
                .toList();
          } catch (_) {}
          try {
            final subsRaw = await api.getSubstitutions(date: todayIso, sectionId: sectionId);
            substitutions = subsRaw.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
          } catch (_) {}
          try {
            final hwRaw = await api.getHomework(sectionId: sectionId);
            homework = hwRaw.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
          } catch (_) {}
        }

        profiles.add(ChildProfile(
          id: id,
          sectionId: sectionId,
          name: name.isEmpty ? 'Student' : name,
          className: resolvedClassName,
          admissionNumber: adm,
          rollNumber: roll,
          todayStatus: todayStatus,
          attendancePercentage: attPct,
          latestExamGrade: latestGrade,
          attendanceHistory: attHistory,
          subjectResults: subjectResults,
          todaySlots: todaySlots,
          substitutions: substitutions,
          homeworkAssignments: homework,
        ));
      }

      List<Map<String, dynamic>> inbox = [];
      try {
        final rawInbox = await api.getInbox(pageSize: 3);
        inbox = rawInbox.cast<Map<String, dynamic>>().toList();
      } catch (_) {}

      if (!mounted) return;
      final savedId = ref.read(selectedChildIdProvider);
      final matchedIdx = savedId == null ? -1 : profiles.indexWhere((p) => p.id == savedId);
      setState(() {
        _children = profiles;
        _selectedChildIndex = matchedIdx >= 0 ? matchedIdx : 0;
        _notices = inbox;
        _loading = false;
      });
      if (profiles.isNotEmpty && matchedIdx < 0) {
        ref.read(selectedChildIdProvider.notifier).state = profiles.first.id;
      }
    } catch (_) {
      if (!mounted) return;
      setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    if (_loading && _children.isEmpty) {
      return const Center(child: CircularProgressIndicator());
    }
    if (_children.isEmpty) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(Icons.family_restroom_outlined, size: 56, color: AppColors.textMuted),
              const SizedBox(height: 12),
              Text(
                l10n.isHindi
                    ? 'आपके मोबाइल नंबर से कोई छात्र जुड़ा नहीं मिला।'
                    : 'No linked children found for your mobile number.',
                style: AppTypography.titleMedium,
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 12),
              FilledButton.tonalIcon(
                onPressed: _loadLiveChildren,
                icon: const Icon(Icons.refresh),
                label: Text(l10n.isHindi ? 'रीफ़्रेश' : 'Refresh'),
              ),
            ],
          ),
        ),
      );
    }

    final savedChildId = ref.watch(selectedChildIdProvider);
    final savedIdx = savedChildId == null ? -1 : _children.indexWhere((c) => c.id == savedChildId);
    final effectiveIndex = savedIdx >= 0 ? savedIdx : _selectedChildIndex.clamp(0, _children.length - 1);
    final activeChild = _children[effectiveIndex];
    final reportCardRoute =
        '/parent/report-card?name=${Uri.encodeComponent(activeChild.name)}&adm=${Uri.encodeComponent(activeChild.admissionNumber)}&roll=${Uri.encodeComponent(activeChild.rollNumber)}&className=${Uri.encodeComponent(activeChild.className)}';

    return SingleChildScrollView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      child: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 960),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Expanded(
                    child: Text(l10n.parentPortalTab, style: AppTypography.displayLarge),
                  ),
                  FilledButton.tonalIcon(
                    onPressed: _loading ? null : _loadLiveChildren,
                    icon: _loading
                        ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                        : const Icon(Icons.refresh, size: 18),
                    label: Text(l10n.isHindi ? 'रीफ़्रेश' : 'Refresh'),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.md),
            if (_children.length > 1) ...[
              SizedBox(
                height: 48,
                child: ListView.separated(
                  scrollDirection: Axis.horizontal,
                  itemCount: _children.length,
                  separatorBuilder: (_, __) => const SizedBox(width: 8),
                  itemBuilder: (context, index) {
                    final child = _children[index];
                    final isSelected = index == effectiveIndex;

                    return FilterChip(
                      selected: isSelected,
                      label: Text(child.name),
                      avatar: CircleAvatar(
                        backgroundColor: isSelected ? Colors.white : AppColors.primary.withValues(alpha: 0.1),
                        child: Text(
                          child.name[0],
                          style: TextStyle(
                            fontSize: 12,
                            color: isSelected ? AppColors.primary : AppColors.primaryDark,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ),
                      selectedColor: AppColors.primary,
                      labelStyle: TextStyle(
                        color: isSelected ? Colors.white : context.textPrimaryColor,
                        fontWeight: isSelected ? FontWeight.bold : FontWeight.normal,
                      ),
                      onSelected: (_) {
                        setState(() => _selectedChildIndex = index);
                        ref.read(selectedChildIdProvider.notifier).state = child.id;
                      },
                    );
                  },
                ),
              ),
              const SizedBox(height: 16),
            ],

            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: BorderSide(color: context.borderColor),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Row(
                  children: [
                    CircleAvatar(
                      radius: 30,
                      backgroundColor: AppColors.primary.withValues(alpha: 0.1),
                      child: Text(
                        activeChild.name[0],
                        style: AppTypography.headlineMedium.copyWith(color: AppColors.primary),
                      ),
                    ),
                    const SizedBox(width: 16),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(activeChild.name, style: AppTypography.titleLarge),
                          const SizedBox(height: 2),
                          Text(activeChild.className, style: AppTypography.bodySmall),
                          Text('Adm: ${activeChild.admissionNumber} • Roll: ${activeChild.rollNumber}',
                              style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted)),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),

            Container(
              padding: const EdgeInsets.all(16),
              decoration: BoxDecoration(
                color: activeChild.todayStatus == 'Absent'
                    ? AppColors.error.withValues(alpha: 0.08)
                    : AppColors.success.withValues(alpha: 0.08),
                borderRadius: BorderRadius.circular(16),
                border: Border.all(
                  color: activeChild.todayStatus == 'Absent'
                      ? AppColors.error.withValues(alpha: 0.3)
                      : AppColors.success.withValues(alpha: 0.3),
                ),
              ),
              child: Row(
                children: [
                  CircleAvatar(
                    backgroundColor: activeChild.todayStatus == 'Absent' ? AppColors.error : AppColors.success,
                    radius: 20,
                    child: Icon(
                      activeChild.todayStatus == 'Absent' ? Icons.close : Icons.check,
                      color: Colors.white,
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(l10n.todayStatus, style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
                        Text(
                          activeChild.todayStatus == 'Absent'
                              ? (l10n.isHindi ? 'अनुपस्थित (Absence Alert)' : 'Marked Absent')
                              : '${activeChild.todayStatus}',
                          style: AppTypography.titleMedium.copyWith(
                            color: activeChild.todayStatus == 'Absent' ? AppColors.error : AppColors.success,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ],
                    ),
                  ),
                  TextButton(
                    onPressed: () => context.push(
                      '/attendance/history?name=${Uri.encodeComponent(activeChild.name)}&adm=${Uri.encodeComponent(activeChild.admissionNumber)}&roll=${Uri.encodeComponent(activeChild.rollNumber)}',
                    ),
                    child: Text(l10n.isHindi ? 'कैलेंडर देखें' : 'View Log'),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 16),

            Row(
              children: [
                Expanded(
                  child: Card(
                    elevation: 0,
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(14),
                      side: BorderSide(color: context.borderColor),
                    ),
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Expanded(
                                child: Text(
                                  l10n.cumulativeAttendance,
                                  style: AppTypography.bodySmall,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                              const SizedBox(width: 4),
                              const Icon(Icons.verified, size: 18, color: AppColors.success),
                            ],
                          ),
                          const SizedBox(height: 8),
                          Text(
                            '${activeChild.attendancePercentage.toStringAsFixed(1)}%',
                            style: AppTypography.headlineMedium.copyWith(
                              color: activeChild.attendancePercentage >= 75 ? AppColors.success : AppColors.error,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                          Text(
                            l10n.isHindi ? '75% सीबीएसई मानदंड पूरा' : 'CBSE 75% attendance rule',
                            style: AppTypography.bodySmall.copyWith(fontSize: 11, color: context.textSecondaryColor),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Card(
                    elevation: 0,
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(14),
                      side: BorderSide(color: context.borderColor),
                    ),
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Text(l10n.reportCard, style: AppTypography.bodySmall),
                              const Icon(Icons.description_outlined, size: 18, color: AppColors.primary),
                            ],
                          ),
                          const SizedBox(height: 8),
                          Text(
                            activeChild.latestExamGrade,
                            style: AppTypography.headlineMedium.copyWith(
                              color: AppColors.primary,
                              fontWeight: FontWeight.bold,
                              fontSize: 18,
                            ),
                          ),
                          InkWell(
                            onTap: () => context.push(reportCardRoute),
                            child: Text(
                              l10n.isHindi ? 'प्रगति पत्र खोलें →' : 'View Report Card →',
                              style: AppTypography.bodySmall.copyWith(
                                fontSize: 11,
                                color: AppColors.primary,
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                          ),
                          const SizedBox(height: 4),
                          InkWell(
                            onTap: () => context.push('/admit-cards'),
                            child: Text(
                              l10n.isHindi ? 'प्रवेश पत्र (Hall Ticket) →' : 'Exam Admit Card →',
                              style: AppTypography.bodySmall.copyWith(
                                fontSize: 11,
                                color: context.textSecondaryColor,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 16),

            // Quick Actions: 2-Column Responsive Grid (no mobile cramping)
            LayoutBuilder(
              builder: (context, constraints) {
                final cardWidth = (constraints.maxWidth - 12) / 2;
                return Wrap(
                  spacing: 12,
                  runSpacing: 12,
                  children: [
                    SizedBox(
                      width: cardWidth,
                      child: _QuickActionCard(
                        icon: Icons.assessment_outlined,
                        iconColor: AppColors.primary,
                        title: l10n.isHindi ? 'रिपोर्ट कार्ड' : 'Report Card',
                        subtitle: l10n.isHindi ? 'परीक्षा परिणाम देखें' : 'View exam results',
                        onTap: () => context.push(reportCardRoute),
                      ),
                    ),
                    SizedBox(
                      width: cardWidth,
                      child: _QuickActionCard(
                        icon: Icons.badge_outlined,
                        iconColor: AppColors.secondary,
                        title: l10n.isHindi ? 'प्रवेश पत्र एवं आईडी' : 'Admit & ID Card',
                        subtitle: l10n.isHindi ? 'हॉल टिकट और डिजिटल आईडी' : 'Hall ticket & digital ID',
                        onTap: () => context.push('/admit-cards'),
                      ),
                    ),
                    SizedBox(
                      width: cardWidth,
                      child: _QuickActionCard(
                        icon: Icons.menu_book,
                        iconColor: AppColors.primary,
                        title: l10n.homeworkTitle,
                        subtitle: l10n.isHindi ? 'विषयवार दैनिक कार्य' : 'Daily assignments',
                        onTap: () => context.push('/homework'),
                      ),
                    ),
                    SizedBox(
                      width: cardWidth,
                      child: _QuickActionCard(
                        icon: Icons.currency_rupee,
                        iconColor: AppColors.success,
                        title: l10n.feesTitle,
                        subtitle: l10n.isHindi ? 'यूपीआई भुगतान एवं रसीद' : 'UPI pay & receipts',
                        onTap: () => context.push('/fees'),
                      ),
                    ),
                    SizedBox(
                      width: cardWidth,
                      child: _QuickActionCard(
                        icon: Icons.support_agent_outlined,
                        iconColor: AppColors.primary,
                        title: l10n.contactSchoolCta,
                        subtitle: l10n.contactSchoolSubtitle,
                        onTap: () => context.push('/concerns'),
                      ),
                    ),
                  ],
                );
              },
            ),
            const SizedBox(height: AppSpacing.lg),

            // Smart Parent Tracking Cards (Responsive 2-Col on Desktop, 1-Col on Mobile)
            LayoutBuilder(
              builder: (context, constraints) {
                final isTwoCol = constraints.maxWidth >= 720;
                final cardWidth = isTwoCol ? (constraints.maxWidth - AppSpacing.lg) / 2 : constraints.maxWidth;
                return Wrap(
                  spacing: AppSpacing.lg,
                  runSpacing: AppSpacing.lg,
                  children: [
                    SizedBox(
                      width: cardWidth,
                      child: SubjectPerformanceCard(
                        results: activeChild.subjectResults,
                        isHindi: l10n.isHindi,
                      ),
                    ),
                    SizedBox(
                      width: cardWidth,
                      child: AttendanceCalendarCard(
                        history: activeChild.attendanceHistory,
                        isHindi: l10n.isHindi,
                      ),
                    ),
                    SizedBox(
                      width: cardWidth,
                      child: ChildTimetableCard(
                        todaySlots: activeChild.todaySlots,
                        substitutions: activeChild.substitutions,
                        isHindi: l10n.isHindi,
                      ),
                    ),
                    SizedBox(
                      width: cardWidth,
                      child: HomeworkStreakCard(
                        assignments: activeChild.homeworkAssignments,
                        studentId: activeChild.id,
                        isHindi: l10n.isHindi,
                        onOpenHomework: () => context.push('/homework'),
                      ),
                    ),
                  ],
                );
              },
            ),
            const SizedBox(height: AppSpacing.lg),

            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Text(l10n.announcements, style: AppTypography.titleMedium),
                TextButton(
                  onPressed: () => context.push('/inbox'),
                  child: Text(l10n.isHindi ? 'सभी देखें' : 'View All'),
                ),
              ],
            ),
            const SizedBox(height: 8),

            if (_notices.isEmpty)
              Card(
                elevation: 0,
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(14),
                  side: BorderSide(color: context.borderColor),
                ),
                child: ListTile(
                  leading: CircleAvatar(
                    backgroundColor: AppColors.primary.withValues(alpha: 0.1),
                    child: const Icon(Icons.campaign, color: AppColors.primary),
                  ),
                  title: const Text('School Notice Board'),
                  subtitle: const Text('Tap to open your full notices and circulars inbox.'),
                  trailing: const Icon(Icons.arrow_forward_ios, size: 14),
                  onTap: () => context.push('/inbox'),
                ),
              )
            else
              ..._notices.map((n) => Card(
                    elevation: 0,
                    margin: const EdgeInsets.only(bottom: 8),
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(14),
                      side: BorderSide(color: context.borderColor),
                    ),
                    child: ListTile(
                      leading: CircleAvatar(
                        backgroundColor: AppColors.primary.withValues(alpha: 0.1),
                        child: const Icon(Icons.campaign, color: AppColors.primary),
                      ),
                      title: Text(n['title']?.toString() ?? 'Notice'),
                      subtitle: Text(n['body']?.toString() ?? '', maxLines: 2, overflow: TextOverflow.ellipsis),
                      trailing: const Icon(Icons.arrow_forward_ios, size: 14),
                      onTap: () => context.push('/inbox'),
                    ),
                  )),
          ],
        ),
        ),
      ),
    );
  }
}

class _QuickActionCard extends StatelessWidget {
  final IconData icon;
  final Color iconColor;
  final String title;
  final String subtitle;
  final VoidCallback onTap;

  const _QuickActionCard({
    required this.icon,
    required this.iconColor,
    required this.title,
    required this.subtitle,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: context.borderColor),
      ),
      child: InkWell(
        borderRadius: BorderRadius.circular(12),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 12),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Container(
                padding: const EdgeInsets.all(8),
                decoration: BoxDecoration(
                  color: iconColor.withValues(alpha: 0.12),
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Icon(icon, color: iconColor, size: 20),
              ),
              const SizedBox(height: 8),
              Text(
                title,
                style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.bold, fontSize: 13),
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
              ),
              const SizedBox(height: 2),
              Text(
                subtitle,
                style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted, fontSize: 11),
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
              ),
            ],
          ),
        ),
      ),
    );
  }
}
