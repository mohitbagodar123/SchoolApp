import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import '../../../../core/widgets/profile_avatar.dart';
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
        side: BorderSide(color: context.borderColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Row(
          children: [
            // Student avatar
            ProfileAvatar(
              resolvedPhotoUrl: null,
              fallbackText: ProfileAvatar.initialsFromName(row.studentName),
              radius: 18,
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
                      color: row.isAbsent ? AppColors.error : context.surfaceColor,
                      border: Border.all(color: row.isAbsent ? AppColors.error : context.borderColor),
                      borderRadius: BorderRadius.circular(6),
                    ),
                    child: Text(
                      'AB',
                      style: TextStyle(
                        fontSize: 11,
                        fontWeight: FontWeight.bold,
                        color: row.isAbsent ? Colors.white : context.textSecondaryColor,
                      ),
                    ),
                  ),
                ),
              ),
              const SizedBox(width: 8),
            ],
            // Marks input field
            Builder(
              builder: (context) {
                final rawText = row.controller.text.trim();
                final parsedVal = double.tryParse(rawText);
                final isOutOfRange = rawText.isNotEmpty &&
                    !row.isAbsent &&
                    !row.isExempt &&
                    (parsedVal == null || parsedVal < 0 || parsedVal > maxMarks);
                return SizedBox(
                  width: 76,
                  height: 44,
                  child: TextField(
                    controller: row.controller,
                    enabled: !isReadOnly && !row.isAbsent && !row.isExempt,
                    keyboardType: const TextInputType.numberWithOptions(decimal: true),
                    textAlign: TextAlign.center,
                    style: AppTypography.titleSmall.copyWith(
                      fontWeight: FontWeight.bold,
                      color: isOutOfRange ? AppColors.error : null,
                    ),
                    decoration: InputDecoration(
                      hintText: '0-${maxMarks.toInt()}',
                      hintStyle: const TextStyle(fontSize: 12),
                      contentPadding: const EdgeInsets.symmetric(vertical: 8),
                      border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                      enabledBorder: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(8),
                        borderSide: BorderSide(
                          color: isOutOfRange ? AppColors.error : AppColors.border,
                          width: isOutOfRange ? 2 : 1,
                        ),
                      ),
                      focusedBorder: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(8),
                        borderSide: BorderSide(
                          color: isOutOfRange ? AppColors.error : AppColors.primary,
                          width: 2,
                        ),
                      ),
                    ),
                    inputFormatters: AppInputFormatters.decimal(),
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
                );
              },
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
