import 'dart:typed_data';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/utils/image_bytes_validator.dart';
import '../../../core/widgets/signature_capture_dialog.dart';
import '../../timetable/models/timetable_item.dart';
import '../../timetable/presentation/widgets/timetable_schedule_config_dialog.dart';

class SchoolSettingsScreen extends ConsumerStatefulWidget {
  const SchoolSettingsScreen({super.key});

  @override
  ConsumerState<SchoolSettingsScreen> createState() => _SchoolSettingsScreenState();
}

class _SchoolSettingsScreenState extends ConsumerState<SchoolSettingsScreen> {
  TimeOfDay _cutOffTime = const TimeOfDay(hour: 11, minute: 0);
  bool _isSaving = false;
  bool _isFetchingLocation = false;
  bool _requireStaffCheckOut = false;

  final _geofenceFormKey = GlobalKey<FormState>();
  bool _geofenceSubmitted = false;
  final _latCtrl = TextEditingController();
  final _lngCtrl = TextEditingController();
  final _radiusCtrl = TextEditingController(text: '200');
  Map<String, dynamic>? _staffSettings;

  Map<String, dynamic>? _schoolSignatures;
  final Map<String, Uint8List> _signatureThumbnails = {};
  bool _mySignatureConfigured = false;
  Uint8List? _mySignatureBytes;
  bool _loadingSignatures = false;
  String? _currentAcademicYearLabel;

  @override
  void initState() {
    super.initState();
    _loadStaffAttendanceSettings();
    _loadSignatures();
    _loadCurrentAcademicYear();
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

  Future<void> _loadCurrentAcademicYear() async {
    final auth = ref.read(authProvider);
    if (auth.isDemoMode) {
      setState(() => _currentAcademicYearLabel = '2026-2027 (Active)');
      return;
    }
    try {
      final years = await ref.read(apiClientProvider).getAcademicYears();
      if (!mounted) return;
      final parsed = years
          .whereType<Map>()
          .map((e) => Map<String, dynamic>.from(e))
          .toList();
      if (parsed.isEmpty) {
        setState(() => _currentAcademicYearLabel = 'Not configured');
        return;
      }
      final current = parsed.firstWhere(
        (y) => y['isCurrent'] == true,
        orElse: () => parsed.first,
      );
      final name = current['name']?.toString() ?? 'Not configured';
      final isCurrent = current['isCurrent'] == true;
      setState(() {
        _currentAcademicYearLabel = isCurrent ? '$name (Active)' : name;
      });
    } catch (_) {
      // Non-blocking
    }
  }

  Future<void> _loadSignatures() async {
    final auth = ref.read(authProvider);
    if (auth.isDemoMode) return;
    final api = ref.read(apiClientProvider);
    setState(() => _loadingSignatures = true);
    try {
      if (auth.isAdmin) {
        final sigs = await api.getSchoolSignatures();
        final thumbs = <String, Uint8List>{};
        for (final entry in {
          'principal': sigs['principal'],
          'seal': sigs['seal'],
          'exam-controller': sigs['examController'],
          'authorized-signatory': sigs['authorizedSignatory'],
        }.entries) {
          final slot = entry.value as Map<String, dynamic>?;
          if (slot?['isConfigured'] == true) {
            try {
              final bytes = await api.getSchoolSignatureImageBytes(entry.key);
              if (bytes.isNotEmpty) thumbs[entry.key] = Uint8List.fromList(bytes);
            } catch (_) {}
          }
        }
        if (mounted) {
          setState(() {
            _schoolSignatures = sigs;
            _signatureThumbnails
              ..clear()
              ..addAll(thumbs);
          });
        }
      } else if (auth.isTeacher) {
        final me = await api.getMyStaffSignature();
        Uint8List? bytes;
        if (me['isConfigured'] == true && me['staffId'] != null) {
          final raw = await api.getStaffSignatureImageBytes(me['staffId'].toString());
          if (raw.isNotEmpty) bytes = Uint8List.fromList(raw);
        }
        if (mounted) {
          setState(() {
            _mySignatureConfigured = me['isConfigured'] == true;
            _mySignatureBytes = bytes;
          });
        }
      }
    } catch (_) {
      // Non-blocking
    } finally {
      if (mounted) setState(() => _loadingSignatures = false);
    }
  }

  Future<void> _captureSchoolSignature(String role, String title, {bool showName = true, String? currentName}) async {
    final res = await showDialog<SignatureCaptureResult>(
      context: context,
      builder: (_) => SignatureCaptureDialog(
        title: title,
        showSignatoryName: showName,
        initialSignatoryName: currentName,
      ),
    );
    if (res == null || !mounted) return;
    try {
      await ref.read(apiClientProvider).uploadSchoolSignature(
            role,
            res.bytes,
            res.fileName,
            signatoryName: res.signatoryName,
          );
      await _loadSignatures();
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Signature saved.'), backgroundColor: AppColors.success),
        );
      }
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _deleteSchoolSignature(String role) async {
    try {
      await ref.read(apiClientProvider).deleteSchoolSignature(role);
      await _loadSignatures();
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _captureMySignature() async {
    final res = await showDialog<SignatureCaptureResult>(
      context: context,
      builder: (_) => const SignatureCaptureDialog(title: 'My Class Teacher Signature'),
    );
    if (res == null || !mounted) return;
    try {
      await ref.read(apiClientProvider).uploadMyStaffSignature(res.bytes, res.fileName);
      await _loadSignatures();
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Your digital signature has been saved.'), backgroundColor: AppColors.success),
        );
      }
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _deleteMySignature() async {
    try {
      await ref.read(apiClientProvider).deleteMyStaffSignature();
      await _loadSignatures();
    } catch (e) {
      if (mounted) ErrorPresenter.showSnackBar(context, e);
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
    if (!(_geofenceFormKey.currentState?.validate() ?? true)) {
      setState(() => _geofenceSubmitted = true);
      return;
    }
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
                side: BorderSide(color: context.borderColor),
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
                    Divider(height: 24, color: context.borderColor),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text('Current Academic Year:', style: AppTypography.bodySmall),
                        Text(
                          _currentAcademicYearLabel ?? 'Loading...',
                          style: AppTypography.bodySmall.copyWith(
                            fontWeight: FontWeight.bold,
                            color: _currentAcademicYearLabel == 'Not configured'
                                ? AppColors.warning
                                : AppColors.success,
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),

            // Operational Parameters & Language
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: BorderSide(color: context.borderColor),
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
                    Divider(height: 1, color: context.dividerColor),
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
                  side: BorderSide(color: context.borderColor),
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
                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                      ),
                      const SizedBox(height: 14),
                      Form(
                        key: _geofenceFormKey,
                        autovalidateMode:
                            _geofenceSubmitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                        child: Row(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Expanded(
                              child: TextFormField(
                                controller: _latCtrl,
                                keyboardType: const TextInputType.numberWithOptions(decimal: true, signed: true),
                                validator: (v) {
                                  final text = v?.trim() ?? '';
                                  final hasLng = _lngCtrl.text.trim().isNotEmpty;
                                  if (text.isEmpty && hasLng) return l10n.valRequired;
                                  if (text.isEmpty) return null;
                                  return AppValidators.numberRange(l10n, -90, 90, isRequired: false)(text);
                                },
                                decoration: const InputDecoration(
                                  labelText: 'Campus Latitude',
                                  hintText: 'e.g. 28.613939',
                                  border: OutlineInputBorder(),
                                ),
                              ),
                            ),
                            const SizedBox(width: 10),
                            Expanded(
                              child: TextFormField(
                                controller: _lngCtrl,
                                keyboardType: const TextInputType.numberWithOptions(decimal: true, signed: true),
                                validator: (v) {
                                  final text = v?.trim() ?? '';
                                  final hasLat = _latCtrl.text.trim().isNotEmpty;
                                  if (text.isEmpty && hasLat) return l10n.valRequired;
                                  if (text.isEmpty) return null;
                                  return AppValidators.numberRange(l10n, -180, 180, isRequired: false)(text);
                                },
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
                              child: TextFormField(
                                controller: _radiusCtrl,
                                keyboardType: TextInputType.number,
                                inputFormatters: AppInputFormatters.digitsOnly(maxLength: 4),
                                validator: AppValidators.numberRange(l10n, 20, 5000),
                                decoration: const InputDecoration(
                                  labelText: 'Radius (m) *',
                                  border: OutlineInputBorder(),
                                ),
                              ),
                            ),
                          ],
                        ),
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
                  side: BorderSide(color: context.borderColor),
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
                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                      ),
                      const SizedBox(height: 16),
                      Wrap(
                        spacing: 8,
                        runSpacing: 8,
                        children: [
                          OutlinedButton.icon(
                            icon: const Icon(Icons.hub_outlined, size: 18),
                            label: const Text('Master Data Hub'),
                            onPressed: () => context.push('/master-data'),
                          ),
                          FilledButton.tonalIcon(
                            icon: const Icon(Icons.cloud_upload, size: 18),
                            label: const Text('CSV Import'),
                            onPressed: () => context.push('/admin/import'),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 24),

              // Official Signatures & School Seal
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          const Icon(Icons.draw_outlined, color: AppColors.primary),
                          const SizedBox(width: 8),
                          const Expanded(
                            child: Text('Official Signatures & School Seal', style: AppTypography.titleMedium),
                          ),
                          if (_loadingSignatures)
                            const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2)),
                        ],
                      ),
                      const SizedBox(height: 6),
                      Text(
                        'Automatically embedded into Report Cards, Admit Cards, ID Cards, Transfer Certificates, Fee Receipts, and Payslips.',
                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                      ),
                      const SizedBox(height: 12),
                      ...[
                        ('principal', 'Principal Signature', 'principal', true),
                        ('seal', 'School Seal / Stamp', 'seal', false),
                        ('exam-controller', 'Controller of Exams', 'examController', true),
                        ('authorized-signatory', 'Authorized Signatory (Accounts)', 'authorizedSignatory', true),
                      ].map((item) {
                        final role = item.$1;
                        final label = item.$2;
                        final jsonKey = item.$3;
                        final showName = item.$4;
                        final slot = _schoolSignatures?[jsonKey] as Map<String, dynamic>?;
                        final configured = slot?['isConfigured'] == true;
                        final sigName = slot?['signatoryName']?.toString();
                        final thumb = _signatureThumbnails[role];
                        return ListTile(
                          contentPadding: EdgeInsets.zero,
                          leading: Container(
                            width: 64,
                            height: 40,
                            decoration: BoxDecoration(
                              color: Colors.white,
                              borderRadius: BorderRadius.circular(8),
                              border: Border.all(color: context.borderColor),
                            ),
                            child: isSupportedImageBytes(thumb)
                                ? ClipRRect(
                                    borderRadius: BorderRadius.circular(7),
                                    child: Image.memory(
                                      thumb!,
                                      fit: BoxFit.contain,
                                      errorBuilder: (_, __, ___) => const Icon(Icons.gesture, size: 18, color: AppColors.textSecondary),
                                    ),
                                  )
                                : const Icon(Icons.gesture, size: 18, color: AppColors.textSecondary),
                          ),
                          title: Text(label, style: const TextStyle(fontWeight: FontWeight.w600)),
                          subtitle: Text(
                            configured
                                ? (sigName != null && sigName.isNotEmpty ? 'Signed as: $sigName' : 'Configured')
                                : 'Not configured (shows blank line)',
                            style: AppTypography.bodySmall,
                          ),
                          trailing: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              OutlinedButton(
                                onPressed: () => _captureSchoolSignature(role, label, showName: showName, currentName: sigName),
                                child: Text(configured ? 'Update' : 'Add'),
                              ),
                              if (configured)
                                IconButton(
                                  icon: const Icon(Icons.delete_outline, color: AppColors.error),
                                  tooltip: 'Remove',
                                  onPressed: () => _deleteSchoolSignature(role),
                                ),
                            ],
                          ),
                        );
                      }),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 24),

              // Timetable & Session Schedule Card
              Card(
                elevation: 0,
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(14),
                  side: BorderSide(color: context.borderColor),
                ),
                child: Padding(
                  padding: const EdgeInsets.all(20),
                  child: Row(
                    children: [
                      const Icon(Icons.schedule_outlined, color: AppColors.primary, size: 28),
                      const SizedBox(width: 16),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            const Text(
                              'Timetable & Session Schedule',
                              style: AppTypography.titleMedium,
                            ),
                            const SizedBox(height: 4),
                            Text(
                              'Configure school period timings, breaks, working days, and switch between Regular & Morning / Summer sessions.',
                              style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                            ),
                          ],
                        ),
                      ),
                      const SizedBox(width: 12),
                      FilledButton.tonalIcon(
                        icon: const Icon(Icons.tune, size: 18),
                        label: const Text('Configure'),
                        onPressed: () async {
                          try {
                            final raw = await ref.read(apiClientProvider).getTimetableSchedules();
                            final schedules = raw
                                .whereType<Map<String, dynamic>>()
                                .map(TimetableScheduleProfileItem.fromJson)
                                .toList();
                            if (!context.mounted) return;
                            await showDialog<bool>(
                              context: context,
                              builder: (_) => TimetableScheduleConfigDialog(schedules: schedules),
                            );
                          } catch (e) {
                            if (context.mounted) {
                              ErrorPresenter.showSnackBar(
                                context,
                                e,
                                fallback: 'Unable to load timetable schedules.',
                              );
                            }
                          }
                        },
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

            if (ref.watch(authProvider).isTeacher) ...[
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Row(
                        children: [
                          Icon(Icons.draw_outlined, color: AppColors.primary),
                          SizedBox(width: 8),
                          Text('My Class Teacher Signature', style: AppTypography.titleMedium),
                        ],
                      ),
                      const SizedBox(height: 6),
                      Text(
                        'Used automatically on Report Cards, Admit Cards, and Transfer Certificates for your assigned class.',
                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                      ),
                      const SizedBox(height: 12),
                      Row(
                        children: [
                          Container(
                            width: 120,
                            height: 54,
                            decoration: BoxDecoration(
                              color: Colors.white,
                              borderRadius: BorderRadius.circular(8),
                              border: Border.all(color: context.borderColor),
                            ),
                            child: isSupportedImageBytes(_mySignatureBytes)
                                ? Image.memory(
                                    _mySignatureBytes!,
                                    fit: BoxFit.contain,
                                    errorBuilder: (_, __, ___) => const Center(child: Icon(Icons.gesture, color: AppColors.textSecondary)),
                                  )
                                : const Center(child: Icon(Icons.gesture, color: AppColors.textSecondary)),
                          ),
                          const SizedBox(width: 12),
                          FilledButton.tonalIcon(
                            onPressed: _captureMySignature,
                            icon: const Icon(Icons.edit_outlined, size: 18),
                            label: Text(_mySignatureConfigured ? 'Update Signature' : 'Draw / Upload'),
                          ),
                          if (_mySignatureConfigured) ...[
                            const SizedBox(width: 8),
                            IconButton(
                              icon: const Icon(Icons.delete_outline, color: AppColors.error),
                              onPressed: _deleteMySignature,
                            ),
                          ],
                        ],
                      ),
                    ],
                  ),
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
