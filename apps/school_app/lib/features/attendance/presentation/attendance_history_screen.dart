import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class AttendanceHistoryRecord {
  final DateTime date;
  final String status;
  final String? remarks;

  const AttendanceHistoryRecord({
    required this.date,
    required this.status,
    this.remarks,
  });
}

class AttendanceHistoryScreen extends StatefulWidget {
  final String studentName;
  final String admissionNumber;

  const AttendanceHistoryScreen({
    super.key,
    this.studentName = 'Aarav Sharma',
    this.admissionNumber = '2026/001',
  });

  @override
  State<AttendanceHistoryScreen> createState() => _AttendanceHistoryScreenState();
}

class _AttendanceHistoryScreenState extends State<AttendanceHistoryScreen> {
  // Mock recent history
  final List<AttendanceHistoryRecord> _history = [
    AttendanceHistoryRecord(date: DateTime.now(), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 1)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 2)), status: 'Late', remarks: 'Bus delay'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 3)), status: 'Absent', remarks: 'Fever'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 4)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 7)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 8)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 9)), status: 'Present'),
  ];

  double get _percentage => 92.5;

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(l10n.isHindi ? 'उपस्थिति विवरण' : 'Attendance History', style: AppTypography.titleMedium),
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Student Profile Header & Gauge
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Row(
                  children: [
                    CircleAvatar(
                      radius: 28,
                      backgroundColor: AppColors.primary.withOpacity(0.1),
                      child: Text(
                        widget.studentName[0],
                        style: AppTypography.headlineMedium.copyWith(color: AppColors.primary),
                      ),
                    ),
                    const SizedBox(width: 16),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(widget.studentName, style: AppTypography.titleLarge),
                          const SizedBox(height: 2),
                          Text('Adm: ${widget.admissionNumber} • Roll: 01', style: AppTypography.bodySmall),
                        ],
                      ),
                    ),
                    // Percentage Gauge
                    Column(
                      children: [
                        Text(
                          '${_percentage.toStringAsFixed(1)}%',
                          style: AppTypography.titleLarge.copyWith(
                            color: _percentage >= 75 ? AppColors.success : AppColors.error,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                        Text(
                          l10n.isHindi ? 'वार्षिक उपस्थिति' : 'Cumulative',
                          style: AppTypography.bodySmall.copyWith(fontSize: 10),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 20),

            // 75% CBSE Board Attendance Requirement Card
            if (_percentage >= 75)
              Container(
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: AppColors.success.withOpacity(0.08),
                  borderRadius: BorderRadius.circular(12),
                  border: BorderSide(color: AppColors.success.withOpacity(0.3)),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.verified, color: AppColors.success, size: 20),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        l10n.isHindi
                            ? 'उपस्थिति 75% से अधिक है (सीबीएसई बोर्ड परीक्षा के योग्य)'
                            : 'Attendance above 75% (Eligible for CBSE Board Examinations)',
                        style: AppTypography.bodySmall.copyWith(color: AppColors.success, fontWeight: FontWeight.bold),
                      ),
                    ),
                  ],
                ),
              )
            else
              Container(
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: AppColors.error.withOpacity(0.08),
                  borderRadius: BorderRadius.circular(12),
                  border: BorderSide(color: AppColors.error.withOpacity(0.3)),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.warning, color: AppColors.error, size: 20),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        l10n.isHindi
                            ? 'चेतावनी: उपस्थिति 75% से कम है'
                            : 'Warning: Attendance is below mandatory 75% threshold',
                        style: AppTypography.bodySmall.copyWith(color: AppColors.error, fontWeight: FontWeight.bold),
                      ),
                    ),
                  ],
                ),
              ),
            const SizedBox(height: 20),

            Text(l10n.isHindi ? 'हाल का रिकॉर्ड' : 'Recent Daily Log', style: AppTypography.titleMedium),
            const SizedBox(height: 12),

            ListView.separated(
              shrinkWrap: true,
              physics: const NeverScrollableScrollPhysics(),
              itemCount: _history.length,
              separatorBuilder: (_, __) => const SizedBox(height: 8),
              itemBuilder: (context, index) {
                final item = _history[index];
                final isPresent = item.status == 'Present';
                final isAbsent = item.status == 'Absent';

                final color = isPresent
                    ? AppColors.success
                    : (isAbsent ? AppColors.error : AppColors.warning);

                return Card(
                  elevation: 0,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(12),
                    side: const BorderSide(color: AppColors.border),
                  ),
                  child: ListTile(
                    leading: CircleAvatar(
                      radius: 18,
                      backgroundColor: color.withOpacity(0.12),
                      child: Icon(
                        isPresent ? Icons.check : (isAbsent ? Icons.close : Icons.access_time),
                        color: color,
                        size: 18,
                      ),
                    ),
                    title: Text(
                      '${item.date.day}/${item.date.month}/${item.date.year}',
                      style: AppTypography.titleSmall,
                    ),
                    subtitle: item.remarks != null
                        ? Text(item.remarks!, style: AppTypography.bodySmall)
                        : null,
                    trailing: Container(
                      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                      decoration: BoxDecoration(
                        color: color.withOpacity(0.1),
                        borderRadius: BorderRadius.circular(12),
                        border: BorderSide(color: color.withOpacity(0.5)),
                      ),
                      child: Text(
                        item.status,
                        style: AppTypography.labelLarge.copyWith(color: color),
                      ),
                    ),
                  ),
                );
              },
            ),
          ],
        ),
      ),
    );
  }
}
