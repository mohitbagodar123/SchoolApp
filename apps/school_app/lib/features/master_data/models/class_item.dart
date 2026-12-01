class SectionItem {
  final String id;
  final String classRoomId;
  final String name;
  final String roomNumber;
  final int capacity;
  final String mediumOfInstruction;

  const SectionItem({
    required this.id,
    required this.classRoomId,
    required this.name,
    this.roomNumber = '',
    this.capacity = 40,
    this.mediumOfInstruction = 'English',
  });

  factory SectionItem.fromJson(Map<String, dynamic> json) {
    return SectionItem(
      id: (json['id'] ?? '').toString(),
      classRoomId: (json['classRoomId'] ?? json['classId'] ?? '').toString(),
      name: (json['name'] ?? '').toString(),
      roomNumber: (json['roomNumber'] ?? '').toString(),
      capacity: (json['capacity'] is num) ? (json['capacity'] as num).toInt() : 40,
      mediumOfInstruction: (json['mediumOfInstruction'] ?? 'English').toString(),
    );
  }

  Map<String, dynamic> toJson() => {
    'id': id,
    'classRoomId': classRoomId,
    'name': name,
    'roomNumber': roomNumber,
    'capacity': capacity,
    'mediumOfInstruction': mediumOfInstruction,
  };
}

class ClassRoomItem {
  final String id;
  final String name;
  final String code;
  final int displayOrder;
  final List<SectionItem> sections;

  const ClassRoomItem({
    required this.id,
    required this.name,
    this.code = '',
    this.displayOrder = 0,
    this.sections = const [],
  });

  factory ClassRoomItem.fromJson(Map<String, dynamic> json) {
    final rawSections = json['sections'] as List<dynamic>? ?? [];
    return ClassRoomItem(
      id: (json['id'] ?? '').toString(),
      name: (json['name'] ?? '').toString(),
      code: (json['code'] ?? '').toString(),
      displayOrder: (json['displayOrder'] is num) ? (json['displayOrder'] as num).toInt() : 0,
      sections: rawSections
          .whereType<Map<String, dynamic>>()
          .map((s) => SectionItem.fromJson(s))
          .toList(),
    );
  }

  int get totalCapacity => sections.fold(0, (sum, sec) => sum + sec.capacity);
}
