import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../models/subject_item.dart';
import 'add_subject_dialog.dart';

class SubjectsTabView extends ConsumerWidget {
  final List<SubjectItem> subjects;
  final bool isLoading;
  final VoidCallback onRefresh;

  const SubjectsTabView({
    super.key,
    required this.subjects,
    required this.isLoading,
    required this.onRefresh,
  });

  Future<void> _openAddSubject(BuildContext context) async {
    final created = await showDialog<bool>(
      context: context,
      builder: (ctx) => const AddSubjectDialog(),
    );
    if (created == true) {
      onRefresh();
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    if (isLoading) {
      return const Center(child: CircularProgressIndicator());
    }

    return Column(
      children: [
        // Header
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 16, 16, 8),
          child: Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      '${subjects.length} Subjects in Catalog',
                      style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: context.textPrimaryColor),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      'Standardized curriculum subjects with official CBSE codes.',
                      style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
                    ),
                  ],
                ),
              ),
              ElevatedButton.icon(
                onPressed: () => _openAddSubject(context),
                style: ElevatedButton.styleFrom(
                  backgroundColor: AppColors.primary,
                  foregroundColor: Colors.white,
                  padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
                ),
                icon: const Icon(Icons.add, size: 18),
                label: const Text('Add Subject', style: TextStyle(fontWeight: FontWeight.w600)),
              ),
            ],
          ),
        ),
        // Subjects List
        Expanded(
          child: subjects.isEmpty
              ? Center(
                  child: Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      Icon(Icons.menu_book_outlined, size: 56, color: context.textSecondaryColor),
                      const SizedBox(height: 12),
                      Text(
                        'No subjects configured',
                        style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: context.textPrimaryColor),
                      ),
                      const SizedBox(height: 8),
                      Text(
                        'Add subjects to enable marks entry, report cards, and teacher assignments.',
                        style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
                      ),
                      const SizedBox(height: 16),
                      ElevatedButton.icon(
                        onPressed: () => _openAddSubject(context),
                        icon: const Icon(Icons.add),
                        label: const Text('Add First Subject'),
                      ),
                    ],
                  ),
                )
              : ListView.builder(
                  padding: const EdgeInsets.fromLTRB(16, 8, 16, 24),
                  itemCount: subjects.length,
                  itemBuilder: (context, index) {
                    final item = subjects[index];
                    return _buildSubjectCard(context, item);
                  },
                ),
        ),
      ],
    );
  }

  Widget _buildSubjectCard(BuildContext context, SubjectItem item) {
    return Card(
      elevation: 0,
      margin: const EdgeInsets.only(bottom: 8),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: context.dividerColor),
      ),
      child: ListTile(
        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
        leading: Container(
          width: 44,
          height: 44,
          alignment: Alignment.center,
          decoration: BoxDecoration(
            color: AppColors.primary.withValues(alpha: 0.1),
            borderRadius: BorderRadius.circular(10),
          ),
          child: Text(
            item.code.isNotEmpty ? item.code : '#${item.displayOrder}',
            style: const TextStyle(fontWeight: FontWeight.bold, color: AppColors.primary, fontSize: 13),
          ),
        ),
        title: Text(
          item.name,
          style: TextStyle(fontWeight: FontWeight.w600, fontSize: 15, color: context.textPrimaryColor),
        ),
        subtitle: Row(
          children: [
            if (item.code.isNotEmpty) ...[
              Text('Code: ${item.code}', style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
              const SizedBox(width: 8),
              Text('•', style: TextStyle(color: context.textSecondaryColor)),
              const SizedBox(width: 8),
            ],
            Text('Order: ${item.displayOrder}', style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
          ],
        ),
        trailing: Container(
          padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
          decoration: BoxDecoration(
            color: item.isElective
                ? AppColors.secondary.withValues(alpha: 0.1)
                : AppColors.primary.withValues(alpha: 0.1),
            borderRadius: BorderRadius.circular(8),
          ),
          child: Text(
            item.isElective ? 'Elective' : 'Core',
            style: TextStyle(
              fontSize: 12,
              fontWeight: FontWeight.bold,
              color: item.isElective ? AppColors.secondary : AppColors.primary,
            ),
          ),
        ),
      ),
    );
  }
}
