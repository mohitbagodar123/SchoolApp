import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../../../core/state/app_providers.dart';

class ParentChildSelector extends StatelessWidget {
  final List<Map<String, dynamic>> children;
  final String? selectedChildId;
  final ValueChanged<Map<String, dynamic>> onSelect;
  final EdgeInsetsGeometry padding;

  const ParentChildSelector({
    super.key,
    required this.children,
    required this.selectedChildId,
    required this.onSelect,
    this.padding = const EdgeInsets.fromLTRB(16, 12, 16, 4),
  });

  @override
  Widget build(BuildContext context) {
    if (children.length <= 1) {
      return const SizedBox.shrink();
    }

    final active = resolveSelectedChild(children, selectedChildId);
    final activeId = active == null ? null : childIdOf(active);

    return Padding(
      padding: padding,
      child: SizedBox(
        height: 44,
        child: ListView.separated(
          scrollDirection: Axis.horizontal,
          itemCount: children.length,
          separatorBuilder: (_, __) => const SizedBox(width: 8),
          itemBuilder: (context, index) {
            final child = children[index];
            final id = childIdOf(child);
            final name = childNameOf(child);
            final isSelected = id == activeId;

            return FilterChip(
              selected: isSelected,
              label: Text(name),
              avatar: CircleAvatar(
                backgroundColor: isSelected
                    ? Colors.white
                    : AppColors.primary.withValues(alpha: 0.1),
                child: Text(
                  name.isNotEmpty ? name[0].toUpperCase() : 'S',
                  style: TextStyle(
                    fontSize: 12,
                    color: isSelected ? AppColors.primary : AppColors.primaryDark,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ),
              selectedColor: AppColors.primary,
              labelStyle: TextStyle(
                color: isSelected ? Colors.white : context.textPrimaryColor,
                fontWeight: isSelected ? FontWeight.bold : FontWeight.normal,
              ),
              onSelected: (_) => onSelect(child),
            );
          },
        ),
      ),
    );
  }
}
