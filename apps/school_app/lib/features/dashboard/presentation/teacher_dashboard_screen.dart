import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../core/state/app_providers.dart';

class TeacherDashboardScreen extends ConsumerStatefulWidget {
  const TeacherDashboardScreen({super.key});

  @override
  ConsumerState<TeacherDashboardScreen> createState() => _TeacherDashboardScreenState();
}

class _TeacherDashboardScreenState extends ConsumerState<TeacherDashboardScreen> {
  bool _loading = false;
  Map<String, dynamic>? _staffProfile;
  List<Map<String, dynamic>> _assignments = const [];
  List<Map<String, dynamic>> _todaySlots = const [];
  List<Map<String, dynamic>> _substitutions = const [];
  int _pendingLeavesCount = 0;

  @override
  void initState() {
    super.initState();
    _loadTeacherData();
  }

  Future<void> _loadTeacherData() async {
    final auth = ref.read(authProvider);
    if (auth.isDemoMode) {
      setState(() {
        _staffProfile = const {
          'firstName': 'Sunita',
          'lastName': 'Sharma',
          'designation': 'PGT Mathematics & Class Teacher (10-A)',
        };
        _assignments = const [
          {'sectionName': 'Class 10-A', 'subjectName': 'Mathematics'},
          {'sectionName': 'Class 10-B', 'subjectName': 'Mathematics'},
        ];
        _todaySlots = const [
          {'periodNumber': 1, 'subjectName': 'Mathematics', 'className': 'Class 10', 'sectionName': 'A', 'startTime': '08:30', 'endTime': '09:15', 'roomNumber': 'Room 101'},
          {'periodNumber': 3, 'subjectName': 'Mathematics', 'className': 'Class 10', 'sectionName': 'B', 'startTime': '10:15', 'endTime': '11:00', 'roomNumber': 'Room 102'},
        ];
        _substitutions = const [
          {'periodNumber': 2, 'subjectName': 'Science', 'reason': 'Medical Leave', 'isProxy': true},
        ];
        _pendingLeavesCount = 2;
      });
      return;
    }

    setState(() => _loading = true);
    try {
      final api = ref.read(apiClientProvider);
      final staffListRaw = await api.getStaffList().catchError((_) => <dynamic>[]);
      final staffList = staffListRaw.whereType<Map<String, dynamic>>().toList();

      Map<String, dynamic>? matched;
      final idLower = auth.identifier?.toLowerCase();
      if (idLower != null) {
        for (final s in staffList) {
          final email = (s['email'] ?? '').toString().toLowerCase();
          if (email == idLower) {
            matched = s;
            break;
          }
        }
      }

      final staffId = matched?['id']?.toString();
      final today = DateTime.now();
      final todayIso = '${today.year}-${today.month.toString().padLeft(2, '0')}-${today.day.toString().padLeft(2, '0')}';

      final assignmentsFuture = staffId != null
          ? api.getTeachingAssignments(staffId: staffId).catchError((_) => <dynamic>[])
          : Future.value(<dynamic>[]);
      final scheduleFuture = staffId != null
          ? api.getTeacherSchedule(staffId, dayOfWeek: today.weekday).catchError((_) => <dynamic>[])
          : Future.value(<dynamic>[]);
      final subsFuture = staffId != null
          ? api.getSubstitutions(date: todayIso, staffId: staffId).catchError((_) => <dynamic>[])
          : Future.value(<dynamic>[]);
      final leavesFuture = api.getLeaveRequests(status: 'Pending').catchError((_) => <dynamic>[]);

      final results = await Future.wait([assignmentsFuture, scheduleFuture, subsFuture, leavesFuture]);
      if (!mounted) return;

      setState(() {
        _staffProfile = matched;
        _assignments = results[0].whereType<Map<String, dynamic>>().toList();
        _todaySlots = results[1].whereType<Map<String, dynamic>>().toList();
        _substitutions = results[2].whereType<Map<String, dynamic>>().toList();
        _pendingLeavesCount = results[3].length;
        _loading = false;
      });
    } catch (_) {
      if (!mounted) return;
      setState(() => _loading = false);
    }
  }

  List<Map<String, dynamic>> _mergedSchedule() {
    final merged = <Map<String, dynamic>>[
      ..._todaySlots.map((s) => {...s, 'isProxy': false}),
      ..._substitutions.map((s) => {...s, 'isProxy': true}),
    ];
    merged.sort((a, b) => ((a['periodNumber'] as num?) ?? 0).compareTo((b['periodNumber'] as num?) ?? 0));
    return merged;
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    final teacherName = _staffProfile != null
        ? '${_staffProfile!['firstName'] ?? ''} ${_staffProfile!['lastName'] ?? ''}'.trim()
        : (auth.identifier ?? 'Teacher');
    final designation = _staffProfile?['designation']?.toString() ?? 'Faculty Member';
    final timeline = _mergedSchedule();

    return SingleChildScrollView(
      padding: const EdgeInsets.all(AppSpacing.xl),
      child: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 1200),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Wrap(
                spacing: AppSpacing.md,
                runSpacing: AppSpacing.sm,
                alignment: WrapAlignment.spaceBetween,
                crossAxisAlignment: WrapCrossAlignment.center,
                children: [
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('Welcome, $teacherName', style: AppTypography.displayLarge),
                      const SizedBox(height: 4),
                      Text(
                        '$designation • Teacher Workspace',
                        style: AppTypography.bodyMedium.copyWith(color: AppColors.textMuted),
                      ),
                    ],
                  ),
                  FilledButton.tonalIcon(
                    onPressed: _loading ? null : _loadTeacherData,
                    icon: _loading
                        ? const AppLoader.inline(size: 16)
                        : const Icon(Icons.refresh, size: 18),
                    label: const Text('Refresh'),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.xl),

              // Responsive 4-Column KPI Grid
              LayoutBuilder(
                builder: (context, constraints) {
                  final cols = constraints.maxWidth >= 960
                      ? 4
                      : (constraints.maxWidth >= 560 ? 2 : 1);
                  final cardWidth = (constraints.maxWidth - (cols - 1) * AppSpacing.lg) / cols;
                  return Wrap(
                    spacing: AppSpacing.lg,
                    runSpacing: AppSpacing.lg,
                    children: [
                      _TeacherStatCard(
                        width: cardWidth,
                        title: 'Assigned Classes',
                        value: '${_assignments.length}',
                        subtitle: 'Active section allocations',
                        icon: Icons.class_outlined,
                        color: AppColors.primary,
                        onTap: () => context.go('/attendance'),
                      ),
                      _TeacherStatCard(
                        width: cardWidth,
                        title: "Today's Periods",
                        value: '${_todaySlots.length}',
                        subtitle: 'Scheduled classes today',
                        icon: Icons.schedule,
                        color: AppColors.secondary,
                        onTap: () => context.go('/timetable'),
                      ),
                      _TeacherStatCard(
                        width: cardWidth,
                        title: 'Proxy Duties',
                        value: '${_substitutions.length}',
                        subtitle: 'Substitution periods today',
                        icon: Icons.swap_horiz,
                        color: AppColors.warning,
                        onTap: () => context.go('/timetable'),
                      ),
                      _TeacherStatCard(
                        width: cardWidth,
                        title: 'Pending Leaves',
                        value: '$_pendingLeavesCount',
                        subtitle: 'Student leave requests',
                        icon: Icons.event_busy_outlined,
                        color: AppColors.error,
                        onTap: () => context.go('/leave'),
                      ),
                    ],
                  );
                },
              ),
              const SizedBox(height: AppSpacing.xl),

              // Primary Classroom Actions
              const Text('Quick Classroom Actions', style: AppTypography.titleLarge),
              const SizedBox(height: AppSpacing.md),
              Wrap(
                spacing: AppSpacing.md,
                runSpacing: AppSpacing.md,
                children: [
                  FilledButton.icon(
                    onPressed: () => context.go('/attendance'),
                    icon: const Icon(Icons.fact_check_outlined),
                    label: const Text('Take Attendance'),
                  ),
                  FilledButton.tonalIcon(
                    onPressed: () => context.go('/marks/entry'),
                    icon: const Icon(Icons.edit_note),
                    label: const Text('Enter Marks'),
                  ),
                  FilledButton.tonalIcon(
                    onPressed: () => context.go('/homework'),
                    icon: const Icon(Icons.menu_book_outlined),
                    label: const Text('Post Homework'),
                  ),
                  OutlinedButton.icon(
                    onPressed: () => context.push('/admit-cards'),
                    icon: const Icon(Icons.badge_outlined),
                    label: const Text('Admit & ID Cards'),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.xxl),

              // Today's Schedule (Regular + Proxy merged)
              const Text("Today's Schedule & Proxy Duties", style: AppTypography.titleLarge),
              const SizedBox(height: AppSpacing.md),
              if (timeline.isEmpty)
                Card(
                  child: Padding(
                    padding: const EdgeInsets.all(AppSpacing.xl),
                    child: Row(
                      children: [
                        const Icon(Icons.event_available, color: AppColors.textMuted),
                        const SizedBox(width: AppSpacing.md),
                        Text(
                          _loading ? 'Loading today\'s schedule...' : 'No periods or proxy duties scheduled for today.',
                          style: AppTypography.bodyMedium.copyWith(color: AppColors.textMuted),
                        ),
                      ],
                    ),
                  ),
                )
              else
                Column(
                  children: timeline.map((slot) {
                    final period = slot['periodNumber'] ?? '-';
                    final subject = slot['subjectName'] ?? 'Subject';
                    final start = slot['startTime'] ?? '';
                    final end = slot['endTime'] ?? '';
                    final room = slot['roomNumber'] ?? '';
                    final className = slot['className'] ?? '';
                    final sectionName = slot['sectionName'] ?? '';
                    final isProxy = slot['isProxy'] == true;
                    return Card(
                      margin: const EdgeInsets.only(bottom: 10),
                      child: ListTile(
                        leading: CircleAvatar(
                          backgroundColor: (isProxy ? AppColors.warning : AppColors.primary).withValues(alpha: 0.12),
                          child: Text(
                            'P$period',
                            style: TextStyle(
                              color: isProxy ? AppColors.warning : AppColors.primary,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                        ),
                        title: Row(
                          children: [
                            Flexible(child: Text('$subject • $className $sectionName'.trim())),
                            if (isProxy) ...[
                              const SizedBox(width: 8),
                              Container(
                                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                                decoration: BoxDecoration(
                                  color: AppColors.warning.withValues(alpha: 0.15),
                                  borderRadius: BorderRadius.circular(AppRadius.pill),
                                ),
                                child: const Text(
                                  'PROXY',
                                  style: TextStyle(fontSize: 10, fontWeight: FontWeight.bold, color: AppColors.warning),
                                ),
                              ),
                            ],
                          ],
                        ),
                        subtitle: Text(
                          isProxy
                              ? 'Substitution Duty${slot['reason'] != null ? ' • ${slot['reason']}' : ''}'
                              : '$start - $end${room.toString().isNotEmpty ? ' • $room' : ''}',
                        ),
                        trailing: Wrap(
                          spacing: 6,
                          children: [
                            TextButton(
                              onPressed: () => context.go('/attendance'),
                              child: const Text('Attendance'),
                            ),
                            TextButton(
                              onPressed: () => context.go('/homework'),
                              child: const Text('Homework'),
                            ),
                          ],
                        ),
                      ),
                    );
                  }).toList(),
                ),
            ],
          ),
        ),
      ),
    );
  }
}

class _TeacherStatCard extends StatelessWidget {
  final double width;
  final String title;
  final String value;
  final String subtitle;
  final IconData icon;
  final Color color;
  final VoidCallback onTap;

  const _TeacherStatCard({
    required this.width,
    required this.title,
    required this.value,
    required this.subtitle,
    required this.icon,
    required this.color,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: width,
      child: Card(
        child: InkWell(
          onTap: onTap,
          borderRadius: BorderRadius.circular(AppRadius.lg),
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text(title, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary, fontWeight: FontWeight.w600)),
                    Container(
                      padding: const EdgeInsets.all(8),
                      decoration: BoxDecoration(
                        color: color.withValues(alpha: 0.1),
                        borderRadius: BorderRadius.circular(AppRadius.sm),
                      ),
                      child: Icon(icon, color: color, size: 18),
                    ),
                  ],
                ),
                const SizedBox(height: AppSpacing.md),
                Text(value, style: AppTypography.displayLarge),
                const SizedBox(height: 4),
                Text(subtitle, style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted), maxLines: 1, overflow: TextOverflow.ellipsis),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
