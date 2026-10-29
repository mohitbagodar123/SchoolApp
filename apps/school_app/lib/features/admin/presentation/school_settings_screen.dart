import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';

class SchoolSettingsScreen extends StatefulWidget {
  const SchoolSettingsScreen({super.key});

  @override
  State<SchoolSettingsScreen> createState() => _SchoolSettingsScreenState();
}

class _SchoolSettingsScreenState extends State<SchoolSettingsScreen> {
  TimeOfDay _cutOffTime = const TimeOfDay(hour: 11, minute: 0);
  bool _smsFallbackEnabled = true;
  String _selectedLanguage = 'en';
  bool _isSaving = false;

  final int _smsUsed = 1420;
  final int _smsCap = 5000;

  double get _smsPercentage => (_smsUsed / _smsCap) * 100.0;

  Future<void> _selectCutOffTime() async {
    final picked = await showTimePicker(
      context: context,
      initialTime: _cutOffTime,
    );
    if (picked != null) {
      setState(() => _cutOffTime = picked);
    }
  }

  Future<void> _saveSettings() async {
    setState(() => _isSaving = true);
    await Future.delayed(const Duration(milliseconds: 600));
    if (!mounted) return;
    setState(() => _isSaving = false);

    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text('School settings updated and audited successfully.'),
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
        title: Text(l10n.settingsTab, style: AppTypography.titleMedium),
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // School Metadata Card
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        const Icon(Icons.school, color: AppColors.primary, size: 28),
                        const SizedBox(width: 12),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text('Delhi Public School', style: AppTypography.titleLarge),
                              Text('Code: DPS001 • Board: CBSE (New Delhi)', style: AppTypography.bodySmall),
                            ],
                          ),
                        ),
                      ],
                    ),
                    const Divider(height: 24, color: AppColors.border),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text('Current Academic Year:', style: AppTypography.bodySmall),
                        Text('2026-2027 (Active)', style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.bold, color: AppColors.success)),
                      ],
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),

            // SMS Consumption & Monthly Budget Gauge (PLT-003)
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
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
                        Text('Monthly SMS Quota & Budget', style: AppTypography.titleSmall),
                        Text(
                          '$_smsUsed / $_smsCap (${_smsPercentage.toStringAsFixed(1)}%)',
                          style: AppTypography.bodySmall.copyWith(
                            fontWeight: FontWeight.bold,
                            color: _smsPercentage >= 80 ? AppColors.warning : AppColors.primary,
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 10),
                    LinearProgressIndicator(
                      value: _smsUsed / _smsCap,
                      backgroundColor: AppColors.border,
                      valueColor: AlwaysStoppedAnimation<Color>(
                        _smsPercentage >= 80 ? AppColors.warning : AppColors.primary,
                      ),
                      borderRadius: BorderRadius.circular(6),
                      minHeight: 10,
                    ),
                    const SizedBox(height: 8),
                    Text(
                      'Indian DLT-compliant gateway active. SMS fallback fires 3 minutes after FCM push if unread.',
                      style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted, fontSize: 11),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),

            // Operational Parameters
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Column(
                children: [
                  ListTile(
                    title: const Text('Daily Attendance Cut-Off Time'),
                    subtitle: const Text('After cut-off, teacher edits require administrative change request.'),
                    trailing: OutlinedButton(
                      onPressed: _selectCutOffTime,
                      child: Text(
                        '${_cutOffTime.hour.toString().padLeft(2, '0')}:${_cutOffTime.minute.toString().padLeft(2, '0')}',
                        style: const TextStyle(fontWeight: FontWeight.bold),
                      ),
                    ),
                  ),
                  const Divider(height: 1, color: AppColors.divider),
                  SwitchListTile(
                    value: _smsFallbackEnabled,
                    title: const Text('Enable Automated SMS Fallback'),
                    subtitle: const Text('Sends SMS if FCM absence alert is unread after 3 minutes.'),
                    onChanged: (val) => setState(() => _smsFallbackEnabled = val),
                  ),
                  const Divider(height: 1, color: AppColors.divider),
                  ListTile(
                    title: const Text('App Display Language'),
                    subtitle: const Text('Switch between English and Hindi (हिन्दी)'),
                    trailing: SegmentedButton<String>(
                      segments: const [
                        ButtonSegment(value: 'en', label: Text('English')),
                        ButtonSegment(value: 'hi', label: Text('हिन्दी')),
                      ],
                      selected: {_selectedLanguage},
                      onSelectionChanged: (val) => setState(() => _selectedLanguage = val.first),
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 24),

            // Data Feed & Onboarding Tools
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('Institutional Onboarding & Data Feed', style: AppTypography.titleMedium),
                    const SizedBox(height: 6),
                    Text(
                      'Manage school hierarchy, academic sessions, and bulk ingest student & staff CSV records.',
                      style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                    ),
                    const SizedBox(height: 16),
                    Row(
                      children: [
                        Expanded(
                          child: OutlinedButton.icon(
                            icon: const Icon(Icons.apartment, size: 18),
                            label: const Text('Onboarding Wizard'),
                            onPressed: () => context.push('/admin/onboard'),
                          ),
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: FilledButton.tonalIcon(
                            icon: const Icon(Icons.cloud_upload, size: 18),
                            label: const Text('CSV Import Feed'),
                            onPressed: () => context.push('/admin/import'),
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 24),

            // Save Settings Button
            SizedBox(
              width: double.infinity,
              height: 48,
              child: FilledButton.icon(
                onPressed: _isSaving ? null : _saveSettings,
                style: FilledButton.styleFrom(
                  backgroundColor: AppColors.primary,
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                ),
                icon: _isSaving
                    ? const SizedBox(width: 20, height: 20, child: CircularProgressIndicator(color: Colors.white, strokeWidth: 2))
                    : const Icon(Icons.check),
                label: const Text('Save School Configuration', style: TextStyle(color: Colors.white, fontWeight: FontWeight.bold)),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
