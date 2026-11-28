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
  final int rollNumber;
  final String className;
  final String sectionName;

  const AttendanceHistoryScreen({
    super.key,
    this.studentName = 'Aarav Sharma',
    this.admissionNumber = '2026/001',
    this.rollNumber = 1,
    this.className = 'Class 10',
    this.sectionName = 'Section A',
  });

  @override
  State<AttendanceHistoryScreen> createState() => _AttendanceHistoryScreenState();
}

class _AttendanceHistoryScreenState extends State<AttendanceHistoryScreen> {
  // Mock 30-day attendance history
  final List<AttendanceHistoryRecord> _history = [
    AttendanceHistoryRecord(date: DateTime.now(), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 1)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 2)), status: 'Late', remarks: 'School Bus Route 4 delay'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 3)), status: 'Absent', remarks: 'Viral fever - Parent notified'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 4)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 7)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 8)), status: 'HalfDay', remarks: 'Dental appointment at 12:30 PM'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 9)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 10)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 11)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 14)), status: 'Present'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 15)), status: 'Absent', remarks: 'Sister marriage out of station'),
    AttendanceHistoryRecord(date: DateTime.now().subtract(const Duration(days: 16)), status: 'Present'),
  ];

  final int _totalDays = 180;
  final int _presentDays = 166;
  final int _absentDays = 10;
  final int _lateDays = 4;

  double get _percentage => (_presentDays / _totalDays) * 100.0;

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(
          l10n.isHindi ? 'छात्र विवरण एवं उपस्थिति इतिहास' : 'Student Profile & History',
          style: AppTypography.titleMedium,
        ),
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 800),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // 1. Student Identity Profile Card (STU-001, STU-002)
                Card(
                  elevation: 0,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(16),
                    side: const BorderSide(color: AppColors.border),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.all(20),
                    child: Column(
                      children: [
                        Row(
                          children: [
                            CircleAvatar(
                              radius: 34,
                              backgroundColor: AppColors.primary.withOpacity(0.12),
                              foregroundColor: AppColors.primary,
                              child: Text(
                                widget.studentName.isNotEmpty ? widget.studentName[0] : 'S',
                                style: AppTypography.displayLarge.copyWith(fontSize: 28),
                              ),
                            ),
                            const SizedBox(width: 16),
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Row(
                                    children: [
                                      Text(widget.studentName, style: AppTypography.titleLarge),
                                      const SizedBox(width: 8),
                                      Container(
                                        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                                        decoration: BoxDecoration(
                                          color: AppColors.primary.withOpacity(0.1),
                                          borderRadius: BorderRadius.circular(8),
                                        ),
                                        child: Text(
                                          'Roll #${widget.rollNumber}',
                                          style: const TextStyle(fontSize: 12, fontWeight: FontWeight.bold, color: AppColors.primary),
                                        ),
                                      ),
                                    ],
                                  ),
                                  const SizedBox(height: 4),
                                  Text(
                                    '${widget.className} • ${widget.sectionName} • Adm No: ${widget.admissionNumber}',
                                    style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                                  ),
                                  const SizedBox(height: 4),
                                  Text(
                                    'DOB: 15-Aug-2010 • Gender: Male • Blood Group: B+',
                                    style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted, fontSize: 11),
                                  ),
                                ],
                              ),
                            ),
                          ],
                        ),
                        const Divider(height: 24, color: AppColors.divider),

                        // Guardian Quick Contact (STU-002)
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                const Text('Primary Guardian', style: TextStyle(fontSize: 11, color: AppColors.textMuted)),
                                const SizedBox(height: 2),
                                const Text('Vikram Sharma (Father)', style: TextStyle(fontSize: 13, fontWeight: FontWeight.bold)),
                                Text('+91 98765 43210', style: TextStyle(fontSize: 12, color: AppColors.primary)),
                              ],
                            ),
                            FilledButton.tonalIcon(
                              icon: const Icon(Icons.phone, size: 16),
                              label: const Text('Call Guardian'),
                              onPressed: () {
                                ScaffoldMessenger.of(context).showSnackBar(
                                  const SnackBar(content: Text('Calling +91 98765 43210...')),
                                );
                              },
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 20),

                // 2. Attendance Compliance & CBSE 75% Gauge (ATT-015, ATT-016)
                Card(
                  elevation: 0,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(16),
                    side: const BorderSide(color: AppColors.border),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.all(20),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                const Text('Cumulative Attendance (Academic Year 2026-2027)', style: AppTypography.titleSmall),
                                const SizedBox(height: 4),
                                Text(
                                  '$_presentDays present out of $_totalDays working days',
                                  style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                                ),
                              ],
                            ),
                            Text(
                              '${_percentage.toStringAsFixed(1)}%',
                              style: AppTypography.displayLarge.copyWith(
                                fontSize: 26,
                                color: _percentage >= 75.0 ? AppColors.success : AppColors.error,
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 12),

                        // Progress Bar
                        ClipRRect(
                          borderRadius: BorderRadius.circular(6),
                          child: LinearProgressIndicator(
                            value: _percentage / 100.0,
                            minHeight: 8,
                            backgroundColor: AppColors.border,
                            valueColor: AlwaysStoppedAnimation<Color>(
                              _percentage >= 75.0 ? AppColors.success : AppColors.error,
                            ),
                          ),
                        ),
                        const SizedBox(height: 12),

                        // CBSE 75% Compliance Rule Banner
                        Container(
                          padding: const EdgeInsets.all(12),
                          decoration: BoxDecoration(
                            color: (_percentage >= 75.0 ? AppColors.success : AppColors.error).withOpacity(0.08),
                            borderRadius: BorderRadius.circular(12),
                            border: Border.all(
                              color: (_percentage >= 75.0 ? AppColors.success : AppColors.error).withOpacity(0.3),
                            ),
                          ),
                          child: Row(
                            children: [
                              Icon(
                                _percentage >= 75.0 ? Icons.check_circle : Icons.warning_amber_rounded,
                                color: _percentage >= 75.0 ? AppColors.success : AppColors.error,
                                size: 20,
                              ),
                              const SizedBox(width: 8),
                              Expanded(
                                child: Text(
                                  _percentage >= 75.0
                                      ? 'Eligible: Attendance satisfies the mandatory CBSE 75% requirement for board exams.'
                                      : 'Warning: Attendance is below the mandatory CBSE 75% threshold.',
                                  style: AppTypography.bodySmall.copyWith(
                                    color: _percentage >= 75.0 ? AppColors.success : AppColors.error,
                                    fontWeight: FontWeight.bold,
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(height: 16),

                        // 4 Metrics Grid
                        Row(
                          children: [
                            Expanded(child: _MetricItem(label: 'Total Days', value: '$_totalDays', color: AppColors.primary)),
                            Expanded(child: _MetricItem(label: 'Present', value: '$_presentDays', color: AppColors.success)),
                            Expanded(child: _MetricItem(label: 'Absent', value: '$_absentDays', color: AppColors.error)),
                            Expanded(child: _MetricItem(label: 'Late', value: '$_lateDays', color: AppColors.warning)),
                          ],
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 24),

                // 3. Past Daily Attendance Log (ATT-016)
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text(
                      l10n.isHindi ? 'दैनिक उपस्थिति इतिहास (पिछले 30 दिन)' : 'Daily Attendance Log (Last 30 Days)',
                      style: AppTypography.titleMedium,
                    ),
                    Text(
                      'Cached Offline',
                      style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted, fontSize: 11),
                    ),
                  ],
                ),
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
                    final isLate = item.status == 'Late';

                    final color = isPresent
                        ? AppColors.success
                        : (isAbsent ? AppColors.error : (isLate ? AppColors.warning : Colors.blue));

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
                            isPresent
                                ? Icons.check
                                : (isAbsent ? Icons.close : (isLate ? Icons.access_time : Icons.timelapse)),
                            color: color,
                            size: 18,
                          ),
                        ),
                        title: Text(
                          '${item.date.day.toString().padLeft(2, '0')}/${item.date.month.toString().padLeft(2, '0')}/${item.date.year}',
                          style: AppTypography.titleSmall,
                        ),
                        subtitle: item.remarks != null
                            ? Text(item.remarks!, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary))
                            : null,
                        trailing: Container(
                          padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                          decoration: BoxDecoration(
                            color: color.withOpacity(0.1),
                            borderRadius: BorderRadius.circular(12),
                            border: Border.all(color: color.withOpacity(0.5)),
                          ),
                          child: Text(
                            item.status,
                            style: AppTypography.labelLarge.copyWith(color: color, fontWeight: FontWeight.bold),
                          ),
                        ),
                      ),
                    );
                  },
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _MetricItem extends StatelessWidget {
  final String label;
  final String value;
  final Color color;

  const _MetricItem({
    required this.label,
    required this.value,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 8),
      child: Column(
        children: [
          Text(value, style: AppTypography.titleLarge.copyWith(color: color, fontWeight: FontWeight.bold)),
          const SizedBox(height: 2),
          Text(label, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary, fontSize: 11)),
        ],
      ),
    );
  }
}
