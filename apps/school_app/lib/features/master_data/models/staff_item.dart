class TeachingAllocation {
  final String id;
  final String staffId;
  final String sectionId;
  final String? subjectId;
  final bool isClassTeacher;

  const TeachingAllocation({
    required this.id,
    required this.staffId,
    required this.sectionId,
    this.subjectId,
    this.isClassTeacher = false,
  });

  factory TeachingAllocation.fromJson(Map<String, dynamic> json) {
    return TeachingAllocation(
      id: (json['id'] ?? '').toString(),
      staffId: (json['staffId'] ?? '').toString(),
      sectionId: (json['sectionId'] ?? '').toString(),
      subjectId: json['subjectId']?.toString(),
      isClassTeacher: json['isClassTeacher'] as bool? ?? false,
    );
  }
}

class StaffItem {
  final String id;
  final String employeeCode;
  final String firstName;
  final String lastName;
  final String fullName;
  final String email;
  final String mobile;
  final String role;
  final String? designation;
  final String? photoUrl;
  final List<TeachingAllocation> teachingAssignments;

  const StaffItem({
    required this.id,
    required this.employeeCode,
    required this.firstName,
    required this.lastName,
    required this.fullName,
    required this.email,
    required this.mobile,
    required this.role,
    this.designation,
    this.photoUrl,
    this.teachingAssignments = const [],
  });

  factory StaffItem.fromJson(Map<String, dynamic> json) {
    final assignmentsList = (json['teachingAssignments'] as List<dynamic>? ?? [])
        .map((a) => TeachingAllocation.fromJson(Map<String, dynamic>.from(a as Map)))
        .toList();

    return StaffItem(
      id: (json['id'] ?? '').toString(),
      employeeCode: (json['employeeCode'] ?? '').toString(),
      firstName: (json['firstName'] ?? '').toString(),
      lastName: (json['lastName'] ?? '').toString(),
      fullName: (json['fullName'] ?? '').toString(),
      email: (json['email'] ?? '').toString(),
      mobile: (json['mobile'] ?? '').toString(),
      role: (json['role'] ?? 'Teacher').toString(),
      designation: json['designation']?.toString(),
      photoUrl: json['photoUrl']?.toString(),
      teachingAssignments: assignmentsList,
    );
  }
}
