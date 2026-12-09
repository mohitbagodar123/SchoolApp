import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import '../../models/timetable_item.dart';
import 'timetable_slot_card.dart';
import 'timetable_style.dart';

class TimetableDesktopMatrix extends StatefulWidget {
  final bool isHindi;
  final int todayWeekday;
  final TimeOfDay nowTime;
  final List<TimetablePeriodInfo> periods;
  final List<TimetableDayInfo> days;
  final TimetableSlotItem? Function(int dayOfWeek, int periodNumber) findSlot;
  final TeacherSubstitutionItem? Function(int dayOfWeek, int periodNumber) findSubstitution;
  final void Function(int dayOfWeek, int periodNumber, TimetableSlotItem? existing) onEditSlot;
  final void Function(TimetableSlotItem slot) onAssignProxy;

  const TimetableDesktopMatrix({
    super.key,
    required this.isHindi,
    required this.todayWeekday,
    required this.nowTime,
    this.periods = TimetableStyle.periods,
    this.days = TimetableStyle.days,
    required this.findSlot,
    required this.findSubstitution,
    required this.onEditSlot,
    required this.onAssignProxy,
  });

  @override
  State<TimetableDesktopMatrix> createState() => _TimetableDesktopMatrixState();
}

class _TimetableDesktopMatrixState extends State<TimetableDesktopMatrix> {
  static const double _periodColWidth = 112;
  static const double _dayColWidth = 176;

  final ScrollController _headerHScroll = ScrollController();
  final ScrollController _bodyHScroll = ScrollController();
  final ScrollController _railVScroll = ScrollController();
  final ScrollController _bodyVScroll = ScrollController();
  bool _syncingH = false;
  bool _syncingV = false;

  @override
  void initState() {
    super.initState();
    _headerHScroll.addListener(() => _syncScroll(_headerHScroll, _bodyHScroll, isHorizontal: true));
    _bodyHScroll.addListener(() => _syncScroll(_bodyHScroll, _headerHScroll, isHorizontal: true));
    _railVScroll.addListener(() => _syncScroll(_railVScroll, _bodyVScroll, isHorizontal: false));
    _bodyVScroll.addListener(() => _syncScroll(_bodyVScroll, _railVScroll, isHorizontal: false));
  }

  void _syncScroll(ScrollController source, ScrollController target, {required bool isHorizontal}) {
    if (!source.hasClients || !target.hasClients) return;
    if (isHorizontal ? _syncingH : _syncingV) return;
    if (isHorizontal) {
      _syncingH = true;
    } else {
      _syncingV = true;
    }
    target.jumpTo(source.offset.clamp(0.0, target.position.maxScrollExtent));
    if (isHorizontal) {
      _syncingH = false;
    } else {
      _syncingV = false;
    }
  }

  @override
  void dispose() {
    _headerHScroll.dispose();
    _bodyHScroll.dispose();
    _railVScroll.dispose();
    _bodyVScroll.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final matrixWidth = widget.days.length * _dayColWidth +
        (widget.days.length - 1) * AppSpacing.sm;

    return Padding(
      padding: const EdgeInsets.all(AppSpacing.lg),
      child: Column(
        children: [
          _buildStickyHeaderRow(matrixWidth),
          const SizedBox(height: AppSpacing.sm),
          Expanded(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                _buildStickyPeriodRail(),
                const SizedBox(width: AppSpacing.sm),
                Expanded(child: _buildScrollableMatrix(matrixWidth)),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildStickyHeaderRow(double matrixWidth) {
    return Row(
      children: [
        Container(
          width: _periodColWidth,
          padding: const EdgeInsets.symmetric(vertical: AppSpacing.md, horizontal: AppSpacing.sm),
          decoration: BoxDecoration(
            color: context.surfaceColor,
            borderRadius: BorderRadius.circular(AppRadius.md),
            border: Border.all(color: context.borderColor),
          ),
          alignment: Alignment.center,
          child: Text(widget.isHindi ? 'कालांश' : 'Period', style: AppTypography.titleSmall),
        ),
        const SizedBox(width: AppSpacing.sm),
        Expanded(
          child: SingleChildScrollView(
            controller: _headerHScroll,
            scrollDirection: Axis.horizontal,
            child: SizedBox(
              width: matrixWidth,
              child: Row(
                children: [
                  for (int i = 0; i < widget.days.length; i++) ...[
                    if (i > 0) const SizedBox(width: AppSpacing.sm),
                    _DayHeaderCell(
                      day: widget.days[i],
                      isToday: widget.days[i].dayOfWeek == widget.todayWeekday,
                      isHindi: widget.isHindi,
                      width: _dayColWidth,
                    ),
                  ],
                ],
              ),
            ),
          ),
        ),
      ],
    );
  }

  Widget _buildStickyPeriodRail() {
    return SizedBox(
      width: _periodColWidth,
      child: ScrollConfiguration(
        behavior: ScrollConfiguration.of(context).copyWith(scrollbars: false),
        child: SingleChildScrollView(
          controller: _railVScroll,
          child: Column(
            children: [
              for (final p in widget.periods) ...[
                _PeriodRailCell(
                  period: p,
                  isCurrent: p.isActiveAt(widget.nowTime),
                  isHindi: widget.isHindi,
                ),
                if (p.breakAfterEn != null)
                  SizedBox(
                    height: 42,
                    child: Center(
                      child: Icon(
                        p.isLunchBreak ? Icons.restaurant_outlined : Icons.coffee_outlined,
                        size: 16,
                        color: AppColors.textMuted,
                      ),
                    ),
                  ),
              ],
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildScrollableMatrix(double matrixWidth) {
    return Scrollbar(
      controller: _bodyVScroll,
      thumbVisibility: true,
      child: SingleChildScrollView(
        controller: _bodyVScroll,
        child: Scrollbar(
          controller: _bodyHScroll,
          thumbVisibility: true,
          notificationPredicate: (n) => n.metrics.axis == Axis.horizontal,
          child: SingleChildScrollView(
            controller: _bodyHScroll,
            scrollDirection: Axis.horizontal,
            child: SizedBox(
              width: matrixWidth,
              child: Column(
                children: [
                  for (final p in widget.periods) ...[
                    Padding(
                      padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                      child: IntrinsicHeight(
                        child: Row(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            for (int i = 0; i < widget.days.length; i++) ...[
                              if (i > 0) const SizedBox(width: AppSpacing.sm),
                              _buildMatrixCell(widget.days[i].dayOfWeek, p),
                            ],
                          ],
                        ),
                      ),
                    ),
                    if (p.breakAfterEn != null)
                      BreakDividerBand(period: p, isHindi: widget.isHindi),
                  ],
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget _buildMatrixCell(int dayNum, TimetablePeriodInfo p) {
    final slot = widget.findSlot(dayNum, p.periodNumber);
    final sub = widget.findSubstitution(dayNum, p.periodNumber);
    final isToday = dayNum == widget.todayWeekday;

    return SizedBox(
      width: _dayColWidth,
      child: TimetableSlotCard(
        slot: slot,
        substitution: sub,
        isToday: isToday,
        isCurrentPeriod: isToday && p.isActiveAt(widget.nowTime),
        isHindi: widget.isHindi,
        onTapEdit: () => widget.onEditSlot(dayNum, p.periodNumber, slot),
        onTapProxy: slot != null ? () => widget.onAssignProxy(slot) : null,
      ),
    );
  }
}

class _DayHeaderCell extends StatelessWidget {
  final TimetableDayInfo day;
  final bool isToday;
  final bool isHindi;
  final double width;

  const _DayHeaderCell({
    required this.day,
    required this.isToday,
    required this.isHindi,
    required this.width,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      width: width,
      padding: const EdgeInsets.symmetric(vertical: AppSpacing.md, horizontal: AppSpacing.sm),
      decoration: BoxDecoration(
        color: isToday ? AppColors.primary.withValues(alpha: 0.08) : context.surfaceColor,
        borderRadius: BorderRadius.circular(AppRadius.md),
        border: Border.all(
          color: isToday ? AppColors.primary.withValues(alpha: 0.4) : context.borderColor,
        ),
      ),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          Flexible(
            child: Text(
              day.label(isHindi),
              style: AppTypography.titleSmall.copyWith(
                color: isToday ? AppColors.primary : context.textPrimaryColor,
              ),
              overflow: TextOverflow.ellipsis,
            ),
          ),
          if (isToday) ...[
            const SizedBox(width: 6),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
              decoration: BoxDecoration(
                color: AppColors.primary,
                borderRadius: BorderRadius.circular(AppRadius.pill),
              ),
              child: Text(
                isHindi ? 'आज' : 'TODAY',
                style: const TextStyle(fontSize: 9, fontWeight: FontWeight.bold, color: Colors.white),
              ),
            ),
          ],
        ],
      ),
    );
  }
}

class _PeriodRailCell extends StatelessWidget {
  final TimetablePeriodInfo period;
  final bool isCurrent;
  final bool isHindi;

  const _PeriodRailCell({
    required this.period,
    required this.isCurrent,
    required this.isHindi,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      height: 108,
      margin: const EdgeInsets.only(bottom: AppSpacing.sm),
      padding: const EdgeInsets.symmetric(horizontal: AppSpacing.sm, vertical: 4),
      decoration: BoxDecoration(
        color: isCurrent ? AppColors.primary.withValues(alpha: 0.08) : context.surfaceColor,
        borderRadius: BorderRadius.circular(AppRadius.md),
        border: Border.all(color: isCurrent ? AppColors.primary : context.borderColor),
      ),
      child: FittedBox(
        fit: BoxFit.scaleDown,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Text(
              isHindi ? 'कालांश ${period.periodNumber}' : 'Period ${period.periodNumber}',
              style: AppTypography.titleSmall.copyWith(
                color: isCurrent ? AppColors.primary : context.textPrimaryColor,
              ),
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: 2),
            Text(
              period.timeRange,
              style: AppTypography.bodySmall.copyWith(fontSize: 11),
              textAlign: TextAlign.center,
            ),
            if (isCurrent) ...[
              const SizedBox(height: 2),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                decoration: BoxDecoration(
                  color: AppColors.primary,
                  borderRadius: BorderRadius.circular(AppRadius.pill),
                ),
                child: Text(
                  isHindi ? 'अभी' : 'NOW',
                  style: const TextStyle(fontSize: 9, fontWeight: FontWeight.bold, color: Colors.white),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
