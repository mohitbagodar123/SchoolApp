class ExamScheduleItem {
  final String subjectName;
  final String subjectCode;
  final String date;
  final String dayOfWeek;
  final String timeSlot;
  final String roomOrHall;
  final double maxMarks;

  const ExamScheduleItem({
    required this.subjectName,
    required this.subjectCode,
    required this.date,
    required this.dayOfWeek,
    required this.timeSlot,
    required this.roomOrHall,
    required this.maxMarks,
  });

  factory ExamScheduleItem.fromJson(Map<String, dynamic> json) {
    return ExamScheduleItem(
      subjectName: json['subjectName'] as String? ?? 'Subject',
      subjectCode: json['subjectCode'] as String? ?? '',
      date: json['date'] as String? ?? '',
      dayOfWeek: json['day'] as String? ?? json['dayOfWeek'] as String? ?? '',
      timeSlot: json['time'] as String? ?? json['timeSlot'] as String? ?? '',
      roomOrHall: json['roomNumber'] as String? ?? json['roomOrHall'] as String? ?? '',
      maxMarks: (json['maxMarks'] as num?)?.toDouble() ?? 100.0,
    );
  }
}

class StudentAdmitCardItem {
  final String studentId;
  final String fullName;
  final String rollNumber;
  final String admissionNumber;
  final String className;
  final String sectionName;
  final String examTitle;
  final String academicYear;
  final String schoolName;
  final String schoolAffiliation;
  final String centerCode;
  final String? guardianName;
  final String? photoUrl;
  final List<ExamScheduleItem> schedule;
  final List<String> instructions;

  const StudentAdmitCardItem({
    required this.studentId,
    required this.fullName,
    required this.rollNumber,
    required this.admissionNumber,
    required this.className,
    required this.sectionName,
    required this.examTitle,
    required this.academicYear,
    required this.schoolName,
    required this.schoolAffiliation,
    required this.centerCode,
    this.guardianName,
    this.photoUrl,
    required this.schedule,
    required this.instructions,
  });

  factory StudentAdmitCardItem.fromJson(Map<String, dynamic> json) {
    final rawClassSection = json['classSection'] as String? ?? '';
    final parts = rawClassSection.split('-');

    return StudentAdmitCardItem(
      studentId: json['studentId'] as String? ?? '',
      fullName: json['studentName'] as String? ?? json['fullName'] as String? ?? '',
      rollNumber: json['rollNumber'] as String? ?? '',
      admissionNumber: json['admissionNumber'] as String? ?? '',
      className: json['className'] as String? ?? (parts.isNotEmpty ? parts.first.trim() : ''),
      sectionName: json['sectionName'] as String? ?? (parts.length > 1 ? parts.last.trim() : ''),
      examTitle: json['examTitle'] as String? ?? '',
      academicYear: json['academicSession'] as String? ?? json['academicYear'] as String? ?? '',
      schoolName: json['schoolName'] as String? ?? 'Delhi Public School',
      schoolAffiliation: json['schoolBoard'] as String? ?? json['schoolAffiliation'] as String? ?? 'Affiliated to CBSE, New Delhi',
      centerCode: json['schoolCode'] as String? ?? json['centerCode'] as String? ?? 'DPS001',
      guardianName: json['fatherOrGuardianName'] as String? ?? json['guardianName'] as String?,
      photoUrl: json['photoUrl'] as String?,
      schedule: ((json['examSchedule'] ?? json['schedule']) as List<dynamic>?)
              ?.map((e) => ExamScheduleItem.fromJson(e as Map<String, dynamic>))
              .toList() ??
          [],
      instructions: (json['instructions'] as List<dynamic>?)
              ?.map((e) => e.toString())
              .toList() ??
          [],
    );
  }
}

class StudentIdCardItem {
  final String studentId;
  final String fullName;
  final String admissionNumber;
  final String rollNumber;
  final String classSection;
  final String dateOfBirth;
  final String bloodGroup;
  final String emergencyContact;
  final String address;
  final String schoolName;
  final String schoolPhone;
  final String validUntil;
  final String? photoUrl;

  const StudentIdCardItem({
    required this.studentId,
    required this.fullName,
    required this.admissionNumber,
    required this.rollNumber,
    required this.classSection,
    required this.dateOfBirth,
    required this.bloodGroup,
    required this.emergencyContact,
    required this.address,
    required this.schoolName,
    required this.schoolPhone,
    required this.validUntil,
    this.photoUrl,
  });

  factory StudentIdCardItem.fromJson(Map<String, dynamic> json) {
    return StudentIdCardItem(
      studentId: json['studentId'] as String? ?? '',
      fullName: json['studentName'] as String? ?? json['fullName'] as String? ?? '',
      admissionNumber: json['admissionNumber'] as String? ?? '',
      rollNumber: json['rollNumber'] as String? ?? '',
      classSection: json['classSection'] as String? ?? '',
      dateOfBirth: json['dateOfBirth'] as String? ?? '',
      bloodGroup: json['bloodGroup'] as String? ?? '',
      emergencyContact: json['emergencyContact'] as String? ?? '',
      address: json['address'] as String? ?? '',
      schoolName: json['schoolName'] as String? ?? 'Delhi Public School',
      schoolPhone: json['schoolContact'] as String? ?? json['schoolPhone'] as String? ?? '+91 98765 40001',
      validUntil: json['validUntil'] as String? ?? '31/03/2027',
      photoUrl: json['photoUrl'] as String?,
    );
  }
}
