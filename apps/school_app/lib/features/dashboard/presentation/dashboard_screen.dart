import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

class DashboardScreen extends StatelessWidget {
  const DashboardScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Text('School Administration', style: AppTypography.displayLarge),
          const SizedBox(height: 6),
          Text(
            'Delhi Public School • Academic Year 2026-2027',
            style: AppTypography.bodyMedium.copyWith(color: AppColors.textMuted),
          ),
          const SizedBox(height: 20),

          // Actionable Alert: Missing Attendance Submissions Banner (ADM-001)
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: AppColors.warning.withOpacity(0.08),
              borderRadius: BorderRadius.circular(16),
              border: BorderSide(color: AppColors.warning.withOpacity(0.4)),
            ),
            child: Row(
              children: [
                const Icon(Icons.warning_amber_rounded, color: AppColors.warning, size: 28),
                const SizedBox(width: 16),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Missing Morning Attendance',
                        style: AppTypography.titleSmall.copyWith(color: AppColors.warning, fontWeight: FontWeight.bold),
                      ),
                      const SizedBox(height: 2),
                      const Text(
                        '2 sections (Class 10-B, Class 8-A) have not submitted morning attendance.',
                        style: AppTypography.bodySmall,
                      ),
                    ],
                  ),
                ),
                FilledButton.tonal(
                  onPressed: () => context.push('/attendance/take'),
                  child: const Text('Review'),
                ),
              ],
            ),
          ),
          const SizedBox(height: 24),

          // Metric Cards Grid (ADM-001)
          Wrap(
            spacing: 16,
            runSpacing: 16,
            children: [
              const _MetricCard(
                title: "Today's Attendance",
                value: '94.2%',
                subtitle: '1,120 of 1,189 present (69 absent)',
                icon: Icons.check_circle_outline,
                iconColor: AppColors.success,
              ),
              const _MetricCard(
                title: 'Unpublished Marks',
                value: '3 Sheets',
                subtitle: 'Term 1 Mathematics & Science',
                icon: Icons.pending_actions,
                iconColor: AppColors.primary,
              ),
              const _MetricCard(
                title: 'Daily Notices Delivered',
                value: '98.5%',
                subtitle: '475 of 482 delivered via Push/SMS',
                icon: Icons.mark_email_read_outlined,
                iconColor: AppColors.success,
              ),
              const _MetricCard(
                title: 'Offline Sync Status',
                value: 'Synced',
                subtitle: 'All classroom ops synced to cloud',
                icon: Icons.cloud_done_outlined,
                iconColor: AppColors.success,
              ),
            ],
          ),
          const SizedBox(height: 32),

          // Quick Navigation Hub
          const Text('Operations & Workflows', style: AppTypography.titleLarge),
          const SizedBox(height: 16),

          Wrap(
            spacing: 12,
            runSpacing: 12,
            children: [
              ActionChip(
                avatar: const Icon(Icons.fact_check, size: 18, color: AppColors.primary),
                label: const Text('Take Attendance'),
                onPressed: () => context.push('/attendance/take'),
              ),
              ActionChip(
                avatar: const Icon(Icons.calendar_month, size: 18, color: AppColors.primary),
                label: const Text('Attendance History'),
                onPressed: () => context.push('/attendance/history'),
              ),
              ActionChip(
                avatar: const Icon(Icons.edit_note, size: 18, color: AppColors.primary),
                label: const Text('Marks Entry'),
                onPressed: () => context.push('/marks/entry'),
              ),
              ActionChip(
                avatar: const Icon(Icons.verified, size: 18, color: AppColors.primary),
                label: const Text('Approve Mark Sheets'),
                onPressed: () => context.push('/marks/approval'),
              ),
              ActionChip(
                avatar: const Icon(Icons.family_restroom, size: 18, color: AppColors.primary),
                label: const Text('Parent Portal & Report Card'),
                onPressed: () => context.push('/parent'),
              ),
              ActionChip(
                avatar: const Icon(Icons.campaign, size: 18, color: AppColors.primary),
                label: const Text('Compose Announcement'),
                onPressed: () => context.push('/compose'),
              ),
              ActionChip(
                avatar: const Icon(Icons.inbox, size: 18, color: AppColors.primary),
                label: const Text('Messages & Inbox'),
                onPressed: () => context.push('/inbox'),
              ),
              ActionChip(
                avatar: const Icon(Icons.cloud_upload, size: 18, color: AppColors.primary),
                label: const Text('CSV Import & Data Feed'),
                onPressed: () => context.push('/admin/import'),
              ),
              ActionChip(
                avatar: const Icon(Icons.apartment, size: 18, color: AppColors.primary),
                label: const Text('School Onboarding Wizard'),
                onPressed: () => context.push('/admin/onboard'),
              ),
              ActionChip(
                avatar: const Icon(Icons.settings, size: 18, color: AppColors.primary),
                label: const Text('School Settings & Cut-Off'),
                onPressed: () => context.push('/settings'),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _MetricCard extends StatelessWidget {
  final String title;
  final String value;
  final String subtitle;
  final IconData icon;
  final Color iconColor;

  const _MetricCard({
    required this.title,
    required this.value,
    required this.subtitle,
    required this.icon,
    required this.iconColor,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 260,
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(
        color: AppColors.surface,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: AppColors.border),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(title, style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w600)),
              Icon(icon, color: iconColor, size: 20),
            ],
          ),
          const SizedBox(height: 12),
          Text(value, style: AppTypography.displayLarge.copyWith(fontSize: 24)),
          const SizedBox(height: 6),
          Text(subtitle, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary)),
        ],
      ),
    );
  }
}
