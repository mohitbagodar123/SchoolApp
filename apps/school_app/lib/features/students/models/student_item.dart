class GuardianItem {
  final String guardianId;
  final String fullName;
  final String mobile;
  final String relationship;
  final bool isPrimaryContact;
  final bool canPickUp;

  const GuardianItem({
    required this.guardianId,
    required this.fullName,
    required this.mobile,
    required this.relationship,
    this.isPrimaryContact = true,
    this.canPickUp = true,
  });

  factory GuardianItem.fromJson(Map<String, dynamic> json) {
    return GuardianItem(
      guardianId: (json['guardianId'] ?? json['id'] ?? '').toString(),
      fullName: (json['fullName'] ?? '').toString(),
      mobile: (json['mobile'] ?? '').toString(),
      relationship: (json['relationship'] ?? 'Guardian').toString(),
      isPrimaryContact: json['isPrimaryContact'] as bool? ?? true,
      canPickUp: json['canPickUp'] as bool? ?? true,
    );
  }
}

class StudentDirectoryItem {
  final String id;
  final String admissionNumber;
  final String? rollNumber;
  final String firstName;
  final String lastName;
  final String fullName;
  final String? classRoomId;
  final String? sectionId;
  final String? photoUrl;
  final bool isActive;

  const StudentDirectoryItem({
    required this.id,
    required this.admissionNumber,
    this.rollNumber,
    required this.firstName,
    required this.lastName,
    required this.fullName,
    this.classRoomId,
    this.sectionId,
    this.photoUrl,
    this.isActive = true,
  });

  factory StudentDirectoryItem.fromJson(Map<String, dynamic> json) {
    return StudentDirectoryItem(
      id: (json['id'] ?? '').toString(),
      admissionNumber: (json['admissionNumber'] ?? '').toString(),
      rollNumber: json['rollNumber']?.toString(),
      firstName: (json['firstName'] ?? '').toString(),
      lastName: (json['lastName'] ?? '').toString(),
      fullName: (json['fullName'] ?? '${json['firstName'] ?? ''} ${json['lastName'] ?? ''}').toString().trim(),
      classRoomId: (json['classRoomId'] ?? json['currentClassRoomId'])?.toString(),
      sectionId: (json['sectionId'] ?? json['currentSectionId'])?.toString(),
      photoUrl: json['photoUrl']?.toString(),
      isActive: json['isActive'] as bool? ?? true,
    );
  }
}

class StudentDetail {
  final String id;
  final String admissionNumber;
  final String? rollNumber;
  final String firstName;
  final String lastName;
  final String fullName;
  final String? dateOfBirth;
  final String? gender;
  final String? classRoomId;
  final String? sectionId;
  final String? photoUrl;
  final String? address;
  final String? previousSchool;
  final bool isActive;
  final List<GuardianItem> guardians;

  const StudentDetail({
    required this.id,
    required this.admissionNumber,
    this.rollNumber,
    required this.firstName,
    required this.lastName,
    required this.fullName,
    this.dateOfBirth,
    this.gender,
    this.classRoomId,
    this.sectionId,
    this.photoUrl,
    this.address,
    this.previousSchool,
    this.isActive = true,
    this.guardians = const [],
  });

  factory StudentDetail.fromJson(Map<String, dynamic> json) {
    final rawGuardians = (json['guardians'] as List<dynamic>? ?? [])
        .whereType<Map<String, dynamic>>()
        .map((g) => GuardianItem.fromJson(g))
        .toList();

    return StudentDetail(
      id: (json['id'] ?? '').toString(),
      admissionNumber: (json['admissionNumber'] ?? '').toString(),
      rollNumber: json['rollNumber']?.toString(),
      firstName: (json['firstName'] ?? '').toString(),
      lastName: (json['lastName'] ?? '').toString(),
      fullName: (json['fullName'] ?? '${json['firstName'] ?? ''} ${json['lastName'] ?? ''}').toString().trim(),
      dateOfBirth: json['dateOfBirth']?.toString(),
      gender: json['gender']?.toString(),
      classRoomId: (json['classRoomId'] ?? json['currentClassRoomId'])?.toString(),
      sectionId: (json['sectionId'] ?? json['currentSectionId'])?.toString(),
      photoUrl: json['photoUrl']?.toString(),
      address: json['address']?.toString(),
      previousSchool: json['previousSchool']?.toString(),
      isActive: json['isActive'] as bool? ?? true,
      guardians: rawGuardians,
    );
  }
}
