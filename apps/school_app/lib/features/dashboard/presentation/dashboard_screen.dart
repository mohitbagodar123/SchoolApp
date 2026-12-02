import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../core/state/app_providers.dart';

class DashboardScreen extends ConsumerStatefulWidget {
  const DashboardScreen({super.key});

  @override
  ConsumerState<DashboardScreen> createState() => _DashboardScreenState();
}

class _DashboardScreenState extends ConsumerState<DashboardScreen> {
  Map<String, dynamic>? _dashboard;
  Map<String, dynamic>? _feeSummary;
  bool _loading = false;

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
      final results = await Future.wait([dashFuture, feeFuture]);
      if (!mounted) return;
      setState(() {
        _dashboard = results[0];
        _feeSummary = results[1].isEmpty ? null : results[1];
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
    final isDemo = auth.isDemoMode;

    final att = _dashboard?['attendanceToday'] as Map<String, dynamic>?;
    final missing = (_dashboard?['missingAttendanceSections'] as List<dynamic>?) ?? [];
    final pendingMarks = _dashboard?['pendingMarkSheets'] as Map<String, dynamic>?;
    final deliveries = _dashboard?['deliveryStatsToday'] as Map<String, dynamic>?;

    final attPct = isDemo ? '94.2%' : '${((att?['attendancePercentage'] as num?) ?? 0).toStringAsFixed(1)}%';
    final attSub = isDemo
        ? '1,120 of 1,189 present'
        : '${att?['presentCount'] ?? 0} of ${att?['totalStudents'] ?? 0} present';

    final submittedCount = isDemo ? 2 : ((pendingMarks?['submittedCount'] as num?) ?? 0).toInt();
    final unpublishedCount = isDemo
        ? 3
        : ((pendingMarks?['draftCount'] as num?) ?? 0).toInt() +
            submittedCount +
            ((pendingMarks?['approvedCount'] as num?) ?? 0).toInt();
    final marksSub = isDemo
        ? 'Term 1 • 2 awaiting approval'
        : '${pendingMarks?['draftCount'] ?? 0} draft • $submittedCount submitted • ${pendingMarks?['approvedCount'] ?? 0} approved';

    final sentTotal = ((deliveries?['totalSent'] as num?) ?? 0).toInt();
    final deliveredTotal = ((deliveries?['delivered'] as num?) ?? 0).toInt();
    final deliveryPct = sentTotal > 0 ? '${(deliveredTotal * 100 / sentTotal).toStringAsFixed(1)}%' : '100%';
    final deliverySub = isDemo ? '475 of 482 delivered' : '$deliveredTotal of $sentTotal delivered today';

    final outstanding = ((_feeSummary?['totalOutstanding'] as num?) ?? 0).toDouble();
    final collected = ((_feeSummary?['totalCollected'] as num?) ?? 0).toDouble();
    final feeValue = isDemo ? '₹12.4L' : '₹${collected.toStringAsFixed(0)}';
    final feeSub = isDemo ? '₹1.8L pending dues' : '₹${outstanding.toStringAsFixed(0)} pending dues';

    return SingleChildScrollView(
      padding: const EdgeInsets.all(AppSpacing.xl),
      child: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 1280),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              // 1. Compact Executive Header
              Row(
                crossAxisAlignment: CrossAxisAlignment.center,
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            const Flexible(
                              child: Text(
                                'Principal Overview',
                                style: AppTypography.displayLarge,
                                overflow: TextOverflow.ellipsis,
                              ),
                            ),
                            const SizedBox(width: AppSpacing.md),
                            Container(
                              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                              decoration: BoxDecoration(
                                color: AppColors.primary.withValues(alpha: 0.1),
                                borderRadius: BorderRadius.circular(AppRadius.pill),
                              ),
                              child: const Text(
                                'AY 2026–27',
                                style: TextStyle(
                                  fontSize: 12,
                                  fontWeight: FontWeight.w600,
                                  color: AppColors.primary,
                                ),
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 4),
                        Text(
                          isDemo
                              ? 'Delhi Public School (Offline Preview)'
                              : 'Delhi Public School • ${auth.identifier ?? ''}',
                          style: AppTypography.bodyMedium.copyWith(color: AppColors.textMuted),
                        ),
                      ],
                    ),
                  ),
                  Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      IconButton.outlined(
                        tooltip: Theme.of(context).brightness == Brightness.dark
                            ? 'Switch to Light Mode'
                            : 'Switch to Dark Mode',
                        onPressed: () => ref.read(themeModeProvider.notifier).toggle(),
                        icon: Icon(
                          Theme.of(context).brightness == Brightness.dark
                              ? LucideIcons.sun
                              : LucideIcons.moon,
                          size: 18,
                        ),
                      ),
                      const SizedBox(width: AppSpacing.sm),
                      FilledButton.tonalIcon(
                        onPressed: _loading ? null : _loadMetrics,
                        icon: _loading
                            ? const AppLoader.inline(size: 16)
                            : const Icon(LucideIcons.refreshCw, size: 16),
                        label: const Text('Refresh'),
                      ),
                    ],
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.xl),

              // 2. Actionable Alerts Strip
              if (missing.isNotEmpty || submittedCount > 0) ...[
                Wrap(
                  spacing: AppSpacing.md,
                  runSpacing: AppSpacing.md,
                  children: [
                    if (missing.isNotEmpty)
                      _AlertBanner(
                        color: AppColors.warning,
                        icon: Icons.warning_amber_rounded,
                        title: 'Missing Morning Attendance (${missing.length} sections)',
                        subtitle: missing.map((m) => '${m['className']} ${m['sectionName']}').join(' • '),
                        actionLabel: 'Review',
                        onTap: () => context.go('/attendance'),
                      ),
                    if (submittedCount > 0)
                      _AlertBanner(
                        color: AppColors.primary,
                        icon: Icons.verified_outlined,
                        title: '$submittedCount Mark Sheet(s) Awaiting Approval',
                        subtitle: 'Submitted by faculty and ready for Principal sign-off',
                        actionLabel: 'Approve',
                        onTap: () => context.go('/marks/approval'),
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
                        title: 'Attendance Today',
                        value: attPct,
                        subtitle: attSub,
                        icon: Icons.fact_check_outlined,
                        accentColor: AppColors.success,
                        onTap: () => context.go('/attendance'),
                      ),
                      _KpiCard(
                        width: cardWidth,
                        title: 'Pending Mark Sheets',
                        value: '$unpublishedCount',
                        subtitle: marksSub,
                        icon: Icons.edit_note,
                        accentColor: AppColors.warning,
                        onTap: () => context.go('/marks/approval'),
                      ),
                      _KpiCard(
                        width: cardWidth,
                        title: 'Circular Delivery',
                        value: deliveryPct,
                        subtitle: deliverySub,
                        icon: Icons.campaign_outlined,
                        accentColor: AppColors.primary,
                        onTap: () => context.go('/inbox'),
                      ),
                      _KpiCard(
                        width: cardWidth,
                        title: 'Fees Collected',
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
              const SizedBox(height: AppSpacing.xxl),

              // 3b. Visual Analytics (fl_chart)
              const _DashboardAnalyticsRow()
                  .animate()
                  .fadeIn(duration: 320.ms, delay: 80.ms)
                  .slideY(begin: 0.04, end: 0, duration: 320.ms),
              const SizedBox(height: AppSpacing.xxl),

              // 4. Categorized Command Center (replaces old 17-chip dump + duplicate cards)
              const Text('School Operations Center', style: AppTypography.titleLarge),
              const SizedBox(height: AppSpacing.md),
              LayoutBuilder(
                builder: (context, constraints) {
                  final cols = constraints.maxWidth >= 980 ? 3 : 1;
                  final cardWidth = (constraints.maxWidth - (cols - 1) * AppSpacing.lg) / cols;

                  return Wrap(
                    spacing: AppSpacing.lg,
                    runSpacing: AppSpacing.lg,
                    children: [
                      _CommandGroupCard(
                        width: cardWidth,
                        title: 'Daily Operations',
                        subtitle: 'Attendance, leaves & circulars',
                        icon: Icons.bolt_outlined,
                        accentColor: AppColors.primary,
                        items: [
                          _CommandItem(Icons.fact_check_outlined, 'Take Attendance', 'Mark daily class roll call', () => context.push('/attendance/take')),
                          _CommandItem(Icons.calendar_month_outlined, 'Attendance History', 'Monthly register & trends', () => context.push('/attendance/history')),
                          _CommandItem(Icons.event_busy_outlined, 'Leave Requests', 'Approve or review absences', () => context.push('/leave')),
                          _CommandItem(Icons.campaign_outlined, 'Compose Announcement', 'Send school or class notice', () => context.push('/compose')),
                          _CommandItem(Icons.inbox_outlined, 'Messages & Inbox', 'View all circulars', () => context.push('/inbox')),
                        ],
                      ),
                      _CommandGroupCard(
                        width: cardWidth,
                        title: 'Academics & Records',
                        subtitle: 'Students, exams & schedules',
                        icon: Icons.school_outlined,
                        accentColor: AppColors.secondary,
                        items: [
                          _CommandItem(Icons.people_alt_outlined, 'Student Directory (360°)', 'Profiles, guardians & admissions', () => context.push('/students')),
                          _CommandItem(Icons.verified_outlined, 'Approve Mark Sheets', 'Review & publish exam results', () => context.push('/marks/approval')),
                          _CommandItem(Icons.menu_book_outlined, 'Homework Diary', 'Track class assignments', () => context.push('/homework')),
                          _CommandItem(Icons.table_chart_outlined, 'Timetable & Proxy', 'Schedules & teacher substitutions', () => context.push('/timetable')),
                          _CommandItem(Icons.badge_outlined, 'Admit & ID Cards', 'Hall tickets & student IDs', () => context.push('/admit-cards')),
                        ],
                      ),
                      _CommandGroupCard(
                        width: cardWidth,
                        title: 'Finance & Setup',
                        subtitle: 'Fees, staff & school config',
                        icon: Icons.tune_outlined,
                        accentColor: AppColors.success,
                        items: [
                          _CommandItem(Icons.currency_rupee, 'Fee Ledger & UPI', 'Invoices, receipts & reminders', () => context.push('/fees')),
                          _CommandItem(Icons.hub_outlined, 'Master Data Hub', 'Staff, classes, subjects & exams', () => context.push('/master-data')),
                          _CommandItem(Icons.cloud_upload_outlined, 'CSV Import & Feed', 'Bulk upload students & staff', () => context.push('/admin/import')),
                          _CommandItem(Icons.apartment_outlined, 'School Onboarding', 'Setup academic structure', () => context.push('/admin/onboard')),
                          _CommandItem(Icons.settings_outlined, 'School Settings', 'Cut-off time, SMS & language', () => context.push('/settings')),
                        ],
                      ),
                    ],
                  );
                },
              ),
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
                Text(subtitle, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary)),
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
                      Text(
                        widget.title,
                        style: AppTypography.bodySmall.copyWith(
                          color: isDark ? AppColors.darkTextSecondary : AppColors.textSecondary,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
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

class _DashboardAnalyticsRow extends StatelessWidget {
  const _DashboardAnalyticsRow();

  @override
  Widget build(BuildContext context) {
    return LayoutBuilder(
      builder: (context, constraints) {
        final isWide = constraints.maxWidth >= 860;
        if (isWide) {
          return Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: const [
              Expanded(flex: 3, child: _AttendanceTrendCard()),
              SizedBox(width: AppSpacing.lg),
              Expanded(flex: 2, child: _FeeBreakdownCard()),
            ],
          );
        }
        return const Column(
          children: [
            _AttendanceTrendCard(),
            SizedBox(height: AppSpacing.lg),
            _FeeBreakdownCard(),
          ],
        );
      },
    );
  }
}

class _AttendanceTrendCard extends StatelessWidget {
  const _AttendanceTrendCard();

  static const _days = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
  static const _values = [93.2, 94.8, 91.5, 95.1, 94.2, 89.6];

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
                const Icon(LucideIcons.barChart3, size: 18, color: AppColors.primaryLight),
                const SizedBox(width: AppSpacing.sm),
                Text(
                  'Weekly Attendance Trend (%)',
                  style: AppTypography.titleMedium.copyWith(
                    color: isDark ? AppColors.darkTextPrimary : AppColors.textPrimary,
                  ),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.lg),
            SizedBox(
              height: 180,
              child: BarChart(
                BarChartData(
                  maxY: 100,
                  minY: 75,
                  gridData: FlGridData(
                    show: true,
                    drawVerticalLine: false,
                    horizontalInterval: 5,
                    getDrawingHorizontalLine: (_) => FlLine(
                      color: (isDark ? AppColors.darkBorder : AppColors.divider),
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
                        reservedSize: 34,
                        interval: 5,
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
                          if (idx < 0 || idx >= _days.length) return const SizedBox.shrink();
                          return Padding(
                            padding: const EdgeInsets.only(top: 6),
                            child: Text(_days[idx], style: AppTypography.bodySmall),
                          );
                        },
                      ),
                    ),
                  ),
                  barGroups: List.generate(_values.length, (i) {
                    return BarChartGroupData(
                      x: i,
                      barRods: [
                        BarChartRodData(
                          toY: _values[i],
                          width: 22,
                          color: i == 4 ? AppColors.success : AppColors.primaryLight,
                          borderRadius: const BorderRadius.vertical(top: Radius.circular(6)),
                        ),
                      ],
                    );
                  }),
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _FeeBreakdownCard extends StatelessWidget {
  const _FeeBreakdownCard();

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
                const Icon(LucideIcons.pieChart, size: 18, color: AppColors.secondary),
                const SizedBox(width: AppSpacing.sm),
                Text(
                  'Fee Collection Status',
                  style: AppTypography.titleMedium.copyWith(
                    color: isDark ? AppColors.darkTextPrimary : AppColors.textPrimary,
                  ),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.lg),
            SizedBox(
              height: 180,
              child: Row(
                children: [
                  Expanded(
                    child: PieChart(
                      PieChartData(
                        centerSpaceRadius: 36,
                        sectionsSpace: 3,
                        sections: [
                          PieChartSectionData(
                            value: 74,
                            color: AppColors.success,
                            radius: 26,
                            title: '74%',
                            titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                          ),
                          PieChartSectionData(
                            value: 18,
                            color: AppColors.warning,
                            radius: 24,
                            title: '18%',
                            titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                          ),
                          PieChartSectionData(
                            value: 8,
                            color: AppColors.error,
                            radius: 22,
                            title: '8%',
                            titleStyle: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.bold),
                          ),
                        ],
                      ),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.md),
                  const Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      _LegendDot(color: AppColors.success, label: 'Collected (74%)'),
                      SizedBox(height: AppSpacing.sm),
                      _LegendDot(color: AppColors.warning, label: 'Pending (18%)'),
                      SizedBox(height: AppSpacing.sm),
                      _LegendDot(color: AppColors.error, label: 'Overdue (8%)'),
                    ],
                  ),
                ],
              ),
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

class _CommandItem {
  final IconData icon;
  final String title;
  final String hint;
  final VoidCallback onTap;

  const _CommandItem(this.icon, this.title, this.hint, this.onTap);
}

class _CommandGroupCard extends StatelessWidget {
  final double width;
  final String title;
  final String subtitle;
  final IconData icon;
  final Color accentColor;
  final List<_CommandItem> items;

  const _CommandGroupCard({
    required this.width,
    required this.title,
    required this.subtitle,
    required this.icon,
    required this.accentColor,
    required this.items,
  });

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: width,
      child: Card(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Container(
                    padding: const EdgeInsets.all(8),
                    decoration: BoxDecoration(
                      color: accentColor.withValues(alpha: 0.1),
                      borderRadius: BorderRadius.circular(AppRadius.sm),
                    ),
                    child: Icon(icon, color: accentColor, size: 20),
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(title, style: AppTypography.titleMedium),
                        Text(subtitle, style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted)),
                      ],
                    ),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.md),
              const Divider(),
              const SizedBox(height: AppSpacing.xs),
              ...items.map(
                (item) => InkWell(
                  onTap: item.onTap,
                  borderRadius: BorderRadius.circular(AppRadius.sm),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(vertical: 10, horizontal: 6),
                    child: Row(
                      children: [
                        Icon(item.icon, size: 18, color: AppColors.textSecondary),
                        const SizedBox(width: AppSpacing.md),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(item.title, style: AppTypography.bodyMedium.copyWith(fontWeight: FontWeight.w500)),
                              Text(item.hint, style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted)),
                            ],
                          ),
                        ),
                        const Icon(Icons.chevron_right, size: 18, color: AppColors.textMuted),
                      ],
                    ),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
