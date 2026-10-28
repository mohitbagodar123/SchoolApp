import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';

class ShellScreen extends StatefulWidget {
  final Widget child;

  const ShellScreen({super.key, required this.child});

  @override
  State<ShellScreen> createState() => _ShellScreenState();
}

class _ShellScreenState extends State<ShellScreen> {
  int _currentIndex = 0;
  final int _pendingSyncCount = 0;
  final bool _isOffline = false;

  static const List<String> _routes = [
    '/dashboard',
    '/attendance',
    '/students',
    '/settings',
  ];

  void _onDestinationSelected(int index) {
    setState(() => _currentIndex = index);
    context.go(_routes[index]);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    final destinations = [
      const NavigationDestinationItem(
        icon: Icons.dashboard_outlined,
        selectedIcon: Icons.dashboard,
        label: 'Dashboard',
      ),
      NavigationDestinationItem(
        icon: Icons.fact_check_outlined,
        selectedIcon: Icons.fact_check,
        label: l10n.attendanceTab,
      ),
      NavigationDestinationItem(
        icon: Icons.people_outline,
        selectedIcon: Icons.people,
        label: l10n.studentsTab,
      ),
      NavigationDestinationItem(
        icon: Icons.settings_outlined,
        selectedIcon: Icons.settings,
        label: l10n.settingsTab,
      ),
    ];

    return ResponsiveScaffold(
      selectedIndex: _currentIndex,
      onDestinationSelected: _onDestinationSelected,
      destinations: destinations,
      appBar: AppBar(
        title: Row(
          children: [
            const Icon(Icons.school, color: AppColors.primary, size: 24),
            const SizedBox(width: 8),
            Text(l10n.appTitle, style: AppTypography.titleLarge),
          ],
        ),
        actions: [
          Padding(
            padding: const EdgeInsets.only(right: 16),
            child: OfflineBadge(
              pendingSyncCount: _pendingSyncCount,
              isOffline: _isOffline,
              onSyncTap: () {
                ScaffoldMessenger.of(context).showSnackBar(
                  const SnackBar(content: Text('Syncing offline records...')),
                );
              },
            ),
          ),
        ],
      ),
      body: widget.child,
    );
  }
}
