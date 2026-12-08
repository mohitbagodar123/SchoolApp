import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

class WorkspaceSubNavItem {
  final String route;
  final String label;
  final IconData icon;

  const WorkspaceSubNavItem({
    required this.route,
    required this.label,
    required this.icon,
  });
}

/// Horizontal pill navigation bar for switching between sibling screens
/// inside a consolidated workspace without cluttering the primary rail.
class WorkspaceSubNav extends StatelessWidget {
  final List<WorkspaceSubNavItem> items;
  final String activeRoute;

  const WorkspaceSubNav({
    super.key,
    required this.items,
    required this.activeRoute,
  });

  @override
  Widget build(BuildContext context) {
    final isDark = Theme.of(context).brightness == Brightness.dark;
    final surface = isDark ? AppColors.darkSurface : AppColors.surface;
    final border = isDark ? AppColors.darkBorder : AppColors.border;
    final primary = isDark ? AppColors.primaryLight : AppColors.primary;
    final mutedText = isDark ? AppColors.darkTextSecondary : AppColors.textSecondary;

    return Container(
      width: double.infinity,
      decoration: BoxDecoration(
        color: surface,
        border: Border(bottom: BorderSide(color: border)),
      ),
      padding: const EdgeInsets.symmetric(
        horizontal: AppSpacing.lg,
        vertical: AppSpacing.sm,
      ),
      child: SingleChildScrollView(
        scrollDirection: Axis.horizontal,
        child: Row(
          children: [
            for (int i = 0; i < items.length; i++) ...[
              if (i > 0) const SizedBox(width: AppSpacing.sm),
              _SubNavPill(
                item: items[i],
                selected: activeRoute == items[i].route ||
                    (items[i].route != '/' &&
                        activeRoute.startsWith('${items[i].route}/')),
                primary: primary,
                border: border,
                mutedText: mutedText,
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class _SubNavPill extends StatelessWidget {
  final WorkspaceSubNavItem item;
  final bool selected;
  final Color primary;
  final Color border;
  final Color mutedText;

  const _SubNavPill({
    required this.item,
    required this.selected,
    required this.primary,
    required this.border,
    required this.mutedText,
  });

  @override
  Widget build(BuildContext context) {
    return Material(
      color: selected ? primary.withValues(alpha: 0.12) : Colors.transparent,
      borderRadius: BorderRadius.circular(AppRadius.pill),
      child: InkWell(
        onTap: selected ? null : () => context.go(item.route),
        borderRadius: BorderRadius.circular(AppRadius.pill),
        child: Container(
          constraints: const BoxConstraints(minHeight: 44),
          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(AppRadius.pill),
            border: Border.all(
              color: selected ? primary.withValues(alpha: 0.45) : border,
            ),
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(
                item.icon,
                size: 16,
                color: selected ? primary : mutedText,
              ),
              const SizedBox(width: 6),
              Text(
                item.label,
                style: AppTypography.bodyMedium.copyWith(
                  fontSize: 13,
                  fontWeight: selected ? FontWeight.w600 : FontWeight.w500,
                  color: selected ? primary : mutedText,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
