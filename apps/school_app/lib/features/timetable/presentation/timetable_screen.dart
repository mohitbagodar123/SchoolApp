import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/errors/error_presenter.dart';
import '../../../core/state/app_providers.dart';
import '../../master_data/models/class_item.dart';
import '../../master_data/models/staff_item.dart';
import '../../master_data/models/subject_item.dart';
import '../models/timetable_item.dart';
import 'widgets/substitutions_tab_view.dart';
import 'widgets/teacher_schedule_view.dart';
import 'widgets/timetable_grid_view.dart';
import 'widgets/timetable_schedule_config_dialog.dart';
import 'widgets/timetable_style.dart';

class TimetableScreen extends ConsumerStatefulWidget {
  const TimetableScreen({super.key});

  @override
  ConsumerState<TimetableScreen> createState() => _TimetableScreenState();
}

class _TimetableScreenState extends ConsumerState<TimetableScreen> {
  bool _isLoading = true;
  Object? _error;

  List<ClassRoomItem> _classes = [];
  List<SubjectItem> _subjects = [];
  List<StaffItem> _teachers = [];

  String? _selectedClassId;
  String? _selectedSectionId;

  List<TimetableSlotItem> _slots = [];
  List<TeacherSubstitutionItem> _substitutions = [];
  List<TimetableScheduleProfileItem> _schedules = [];

  TimetableScheduleProfileItem? get _activeSchedule =>
      _schedules.where((s) => s.isActive).firstOrNull ?? _schedules.firstOrNull;

  List<TimetablePeriodInfo> get _activePeriods =>
      _activeSchedule?.toPeriodInfoList() ?? TimetableStyle.periods;

  List<TimetableDayInfo> get _activeDays =>
      _activeSchedule?.toDayInfoList() ?? TimetableStyle.days;

  bool _mobileFiltersExpanded = false;

  @override
  void initState() {
    super.initState();
    _loadMetadata();
  }

  Future<void> _loadMetadata() async {
    setState(() {
      _isLoading = true;
      _error = null;
    });

    try {
      final client = ref.read(apiClientProvider);

      final futures = await Future.wait([
        client.getAcademicClasses(),
        client.getAcademicSubjects(),
        client.getStaffList(role: 'Teacher'),
        client.getTimetableSchedules().catchError((_) => <dynamic>[]),
      ]);

      final rawClasses = futures[0];
      final rawSubjects = futures[1];
      final rawStaff = futures[2];
      final rawSchedules = futures[3];

      final classes = rawClasses
          .whereType<Map<String, dynamic>>()
          .map((c) => ClassRoomItem.fromJson(c))
          .toList();

      final subjects = rawSubjects
          .whereType<Map<String, dynamic>>()
          .map((s) => SubjectItem.fromJson(s))
          .toList();

      final teachers = rawStaff
          .whereType<Map<String, dynamic>>()
          .map((t) => StaffItem.fromJson(t))
          .toList();

      final schedules = rawSchedules
          .whereType<Map<String, dynamic>>()
          .map(TimetableScheduleProfileItem.fromJson)
          .toList();

      _classes = classes;
      _subjects = subjects;
      _teachers = teachers;
      _schedules = schedules;

      if (_selectedClassId == null && classes.isNotEmpty) {
        _selectedClassId = classes.first.id;
        if (classes.first.sections.isNotEmpty) {
          _selectedSectionId = classes.first.sections.first.id;
        }
      }

      await _loadSectionTimetable();
    } catch (e) {
      if (mounted) {
        setState(() {
          _isLoading = false;
          _error = e;
        });
      }
    }
  }

  Future<void> _loadSectionTimetable() async {
    if (_selectedSectionId == null) {
      setState(() => _isLoading = false);
      return;
    }

    try {
      final client = ref.read(apiClientProvider);

      final today = DateTime.now();
      final dateFormatted =
          '${today.year.toString().padLeft(4, '0')}-${today.month.toString().padLeft(2, '0')}-${today.day.toString().padLeft(2, '0')}';

      final results = await Future.wait([
        client.getSectionTimetable(_selectedSectionId!),
        client.getSubstitutions(date: dateFormatted, sectionId: _selectedSectionId!),
      ]);

      final rawSlots = results[0];
      final rawSubstitutions = results[1];

      final slots = rawSlots
          .whereType<Map<String, dynamic>>()
          .map((j) => TimetableSlotItem.fromJson(j))
          .toList();

      final subs = rawSubstitutions
          .whereType<Map<String, dynamic>>()
          .map((j) => TeacherSubstitutionItem.fromJson(j))
          .toList();

      if (mounted) {
        setState(() {
          _slots = slots;
          _substitutions = subs;
          _isLoading = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isLoading = false;
          _error = e;
        });
      }
    }
  }

  Future<void> _switchActiveSchedule(String scheduleId) async {
    try {
      await ref.read(apiClientProvider).activateTimetableSchedule(scheduleId);
      await _loadMetadata();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Active timetable session updated.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (mounted) {
        ErrorPresenter.showSnackBar(context, e, fallback: 'Unable to switch session.');
      }
    }
  }

  Future<void> _openScheduleConfig() async {
    var schedules = _schedules;
    if (schedules.isEmpty) {
      try {
        final raw = await ref.read(apiClientProvider).getTimetableSchedules();
        schedules = raw
            .whereType<Map<String, dynamic>>()
            .map(TimetableScheduleProfileItem.fromJson)
            .toList();
        if (mounted) setState(() => _schedules = schedules);
      } catch (e) {
        if (mounted) {
          ErrorPresenter.showSnackBar(
            context,
            e,
            fallback: 'Unable to load timetable schedules.',
          );
        }
        return;
      }
    }
    if (!mounted) return;
    final changed = await showDialog<bool>(
      context: context,
      builder: (_) => TimetableScheduleConfigDialog(schedules: schedules),
    );
    if (changed == true) {
      await _loadMetadata();
    }
  }

  ClassRoomItem? get _currentClass {
    for (final c in _classes) {
      if (c.id == _selectedClassId) return c;
    }
    return _classes.isNotEmpty ? _classes.first : null;
  }

  String get _currentClassSectionLabel {
    final c = _currentClass;
    if (c == null) return 'Class 10-A';
    for (final s in c.sections) {
      if (s.id == _selectedSectionId) return '${c.name} - Sec ${s.name}';
    }
    return c.name;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final isHindi = l10n.isHindi;
    final assignedProxiesCount = _substitutions.where((s) => s.status == 'Assigned').length;

    final isCompact = MediaQuery.sizeOf(context).width < 600;

    return DefaultTabController(
      length: 3,
      child: Scaffold(
        backgroundColor: context.backgroundColor,
        appBar: AppBar(
          title: Text(
            isHindi
                ? (isCompact ? 'समय सारिणी' : 'समय सारिणी एवं शिक्षक प्रतिस्थापन')
                : (isCompact ? 'Timetable' : 'Timetable & Proxy Substitution'),
            style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 18),
            overflow: TextOverflow.ellipsis,
          ),
          actions: [
            Padding(
              padding: const EdgeInsets.symmetric(vertical: 8),
              child: FilledButton.tonalIcon(
                icon: const Icon(Icons.schedule_outlined, size: 18),
                label: Text(
                  isHindi
                      ? (isCompact ? 'सेटिंग' : 'सत्र एवं कालांश')
                      : (isCompact ? 'Setup' : 'Setup Schedule'),
                ),
                onPressed: _openScheduleConfig,
              ),
            ),
            const SizedBox(width: 4),
            IconButton(
              icon: const Icon(Icons.refresh),
              tooltip: isHindi ? 'रीफ्रेश करें' : 'Refresh',
              onPressed: _loadMetadata,
            ),
          ],
          bottom: TabBar(
            isScrollable: isCompact,
            tabAlignment: isCompact ? TabAlignment.start : TabAlignment.fill,
            indicatorColor: context.primaryColor,
            labelColor: context.primaryColor,
            unselectedLabelColor: context.textSecondaryColor,
            labelStyle: const TextStyle(fontWeight: FontWeight.w600, fontSize: 13),
            tabs: [
              Tab(
                icon: const Icon(Icons.table_chart_outlined, size: 18),
                text: isHindi ? 'कक्षा समय-सारणी' : 'Class Timetable',
              ),
              Tab(
                icon: const Icon(Icons.person_pin_outlined, size: 18),
                text: isHindi ? 'शिक्षक सारणी' : 'Teacher Schedule',
              ),
              Tab(
                icon: const Icon(Icons.swap_horiz_rounded, size: 18),
                text: isHindi ? 'दैनिक प्रतिस्थापन' : 'Daily Substitutions',
              ),
            ],
          ),
        ),
        body: _isLoading
            ? const AppLoader.page()
            : _error != null
                ? ErrorPresenter.buildStateCard(
                    context,
                    _error!,
                    onRetry: _loadMetadata,
                  )
                : TabBarView(
                    children: [
                      // Tab 1: Class Timetable Grid
                      Column(
                        children: [
                          // Responsive Class & Section Selector Bar
                          Container(
                            width: double.infinity,
                            color: context.surfaceColor,
                            padding: EdgeInsets.symmetric(
                              horizontal: isCompact ? AppSpacing.md : AppSpacing.lg,
                              vertical: isCompact ? AppSpacing.sm : AppSpacing.md,
                            ),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                if (isCompact)
                                  Row(
                                    children: [
                                      Icon(Icons.meeting_room_outlined, color: context.primaryColor, size: 18),
                                      const SizedBox(width: 6),
                                      Expanded(
                                        child: InkWell(
                                          onTap: () => setState(() => _mobileFiltersExpanded = !_mobileFiltersExpanded),
                                          borderRadius: BorderRadius.circular(8),
                                          child: Padding(
                                            padding: const EdgeInsets.symmetric(vertical: 4),
                                            child: Row(
                                              children: [
                                                Flexible(
                                                  child: Text(
                                                    [
                                                      _currentClass?.name ?? 'Class',
                                                      if (_currentClass != null && _selectedSectionId != null)
                                                        'Sec ${_currentClass!.sections.where((s) => s.id == _selectedSectionId).firstOrNull?.name ?? ''}',
                                                      if (_activeSchedule != null) _activeSchedule!.name,
                                                    ].join(' • '),
                                                    style: AppTypography.labelLarge.copyWith(fontSize: 13),
                                                    maxLines: 1,
                                                    overflow: TextOverflow.ellipsis,
                                                  ),
                                                ),
                                                const SizedBox(width: 6),
                                                Container(
                                                  padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                                                  decoration: BoxDecoration(
                                                    color: context.primaryColor.withValues(alpha: 0.12),
                                                    borderRadius: BorderRadius.circular(AppRadius.pill),
                                                  ),
                                                  child: Text(
                                                    '${_slots.length}/${_activeDays.length * _activePeriods.length}',
                                                    style: TextStyle(
                                                      fontSize: 11,
                                                      fontWeight: FontWeight.w600,
                                                      color: context.primaryColor,
                                                    ),
                                                  ),
                                                ),
                                                const SizedBox(width: 4),
                                                Icon(
                                                  _mobileFiltersExpanded ? Icons.expand_less : Icons.expand_more,
                                                  size: 18,
                                                  color: context.textSecondaryColor,
                                                ),
                                              ],
                                            ),
                                          ),
                                        ),
                                      ),
                                      IconButton(
                                        tooltip: isHindi ? 'सत्र विन्यास' : 'Configure Periods',
                                        visualDensity: VisualDensity.compact,
                                        icon: Icon(Icons.tune, size: 19, color: context.primaryColor),
                                        onPressed: _openScheduleConfig,
                                      ),
                                    ],
                                  ),
                                if (!isCompact || _mobileFiltersExpanded) ...[
                                  if (isCompact) const SizedBox(height: AppSpacing.sm),
                                  Wrap(
                                    spacing: AppSpacing.md,
                                    runSpacing: AppSpacing.sm,
                                    crossAxisAlignment: WrapCrossAlignment.center,
                                    children: [
                                      if (!isCompact)
                                        Row(
                                          mainAxisSize: MainAxisSize.min,
                                          children: [
                                            Icon(Icons.meeting_room_outlined, color: context.primaryColor, size: 20),
                                            const SizedBox(width: AppSpacing.sm),
                                            Text(
                                              isHindi ? 'कक्षा चुनें:' : 'Classroom:',
                                              style: AppTypography.labelLarge,
                                            ),
                                          ],
                                        ),
                                      Container(
                                        padding: const EdgeInsets.symmetric(horizontal: AppSpacing.md, vertical: 2),
                                        decoration: BoxDecoration(
                                          color: context.backgroundColor,
                                          borderRadius: BorderRadius.circular(AppRadius.sm),
                                          border: Border.all(color: context.borderColor),
                                        ),
                                        child: DropdownButtonHideUnderline(
                                          child: DropdownButton<String>(
                                            value: _selectedClassId,
                                            isDense: true,
                                            items: _classes.map((c) => DropdownMenuItem(value: c.id, child: Text(c.name))).toList(),
                                            onChanged: (val) {
                                              if (val != null) {
                                                setState(() {
                                                  _selectedClassId = val;
                                                  final cls = _classes.firstWhere((c) => c.id == val);
                                                  if (cls.sections.isNotEmpty) {
                                                    _selectedSectionId = cls.sections.first.id;
                                                  }
                                                });
                                                _loadSectionTimetable();
                                              }
                                            },
                                          ),
                                        ),
                                      ),
                                      if (_currentClass != null && _currentClass!.sections.isNotEmpty)
                                        Container(
                                          padding: const EdgeInsets.symmetric(horizontal: AppSpacing.md, vertical: 2),
                                          decoration: BoxDecoration(
                                            color: context.backgroundColor,
                                            borderRadius: BorderRadius.circular(AppRadius.sm),
                                            border: Border.all(color: context.borderColor),
                                          ),
                                          child: DropdownButtonHideUnderline(
                                            child: DropdownButton<String>(
                                              value: _selectedSectionId,
                                              isDense: true,
                                              items: _currentClass!.sections
                                                  .map((s) => DropdownMenuItem(
                                                        value: s.id,
                                                        child: Text(isHindi ? 'अनुभाग ${s.name}' : 'Section ${s.name}'),
                                                      ))
                                                  .toList(),
                                              onChanged: (val) {
                                                if (val != null) {
                                                  setState(() => _selectedSectionId = val);
                                                  _loadSectionTimetable();
                                                }
                                              },
                                            ),
                                          ),
                                        ),
                                      if (!isCompact)
                                        Container(
                                          padding: const EdgeInsets.symmetric(horizontal: AppSpacing.sm + 2, vertical: 5),
                                          decoration: BoxDecoration(
                                            color: context.primaryColor.withValues(alpha: 0.12),
                                            borderRadius: BorderRadius.circular(AppRadius.pill),
                                          ),
                                          child: Text(
                                            isHindi
                                                ? '${_slots.length}/${_activeDays.length * _activePeriods.length} कालांश'
                                                : '${_slots.length}/${_activeDays.length * _activePeriods.length} slots',
                                            style: TextStyle(
                                              fontSize: 12,
                                              fontWeight: FontWeight.w600,
                                              color: context.primaryColor,
                                            ),
                                          ),
                                        ),
                                      if (_schedules.isNotEmpty)
                                        Container(
                                          padding: const EdgeInsets.symmetric(horizontal: AppSpacing.md, vertical: 2),
                                          decoration: BoxDecoration(
                                            color: context.backgroundColor,
                                            borderRadius: BorderRadius.circular(AppRadius.sm),
                                            border: Border.all(color: context.borderColor),
                                          ),
                                          child: DropdownButtonHideUnderline(
                                            child: DropdownButton<String>(
                                              value: _activeSchedule?.id,
                                              isDense: true,
                                              items: _schedules
                                                  .map((s) => DropdownMenuItem(
                                                        value: s.id,
                                                        child: Text(s.name),
                                                      ))
                                                  .toList(),
                                              onChanged: (val) {
                                                if (val != null && val != _activeSchedule?.id) {
                                                  _switchActiveSchedule(val);
                                                }
                                              },
                                            ),
                                          ),
                                        ),
                                      if (!isCompact)
                                        OutlinedButton.icon(
                                          icon: const Icon(Icons.tune, size: 16),
                                          label: Text(isHindi ? 'सत्र विन्यास' : 'Configure Periods'),
                                          onPressed: _openScheduleConfig,
                                        ),
                                      if (assignedProxiesCount > 0)
                                  Container(
                                    padding: const EdgeInsets.symmetric(horizontal: AppSpacing.sm + 2, vertical: 5),
                                    decoration: BoxDecoration(
                                      color: AppColors.secondary.withValues(alpha: 0.14),
                                      borderRadius: BorderRadius.circular(AppRadius.pill),
                                    ),
                                    child: Text(
                                      isHindi
                                          ? 'आज $assignedProxiesCount प्रॉक्सी'
                                          : '$assignedProxiesCount proxy today',
                                      style: const TextStyle(
                                        fontSize: 12,
                                        fontWeight: FontWeight.w600,
                                        color: AppColors.secondary,
                                      ),
                                    ),
                                  ),
                              ],
                            ),
                          ],
                        ],
                      ),
                    ),
                          const Divider(height: 1),
                          Expanded(
                            child: TimetableGridView(
                              academicYearId: _currentClass?.sections.firstOrNull?.classRoomId ?? '',
                              classRoomId: _selectedClassId ?? '',
                              sectionId: _selectedSectionId ?? '',
                              classSectionLabel: _currentClassSectionLabel,
                              slots: _slots,
                              substitutions: _substitutions,
                              subjects: _subjects,
                              teachers: _teachers,
                              periods: _activePeriods,
                              days: _activeDays,
                              onRefresh: _loadSectionTimetable,
                            ),
                          ),
                        ],
                      ),

                      // Tab 2: Teacher Schedule View
                      TeacherScheduleView(
                        teachers: _teachers,
                        classes: _classes,
                        periods: _activePeriods,
                        days: _activeDays,
                      ),

                      // Tab 3: Daily Substitutions
                      SubstitutionsTabView(
                        classes: _classes,
                      ),
                    ],
                  ),
      ),
    );
  }
}
