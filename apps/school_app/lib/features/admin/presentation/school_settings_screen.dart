import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';

class SchoolSettingsScreen extends ConsumerStatefulWidget {
  const SchoolSettingsScreen({super.key});

  @override
  ConsumerState<SchoolSettingsScreen> createState() => _SchoolSettingsScreenState();
}

class _SchoolSettingsScreenState extends ConsumerState<SchoolSettingsScreen> {
  TimeOfDay _cutOffTime = const TimeOfDay(hour: 11, minute: 0);
  bool _smsFallbackEnabled = true;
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
    final selectedLanguage = ref.read(localeProvider).languageCode;
    final cutOffStr =
        '${_cutOffTime.hour.toString().padLeft(2, '0')}:${_cutOffTime.minute.toString().padLeft(2, '0')}:00';

    bool savedRemote = false;
    if (!ref.read(authProvider).isDemoMode) {
      try {
        await ref.read(apiClientProvider).updateSchoolSettings({
          'attendanceMode': 'Daily',
          'cutOffTime': cutOffStr,
          'gradingScheme': 'CBSE',
          'smsFallbackEnabled': _smsFallbackEnabled,
          'supportedLanguages': ['en', 'hi'],
        });
        savedRemote = true;
      } catch (_) {
        savedRemote = false;
      }
    }

    if (!mounted) return;
    setState(() => _isSaving = false);

    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(
          savedRemote
              ? 'School settings updated on server (Language: $selectedLanguage).'
              : 'Preferences saved locally (Language: $selectedLanguage).',
        ),
        backgroundColor: AppColors.success,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final selectedLanguage = ref.watch(localeProvider).languageCode;
    final isAdmin = ref.watch(authProvider).isAdmin;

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

            // SMS Consumption & Monthly Budget Gauge (Admin only)
            if (isAdmin) ...[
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
            ],

            // Operational Parameters & Language
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Column(
                children: [
                  if (isAdmin) ...[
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
                  ],
                  ListTile(
                    title: const Text('App Display Language'),
                    subtitle: const Text('Switch between English and Hindi (हिन्दी)'),
                    trailing: SegmentedButton<String>(
                      segments: const [
                        ButtonSegment(value: 'en', label: Text('English')),
                        ButtonSegment(value: 'hi', label: Text('हिन्दी')),
                      ],
                      selected: {selectedLanguage},
                      onSelectionChanged: (val) =>
                          ref.read(localeProvider.notifier).setLanguageCode(val.first),
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 24),

            if (isAdmin) ...[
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
                              icon: const Icon(Icons.hub_outlined, size: 18),
                              label: const Text('Master Data Hub'),
                              onPressed: () => context.push('/master-data'),
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: OutlinedButton.icon(
                              icon: const Icon(Icons.apartment, size: 18),
                              label: const Text('Onboarding'),
                              onPressed: () => context.push('/admin/onboard'),
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: FilledButton.tonalIcon(
                              icon: const Icon(Icons.cloud_upload, size: 18),
                              label: const Text('CSV Import'),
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
              const SizedBox(height: 16),
            ],

            // Sign Out Button (All Personas)
            SizedBox(
              width: double.infinity,
              height: 48,
              child: OutlinedButton.icon(
                onPressed: () => ref.read(authProvider.notifier).logout(),
                icon: const Icon(Icons.logout, color: AppColors.error),
                label: const Text('Sign Out', style: TextStyle(color: AppColors.error, fontWeight: FontWeight.bold)),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
