import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../../master_data/models/class_item.dart';
import '../../../master_data/models/staff_item.dart';
import '../../models/timetable_item.dart';

class TeacherScheduleView extends ConsumerStatefulWidget {
  final List<StaffItem> teachers;
  final List<ClassRoomItem> classes;

  const TeacherScheduleView({
    super.key,
    required this.teachers,
    required this.classes,
  });

  @override
  ConsumerState<TeacherScheduleView> createState() => _TeacherScheduleViewState();
}

class _TeacherScheduleViewState extends ConsumerState<TeacherScheduleView> {
  String? _selectedTeacherId;
  int _selectedDay = 1; // 1 = Monday .. 6 = Saturday

  bool _isLoading = false;
  String? _errorMessage;
  List<TimetableSlotItem> _slots = [];

  final List<Map<String, dynamic>> _days = const [
    {'name': 'Monday', 'day': 1},
    {'name': 'Tuesday', 'day': 2},
    {'name': 'Wednesday', 'day': 3},
    {'name': 'Thursday', 'day': 4},
    {'name': 'Friday', 'day': 5},
    {'name': 'Saturday', 'day': 6},
  ];

  @override
  void initState() {
    super.initState();
    // Default to today or Monday
    final nowDay = DateTime.now().weekday;
    if (nowDay >= 1 && nowDay <= 6) {
      _selectedDay = nowDay;
    }

    if (widget.teachers.isNotEmpty) {
      _selectedTeacherId = widget.teachers.first.id;
      _loadSchedule();
    }
  }

  Future<void> _loadSchedule() async {
    if (_selectedTeacherId == null) return;

    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      final rawList = await client.getTeacherSchedule(_selectedTeacherId!);

      final list = rawList
          .whereType<Map<String, dynamic>>()
          .map((j) => TimetableSlotItem.fromJson(j))
          .toList();

      if (mounted) {
        setState(() {
          _slots = list;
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

  String _resolveSectionLabel(String sectionId) {
    for (final c in widget.classes) {
      for (final s in c.sections) {
        if (s.id == sectionId) return '${c.name} - Sec ${s.name}';
      }
    }
    return 'Class 10-A';
  }

  @override
  Widget build(BuildContext context) {
    final daySlots = _slots.where((s) => s.dayOfWeek == _selectedDay).toList();
    final totalWeeklySlots = _slots.length;
    final totalTodaySlots = daySlots.length;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        // Controls: Teacher Dropdown & Day Selector
        Card(
          elevation: 0,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12),
            side: const BorderSide(color: AppColors.divider),
          ),
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                DropdownButtonFormField<String>(
                  value: _selectedTeacherId,
                  decoration: const InputDecoration(
                    labelText: 'Select Teacher',
                    prefixIcon: Icon(Icons.person_search_outlined),
                  ),
                  items: widget.teachers.map((t) {
                    return DropdownMenuItem(
                      value: t.id,
                      child: Text('${t.fullName} (${t.employeeCode}) • ${t.designation ?? t.role}'),
                    );
                  }).toList(),
                  onChanged: (val) {
                    if (val != null) {
                      setState(() => _selectedTeacherId = val);
                      _loadSchedule();
                    }
                  },
                ),
                const SizedBox(height: 14),
                // Days Filter Chips
                SingleChildScrollView(
                  scrollDirection: Axis.horizontal,
                  child: Row(
                    children: _days.map((d) {
                      final isSelected = _selectedDay == d['day'];
                      return Padding(
                        padding: const EdgeInsets.only(right: 8),
                        child: ChoiceChip(
                          selected: isSelected,
                          label: Text(d['name'] as String),
                          labelStyle: TextStyle(
                            color: isSelected ? Colors.white : AppColors.textPrimary,
                            fontWeight: isSelected ? FontWeight.bold : FontWeight.normal,
                            fontSize: 12,
                          ),
                          selectedColor: AppColors.primary,
                          backgroundColor: AppColors.background,
                          side: BorderSide(color: isSelected ? AppColors.primary : AppColors.divider),
                          onSelected: (val) {
                            if (val) setState(() => _selectedDay = d['day'] as int);
                          },
                        ),
                      );
                    }).toList(),
                  ),
                ),
              ],
            ),
          ),
        ),
        const SizedBox(height: 14),

        // Workload Summary Chips
        Row(
          children: [
            Expanded(
              child: Container(
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: AppColors.surface,
                  borderRadius: BorderRadius.circular(10),
                  border: Border.all(color: AppColors.divider),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.today_outlined, color: AppColors.primary, size: 20),
                    const SizedBox(width: 8),
                    Text('$totalTodaySlots Periods Today', style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13)),
                  ],
                ),
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Container(
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: AppColors.surface,
                  borderRadius: BorderRadius.circular(10),
                  border: Border.all(color: AppColors.divider),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.date_range_outlined, color: AppColors.secondary, size: 20),
                    const SizedBox(width: 8),
                    Text('$totalWeeklySlots Weekly Periods', style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13)),
                  ],
                ),
              ),
            ),
          ],
        ),
        const SizedBox(height: 16),

        // Timeline of 8 Periods
        if (_isLoading)
          const Center(child: Padding(padding: EdgeInsets.all(32), child: CircularProgressIndicator()))
        else if (_errorMessage != null)
          Center(child: Text(_errorMessage!, style: const TextStyle(color: AppColors.error)))
        else ...[
          for (int period = 1; period <= 8; period++) ...[
            _buildPeriodRow(period, daySlots),
          ],
        ],
      ],
    );
  }

  Widget _buildPeriodRow(int periodNum, List<TimetableSlotItem> daySlots) {
    final slot = daySlots.where((s) => s.periodNumber == periodNum).firstOrNull;

    const timings = {
      1: '08:30 - 09:15',
      2: '09:15 - 10:00',
      3: '10:15 - 11:00',
      4: '11:00 - 11:45',
      5: '12:30 - 01:15',
      6: '01:15 - 02:00',
      7: '02:00 - 02:45',
      8: '02:45 - 03:30',
    };

    final time = timings[periodNum] ?? '';

    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: slot != null ? AppColors.surface : AppColors.background,
        borderRadius: BorderRadius.circular(10),
        border: Border.all(
          color: slot != null ? AppColors.primary.withValues(alpha: 0.2) : AppColors.divider,
        ),
      ),
      child: Row(
        children: [
          Container(
            width: 40,
            height: 40,
            alignment: Alignment.center,
            decoration: BoxDecoration(
              color: slot != null ? AppColors.primary.withValues(alpha: 0.1) : AppColors.divider,
              borderRadius: BorderRadius.circular(8),
            ),
            child: Text(
              'P$periodNum',
              style: TextStyle(
                fontWeight: FontWeight.bold,
                color: slot != null ? AppColors.primary : AppColors.textSecondary,
              ),
            ),
          ),
          const SizedBox(width: 12),
          SizedBox(
            width: 90,
            child: Text(time, style: const TextStyle(fontSize: 11, color: AppColors.textSecondary)),
          ),
          const SizedBox(width: 12),
          if (slot != null) ...[
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Text(slot.subjectName, style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 14)),
                      const SizedBox(width: 6),
                      Text('[${slot.subjectCode}]', style: const TextStyle(fontSize: 11, color: AppColors.textSecondary)),
                    ],
                  ),
                  const SizedBox(height: 2),
                  Text(
                    '${_resolveSectionLabel(slot.sectionId)} • ${slot.roomNumber ?? 'Room'}',
                    style: const TextStyle(fontSize: 12, color: AppColors.textSecondary),
                  ),
                ],
              ),
            ),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
              decoration: BoxDecoration(
                color: AppColors.primary.withValues(alpha: 0.1),
                borderRadius: BorderRadius.circular(6),
              ),
              child: const Text('Teaching', style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: AppColors.primary)),
            ),
          ] else ...[
            const Expanded(
              child: Text(
                'Free Period — Available for Proxy duty',
                style: TextStyle(fontSize: 13, color: AppColors.success, fontWeight: FontWeight.w500),
              ),
            ),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
              decoration: BoxDecoration(
                color: AppColors.success.withValues(alpha: 0.1),
                borderRadius: BorderRadius.circular(6),
              ),
              child: const Text('Free', style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: AppColors.success)),
            ),
          ],
        ],
      ),
    );
  }
}
