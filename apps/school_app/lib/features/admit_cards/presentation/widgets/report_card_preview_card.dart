import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';
import '../../models/report_card_item.dart';

class ReportCardPreviewCard extends StatelessWidget {
  final StudentReportCardItem card;
  final VoidCallback onDownloadPdf;
  final VoidCallback? onPreviewPdf;

  const ReportCardPreviewCard({
    super.key,
    required this.card,
    required this.onDownloadPdf,
    this.onPreviewPdf,
  });

  @override
  Widget build(BuildContext context) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;

    return Card(
      elevation: 0,
      margin: const EdgeInsets.only(bottom: 16),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(14),
        side: BorderSide(color: context.borderColor, width: 1.2),
      ),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // School & Exam Header
            LayoutBuilder(
              builder: (context, constraints) {
                final isCompact = constraints.maxWidth < 560;
                final schoolInfo = Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Container(
                      width: 44,
                      height: 44,
                      decoration: BoxDecoration(
                        color: AppColors.primary.withValues(alpha: 0.1),
                        borderRadius: BorderRadius.circular(10),
                      ),
                      child: const Icon(Icons.school_outlined, color: AppColors.primary),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            card.schoolName,
                            style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold),
                          ),
                          Text(
                            '${card.examName} • ${card.academicYearName}',
                            style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                          ),
                        ],
                      ),
                    ),
                  ],
                );

                final actions = Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    if (card.isProvisional)
                      Container(
                        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                        decoration: BoxDecoration(
                          color: AppColors.warning.withValues(alpha: 0.14),
                          borderRadius: BorderRadius.circular(8),
                          border: Border.all(color: AppColors.warning.withValues(alpha: 0.4)),
                        ),
                        child: Text(
                          isHindi ? 'अनंतिम' : 'Provisional',
                          style: AppTypography.bodySmall.copyWith(
                            fontSize: 11,
                            color: AppColors.warning,
                            fontWeight: FontWeight.w700,
                          ),
                        ),
                      ),
                    if (onPreviewPdf != null)
                      OutlinedButton.icon(
                        onPressed: onPreviewPdf,
                        icon: const Icon(Icons.visibility_outlined, size: 18),
                        label: Text(isHindi ? 'पूर्वावलोकन' : 'Preview'),
                      ),
                    FilledButton.tonalIcon(
                      onPressed: onDownloadPdf,
                      icon: const Icon(Icons.picture_as_pdf_outlined, size: 18),
                      label: Text(isHindi ? 'PDF डाउनलोड' : 'Download PDF'),
                    ),
                  ],
                );

                if (isCompact) {
                  return Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      schoolInfo,
                      const SizedBox(height: 12),
                      actions,
                    ],
                  );
                }

                return Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Expanded(child: schoolInfo),
                    const SizedBox(width: 12),
                    actions,
                  ],
                );
              },
            ),
            const Divider(height: 24),

            // Student Info Strip
            Wrap(
              spacing: 20,
              runSpacing: 8,
              children: [
                _InfoChip(label: isHindi ? 'छात्र' : 'Student', value: card.studentName),
                _InfoChip(label: isHindi ? 'प्रवेश संख्या' : 'Admission No', value: card.admissionNumber),
                _InfoChip(label: isHindi ? 'अनुक्रमांक' : 'Roll No', value: card.rollNumber),
                _InfoChip(
                  label: isHindi ? 'उपस्थिति' : 'Attendance',
                  value: '${card.attendanceDaysPresent}/${card.attendanceDaysTotal} (${card.attendancePercentage.toStringAsFixed(0)}%)',
                ),
              ],
            ),
            const SizedBox(height: 14),

            // Subject Scores Table
            Container(
              decoration: BoxDecoration(
                border: Border.all(color: context.borderColor),
                borderRadius: BorderRadius.circular(10),
              ),
              child: ClipRRect(
                borderRadius: BorderRadius.circular(10),
                child: Table(
                  columnWidths: const {
                    0: FlexColumnWidth(3),
                    1: FlexColumnWidth(1.2),
                    2: FlexColumnWidth(1.3),
                    3: FlexColumnWidth(1.1),
                    4: FlexColumnWidth(1.4),
                  },
                  children: [
                    TableRow(
                      decoration: BoxDecoration(color: context.backgroundColor),
                      children: [
                        _headerCell(context, isHindi ? 'विषय' : 'Subject'),
                        _headerCell(context, isHindi ? 'पूर्णांक' : 'Max', center: true),
                        _headerCell(context, isHindi ? 'प्राप्तांक' : 'Marks', center: true),
                        _headerCell(context, isHindi ? 'ग्रेड' : 'Grade', center: true),
                        _headerCell(context, isHindi ? 'स्थिति' : 'Status', center: true),
                      ],
                    ),
                    for (final sub in card.subjects)
                      TableRow(
                        decoration: BoxDecoration(
                          border: Border(top: BorderSide(color: context.borderColor)),
                        ),
                        children: [
                          Padding(
                            padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                            child: Text(sub.subjectName, style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w600)),
                          ),
                          Padding(
                            padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 8),
                            child: Text(sub.maxMarks.toStringAsFixed(0), textAlign: TextAlign.center, style: AppTypography.bodySmall),
                          ),
                          Padding(
                            padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 8),
                            child: Text(
                              sub.isPending
                                  ? '-'
                                  : sub.isAbsent
                                      ? 'AB'
                                      : sub.isExempt
                                          ? 'EX'
                                          : (sub.marksObtained?.toStringAsFixed(1) ?? '-'),
                              textAlign: TextAlign.center,
                              style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.bold),
                            ),
                          ),
                          Padding(
                            padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 8),
                            child: Text(
                              sub.isPending ? '-' : sub.gradeLabel,
                              textAlign: TextAlign.center,
                              style: AppTypography.bodySmall.copyWith(
                                color: AppColors.primary,
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                          ),
                          Padding(
                            padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 8),
                            child: Text(
                              sub.isPending
                                  ? (isHindi ? 'लंबित' : 'Pending')
                                  : sub.isProvisional
                                      ? (isHindi ? 'अनंतिम' : 'Provisional')
                                      : (isHindi ? 'स्वीकृत' : 'Approved'),
                              textAlign: TextAlign.center,
                              style: AppTypography.bodySmall.copyWith(
                                fontSize: 11,
                                color: sub.isPending
                                    ? context.textSecondaryColor
                                    : sub.isProvisional
                                        ? AppColors.warning
                                        : AppColors.success,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ),
                        ],
                      ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 14),

            // Summary Strip
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
              decoration: BoxDecoration(
                color: context.backgroundColor,
                borderRadius: BorderRadius.circular(10),
                border: Border.all(color: context.borderColor),
              ),
              child: Wrap(
                spacing: 24,
                runSpacing: 8,
                alignment: WrapAlignment.spaceBetween,
                children: [
                  _SummaryMetric(
                    label: isHindi ? 'कुल अंक' : 'Total',
                    value: '${card.totalMarksObtained.toStringAsFixed(1)} / ${card.maxPossibleMarks.toStringAsFixed(0)}',
                  ),
                  _SummaryMetric(
                    label: isHindi ? 'प्रतिशत' : 'Percentage',
                    value: '${card.percentage.toStringAsFixed(2)}%',
                    highlight: true,
                  ),
                  _SummaryMetric(
                    label: isHindi ? 'समग्र ग्रेड' : 'Overall Grade',
                    value: card.overallGrade,
                    highlight: true,
                  ),
                  _SummaryMetric(
                    label: isHindi ? 'कक्षा रैंक' : 'Class Rank',
                    value: card.rank != null ? '#${card.rank}' : 'N/A',
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _headerCell(BuildContext context, String text, {bool center = false}) {
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
      child: Text(
        text,
        textAlign: center ? TextAlign.center : TextAlign.start,
        style: AppTypography.bodySmall.copyWith(
          fontSize: 11,
          fontWeight: FontWeight.bold,
          color: context.textSecondaryColor,
        ),
      ),
    );
  }
}

class _InfoChip extends StatelessWidget {
  final String label;
  final String value;

  const _InfoChip({required this.label, required this.value});

  @override
  Widget build(BuildContext context) {
    return RichText(
      text: TextSpan(
        style: AppTypography.bodySmall.copyWith(color: context.textPrimaryColor),
        children: [
          TextSpan(
            text: '$label: ',
            style: TextStyle(color: context.textSecondaryColor),
          ),
          TextSpan(
            text: value,
            style: const TextStyle(fontWeight: FontWeight.w700),
          ),
        ],
      ),
    );
  }
}

class _SummaryMetric extends StatelessWidget {
  final String label;
  final String value;
  final bool highlight;

  const _SummaryMetric({
    required this.label,
    required this.value,
    this.highlight = false,
  });

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          label,
          style: AppTypography.bodySmall.copyWith(fontSize: 11, color: context.textSecondaryColor),
        ),
        Text(
          value,
          style: AppTypography.titleSmall.copyWith(
            fontWeight: FontWeight.bold,
            color: highlight ? AppColors.primary : context.textPrimaryColor,
          ),
        ),
      ],
    );
  }
}
