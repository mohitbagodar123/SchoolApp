import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/admit_card_item.dart';

class AdmitCardPreviewCard extends StatelessWidget {
  final StudentAdmitCardItem card;
  final VoidCallback onDownloadPdf;
  final VoidCallback? onPreviewPdf;

  const AdmitCardPreviewCard({
    super.key,
    required this.card,
    required this.onDownloadPdf,
    this.onPreviewPdf,
  });

  @override
  Widget build(BuildContext context) {
    return Card(
      elevation: 3,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: context.borderColor),
      ),
      margin: const EdgeInsets.symmetric(vertical: 10),
      child: Padding(
        padding: const EdgeInsets.all(20),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Top action bar
            Wrap(
              spacing: 8,
              runSpacing: 8,
              alignment: WrapAlignment.spaceBetween,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                Wrap(
                  spacing: 8,
                  runSpacing: 6,
                  children: [
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                      decoration: BoxDecoration(
                        color: context.primaryColor.withValues(alpha: 0.14),
                        borderRadius: BorderRadius.circular(6),
                      ),
                      child: Text(
                        'ROLL NO: ${card.rollNumber.isNotEmpty ? card.rollNumber : "N/A"}',
                        style: AppTypography.labelLarge.copyWith(
                          color: context.primaryColor,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                    ),
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                      decoration: BoxDecoration(
                        color: context.backgroundColor,
                        borderRadius: BorderRadius.circular(6),
                      ),
                      child: Text(
                        'ADM: ${card.admissionNumber}',
                        style: AppTypography.labelLarge.copyWith(
                          color: context.textSecondaryColor,
                        ),
                      ),
                    ),
                  ],
                ),
                Wrap(
                  spacing: 8,
                  runSpacing: 6,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    if (onPreviewPdf != null)
                      OutlinedButton.icon(
                        onPressed: onPreviewPdf,
                        icon: const Icon(Icons.visibility_outlined, size: 16),
                        label: const Text('Preview'),
                      ),
                    FilledButton.icon(
                      onPressed: onDownloadPdf,
                      icon: const Icon(Icons.picture_as_pdf, size: 16),
                      label: const Text('Download PDF'),
                      style: FilledButton.styleFrom(
                        backgroundColor: AppColors.primaryLight,
                        foregroundColor: Colors.white,
                        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
                      ),
                    ),
                  ],
                ),
              ],
            ),
            const Divider(height: 24),

            // Header Section
            Center(
              child: Column(
                children: [
                  Text(
                    card.schoolName.toUpperCase(),
                    textAlign: TextAlign.center,
                    style: AppTypography.titleMedium.copyWith(
                      fontWeight: FontWeight.bold,
                      letterSpacing: 0.8,
                    ),
                  ),
                  const SizedBox(height: 2),
                  Text(
                    card.schoolAffiliation,
                    textAlign: TextAlign.center,
                    style: AppTypography.bodySmall.copyWith(
                      color: context.textSecondaryColor,
                    ),
                  ),
                  const SizedBox(height: 6),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 4),
                    decoration: BoxDecoration(
                      color: AppColors.primary,
                      borderRadius: BorderRadius.circular(4),
                    ),
                    child: Text(
                      'HALL TICKET / ADMIT CARD - ${card.examTitle.toUpperCase()} (${card.academicYear})',
                      textAlign: TextAlign.center,
                      style: AppTypography.labelLarge.copyWith(
                        color: Colors.white,
                        fontWeight: FontWeight.bold,
                        letterSpacing: 0.5,
                      ),
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 16),

            // Student Info & Photo Row
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: context.backgroundColor,
                borderRadius: BorderRadius.circular(8),
                border: Border.all(color: context.borderColor),
              ),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        _buildInfoRow(context, 'Candidate Name', card.fullName, isBold: true),
                        const SizedBox(height: 6),
                        _buildInfoRow(context, 'Father / Guardian', card.guardianName ?? 'N/A'),
                        const SizedBox(height: 6),
                        _buildInfoRow(context, 'Class & Section', '${card.className} - ${card.sectionName}'),
                        const SizedBox(height: 6),
                        _buildInfoRow(context, 'Center Code', card.centerCode),
                      ],
                    ),
                  ),
                  const SizedBox(width: 16),
                  // Photo & Signature Box
                  Column(
                    children: [
                      Container(
                        width: 72,
                        height: 84,
                        decoration: BoxDecoration(
                          color: context.borderColor.withValues(alpha: 0.3),
                          borderRadius: BorderRadius.circular(4),
                          border: Border.all(color: context.borderColor),
                        ),
                        child: card.photoUrl != null
                            ? ClipRRect(
                                borderRadius: BorderRadius.circular(4),
                                child: Image.network(
                                  card.photoUrl!,
                                  fit: BoxFit.cover,
                                  errorBuilder: (_, __, ___) =>
                                      _photoPlaceholder(context),
                                ),
                              )
                            : _photoPlaceholder(context),
                      ),
                      const SizedBox(height: 4),
                      Container(
                        width: 72,
                        height: 22,
                        alignment: Alignment.center,
                        decoration: BoxDecoration(
                          border: Border.all(color: context.borderColor),
                          borderRadius: BorderRadius.circular(2),
                        ),
                        child: Text(
                          'Candidate Sign',
                          style: AppTypography.bodySmall.copyWith(fontSize: 8, color: context.textSecondaryColor),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
            const SizedBox(height: 16),

            // Examination Schedule Table
            Text(
              'EXAMINATION SCHEDULE',
              style: AppTypography.labelLarge.copyWith(
                fontWeight: FontWeight.bold,
                color: context.primaryColor,
              ),
            ),
            const SizedBox(height: 8),
            SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              child: DataTable(
                headingRowHeight: 34,
                dataRowMinHeight: 32,
                dataRowMaxHeight: 40,
                headingRowColor: WidgetStateProperty.all(context.primaryColor.withValues(alpha: 0.1)),
                columns: const [
                  DataColumn(label: Text('Date & Day', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 11))),
                  DataColumn(label: Text('Subject', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 11))),
                  DataColumn(label: Text('Timing', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 11))),
                  DataColumn(label: Text('Room', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 11))),
                  DataColumn(label: Text('Invigilator Sign', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 11))),
                ],
                rows: card.schedule.map((slot) {
                  return DataRow(
                    cells: [
                      DataCell(Text('${slot.date} (${slot.dayOfWeek.substring(0, 3)})', style: const TextStyle(fontSize: 11))),
                      DataCell(Text('${slot.subjectName} (${slot.subjectCode})', style: const TextStyle(fontSize: 11, fontWeight: FontWeight.w600))),
                      DataCell(Text(slot.timeSlot, style: const TextStyle(fontSize: 11))),
                      DataCell(Text(slot.roomOrHall, style: const TextStyle(fontSize: 11))),
                      const DataCell(Text('___________', style: TextStyle(fontSize: 11, color: Colors.grey))),
                    ],
                  );
                }).toList(),
              ),
            ),
            const SizedBox(height: 16),

            // Candidate Instructions
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: Colors.amber.withValues(alpha: 0.08),
                borderRadius: BorderRadius.circular(8),
                border: Border.all(color: Colors.amber.withValues(alpha: 0.3)),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      const Icon(Icons.warning_amber_rounded, size: 16, color: Colors.orange),
                      const SizedBox(width: 6),
                      Text(
                        'IMPORTANT INSTRUCTIONS FOR CANDIDATES',
                        style: AppTypography.bodySmall.copyWith(
                          color: context.isDarkMode ? Colors.orange.shade300 : Colors.orange.shade900,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 6),
                  ...card.instructions.map((inst) => Padding(
                        padding: const EdgeInsets.only(bottom: 3),
                        child: Row(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              '• ',
                              style: TextStyle(
                                color: context.isDarkMode ? Colors.orange.shade300 : Colors.orange.shade900,
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                            Expanded(
                              child: Text(
                                inst,
                                style: AppTypography.bodySmall.copyWith(
                                  fontSize: 11,
                                  color: context.textPrimaryColor,
                                ),
                              ),
                            ),
                          ],
                        ),
                      )),
                ],
              ),
            ),
            const SizedBox(height: 16),

            // Footer Signatures
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const SizedBox(height: 24),
                    Text(
                      'Controller of Examinations',
                      style: AppTypography.bodySmall.copyWith(
                        color: context.textSecondaryColor,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                  ],
                ),
                Column(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [
                    const SizedBox(height: 24),
                    Text(
                      'Principal / Head of Institution',
                      style: AppTypography.bodySmall.copyWith(
                        color: context.textSecondaryColor,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                  ],
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildInfoRow(BuildContext context, String label, String value, {bool isBold = false}) {
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        SizedBox(
          width: 120,
          child: Text(
            label,
            style: AppTypography.bodySmall.copyWith(
              color: context.textSecondaryColor,
            ),
          ),
        ),
        const Text(': '),
        Expanded(
          child: Text(
            value,
            style: AppTypography.bodyMedium.copyWith(
              fontWeight: isBold ? FontWeight.bold : FontWeight.w500,
              color: context.textPrimaryColor,
            ),
          ),
        ),
      ],
    );
  }

  Widget _photoPlaceholder(BuildContext context) {
    return Column(
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        Icon(Icons.person, size: 36, color: context.textSecondaryColor),
        const SizedBox(height: 2),
        Text('PHOTO', style: AppTypography.bodySmall.copyWith(fontSize: 9)),
      ],
    );
  }
}
