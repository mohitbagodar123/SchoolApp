import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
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
  bool _isFetchingLocation = false;
  bool _requireStaffCheckOut = false;

  final _latCtrl = TextEditingController();
  final _lngCtrl = TextEditingController();
  final _radiusCtrl = TextEditingController(text: '200');
  Map<String, dynamic>? _staffSettings;

  final int _smsUsed = 1420;
  final int _smsCap = 5000;

  double get _smsPercentage => (_smsUsed / _smsCap) * 100.0;

  @override
  void initState() {
    super.initState();
    _loadStaffAttendanceSettings();
  }

  @override
  void dispose() {
    _latCtrl.dispose();
    _lngCtrl.dispose();
    _radiusCtrl.dispose();
    super.dispose();
  }

  Future<void> _loadStaffAttendanceSettings() async {
    final auth = ref.read(authProvider);
    if (auth.isDemoMode || !auth.isAdmin) return;
    try {
      final data = await ref.read(apiClientProvider).getStaffAttendanceSettings();
      if (!mounted) return;
      setState(() {
        _staffSettings = data;
        final lat = data['campusLatitude'];
        final lng = data['campusLongitude'];
        _latCtrl.text = lat != null ? lat.toString() : '';
        _lngCtrl.text = lng != null ? lng.toString() : '';
        _radiusCtrl.text = (data['geofenceRadiusMeters'] ?? 200).toString();
        _requireStaffCheckOut = data['requireStaffCheckOut'] == true;
      });
    } catch (_) {
      // Non-blocking: defaults remain editable
    }
  }

  Future<void> _useCurrentLocation() async {
    setState(() => _isFetchingLocation = true);
    try {
      final enabled = await Geolocator.isLocationServiceEnabled();
      if (!enabled) {
        throw Exception('Location services are disabled on this device.');
      }
      var permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) {
        permission = await Geolocator.requestPermission();
      }
      if (permission == LocationPermission.denied ||
          permission == LocationPermission.deniedForever) {
        throw Exception('Location permission denied.');
      }
      final pos = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(accuracy: LocationAccuracy.high),
      );
      if (!mounted) return;
      setState(() {
        _latCtrl.text = pos.latitude.toStringAsFixed(6);
        _lngCtrl.text = pos.longitude.toStringAsFixed(6);
      });
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Unable to read GPS location: $e'),
          backgroundColor: AppColors.warning,
        ),
      );
    } finally {
      if (mounted) setState(() => _isFetchingLocation = false);
    }
  }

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
    final latText = _latCtrl.text.trim();
    final lngText = _lngCtrl.text.trim();
    final hasLat = latText.isNotEmpty;
    final hasLng = lngText.isNotEmpty;

    if (hasLat != hasLng) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Please enter both Campus Latitude and Longitude, or leave both blank.'),
          backgroundColor: AppColors.warning,
        ),
      );
      return;
    }

    final lat = hasLat ? double.tryParse(latText) : null;
    final lng = hasLng ? double.tryParse(lngText) : null;
    if ((hasLat && (lat == null || lat < -90 || lat > 90)) ||
        (hasLng && (lng == null || lng < -180 || lng > 180))) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Latitude must be between -90 and 90, and Longitude between -180 and 180.'),
          backgroundColor: AppColors.warning,
        ),
      );
      return;
    }

    final radius = int.tryParse(_radiusCtrl.text.trim()) ?? 200;
    if (radius < 20 || radius > 5000) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Geofence radius must be between 20 and 5000 meters.'),
          backgroundColor: AppColors.warning,
        ),
      );
      return;
    }

    setState(() => _isSaving = true);
    final selectedLanguage = ref.read(localeProvider).languageCode;
    final cutOffStr =
        '${_cutOffTime.hour.toString().padLeft(2, '0')}:${_cutOffTime.minute.toString().padLeft(2, '0')}:00';

    bool savedRemote = false;
    final auth = ref.read(authProvider);
    if (!auth.isDemoMode) {
      try {
        final api = ref.read(apiClientProvider);
        await api.updateSchoolSettings({
          'attendanceMode': 'Daily',
          'cutOffTime': cutOffStr,
          'gradingScheme': 'CBSE',
          'smsFallbackEnabled': _smsFallbackEnabled,
          'supportedLanguages': ['en', 'hi'],
        });
        if (auth.isAdmin) {
          await api.updateStaffAttendanceSettings({
            'campusLatitude': lat,
            'campusLongitude': lng,
            'geofenceRadiusMeters': radius,
            'requireStaffCheckOut': _requireStaffCheckOut,
            'staffCheckInTime': _staffSettings?['staffCheckInTime'] ?? '08:00:00',
            'gracePeriodMinutes': _staffSettings?['gracePeriodMinutes'] ?? 15,
            'halfDayCutOffTime': _staffSettings?['halfDayCutOffTime'] ?? '11:00:00',
            'latesPerHalfDayDeduction': _staffSettings?['latesPerHalfDayDeduction'] ?? 3,
            'payrollDayBasis': _staffSettings?['payrollDayBasis'] ?? 'CalendarDays',
            'weeklyOffDays': _staffSettings?['weeklyOffDays'] ?? [0],
          });
        }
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
              // Campus Geofence & Teacher Attendance Verification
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
                          const Icon(Icons.location_on_outlined, color: AppColors.primary, size: 22),
                          const SizedBox(width: 8),
                          const Expanded(
                            child: Text('Campus Geofence (Teacher Attendance)', style: AppTypography.titleMedium),
                          ),
                          OutlinedButton.icon(
                            onPressed: _isFetchingLocation ? null : _useCurrentLocation,
                            icon: _isFetchingLocation
                                ? const SizedBox(
                                    width: 14,
                                    height: 14,
                                    child: CircularProgressIndicator(strokeWidth: 2),
                                  )
                                : const Icon(Icons.my_location, size: 16),
                            label: const Text('Use Current GPS'),
                          ),
                        ],
                      ),
                      const SizedBox(height: 6),
                      Text(
                        'Set school coordinates and allowed check-in radius (20–5000 m) for teacher attendance verification.',
                        style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                      ),
                      const SizedBox(height: 14),
                      Row(
                        children: [
                          Expanded(
                            child: TextField(
                              controller: _latCtrl,
                              keyboardType: const TextInputType.numberWithOptions(decimal: true, signed: true),
                              decoration: const InputDecoration(
                                labelText: 'Campus Latitude',
                                hintText: 'e.g. 28.613939',
                                border: OutlineInputBorder(),
                              ),
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: TextField(
                              controller: _lngCtrl,
                              keyboardType: const TextInputType.numberWithOptions(decimal: true, signed: true),
                              decoration: const InputDecoration(
                                labelText: 'Campus Longitude',
                                hintText: 'e.g. 77.209021',
                                border: OutlineInputBorder(),
                              ),
                            ),
                          ),
                          const SizedBox(width: 10),
                          SizedBox(
                            width: 140,
                            child: TextField(
                              controller: _radiusCtrl,
                              keyboardType: TextInputType.number,
                              decoration: const InputDecoration(
                                labelText: 'Radius (m)',
                                border: OutlineInputBorder(),
                              ),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 8),
                      SwitchListTile(
                        contentPadding: EdgeInsets.zero,
                        value: _requireStaffCheckOut,
                        title: const Text('Require Teacher Check-Out'),
                        subtitle: const Text('Teachers must also verify location when checking out.'),
                        onChanged: (val) => setState(() => _requireStaffCheckOut = val),
                      ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 16),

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
