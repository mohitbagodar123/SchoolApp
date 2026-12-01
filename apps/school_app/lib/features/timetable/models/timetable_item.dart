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
