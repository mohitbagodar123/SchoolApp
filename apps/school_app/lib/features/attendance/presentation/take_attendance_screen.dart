import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';

enum AttendanceStatusState { present, absent, late, halfDay }

class StudentRosterItem {
  final String id;
  final String name;
  final String admissionNumber;
  final int rollNumber;
  AttendanceStatusState status;
  String? remarks;

  StudentRosterItem({
    required this.id,
    required this.name,
    required this.admissionNumber,
    required this.rollNumber,
    this.status = AttendanceStatusState.present,
    this.remarks,
  });
}

class TakeAttendanceScreen extends ConsumerStatefulWidget {
  final String sectionName;
  final String className;

  const TakeAttendanceScreen({
    super.key,
    this.sectionName = 'Section A',
    this.className = 'Class 10',
  });

  @override
  ConsumerState<TakeAttendanceScreen> createState() => _TakeAttendanceScreenState();
}

class _TakeAttendanceScreenState extends ConsumerState<TakeAttendanceScreen> {
  final DateTime _selectedDate = DateTime.now();
  bool _isSubmitting = false;

  // Mock initial roster with default all present
  final List<StudentRosterItem> _roster = [
    StudentRosterItem(id: 's-1', name: 'Aarav Sharma', admissionNumber: '2026/001', rollNumber: 1),
    StudentRosterItem(id: 's-2', name: 'Diya Patel', admissionNumber: '2026/002', rollNumber: 2),
    StudentRosterItem(id: 's-3', name: 'Ishaan Verma', admissionNumber: '2026/003', rollNumber: 3),
    StudentRosterItem(id: 's-4', name: 'Kavya Nair', admissionNumber: '2026/004', rollNumber: 4),
    StudentRosterItem(id: 's-5', name: 'Rohan Gupta', admissionNumber: '2026/005', rollNumber: 5),
    StudentRosterItem(id: 's-6', name: 'Ananya Singh', admissionNumber: '2026/006', rollNumber: 6),
    StudentRosterItem(id: 's-7', name: 'Aditya Kumar', admissionNumber: '2026/007', rollNumber: 7),
    StudentRosterItem(id: 's-8', name: 'Meera Iyer', admissionNumber: '2026/008', rollNumber: 8),
  ];

  int get _presentCount => _roster.where((s) => s.status == AttendanceStatusState.present).length;
  int get _absentCount => _roster.where((s) => s.status == AttendanceStatusState.absent).length;
  int get _lateCount => _roster.where((s) => s.status == AttendanceStatusState.late).length;

  void _cycleStatus(StudentRosterItem student) {
    setState(() {
      switch (student.status) {
        case AttendanceStatusState.present:
          student.status = AttendanceStatusState.absent;
          break;
        case AttendanceStatusState.absent:
          student.status = AttendanceStatusState.late;
          break;
        case AttendanceStatusState.late:
          student.status = AttendanceStatusState.halfDay;
          break;
        case AttendanceStatusState.halfDay:
          student.status = AttendanceStatusState.present;
          break;
      }
    });
  }

  void _markAllPresent() {
    setState(() {
      for (var s in _roster) {
        s.status = AttendanceStatusState.present;
      }
    });
  }

  Future<void> _submitAttendance() async {
    setState(() => _isSubmitting = true);

    final syncManager = ref.read(syncManagerProvider);
    final payload = {
      'sectionName': widget.sectionName,
      'className': widget.className,
      'date': _selectedDate.toIso8601String().split('T').first,
      'entries': _roster
          .map((s) => {
                'studentId': s.id,
                'status': s.status.name,
                if (s.remarks != null) 'remarks': s.remarks,
              })
          .toList(),
    };

    final op = await syncManager.enqueue('attendance_session', payload);

    bool syncedNow = false;
    try {
      final synced = await syncManager.synchronize();
      syncedNow = synced > 0;
    } catch (_) {
      syncedNow = false;
    }

    if (!mounted) return;
    setState(() => _isSubmitting = false);

    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(
          syncedNow
              ? 'Attendance synced (${widget.className} - ${widget.sectionName}: $_presentCount P, $_absentCount A)'
              : 'Saved offline (op ${op.opId.substring(0, 8)}): $_presentCount P, $_absentCount A — will sync automatically.',
        ),
        backgroundColor: syncedNow ? AppColors.success : AppColors.warning,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text('${widget.className} - ${widget.sectionName}', style: AppTypography.titleMedium),
        actions: [
          TextButton.icon(
            onPressed: _markAllPresent,
            icon: const Icon(Icons.check_circle_outline, size: 18),
            label: Text(l10n.isHindi ? 'सभी उपस्थित' : 'All Present'),
          ),
        ],
      ),
      body: Column(
        children: [
          // Header summary cards
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
            color: AppColors.surface,
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceAround,
              children: [
                _buildSummaryBadge(
                  label: l10n.presentLabel,
                  count: _presentCount,
                  color: AppColors.success,
                  icon: Icons.check,
                ),
                _buildSummaryBadge(
                  label: l10n.absentLabel,
                  count: _absentCount,
                  color: AppColors.error,
                  icon: Icons.close,
                ),
                _buildSummaryBadge(
                  label: l10n.lateLabel,
                  count: _lateCount,
                  color: AppColors.warning,
                  icon: Icons.access_time,
                ),
                _buildSummaryBadge(
                  label: l10n.isHindi ? 'कुल' : 'Total',
                  count: _roster.length,
                  color: AppColors.primary,
                  icon: Icons.group,
                ),
              ],
            ),
          ),
          const Divider(height: 1, color: AppColors.border),

          // Instructions & Cutoff Banner
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
            color: AppColors.primary.withOpacity(0.04),
            child: Row(
              children: [
                const Icon(Icons.info_outline, size: 16, color: AppColors.primary),
                const SizedBox(width: 8),
                Expanded(
                  child: Text(
                    l10n.isHindi
                        ? 'अंगूठे से टैप करके अनुपस्थिति / देरी बदलें (कट-ऑफ: 11:00 AM)'
                        : 'Tap status to cycle: Present → Absent → Late (Cut-off: 11:00 AM)',
                    style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                  ),
                ),
              ],
            ),
          ),

          // Student roster list
          Expanded(
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: _roster.length,
              separatorBuilder: (_, __) => const SizedBox(height: 8),
              itemBuilder: (context, index) {
                final student = _roster[index];
                return _buildStudentTile(student, l10n);
              },
            ),
          ),

          // Bottom Action bar
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: AppColors.surface,
              boxShadow: [
                BoxShadow(
                  color: Colors.black.withOpacity(0.05),
                  offset: const Offset(0, -2),
                  blurRadius: 4,
                ),
              ],
            ),
            child: SafeArea(
              child: SizedBox(
                width: double.infinity,
                height: 48,
                child: FilledButton.icon(
                  onPressed: _isSubmitting ? null : _submitAttendance,
                  style: FilledButton.styleFrom(
                    backgroundColor: AppColors.primary,
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                  ),
                  icon: _isSubmitting
                      ? const SizedBox(width: 20, height: 20, child: CircularProgressIndicator(color: Colors.white, strokeWidth: 2))
                      : const Icon(Icons.save_outlined),
                  label: Text(l10n.submitAttendance, style: AppTypography.labelLarge.copyWith(color: Colors.white)),
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildSummaryBadge({
    required String label,
    required int count,
    required Color color,
    required IconData icon,
  }) {
    return Column(
      children: [
        Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: 16, color: color),
            const SizedBox(width: 4),
            Text(
              '$count',
              style: AppTypography.titleLarge.copyWith(color: color, fontWeight: FontWeight.bold),
            ),
          ],
        ),
        Text(label, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary)),
      ],
    );
  }

  Widget _buildStudentTile(StudentRosterItem student, VidyalayaLocalizations l10n) {
    Color badgeColor;
    String badgeText;
    IconData badgeIcon;

    switch (student.status) {
      case AttendanceStatusState.present:
        badgeColor = AppColors.success;
        badgeText = l10n.presentLabel;
        badgeIcon = Icons.check;
        break;
      case AttendanceStatusState.absent:
        badgeColor = AppColors.error;
        badgeText = l10n.absentLabel;
        badgeIcon = Icons.close;
        break;
      case AttendanceStatusState.late:
        badgeColor = AppColors.warning;
        badgeText = l10n.lateLabel;
        badgeIcon = Icons.access_time;
        break;
      case AttendanceStatusState.halfDay:
        badgeColor = Colors.blue;
        badgeText = l10n.halfDayLabel;
        badgeIcon = Icons.timelapse;
        break;
    }

    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(
          color: student.status == AttendanceStatusState.absent ? AppColors.error.withOpacity(0.4) : AppColors.border,
        ),
      ),
      color: student.status == AttendanceStatusState.absent ? AppColors.error.withOpacity(0.04) : AppColors.surface,
      child: ListTile(
        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 4),
        onTap: () {
          context.push(
            '/attendance/history?name=${Uri.encodeComponent(student.name)}&adm=${Uri.encodeComponent(student.admissionNumber)}&roll=${student.rollNumber}',
          );
        },
        leading: CircleAvatar(
          backgroundColor: AppColors.primary.withOpacity(0.1),
          foregroundColor: AppColors.primary,
          child: Text('${student.rollNumber}', style: const TextStyle(fontWeight: FontWeight.bold)),
        ),
        title: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Flexible(child: Text(student.name, style: AppTypography.titleMedium)),
            const SizedBox(width: 4),
            const Icon(Icons.info_outline, size: 16, color: AppColors.primary),
          ],
        ),
        subtitle: Text('Adm: ${student.admissionNumber} • Tap for history', style: AppTypography.bodySmall),
        trailing: InkWell(
          onTap: () => _cycleStatus(student),
          borderRadius: BorderRadius.circular(20),
          child: AnimatedContainer(
            duration: const Duration(milliseconds: 200),
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
            decoration: BoxDecoration(
              color: badgeColor.withOpacity(0.12),
              borderRadius: BorderRadius.circular(20),
              border: Border.all(color: badgeColor, width: 1.5),
            ),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                Icon(badgeIcon, size: 16, color: badgeColor),
                const SizedBox(width: 4),
                Text(
                  badgeText,
                  style: AppTypography.labelLarge.copyWith(color: badgeColor, fontWeight: FontWeight.bold),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
