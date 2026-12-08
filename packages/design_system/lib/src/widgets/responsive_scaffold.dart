import 'package:flutter/material.dart';
import 'package:lucide_icons_flutter/lucide_icons.dart';
import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';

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

class ResponsiveScaffold extends StatefulWidget {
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
  State<ResponsiveScaffold> createState() => _ResponsiveScaffoldState();
}

class _ResponsiveScaffoldState extends State<ResponsiveScaffold> {
  bool _sidebarExpanded = true;

  @override
  Widget build(BuildContext context) {
    final width = MediaQuery.sizeOf(context).width;
    final isDesktopOrTablet = width >= 768;
    final canExtend = width >= 1200;
    final theme = Theme.of(context);
    final isDark = theme.brightness == Brightness.dark;
    final surfaceColor = isDark ? AppColors.darkSurface : AppColors.surface;
    final borderColor = isDark ? AppColors.darkBorder : AppColors.border;
    final primaryColor = isDark ? AppColors.primaryLight : AppColors.primary;

    if (isDesktopOrTablet) {
      final safeIndex = (widget.selectedIndex >= 0 && widget.selectedIndex < widget.destinations.length)
          ? widget.selectedIndex
          : 0;
      final isExtended = canExtend && _sidebarExpanded;

      return Scaffold(
        appBar: widget.appBar,
        body: Row(
          children: [
            LayoutBuilder(
              builder: (context, constraints) => SingleChildScrollView(
                child: ConstrainedBox(
                  constraints: BoxConstraints(minHeight: constraints.maxHeight),
                  child: IntrinsicHeight(
                    child: NavigationRail(
                      extended: isExtended,
                      minExtendedWidth: 216,
                      selectedIndex: safeIndex,
                      onDestinationSelected: widget.onDestinationSelected,
                      labelType: isExtended ? NavigationRailLabelType.none : NavigationRailLabelType.all,
                      backgroundColor: surfaceColor,
                      indicatorColor: primaryColor.withValues(alpha: 0.14),
                      leading: canExtend
                          ? Padding(
                              padding: const EdgeInsets.symmetric(
                                horizontal: AppSpacing.sm,
                                vertical: AppSpacing.xs,
                              ),
                              child: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  if (isExtended) ...[
                                    Icon(LucideIcons.graduationCap, color: primaryColor, size: 22),
                                    const SizedBox(width: AppSpacing.sm),
                                    Text(
                                      'Vidyalaya',
                                      style: theme.textTheme.titleMedium?.copyWith(
                                        fontWeight: FontWeight.w700,
                                        color: primaryColor,
                                      ),
                                    ),
                                    const SizedBox(width: AppSpacing.lg),
                                  ],
                                  IconButton(
                                    tooltip: isExtended ? 'Collapse sidebar' : 'Expand sidebar',
                                    icon: Icon(
                                      isExtended ? LucideIcons.panelLeftClose : LucideIcons.panelLeftOpen,
                                      size: 18,
                                    ),
                                    onPressed: () => setState(() => _sidebarExpanded = !_sidebarExpanded),
                                  ),
                                ],
                              ),
                            )
                          : null,
                      destinations: widget.destinations
                          .map((d) => NavigationRailDestination(
                                icon: Icon(d.icon),
                                selectedIcon: Icon(d.selectedIcon, color: primaryColor),
                                label: Text(d.label),
                              ))
                          .toList(),
                    ),
                  ),
                ),
              ),
            ),
            VerticalDivider(thickness: 1, width: 1, color: borderColor),
            Expanded(child: widget.body),
          ],
        ),
        floatingActionButton: widget.floatingActionButton,
      );
    }

    // Mobile layout
    final hasOverflow = widget.destinations.length > 5;
    final mobileDestinations = hasOverflow
        ? [
            ...widget.destinations.take(4).map((d) => NavigationDestination(
                  icon: Icon(d.icon),
                  selectedIcon: Icon(d.selectedIcon, color: primaryColor),
                  label: d.label,
                )),
            NavigationDestination(
              icon: const Icon(LucideIcons.ellipsis),
              selectedIcon: Icon(LucideIcons.ellipsis, color: primaryColor),
              label: 'More',
            ),
          ]
        : widget.destinations
            .map((d) => NavigationDestination(
                  icon: Icon(d.icon),
                  selectedIcon: Icon(d.selectedIcon, color: primaryColor),
                  label: d.label,
                ))
            .toList();

    final mobileSelectedIndex = hasOverflow
        ? (widget.selectedIndex < 4 ? (widget.selectedIndex < 0 ? 0 : widget.selectedIndex) : 4)
        : (widget.selectedIndex >= 0 && widget.selectedIndex < widget.destinations.length ? widget.selectedIndex : 0);

    return Scaffold(
      appBar: widget.appBar,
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
              for (int i = 0; i < widget.destinations.length; i++)
                ListTile(
                  leading: Icon(
                    widget.selectedIndex == i ? widget.destinations[i].selectedIcon : widget.destinations[i].icon,
                    color: widget.selectedIndex == i ? primaryColor : context.textSecondaryColor,
                  ),
                  title: Text(
                    widget.destinations[i].label,
                    style: TextStyle(
                      color: widget.selectedIndex == i ? primaryColor : theme.colorScheme.onSurface,
                      fontWeight: widget.selectedIndex == i ? FontWeight.bold : FontWeight.normal,
                    ),
                  ),
                  selected: widget.selectedIndex == i,
                  selectedTileColor: primaryColor.withValues(alpha: 0.08),
                  onTap: () {
                    Navigator.of(context).pop();
                    widget.onDestinationSelected(i);
                  },
                ),
            ],
          ),
        ),
      ),
      body: widget.body,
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
                    for (int i = 4; i < widget.destinations.length; i++)
                      ListTile(
                        leading: Icon(widget.destinations[i].icon, color: primaryColor),
                        title: Text(widget.destinations[i].label),
                        onTap: () {
                          Navigator.of(ctx).pop();
                          widget.onDestinationSelected(i);
                        },
                      ),
                  ],
                ),
              ),
            );
          } else {
            widget.onDestinationSelected(index);
          }
        },
        backgroundColor: surfaceColor,
        indicatorColor: primaryColor.withValues(alpha: 0.12),
        destinations: mobileDestinations,
      ),
      floatingActionButton: widget.floatingActionButton,
    );
  }
}
