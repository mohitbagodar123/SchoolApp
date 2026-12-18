import 'dart:convert';

import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:sync_engine/sync_engine.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/widgets/profile_avatar.dart';

enum AttendanceStatusState { present, absent, late, halfDay }

class _SectionOption {
  final String id;
  final String className;
  final String sectionName;

  const _SectionOption({
    required this.id,
    required this.className,
    required this.sectionName,
  });

  String get label => '$className - $sectionName';

  Map<String, dynamic> toJson() => {
        'id': id,
        'className': className,
        'sectionName': sectionName,
      };

  factory _SectionOption.fromJson(Map<String, dynamic> json) => _SectionOption(
        id: (json['id'] ?? '').toString(),
        className: (json['className'] ?? 'Class').toString(),
        sectionName: (json['sectionName'] ?? 'A').toString(),
      );
}

class StudentRosterItem {
  final String id;
  final String name;
  final String admissionNumber;
  final int rollNumber;
  final String? photoUrl;
  AttendanceStatusState status;
  String? remarks;

  StudentRosterItem({
    required this.id,
    required this.name,
    required this.admissionNumber,
    required this.rollNumber,
    this.photoUrl,
    this.status = AttendanceStatusState.present,
    this.remarks,
  });

  Map<String, dynamic> toJson() => {
        'id': id,
        'name': name,
        'admissionNumber': admissionNumber,
        'rollNumber': rollNumber,
        'photoUrl': photoUrl,
      };

  factory StudentRosterItem.fromJson(Map<String, dynamic> json) => StudentRosterItem(
        id: (json['id'] ?? '').toString(),
        name: (json['name'] ?? json['fullName'] ?? 'Student').toString(),
        admissionNumber: (json['admissionNumber'] ?? '-').toString(),
        rollNumber: _parseRollNumber(json['rollNumber'], 0),
        photoUrl: json['photoUrl']?.toString(),
      );
}

int _parseRollNumber(dynamic raw, int fallback) {
  if (raw is int) return raw;
  if (raw is num) return raw.toInt();
  if (raw is String) return int.tryParse(raw.trim()) ?? fallback;
  return fallback;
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
  static const _sectionsCacheKey = 'vidyalaya_attendance_sections_v1';
  static const _rosterCachePrefix = 'vidyalaya_attendance_roster_v1_';

  DateTime _selectedDate = DateTime.now();
  bool _isLoadingSections = true;
  bool _isLoadingRoster = true;
  bool _isSubmitting = false;
  bool _isOfflineFallback = false;
  bool _showAllSectionsForTeacher = false;

  List<_SectionOption> _allSections = [];
  Set<String> _assignedSectionIds = {};
  String? _selectedSectionId;
  String? _activeSessionId;
  List<StudentRosterItem> _roster = [];

  List<_SectionOption> get _visibleSections {
    final isTeacher = ref.read(authProvider).role == 'Teacher';
    if (!isTeacher || _showAllSectionsForTeacher || _assignedSectionIds.isEmpty) {
      return _allSections;
    }
    final assigned = _allSections.where((s) => _assignedSectionIds.contains(s.id)).toList();
    return assigned.isNotEmpty ? assigned : _allSections;
  }

  _SectionOption? get _selectedSection {
    for (final s in _allSections) {
      if (s.id == _selectedSectionId) return s;
    }
    return _visibleSections.isNotEmpty ? _visibleSections.first : null;
  }

  String get _selectedDateIso =>
      '${_selectedDate.year}-${_selectedDate.month.toString().padLeft(2, '0')}-${_selectedDate.day.toString().padLeft(2, '0')}';

  int get _presentCount => _roster.where((s) => s.status == AttendanceStatusState.present).length;
  int get _absentCount => _roster.where((s) => s.status == AttendanceStatusState.absent).length;
  int get _lateCount => _roster.where((s) => s.status == AttendanceStatusState.late).length;

  @override
  void initState() {
    super.initState();
    _loadSectionsAndRoster();
  }

  Future<void> _loadSectionsAndRoster() async {
    setState(() {
      _isLoadingSections = true;
      _isLoadingRoster = true;
    });

    final auth = ref.read(authProvider);
    if (auth.isDemoMode) {
      final demoSections = const [
        _SectionOption(id: 'demo-10-a', className: 'Class 10', sectionName: 'Section A'),
        _SectionOption(id: 'demo-10-b', className: 'Class 10', sectionName: 'Section B'),
        _SectionOption(id: 'demo-9-a', className: 'Class 9', sectionName: 'Section A'),
      ];
      if (!mounted) return;
      setState(() {
        _allSections = demoSections;
        _selectedSectionId = demoSections.first.id;
        _roster = _demoRoster();
        _isLoadingSections = false;
        _isLoadingRoster = false;
        _isOfflineFallback = true;
      });
      return;
    }

    final api = ref.read(apiClientProvider);
    final prefs = await SharedPreferences.getInstance();
    var sections = <_SectionOption>[];
    final assignedIds = <String>{};

    try {
      final classesRaw = await api.getAcademicClasses();
      for (final c in classesRaw.whereType<Map>()) {
        final className = (c['name'] ?? 'Class').toString();
        for (final s in (c['sections'] as List<dynamic>? ?? const [])) {
          if (s is Map) {
            final id = (s['id'] ?? '').toString();
            final secName = (s['name'] ?? 'A').toString();
            if (id.isNotEmpty) {
              sections.add(_SectionOption(id: id, className: className, sectionName: secName));
            }
          }
        }
      }
      if (sections.isNotEmpty) {
        await prefs.setString(_sectionsCacheKey, jsonEncode(sections.map((e) => e.toJson()).toList()));
      }

      if (auth.isTeacher && auth.identifier != null) {
        final staffRaw = await api.getStaffList().catchError((_) => <dynamic>[]);
        String? staffId;
        final emailLower = auth.identifier!.toLowerCase();
        for (final st in staffRaw.whereType<Map>()) {
          if ((st['email'] ?? '').toString().toLowerCase() == emailLower) {
            staffId = st['id']?.toString();
            break;
          }
        }
        if (staffId != null && staffId.isNotEmpty) {
          final assignments = await api.getTeachingAssignments(staffId: staffId).catchError((_) => <dynamic>[]);
          for (final a in assignments.whereType<Map>()) {
            final sid = a['sectionId']?.toString();
            if (sid != null && sid.isNotEmpty) assignedIds.add(sid);
          }
        }
      }
    } catch (_) {
      final cached = prefs.getString(_sectionsCacheKey);
      if (cached != null) {
        sections = (jsonDecode(cached) as List<dynamic>)
            .whereType<Map>()
            .map((e) => _SectionOption.fromJson(Map<String, dynamic>.from(e)))
            .toList();
      }
    }

    if (!mounted) return;
    setState(() {
      _allSections = sections;
      _assignedSectionIds = assignedIds;
      // If teacher only has 0 or 1 assigned section, keep all sections accessible for proxy/switching
      // while still prioritizing their assigned section first.
      if (assignedIds.length <= 1 && sections.length > 1) {
        _showAllSectionsForTeacher = true;
      }
      _isLoadingSections = false;
      final visible = _visibleSections;
      if (visible.isNotEmpty && !visible.any((s) => s.id == _selectedSectionId)) {
        final preferred = assignedIds.isNotEmpty
            ? visible.firstWhere((s) => assignedIds.contains(s.id), orElse: () => visible.first)
            : visible.first;
        _selectedSectionId = preferred.id;
      }
    });

    await _loadRosterForSelectedSection();
  }

  Future<void> _loadRosterForSelectedSection() async {
    final sectionId = _selectedSectionId;
    if (sectionId == null || sectionId.isEmpty) {
      if (mounted) {
        setState(() {
          _roster = [];
          _activeSessionId = null;
          _isLoadingRoster = false;
        });
      }
      return;
    }

    final auth = ref.read(authProvider);
    if (auth.isDemoMode) {
      setState(() {
        _roster = _demoRoster();
        _activeSessionId = null;
        _isLoadingRoster = false;
      });
      return;
    }

    setState(() => _isLoadingRoster = true);
    final api = ref.read(apiClientProvider);
    final prefs = await SharedPreferences.getInstance();
    final cacheKey = '$_rosterCachePrefix$sectionId';

    try {
      final studentsRaw = await api.searchStudents(sectionId: sectionId);
      final roster = <StudentRosterItem>[];
      var fallbackRoll = 1;
      for (final s in studentsRaw.whereType<Map>()) {
        final id = (s['id'] ?? '').toString();
        if (id.isEmpty) continue;
        final fullName = (s['fullName'] ?? '${s['firstName'] ?? ''} ${s['lastName'] ?? ''}'.trim()).toString();
        final adm = (s['admissionNumber'] ?? '-').toString();
        final roll = _parseRollNumber(s['rollNumber'], fallbackRoll++);
        roster.add(StudentRosterItem(
          id: id,
          name: fullName.isEmpty ? 'Student' : fullName,
          admissionNumber: adm,
          rollNumber: roll,
          photoUrl: s['photoUrl']?.toString(),
        ));
      }

      roster.sort((a, b) => a.rollNumber.compareTo(b.rollNumber));
      await prefs.setString(cacheKey, jsonEncode(roster.map((e) => e.toJson()).toList()));

      String? sessionId;
      try {
        final session = await api.getOrCreateAttendanceSession(
          sectionId: sectionId,
          date: _selectedDateIso,
        );
        sessionId = session['id']?.toString();
        final entries = session['entries'] as List<dynamic>? ?? const [];
        final statusByStudent = <String, AttendanceStatusState>{};
        final remarksByStudent = <String, String?>{};
        for (final entry in entries.whereType<Map>()) {
          final sid = entry['studentId']?.toString();
          if (sid == null) continue;
          statusByStudent[sid] = _parseStatus(entry['status']?.toString());
          remarksByStudent[sid] = entry['remarks']?.toString();
        }
        for (final item in roster) {
          if (statusByStudent.containsKey(item.id)) {
            item.status = statusByStudent[item.id]!;
            item.remarks = remarksByStudent[item.id];
          }
        }
      } catch (_) {}

      if (!mounted) return;
      setState(() {
        _roster = roster;
        _activeSessionId = sessionId;
        _isLoadingRoster = false;
        _isOfflineFallback = false;
      });
    } catch (_) {
      final cached = prefs.getString(cacheKey);
      final cachedRoster = cached != null
          ? (jsonDecode(cached) as List<dynamic>)
              .whereType<Map>()
              .map((e) => StudentRosterItem.fromJson(Map<String, dynamic>.from(e)))
              .toList()
          : <StudentRosterItem>[];
      if (!mounted) return;
      setState(() {
        _roster = cachedRoster;
        _activeSessionId = null;
        _isLoadingRoster = false;
        _isOfflineFallback = true;
      });
    }
  }

  AttendanceStatusState _parseStatus(String? raw) {
    switch ((raw ?? '').toLowerCase()) {
      case 'absent':
        return AttendanceStatusState.absent;
      case 'late':
        return AttendanceStatusState.late;
      case 'halfday':
      case 'half_day':
        return AttendanceStatusState.halfDay;
      default:
        return AttendanceStatusState.present;
    }
  }

  void _applyPulledAttendanceUpdates(List<Map<String, dynamic>> updates) {
    final sessionId = _activeSessionId;
    if (!mounted || sessionId == null || sessionId.isEmpty) return;

    var changed = false;
    for (final update in updates) {
      if (update['sessionId']?.toString() != sessionId) continue;
      final studentId = update['studentId']?.toString();
      if (studentId == null) continue;
      final student = _roster.where((item) => item.id == studentId).firstOrNull;
      if (student == null) continue;
      student.status = _parseStatus(update['status']?.toString());
      student.remarks = update['remarks']?.toString();
      changed = true;
    }

    if (changed) setState(() {});
  }

  String _backendStatusName(AttendanceStatusState status) {
    switch (status) {
      case AttendanceStatusState.present:
        return 'Present';
      case AttendanceStatusState.absent:
        return 'Absent';
      case AttendanceStatusState.late:
        return 'Late';
      case AttendanceStatusState.halfDay:
        return 'HalfDay';
    }
  }

  List<StudentRosterItem> _demoRoster() => [
        StudentRosterItem(id: 's-1', name: 'Aarav Sharma', admissionNumber: '2026/001', rollNumber: 1),
        StudentRosterItem(id: 's-2', name: 'Diya Patel', admissionNumber: '2026/002', rollNumber: 2),
        StudentRosterItem(id: 's-3', name: 'Ishaan Verma', admissionNumber: '2026/003', rollNumber: 3),
        StudentRosterItem(id: 's-4', name: 'Kavya Nair', admissionNumber: '2026/004', rollNumber: 4),
        StudentRosterItem(id: 's-5', name: 'Rohan Gupta', admissionNumber: '2026/005', rollNumber: 5),
        StudentRosterItem(id: 's-6', name: 'Ananya Singh', admissionNumber: '2026/006', rollNumber: 6),
        StudentRosterItem(id: 's-7', name: 'Aditya Kumar', admissionNumber: '2026/007', rollNumber: 7),
        StudentRosterItem(id: 's-8', name: 'Meera Iyer', admissionNumber: '2026/008', rollNumber: 8),
      ];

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

  Future<void> _pickDate() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _selectedDate,
      firstDate: DateTime.now().subtract(const Duration(days: 60)),
      lastDate: DateTime.now(),
    );
    if (picked == null || !mounted) return;
    setState(() => _selectedDate = picked);
    await _loadRosterForSelectedSection();
  }

  Future<void> _submitAttendance() async {
    if (_roster.isEmpty) return;
    setState(() => _isSubmitting = true);

    final sectionLabel = _selectedSection?.label ?? '${widget.className} - ${widget.sectionName}';
    final entriesPayload = _roster
        .map((s) => {
              'studentId': s.id,
              'status': _backendStatusName(s.status),
              if (s.remarks != null) 'remarks': s.remarks,
            })
        .toList();

    final auth = ref.read(authProvider);
    if (!auth.isDemoMode && _activeSessionId != null && _activeSessionId!.isNotEmpty) {
      try {
        await ref.read(apiClientProvider).submitAttendanceSession(
              sessionId: _activeSessionId!,
              entries: entriesPayload,
            );
        if (!mounted) return;
        setState(() => _isSubmitting = false);
        AppToast.success(
          context,
          title: 'Attendance submitted',
          description: '$sectionLabel ($_selectedDateIso): $_presentCount P, $_absentCount A',
        );
        return;
      } catch (e) {
        final errInfo = ApiErrorMapper.toErrorInfo(e);
        if (errInfo.category != ApiErrorCategory.network) {
          if (!mounted) return;
          setState(() => _isSubmitting = false);
          ErrorPresenter.showSnackBar(context, e);
          return;
        }
        // Fall back to offline sync queue only on transient network error
      }
    }

    final syncManager = ref.read(syncManagerProvider);
    final payload = {
      if (_activeSessionId != null) 'sessionId': _activeSessionId,
      'sectionId': _selectedSectionId,
      'date': _selectedDateIso,
      'entries': entriesPayload,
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

    final rejectedOp = syncManager.queuedOperations
        .where((o) => o.opId == op.opId && (o.status == SyncStatus.rejected || o.status == SyncStatus.conflict))
        .firstOrNull;

    if (syncedNow) {
      AppToast.success(
        context,
        title: 'Attendance synced',
        description: '$sectionLabel: $_presentCount P, $_absentCount A',
      );
    } else if (rejectedOp != null) {
      await syncManager.discardNeedsAttention();
      if (!mounted) return;
      AppToast.error(
        context,
        title: 'Attendance rejected',
        description: rejectedOp.lastError ?? 'Server rejected this attendance submission.',
      );
    } else {
      AppToast.warning(
        context,
        title: 'Saved offline (op ${op.opId.substring(0, 8)})',
        description: '$_presentCount P, $_absentCount A — will sync automatically.',
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    ref.listen(pulledSyncUpdatesProvider, (previous, next) {
      next.whenData(_applyPulledAttendanceUpdates);
    });
    final l10n = VidyalayaLocalizations.of(context);
    final isTeacher = ref.watch(authProvider).role == 'Teacher';
    final visibleSections = _visibleSections;
    final activeSection = _selectedSection;
    final titleText = activeSection?.label ?? '${widget.className} - ${widget.sectionName}';
    final isCompact = MediaQuery.sizeOf(context).width < 600;

    return Scaffold(
      appBar: AppBar(
        title: Text(titleText, style: AppTypography.titleMedium),
        actions: [
          TextButton.icon(
            onPressed: _roster.isEmpty ? null : _markAllPresent,
            icon: const Icon(Icons.check_circle_outline, size: 18),
            label: Text(l10n.isHindi ? 'सभी उपस्थित' : 'All Present'),
          ),
        ],
      ),
      body: Column(
        children: [
          // Class/Section & Date selector bar
          Container(
            padding: EdgeInsets.fromLTRB(isCompact ? 12 : 16, isCompact ? 8 : 10, isCompact ? 12 : 16, isCompact ? 8 : 10),
            color: context.surfaceColor,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (isCompact)
                  Row(
                    children: [
                      if (visibleSections.isNotEmpty)
                        Expanded(
                          child: DropdownButtonFormField<String>(
                            key: ValueKey('section_${_showAllSectionsForTeacher}_${visibleSections.length}_$_selectedSectionId'),
                            initialValue: visibleSections.any((s) => s.id == _selectedSectionId)
                                ? _selectedSectionId
                                : visibleSections.first.id,
                            isDense: true,
                            isExpanded: true,
                            decoration: InputDecoration(
                              labelText: l10n.isHindi ? 'कक्षा व वर्ग' : 'Class & Section',
                              border: const OutlineInputBorder(),
                              contentPadding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                            ),
                            items: visibleSections
                                .map((s) => DropdownMenuItem(value: s.id, child: Text(s.label, overflow: TextOverflow.ellipsis)))
                                .toList(),
                            onChanged: (val) {
                              if (val == null || val == _selectedSectionId) return;
                              setState(() => _selectedSectionId = val);
                              _loadRosterForSelectedSection();
                            },
                          ),
                        ),
                      const SizedBox(width: 8),
                      OutlinedButton.icon(
                        onPressed: _pickDate,
                        style: OutlinedButton.styleFrom(
                          padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 10),
                          visualDensity: VisualDensity.compact,
                        ),
                        icon: const Icon(Icons.calendar_today, size: 15),
                        label: Text(_selectedDateIso, style: const TextStyle(fontSize: 12)),
                      ),
                    ],
                  )
                else
                  Wrap(
                    spacing: 10,
                    runSpacing: 8,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      if (visibleSections.isNotEmpty)
                        ConstrainedBox(
                          constraints: const BoxConstraints(minWidth: 200, maxWidth: 280),
                          child: DropdownButtonFormField<String>(
                            key: ValueKey('section_${_showAllSectionsForTeacher}_${visibleSections.length}_$_selectedSectionId'),
                            initialValue: visibleSections.any((s) => s.id == _selectedSectionId)
                                ? _selectedSectionId
                                : visibleSections.first.id,
                            isDense: true,
                            decoration: InputDecoration(
                              labelText: l10n.isHindi ? 'कक्षा व वर्ग' : 'Class & Section',
                              border: const OutlineInputBorder(),
                              contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                            ),
                            items: visibleSections
                                .map((s) => DropdownMenuItem(value: s.id, child: Text(s.label, overflow: TextOverflow.ellipsis)))
                                .toList(),
                            onChanged: (val) {
                              if (val == null || val == _selectedSectionId) return;
                              setState(() => _selectedSectionId = val);
                              _loadRosterForSelectedSection();
                            },
                          ),
                        ),
                      OutlinedButton.icon(
                        onPressed: _pickDate,
                        icon: const Icon(Icons.calendar_today, size: 16),
                        label: Text(_selectedDateIso),
                      ),
                      if (isTeacher && _assignedSectionIds.isNotEmpty)
                        FilterChip(
                          selected: _showAllSectionsForTeacher,
                          label: Text(l10n.isHindi ? 'सभी कक्षाएं (प्रॉक्सी)' : 'All Classes (Proxy)'),
                          onSelected: (v) {
                            setState(() {
                              _showAllSectionsForTeacher = v;
                              final updated = _visibleSections;
                              if (updated.isNotEmpty && !updated.any((s) => s.id == _selectedSectionId)) {
                                _selectedSectionId = updated.first.id;
                              }
                            });
                            _loadRosterForSelectedSection();
                          },
                        ),
                    ],
                  ),
                if (isCompact && isTeacher && _assignedSectionIds.isNotEmpty) ...[
                  const SizedBox(height: 6),
                  FilterChip(
                    visualDensity: VisualDensity.compact,
                    selected: _showAllSectionsForTeacher,
                    label: Text(l10n.isHindi ? 'सभी कक्षाएं (प्रॉक्सी)' : 'All Classes (Proxy)'),
                    onSelected: (v) {
                      setState(() {
                        _showAllSectionsForTeacher = v;
                        final updated = _visibleSections;
                        if (updated.isNotEmpty && !updated.any((s) => s.id == _selectedSectionId)) {
                          _selectedSectionId = updated.first.id;
                        }
                      });
                      _loadRosterForSelectedSection();
                    },
                  ),
                ],
                if (_isOfflineFallback) ...[
                  const SizedBox(height: 6),
                  Text(
                    l10n.isHindi ? 'ऑफ़लाइन / कैश की गई सूची दिखाई जा रही है।' : 'Showing cached / offline roster.',
                    style: AppTypography.bodySmall.copyWith(color: AppColors.warning),
                  ),
                ],
              ],
            ),
          ),
          Divider(height: 1, color: context.borderColor),

          // Header summary strip (compact single-line on mobile)
          Container(
            padding: EdgeInsets.symmetric(horizontal: isCompact ? 12 : 16, vertical: isCompact ? 6 : 12),
            color: context.surfaceColor,
            child: isCompact
                ? Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      _buildCompactStatChip(Icons.check, '$_presentCount', AppColors.success),
                      _buildCompactStatChip(Icons.close, '$_absentCount', AppColors.error),
                      _buildCompactStatChip(Icons.access_time, '$_lateCount', AppColors.warning),
                      _buildCompactStatChip(Icons.group, '${_roster.length} ${l10n.isHindi ? 'कुल' : 'Total'}', context.primaryColor),
                      Tooltip(
                        message: l10n.isHindi
                            ? 'अंगूठे से टैप करके अनुपस्थिति / देरी बदलें (कट-ऑफ: 11:00 AM)'
                            : 'Tap status to cycle: Present → Absent → Late (Cut-off: 11:00 AM)',
                        child: Icon(Icons.info_outline, size: 17, color: context.primaryColor),
                      ),
                    ],
                  )
                : Row(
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
                        color: context.primaryColor,
                        icon: Icons.group,
                      ),
                    ],
                  ),
          ),
          Divider(height: 1, color: context.borderColor),

          // Instructions & Cutoff Banner (desktop/tablet only; compact tooltip on mobile)
          if (!isCompact)
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
              color: context.primaryColor.withValues(alpha: 0.06),
              child: Row(
                children: [
                  Icon(Icons.info_outline, size: 16, color: context.primaryColor),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text(
                      l10n.isHindi
                          ? 'अंगूठे से टैप करके अनुपस्थिति / देरी बदलें (कट-ऑफ: 11:00 AM)'
                          : 'Tap status to cycle: Present → Absent → Late (Cut-off: 11:00 AM)',
                      style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                    ),
                  ),
                ],
              ),
            ),

          // Student roster list
          Expanded(
            child: (_isLoadingSections || _isLoadingRoster)
                ? const Center(child: CircularProgressIndicator())
                : _roster.isEmpty
                    ? Center(
                        child: Text(
                          visibleSections.isEmpty
                              ? (l10n.isHindi ? 'कोई कक्षा/वर्ग उपलब्ध नहीं है।' : 'No classes or sections found.')
                              : (l10n.isHindi ? 'इस वर्ग में कोई छात्र नहीं मिला।' : 'No students enrolled in this section.'),
                          style: AppTypography.bodyMedium.copyWith(color: context.textSecondaryColor),
                        ),
                      )
                    : ListView.separated(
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
              color: context.surfaceColor,
              boxShadow: [
                BoxShadow(
                  color: Colors.black.withValues(alpha: 0.05),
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
                  onPressed: (_isSubmitting || _roster.isEmpty) ? null : _submitAttendance,
                  style: FilledButton.styleFrom(
                    backgroundColor: AppColors.primary,
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                  ),
                  icon: _isSubmitting
                      ? const AppLoader.inline(color: Colors.white, size: 20)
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

  Widget _buildCompactStatChip(IconData icon, String text, Color color) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(icon, size: 15, color: color),
        const SizedBox(width: 4),
        Text(
          text,
          style: AppTypography.labelLarge.copyWith(color: color, fontWeight: FontWeight.bold, fontSize: 13),
        ),
      ],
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
        Text(label, style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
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

    final isCompact = MediaQuery.sizeOf(context).width < 480;
    final primaryColor = context.primaryColor;

    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(
          color: student.status == AttendanceStatusState.absent ? AppColors.error.withValues(alpha: 0.4) : context.borderColor,
        ),
      ),
      color: student.status == AttendanceStatusState.absent ? AppColors.error.withValues(alpha: 0.04) : context.surfaceColor,
      child: InkWell(
        borderRadius: BorderRadius.circular(12),
        onTap: () {
          context.push(
            '/attendance/history?name=${Uri.encodeComponent(student.name)}&adm=${Uri.encodeComponent(student.admissionNumber)}&roll=${student.rollNumber}',
          );
        },
        child: Padding(
          padding: EdgeInsets.symmetric(horizontal: isCompact ? 12 : 16, vertical: 10),
          child: Row(
            children: [
              ProfileAvatar(
                resolvedPhotoUrl:
                    ref.read(apiClientProvider).resolveMediaUrl(student.photoUrl),
                fallbackText: ProfileAvatar.initialsFromName(student.name),
                radius: isCompact ? 18 : 20,
              ),
              SizedBox(width: isCompact ? 10 : 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        Flexible(
                          child: Text(
                            student.name,
                            style: AppTypography.titleMedium.copyWith(color: context.textPrimaryColor),
                            maxLines: 2,
                            overflow: TextOverflow.ellipsis,
                          ),
                        ),
                        const SizedBox(width: 4),
                        Icon(Icons.info_outline, size: 15, color: primaryColor),
                      ],
                    ),
                    const SizedBox(height: 2),
                    Text(
                      'Adm: ${student.admissionNumber}',
                      style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                    ),
                  ],
                ),
              ),
              const SizedBox(width: 8),
              InkWell(
                onTap: () => _cycleStatus(student),
                borderRadius: BorderRadius.circular(20),
                child: AnimatedContainer(
                  duration: const Duration(milliseconds: 200),
                  padding: EdgeInsets.symmetric(horizontal: isCompact ? 10 : 12, vertical: 7),
                  decoration: BoxDecoration(
                    color: badgeColor.withValues(alpha: 0.14),
                    borderRadius: BorderRadius.circular(20),
                    border: Border.all(color: badgeColor, width: 1.5),
                  ),
                  child: Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Icon(badgeIcon, size: 15, color: badgeColor),
                      const SizedBox(width: 4),
                      Text(
                        badgeText,
                        style: AppTypography.labelLarge.copyWith(
                          color: badgeColor,
                          fontWeight: FontWeight.bold,
                          fontSize: isCompact ? 12 : null,
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
