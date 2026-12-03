import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../../messaging/state/notification_providers.dart';
import '../../search/presentation/omni_search_dialog.dart';

class ShellScreen extends ConsumerStatefulWidget {
  final Widget child;

  const ShellScreen({super.key, required this.child});

  @override
  ConsumerState<ShellScreen> createState() => _ShellScreenState();
}

class _ShellScreenState extends ConsumerState<ShellScreen> {
  Future<void> _triggerSync() async {
    final syncManager = ref.read(syncManagerProvider);
    try {
      final count = await syncManager.synchronize();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(count > 0 ? 'Synced $count offline record(s).' : 'All records are up to date.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (_) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Server unreachable. Changes remain safely queued offline.'),
          backgroundColor: AppColors.warning,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final auth = ref.watch(authProvider);
    final isParent = auth.isParent;
    final isTeacher = auth.isTeacher;
    final syncManager = ref.watch(syncManagerProvider);
    final pendingSyncCount = ref.watch(pendingSyncCountProvider).valueOrNull ?? syncManager.pendingCount;
    final unreadNotifications = ref.watch(notificationCenterProvider.select((s) => s.unreadCount));
    final locale = ref.watch(localeProvider);
    final isHindi = locale.languageCode == 'hi';

    ref.listen<InboxNotification?>(incomingNotificationProvider, (prev, next) {
      if (next == null || prev?.deliveryId == next.deliveryId || !mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          behavior: SnackBarBehavior.floating,
          backgroundColor: next.isCritical ? AppColors.error : AppColors.primary,
          content: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(next.title, style: const TextStyle(fontWeight: FontWeight.bold, color: Colors.white)),
              Text(next.body, maxLines: 2, overflow: TextOverflow.ellipsis, style: const TextStyle(color: Colors.white)),
            ],
          ),
          action: SnackBarAction(
            label: 'View',
            textColor: Colors.white,
            onPressed: () {
              final route = next.targetRoute;
              context.go((route != null && route.isNotEmpty) ? route : '/inbox');
            },
          ),
        ),
      );
    });

    final routes = isParent
        ? const ['/parent', '/homework', '/leave', '/fees', '/calendar', '/inbox', '/settings']
        : isTeacher
            ? const ['/teacher', '/staff-attendance', '/attendance', '/marks/entry', '/homework', '/leave', '/timetable', '/calendar', '/session-closeout', '/inbox']
            : const ['/dashboard', '/students', '/staff-board', '/payroll', '/session-closeout', '/master-data', '/timetable', '/calendar', '/marks/approval', '/fees', '/inbox', '/settings'];

    final destinations = isParent
        ? [
            NavigationDestinationItem(
              icon: Icons.family_restroom_outlined,
              selectedIcon: Icons.family_restroom,
              label: l10n.myChildTab,
            ),
            NavigationDestinationItem(
              icon: Icons.menu_book_outlined,
              selectedIcon: Icons.menu_book,
              label: l10n.homeworkTab,
            ),
            NavigationDestinationItem(
              icon: Icons.event_busy_outlined,
              selectedIcon: Icons.event_busy,
              label: l10n.leaveTab,
            ),
            NavigationDestinationItem(
              icon: Icons.currency_rupee,
              selectedIcon: Icons.currency_rupee,
              label: l10n.feesTab,
            ),
            NavigationDestinationItem(
              icon: Icons.calendar_month_outlined,
              selectedIcon: Icons.calendar_month,
              label: 'Calendar',
            ),
            NavigationDestinationItem(
              icon: Icons.inbox_outlined,
              selectedIcon: Icons.inbox,
              label: l10n.inboxTab,
            ),
            NavigationDestinationItem(
              icon: Icons.settings_outlined,
              selectedIcon: Icons.settings,
              label: l10n.settingsTab,
            ),
          ]
        : isTeacher
            ? [
                NavigationDestinationItem(
                  icon: Icons.class_outlined,
                  selectedIcon: Icons.class_,
                  label: 'My Classes',
                ),
                NavigationDestinationItem(
                  icon: Icons.location_on_outlined,
                  selectedIcon: Icons.location_on,
                  label: 'My Check-In',
                ),
                NavigationDestinationItem(
                  icon: Icons.fact_check_outlined,
                  selectedIcon: Icons.fact_check,
                  label: l10n.attendanceTab,
                ),
                NavigationDestinationItem(
                  icon: Icons.edit_note_outlined,
                  selectedIcon: Icons.edit_note,
                  label: l10n.marksTab,
                ),
                NavigationDestinationItem(
                  icon: Icons.menu_book_outlined,
                  selectedIcon: Icons.menu_book,
                  label: l10n.homeworkTab,
                ),
                NavigationDestinationItem(
                  icon: Icons.event_busy_outlined,
                  selectedIcon: Icons.event_busy,
                  label: l10n.leaveTab,
                ),
                NavigationDestinationItem(
                  icon: Icons.table_chart_outlined,
                  selectedIcon: Icons.table_chart,
                  label: 'Timetable',
                ),
                NavigationDestinationItem(
                  icon: Icons.calendar_month_outlined,
                  selectedIcon: Icons.calendar_month,
                  label: 'Calendar',
                ),
                NavigationDestinationItem(
                  icon: Icons.school_outlined,
                  selectedIcon: Icons.school,
                  label: 'Closeout',
                ),
                NavigationDestinationItem(
                  icon: Icons.inbox_outlined,
                  selectedIcon: Icons.inbox,
                  label: l10n.inboxTab,
                ),
              ]
            : [
                NavigationDestinationItem(
                  icon: Icons.dashboard_outlined,
                  selectedIcon: Icons.dashboard,
                  label: l10n.dashboardTab,
                ),
                NavigationDestinationItem(
                  icon: Icons.people_alt_outlined,
                  selectedIcon: Icons.people_alt,
                  label: 'Students',
                ),
                NavigationDestinationItem(
                  icon: Icons.badge_outlined,
                  selectedIcon: Icons.badge,
                  label: 'Staff Board',
                ),
                NavigationDestinationItem(
                  icon: Icons.payments_outlined,
                  selectedIcon: Icons.payments,
                  label: 'Payroll',
                ),
                NavigationDestinationItem(
                  icon: Icons.school_outlined,
                  selectedIcon: Icons.school,
                  label: 'Closeout',
                ),
                NavigationDestinationItem(
                  icon: Icons.hub_outlined,
                  selectedIcon: Icons.hub,
                  label: 'Master Data',
                ),
                NavigationDestinationItem(
                  icon: Icons.table_chart_outlined,
                  selectedIcon: Icons.table_chart,
                  label: 'Timetable',
                ),
                NavigationDestinationItem(
                  icon: Icons.calendar_month_outlined,
                  selectedIcon: Icons.calendar_month,
                  label: 'Calendar',
                ),
                NavigationDestinationItem(
                  icon: Icons.verified_outlined,
                  selectedIcon: Icons.verified,
                  label: 'Approvals',
                ),
                NavigationDestinationItem(
                  icon: Icons.currency_rupee,
                  selectedIcon: Icons.currency_rupee,
                  label: l10n.feesTab,
                ),
                NavigationDestinationItem(
                  icon: Icons.inbox_outlined,
                  selectedIcon: Icons.inbox,
                  label: l10n.inboxTab,
                ),
                NavigationDestinationItem(
                  icon: Icons.settings_outlined,
                  selectedIcon: Icons.settings,
                  label: l10n.settingsTab,
                ),
              ];

    final location = GoRouterState.of(context).matchedLocation;
    int selectedIndex = 0;
    for (int i = 0; i < routes.length; i++) {
      final r = routes[i];
      if (location == r || (r != '/' && location.startsWith(r))) {
        selectedIndex = i;
        break;
      }
    }

    return CallbackShortcuts(
      bindings: {
        const SingleActivator(LogicalKeyboardKey.keyK, control: true): () => OmniSearchDialog.show(context),
        const SingleActivator(LogicalKeyboardKey.keyK, meta: true): () => OmniSearchDialog.show(context),
      },
      child: Focus(
        autofocus: true,
        child: ResponsiveScaffold(
          selectedIndex: selectedIndex,
          onDestinationSelected: (index) {
            if (index >= 0 && index < routes.length) {
              context.go(routes[index]);
            }
          },
          destinations: destinations,
          appBar: AppBar(
            titleSpacing: MediaQuery.sizeOf(context).width < 600 ? 0 : null,
            title: Row(
              children: [
                Icon(Icons.school, color: AppColors.primary, size: MediaQuery.sizeOf(context).width < 600 ? 20 : 24),
                SizedBox(width: MediaQuery.sizeOf(context).width < 600 ? 6 : 8),
                Flexible(
                  child: Text(
                    l10n.appTitle,
                    style: MediaQuery.sizeOf(context).width < 600
                        ? AppTypography.titleLarge.copyWith(fontSize: 18)
                        : AppTypography.titleLarge,
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
                if (MediaQuery.sizeOf(context).width >= 600) ...[
                  const SizedBox(width: 10),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                    decoration: BoxDecoration(
                      color: AppColors.primary.withValues(alpha: 0.1),
                      borderRadius: BorderRadius.circular(AppRadius.pill),
                    ),
                    child: Text(
                      isParent ? 'Parent' : (isTeacher ? 'Teacher' : 'Principal'),
                      style: const TextStyle(
                        fontSize: 11,
                        fontWeight: FontWeight.w600,
                        color: AppColors.primary,
                      ),
                    ),
                  ),
                ],
              ],
            ),
            actions: [
              // Global Omni-Search Trigger (Responsive: icon on mobile, pill on tablet/desktop)
              if (MediaQuery.sizeOf(context).width < 768)
                IconButton(
                  tooltip: 'Search',
                  visualDensity: VisualDensity.compact,
                  padding: EdgeInsets.zero,
                  constraints: const BoxConstraints(minWidth: 34, minHeight: 36),
                  icon: const Icon(Icons.search, size: 20),
                  onPressed: () => OmniSearchDialog.show(context),
                )
              else
                Padding(
                  padding: const EdgeInsets.symmetric(vertical: 8, horizontal: 4),
                  child: InkWell(
                    onTap: () => OmniSearchDialog.show(context),
                    borderRadius: BorderRadius.circular(8),
                    child: Container(
                      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                      decoration: BoxDecoration(
                        color: AppColors.surface,
                        borderRadius: BorderRadius.circular(8),
                        border: Border.all(color: AppColors.divider),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          const Icon(Icons.search, size: 18, color: AppColors.textSecondary),
                          const SizedBox(width: 6),
                          const Text(
                            'Search anything...',
                            style: TextStyle(fontSize: 12, color: AppColors.textMuted),
                          ),
                          const SizedBox(width: 8),
                          Container(
                            padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 2),
                            decoration: BoxDecoration(
                              color: AppColors.background,
                              borderRadius: BorderRadius.circular(4),
                              border: Border.all(color: AppColors.border),
                            ),
                            child: const Text(
                              'Ctrl+K',
                              style: TextStyle(fontSize: 10, fontWeight: FontWeight.bold, color: AppColors.textSecondary),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              TextButton(
                style: TextButton.styleFrom(
                  visualDensity: VisualDensity.compact,
                  padding: const EdgeInsets.symmetric(horizontal: 6),
                  minimumSize: const Size(32, 36),
                  tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                ),
                onPressed: () {
                  ref.read(localeProvider.notifier).setLanguageCode(isHindi ? 'en' : 'hi');
                },
                child: Text(isHindi ? 'EN' : 'हिं'),
              ),
              IconButton(
                tooltip: l10n.inboxTab,
                visualDensity: VisualDensity.compact,
                padding: EdgeInsets.zero,
                constraints: const BoxConstraints(minWidth: 34, minHeight: 36),
                onPressed: () => context.go('/inbox'),
                icon: Badge(
                  isLabelVisible: unreadNotifications > 0,
                  label: Text(unreadNotifications > 99 ? '99+' : '$unreadNotifications'),
                  child: const Icon(Icons.notifications_outlined, size: 20),
                ),
              ),
              Padding(
                padding: const EdgeInsets.symmetric(horizontal: 2),
                child: OfflineBadge(
                  pendingSyncCount: pendingSyncCount,
                  isOffline: false,
                  onSyncTap: _triggerSync,
                ),
              ),
              IconButton(
                tooltip: 'Sign out',
                visualDensity: VisualDensity.compact,
                padding: EdgeInsets.zero,
                constraints: const BoxConstraints(minWidth: 34, minHeight: 36),
                icon: const Icon(Icons.logout, size: 20),
                onPressed: () => ref.read(authProvider.notifier).logout(),
              ),
            ],
          ),
          body: widget.child,
        ),
      ),
    );
  }
}
