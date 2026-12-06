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
        ? const ['/parent', '/homework', '/leave', '/fees', '/calendar', '/inbox', '/settings']
        : isTeacher
            ? const ['/teacher', '/staff-attendance', '/attendance', '/marks/entry', '/homework', '/leave', '/timetable', '/calendar', '/session-closeout', '/inbox']
            : const ['/dashboard', '/students', '/certificates', '/staff-board', '/payroll', '/session-closeout', '/master-data', '/timetable', '/calendar', '/marks/approval', '/fees', '/inbox', '/settings'];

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
                  icon: Icons.article_outlined,
                  selectedIcon: Icons.article,
                  label: isHindi ? 'प्रमाण पत्र' : 'Certificates',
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
          ),
          body: widget.child,
        ),
      ),
    );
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
    final sixDigits = RegExp(r'^\d{6}$');

    await showDialog<void>(
      context: context,
      builder: (dialogCtx) => AlertDialog(
        title: const Text('Change 6-Digit PIN'),
        content: SizedBox(
          width: 340,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextField(
                controller: currentCtrl,
                keyboardType: TextInputType.number,
                obscureText: true,
                maxLength: 6,
                decoration: const InputDecoration(labelText: 'Current 6-digit PIN'),
              ),
              const SizedBox(height: 8),
              TextField(
                controller: newCtrl,
                keyboardType: TextInputType.number,
                obscureText: true,
                maxLength: 6,
                decoration: const InputDecoration(labelText: 'New 6-digit PIN'),
              ),
              const SizedBox(height: 8),
              TextField(
                controller: confirmCtrl,
                keyboardType: TextInputType.number,
                obscureText: true,
                maxLength: 6,
                decoration: const InputDecoration(labelText: 'Confirm New PIN'),
              ),
            ],
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(dialogCtx).pop(),
            child: const Text('Cancel'),
          ),
          ElevatedButton(
            onPressed: () async {
              final cur = currentCtrl.text.trim();
              final nxt = newCtrl.text.trim();
              final conf = confirmCtrl.text.trim();
              if (!sixDigits.hasMatch(cur) || !sixDigits.hasMatch(nxt)) {
                ScaffoldMessenger.of(context).showSnackBar(
                  const SnackBar(content: Text('Both PINs must be 6 digits.'), backgroundColor: AppColors.error),
                );
                return;
              }
              if (nxt != conf) {
                ScaffoldMessenger.of(context).showSnackBar(
                  const SnackBar(content: Text('New PINs do not match.'), backgroundColor: AppColors.error),
                );
                return;
              }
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

    currentCtrl.dispose();
    newCtrl.dispose();
    confirmCtrl.dispose();
  }
}
