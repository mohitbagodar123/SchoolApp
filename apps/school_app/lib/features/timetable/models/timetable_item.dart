import '../presentation/widgets/timetable_style.dart';

class TimetablePeriodConfigItem {
  final int periodNumber;
  final String label;
  final String startTime;
  final String endTime;
  final String? breakAfterLabel;
  final String? breakAfterStartTime;
  final String? breakAfterEndTime;
  final bool isLunchBreak;

  const TimetablePeriodConfigItem({
    required this.periodNumber,
    required this.label,
    required this.startTime,
    required this.endTime,
    this.breakAfterLabel,
    this.breakAfterStartTime,
    this.breakAfterEndTime,
    this.isLunchBreak = false,
  });

  factory TimetablePeriodConfigItem.fromJson(Map<String, dynamic> json) {
    return TimetablePeriodConfigItem(
      periodNumber: (json['periodNumber'] as num?)?.toInt() ?? 1,
      label: (json['label'] ?? 'Period').toString(),
      startTime: (json['startTime'] ?? '08:30').toString(),
      endTime: (json['endTime'] ?? '09:15').toString(),
      breakAfterLabel: json['breakAfterLabel']?.toString(),
      breakAfterStartTime: json['breakAfterStartTime']?.toString(),
      breakAfterEndTime: json['breakAfterEndTime']?.toString(),
      isLunchBreak: json['isLunchBreak'] == true,
    );
  }

  Map<String, dynamic> toJson() => {
        'periodNumber': periodNumber,
        'label': label,
        'startTime': startTime,
        'endTime': endTime,
        'breakAfterLabel': breakAfterLabel,
        'breakAfterStartTime': breakAfterStartTime,
        'breakAfterEndTime': breakAfterEndTime,
        'isLunchBreak': isLunchBreak,
      };

  TimetablePeriodInfo toPeriodInfo() {
    final startMin = TimetableStyle.parseMinutes(startTime, fallback: 8 * 60 + 30);
    final endMin = TimetableStyle.parseMinutes(endTime, fallback: startMin + 45);
    final hasBreak = breakAfterLabel != null && breakAfterLabel!.trim().isNotEmpty;
    final breakRange = (breakAfterStartTime != null && breakAfterEndTime != null)
        ? '$breakAfterStartTime – $breakAfterEndTime'
        : null;
    return TimetablePeriodInfo(
      periodNumber: periodNumber,
      timeRange: '$startTime – $endTime',
      startMinutes: startMin,
      endMinutes: endMin,
      breakAfterTime: hasBreak ? breakRange : null,
      breakAfterEn: hasBreak ? breakAfterLabel : null,
      breakAfterHi: hasBreak ? (isLunchBreak ? 'मध्याह्न अवकाश' : breakAfterLabel) : null,
      isLunchBreak: isLunchBreak,
    );
  }
}

class TimetableScheduleProfileItem {
  final String id;
  final String name;
  final String sessionType;
  final bool isActive;
  final List<int> workingDays;
  final List<TimetablePeriodConfigItem> periods;

  const TimetableScheduleProfileItem({
    required this.id,
    required this.name,
    required this.sessionType,
    required this.isActive,
    required this.workingDays,
    required this.periods,
  });

  factory TimetableScheduleProfileItem.fromJson(Map<String, dynamic> json) {
    final rawDays = (json['workingDays'] as List?) ?? const [1, 2, 3, 4, 5, 6];
    final rawPeriods = (json['periods'] as List?) ?? const [];
    return TimetableScheduleProfileItem(
      id: (json['id'] ?? '').toString(),
      name: (json['name'] ?? 'Regular Session').toString(),
      sessionType: (json['sessionType'] ?? 'Regular').toString(),
      isActive: json['isActive'] == true,
      workingDays: rawDays.whereType<num>().map((e) => e.toInt()).toList(),
      periods: rawPeriods
          .whereType<Map<String, dynamic>>()
          .map(TimetablePeriodConfigItem.fromJson)
          .toList()
        ..sort((a, b) => a.periodNumber.compareTo(b.periodNumber)),
    );
  }

  List<TimetablePeriodInfo> toPeriodInfoList() =>
      periods.isEmpty ? TimetableStyle.periods : periods.map((p) => p.toPeriodInfo()).toList();

  List<TimetableDayInfo> toDayInfoList() => TimetableStyle.daysFor(workingDays);
}

class TimetableSlotItem {
  final String id;
  final String academicYearId;
  final String classRoomId;
  final String sectionId;
  final int dayOfWeek; // 1 = Monday .. 6 = Saturday
  final int periodNumber; // 1 .. 8
  final String startTime;
  final String endTime;
  final String subjectId;
  final String subjectName;
  final String subjectCode;
  final String teacherStaffId;
  final String teacherName;
  final String? roomNumber;

  const TimetableSlotItem({
    required this.id,
    required this.academicYearId,
    required this.classRoomId,
    required this.sectionId,
    required this.dayOfWeek,
    required this.periodNumber,
    required this.startTime,
    required this.endTime,
    required this.subjectId,
    required this.subjectName,
    required this.subjectCode,
    required this.teacherStaffId,
    required this.teacherName,
    this.roomNumber,
  });

  factory TimetableSlotItem.fromJson(Map<String, dynamic> json) {
    int parsedDay = 1;
    final rawDay = json['dayOfWeek'];
    if (rawDay is int) {
      parsedDay = rawDay;
    } else if (rawDay is String) {
      switch (rawDay.toLowerCase()) {
        case 'monday':
          parsedDay = 1;
          break;
        case 'tuesday':
          parsedDay = 2;
          break;
        case 'wednesday':
          parsedDay = 3;
          break;
        case 'thursday':
          parsedDay = 4;
          break;
        case 'friday':
          parsedDay = 5;
          break;
        case 'saturday':
          parsedDay = 6;
          break;
        default:
          parsedDay = 1;
      }
    }

    return TimetableSlotItem(
      id: (json['id'] ?? '').toString(),
      academicYearId: (json['academicYearId'] ?? '').toString(),
      classRoomId: (json['classRoomId'] ?? '').toString(),
      sectionId: (json['sectionId'] ?? '').toString(),
      dayOfWeek: parsedDay,
      periodNumber: (json['periodNumber'] is num) ? (json['periodNumber'] as num).toInt() : 1,
      startTime: (json['startTime'] ?? '08:30').toString(),
      endTime: (json['endTime'] ?? '09:15').toString(),
      subjectId: (json['subjectId'] ?? '').toString(),
      subjectName: (json['subjectName'] ?? 'Subject').toString(),
      subjectCode: (json['subjectCode'] ?? '').toString(),
      teacherStaffId: (json['teacherStaffId'] ?? '').toString(),
      teacherName: (json['teacherName'] ?? 'Teacher').toString(),
      roomNumber: json['roomNumber']?.toString(),
    );
  }

  String get dayName {
    switch (dayOfWeek) {
      case 1:
        return 'Monday';
      case 2:
        return 'Tuesday';
      case 3:
        return 'Wednesday';
      case 4:
        return 'Thursday';
      case 5:
        return 'Friday';
      case 6:
        return 'Saturday';
      default:
        return 'Monday';
    }
  }
}

class TeacherSubstitutionItem {
  final String id;
  final String date;
  final String? timetableSlotId;
  final String sectionId;
  final int periodNumber;
  final String subjectName;
  final String originalTeacherStaffId;
  final String originalTeacherName;
  final String substituteTeacherStaffId;
  final String substituteTeacherName;
  final String reason;
  final String status;
  final DateTime createdAt;

  const TeacherSubstitutionItem({
    required this.id,
    required this.date,
    this.timetableSlotId,
    required this.sectionId,
    required this.periodNumber,
    required this.subjectName,
    required this.originalTeacherStaffId,
    required this.originalTeacherName,
    required this.substituteTeacherStaffId,
    required this.substituteTeacherName,
    required this.reason,
    required this.status,
    required this.createdAt,
  });

  factory TeacherSubstitutionItem.fromJson(Map<String, dynamic> json) {
    DateTime parsedDate = DateTime.now();
    if (json['createdAt'] != null) {
      parsedDate = DateTime.tryParse(json['createdAt'].toString()) ?? DateTime.now();
    }

    return TeacherSubstitutionItem(
      id: (json['id'] ?? '').toString(),
      date: (json['date'] ?? '').toString(),
      timetableSlotId: json['timetableSlotId']?.toString(),
      sectionId: (json['sectionId'] ?? '').toString(),
      periodNumber: (json['periodNumber'] is num) ? (json['periodNumber'] as num).toInt() : 1,
      subjectName: (json['subjectName'] ?? 'Subject').toString(),
      originalTeacherStaffId: (json['originalTeacherStaffId'] ?? '').toString(),
      originalTeacherName: (json['originalTeacherName'] ?? '').toString(),
      substituteTeacherStaffId: (json['substituteTeacherStaffId'] ?? '').toString(),
      substituteTeacherName: (json['substituteTeacherName'] ?? '').toString(),
      reason: (json['reason'] ?? '').toString(),
      status: (json['status'] ?? 'Assigned').toString(),
      createdAt: parsedDate,
    );
  }
}

class AvailableSubstituteItem {
  final String staffId;
  final String employeeCode;
  final String fullName;
  final String designation;
  final String mobile;
  final int totalPeriodsToday;
  final bool isFree;

  const AvailableSubstituteItem({
    required this.staffId,
    required this.employeeCode,
    required this.fullName,
    required this.designation,
    required this.mobile,
    required this.totalPeriodsToday,
    required this.isFree,
  });

  factory AvailableSubstituteItem.fromJson(Map<String, dynamic> json) {
    return AvailableSubstituteItem(
      staffId: (json['staffId'] ?? '').toString(),
      employeeCode: (json['employeeCode'] ?? '').toString(),
      fullName: (json['fullName'] ?? '').toString(),
      designation: (json['designation'] ?? 'Teacher').toString(),
      mobile: (json['mobile'] ?? '').toString(),
      totalPeriodsToday: (json['totalPeriodsToday'] is num) ? (json['totalPeriodsToday'] as num).toInt() : 0,
      isFree: json['isFree'] as bool? ?? false,
    );
  }
}
