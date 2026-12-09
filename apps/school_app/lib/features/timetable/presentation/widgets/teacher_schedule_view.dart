import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../../core/errors/error_presenter.dart';
import '../../../../core/state/app_providers.dart';
import '../../../master_data/models/class_item.dart';
import '../../../master_data/models/staff_item.dart';
import '../../models/timetable_item.dart';
import 'teacher_period_tile.dart';
import 'timetable_style.dart';

class TeacherScheduleView extends ConsumerStatefulWidget {
  final List<StaffItem> teachers;
  final List<ClassRoomItem> classes;
  final List<TimetablePeriodInfo> periods;
  final List<TimetableDayInfo> days;

  const TeacherScheduleView({
    super.key,
    required this.teachers,
    required this.classes,
    this.periods = TimetableStyle.periods,
    this.days = TimetableStyle.days,
  });

  @override
  ConsumerState<TeacherScheduleView> createState() => _TeacherScheduleViewState();
}

class _TeacherScheduleViewState extends ConsumerState<TeacherScheduleView> {
  String? _selectedTeacherId;
  int _selectedDay = 1;

  bool _isLoading = false;
  Object? _error;
  List<TimetableSlotItem> _slots = [];

  @override
  void initState() {
    super.initState();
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
      _error = null;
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
          _error = e;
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
    return 'Class';
  }

  Widget? _buildHeroCard(List<TimetableSlotItem> daySlots, TimeOfDay nowTime, bool isHindi) {
    final nowMinutes = nowTime.hour * 60 + nowTime.minute;
    TimetablePeriodInfo? targetPeriod;
    TimetableSlotItem? targetSlot;
    var isLive = false;

    for (final p in widget.periods) {
      final slot = daySlots.where((s) => s.periodNumber == p.periodNumber).firstOrNull;
      if (slot == null) continue;
      if (p.isActiveAt(nowTime)) {
        targetPeriod = p;
        targetSlot = slot;
        isLive = true;
        break;
      }
      if (p.startMinutes > nowMinutes && targetPeriod == null) {
        targetPeriod = p;
        targetSlot = slot;
      }
    }

    if (targetPeriod == null || targetSlot == null) return null;
    return TeacherCurrentClassCard(
      period: targetPeriod,
      slot: targetSlot,
      sectionLabel: _resolveSectionLabel(targetSlot.sectionId),
      isLive: isLive,
      isHindi: isHindi,
    );
  }

  @override
  Widget build(BuildContext context) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final todayWeekday = DateTime.now().weekday;
    final nowTime = TimeOfDay.now();
    final daySlots = _slots.where((s) => s.dayOfWeek == _selectedDay).toList();
    final heroCard = (!_isLoading && _error == null && _selectedDay == todayWeekday)
        ? _buildHeroCard(daySlots, nowTime, isHindi)
        : null;

    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        _buildControlsCard(isHindi, todayWeekday),
        const SizedBox(height: AppSpacing.md),
        if (heroCard != null) heroCard,
        _buildSummaryRow(daySlots.length, _slots.length, isHindi),
        const SizedBox(height: AppSpacing.lg),
        if (_isLoading)
          for (var i = 0; i < 5; i++) const AppSkeletonCard()
        else if (_error != null)
          ErrorPresenter.buildBanner(context, _error!, onRetry: _loadSchedule)
        else
          for (final period in widget.periods) ...[
            () {
              final slot = daySlots.where((s) => s.periodNumber == period.periodNumber).firstOrNull;
              return TeacherPeriodTile(
                period: period,
                slot: slot,
                sectionLabel: slot != null ? _resolveSectionLabel(slot.sectionId) : null,
                isCurrent: _selectedDay == todayWeekday && period.isActiveAt(nowTime),
                isHindi: isHindi,
              );
            }(),
            if (period.breakAfterEn != null) ...[
              BreakDividerBand(period: period, isHindi: isHindi),
              const SizedBox(height: AppSpacing.sm),
            ],
          ],
      ],
    );
  }

  Widget _buildControlsCard(bool isHindi, int todayWeekday) {
    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(AppRadius.md),
        side: BorderSide(color: context.borderColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            DropdownButtonFormField<String>(
              initialValue: _selectedTeacherId,
              isExpanded: true,
              decoration: InputDecoration(
                labelText: isHindi ? 'शिक्षक चुनें' : 'Select Teacher',
                prefixIcon: const Icon(Icons.person_search_outlined),
              ),
              items: widget.teachers.map((t) {
                return DropdownMenuItem(
                  value: t.id,
                  child: Text(
                    '${t.fullName} (${t.employeeCode}) • ${t.designation ?? t.role}',
                    overflow: TextOverflow.ellipsis,
                  ),
                );
              }).toList(),
              onChanged: (val) {
                if (val != null) {
                  setState(() => _selectedTeacherId = val);
                  _loadSchedule();
                }
              },
            ),
            const SizedBox(height: AppSpacing.md),
            SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              child: Row(
                children: widget.days.map((d) {
                  final isSelected = _selectedDay == d.dayOfWeek;
                  final isToday = d.dayOfWeek == todayWeekday;
                  return Padding(
                    padding: const EdgeInsets.only(right: AppSpacing.sm),
                    child: ChoiceChip(
                      selected: isSelected,
                      label: Text(isToday ? '${d.shortLabel(isHindi)} •' : d.label(isHindi)),
                      labelStyle: TextStyle(
                        color: isSelected ? Colors.white : context.textPrimaryColor,
                        fontWeight: isSelected || isToday ? FontWeight.bold : FontWeight.normal,
                        fontSize: 12,
                      ),
                      selectedColor: AppColors.primary,
                      backgroundColor: context.backgroundColor,
                      side: BorderSide(
                        color: isSelected
                            ? AppColors.primary
                            : (isToday ? AppColors.primary.withValues(alpha: 0.45) : context.borderColor),
                      ),
                      onSelected: (val) {
                        if (val) setState(() => _selectedDay = d.dayOfWeek);
                      },
                    ),
                  );
                }).toList(),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildSummaryRow(int dayCount, int weekCount, bool isHindi) {
    return Row(
      children: [
        Expanded(
          child: _SummaryChip(
            icon: Icons.today_outlined,
            color: AppColors.primary,
            label: isHindi ? 'आज $dayCount कालांश' : '$dayCount Periods Selected Day',
          ),
        ),
        const SizedBox(width: AppSpacing.md),
        Expanded(
          child: _SummaryChip(
            icon: Icons.date_range_outlined,
            color: AppColors.secondary,
            label: isHindi ? 'साप्ताहिक $weekCount कालांश' : '$weekCount Weekly Periods',
          ),
        ),
      ],
    );
  }
}

class _SummaryChip extends StatelessWidget {
  final IconData icon;
  final Color color;
  final String label;

  const _SummaryChip({required this.icon, required this.color, required this.label});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(AppSpacing.md),
      decoration: BoxDecoration(
        color: context.surfaceColor,
        borderRadius: BorderRadius.circular(AppRadius.md),
        border: Border.all(color: context.borderColor),
      ),
      child: Row(
        children: [
          Icon(icon, color: color, size: 20),
          const SizedBox(width: AppSpacing.sm),
          Expanded(
            child: Text(label, style: AppTypography.labelLarge, overflow: TextOverflow.ellipsis),
          ),
        ],
      ),
    );
  }
}
