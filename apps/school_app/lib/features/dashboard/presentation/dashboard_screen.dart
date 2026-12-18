import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../../search/presentation/omni_search_dialog.dart';

class DashboardScreen extends ConsumerStatefulWidget {
  const DashboardScreen({super.key});

  @override
  ConsumerState<DashboardScreen> createState() => _DashboardScreenState();
}

class _DashboardScreenState extends ConsumerState<DashboardScreen> {
  Map<String, dynamic>? _dashboard;
  Map<String, dynamic>? _feeSummary;
  Map<String, dynamic>? _staffBoard;
  Map<String, dynamic>? _financialGrowth;
  List<dynamic> _attendanceTrend = const [];
  int _pendingStaffLeaves = 0;
  int _pendingStudentLeaves = 0;
  bool _loading = false;
  bool _showAnalytics = false;

  @override
  void initState() {
    super.initState();
    _loadMetrics();
  }

  Future<void> _loadMetrics() async {
    final auth = ref.read(authProvider);
    if (auth.isDemoMode) return;

    setState(() => _loading = true);
    try {
      final api = ref.read(apiClientProvider);
      final dashFuture = api.getAdminDashboard();
      final feeFuture = api.getFeeSummary().catchError((_) => <String, dynamic>{});
      final staffFuture = api.getDailyStaffPresenceBoard().catchError((_) => <String, dynamic>{});
      final growthFuture = api.getFinancialGrowth(period: '6m').catchError((_) => <String, dynamic>{});
      final trendFuture = api.getAttendanceTrend(days: 6).catchError((_) => <dynamic>[]);
      final staffLeavesFuture = api
          .getStaffLeaveRequests(status: 'Pending', onlyMine: false)
          .catchError((_) => <dynamic>[]);
      final studentLeavesFuture = api
          .getLeaveRequests(status: 'Pending')
          .catchError((_) => <dynamic>[]);

      final results = await Future.wait([
        dashFuture,
        feeFuture,
        staffFuture,
        growthFuture,
        trendFuture,
        staffLeavesFuture,
        studentLeavesFuture,
      ]);
      if (!mounted) return;
      final feeMap = results[1] as Map<String, dynamic>;
      final staffMap = results[2] as Map<String, dynamic>;
      final growthMap = results[3] as Map<String, dynamic>;
      setState(() {
        _dashboard = results[0] as Map<String, dynamic>;
        _feeSummary = feeMap.isEmpty ? null : feeMap;
        _staffBoard = staffMap.isEmpty ? null : staffMap;
        _financialGrowth = growthMap.isEmpty ? null : growthMap;
        _attendanceTrend = results[4] as List<dynamic>;
        _pendingStaffLeaves = (results[5] as List<dynamic>).length;
        _pendingStudentLeaves = (results[6] as List<dynamic>).length;
        _loading = false;
      });
    } catch (_) {
      if (!mounted) return;
      setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final isDemo = auth.isDemoMode;
    String text(String en, String hi) => isHindi ? hi : en;

    final att = _dashboard?['attendanceToday'] as Map<String, dynamic>?;
    final missing = (_dashboard?['missingAttendanceSections'] as List<dynamic>?) ?? [];
    final pendingMarks = _dashboard?['pendingMarkSheets'] as Map<String, dynamic>?;
    final deliveries = _dashboard?['deliveryStatsToday'] as Map<String, dynamic>?;

    final attPct = isDemo ? '94.2%' : '${((att?['attendancePercentage'] as num?) ?? 0).toStringAsFixed(1)}%';
    final attSub = isDemo
        ? text('1,120 of 1,189 present', '1,189 में से 1,120 उपस्थित')
        : text('${att?['presentCount'] ?? 0} of ${att?['totalStudents'] ?? 0} present',
            '${att?['totalStudents'] ?? 0} में से ${att?['presentCount'] ?? 0} उपस्थित');

    final submittedCount = isDemo ? 2 : ((pendingMarks?['submittedCount'] as num?) ?? 0).toInt();
    final unpublishedCount = isDemo
        ? 3
        : ((pendingMarks?['draftCount'] as num?) ?? 0).toInt() +
            submittedCount +
            ((pendingMarks?['approvedCount'] as num?) ?? 0).toInt();
    final marksSub = isDemo
        ? text('Term 1 • 2 awaiting approval', 'सत्र 1 • 2 अनुमोदन हेतु प्रतीक्षारत')
        : text(
            '${pendingMarks?['draftCount'] ?? 0} draft • $submittedCount submitted • ${pendingMarks?['approvedCount'] ?? 0} approved',
            '${pendingMarks?['draftCount'] ?? 0} ड्राफ्ट • $submittedCount प्रस्तुत • ${pendingMarks?['approvedCount'] ?? 0} स्वीकृत',
          );

    final sentTotal = ((deliveries?['totalSent'] as num?) ?? 0).toInt();
    final deliveredTotal = ((deliveries?['delivered'] as num?) ?? 0).toInt();
    final deliveryPct = sentTotal > 0 ? '${(deliveredTotal * 100 / sentTotal).toStringAsFixed(1)}%' : '100%';
    final deliverySub = isDemo
        ? text('475 of 482 delivered', '482 में से 475 वितरित')
        : text('$deliveredTotal of $sentTotal delivered today', 'आज $sentTotal में से $deliveredTotal वितरित');

    final outstanding = ((_feeSummary?['totalOutstanding'] as num?) ?? 0).toDouble();
    final collected = ((_feeSummary?['totalCollected'] as num?) ?? 0).toDouble();
    final feeValue = isDemo ? '₹12.4L' : '₹${collected.toStringAsFixed(0)}';
    final feeSub = isDemo
        ? text('₹1.8L pending dues', '₹1.8L बकाया शुल्क')
        : text('₹${outstanding.toStringAsFixed(0)} pending dues', '₹${outstanding.toStringAsFixed(0)} बकाया शुल्क');

    final schoolSubtitle = isDemo
        ? text('Offline Preview Workspace', 'ऑफ़लाइन पूर्वावलोकन कार्यक्षेत्र')
        : (auth.identifier?.isNotEmpty == true
            ? auth.identifier!
            : text('School Administration', 'विद्यालय प्रशासन'));

    return SingleChildScrollView(
      padding: const EdgeInsets.all(AppSpacing.xl),
      child: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 1280),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              // 1. Compact Executive Header
              Wrap(
                spacing: AppSpacing.md,
                runSpacing: AppSpacing.sm,
                alignment: WrapAlignment.spaceBetween,
                crossAxisAlignment: WrapCrossAlignment.center,
                children: [
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Wrap(
                        spacing: AppSpacing.sm,
                        runSpacing: 6,
                        crossAxisAlignment: WrapCrossAlignment.center,
                        children: [
                          Text(
                            text('Principal Overview', 'प्रधानाचार्य डैशबोर्ड'),
                            style: AppTypography.displayLarge,
                          ),
                          Container(
                            padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                            decoration: BoxDecoration(
                              color: Theme.of(context).colorScheme.primary.withValues(alpha: 0.12),
                              borderRadius: BorderRadius.circular(AppRadius.pill),
                            ),
                            child: Text(
                              text('AY 2026–27', 'सत्र 2026–27'),
                              style: TextStyle(
                                fontSize: 12,
                                fontWeight: FontWeight.w600,
                                color: Theme.of(context).colorScheme.primary,
                              ),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 4),
                      Text(
                        schoolSubtitle,
                        style: AppTypography.bodyMedium.copyWith(color: AppColors.textMuted),
                      ),
                    ],
                  ),
                  Wrap(
                    spacing: AppSpacing.sm,
                    runSpacing: AppSpacing.sm,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      SegmentedButton<bool>(
                        showSelectedIcon: false,
                        segments: [
                          ButtonSegment<bool>(
                            value: false,
                            icon: const Icon(LucideIcons.layoutGrid, size: 16),
                            label: Text(text('Overview', 'सारांश')),
                          ),
                          ButtonSegment<bool>(
                            value: true,
                            icon: const Icon(LucideIcons.barChart3, size: 16),
                            label: Text(text('Analytics', 'विश्लेषण')),
                          ),
                        ],
                        selected: {_showAnalytics},
                        onSelectionChanged: (selection) =>
                            setState(() => _showAnalytics = selection.first),
                      ),
                      FilledButton.tonalIcon(
                        onPressed: _loading ? null : _loadMetrics,
                        icon: _loading
                            ? const AppLoader.inline(size: 16)
                            : const Icon(LucideIcons.refreshCw, size: 16),
                        label: Text(text('Refresh', 'रीफ़्रेश')),
                      ),
                    ],
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.xl),

              if (_showAnalytics) ...[
                _DashboardAnalyticsGrid(
                  isDemo: isDemo,
                  isHindi: isHindi,
                  dashboard: _dashboard,
                  feeSummary: _feeSummary,
                  staffBoard: _staffBoard,
                  financialGrowth: _financialGrowth,
                  attendanceTrend: _attendanceTrend,
                )
                    .animate()
                    .fadeIn(duration: 280.ms)
                    .slideY(begin: 0.03, end: 0, duration: 280.ms),
              ] else ...[
                // 2. Actionable Alerts Strip
                if (missing.isNotEmpty ||
                    submittedCount > 0 ||
                    (isDemo ? 2 : _pendingStaffLeaves) > 0 ||
                    (isDemo ? 3 : _pendingStudentLeaves) > 0) ...[
                  Wrap(
                    spacing: AppSpacing.md,
                    runSpacing: AppSpacing.md,
                    children: [
                      if (missing.isNotEmpty)
                        _AlertBanner(
                          color: AppColors.warning,
                          icon: Icons.warning_amber_rounded,
                          title: text(
                            'Missing Morning Attendance (${missing.length} sections)',
                            'प्रातःकालीन उपस्थिति शेष (${missing.length} वर्ग)',
                          ),
                          subtitle: missing.map((m) => '${m['className']} ${m['sectionName']}').join(' • '),
                          actionLabel: text('Review', 'देखें'),
                          onTap: () => context.go('/attendance'),
                        ),
                      if (submittedCount > 0)
                        _AlertBanner(
                          color: context.primaryColor,
                          icon: Icons.verified_outlined,
                          title: text(
                            '$submittedCount Mark Sheet(s) Awaiting Approval',
                            '$submittedCount अंकतालिका अनुमोदन हेतु प्रतीक्षारत',
                          ),
                          subtitle: text(
                            'Submitted by faculty and ready for Principal sign-off',
                            'शिक्षकों द्वारा प्रस्तुत व स्वीकृति के लिए तैयार',
                          ),
                          actionLabel: text('Approve', 'स्वीकृत करें'),
                          onTap: () => context.go('/marks/approval'),
                        ),
                      if ((isDemo ? 2 : _pendingStaffLeaves) > 0)
                        _AlertBanner(
                          color: Colors.indigo,
                          icon: Icons.badge_outlined,
                          title: text(
                            '${isDemo ? 2 : _pendingStaffLeaves} Staff Leave Request(s) Pending',
                            '${isDemo ? 2 : _pendingStaffLeaves} स्टाफ अवकाश आवेदन लंबित',
                          ),
                          subtitle: text(
                            'Teacher and staff leave applications awaiting review',
                            'शिक्षकों व कर्मचारियों के अवकाश आवेदन समीक्षा हेतु लंबित',
                          ),
                          actionLabel: text('Review', 'देखें'),
                          onTap: () => context.go('/staff-leaves'),
                        ),
                      if ((isDemo ? 3 : _pendingStudentLeaves) > 0)
                        _AlertBanner(
                          color: Colors.teal,
                          icon: Icons.school_outlined,
                          title: text(
                            '${isDemo ? 3 : _pendingStudentLeaves} Student Leave Request(s) Pending',
                            '${isDemo ? 3 : _pendingStudentLeaves} छात्र अवकाश आवेदन लंबित',
                          ),
                          subtitle: text(
                            'Parent-submitted student leave requests awaiting action',
                            'अभिभावकों द्वारा भेजे गए छात्र अवकाश आवेदन',
                          ),
                          actionLabel: text('Review', 'देखें'),
                          onTap: () => context.go('/leave'),
                        ),
                    ],
                  ),
                  const SizedBox(height: AppSpacing.xl),
                ],

                // 3. Responsive 4-Column KPI Hero Grid
                LayoutBuilder(
                  builder: (context, constraints) {
                    final cols = constraints.maxWidth >= 1060
                        ? 4
                        : (constraints.maxWidth >= 600 ? 2 : 1);
                    final cardWidth = (constraints.maxWidth - (cols - 1) * AppSpacing.lg) / cols;

                    return Wrap(
                      spacing: AppSpacing.lg,
                      runSpacing: AppSpacing.lg,
                      children: [
                        _KpiCard(
                          width: cardWidth,
                          title: text('Attendance Today', 'आज की उपस्थिति'),
                          value: attPct,
                          subtitle: attSub,
                          icon: Icons.fact_check_outlined,
                          accentColor: AppColors.success,
                          onTap: () => context.go('/attendance'),
                        ),
                        _KpiCard(
                          width: cardWidth,
                          title: text('Pending Mark Sheets', 'लंबित अंकतालिकाएँ'),
                          value: '$unpublishedCount',
                          subtitle: marksSub,
                          icon: Icons.edit_note,
                          accentColor: AppColors.warning,
                          onTap: () => context.go('/marks/approval'),
                        ),
                        _KpiCard(
                          width: cardWidth,
                          title: text('Circular Delivery', 'सूचना वितरण'),
                          value: deliveryPct,
                          subtitle: deliverySub,
                          icon: Icons.campaign_outlined,
                          accentColor: context.primaryColor,
                          onTap: () => context.go('/inbox'),
                        ),
                        _KpiCard(
                          width: cardWidth,
                          title: text('Fees Collected', 'संकलित शुल्क'),
                          value: feeValue,
                          subtitle: feeSub,
                          icon: Icons.currency_rupee,
                          accentColor: AppColors.secondary,
                          onTap: () => context.go('/fees'),
                        ),
                      ],
                    );
                  },
                ),
                const SizedBox(height: AppSpacing.xl),

                // 3b. School Strength & Operations Snapshot
                _SchoolSnapshotStrip(
                  isDemo: isDemo,
                  isHindi: isHindi,
                  totalStudents: isDemo
                      ? 1189
                      : ((_dashboard?['totalActiveStudents'] as num?) ?? 0).toInt(),
                  totalTeachers: isDemo
                      ? 48
                      : ((_dashboard?['totalActiveTeachers'] as num?) ?? 0).toInt(),
                  staffBoard: _staffBoard,
                  pendingStaffLeaves: isDemo ? 2 : _pendingStaffLeaves,
                  pendingStudentLeaves: isDemo ? 3 : _pendingStudentLeaves,
                  pendingMarkSheets: submittedCount,
                ),
                const SizedBox(height: AppSpacing.xxl),

                // 4. Focused Quick Actions Strip
                Text(
                  text('Quick Actions', 'त्वरित कार्य'),
                  style: AppTypography.titleLarge,
                ),
                const SizedBox(height: AppSpacing.md),
                _QuickActionsBar(
                  actions: [
                    _QuickAction(
                      icon: Icons.currency_rupee,
                      label: text('Collect Fee', 'शुल्क जमा'),
                      color: AppColors.secondary,
                      onTap: () => context.go('/fees'),
                    ),
                    _QuickAction(
                      icon: Icons.article_outlined,
                      label: text('Issue Certificate', 'प्रमाण पत्र'),
                      color: context.primaryColor,
                      onTap: () => context.go('/certificates'),
                    ),
                    _QuickAction(
                      icon: Icons.campaign_outlined,
                      label: text('Send Circular', 'सूचना भेजें'),
                      color: AppColors.success,
                      onTap: () => context.go('/compose'),
                    ),
                    _QuickAction(
                      icon: Icons.table_chart_outlined,
                      label: text('Timetable & Proxy', 'समय सारणी'),
                      color: AppColors.warning,
                      onTap: () => context.go('/timetable'),
                    ),
                    _QuickAction(
                      icon: Icons.verified_outlined,
                      label: text('Approve Marks', 'अंक अनुमोदन'),
                      color: context.primaryColor,
                      onTap: () => context.go('/marks/approval'),
                    ),
                    _QuickAction(
                      icon: Icons.search,
                      label: MediaQuery.sizeOf(context).width < 768
                          ? text('All Tools', 'सभी टूल')
                          : text('All Tools (Ctrl+K)', 'सभी टूल (Ctrl+K)'),
                      color: context.textSecondaryColor,
                      onTap: () => OmniSearchDialog.show(context),
                    ),
                  ],
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class _AlertBanner extends StatelessWidget {
  final Color color;
  final IconData icon;
  final String title;
  final String subtitle;
  final String actionLabel;
  final VoidCallback onTap;

  const _AlertBanner({
    required this.color,
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.actionLabel,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      constraints: const BoxConstraints(minWidth: 300, maxWidth: 620),
      padding: const EdgeInsets.symmetric(horizontal: AppSpacing.lg, vertical: AppSpacing.md),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.08),
        borderRadius: BorderRadius.circular(AppRadius.md),
        border: Border.all(color: color.withValues(alpha: 0.35)),
      ),
      child: Row(
        children: [
          Icon(icon, color: color, size: 22),
          const SizedBox(width: AppSpacing.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(title, style: AppTypography.bodyMedium.copyWith(fontWeight: FontWeight.w600)),
                const SizedBox(height: 2),
                Text(subtitle, style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
              ],
            ),
          ),
          const SizedBox(width: AppSpacing.sm),
          TextButton(onPressed: onTap, child: Text(actionLabel)),
        ],
      ),
    );
  }
}

class _KpiCard extends StatefulWidget {
  final double width;
  final String title;
  final String value;
  final String subtitle;
  final IconData icon;
  final Color accentColor;
  final VoidCallback onTap;

  const _KpiCard({
    required this.width,
    required this.title,
    required this.value,
    required this.subtitle,
    required this.icon,
    required this.accentColor,
    required this.onTap,
  });

  @override
  State<_KpiCard> createState() => _KpiCardState();
}

class _KpiCardState extends State<_KpiCard> {
  bool _hovered = false;

  @override
  Widget build(BuildContext context) {
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final baseBorder = isDark ? AppColors.darkBorder : AppColors.border;

    return SizedBox(
      width: widget.width,
      child: MouseRegion(
        onEnter: (_) => setState(() => _hovered = true),
        onExit: (_) => setState(() => _hovered = false),
        child: AnimatedContainer(
          duration: const Duration(milliseconds: 180),
          curve: Curves.easeOutCubic,
          transform: Matrix4.translationValues(0, _hovered ? -3 : 0, 0),
          decoration: BoxDecoration(
            color: isDark ? AppColors.darkCard : AppColors.card,
            borderRadius: BorderRadius.circular(AppRadius.lg),
            border: Border.all(
              color: _hovered ? widget.accentColor.withValues(alpha: 0.55) : baseBorder,
              width: _hovered ? 1.5 : 1,
            ),
            boxShadow: _hovered
                ? [
                    BoxShadow(
                      color: widget.accentColor.withValues(alpha: 0.10),
                      blurRadius: 16,
                      offset: const Offset(0, 6),
                    ),
                  ]
                : null,
          ),
          child: InkWell(
            onTap: widget.onTap,
            borderRadius: BorderRadius.circular(AppRadius.lg),
            child: Padding(
              padding: const EdgeInsets.all(AppSpacing.lg),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Expanded(
                        child: Text(
                          widget.title,
                          style: AppTypography.bodySmall.copyWith(
                            color: isDark ? AppColors.darkTextSecondary : AppColors.textSecondary,
                            fontWeight: FontWeight.w600,
                          ),
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                        ),
                      ),
                      const SizedBox(width: AppSpacing.xs),
                      Container(
                        padding: const EdgeInsets.all(8),
                        decoration: BoxDecoration(
                          color: widget.accentColor.withValues(alpha: 0.12),
                          borderRadius: BorderRadius.circular(AppRadius.sm),
                        ),
                        child: Icon(widget.icon, color: widget.accentColor, size: 18),
                      ),
                    ],
                  ),
                  const SizedBox(height: AppSpacing.md),
                  Text(
                    widget.value,
                    style: AppTypography.displayLarge.copyWith(
                      color: isDark ? AppColors.darkTextPrimary : AppColors.textPrimary,
                    ),
                  ),
                  const SizedBox(height: 4),
                  Text(
                    widget.subtitle,
                    style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    ).animate().fadeIn(duration: 260.ms).slideY(begin: 0.05, end: 0, duration: 260.ms);
  }
}

class _SchoolSnapshotStrip extends StatelessWidget {
  final bool isDemo;
  final bool isHindi;
  final int totalStudents;
  final int totalTeachers;
  final Map<String, dynamic>? staffBoard;
  final int pendingStaffLeaves;
  final int pendingStudentLeaves;
  final int pendingMarkSheets;

  const _SchoolSnapshotStrip({
    required this.isDemo,
    required this.isHindi,
    required this.totalStudents,
    required this.totalTeachers,
    required this.staffBoard,
    required this.pendingStaffLeaves,
    required this.pendingStudentLeaves,
    required this.pendingMarkSheets,
  });

  String _t(String en, String hi) => isHindi ? hi : en;

  @override
  Widget build(BuildContext context) {
    final present = isDemo ? 42 : ((staffBoard?['presentCount'] as num?) ?? 0).toInt();
    final late = isDemo ? 3 : ((staffBoard?['lateCount'] as num?) ?? 0).toInt();
    final onLeave = isDemo ? 2 : ((staffBoard?['onLeaveCount'] as num?) ?? 0).toInt();
    final absent = isDemo ? 1 : ((staffBoard?['absentCount'] as num?) ?? 0).toInt();
    final totalStaffBoard = present + late + onLeave + absent;
    final ratio = totalTeachers > 0 ? (totalStudents / totalTeachers).round() : 0;
    final totalPending = pendingStaffLeaves + pendingStudentLeaves + pendingMarkSheets;

    return LayoutBuilder(
      builder: (context, constraints) {
        final cols = constraints.maxWidth >= 960
            ? 3
            : (constraints.maxWidth >= 600 ? 2 : 1);
        final cardWidth = (constraints.maxWidth - (cols - 1) * AppSpacing.lg) / cols;

        return Wrap(
          spacing: AppSpacing.lg,
          runSpacing: AppSpacing.lg,
          children: [
            SizedBox(
              width: cardWidth,
              child: Card(
                child: InkWell(
                  onTap: () => context.go('/students'),
                  borderRadius: BorderRadius.circular(AppRadius.lg),
                  child: Padding(
                    padding: const EdgeInsets.all(AppSpacing.lg),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            Icon(Icons.groups_outlined, size: 18, color: context.primaryColor),
                            const SizedBox(width: AppSpacing.sm),
                            Text(
                              _t('School Strength', 'विद्यालय संख्या'),
                              style: AppTypography.titleMedium,
                            ),
                          ],
                        ),
                        const SizedBox(height: AppSpacing.md),
                        Row(
                          children: [
                            Expanded(
                              child: _MiniMetric(
                                label: _t('Students', 'विद्यार्थी'),
                                value: '$totalStudents',
                                color: context.primaryColor,
                              ),
                            ),
                            Expanded(
                              child: _MiniMetric(
                                label: _t('Faculty', 'शिक्षक'),
                                value: '$totalTeachers',
                                color: AppColors.secondary,
                              ),
                            ),
                            Expanded(
                              child: _MiniMetric(
                                label: _t('Ratio', 'अनुपात'),
                                value: ratio > 0 ? '$ratio:1' : '—',
                                color: AppColors.success,
                              ),
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            ),
            SizedBox(
              width: cardWidth,
              child: Card(
                child: InkWell(
                  onTap: () => context.go('/staff-board'),
                  borderRadius: BorderRadius.circular(AppRadius.lg),
                  child: Padding(
                    padding: const EdgeInsets.all(AppSpacing.lg),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            const Icon(Icons.badge_outlined, size: 18, color: Colors.indigo),
                            const SizedBox(width: AppSpacing.sm),
                            Text(
                              _t('Staff Presence Today', 'आज स्टाफ उपस्थिति'),
                              style: AppTypography.titleMedium,
                            ),
                          ],
                        ),
                        const SizedBox(height: AppSpacing.md),
                        if (totalStaffBoard > 0)
                          ClipRRect(
                            borderRadius: BorderRadius.circular(6),
                            child: SizedBox(
                              height: 10,
                              child: Row(
                                children: [
                                  if (present > 0)
                                    Expanded(flex: present, child: Container(color: AppColors.success)),
                                  if (late > 0)
                                    Expanded(flex: late, child: Container(color: AppColors.warning)),
                                  if (onLeave > 0)
                                    Expanded(flex: onLeave, child: Container(color: Colors.blue)),
                                  if (absent > 0)
                                    Expanded(flex: absent, child: Container(color: AppColors.error)),
                                ],
                              ),
                            ),
                          )
                        else
                          Container(
                            height: 10,
                            decoration: BoxDecoration(
                              color: AppColors.border,
                              borderRadius: BorderRadius.circular(6),
                            ),
                          ),
                        const SizedBox(height: AppSpacing.sm),
                        Text(
                          _t(
                            '$present present • $late late • $onLeave leave • $absent absent',
                            '$present उपस्थित • $late देरी • $onLeave अवकाश • $absent अनुपस्थित',
                          ),
                          style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            ),
            SizedBox(
              width: cardWidth,
              child: Card(
                child: InkWell(
                  onTap: () => context.go('/staff-leaves'),
                  borderRadius: BorderRadius.circular(AppRadius.lg),
                  child: Padding(
                    padding: const EdgeInsets.all(AppSpacing.lg),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            const Icon(Icons.pending_actions_outlined, size: 18, color: AppColors.warning),
                            const SizedBox(width: AppSpacing.sm),
                            Text(
                              _t('Pending Approvals', 'लंबित अनुमोदन'),
                              style: AppTypography.titleMedium,
                            ),
                            const Spacer(),
                            Container(
                              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                              decoration: BoxDecoration(
                                color: (totalPending > 0 ? AppColors.warning : AppColors.success)
                                    .withValues(alpha: 0.14),
                                borderRadius: BorderRadius.circular(AppRadius.pill),
                              ),
                              child: Text(
                                '$totalPending',
                                style: TextStyle(
                                  fontWeight: FontWeight.bold,
                                  fontSize: 12,
                                  color: totalPending > 0 ? AppColors.warning : AppColors.success,
                                ),
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: AppSpacing.md),
                        Text(
                          _t(
                            '$pendingStaffLeaves staff leaves • $pendingStudentLeaves student leaves • $pendingMarkSheets marks',
                            '$pendingStaffLeaves स्टाफ अवकाश • $pendingStudentLeaves छात्र अवकाश • $pendingMarkSheets अंक',
                          ),
                          style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            ),
          ],
        );
      },
    );
  }
}

class _MiniMetric extends StatelessWidget {
  final String label;
  final String value;
  final Color color;

  const _MiniMetric({required this.label, required this.value, required this.color});

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(value, style: AppTypography.titleLarge.copyWith(color: color, fontWeight: FontWeight.w700)),
        const SizedBox(height: 2),
        Text(label, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary)),
      ],
    );
  }
}

class _DashboardAnalyticsGrid extends StatelessWidget {
  final bool isDemo;
  final bool isHindi;
  final Map<String, dynamic>? dashboard;
  final Map<String, dynamic>? feeSummary;
  final Map<String, dynamic>? staffBoard;
  final Map<String, dynamic>? financialGrowth;
  final List<dynamic> attendanceTrend;

  const _DashboardAnalyticsGrid({
    required this.isDemo,
    required this.isHindi,
    required this.dashboard,
    required this.feeSummary,
    required this.staffBoard,
    required this.financialGrowth,
    required this.attendanceTrend,
  });

  @override
  Widget build(BuildContext context) {
    final cards = [
      _AttendanceTrendCard(
        isDemo: isDemo,
        isHindi: isHindi,
        trend: attendanceTrend,
        todayAttendance: dashboard?['attendanceToday'] as Map<String, dynamic>?,
      ),
      _FeeBreakdownCard(
        isDemo: isDemo,
        isHindi: isHindi,
        feeSummary: feeSummary,
      ),
      _CashflowComparisonCard(
        isDemo: isDemo,
        isHindi: isHindi,
        financialGrowth: financialGrowth,
      ),
      _StaffPresenceChartCard(
        isDemo: isDemo,
        isHindi: isHindi,
        staffBoard: staffBoard,
      ),
      _MarkSheetPipelineCard(
        isDemo: isDemo,
        isHindi: isHindi,
        pendingMarks: dashboard?['pendingMarkSheets'] as Map<String, dynamic>?,
      ),
      _CircularDeliveryCard(
        isDemo: isDemo,
        isHindi: isHindi,
        deliveryStats: dashboard?['deliveryStatsToday'] as Map<String, dynamic>?,
      ),
    ];

    return LayoutBuilder(
      builder: (context, constraints) {
        final isWide = constraints.maxWidth >= 860;
        if (!isWide) {
          return Column(
            children: [
              for (int i = 0; i < cards.length; i++) ...[
                cards[i],
                if (i < cards.length - 1) const SizedBox(height: AppSpacing.lg),
              ],
            ],
          );
        }

        final rows = <Widget>[];
        for (int i = 0; i < cards.length; i += 2) {
          rows.add(
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Expanded(child: cards[i]),
                const SizedBox(width: AppSpacing.lg),
                Expanded(child: i + 1 < cards.length ? cards[i + 1] : const SizedBox.shrink()),
              ],
            ),
          );
          if (i + 2 < cards.length) {
            rows.add(const SizedBox(height: AppSpacing.lg));
          }
        }
        return Column(children: rows);
      },
    );
  }
}

class _AnalyticsCardShell extends StatelessWidget {
  final IconData icon;
  final Color iconColor;
  final String title;
  final String? actionLabel;
  final VoidCallback? onAction;
  final Widget child;

  const _AnalyticsCardShell({
    required this.icon,
    required this.iconColor,
    required this.title,
    required this.child,
    this.actionLabel,
    this.onAction,
  });

  @override
  Widget build(BuildContext context) {
    final isDark = Theme.of(context).brightness == Brightness.dark;
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(icon, size: 18, color: iconColor),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: Text(
                    title,
                    style: AppTypography.titleMedium.copyWith(
                      color: isDark ? AppColors.darkTextPrimary : AppColors.textPrimary,
                    ),
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
                if (actionLabel != null && onAction != null)
                  TextButton(
                    onPressed: onAction,
                    style: TextButton.styleFrom(
                      visualDensity: VisualDensity.compact,
                      padding: const EdgeInsets.symmetric(horizontal: 8),
                    ),
                    child: Text(actionLabel!),
                  ),
              ],
            ),
            const SizedBox(height: AppSpacing.lg),
            child,
          ],
        ),
      ),
    );
  }
}

class _AttendanceTrendCard extends StatelessWidget {
  final bool isDemo;
  final bool isHindi;
  final List<dynamic> trend;
  final Map<String, dynamic>? todayAttendance;

  const _AttendanceTrendCard({
    required this.isDemo,
    required this.isHindi,
    required this.trend,
    required this.todayAttendance,
  });

  static const _demoDays = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
  static const _demoValues = [93.2, 94.8, 91.5, 95.1, 94.2, 89.6];

  @override
  Widget build(BuildContext context) {
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final List<String> days;
    final List<double> values;

    if (isDemo) {
      days = _demoDays;
      values = _demoValues;
    } else if (trend.isNotEmpty) {
      days = trend.map((p) => (p as Map<String, dynamic>)['dayLabel']?.toString() ?? '').toList();
      values = trend
          .map((p) => ((p as Map<String, dynamic>)['attendancePercentage'] as num?)?.toDouble() ?? 0.0)
          .toList();
    } else if (todayAttendance != null && ((todayAttendance!['totalStudents'] as num?) ?? 0) > 0) {
      days = [isHindi ? 'आज' : 'Today'];
      values = [((todayAttendance!['attendancePercentage'] as num?) ?? 0).toDouble()];
    } else {
      days = const [];
      values = const [];
    }

    return _AnalyticsCardShell(
      icon: LucideIcons.barChart3,
      iconColor: AppColors.primaryLight,
      title: isHindi ? 'साप्ताहिक उपस्थिति रुझान (%)' : 'Weekly Attendance Trend (%)',
      actionLabel: isHindi ? 'देखें' : 'Attendance',
      onAction: () => context.go('/attendance'),
      child: SizedBox(
        height: 190,
        child: values.isEmpty
            ? Center(
                child: Text(
                  isHindi ? 'अभी तक कोई उपस्थिति सत्र दर्ज नहीं है।' : 'No attendance sessions recorded yet.',
                  style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                ),
              )
            : BarChart(
                BarChartData(
                  maxY: 100,
                  minY: 0,
                  gridData: FlGridData(
                    show: true,
                    drawVerticalLine: false,
                    horizontalInterval: 20,
                    getDrawingHorizontalLine: (_) => FlLine(
                      color: isDark ? AppColors.darkBorder : AppColors.divider,
                      strokeWidth: 1,
                    ),
                  ),
                  borderData: FlBorderData(show: false),
                  barTouchData: BarTouchData(
                    touchTooltipData: BarTouchTooltipData(
                      getTooltipItem: (group, _, rod, __) {
                        final idx = group.x;
                        final label = idx >= 0 && idx < days.length ? days[idx] : '';
                        return BarTooltipItem(
                          '$label: ${rod.toY.toStringAsFixed(1)}%',
                          const TextStyle(color: Colors.white, fontWeight: FontWeight.w600, fontSize: 12),
                        );
                      },
                    ),
                  ),
                  titlesData: FlTitlesData(
                    topTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
                    rightTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
                    leftTitles: AxisTitles(
                      sideTitles: SideTitles(
                        showTitles: true,
                        reservedSize: 36,
                        interval: 20,
                        getTitlesWidget: (val, _) => Text(
                          '${val.toInt()}%',
                          style: AppTypography.bodySmall.copyWith(fontSize: 10),
                        ),
                      ),
                    ),
                    bottomTitles: AxisTitles(
                      sideTitles: SideTitles(
                        showTitles: true,
                        getTitlesWidget: (val, _) {
                          final idx = val.toInt();
                          if (idx < 0 || idx >= days.length) return const SizedBox.shrink();
                          return Padding(
                            padding: const EdgeInsets.only(top: 6),
                            child: Text(days[idx], style: AppTypography.bodySmall),
                          );
                        },
                      ),
                    ),
                  ),
                  barGroups: List.generate(values.length, (i) {
                    final isLatest = i == values.length - 1;
                    return BarChartGroupData(
                      x: i,
                      barRods: [
                        BarChartRodData(
                          toY: values[i].clamp(0, 100),
                          width: 22,
                          color: isLatest ? AppColors.success : AppColors.primaryLight,
                          borderRadius: const BorderRadius.vertical(top: Radius.circular(6)),
                        ),
                      ],
                    );
                  }),
                ),
              ),
      ),
    );
  }
}

class _FeeBreakdownCard extends StatelessWidget {
  final bool isDemo;
  final bool isHindi;
  final Map<String, dynamic>? feeSummary;

  const _FeeBreakdownCard({
    required this.isDemo,
    required this.isHindi,
    required this.feeSummary,
  });

  String _fmtCurrency(double v) {
    if (v >= 100000) return '₹${(v / 100000).toStringAsFixed(1)}L';
    if (v >= 1000) return '₹${(v / 1000).toStringAsFixed(1)}K';
    return '₹${v.toStringAsFixed(0)}';
  }

  @override
  Widget build(BuildContext context) {
    final collected = isDemo ? 1240000.0 : ((feeSummary?['totalCollected'] as num?) ?? 0).toDouble();
    final outstanding = isDemo ? 180000.0 : ((feeSummary?['totalOutstanding'] as num?) ?? 0).toDouble();
    final total = collected + outstanding;

    final collectedPct = total > 0 ? (collected * 100 / total) : 0.0;
    final pendingPct = total > 0 ? (outstanding * 100 / total) : 0.0;

    return _AnalyticsCardShell(
      icon: LucideIcons.pieChart,
      iconColor: AppColors.secondary,
      title: isHindi ? 'शुल्क संग्रह स्थिति' : 'Fee Collection Status',
      actionLabel: isHindi ? 'शुल्क' : 'Fees',
      onAction: () => context.go('/fees'),
      child: SizedBox(
        height: 190,
        child: total <= 0
            ? Center(
                child: Text(
                  isHindi ? 'कोई शुल्क रिकॉर्ड उपलब्ध नहीं है।' : 'No fee records available yet.',
                  style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                ),
              )
            : Row(
                children: [
                  Expanded(
                    child: PieChart(
                      PieChartData(
                        centerSpaceRadius: 36,
                        sectionsSpace: 3,
                        sections: [
                          PieChartSectionData(
                            value: collected > 0 ? collected : 0.01,
                            color: AppColors.success,
                            radius: 28,
                            title: '${collectedPct.toStringAsFixed(0)}%',
                            titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                          ),
                          PieChartSectionData(
                            value: outstanding > 0 ? outstanding : 0.01,
                            color: AppColors.warning,
                            radius: 25,
                            title: '${pendingPct.toStringAsFixed(0)}%',
                            titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                          ),
                        ],
                      ),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      _LegendDot(
                        color: AppColors.success,
                        label: '${isHindi ? 'संकलित' : 'Collected'} (${_fmtCurrency(collected)})',
                      ),
                      const SizedBox(height: AppSpacing.sm),
                      _LegendDot(
                        color: AppColors.warning,
                        label: '${isHindi ? 'बकाया' : 'Outstanding'} (${_fmtCurrency(outstanding)})',
                      ),
                    ],
                  ),
                ],
              ),
      ),
    );
  }
}

class _CashflowComparisonCard extends StatelessWidget {
  final bool isDemo;
  final bool isHindi;
  final Map<String, dynamic>? financialGrowth;

  const _CashflowComparisonCard({
    required this.isDemo,
    required this.isHindi,
    required this.financialGrowth,
  });

  static const _demoMonths = [
    {'label': 'Jul', 'feeCollected': 210000.0, 'salariesPaid': 110000.0, 'otherExpenses': 25000.0},
    {'label': 'Aug', 'feeCollected': 195000.0, 'salariesPaid': 112000.0, 'otherExpenses': 30000.0},
    {'label': 'Sep', 'feeCollected': 240000.0, 'salariesPaid': 115000.0, 'otherExpenses': 33000.0},
    {'label': 'Oct', 'feeCollected': 225000.0, 'salariesPaid': 114000.0, 'otherExpenses': 25000.0},
    {'label': 'Nov', 'feeCollected': 260000.0, 'salariesPaid': 118000.0, 'otherExpenses': 34000.0},
    {'label': 'Dec', 'feeCollected': 285000.0, 'salariesPaid': 120000.0, 'otherExpenses': 38000.0},
  ];

  static double _outflowOf(Map<String, dynamic> m) =>
      ((m['salariesPaid'] as num?) ?? 0).toDouble() +
      ((m['otherExpenses'] as num?) ?? 0).toDouble();

  @override
  Widget build(BuildContext context) {
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final rawPoints = isDemo
        ? _demoMonths
        : ((financialGrowth?['monthlySeries'] as List<dynamic>?) ?? const []);

    double maxVal = 0;
    for (final p in rawPoints) {
      final m = p as Map<String, dynamic>;
      final inc = ((m['feeCollected'] as num?) ?? 0).toDouble();
      final exp = _outflowOf(m);
      if (inc > maxVal) maxVal = inc;
      if (exp > maxVal) maxVal = exp;
    }
    final chartMaxY = maxVal > 0 ? maxVal * 1.15 : 100.0;

    return _AnalyticsCardShell(
      icon: LucideIcons.trendingUp,
      iconColor: AppColors.success,
      title: isHindi ? '6-माह आय बनाम व्यय' : '6-Month Income vs Expenses',
      actionLabel: isHindi ? 'विवरण' : 'Full Report',
      onAction: () => context.go('/finance/growth'),
      child: Column(
        children: [
          SizedBox(
            height: 170,
            child: rawPoints.isEmpty
                ? Center(
                    child: Text(
                      isHindi ? 'वित्तीय डेटा उपलब्ध नहीं है।' : 'No cashflow history available yet.',
                      style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                    ),
                  )
                : BarChart(
                    BarChartData(
                      maxY: chartMaxY,
                      minY: 0,
                      gridData: FlGridData(
                        show: true,
                        drawVerticalLine: false,
                        getDrawingHorizontalLine: (_) => FlLine(
                          color: isDark ? AppColors.darkBorder : AppColors.divider,
                          strokeWidth: 1,
                        ),
                      ),
                      borderData: FlBorderData(show: false),
                      titlesData: FlTitlesData(
                        topTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
                        rightTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
                        leftTitles: AxisTitles(
                          sideTitles: SideTitles(
                            showTitles: true,
                            reservedSize: 42,
                            getTitlesWidget: (val, _) {
                              if (val == 0) return Text('0', style: AppTypography.bodySmall.copyWith(fontSize: 10));
                              if (val >= 100000) {
                                return Text('₹${(val / 100000).toStringAsFixed(1)}L',
                                    style: AppTypography.bodySmall.copyWith(fontSize: 10));
                              }
                              return Text('₹${(val / 1000).toStringAsFixed(0)}K',
                                  style: AppTypography.bodySmall.copyWith(fontSize: 10));
                            },
                          ),
                        ),
                        bottomTitles: AxisTitles(
                          sideTitles: SideTitles(
                            showTitles: true,
                            getTitlesWidget: (val, _) {
                              final idx = val.toInt();
                              if (idx < 0 || idx >= rawPoints.length) return const SizedBox.shrink();
                              final lbl = (rawPoints[idx] as Map<String, dynamic>)['label']?.toString() ?? '';
                              return Padding(
                                padding: const EdgeInsets.only(top: 6),
                                child: Text(lbl, style: AppTypography.bodySmall.copyWith(fontSize: 11)),
                              );
                            },
                          ),
                        ),
                      ),
                      barGroups: List.generate(rawPoints.length, (i) {
                        final m = rawPoints[i] as Map<String, dynamic>;
                        final inc = ((m['feeCollected'] as num?) ?? 0).toDouble();
                        final exp = _outflowOf(m);
                        return BarChartGroupData(
                          x: i,
                          barsSpace: 4,
                          barRods: [
                            BarChartRodData(
                              toY: inc,
                              width: 10,
                              color: AppColors.success,
                              borderRadius: const BorderRadius.vertical(top: Radius.circular(4)),
                            ),
                            BarChartRodData(
                              toY: exp,
                              width: 10,
                              color: AppColors.error,
                              borderRadius: const BorderRadius.vertical(top: Radius.circular(4)),
                            ),
                          ],
                        );
                      }),
                    ),
                  ),
          ),
          const SizedBox(height: AppSpacing.sm),
          Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              _LegendDot(color: AppColors.success, label: isHindi ? 'शुल्क आय' : 'Fee Income'),
              const SizedBox(width: AppSpacing.lg),
              _LegendDot(color: AppColors.error, label: isHindi ? 'व्यय' : 'Expenses'),
            ],
          ),
        ],
      ),
    );
  }
}

class _StaffPresenceChartCard extends StatelessWidget {
  final bool isDemo;
  final bool isHindi;
  final Map<String, dynamic>? staffBoard;

  const _StaffPresenceChartCard({
    required this.isDemo,
    required this.isHindi,
    required this.staffBoard,
  });

  @override
  Widget build(BuildContext context) {
    final present = isDemo ? 42 : ((staffBoard?['presentCount'] as num?) ?? 0).toInt();
    final late = isDemo ? 3 : ((staffBoard?['lateCount'] as num?) ?? 0).toInt();
    final halfDay = isDemo ? 0 : ((staffBoard?['halfDayCount'] as num?) ?? 0).toInt();
    final onLeave = isDemo ? 2 : ((staffBoard?['onLeaveCount'] as num?) ?? 0).toInt();
    final absent = isDemo ? 1 : ((staffBoard?['absentCount'] as num?) ?? 0).toInt();
    final total = present + late + halfDay + onLeave + absent;

    return _AnalyticsCardShell(
      icon: Icons.badge_outlined,
      iconColor: Colors.indigo,
      title: isHindi ? 'आज स्टाफ उपस्थिति विभाजन' : "Today's Staff Presence",
      actionLabel: isHindi ? 'स्टाफ बोर्ड' : 'Staff Board',
      onAction: () => context.go('/staff-board'),
      child: SizedBox(
        height: 190,
        child: total <= 0
            ? Center(
                child: Text(
                  isHindi ? 'आज का स्टाफ डेटा उपलब्ध नहीं है।' : 'No staff presence data for today.',
                  style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                ),
              )
            : Row(
                children: [
                  Expanded(
                    child: PieChart(
                      PieChartData(
                        centerSpaceRadius: 34,
                        sectionsSpace: 2,
                        sections: [
                          if (present > 0)
                            PieChartSectionData(
                              value: present.toDouble(),
                              color: AppColors.success,
                              radius: 26,
                              title: '$present',
                              titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                            ),
                          if (late > 0)
                            PieChartSectionData(
                              value: late.toDouble(),
                              color: AppColors.warning,
                              radius: 24,
                              title: '$late',
                              titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                            ),
                          if (halfDay > 0)
                            PieChartSectionData(
                              value: halfDay.toDouble(),
                              color: Colors.orange,
                              radius: 24,
                              title: '$halfDay',
                              titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                            ),
                          if (onLeave > 0)
                            PieChartSectionData(
                              value: onLeave.toDouble(),
                              color: Colors.blue,
                              radius: 24,
                              title: '$onLeave',
                              titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                            ),
                          if (absent > 0)
                            PieChartSectionData(
                              value: absent.toDouble(),
                              color: AppColors.error,
                              radius: 24,
                              title: '$absent',
                              titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                            ),
                        ],
                      ),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      _LegendDot(color: AppColors.success, label: '${isHindi ? 'उपस्थित' : 'Present'} ($present)'),
                      const SizedBox(height: 6),
                      _LegendDot(color: AppColors.warning, label: '${isHindi ? 'देरी से' : 'Late'} ($late)'),
                      const SizedBox(height: 6),
                      _LegendDot(color: Colors.blue, label: '${isHindi ? 'अवकाश' : 'On Leave'} ($onLeave)'),
                      const SizedBox(height: 6),
                      _LegendDot(color: AppColors.error, label: '${isHindi ? 'अनुपस्थित' : 'Absent'} ($absent)'),
                    ],
                  ),
                ],
              ),
      ),
    );
  }
}

class _MarkSheetPipelineCard extends StatelessWidget {
  final bool isDemo;
  final bool isHindi;
  final Map<String, dynamic>? pendingMarks;

  const _MarkSheetPipelineCard({
    required this.isDemo,
    required this.isHindi,
    required this.pendingMarks,
  });

  @override
  Widget build(BuildContext context) {
    final draft = isDemo ? 1 : ((pendingMarks?['draftCount'] as num?) ?? 0).toInt();
    final submitted = isDemo ? 2 : ((pendingMarks?['submittedCount'] as num?) ?? 0).toInt();
    final approved = isDemo ? 9 : ((pendingMarks?['approvedCount'] as num?) ?? 0).toInt();
    final total = draft + submitted + approved;

    return _AnalyticsCardShell(
      icon: Icons.verified_outlined,
      iconColor: context.primaryColor,
      title: isHindi ? 'परीक्षा व अंकतालिका प्रगति' : 'Exam & Mark Sheet Pipeline',
      actionLabel: isHindi ? 'अनुमोदन' : 'Approve',
      onAction: () => context.go('/marks/approval'),
      child: SizedBox(
        height: 190,
        child: total <= 0
            ? Center(
                child: Text(
                  isHindi ? 'कोई अंकतालिका उपलब्ध नहीं है।' : 'No mark sheets recorded yet.',
                  style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                ),
              )
            : Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  _PipelineBarRow(
                    label: isHindi ? 'ड्राफ्ट (शिक्षक)' : 'Draft (Faculty)',
                    count: draft,
                    total: total,
                    color: AppColors.textSecondary,
                  ),
                  const SizedBox(height: AppSpacing.md),
                  _PipelineBarRow(
                    label: isHindi ? 'प्रस्तुत (प्रतीक्षारत)' : 'Submitted (Awaiting Sign-off)',
                    count: submitted,
                    total: total,
                    color: AppColors.warning,
                  ),
                  const SizedBox(height: AppSpacing.md),
                  _PipelineBarRow(
                    label: isHindi ? 'स्वीकृत / प्रकाशित' : 'Approved / Published',
                    count: approved,
                    total: total,
                    color: AppColors.success,
                  ),
                ],
              ),
      ),
    );
  }
}

class _PipelineBarRow extends StatelessWidget {
  final String label;
  final int count;
  final int total;
  final Color color;

  const _PipelineBarRow({
    required this.label,
    required this.count,
    required this.total,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    final pct = total > 0 ? count / total : 0.0;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          mainAxisAlignment: MainAxisAlignment.spaceBetween,
          children: [
            Expanded(
              child: Text(
                label,
                style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w600),
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
              ),
            ),
            const SizedBox(width: AppSpacing.sm),
            Text('$count / $total', style: AppTypography.bodySmall.copyWith(color: color, fontWeight: FontWeight.w700)),
          ],
        ),
        const SizedBox(height: 6),
        ClipRRect(
          borderRadius: BorderRadius.circular(6),
          child: LinearProgressIndicator(
            value: pct,
            minHeight: 10,
            backgroundColor: color.withValues(alpha: 0.14),
            valueColor: AlwaysStoppedAnimation<Color>(color),
          ),
        ),
      ],
    );
  }
}

class _CircularDeliveryCard extends StatelessWidget {
  final bool isDemo;
  final bool isHindi;
  final Map<String, dynamic>? deliveryStats;

  const _CircularDeliveryCard({
    required this.isDemo,
    required this.isHindi,
    required this.deliveryStats,
  });

  @override
  Widget build(BuildContext context) {
    final totalSent = isDemo ? 482 : ((deliveryStats?['totalSent'] as num?) ?? 0).toInt();
    final delivered = isDemo ? 475 : ((deliveryStats?['delivered'] as num?) ?? 0).toInt();
    final unread = isDemo ? 38 : ((deliveryStats?['unread'] as num?) ?? 0).toInt();
    final failed = isDemo ? 7 : ((deliveryStats?['failed'] as num?) ?? 0).toInt();
    final readDelivered = (delivered - unread).clamp(0, totalSent);

    return _AnalyticsCardShell(
      icon: Icons.campaign_outlined,
      iconColor: context.primaryColor,
      title: isHindi ? 'सूचना वितरण स्वास्थ्य' : 'Circular Delivery Health',
      actionLabel: isHindi ? 'इनबॉक्स' : 'Inbox',
      onAction: () => context.go('/inbox'),
      child: SizedBox(
        height: 190,
        child: totalSent <= 0
            ? Center(
                child: Text(
                  isHindi ? 'आज कोई सूचना नहीं भेजी गई।' : 'No circulars dispatched today.',
                  style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                ),
              )
            : Row(
                children: [
                  Expanded(
                    child: PieChart(
                      PieChartData(
                        centerSpaceRadius: 34,
                        sectionsSpace: 2,
                        sections: [
                          if (readDelivered > 0)
                            PieChartSectionData(
                              value: readDelivered.toDouble(),
                              color: AppColors.success,
                              radius: 26,
                              title: '$readDelivered',
                              titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                            ),
                          if (unread > 0)
                            PieChartSectionData(
                              value: unread.toDouble(),
                              color: AppColors.warning,
                              radius: 24,
                              title: '$unread',
                              titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                            ),
                          if (failed > 0)
                            PieChartSectionData(
                              value: failed.toDouble(),
                              color: AppColors.error,
                              radius: 24,
                              title: '$failed',
                              titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                            ),
                        ],
                      ),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      _LegendDot(color: AppColors.success, label: '${isHindi ? 'पठित' : 'Read'} ($readDelivered)'),
                      const SizedBox(height: 8),
                      _LegendDot(color: AppColors.warning, label: '${isHindi ? 'अपठित' : 'Unread'} ($unread)'),
                      const SizedBox(height: 8),
                      _LegendDot(color: AppColors.error, label: '${isHindi ? 'विफल' : 'Failed'} ($failed)'),
                    ],
                  ),
                ],
              ),
      ),
    );
  }
}

class _LegendDot extends StatelessWidget {
  final Color color;
  final String label;

  const _LegendDot({required this.color, required this.label});

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(
          width: 10,
          height: 10,
          decoration: BoxDecoration(color: color, shape: BoxShape.circle),
        ),
        const SizedBox(width: AppSpacing.sm),
        Text(label, style: AppTypography.bodySmall),
      ],
    );
  }
}

class _QuickAction {
  final IconData icon;
  final String label;
  final Color color;
  final VoidCallback onTap;

  const _QuickAction({
    required this.icon,
    required this.label,
    required this.color,
    required this.onTap,
  });
}

class _QuickActionsBar extends StatelessWidget {
  final List<_QuickAction> actions;

  const _QuickActionsBar({required this.actions});

  @override
  Widget build(BuildContext context) {
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final cardColor = isDark ? AppColors.darkCard : AppColors.card;
    final borderColor = isDark ? AppColors.darkBorder : AppColors.border;

    return LayoutBuilder(
      builder: (context, constraints) {
        final isMobile = constraints.maxWidth < 600;
        final tileWidth = isMobile ? (constraints.maxWidth - AppSpacing.sm) / 2 : null;

        return Wrap(
          spacing: isMobile ? AppSpacing.sm : AppSpacing.md,
          runSpacing: isMobile ? AppSpacing.sm : AppSpacing.md,
          children: actions
              .map(
                (action) => SizedBox(
                  width: tileWidth,
                  child: Material(
                    color: cardColor,
                    borderRadius: BorderRadius.circular(AppRadius.md),
                    child: InkWell(
                      onTap: action.onTap,
                      borderRadius: BorderRadius.circular(AppRadius.md),
                      child: Container(
                        constraints: const BoxConstraints(minHeight: 48),
                        padding: EdgeInsets.symmetric(
                          horizontal: isMobile ? AppSpacing.md : AppSpacing.lg,
                          vertical: AppSpacing.md,
                        ),
                        decoration: BoxDecoration(
                          borderRadius: BorderRadius.circular(AppRadius.md),
                          border: Border.all(color: borderColor),
                        ),
                        child: Row(
                          mainAxisSize: isMobile ? MainAxisSize.max : MainAxisSize.min,
                          children: [
                            Container(
                              padding: const EdgeInsets.all(6),
                              decoration: BoxDecoration(
                                color: action.color.withValues(alpha: 0.14),
                                borderRadius: BorderRadius.circular(AppRadius.sm),
                              ),
                              child: Icon(action.icon, size: 18, color: action.color),
                            ),
                            const SizedBox(width: AppSpacing.sm),
                            Flexible(
                              child: Text(
                                action.label,
                                style: AppTypography.bodyMedium.copyWith(
                                  fontWeight: FontWeight.w600,
                                  fontSize: isMobile ? 13 : null,
                                ),
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                              ),
                            ),
                          ],
                        ),
                      ),
                    ),
                  ),
                ),
              )
              .toList(),
        );
      },
    );
  }
}
