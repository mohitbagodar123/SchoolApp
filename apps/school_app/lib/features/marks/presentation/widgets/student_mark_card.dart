import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import '../../models/student_mark_row.dart';

class StudentMarkCard extends StatelessWidget {
  final StudentMarkRow row;
  final double maxMarks;
  final bool isReadOnly;
  final VoidCallback onStateChanged;

  const StudentMarkCard({
    super.key,
    required this.row,
    required this.maxMarks,
    required this.isReadOnly,
    required this.onStateChanged,
  });

  @override
  Widget build(BuildContext context) {
    final grade = row.getGrade(maxMarks);
    final gradeColor = row.getGradeColor(maxMarks);

    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: const BorderSide(color: AppColors.border),
      ),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Row(
          children: [
            // Roll avatar
            CircleAvatar(
              radius: 18,
              backgroundColor: AppColors.primary.withOpacity(0.1),
              child: Text(
                '${row.rollNumber}',
                style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13),
              ),
            ),
            const SizedBox(width: 12),
            // Student details
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(row.studentName, style: AppTypography.titleSmall),
                  Text('Adm: ${row.admissionNumber}', style: AppTypography.bodySmall),
                ],
              ),
            ),
            // Absent Toggle
            if (!isReadOnly) ...[
              Tooltip(
                message: 'Mark Absent',
                child: InkWell(
                  borderRadius: BorderRadius.circular(6),
                  onTap: () {
                    row.isAbsent = !row.isAbsent;
                    if (row.isAbsent) {
                      row.isExempt = false;
                      row.marksObtained = null;
                      row.controller.clear();
                    }
                    onStateChanged();
                  },
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                    decoration: BoxDecoration(
                      color: row.isAbsent ? AppColors.error : AppColors.surface,
                      border: Border.all(color: row.isAbsent ? AppColors.error : AppColors.border),
                      borderRadius: BorderRadius.circular(6),
                    ),
                    child: Text(
                      'AB',
                      style: TextStyle(
                        fontSize: 11,
                        fontWeight: FontWeight.bold,
                        color: row.isAbsent ? Colors.white : AppColors.textSecondary,
                      ),
                    ),
                  ),
                ),
              ),
              const SizedBox(width: 8),
            ],
            // Marks input field
            SizedBox(
              width: 76,
              height: 44,
              child: TextField(
                controller: row.controller,
                enabled: !isReadOnly && !row.isAbsent && !row.isExempt,
                keyboardType: const TextInputType.numberWithOptions(decimal: true),
                textAlign: TextAlign.center,
                style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.bold),
                decoration: InputDecoration(
                  hintText: '0-${maxMarks.toInt()}',
                  hintStyle: const TextStyle(fontSize: 12),
                  contentPadding: const EdgeInsets.symmetric(vertical: 8),
                  border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                ),
                inputFormatters: [
                  FilteringTextInputFormatter.allow(RegExp(r'^\d*\.?\d{0,2}')),
                ],
                onChanged: (val) {
                  final numVal = double.tryParse(val);
                  if (numVal != null && numVal <= maxMarks && numVal >= 0) {
                    row.marksObtained = numVal;
                  } else if (val.isEmpty) {
                    row.marksObtained = null;
                  }
                  onStateChanged();
                },
              ),
            ),
            const SizedBox(width: 10),
            // Live grade chip
            Container(
              width: 44,
              height: 38,
              alignment: Alignment.center,
              decoration: BoxDecoration(
                color: gradeColor.withOpacity(0.12),
                borderRadius: BorderRadius.circular(8),
                border: Border.all(color: gradeColor.withOpacity(0.3)),
              ),
              child: Text(
                grade,
                style: AppTypography.labelLarge.copyWith(
                  fontWeight: FontWeight.bold,
                  color: gradeColor,
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
