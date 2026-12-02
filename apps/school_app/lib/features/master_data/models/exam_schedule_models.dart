import 'package:flutter/material.dart';

class ExamTimeslotPreset {
  final String id;
  final String startTime;
  final String endTime;

  const ExamTimeslotPreset({
    required this.id,
    required this.startTime,
    required this.endTime,
  });

  String get displayLabel => '$startTime - $endTime';

  static const morning = ExamTimeslotPreset(
    id: 'morning',
    startTime: '09:00 AM',
    endTime: '12:00 PM',
  );

  static const midDay = ExamTimeslotPreset(
    id: 'mid_day',
    startTime: '10:00 AM',
    endTime: '01:00 PM',
  );

  static const afternoon = ExamTimeslotPreset(
    id: 'afternoon',
    startTime: '01:30 PM',
    endTime: '04:30 PM',
  );

  static const List<ExamTimeslotPreset> defaults = [
    morning,
    midDay,
    afternoon,
  ];

  static ExamTimeslotPreset? match(String? start, String? end) {
    final s = (start ?? '').trim().toUpperCase();
    final e = (end ?? '').trim().toUpperCase();
    for (final preset in defaults) {
      if (preset.startTime.toUpperCase() == s && preset.endTime.toUpperCase() == e) {
        return preset;
      }
    }
    return null;
  }
}

class ExamSubjectEntry {
  final String id;
  final String examId;
  final String subjectId;
  final String subjectName;
  final String subjectCode;
  final String classRoomId;
  final double maxMarks;
  final double passingMarks;
  final double weightage;
  final int displayOrder;
  final String? examDate;
  final String? startTime;
  final String? endTime;
  final String? roomNumber;

  const ExamSubjectEntry({
    required this.id,
    required this.examId,
    required this.subjectId,
    required this.subjectName,
    required this.subjectCode,
    required this.classRoomId,
    required this.maxMarks,
    required this.passingMarks,
    required this.weightage,
    required this.displayOrder,
    this.examDate,
    this.startTime,
    this.endTime,
    this.roomNumber,
  });

  factory ExamSubjectEntry.fromJson(Map<String, dynamic> json) {
    return ExamSubjectEntry(
      id: json['id']?.toString() ?? '',
      examId: json['examId']?.toString() ?? '',
      subjectId: json['subjectId']?.toString() ?? '',
      subjectName: json['subjectName']?.toString() ?? 'Subject',
      subjectCode: json['subjectCode']?.toString() ?? 'SUB',
      classRoomId: json['classRoomId']?.toString() ?? '',
      maxMarks: (json['maxMarks'] as num?)?.toDouble() ?? 100,
      passingMarks: (json['passingMarks'] as num?)?.toDouble() ?? 33,
      weightage: (json['weightage'] as num?)?.toDouble() ?? 100,
      displayOrder: (json['displayOrder'] as num?)?.toInt() ?? 0,
      examDate: _cleanNullable(json['examDate']),
      startTime: _cleanNullable(json['startTime']),
      endTime: _cleanNullable(json['endTime']),
      roomNumber: _cleanNullable(json['roomNumber']),
    );
  }

  String get timeslotLabel {
    if (startTime != null && endTime != null) return '$startTime – $endTime';
    if (startTime != null) return startTime!;
    return 'TBD';
  }

  String get marksLabel => '${_fmtNum(passingMarks)}/${_fmtNum(maxMarks)}';

  static String? _cleanNullable(dynamic value) {
    final text = value?.toString().trim() ?? '';
    return text.isEmpty ? null : text;
  }

  static String _fmtNum(double v) => v == v.roundToDouble() ? v.toInt().toString() : v.toStringAsFixed(1);
}

class ExamItem {
  final String id;
  final String academicYearId;
  final String name;
  final String code;
  final String startDate;
  final String endDate;
  final String status;
  final List<ExamSubjectEntry> subjects;

  const ExamItem({
    required this.id,
    required this.academicYearId,
    required this.name,
    required this.code,
    required this.startDate,
    required this.endDate,
    required this.status,
    required this.subjects,
  });

  factory ExamItem.fromJson(Map<String, dynamic> json) {
    final rawSubjects = (json['subjects'] as List<dynamic>? ?? [])
        .whereType<Map>()
        .map((s) => ExamSubjectEntry.fromJson(Map<String, dynamic>.from(s)))
        .toList();
    rawSubjects.sort(compareExamEntries);

    return ExamItem(
      id: json['id']?.toString() ?? '',
      academicYearId: json['academicYearId']?.toString() ?? '',
      name: json['name']?.toString() ?? 'Exam',
      code: json['code']?.toString() ?? '',
      startDate: json['startDate']?.toString() ?? '',
      endDate: json['endDate']?.toString() ?? '',
      status: json['status']?.toString() ?? 'Draft',
      subjects: rawSubjects,
    );
  }

  /// Generates chronological ISO dates (`YYYY-MM-DD`) covering `[startDate..endDate]`
  /// plus any scheduled dates outside that range.
  List<String> get scheduleDates {
    final dates = <String>{};
    final start = DateTime.tryParse(startDate);
    final end = DateTime.tryParse(endDate);
    if (start != null && end != null && !end.isBefore(start)) {
      final totalDays = end.difference(start).inDays.clamp(0, 60);
      for (var i = 0; i <= totalDays; i++) {
        dates.add(formatIsoDate(start.add(Duration(days: i))));
      }
    }
    for (final s in subjects) {
      if (s.examDate != null) {
        dates.add(s.examDate!);
      }
    }
    final sorted = dates.toList()..sort();
    return sorted;
  }

  bool get hasUnscheduledEntries => subjects.any((s) => s.examDate == null);

  int countForClass(String classRoomId) => subjects.where((s) => s.classRoomId == classRoomId).length;

  List<ExamSubjectEntry> entriesForCell(String? isoDate, String classRoomId) {
    return subjects
        .where((s) => s.classRoomId == classRoomId && s.examDate == isoDate)
        .toList();
  }

  List<ExamSubjectEntry> entriesForClass(String classRoomId) {
    return subjects.where((s) => s.classRoomId == classRoomId).toList();
  }
}

int compareExamEntries(ExamSubjectEntry a, ExamSubjectEntry b) {
  final dateA = a.examDate ?? '9999-99-99';
  final dateB = b.examDate ?? '9999-99-99';
  final dateCmp = dateA.compareTo(dateB);
  if (dateCmp != 0) return dateCmp;

  final minA = parseTimeOfDayMinutes(a.startTime) ?? 9999;
  final minB = parseTimeOfDayMinutes(b.startTime) ?? 9999;
  final timeCmp = minA.compareTo(minB);
  if (timeCmp != 0) return timeCmp;

  return a.displayOrder.compareTo(b.displayOrder);
}

String formatIsoDate(DateTime dt) {
  final y = dt.year.toString().padLeft(4, '0');
  final m = dt.month.toString().padLeft(2, '0');
  final d = dt.day.toString().padLeft(2, '0');
  return '$y-$m-$d';
}

String formatHumanDate(String? isoDate) {
  if (isoDate == null || isoDate.isEmpty) return 'Unscheduled';
  final dt = DateTime.tryParse(isoDate);
  if (dt == null) return isoDate;
  const weekdays = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
  const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
  return '${weekdays[dt.weekday - 1]}, ${dt.day} ${months[dt.month - 1]}';
}

int? parseTimeOfDayMinutes(String? raw) {
  if (raw == null) return null;
  final trimmed = raw.trim().toUpperCase();
  if (trimmed.isEmpty) return null;

  final match = RegExp(r'^(\d{1,2}):(\d{2})(?:\s*(AM|PM))?$').firstMatch(trimmed);
  if (match == null) return null;

  var hour = int.tryParse(match.group(1)!) ?? 0;
  final minute = int.tryParse(match.group(2)!) ?? 0;
  final meridiem = match.group(3);

  if (meridiem == 'AM') {
    if (hour == 12) hour = 0;
  } else if (meridiem == 'PM') {
    if (hour < 12) hour += 12;
  }
  return hour * 60 + minute;
}

TimeOfDay? parseTimeOfDay(String? raw) {
  final mins = parseTimeOfDayMinutes(raw);
  if (mins == null) return null;
  return TimeOfDay(hour: (mins ~/ 60) % 24, minute: mins % 60);
}

String formatTimeOfDay12h(TimeOfDay t) {
  final hour12 = t.hourOfPeriod == 0 ? 12 : t.hourOfPeriod;
  final mm = t.minute.toString().padLeft(2, '0');
  final hh = hour12.toString().padLeft(2, '0');
  final suffix = t.period == DayPeriod.am ? 'AM' : 'PM';
  return '$hh:$mm $suffix';
}

bool doTimeslotsOverlap(String? startA, String? endA, String? startB, String? endB) {
  final sA = parseTimeOfDayMinutes(startA);
  final sB = parseTimeOfDayMinutes(startB);
  if (sA == null || sB == null) {
    return (startA ?? '').trim().toUpperCase() == (startB ?? '').trim().toUpperCase() &&
        (startA ?? '').trim().isNotEmpty;
  }
  final eA = parseTimeOfDayMinutes(endA) ?? (sA + 60);
  final eB = parseTimeOfDayMinutes(endB) ?? (sB + 60);
  return sA < eB && sB < eA;
}

class ExamScheduleClashCheck {
  final bool hasClassClash;
  final bool hasRoomClash;

  const ExamScheduleClashCheck({
    required this.hasClassClash,
    required this.hasRoomClash,
  });

  bool get hasAny => hasClassClash || hasRoomClash;
}

ExamScheduleClashCheck checkScheduleClashes({
  required List<ExamSubjectEntry> existingEntries,
  required String? editingEntryId,
  required String classRoomId,
  required String examDate,
  required String startTime,
  required String endTime,
  required String roomNumber,
}) {
  var classClash = false;
  var roomClash = false;
  final normalizedRoom = roomNumber.trim().toLowerCase();

  for (final entry in existingEntries) {
    if (editingEntryId != null && entry.id == editingEntryId) continue;
    if (entry.examDate != examDate) continue;
    if (!doTimeslotsOverlap(startTime, endTime, entry.startTime, entry.endTime)) continue;

    if (entry.classRoomId == classRoomId) {
      classClash = true;
    }
    if (normalizedRoom.isNotEmpty &&
        (entry.roomNumber ?? '').trim().toLowerCase() == normalizedRoom) {
      roomClash = true;
    }
  }

  return ExamScheduleClashCheck(hasClassClash: classClash, hasRoomClash: roomClash);
}
