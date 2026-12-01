import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../../master_data/models/class_item.dart';
import '../../master_data/models/staff_item.dart';
import '../../master_data/models/subject_item.dart';
import '../models/timetable_item.dart';
import 'widgets/substitutions_tab_view.dart';
import 'widgets/teacher_schedule_view.dart';
import 'widgets/timetable_grid_view.dart';

class TimetableScreen extends ConsumerStatefulWidget {
  const TimetableScreen({super.key});

  @override
  ConsumerState<TimetableScreen> createState() => _TimetableScreenState();
}

class _TimetableScreenState extends ConsumerState<TimetableScreen> {
  bool _isLoading = true;
  String? _errorMessage;

  List<ClassRoomItem> _classes = [];
  List<SubjectItem> _subjects = [];
  List<StaffItem> _teachers = [];

  String? _selectedClassId;
  String? _selectedSectionId;

  List<TimetableSlotItem> _slots = [];
  List<TeacherSubstitutionItem> _substitutions = [];

  @override
  void initState() {
    super.initState();
    _loadMetadata();
  }

  Future<void> _loadMetadata() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);

      final futures = await Future.wait([
        client.getAcademicClasses(),
        client.getAcademicSubjects(),
        client.getStaffList(role: 'Teacher'),
      ]);

      final rawClasses = futures[0] as List<dynamic>;
      final rawSubjects = futures[1] as List<dynamic>;
      final rawStaff = futures[2] as List<dynamic>;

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

      _classes = classes;
      _subjects = subjects;
      _teachers = teachers;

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
          _errorMessage = e.toString().replaceAll('Exception:', '').trim();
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

      final rawSlots = results[0] as List<dynamic>;
      final rawSubstitutions = results[1] as List<dynamic>;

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
          _errorMessage = e.toString().replaceAll('Exception:', '').trim();
        });
      }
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

    return DefaultTabController(
      length: 3,
      child: Scaffold(
        backgroundColor: AppColors.background,
        appBar: AppBar(
          title: Text(
            l10n.isHindi ? 'समय सारिणी एवं शिक्षक प्रतिस्थापन' : 'Timetable & Proxy Substitution',
            style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 18),
          ),
          actions: [
            IconButton(
              icon: const Icon(Icons.refresh),
              tooltip: 'Refresh',
              onPressed: _loadMetadata,
            ),
          ],
          bottom: const TabBar(
            indicatorColor: AppColors.primary,
            labelColor: AppColors.primary,
            unselectedLabelColor: AppColors.textSecondary,
            labelStyle: TextStyle(fontWeight: FontWeight.w600, fontSize: 13),
            tabs: [
              Tab(icon: Icon(Icons.table_chart_outlined, size: 18), text: 'Class Timetable'),
              Tab(icon: Icon(Icons.person_pin_outlined, size: 18), text: 'Teacher Schedule'),
              Tab(icon: Icon(Icons.swap_horiz_rounded, size: 18), text: 'Daily Substitutions'),
            ],
          ),
        ),
        body: _isLoading
            ? const Center(child: CircularProgressIndicator())
            : _errorMessage != null
                ? Center(
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        const Icon(Icons.error_outline, size: 48, color: AppColors.error),
                        const SizedBox(height: 12),
                        Text(_errorMessage!, style: const TextStyle(color: AppColors.error)),
                        const SizedBox(height: 12),
                        ElevatedButton(onPressed: _loadMetadata, child: const Text('Retry')),
                      ],
                    ),
                  )
                : TabBarView(
                    children: [
                      // Tab 1: Class Timetable Grid
                      Column(
                        children: [
                          // Class & Section Selector Bar
                          Container(
                            color: AppColors.surface,
                            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
                            child: Row(
                              children: [
                                const Icon(Icons.meeting_room_outlined, color: AppColors.primary, size: 20),
                                const SizedBox(width: 8),
                                const Text('Select Classroom: ', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 13)),
                                const SizedBox(width: 8),
                                DropdownButton<String>(
                                  value: _selectedClassId,
                                  underline: const SizedBox(),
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
                                const SizedBox(width: 12),
                                if (_currentClass != null && _currentClass!.sections.isNotEmpty)
                                  DropdownButton<String>(
                                    value: _selectedSectionId,
                                    underline: const SizedBox(),
                                    items: _currentClass!.sections.map((s) => DropdownMenuItem(value: s.id, child: Text('Section ${s.name}'))).toList(),
                                    onChanged: (val) {
                                      if (val != null) {
                                        setState(() => _selectedSectionId = val);
                                        _loadSectionTimetable();
                                      }
                                    },
                                  ),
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
                              onRefresh: _loadSectionTimetable,
                            ),
                          ),
                        ],
                      ),

                      // Tab 2: Teacher Schedule View
                      TeacherScheduleView(
                        teachers: _teachers,
                        classes: _classes,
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
