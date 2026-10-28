import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

class DashboardScreen extends StatelessWidget {
  const DashboardScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Text('Welcome back, Principal', style: AppTypography.displayLarge),
          const SizedBox(height: 6),
          Text(
            'Delhi Public School • Academic Year 2026-2027',
            style: AppTypography.bodyMedium.copyWith(color: AppColors.textMuted),
          ),
          const SizedBox(height: 24),

          // Metric Cards Grid
          Wrap(
            spacing: 16,
            runSpacing: 16,
            children: const [
              _MetricCard(
                title: "Today's Attendance",
                value: '94.2%',
                subtitle: '1,120 of 1,189 present',
                icon: Icons.check_circle_outline,
                iconColor: AppColors.success,
              ),
              _MetricCard(
                title: 'Active Students',
                value: '1,189',
                subtitle: 'Across 12 classes',
                icon: Icons.people_outline,
                iconColor: AppColors.primary,
              ),
              _MetricCard(
                title: 'Offline Sync Queue',
                value: '0',
                subtitle: 'All records synchronized',
                icon: Icons.cloud_done_outlined,
                iconColor: AppColors.success,
              ),
            ],
          ),
          const SizedBox(height: 32),

          // Quick Actions
          const Text('Quick Actions', style: AppTypography.titleLarge),
          const SizedBox(height: 16),
          Wrap(
            spacing: 12,
            runSpacing: 12,
            children: [
              ActionChip(
                avatar: const Icon(Icons.edit_calendar, size: 18),
                label: const Text('Take Attendance'),
                onPressed: () {},
              ),
              ActionChip(
                avatar: const Icon(Icons.person_add, size: 18),
                label: const Text('New Student'),
                onPressed: () {},
              ),
              ActionChip(
                avatar: const Icon(Icons.sync, size: 18),
                label: const Text('Force Sync'),
                onPressed: () {},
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
      width: 280,
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(
        color: AppColors.surface,
        borderRadius: BorderRadius.circular(12),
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
          Text(value, style: AppTypography.displayLarge.copyWith(fontSize: 26)),
          const SizedBox(height: 6),
          Text(subtitle, style: AppTypography.bodySmall),
        ],
      ),
    );
  }
}
