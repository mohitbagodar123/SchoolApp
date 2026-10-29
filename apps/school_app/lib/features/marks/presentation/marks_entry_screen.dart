import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class StudentMarkRow {
  final String studentId;
  final int rollNumber;
  final String studentName;
  final String admissionNumber;
  double? marksObtained;
  bool isAbsent;
  bool isExempt;
  final TextEditingController controller;

  StudentMarkRow({
    required this.studentId,
    required this.rollNumber,
    required this.studentName,
    required this.admissionNumber,
    this.marksObtained,
    this.isAbsent = false,
    this.isExempt = false,
  }) : controller = TextEditingController(
          text: marksObtained != null ? marksObtained.toString() : '',
        );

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
    return 'E (Needs Improvement)';
  }
}

class MarksEntryScreen extends StatefulWidget {
  final String examName;
  final String subjectName;
  final double maxMarks;
  final double passingMarks;

  const MarksEntryScreen({
    super.key,
    this.examName = 'Term 1 Final Examination',
    this.subjectName = 'Mathematics (041)',
    this.maxMarks = 100.0,
    this.passingMarks = 33.0,
  });

  @override
  State<MarksEntryScreen> createState() => _MarksEntryScreenState();
}

class _MarksEntryScreenState extends State<MarksEntryScreen> {
  bool _isSaving = false;

  final List<StudentMarkRow> _rows = [
    StudentMarkRow(studentId: 's-1', rollNumber: 1, studentName: 'Aarav Sharma', admissionNumber: '2026/001', marksObtained: 94.0),
    StudentMarkRow(studentId: 's-2', rollNumber: 2, studentName: 'Diya Patel', admissionNumber: '2026/002', marksObtained: 88.0),
    StudentMarkRow(studentId: 's-3', rollNumber: 3, studentName: 'Ishaan Verma', admissionNumber: '2026/003', marksObtained: 76.5),
    StudentMarkRow(studentId: 's-4', rollNumber: 4, studentName: 'Kavya Nair', admissionNumber: '2026/004', marksObtained: 98.0),
    StudentMarkRow(studentId: 's-5', rollNumber: 5, studentName: 'Rohan Gupta', admissionNumber: '2026/005', marksObtained: null, isAbsent: true),
    StudentMarkRow(studentId: 's-6', rollNumber: 6, studentName: 'Ananya Singh', admissionNumber: '2026/006', marksObtained: 65.0),
    StudentMarkRow(studentId: 's-7', rollNumber: 7, studentName: 'Aditya Kumar', admissionNumber: '2026/007', marksObtained: 58.0),
    StudentMarkRow(studentId: 's-8', rollNumber: 8, studentName: 'Meera Iyer', admissionNumber: '2026/008', marksObtained: 82.0),
  ];

  @override
  void dispose() {
    for (var r in _rows) {
      r.controller.dispose();
    }
    super.dispose();
  }

  Future<void> _submitForApproval() async {
    setState(() => _isSaving = true);
    await Future.delayed(const Duration(milliseconds: 600));
    if (!mounted) return;
    setState(() => _isSaving = false);

    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text('Mark sheet submitted for approval to Class Teacher & Principal.'),
        backgroundColor: AppColors.success,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(widget.subjectName, style: AppTypography.titleMedium),
            Text(widget.examName, style: AppTypography.bodySmall),
          ],
        ),
      ),
      body: Column(
        children: [
          // Exam Header banner with Max / Passing marks
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
            color: AppColors.surface,
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Row(
                  children: [
                    const Icon(Icons.grade_outlined, color: AppColors.primary, size: 20),
                    const SizedBox(width: 8),
                    Text(
                      'Max: ${widget.maxMarks.toInt()} • Pass: ${widget.passingMarks.toInt()}',
                      style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.bold),
                    ),
                  ],
                ),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                  decoration: BoxDecoration(
                    color: AppColors.warning.withOpacity(0.12),
                    borderRadius: BorderRadius.circular(12),
                    border: BorderSide(color: AppColors.warning.withOpacity(0.5)),
                  ),
                  child: Text(
                    'Status: Draft',
                    style: AppTypography.labelLarge.copyWith(color: AppColors.warning),
                  ),
                ),
              ],
            ),
          ),
          const Divider(height: 1, color: AppColors.border),

          // Marks entry list
          Expanded(
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: _rows.length,
              separatorBuilder: (_, __) => const SizedBox(height: 8),
              itemBuilder: (context, index) {
                final row = _rows[index];
                final grade = row.getGrade(widget.maxMarks);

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
                        CircleAvatar(
                          radius: 18,
                          backgroundColor: AppColors.primary.withOpacity(0.1),
                          child: Text('${row.rollNumber}', style: const TextStyle(fontWeight: FontWeight.bold)),
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(row.studentName, style: AppTypography.titleSmall),
                              Text('Adm: ${row.admissionNumber}', style: AppTypography.bodySmall),
                            ],
                          ),
                        ),
                        // Marks TextField
                        SizedBox(
                          width: 80,
                          height: 44,
                          child: TextField(
                            controller: row.controller,
                            enabled: !row.isAbsent && !row.isExempt,
                            keyboardType: const TextInputType.numberWithOptions(decimal: true),
                            textAlign: TextAlign.center,
                            decoration: InputDecoration(
                              hintText: '0-${widget.maxMarks.toInt()}',
                              contentPadding: const EdgeInsets.symmetric(vertical: 8),
                              border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                            ),
                            onChanged: (val) {
                              setState(() {
                                row.marksObtained = double.tryParse(val);
                              });
                            },
                          ),
                        ),
                        const SizedBox(width: 8),
                        // Grade chip
                        Container(
                          width: 44,
                          height: 36,
                          alignment: Alignment.center,
                          decoration: BoxDecoration(
                            color: grade == 'AB'
                                ? AppColors.error.withOpacity(0.1)
                                : AppColors.primary.withOpacity(0.1),
                            borderRadius: BorderRadius.circular(8),
                          ),
                          child: Text(
                            grade,
                            style: AppTypography.labelLarge.copyWith(
                              fontWeight: FontWeight.bold,
                              color: grade == 'AB' ? AppColors.error : AppColors.primary,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                );
              },
            ),
          ),

          // Bottom Action bar
          Container(
            padding: const EdgeInsets.all(16),
            color: AppColors.surface,
            child: SafeArea(
              child: Row(
                children: [
                  Expanded(
                    child: OutlinedButton(
                      onPressed: () {
                        ScaffoldMessenger.of(context).showSnackBar(
                          const SnackBar(content: Text('Draft saved locally')),
                        );
                      },
                      style: OutlinedButton.styleFrom(
                        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                        padding: const EdgeInsets.symmetric(vertical: 14),
                      ),
                      child: Text(l10n.saveDraft),
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    flex: 2,
                    child: FilledButton.icon(
                      onPressed: _isSaving ? null : _submitForApproval,
                      style: FilledButton.styleFrom(
                        backgroundColor: AppColors.primary,
                        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                        padding: const EdgeInsets.symmetric(vertical: 14),
                      ),
                      icon: _isSaving
                          ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(color: Colors.white, strokeWidth: 2))
                          : const Icon(Icons.send),
                      label: Text(l10n.submitForApproval),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}
