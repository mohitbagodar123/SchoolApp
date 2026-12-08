import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class SubjectScoreItem {
  final String name;
  final String code;
  final double maxMarks;
  final double passingMarks;
  final double obtained;
  final String grade;
  final double gradePoint;

  const SubjectScoreItem({
    required this.name,
    required this.code,
    required this.maxMarks,
    required this.passingMarks,
    required this.obtained,
    required this.grade,
    required this.gradePoint,
  });
}

class ReportCardViewScreen extends StatelessWidget {
  final String studentName;
  final String rollNumber;
  final String admissionNumber;
  final String className;
  final String schoolName;
  final String examName;

  const ReportCardViewScreen({
    super.key,
    this.studentName = 'Aarav Sharma',
    this.rollNumber = '01',
    this.admissionNumber = '2026/001',
    this.className = 'Class 10 - Section A',
    this.schoolName = 'Delhi Public School, R.K. Puram',
    this.examName = 'Term 1 Mid-Year Examination (2026-2027)',
  });

  static const List<SubjectScoreItem> _subjects = [
    SubjectScoreItem(name: 'English Communicative', code: '101', maxMarks: 100, passingMarks: 33, obtained: 92, grade: 'A1', gradePoint: 10.0),
    SubjectScoreItem(name: 'Hindi Course-A', code: '002', maxMarks: 100, passingMarks: 33, obtained: 86, grade: 'A2', gradePoint: 9.0),
    SubjectScoreItem(name: 'Mathematics Standard', code: '041', maxMarks: 100, passingMarks: 33, obtained: 95, grade: 'A1', gradePoint: 10.0),
    SubjectScoreItem(name: 'Science (Theory & Practical)', code: '086', maxMarks: 100, passingMarks: 33, obtained: 91, grade: 'A1', gradePoint: 10.0),
    SubjectScoreItem(name: 'Social Science', code: '087', maxMarks: 100, passingMarks: 33, obtained: 95, grade: 'A1', gradePoint: 10.0),
  ];

  double get _totalObtained => _subjects.fold(0, (sum, s) => sum + s.obtained);
  double get _totalMax => _subjects.fold(0, (sum, s) => sum + s.maxMarks);
  double get _percentage => (_totalObtained / _totalMax) * 100.0;

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return Scaffold(
      backgroundColor: context.backgroundColor,
      appBar: AppBar(
        title: Text(l10n.reportCard, style: AppTypography.titleMedium),
        actions: [
          IconButton(
            icon: const Icon(Icons.download_outlined),
            onPressed: () {
              ScaffoldMessenger.of(context).showSnackBar(
                const SnackBar(
                  content: Text('Downloading QuestPDF report card...'),
                  backgroundColor: AppColors.primary,
                ),
              );
            },
          ),
        ],
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          children: [
            // CBSE Academic Header
            Container(
              padding: const EdgeInsets.all(16),
              decoration: BoxDecoration(
                color: context.surfaceColor,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: context.borderColor),
              ),
              child: Column(
                children: [
                  const Icon(Icons.account_balance, size: 36, color: AppColors.primary),
                  const SizedBox(height: 8),
                  Text(schoolName, style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold), textAlign: TextAlign.center),
                  Text('CBSE Affiliation No: 1930214 • School Code: 20451', style: AppTypography.bodySmall, textAlign: TextAlign.center),
                  const SizedBox(height: 6),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 4),
                    decoration: BoxDecoration(
                      color: AppColors.primary.withOpacity(0.08),
                      borderRadius: BorderRadius.circular(12),
                    ),
                    child: Text(examName, style: AppTypography.labelLarge.copyWith(color: AppColors.primary)),
                  ),
                  Divider(height: 24, color: context.borderColor),
                  // Student Details Row
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text('Student Name: $studentName', style: AppTypography.titleSmall),
                          Text('Adm No: $admissionNumber', style: AppTypography.bodySmall),
                        ],
                      ),
                      Column(
                        crossAxisAlignment: CrossAxisAlignment.end,
                        children: [
                          Text(className, style: AppTypography.titleSmall),
                          Text('Roll No: $rollNumber', style: AppTypography.bodySmall),
                        ],
                      ),
                    ],
                  ),
                ],
              ),
            ),
            const SizedBox(height: 16),

            // Subject Marks Table
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: BorderSide(color: context.borderColor),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(l10n.isHindi ? 'विषयवार मूल्यांकन (CBSE 9-Point Scale)' : 'Scholastic Assessment', style: AppTypography.titleMedium),
                    const SizedBox(height: 12),
                    Table(
                      columnWidths: const {
                        0: FlexColumnWidth(3),
                        1: FlexColumnWidth(1.2),
                        2: FlexColumnWidth(1),
                        3: FlexColumnWidth(1),
                      },
                      border: TableBorder(
                        horizontalInside: BorderSide(color: context.dividerColor, width: 1),
                      ),
                      children: [
                        TableRow(
                          decoration: BoxDecoration(color: context.backgroundColor),
                          children: [
                            Padding(padding: const EdgeInsets.all(8), child: Text('Subject', style: AppTypography.labelLarge)),
                            Padding(padding: const EdgeInsets.all(8), child: Text('Marks', style: AppTypography.labelLarge, textAlign: TextAlign.center)),
                            Padding(padding: const EdgeInsets.all(8), child: Text('Grade', style: AppTypography.labelLarge, textAlign: TextAlign.center)),
                            Padding(padding: const EdgeInsets.all(8), child: Text('GP', style: AppTypography.labelLarge, textAlign: TextAlign.center)),
                          ],
                        ),
                        ..._subjects.map((s) => TableRow(
                              children: [
                                Padding(
                                  padding: const EdgeInsets.all(8),
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      Text(s.name, style: AppTypography.titleSmall),
                                      Text('Code: ${s.code}', style: AppTypography.bodySmall.copyWith(fontSize: 10, color: AppColors.textMuted)),
                                    ],
                                  ),
                                ),
                                Padding(
                                  padding: const EdgeInsets.all(8),
                                  child: Text('${s.obtained.toInt()}/${s.maxMarks.toInt()}', style: AppTypography.bodySmall, textAlign: TextAlign.center),
                                ),
                                Padding(
                                  padding: const EdgeInsets.all(8),
                                  child: Text(
                                    s.grade,
                                    style: AppTypography.titleSmall.copyWith(color: AppColors.primary, fontWeight: FontWeight.bold),
                                    textAlign: TextAlign.center,
                                  ),
                                ),
                                Padding(
                                  padding: const EdgeInsets.all(8),
                                  child: Text('${s.gradePoint}', style: AppTypography.bodySmall, textAlign: TextAlign.center),
                                ),
                              ],
                            )),
                      ],
                    ),
                    Divider(height: 24, color: context.borderColor),
                    // Grand Total & Percentage
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text('Grand Total: ${_totalObtained.toInt()} / ${_totalMax.toInt()}', style: AppTypography.titleSmall),
                        Text(
                          '${_percentage.toStringAsFixed(1)}% (Grade: A1)',
                          style: AppTypography.titleMedium.copyWith(color: AppColors.success, fontWeight: FontWeight.bold),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),

            // Attendance & Remarks Card
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: BorderSide(color: context.borderColor),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(l10n.isHindi ? 'सत्र उपस्थिति' : 'Attendance during Term', style: AppTypography.titleSmall),
                        Text('172 / 180 Days (95.5%)', style: AppTypography.titleSmall.copyWith(color: AppColors.success)),
                      ],
                    ),
                    const SizedBox(height: 12),
                    Divider(height: 1, color: context.borderColor),
                    const SizedBox(height: 12),
                    Text(l10n.isHindi ? 'अध्यापक की टिप्पणी' : 'Class Teacher Remarks:', style: AppTypography.labelLarge),
                    const SizedBox(height: 4),
                    Text(
                      'Aarav is an exceptionally diligent student with excellent analytical abilities in Mathematics and Science. Demonstrates strong classroom leadership.',
                      style: AppTypography.bodySmall.copyWith(fontStyle: FontStyle.italic),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 24),

            // Download PDF Button
            SizedBox(
              width: double.infinity,
              height: 48,
              child: FilledButton.icon(
                onPressed: () {
                  ScaffoldMessenger.of(context).showSnackBar(
                    const SnackBar(
                      content: Text('Downloading official signed CBSE report card...'),
                      backgroundColor: AppColors.primary,
                    ),
                  );
                },
                style: FilledButton.styleFrom(
                  backgroundColor: AppColors.primary,
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                ),
                icon: const Icon(Icons.picture_as_pdf),
                label: Text(l10n.downloadPdf, style: AppTypography.labelLarge.copyWith(color: Colors.white)),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
