import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

/// Represents a single student's mark entry row in the Marks Entry screen.
class StudentMarkRow {
  final String id;
  final String studentId;
  final int rollNumber;
  final String studentName;
  final String admissionNumber;
  double? marksObtained;
  bool isAbsent;
  bool isExempt;
  String? remarks;
  int version;
  final TextEditingController controller;
  final TextEditingController remarksController;

  StudentMarkRow({
    required this.id,
    required this.studentId,
    required this.rollNumber,
    required this.studentName,
    required this.admissionNumber,
    this.marksObtained,
    this.isAbsent = false,
    this.isExempt = false,
    this.remarks,
    this.version = 1,
  })  : controller = TextEditingController(
          text: marksObtained != null
              ? (marksObtained % 1 == 0
                  ? marksObtained.toInt().toString()
                  : marksObtained.toString())
              : '',
        ),
        remarksController = TextEditingController(text: remarks ?? '');

  void dispose() {
    controller.dispose();
    remarksController.dispose();
  }

  /// Calculates the official CBSE 9-point letter grade based on percentage.
  String getGrade(double maxMarks) {
    if (isAbsent) return 'AB';
    if (isExempt) return 'EX';
    if (marksObtained == null || maxMarks <= 0) return '-';

    final pct = (marksObtained! / maxMarks) * 100.0;
    if (pct >= 91) return 'A1';
    if (pct >= 81) return 'A2';
    if (pct >= 71) return 'B1';
    if (pct >= 61) return 'B2';
    if (pct >= 51) return 'C1';
    if (pct >= 41) return 'C2';
    if (pct >= 33) return 'D';
    if (pct >= 21) return 'E1';
    return 'E2';
  }

  /// Returns semantic color token matching performance.
  Color getGradeColor(double maxMarks) {
    if (isAbsent) return AppColors.error;
    if (isExempt) return AppColors.warning;
    if (marksObtained == null) return AppColors.textSecondary;

    final pct = (marksObtained! / maxMarks) * 100.0;
    if (pct >= 71) return AppColors.success;
    if (pct >= 41) return AppColors.primary;
    if (pct >= 33) return AppColors.warning;
    return AppColors.error;
  }
}
