import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:l10n/l10n.dart';
import 'package:uuid/uuid.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';

class StaffCheckInScreen extends ConsumerStatefulWidget {
  const StaffCheckInScreen({super.key});

  @override
  ConsumerState<StaffCheckInScreen> createState() => _StaffCheckInScreenState();
}

class _StaffCheckInScreenState extends ConsumerState<StaffCheckInScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabController;
  bool _loading = true;
  bool _submitting = false;
  Map<String, dynamic>? _todayRecord;
  Map<String, dynamic>? _settings;
  List<dynamic> _history = [];
  List<dynamic> _myLeaves = [];
  Position? _position;
  String? _locationError;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
    _loadData();
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  Future<void> _loadData() async {
    setState(() => _loading = true);
    final api = ref.read(apiClientProvider);
    try {
      final results = await Future.wait([
        api.getStaffAttendanceSettings(),
        api.getMyStaffAttendanceToday(),
        api.getMyStaffAttendanceHistory(),
        api.getStaffLeaveRequests(onlyMine: true),
      ]);
      if (!mounted) return;
      setState(() {
        _settings = results[0] as Map<String, dynamic>;
        _todayRecord = results[1] as Map<String, dynamic>?;
        _history = results[2] as List<dynamic>;
        _myLeaves = results[3] as List<dynamic>;
      });
    } catch (e) {
      if (mounted) {
        ErrorPresenter.showSnackBar(context, e, onRetry: _loadData);
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
    await _refreshLocation();
  }

  Future<void> _refreshLocation() async {
    try {
      final serviceEnabled = await Geolocator.isLocationServiceEnabled();
      if (!serviceEnabled) {
        if (mounted) setState(() => _locationError = 'Location services are disabled.');
        return;
      }

      var permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) {
        permission = await Geolocator.requestPermission();
      }
      if (permission == LocationPermission.denied ||
          permission == LocationPermission.deniedForever) {
        if (mounted) setState(() => _locationError = 'Location permission denied.');
        return;
      }

      final pos = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(accuracy: LocationAccuracy.high),
      );
      if (mounted) {
        setState(() {
          _position = pos;
          _locationError = pos.isMocked ? 'Mock GPS detected. Disable fake location apps.' : null;
        });
      }
    } catch (e) {
      if (mounted) setState(() => _locationError = 'Unable to get GPS fix: $e');
    }
  }

  double? _distanceFromCampusMeters() {
    final pos = _position;
    final lat = (_settings?['campusLatitude'] as num?)?.toDouble();
    final lng = (_settings?['campusLongitude'] as num?)?.toDouble();
    if (pos == null || lat == null || lng == null) return null;
    return Geolocator.distanceBetween(pos.latitude, pos.longitude, lat, lng);
  }

  Future<void> _checkIn({bool isOfflineFallback = false}) async {
    await _refreshLocation();
    final pos = _position;
    if (pos == null) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(_locationError ?? 'GPS location is required.')),
      );
      return;
    }

    if (pos.isMocked) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Mock GPS detected. Check-in blocked.'),
          backgroundColor: AppColors.error,
        ),
      );
      return;
    }

    setState(() => _submitting = true);
    try {
      final api = ref.read(apiClientProvider);
      final resp = await api.staffCheckIn({
        'latitude': pos.latitude,
        'longitude': pos.longitude,
        'accuracyMeters': pos.accuracy,
        'isMockLocation': pos.isMocked,
        'isOffline': isOfflineFallback,
        'clientTimestamp': DateTime.now().toUtc().toIso8601String(),
        'opId': const Uuid().v4(),
      });
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(resp['message']?.toString() ?? 'Checked in!'),
          backgroundColor: AppColors.success,
        ),
      );
      await _loadData();
    } catch (e) {
      if (!mounted) return;
      ErrorPresenter.showSnackBar(context, e);
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  Future<void> _checkOut() async {
    await _refreshLocation();
    final pos = _position;
    if (pos == null || pos.isMocked) return;

    setState(() => _submitting = true);
    try {
      final api = ref.read(apiClientProvider);
      await api.staffCheckOut({
        'latitude': pos.latitude,
        'longitude': pos.longitude,
        'isMockLocation': pos.isMocked,
      });
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Checked out successfully.'), backgroundColor: AppColors.success),
      );
      await _loadData();
    } catch (e) {
      if (!mounted) return;
      ErrorPresenter.showSnackBar(context, e);
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  Future<void> _showOverrideDialog() async {
    final reasonCtrl = TextEditingController();
    String reqType = 'OutsideGeofence';

    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlg) => AlertDialog(
          title: const Text('Request Attendance Override / On-Duty'),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              DropdownButtonFormField<String>(
                value: reqType,
                decoration: const InputDecoration(labelText: 'Request Type'),
                items: const [
                  DropdownMenuItem(value: 'OutsideGeofence', child: Text('Outside Geofence / GPS Issue')),
                  DropdownMenuItem(value: 'OnDuty', child: Text('Official On-Duty (OD)')),
                ],
                onChanged: (v) => setDlg(() => reqType = v ?? 'OutsideGeofence'),
              ),
              const SizedBox(height: 12),
              TextField(
                controller: reasonCtrl,
                maxLines: 3,
                decoration: const InputDecoration(
                  labelText: 'Reason',
                  hintText: 'e.g., Board exam duty / GPS drift at gate',
                ),
              ),
            ],
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            ElevatedButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Submit')),
          ],
        ),
      ),
    );

    if (confirmed != true || reasonCtrl.text.trim().isEmpty) return;

    try {
      final api = ref.read(apiClientProvider);
      final now = DateTime.now();
      final dateStr = '${now.year.toString().padLeft(4, '0')}-${now.month.toString().padLeft(2, '0')}-${now.day.toString().padLeft(2, '0')}';
      await api.submitStaffOverrideRequest({
        'date': dateStr,
        'requestType': reqType,
        'reason': reasonCtrl.text.trim(),
        if (_position != null) 'latitude': _position!.latitude,
        if (_position != null) 'longitude': _position!.longitude,
      });
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Override request sent to Principal.'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ErrorPresenter.showSnackBar(context, e);
    }
  }

  Future<void> _showApplyLeaveDialog() async {
    final reasonCtrl = TextEditingController();
    String leaveType = 'Casual';
    DateTime startDate = DateTime.now();
    DateTime endDate = DateTime.now();
    bool isHalfDay = false;

    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) {
        final l10n = VidyalayaLocalizations.of(ctx);
        final formKey = GlobalKey<FormState>();
        var submitted = false;
        return StatefulBuilder(
          builder: (ctx, setDlg) => AlertDialog(
            title: const Text('Apply for Staff Leave'),
            content: SingleChildScrollView(
              child: Form(
                key: formKey,
                autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    DropdownButtonFormField<String>(
                      value: leaveType,
                      decoration: const InputDecoration(labelText: 'Leave Type *'),
                      items: const [
                        DropdownMenuItem(value: 'Casual', child: Text('Casual Leave (CL)')),
                        DropdownMenuItem(value: 'Sick', child: Text('Sick Leave (SL)')),
                        DropdownMenuItem(value: 'Earned', child: Text('Earned Leave (EL)')),
                        DropdownMenuItem(value: 'UnpaidLop', child: Text('Unpaid Leave (LOP)')),
                      ],
                      onChanged: (v) => setDlg(() => leaveType = v ?? 'Casual'),
                    ),
                    const SizedBox(height: 8),
                    SwitchListTile(
                      contentPadding: EdgeInsets.zero,
                      title: const Text('Half Day'),
                      value: isHalfDay,
                      onChanged: (v) => setDlg(() {
                        isHalfDay = v;
                        if (v) endDate = startDate;
                      }),
                    ),
                    ListTile(
                      contentPadding: EdgeInsets.zero,
                      title: Text('From: ${startDate.toLocal().toString().split(' ').first}'),
                      trailing: const Icon(Icons.calendar_today),
                      onTap: () async {
                        final picked = await showDatePicker(
                          context: ctx,
                          initialDate: startDate,
                          firstDate: DateTime.now().subtract(const Duration(days: 7)),
                          lastDate: DateTime.now().add(const Duration(days: 90)),
                        );
                        if (picked != null) {
                          setDlg(() {
                            startDate = picked;
                            if (endDate.isBefore(startDate) || isHalfDay) endDate = startDate;
                          });
                        }
                      },
                    ),
                    if (!isHalfDay)
                      ListTile(
                        contentPadding: EdgeInsets.zero,
                        title: Text('To: ${endDate.toLocal().toString().split(' ').first}'),
                        trailing: const Icon(Icons.calendar_today),
                        onTap: () async {
                          final picked = await showDatePicker(
                            context: ctx,
                            initialDate: endDate,
                            firstDate: startDate,
                            lastDate: DateTime.now().add(const Duration(days: 90)),
                          );
                          if (picked != null) setDlg(() => endDate = picked);
                        },
                      ),
                    TextFormField(
                      controller: reasonCtrl,
                      maxLines: 2,
                      validator: AppValidators.minLength(l10n, 5),
                      decoration: const InputDecoration(labelText: 'Reason *'),
                    ),
                  ],
                ),
              ),
            ),
            actions: [
              TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
              ElevatedButton(
                onPressed: () {
                  if (!(formKey.currentState?.validate() ?? false)) {
                    setDlg(() => submitted = true);
                    return;
                  }
                  Navigator.pop(ctx, true);
                },
                child: const Text('Submit'),
              ),
            ],
          ),
        );
      },
    );

    if (confirmed != true || reasonCtrl.text.trim().isEmpty) return;

    String fmt(DateTime d) => '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

    try {
      await ref.read(apiClientProvider).submitStaffLeave({
        'startDate': fmt(startDate),
        'endDate': fmt(endDate),
        'leaveType': leaveType,
        'isHalfDay': isHalfDay,
        'reason': reasonCtrl.text.trim(),
      });
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Leave request submitted.'), backgroundColor: AppColors.success),
      );
      await _loadData();
    } catch (e) {
      if (!mounted) return;
      ErrorPresenter.showSnackBar(context, e);
    }
  }

  @override
  Widget build(BuildContext context) {
    final dist = _distanceFromCampusMeters();
    final radius = (_settings?['geofenceRadiusMeters'] as num?)?.toInt() ?? 150;
    final inside = dist != null && dist <= radius;

    return Scaffold(
      appBar: AppBar(
        title: const Text('Staff Self-Attendance'),
        bottom: TabBar(
          controller: _tabController,
          tabs: const [
            Tab(text: 'Check-In & History'),
            Tab(text: 'My Leaves'),
          ],
        ),
        actions: [
          IconButton(icon: const Icon(Icons.refresh), onPressed: _loadData),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : TabBarView(
              controller: _tabController,
              children: [
                ListView(
                  padding: const EdgeInsets.all(16),
                  children: [
                    Card(
                      child: Padding(
                        padding: const EdgeInsets.all(16),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Row(
                              children: [
                                Icon(
                                  inside ? Icons.verified_user : Icons.location_off,
                                  color: inside ? AppColors.success : AppColors.warning,
                                  size: 28,
                                ),
                                const SizedBox(width: 12),
                                Expanded(
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      Text(
                                        _locationError ??
                                            (dist == null
                                                ? 'Campus coordinates not configured or GPS pending'
                                                : inside
                                                    ? 'Inside School Geofence (${dist.round()} m / $radius m)'
                                                    : 'Outside School Geofence (${dist.round()} m / $radius m)'),
                                        style: Theme.of(context).textTheme.titleMedium,
                                      ),
                                      if (_todayRecord != null)
                                        Padding(
                                          padding: const EdgeInsets.only(top: 4),
                                          child: Text(
                                            'Today: ${_todayRecord!['status']} (${_todayRecord!['verificationStatus']})',
                                            style: const TextStyle(fontWeight: FontWeight.bold),
                                          ),
                                        ),
                                    ],
                                  ),
                                ),
                              ],
                            ),
                            const SizedBox(height: 16),
                            Wrap(
                              spacing: 12,
                              runSpacing: 8,
                              children: [
                                if (_todayRecord == null)
                                  ElevatedButton.icon(
                                    onPressed: _submitting ? null : () => _checkIn(),
                                    icon: const Icon(Icons.login),
                                    label: const Text('Check In Now'),
                                  ),
                                if (_todayRecord != null && _todayRecord!['checkOutAt'] == null)
                                  ElevatedButton.icon(
                                    onPressed: _submitting ? null : _checkOut,
                                    icon: const Icon(Icons.logout),
                                    label: const Text('Check Out'),
                                  ),
                                OutlinedButton.icon(
                                  onPressed: _showOverrideDialog,
                                  icon: const Icon(Icons.edit_location_alt),
                                  label: const Text('Request Override / OD'),
                                ),
                              ],
                            ),
                          ],
                        ),
                      ),
                    ),
                    const SizedBox(height: 16),
                    Text('This Month', style: Theme.of(context).textTheme.titleMedium),
                    const SizedBox(height: 8),
                    if (_history.isEmpty)
                      const Card(
                        child: Padding(
                          padding: EdgeInsets.all(16),
                          child: Text('No attendance records yet for this month.'),
                        ),
                      )
                    else
                      ..._history.map((item) => Card(
                            child: ListTile(
                              leading: const Icon(Icons.event_available),
                              title: Text('${item['date']} — ${item['status']}'),
                              subtitle: Text(
                                'Verification: ${item['verificationStatus']}'
                                '${item['checkInDistanceMeters'] != null ? ' • ${(item['checkInDistanceMeters'] as num).round()} m' : ''}',
                              ),
                            ),
                          )),
                  ],
                ),
                Scaffold(
                  floatingActionButton: FloatingActionButton.extended(
                    onPressed: _showApplyLeaveDialog,
                    icon: const Icon(Icons.add),
                    label: const Text('Apply Leave'),
                  ),
                  body: _myLeaves.isEmpty
                      ? const Center(child: Text('No staff leave applications yet.'))
                      : ListView.builder(
                          padding: const EdgeInsets.all(16),
                          itemCount: _myLeaves.length,
                          itemBuilder: (_, i) {
                            final l = _myLeaves[i] as Map<String, dynamic>;
                            return Card(
                              child: ListTile(
                                title: Text('${l['leaveType']} (${l['days']}d) — ${l['status']}'),
                                subtitle: Text('${l['startDate']} to ${l['endDate']}\n${l['reason']}'),
                                isThreeLine: true,
                              ),
                            );
                          },
                        ),
                ),
              ],
            ),
    );
  }
}
