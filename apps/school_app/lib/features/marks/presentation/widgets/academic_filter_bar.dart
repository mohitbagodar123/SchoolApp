import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class AcademicFilterBar extends StatelessWidget {
  final List<Map<String, dynamic>> exams;
  final List<Map<String, dynamic>> classes;
  final List<dynamic> sections;
  final List<Map<String, dynamic>>? availableSubjects;
  final String? selectedExamId;
  final String? selectedClassRoomId;
  final String? selectedSectionId;
  final String? selectedExamSubjectId;
  final ValueChanged<String?> onExamChanged;
  final ValueChanged<String?> onClassChanged;
  final ValueChanged<String?> onSectionChanged;
  final ValueChanged<String?>? onSubjectChanged;

  const AcademicFilterBar({
    super.key,
    required this.exams,
    required this.classes,
    required this.sections,
    required this.selectedExamId,
    required this.selectedClassRoomId,
    required this.selectedSectionId,
    required this.onExamChanged,
    required this.onClassChanged,
    required this.onSectionChanged,
    this.availableSubjects,
    this.selectedExamSubjectId,
    this.onSubjectChanged,
  });

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
      color: context.surfaceColor,
      child: Column(
        children: [
          Row(
            children: [
              // Exam Dropdown
              Expanded(
                flex: 3,
                child: DropdownButtonFormField<String>(
                  value: selectedExamId,
                  isExpanded: true,
                  decoration: InputDecoration(
                    labelText: l10n.isHindi ? 'परीक्षा' : 'Exam',
                    prefixIcon: const Icon(Icons.event_note, size: 20),
                    contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                    border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                  ),
                  items: exams.map((exam) {
                    return DropdownMenuItem<String>(
                      value: exam['id']?.toString(),
                      child: Text(
                        exam['name']?.toString() ?? 'Exam',
                        overflow: TextOverflow.ellipsis,
                        style: AppTypography.bodySmall,
                      ),
                    );
                  }).toList(),
                  onChanged: onExamChanged,
                ),
              ),
              const SizedBox(width: 8),
              // Class Dropdown
              Expanded(
                flex: 2,
                child: DropdownButtonFormField<String>(
                  value: selectedClassRoomId,
                  isExpanded: true,
                  decoration: InputDecoration(
                    labelText: l10n.isHindi ? 'कक्षा' : 'Class',
                    contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                    border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                  ),
                  items: classes.map((cls) {
                    return DropdownMenuItem<String>(
                      value: cls['id']?.toString(),
                      child: Text(cls['name']?.toString() ?? 'Class', style: AppTypography.bodySmall),
                    );
                  }).toList(),
                  onChanged: onClassChanged,
                ),
              ),
              const SizedBox(width: 8),
              // Section Dropdown
              Expanded(
                flex: 2,
                child: DropdownButtonFormField<String>(
                  value: selectedSectionId,
                  isExpanded: true,
                  decoration: InputDecoration(
                    labelText: l10n.isHindi ? 'वर्ग' : 'Section',
                    contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                    border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                  ),
                  items: sections.map((sec) {
                    final secMap = sec as Map<String, dynamic>;
                    return DropdownMenuItem<String>(
                      value: secMap['id']?.toString(),
                      child: Text('Sec ${secMap['name']}', style: AppTypography.bodySmall),
                    );
                  }).toList(),
                  onChanged: onSectionChanged,
                ),
              ),
            ],
          ),
          if (availableSubjects != null && onSubjectChanged != null) ...[
            const SizedBox(height: 10),
            DropdownButtonFormField<String>(
              value: selectedExamSubjectId,
              isExpanded: true,
              decoration: InputDecoration(
                labelText: l10n.isHindi ? 'विषय (Subject)' : 'Subject',
                prefixIcon: const Icon(Icons.menu_book, size: 20),
                contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
              ),
              items: availableSubjects!.map((sub) {
                final code = sub['subjectCode'] ?? '';
                final name = sub['subjectName'] ?? 'Subject';
                return DropdownMenuItem<String>(
                  value: sub['id']?.toString(),
                  child: Text('$name ($code)', style: AppTypography.titleSmall),
                );
              }).toList(),
              onChanged: onSubjectChanged,
            ),
          ],
        ],
      ),
    );
  }
}
