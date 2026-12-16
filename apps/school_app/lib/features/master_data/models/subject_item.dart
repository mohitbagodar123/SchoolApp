class SubjectItem {
  final String id;
  final String name;
  final String code;
  final bool isElective;
  final int displayOrder;

  const SubjectItem({
    required this.id,
    required this.name,
    this.code = '',
    this.isElective = false,
    this.displayOrder = 0,
  });

  factory SubjectItem.fromJson(Map<String, dynamic> json) {
    return SubjectItem(
      id: (json['id'] ?? '').toString(),
      name: (json['name'] ?? '').toString(),
      code: (json['code'] ?? '').toString(),
      isElective: json['isElective'] as bool? ?? false,
      displayOrder: (json['displayOrder'] is num) ? (json['displayOrder'] as num).toInt() : 0,
    );
  }

  Map<String, dynamic> toJson() => {
    'id': id,
    'name': name,
    'code': code,
    'isElective': isElective,
    'displayOrder': displayOrder,
  };
}

Future<List<SubjectItem>> fetchClassSubjectsOrFallback(
  dynamic client,
  String classRoomId,
  List<SubjectItem> fallback,
) async {
  try {
    final raw = await client.getClassSubjects(classRoomId) as List<dynamic>;
    final mapped = raw
        .whereType<Map<String, dynamic>>()
        .map((j) => SubjectItem(
              id: (j['subjectId'] ?? j['id'] ?? '').toString(),
              name: (j['subjectName'] ?? j['name'] ?? '').toString(),
              code: (j['subjectCode'] ?? j['code'] ?? '').toString(),
              isElective: j['isElective'] as bool? ?? false,
              displayOrder: (j['displayOrder'] is num) ? (j['displayOrder'] as num).toInt() : 0,
            ))
        .toList();
    return mapped.isNotEmpty ? mapped : fallback;
  } catch (_) {
    return fallback;
  }
}
