import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';

class ChildProfile {
  final String id;
  final String name;
  final String className;
  final String admissionNumber;
  final String rollNumber;
  final String todayStatus;
  final double attendancePercentage;
  final String latestExamGrade;

  const ChildProfile({
    required this.id,
    required this.name,
    required this.className,
    required this.admissionNumber,
    required this.rollNumber,
    required this.todayStatus,
    required this.attendancePercentage,
    required this.latestExamGrade,
  });
}

class ChildDashboardScreen extends StatefulWidget {
  const ChildDashboardScreen({super.key});

  @override
  State<ChildDashboardScreen> createState() => _ChildDashboardScreenState();
}

class _ChildDashboardScreenState extends State<ChildDashboardScreen> {
  // Mock children linked to guardian
  final List<ChildProfile> _children = [
    const ChildProfile(
      id: 'c-1',
      name: 'Aarav Sharma',
      className: 'Class 10 - Section A',
      admissionNumber: '2026/001',
      rollNumber: '01',
      todayStatus: 'Present',
      attendancePercentage: 94.2,
      latestExamGrade: 'A1 (92.4%)',
    ),
    const ChildProfile(
      id: 'c-2',
      name: 'Ananya Sharma',
      className: 'Class 6 - Section B',
      admissionNumber: '2026/142',
      rollNumber: '14',
      todayStatus: 'Present',
      attendancePercentage: 96.0,
      latestExamGrade: 'A1 (95.0%)',
    ),
  ];

  int _selectedChildIndex = 0;

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final activeChild = _children[_selectedChildIndex];

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(l10n.parentPortalTab, style: AppTypography.titleMedium),
        actions: [
          IconButton(
            icon: const Icon(Icons.notifications_outlined),
            onPressed: () => context.push('/inbox'),
          ),
        ],
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Multi-Child Switcher
            if (_children.length > 1) ...[
              SizedBox(
                height: 48,
                child: ListView.separated(
                  scrollDirection: Axis.horizontal,
                  itemCount: _children.length,
                  separatorBuilder: (_, __) => const SizedBox(width: 8),
                  itemBuilder: (context, index) {
                    final child = _children[index];
                    final isSelected = index == _selectedChildIndex;

                    return FilterChip(
                      selected: isSelected,
                      label: Text(child.name),
                      avatar: CircleAvatar(
                        backgroundColor: isSelected ? Colors.white : AppColors.primary.withOpacity(0.1),
                        child: Text(
                          child.name[0],
                          style: TextStyle(
                            fontSize: 12,
                            color: isSelected ? AppColors.primary : AppColors.primaryDark,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ),
                      selectedColor: AppColors.primary,
                      labelStyle: TextStyle(
                        color: isSelected ? Colors.white : AppColors.textPrimary,
                        fontWeight: isSelected ? FontWeight.bold : FontWeight.normal,
                      ),
                      onSelected: (val) {
                        setState(() => _selectedChildIndex = index);
                      },
                    );
                  },
                ),
              ),
              const SizedBox(height: 16),
            ],

            // Child Card Header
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
                      radius: 30,
                      backgroundColor: AppColors.primary.withOpacity(0.1),
                      child: Text(
                        activeChild.name[0],
                        style: AppTypography.headlineMedium.copyWith(color: AppColors.primary),
                      ),
                    ),
                    const SizedBox(width: 16),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(activeChild.name, style: AppTypography.titleLarge),
                          const SizedBox(height: 2),
                          Text(activeChild.className, style: AppTypography.bodySmall),
                          Text('Adm: ${activeChild.admissionNumber} • Roll: ${activeChild.rollNumber}',
                              style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted)),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),

            // Today's Attendance Status Alert Banner
            Container(
              padding: const EdgeInsets.all(16),
              decoration: BoxDecoration(
                color: activeChild.todayStatus == 'Present'
                    ? AppColors.success.withOpacity(0.08)
                    : AppColors.error.withOpacity(0.08),
                borderRadius: BorderRadius.circular(16),
                border: Border.all(
                  color: activeChild.todayStatus == 'Present'
                      ? AppColors.success.withOpacity(0.3)
                      : AppColors.error.withOpacity(0.3),
                ),
              ),
              child: Row(
                children: [
                  CircleAvatar(
                    backgroundColor: activeChild.todayStatus == 'Present' ? AppColors.success : AppColors.error,
                    radius: 20,
                    child: Icon(
                      activeChild.todayStatus == 'Present' ? Icons.check : Icons.close,
                      color: Colors.white,
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(l10n.todayStatus, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary)),
                        Text(
                          activeChild.todayStatus == 'Present'
                              ? (l10n.isHindi ? 'आज उपस्थित (समय: 08:15 AM)' : 'Present in School (Marked 08:15 AM)')
                              : (l10n.isHindi ? 'अनुपस्थित (Absence Alert)' : 'Marked Absent Today'),
                          style: AppTypography.titleMedium.copyWith(
                            color: activeChild.todayStatus == 'Present' ? AppColors.success : AppColors.error,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ],
                    ),
                  ),
                  TextButton(
                    onPressed: () => context.push('/attendance/history'),
                    child: Text(l10n.isHindi ? 'कैलेंडर देखें' : 'View Log'),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 16),

            // Quick Stats Row
            Row(
              children: [
                Expanded(
                  child: Card(
                    elevation: 0,
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(14),
                      side: const BorderSide(color: AppColors.border),
                    ),
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Text(l10n.cumulativeAttendance, style: AppTypography.bodySmall),
                              const Icon(Icons.verified, size: 18, color: AppColors.success),
                            ],
                          ),
                          const SizedBox(height: 8),
                          Text(
                            '${activeChild.attendancePercentage.toStringAsFixed(1)}%',
                            style: AppTypography.headlineMedium.copyWith(
                              color: activeChild.attendancePercentage >= 75 ? AppColors.success : AppColors.error,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                          Text(
                            l10n.isHindi ? '75% सीबीएसई मानदंड पूरा' : 'Complies with 75% rule',
                            style: AppTypography.bodySmall.copyWith(fontSize: 11, color: AppColors.textSecondary),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Card(
                    elevation: 0,
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(14),
                      side: const BorderSide(color: AppColors.border),
                    ),
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Text(l10n.reportCard, style: AppTypography.bodySmall),
                              const Icon(Icons.description_outlined, size: 18, color: AppColors.primary),
                            ],
                          ),
                          const SizedBox(height: 8),
                          Text(
                            activeChild.latestExamGrade,
                            style: AppTypography.headlineMedium.copyWith(
                              color: AppColors.primary,
                              fontWeight: FontWeight.bold,
                              fontSize: 20,
                            ),
                          ),
                          InkWell(
                            onTap: () => context.push('/parent/report-card'),
                            child: Text(
                              l10n.isHindi ? 'प्रगति पत्र खोलें →' : 'View Report Card →',
                              style: AppTypography.bodySmall.copyWith(
                                fontSize: 11,
                                color: AppColors.primary,
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 24),

            // Recent School Notices
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Text(l10n.announcements, style: AppTypography.titleMedium),
                TextButton(
                  onPressed: () => context.push('/inbox'),
                  child: Text(l10n.isHindi ? 'सभी देखें' : 'View All'),
                ),
              ],
            ),
            const SizedBox(height: 8),

            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(14),
                side: const BorderSide(color: AppColors.border),
              ),
              child: ListTile(
                leading: CircleAvatar(
                  backgroundColor: AppColors.primary.withOpacity(0.1),
                  child: const Icon(Icons.campaign, color: AppColors.primary),
                ),
                title: const Text('Term 1 Parent-Teacher Meeting (PTM)'),
                subtitle: const Text('Scheduled for Saturday, 10:00 AM - 1:00 PM. Report card distribution.'),
                trailing: const Icon(Icons.arrow_forward_ios, size: 14),
                onTap: () => context.push('/inbox'),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
