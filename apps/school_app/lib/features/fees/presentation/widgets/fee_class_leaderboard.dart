import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

class FeeClassLeaderboard extends StatelessWidget {
  final List<Map<String, dynamic>> classSummaries;
  final String selectedClass;
  final ValueChanged<String> onSelectClass;

  const FeeClassLeaderboard({
    super.key,
    required this.classSummaries,
    required this.selectedClass,
    required this.onSelectClass,
  });

  @override
  Widget build(BuildContext context) {
    if (classSummaries.isEmpty) return const SizedBox.shrink();

    return SizedBox(
      height: 48,
      child: ListView.builder(
        scrollDirection: Axis.horizontal,
        padding: const EdgeInsets.symmetric(horizontal: 16),
        itemCount: classSummaries.length,
        itemBuilder: (context, index) {
          final item = classSummaries[index];
          final cName = (item['className'] ?? '').toString();
          final pct = (item['collectionPercentage'] as num?)?.toDouble() ?? 0.0;
          final isSelected = selectedClass == cName;

          return Padding(
            padding: const EdgeInsets.only(right: 8),
            child: ChoiceChip(
              selected: isSelected,
              label: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text(cName, style: TextStyle(fontWeight: isSelected ? FontWeight.bold : FontWeight.normal)),
                  const SizedBox(width: 6),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                    decoration: BoxDecoration(
                      color: isSelected ? Colors.white : AppColors.success.withOpacity(0.12),
                      borderRadius: BorderRadius.circular(10),
                    ),
                    child: Text(
                      '${pct.toStringAsFixed(0)}%',
                      style: TextStyle(
                        fontSize: 10,
                        fontWeight: FontWeight.bold,
                        color: isSelected ? AppColors.primary : AppColors.success,
                      ),
                    ),
                  ),
                ],
              ),
              onSelected: (_) => onSelectClass(cName),
            ),
          );
        },
      ),
    );
  }
}
