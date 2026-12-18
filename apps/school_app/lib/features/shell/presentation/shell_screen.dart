import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import 'package:sync_engine/sync_engine.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/widgets/workspace_sub_nav.dart';
import '../../messaging/state/notification_providers.dart';
import '../../help/presentation/widgets/help_drawer.dart';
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
      final attentionCount = syncManager.needsAttentionCount;
      final message = attentionCount > 0
          ? '$count record(s) synced. $attentionCount record(s) need review.'
          : count > 0
              ? 'Synced $count offline record(s).'
              : 'All records are up to date.';
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(message),
          backgroundColor: attentionCount > 0 ? AppColors.warning : AppColors.success,
          action: attentionCount > 0
              ? SnackBarAction(
                  label: 'Review',
                  textColor: Colors.white,
                  onPressed: () => _showSyncReviewDialog(context, syncManager),
                )
              : null,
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

    if (auth.needsSchoolSelection && auth.memberships.length > 1) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (!mounted) return;
        ref.read(authProvider.notifier).dismissSchoolSelection();
        _showSwitchSchoolDialog(context, auth);
      });
    }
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
        ? const ['/parent', '/homework', '/leave', '/concerns', '/fees', '/calendar', '/inbox', '/settings']
        : isTeacher
            ? const ['/teacher', '/attendance', '/marks/entry', '/homework', '/timetable', '/concerns', '/inbox']
            : const ['/dashboard', '/students', '/timetable', '/staff-board', '/fees', '/concerns', '/inbox', '/master-data'];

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
              icon: Icons.support_agent_outlined,
              selectedIcon: Icons.support_agent,
              label: l10n.concernsTab,
            ),
            NavigationDestinationItem(
              icon: Icons.currency_rupee,
              selectedIcon: Icons.currency_rupee,
              label: l10n.feesTab,
            ),
            NavigationDestinationItem(
              icon: Icons.calendar_month_outlined,
              selectedIcon: Icons.calendar_month,
              label: isHindi ? 'कैलेंडर' : 'Calendar',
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
                  label: isHindi ? 'मेरी कक्षाएँ' : 'My Classes',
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
                  icon: Icons.table_chart_outlined,
                  selectedIcon: Icons.table_chart,
                  label: isHindi ? 'समय सारणी' : 'Timetable',
                ),
                NavigationDestinationItem(
                  icon: Icons.support_agent_outlined,
                  selectedIcon: Icons.support_agent,
                  label: l10n.concernsTab,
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
                  label: isHindi ? 'विद्यार्थी' : 'Students',
                ),
                NavigationDestinationItem(
                  icon: Icons.school_outlined,
                  selectedIcon: Icons.school,
                  label: isHindi ? 'शैक्षणिक' : 'Academics',
                ),
                NavigationDestinationItem(
                  icon: Icons.badge_outlined,
                  selectedIcon: Icons.badge,
                  label: isHindi ? 'स्टाफ' : 'Staff',
                ),
                NavigationDestinationItem(
                  icon: Icons.currency_rupee,
                  selectedIcon: Icons.currency_rupee,
                  label: isHindi ? 'वित्त' : 'Finance',
                ),
                NavigationDestinationItem(
                  icon: Icons.support_agent_outlined,
                  selectedIcon: Icons.support_agent,
                  label: l10n.concernsTab,
                ),
                NavigationDestinationItem(
                  icon: Icons.inbox_outlined,
                  selectedIcon: Icons.inbox,
                  label: l10n.inboxTab,
                ),
                NavigationDestinationItem(
                  icon: Icons.tune_outlined,
                  selectedIcon: Icons.tune,
                  label: isHindi ? 'सेटअप' : 'Setup',
                ),
              ];

    final location = GoRouterState.of(context).matchedLocation;
    final selectedIndex = _resolveSelectedIndex(
      location: location,
      routes: routes,
      isParent: isParent,
      isTeacher: isTeacher,
    );
    final subNavItems = _resolveWorkspaceSubNav(
      location: location,
      isParent: isParent,
      isTeacher: isTeacher,
      isHindi: isHindi,
      l10n: l10n,
    );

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
                Icon(Icons.school, color: context.primaryColor, size: MediaQuery.sizeOf(context).width < 600 ? 20 : 24),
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
                      color: context.primaryColor.withValues(alpha: 0.12),
                      borderRadius: BorderRadius.circular(AppRadius.pill),
                    ),
                    child: Text(
                      isParent ? 'Parent' : (isTeacher ? 'Teacher' : 'Principal'),
                      style: TextStyle(
                        fontSize: 11,
                        fontWeight: FontWeight.w600,
                        color: context.primaryColor,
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
                  constraints: const BoxConstraints(minWidth: 36, minHeight: 40),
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
                        color: context.cardColor,
                        borderRadius: BorderRadius.circular(8),
                        border: Border.all(color: context.borderColor),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Icon(Icons.search, size: 18, color: context.textSecondaryColor),
                          const SizedBox(width: 6),
                          const Text(
                            'Search anything...',
                            style: TextStyle(fontSize: 12, color: AppColors.textMuted),
                          ),
                          const SizedBox(width: 8),
                          Container(
                            padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 2),
                            decoration: BoxDecoration(
                              color: context.backgroundColor,
                              borderRadius: BorderRadius.circular(4),
                              border: Border.all(color: context.borderColor),
                            ),
                            child: Text(
                              'Ctrl+K',
                              style: TextStyle(fontSize: 10, fontWeight: FontWeight.bold, color: context.textSecondaryColor),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              IconButton(
                tooltip: l10n.inboxTab,
                visualDensity: VisualDensity.compact,
                padding: EdgeInsets.zero,
                constraints: const BoxConstraints(minWidth: 36, minHeight: 40),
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
              if (MediaQuery.sizeOf(context).width < 600)
                PopupMenuButton<String>(
                  tooltip: isHindi ? 'और विकल्प' : 'More options',
                  icon: const Icon(Icons.more_vert, size: 20),
                  onSelected: (value) {
                    switch (value) {
                      case 'lang':
                        ref.read(localeProvider.notifier).setLanguageCode(isHindi ? 'en' : 'hi');
                      case 'theme':
                        ref.read(themeModeProvider.notifier).toggle();
                      case 'help':
                        HelpDrawer.show(context, currentRoute: location);
                      case 'switch_school':
                        _showSwitchSchoolDialog(context, auth);
                      case 'change_pin':
                        _showChangePinDialog(context);
                      case 'logout':
                        ref.read(authProvider.notifier).logout();
                    }
                  },
                  itemBuilder: (ctx) => [
                    PopupMenuItem(
                      value: 'lang',
                      child: ListTile(
                        dense: true,
                        contentPadding: EdgeInsets.zero,
                        leading: const Icon(Icons.translate, size: 18),
                        title: Text(isHindi ? 'Switch to English (EN)' : 'हिन्दी में बदलें (हिं)'),
                      ),
                    ),
                    PopupMenuItem(
                      value: 'theme',
                      child: ListTile(
                        dense: true,
                        contentPadding: EdgeInsets.zero,
                        leading: Icon(context.isDarkMode ? LucideIcons.sun : LucideIcons.moon, size: 18),
                        title: Text(
                          context.isDarkMode
                              ? (isHindi ? 'लाइट मोड' : 'Light Mode')
                              : (isHindi ? 'डार्क मोड' : 'Dark Mode'),
                        ),
                      ),
                    ),
                    PopupMenuItem(
                      value: 'help',
                      child: ListTile(
                        dense: true,
                        contentPadding: EdgeInsets.zero,
                        leading: const Icon(Icons.help_outline, size: 18),
                        title: Text(isHindi ? 'सहायता' : 'Help'),
                      ),
                    ),
                    if (auth.memberships.length > 1)
                      const PopupMenuItem(
                        value: 'switch_school',
                        child: ListTile(
                          dense: true,
                          contentPadding: EdgeInsets.zero,
                          leading: Icon(Icons.apartment_outlined, size: 18),
                          title: Text('Switch school'),
                        ),
                      ),
                    if (isParent)
                      const PopupMenuItem(
                        value: 'change_pin',
                        child: ListTile(
                          dense: true,
                          contentPadding: EdgeInsets.zero,
                          leading: Icon(Icons.pin_outlined, size: 18),
                          title: Text('Change PIN'),
                        ),
                      ),
                    const PopupMenuDivider(),
                    PopupMenuItem(
                      value: 'logout',
                      child: ListTile(
                        dense: true,
                        contentPadding: EdgeInsets.zero,
                        leading: const Icon(Icons.logout, size: 18, color: AppColors.error),
                        title: Text(
                          isHindi ? 'लॉग आउट' : 'Sign out',
                          style: const TextStyle(color: AppColors.error),
                        ),
                      ),
                    ),
                  ],
                )
              else ...[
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
                  tooltip: context.isDarkMode
                      ? (isHindi ? 'लाइट मोड' : 'Switch to Light Mode')
                      : (isHindi ? 'डार्क मोड' : 'Switch to Dark Mode'),
                  visualDensity: VisualDensity.compact,
                  padding: EdgeInsets.zero,
                  constraints: const BoxConstraints(minWidth: 34, minHeight: 36),
                  onPressed: () => ref.read(themeModeProvider.notifier).toggle(),
                  icon: Icon(
                    context.isDarkMode ? LucideIcons.sun : LucideIcons.moon,
                    size: 19,
                  ),
                ),
                IconButton(
                  tooltip: isHindi ? 'सहायता' : 'Help',
                  visualDensity: VisualDensity.compact,
                  padding: EdgeInsets.zero,
                  constraints: const BoxConstraints(minWidth: 34, minHeight: 36),
                  onPressed: () => HelpDrawer.show(context, currentRoute: location),
                  icon: const Icon(Icons.help_outline, size: 20),
                ),
                if (auth.memberships.length > 1)
                  IconButton(
                    tooltip: 'Switch school',
                    visualDensity: VisualDensity.compact,
                    padding: EdgeInsets.zero,
                    constraints: const BoxConstraints(minWidth: 34, minHeight: 36),
                    icon: const Icon(Icons.apartment_outlined, size: 20),
                    onPressed: () => _showSwitchSchoolDialog(context, auth),
                  ),
                if (isParent)
                  IconButton(
                    tooltip: 'Change PIN',
                    visualDensity: VisualDensity.compact,
                    padding: EdgeInsets.zero,
                    constraints: const BoxConstraints(minWidth: 34, minHeight: 36),
                    icon: const Icon(Icons.pin_outlined, size: 20),
                    onPressed: () => _showChangePinDialog(context),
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
            ],
          ),
          body: subNavItems.isEmpty
              ? widget.child
              : Column(
                  children: [
                    WorkspaceSubNav(
                      items: subNavItems,
                      activeRoute: location,
                    ),
                    Expanded(child: widget.child),
                  ],
                ),
        ),
      ),
    );
  }

  int _resolveSelectedIndex({
    required String location,
    required List<String> routes,
    required bool isParent,
    required bool isTeacher,
  }) {
    if (!isParent) {
      if (isTeacher) {
        if (location == '/staff-attendance' ||
            location == '/leave' ||
            location.startsWith('/attendance')) {
          return 1;
        }
        if (location == '/session-closeout' || location.startsWith('/marks')) {
          return 2;
        }
        if (location == '/calendar' || location == '/timetable') {
          return 4;
        }
      } else {
        if (location == '/students' ||
            location == '/certificates' ||
            location == '/session-closeout' ||
            location == '/leave') {
          return 1;
        }
        if (location == '/timetable' ||
            location == '/marks/approval' ||
            location == '/admit-cards' ||
            location == '/calendar' ||
            location == '/homework') {
          return 2;
        }
        if (location == '/staff-board' ||
            location == '/staff-leaves' ||
            location == '/payroll') {
          return 3;
        }
        if (location == '/fees' || location == '/finance/growth') {
          return 4;
        }
        if (location == '/inbox' || location == '/compose') {
          return 5;
        }
        if (location == '/master-data' ||
            location == '/admin/import' ||
            location == '/settings') {
          return 6;
        }
      }
    }

    for (int i = 0; i < routes.length; i++) {
      final r = routes[i];
      if (location == r || (r != '/' && location.startsWith(r))) {
        return i;
      }
    }
    return 0;
  }

  List<WorkspaceSubNavItem> _resolveWorkspaceSubNav({
    required String location,
    required bool isParent,
    required bool isTeacher,
    required bool isHindi,
    required VidyalayaLocalizations l10n,
  }) {
    if (isParent) return const [];

    if (isTeacher) {
      if (location == '/staff-attendance' ||
          location == '/leave' ||
          location.startsWith('/attendance')) {
        return [
          WorkspaceSubNavItem(
            route: '/attendance',
            label: isHindi ? 'कक्षा उपस्थिति' : 'Class Attendance',
            icon: Icons.fact_check_outlined,
          ),
          WorkspaceSubNavItem(
            route: '/staff-attendance',
            label: isHindi ? 'मेरा चेक-इन' : 'My Check-In',
            icon: Icons.location_on_outlined,
          ),
          WorkspaceSubNavItem(
            route: '/leave',
            label: l10n.studentLeavesTab,
            icon: Icons.event_busy_outlined,
          ),
        ];
      }
      if (location == '/session-closeout' || location.startsWith('/marks')) {
        return [
          WorkspaceSubNavItem(
            route: '/marks/entry',
            label: isHindi ? 'अंक प्रविष्टि' : 'Marks Entry',
            icon: Icons.edit_note_outlined,
          ),
          WorkspaceSubNavItem(
            route: '/session-closeout',
            label: isHindi ? 'सत्र समापन' : 'Session Closeout',
            icon: Icons.school_outlined,
          ),
        ];
      }
      if (location == '/timetable' || location == '/calendar') {
        return [
          WorkspaceSubNavItem(
            route: '/timetable',
            label: isHindi ? 'समय सारणी' : 'Timetable',
            icon: Icons.table_chart_outlined,
          ),
          WorkspaceSubNavItem(
            route: '/calendar',
            label: isHindi ? 'कैलेंडर' : 'Calendar',
            icon: Icons.calendar_month_outlined,
          ),
        ];
      }
      return const [];
    }

    // Principal / Admin workspaces
    if (location == '/students' ||
        location == '/certificates' ||
        location == '/session-closeout' ||
        location == '/leave') {
      return [
        WorkspaceSubNavItem(
          route: '/students',
          label: isHindi ? 'विद्यार्थी निर्देशिका' : 'Directory',
          icon: Icons.people_alt_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/certificates',
          label: isHindi ? 'प्रमाण पत्र' : 'Certificates',
          icon: Icons.article_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/session-closeout',
          label: isHindi ? 'सत्र समापन' : 'Session Closeout',
          icon: Icons.school_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/leave',
          label: l10n.studentLeavesTab,
          icon: Icons.event_busy_outlined,
        ),
      ];
    }

    if (location == '/timetable' ||
        location == '/marks/approval' ||
        location == '/admit-cards' ||
        location == '/calendar' ||
        location == '/homework') {
      return [
        WorkspaceSubNavItem(
          route: '/timetable',
          label: isHindi ? 'समय सारणी व प्रॉक्सी' : 'Timetable & Proxy',
          icon: Icons.table_chart_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/marks/approval',
          label: isHindi ? 'अंक अनुमोदन' : 'Marks Approval',
          icon: Icons.verified_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/admit-cards',
          label: isHindi ? 'कार्ड व रिपोर्ट' : 'Cards & Reports',
          icon: Icons.badge_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/calendar',
          label: isHindi ? 'कैलेंडर' : 'Calendar',
          icon: Icons.calendar_month_outlined,
        ),
      ];
    }

    if (location == '/staff-board' ||
        location == '/staff-leaves' ||
        location == '/payroll') {
      return [
        WorkspaceSubNavItem(
          route: '/staff-board',
          label: isHindi ? 'स्टाफ उपस्थिति' : 'Staff Board',
          icon: Icons.badge_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/staff-leaves',
          label: l10n.staffLeavesTab,
          icon: Icons.event_available_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/payroll',
          label: isHindi ? 'वेतन' : 'Payroll',
          icon: Icons.payments_outlined,
        ),
      ];
    }

    if (location == '/fees' || location == '/finance/growth') {
      return [
        WorkspaceSubNavItem(
          route: '/fees',
          label: isHindi ? 'शुल्क बहीखाता' : 'Fee Ledger & UPI',
          icon: Icons.currency_rupee,
        ),
        WorkspaceSubNavItem(
          route: '/finance/growth',
          label: isHindi ? 'विकास व व्यय' : 'Growth & Expenses',
          icon: Icons.trending_up,
        ),
      ];
    }

    if (location == '/inbox' || location == '/compose') {
      return [
        WorkspaceSubNavItem(
          route: '/inbox',
          label: l10n.inboxTab,
          icon: Icons.inbox_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/compose',
          label: isHindi ? 'सूचना भेजें' : 'Send Circular',
          icon: Icons.campaign_outlined,
        ),
      ];
    }

    if (location == '/master-data' ||
        location == '/admin/import' ||
        location == '/settings') {
      return [
        WorkspaceSubNavItem(
          route: '/master-data',
          label: isHindi ? 'मास्टर डेटा' : 'Master Data',
          icon: Icons.hub_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/admin/import',
          label: isHindi ? 'CSV आयात' : 'CSV Import',
          icon: Icons.cloud_upload_outlined,
        ),
        WorkspaceSubNavItem(
          route: '/settings',
          label: l10n.settingsTab,
          icon: Icons.settings_outlined,
        ),
      ];
    }

    return const [];
  }

  Future<void> _showSwitchSchoolDialog(BuildContext context, AuthState auth) async {
    await showDialog<void>(
      context: context,
      builder: (dialogCtx) => AlertDialog(
        title: const Text('Select School'),
        content: SizedBox(
          width: 360,
          child: ListView.separated(
            shrinkWrap: true,
            itemCount: auth.memberships.length,
            separatorBuilder: (_, __) => const Divider(height: 1),
            itemBuilder: (_, index) {
              final m = auth.memberships[index];
              final tenantId = m['tenantId']?.toString() ?? '';
              final role = m['role']?.toString() ?? 'Member';
              final isCurrent = tenantId == auth.tenantId;
              final shortId = tenantId.length >= 8 ? tenantId.substring(0, 8) : tenantId;
              return ListTile(
                leading: Icon(
                  isCurrent ? Icons.check_circle : Icons.school_outlined,
                  color: isCurrent ? AppColors.primary : AppColors.textSecondary,
                ),
                title: Text('School ($shortId)', style: const TextStyle(fontWeight: FontWeight.w600)),
                subtitle: Text('Role: $role'),
                selected: isCurrent,
                onTap: () async {
                  Navigator.of(dialogCtx).pop();
                  if (isCurrent || tenantId.isEmpty) return;
                  final ok = await ref.read(authProvider.notifier).switchSchool(tenantId);
                  if (ok && context.mounted) {
                    ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(
                        content: Text('Switched school workspace.'),
                        backgroundColor: AppColors.success,
                      ),
                    );
                  }
                },
              );
            },
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(dialogCtx).pop(),
            child: const Text('Close'),
          ),
        ],
      ),
    );
  }

  Future<void> _showChangePinDialog(BuildContext context) async {
    final currentCtrl = TextEditingController();
    final newCtrl = TextEditingController();
    final confirmCtrl = TextEditingController();

    await showDialog<void>(
      context: context,
      builder: (dialogCtx) {
        final l10n = VidyalayaLocalizations.of(dialogCtx);
        final formKey = GlobalKey<FormState>();
        var submitted = false;
        return StatefulBuilder(
          builder: (dialogCtx, setDlgState) => AlertDialog(
            title: const Text('Change 6-Digit PIN'),
            content: SizedBox(
              width: 340,
              child: Form(
                key: formKey,
                autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    TextFormField(
                      controller: currentCtrl,
                      keyboardType: TextInputType.number,
                      inputFormatters: AppInputFormatters.pin6,
                      obscureText: true,
                      maxLength: 6,
                      validator: AppValidators.pin6(l10n),
                      decoration: const InputDecoration(labelText: 'Current 6-digit PIN *'),
                    ),
                    const SizedBox(height: 8),
                    TextFormField(
                      controller: newCtrl,
                      keyboardType: TextInputType.number,
                      inputFormatters: AppInputFormatters.pin6,
                      obscureText: true,
                      maxLength: 6,
                      validator: AppValidators.pin6(l10n),
                      decoration: const InputDecoration(labelText: 'New 6-digit PIN *'),
                    ),
                    const SizedBox(height: 8),
                    TextFormField(
                      controller: confirmCtrl,
                      keyboardType: TextInputType.number,
                      inputFormatters: AppInputFormatters.pin6,
                      obscureText: true,
                      maxLength: 6,
                      validator: AppValidators.matchesController(l10n, newCtrl),
                      decoration: const InputDecoration(labelText: 'Confirm New PIN *'),
                    ),
                  ],
                ),
              ),
            ),
            actions: [
              TextButton(
                onPressed: () => Navigator.of(dialogCtx).pop(),
                child: const Text('Cancel'),
              ),
              ElevatedButton(
                onPressed: () async {
                  if (!(formKey.currentState?.validate() ?? false)) {
                    setDlgState(() => submitted = true);
                    return;
                  }
                  final cur = currentCtrl.text.trim();
                  final nxt = newCtrl.text.trim();
              final ok = await ref.read(authProvider.notifier).changePin(cur, nxt);
              if (!context.mounted) return;
              if (ok) {
                Navigator.of(dialogCtx).pop();
                ScaffoldMessenger.of(context).showSnackBar(
                  const SnackBar(content: Text('PIN updated successfully!'), backgroundColor: AppColors.success),
                );
              } else {
                final err = ref.read(authProvider).errorMessage ?? 'Unable to update PIN.';
                ScaffoldMessenger.of(context).showSnackBar(
                  SnackBar(content: Text(err), backgroundColor: AppColors.error),
                );
              }
            },
            child: const Text('Update PIN'),
          ),
        ],
      ),
    );
      },
    );

    currentCtrl.dispose();
    newCtrl.dispose();
    confirmCtrl.dispose();
  }

  Future<void> _showSyncReviewDialog(BuildContext context, OfflineSyncManager syncManager) async {
    final items = syncManager.needsAttentionOperations;
    if (items.isEmpty) return;

    await showDialog<void>(
      context: context,
      builder: (dialogCtx) => AlertDialog(
        title: const Text('Sync Records Need Review'),
        content: SizedBox(
          width: 420,
          child: ListView.separated(
            shrinkWrap: true,
            itemCount: items.length,
            separatorBuilder: (_, __) => const Divider(height: 16),
            itemBuilder: (_, idx) {
              final op = items[idx];
              final date = op.payload['date']?.toString();
              return ListTile(
                contentPadding: EdgeInsets.zero,
                leading: const Icon(Icons.error_outline, color: AppColors.error),
                title: Text(date != null ? '${op.type} ($date)' : op.type),
                subtitle: Text(op.lastError ?? 'Rejected by server'),
              );
            },
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(dialogCtx).pop(),
            child: const Text('Close'),
          ),
          FilledButton(
            onPressed: () async {
              await syncManager.discardNeedsAttention();
              if (dialogCtx.mounted) Navigator.of(dialogCtx).pop();
            },
            child: const Text('Discard Failed'),
          ),
        ],
      ),
    );
  }
}
