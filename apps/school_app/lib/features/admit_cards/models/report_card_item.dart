class ReportCardSubjectScoreItem {
  final String subjectName;
  final String subjectCode;
  final double maxMarks;
  final double passingMarks;
  final double? marksObtained;
  final bool isAbsent;
  final bool isExempt;
  final String gradeLabel;
  final double? gradePoint;
  final String? remarks;
  final bool isProvisional;
  final bool isPending;

  const ReportCardSubjectScoreItem({
    required this.subjectName,
    required this.subjectCode,
    required this.maxMarks,
    required this.passingMarks,
    this.marksObtained,
    this.isAbsent = false,
    this.isExempt = false,
    required this.gradeLabel,
    this.gradePoint,
    this.remarks,
    this.isProvisional = false,
    this.isPending = false,
  });

  factory ReportCardSubjectScoreItem.fromJson(Map<String, dynamic> json) {
    return ReportCardSubjectScoreItem(
      subjectName: json['subjectName']?.toString() ?? 'Subject',
      subjectCode: json['subjectCode']?.toString() ?? '',
      maxMarks: (json['maxMarks'] as num?)?.toDouble() ?? 100.0,
      passingMarks: (json['passingMarks'] as num?)?.toDouble() ?? 33.0,
      marksObtained: (json['marksObtained'] as num?)?.toDouble(),
      isAbsent: json['isAbsent'] == true,
      isExempt: json['isExempt'] == true,
      gradeLabel: json['gradeLabel']?.toString() ?? '-',
      gradePoint: (json['gradePoint'] as num?)?.toDouble(),
      remarks: json['remarks']?.toString(),
      isProvisional: json['isProvisional'] == true,
      isPending: json['isPending'] == true,
    );
  }
}

class StudentReportCardItem {
  final String id;
  final String studentId;
  final String studentName;
  final String admissionNumber;
  final String rollNumber;
  final String className;
  final String sectionName;
  final String schoolName;
  final String? schoolBoard;
  final String academicYearName;
  final String examName;
  final int version;
  final List<ReportCardSubjectScoreItem> subjects;
  final double totalMarksObtained;
  final double maxPossibleMarks;
  final double percentage;
  final String overallGrade;
  final int? rank;
  final int attendanceDaysTotal;
  final int attendanceDaysPresent;
  final double attendancePercentage;
  final String? teacherRemarks;
  final String? principalRemarks;
  final bool isProvisional;

  const StudentReportCardItem({
    required this.id,
    required this.studentId,
    required this.studentName,
    required this.admissionNumber,
    required this.rollNumber,
    required this.className,
    required this.sectionName,
    required this.schoolName,
    this.schoolBoard,
    required this.academicYearName,
    required this.examName,
    this.version = 1,
    required this.subjects,
    required this.totalMarksObtained,
    required this.maxPossibleMarks,
    required this.percentage,
    required this.overallGrade,
    this.rank,
    this.attendanceDaysTotal = 0,
    this.attendanceDaysPresent = 0,
    this.attendancePercentage = 100.0,
    this.teacherRemarks,
    this.principalRemarks,
    this.isProvisional = false,
  });

  factory StudentReportCardItem.fromJson(Map<String, dynamic> json) {
    final rawSubjects = json['subjects'] as List<dynamic>? ?? const [];
    return StudentReportCardItem(
      id: json['id']?.toString() ?? '',
      studentId: json['studentId']?.toString() ?? '',
      studentName: json['studentName']?.toString() ?? '',
      admissionNumber: json['admissionNumber']?.toString() ?? '',
      rollNumber: json['rollNumber']?.toString() ?? 'N/A',
      className: json['className']?.toString() ?? 'Class',
      sectionName: json['sectionName']?.toString() ?? 'Section',
      schoolName: json['schoolName']?.toString() ?? 'Vidyalaya School',
      schoolBoard: json['schoolBoard']?.toString(),
      academicYearName: json['academicYearName']?.toString() ?? '2026-2027',
      examName: json['examName']?.toString() ?? 'Examination',
      version: (json['version'] as num?)?.toInt() ?? 1,
      subjects: rawSubjects
          .whereType<Map<String, dynamic>>()
          .map(ReportCardSubjectScoreItem.fromJson)
          .toList(),
      totalMarksObtained: (json['totalMarksObtained'] as num?)?.toDouble() ?? 0.0,
      maxPossibleMarks: (json['maxPossibleMarks'] as num?)?.toDouble() ?? 0.0,
      percentage: (json['percentage'] as num?)?.toDouble() ?? 0.0,
      overallGrade: json['overallGrade']?.toString() ?? '-',
      rank: (json['rank'] as num?)?.toInt(),
      attendanceDaysTotal: (json['attendanceDaysTotal'] as num?)?.toInt() ?? 0,
      attendanceDaysPresent: (json['attendanceDaysPresent'] as num?)?.toInt() ?? 0,
      attendancePercentage: (json['attendancePercentage'] as num?)?.toDouble() ?? 100.0,
      teacherRemarks: json['teacherRemarks']?.toString(),
      principalRemarks: json['principalRemarks']?.toString(),
      isProvisional: json['isProvisional'] == true,
    );
  }
}
