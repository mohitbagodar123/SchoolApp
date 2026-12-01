import 'package:flutter/material.dart';
import '../theme/app_colors.dart';

class NavigationDestinationItem {
  final IconData icon;
  final IconData selectedIcon;
  final String label;

  const NavigationDestinationItem({
    required this.icon,
    required this.selectedIcon,
    required this.label,
  });
}

class ResponsiveScaffold extends StatelessWidget {
  final int selectedIndex;
  final ValueChanged<int> onDestinationSelected;
  final List<NavigationDestinationItem> destinations;
  final Widget body;
  final PreferredSizeWidget? appBar;
  final Widget? floatingActionButton;

  const ResponsiveScaffold({
    super.key,
    required this.selectedIndex,
    required this.onDestinationSelected,
    required this.destinations,
    required this.body,
    this.appBar,
    this.floatingActionButton,
  });

  @override
  Widget build(BuildContext context) {
    // Breakpoint: Windows desktop or tablet (>= 768px width)
    final isDesktopOrTablet = MediaQuery.sizeOf(context).width >= 768;

    if (isDesktopOrTablet) {
      final safeIndex = (selectedIndex >= 0 && selectedIndex < destinations.length) ? selectedIndex : 0;
      return Scaffold(
        appBar: appBar,
        body: Row(
          children: [
            LayoutBuilder(
              builder: (context, constraints) => SingleChildScrollView(
                child: ConstrainedBox(
                  constraints: BoxConstraints(minHeight: constraints.maxHeight),
                  child: IntrinsicHeight(
                    child: NavigationRail(
                      selectedIndex: safeIndex,
                      onDestinationSelected: onDestinationSelected,
                      labelType: NavigationRailLabelType.all,
                      backgroundColor: AppColors.surface,
                      indicatorColor: AppColors.primary.withOpacity(0.12),
                      destinations: destinations
                          .map((d) => NavigationRailDestination(
                                icon: Icon(d.icon),
                                selectedIcon: Icon(d.selectedIcon, color: AppColors.primary),
                                label: Text(d.label),
                              ))
                          .toList(),
                    ),
                  ),
                ),
              ),
            ),
            const VerticalDivider(thickness: 1, width: 1, color: AppColors.border),
            Expanded(child: body),
          ],
        ),
        floatingActionButton: floatingActionButton,
      );
    }

    // Mobile layout
    final hasOverflow = destinations.length > 5;
    final mobileDestinations = hasOverflow
        ? [
            ...destinations.take(4).map((d) => NavigationDestination(
                  icon: Icon(d.icon),
                  selectedIcon: Icon(d.selectedIcon, color: AppColors.primary),
                  label: d.label,
                )),
            const NavigationDestination(
              icon: Icon(Icons.more_horiz),
              selectedIcon: Icon(Icons.more_horiz, color: AppColors.primary),
              label: 'More',
            ),
          ]
        : destinations
            .map((d) => NavigationDestination(
                  icon: Icon(d.icon),
                  selectedIcon: Icon(d.selectedIcon, color: AppColors.primary),
                  label: d.label,
                ))
            .toList();

    final mobileSelectedIndex = hasOverflow
        ? (selectedIndex < 4 ? (selectedIndex < 0 ? 0 : selectedIndex) : 4)
        : (selectedIndex >= 0 && selectedIndex < destinations.length ? selectedIndex : 0);

    return Scaffold(
      appBar: appBar,
      drawer: Drawer(
        child: SafeArea(
          child: ListView(
            padding: const EdgeInsets.symmetric(vertical: 8),
            children: [
              const Padding(
                padding: EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                child: Text('Navigation', style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
              ),
              const Divider(),
              for (int i = 0; i < destinations.length; i++)
                ListTile(
                  leading: Icon(
                    selectedIndex == i ? destinations[i].selectedIcon : destinations[i].icon,
                    color: selectedIndex == i ? AppColors.primary : AppColors.textSecondary,
                  ),
                  title: Text(
                    destinations[i].label,
                    style: TextStyle(
                      color: selectedIndex == i ? AppColors.primary : AppColors.textPrimary,
                      fontWeight: selectedIndex == i ? FontWeight.bold : FontWeight.normal,
                    ),
                  ),
                  selected: selectedIndex == i,
                  selectedTileColor: AppColors.primary.withOpacity(0.08),
                  onTap: () {
                    Navigator.of(context).pop();
                    onDestinationSelected(i);
                  },
                ),
            ],
          ),
        ),
      ),
      body: body,
      bottomNavigationBar: NavigationBar(
        selectedIndex: mobileSelectedIndex,
        onDestinationSelected: (index) {
          if (hasOverflow && index == 4) {
            showModalBottomSheet<void>(
              context: context,
              builder: (ctx) => SafeArea(
                child: Wrap(
                  children: [
                    const Padding(
                      padding: EdgeInsets.all(16),
                      child: Text('More Modules', style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
                    ),
                    const Divider(height: 1),
                    for (int i = 4; i < destinations.length; i++)
                      ListTile(
                        leading: Icon(destinations[i].icon, color: AppColors.primary),
                        title: Text(destinations[i].label),
                        onTap: () {
                          Navigator.of(ctx).pop();
                          onDestinationSelected(i);
                        },
                      ),
                  ],
                ),
              ),
            );
          } else {
            onDestinationSelected(index);
          }
        },
        backgroundColor: AppColors.surface,
        indicatorColor: AppColors.primary.withOpacity(0.12),
        destinations: mobileDestinations,
      ),
      floatingActionButton: floatingActionButton,
    );
  }
}
