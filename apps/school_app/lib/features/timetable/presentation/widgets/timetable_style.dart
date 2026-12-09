import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';

class TimetableDayInfo {
  final int dayOfWeek;
  final String nameEn;
  final String shortEn;
  final String nameHi;
  final String shortHi;

  const TimetableDayInfo({
    required this.dayOfWeek,
    required this.nameEn,
    required this.shortEn,
    required this.nameHi,
    required this.shortHi,
  });

  String label(bool isHindi) => isHindi ? nameHi : nameEn;
  String shortLabel(bool isHindi) => isHindi ? shortHi : shortEn;
}

class TimetablePeriodInfo {
  final int periodNumber;
  final String timeRange;
  final int startMinutes;
  final int endMinutes;
  final String? breakAfterTime;
  final String? breakAfterEn;
  final String? breakAfterHi;
  final bool isLunchBreak;

  const TimetablePeriodInfo({
    required this.periodNumber,
    required this.timeRange,
    required this.startMinutes,
    required this.endMinutes,
    this.breakAfterTime,
    this.breakAfterEn,
    this.breakAfterHi,
    this.isLunchBreak = false,
  });

  bool isActiveAt(TimeOfDay now) {
    final total = now.hour * 60 + now.minute;
    return total >= startMinutes && total < endMinutes;
  }
}

class SubjectColorStyle {
  final Color background;
  final Color accent;

  const SubjectColorStyle({
    required this.background,
    required this.accent,
  });
}

abstract final class TimetableStyle {
  static int parseMinutes(String hhMm, {int fallback = 8 * 60 + 30}) {
    final parts = hhMm.trim().split(':');
    if (parts.length != 2) return fallback;
    final h = int.tryParse(parts[0]);
    final m = int.tryParse(parts[1]);
    if (h == null || m == null) return fallback;
    return h * 60 + m;
  }

  static List<TimetableDayInfo> daysFor(List<int> workingDays) {
    if (workingDays.isEmpty) return days;
    final set = workingDays.toSet();
    final filtered = allWeekDays.where((d) => set.contains(d.dayOfWeek)).toList();
    return filtered.isEmpty ? days : filtered;
  }

  static const List<TimetableDayInfo> allWeekDays = [
    TimetableDayInfo(dayOfWeek: 1, nameEn: 'Monday', shortEn: 'Mon', nameHi: 'सोमवार', shortHi: 'सोम'),
    TimetableDayInfo(dayOfWeek: 2, nameEn: 'Tuesday', shortEn: 'Tue', nameHi: 'मंगलवार', shortHi: 'मंगल'),
    TimetableDayInfo(dayOfWeek: 3, nameEn: 'Wednesday', shortEn: 'Wed', nameHi: 'बुधवार', shortHi: 'बुध'),
    TimetableDayInfo(dayOfWeek: 4, nameEn: 'Thursday', shortEn: 'Thu', nameHi: 'गुरुवार', shortHi: 'गुरु'),
    TimetableDayInfo(dayOfWeek: 5, nameEn: 'Friday', shortEn: 'Fri', nameHi: 'शुक्रवार', shortHi: 'शुक्र'),
    TimetableDayInfo(dayOfWeek: 6, nameEn: 'Saturday', shortEn: 'Sat', nameHi: 'शनिवार', shortHi: 'शनि'),
    TimetableDayInfo(dayOfWeek: 7, nameEn: 'Sunday', shortEn: 'Sun', nameHi: 'रविवार', shortHi: 'रवि'),
  ];

  static const List<TimetableDayInfo> days = [
    TimetableDayInfo(dayOfWeek: 1, nameEn: 'Monday', shortEn: 'Mon', nameHi: 'सोमवार', shortHi: 'सोम'),
    TimetableDayInfo(dayOfWeek: 2, nameEn: 'Tuesday', shortEn: 'Tue', nameHi: 'मंगलवार', shortHi: 'मंगल'),
    TimetableDayInfo(dayOfWeek: 3, nameEn: 'Wednesday', shortEn: 'Wed', nameHi: 'बुधवार', shortHi: 'बुध'),
    TimetableDayInfo(dayOfWeek: 4, nameEn: 'Thursday', shortEn: 'Thu', nameHi: 'गुरुवार', shortHi: 'गुरु'),
    TimetableDayInfo(dayOfWeek: 5, nameEn: 'Friday', shortEn: 'Fri', nameHi: 'शुक्रवार', shortHi: 'शुक्र'),
    TimetableDayInfo(dayOfWeek: 6, nameEn: 'Saturday', shortEn: 'Sat', nameHi: 'शनिवार', shortHi: 'शनि'),
  ];

  static const List<TimetablePeriodInfo> periods = [
    TimetablePeriodInfo(periodNumber: 1, timeRange: '08:30 – 09:15', startMinutes: 8 * 60 + 30, endMinutes: 9 * 60 + 15),
    TimetablePeriodInfo(
      periodNumber: 2,
      timeRange: '09:15 – 10:00',
      startMinutes: 9 * 60 + 15,
      endMinutes: 10 * 60,
      breakAfterTime: '10:00 – 10:15',
      breakAfterEn: 'Short Break',
      breakAfterHi: 'लघु अवकाश',
    ),
    TimetablePeriodInfo(periodNumber: 3, timeRange: '10:15 – 11:00', startMinutes: 10 * 60 + 15, endMinutes: 11 * 60),
    TimetablePeriodInfo(
      periodNumber: 4,
      timeRange: '11:00 – 11:45',
      startMinutes: 11 * 60,
      endMinutes: 11 * 60 + 45,
      breakAfterTime: '11:45 – 12:30',
      breakAfterEn: 'Lunch Break',
      breakAfterHi: 'मध्याह्न अवकाश',
      isLunchBreak: true,
    ),
    TimetablePeriodInfo(periodNumber: 5, timeRange: '12:30 – 01:15', startMinutes: 12 * 60 + 30, endMinutes: 13 * 60 + 15),
    TimetablePeriodInfo(periodNumber: 6, timeRange: '01:15 – 02:00', startMinutes: 13 * 60 + 15, endMinutes: 14 * 60),
    TimetablePeriodInfo(periodNumber: 7, timeRange: '02:00 – 02:45', startMinutes: 14 * 60, endMinutes: 14 * 60 + 45),
    TimetablePeriodInfo(periodNumber: 8, timeRange: '02:45 – 03:30', startMinutes: 14 * 60 + 45, endMinutes: 15 * 60 + 30),
  ];

  static const List<SubjectColorStyle> _palette = [
    SubjectColorStyle(background: Color(0xFFEEF2FF), accent: Color(0xFF4338CA)), // Indigo
    SubjectColorStyle(background: Color(0xFFECFDF5), accent: Color(0xFF047857)), // Emerald
    SubjectColorStyle(background: Color(0xFFE0F2FE), accent: Color(0xFF0369A1)), // Sky
    SubjectColorStyle(background: Color(0xFFF3E8FF), accent: Color(0xFF7E22CE)), // Purple
    SubjectColorStyle(background: Color(0xFFFCE7F3), accent: Color(0xFFBE185D)), // Rose
    SubjectColorStyle(background: Color(0xFFFEF3C7), accent: Color(0xFFB45309)), // Amber
    SubjectColorStyle(background: Color(0xFFFFEDD5), accent: Color(0xFFC2410C)), // Orange
    SubjectColorStyle(background: Color(0xFFF1F5F9), accent: Color(0xFF334155)), // Slate
  ];

  static const List<SubjectColorStyle> _darkPalette = [
    SubjectColorStyle(background: Color(0xFF1E2246), accent: Color(0xFF818CF8)), // Indigo
    SubjectColorStyle(background: Color(0xFF132E29), accent: Color(0xFF34D399)), // Emerald
    SubjectColorStyle(background: Color(0xFF13293D), accent: Color(0xFF38BDF8)), // Sky
    SubjectColorStyle(background: Color(0xFF2B1D42), accent: Color(0xFFC084FC)), // Purple
    SubjectColorStyle(background: Color(0xFF36192C), accent: Color(0xFFFB7185)), // Rose
    SubjectColorStyle(background: Color(0xFF332714), accent: Color(0xFFFBBF24)), // Amber
    SubjectColorStyle(background: Color(0xFF362115), accent: Color(0xFFFB923C)), // Orange
    SubjectColorStyle(background: Color(0xFF1E293B), accent: Color(0xFF94A3B8)), // Slate
  ];

  static SubjectColorStyle subjectColor(String key, {bool isDark = false}) {
    final palette = isDark ? _darkPalette : _palette;
    if (key.isEmpty) return palette.first;
    var hash = 0;
    for (final unit in key.codeUnits) {
      hash = (hash * 31 + unit) & 0x7fffffff;
    }
    return palette[hash % palette.length];
  }
}

class BreakDividerBand extends StatelessWidget {
  final TimetablePeriodInfo period;
  final bool isHindi;

  const BreakDividerBand({
    super.key,
    required this.period,
    required this.isHindi,
  });

  @override
  Widget build(BuildContext context) {
    final label = isHindi ? (period.breakAfterHi ?? '') : (period.breakAfterEn ?? '');
    return Container(
      margin: const EdgeInsets.symmetric(vertical: AppSpacing.xs),
      padding: const EdgeInsets.symmetric(horizontal: AppSpacing.md, vertical: AppSpacing.sm),
      decoration: BoxDecoration(
        color: context.dividerColor,
        borderRadius: BorderRadius.circular(AppRadius.sm),
        border: Border.all(color: context.borderColor),
      ),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          Icon(
            period.isLunchBreak ? Icons.restaurant_outlined : Icons.coffee_outlined,
            size: 15,
            color: context.textSecondaryColor,
          ),
          const SizedBox(width: AppSpacing.sm),
          Flexible(
            child: Text(
              '${period.breakAfterTime} • $label',
              style: AppTypography.bodySmall.copyWith(
                color: context.textSecondaryColor,
                fontWeight: FontWeight.w600,
              ),
              overflow: TextOverflow.ellipsis,
            ),
          ),
        ],
      ),
    );
  }
}
