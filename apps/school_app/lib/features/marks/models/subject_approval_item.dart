/// Encapsulates a subject's evaluation status, entries, and summary analytics for review.
class SubjectApprovalItem {
  final String examSubjectId;
  final String subjectName;
  final String subjectCode;
  final double maxMarks;
  final double passingMarks;
  String? markSheetId;
  String status; // Draft, Submitted, Approved, Published
  List<Map<String, dynamic>> entries;
  DateTime? submittedAt;

  SubjectApprovalItem({
    required this.examSubjectId,
    required this.subjectName,
    required this.subjectCode,
    required this.maxMarks,
    required this.passingMarks,
    this.markSheetId,
    this.status = 'Draft',
    this.entries = const [],
    this.submittedAt,
  });

  bool get isSubmitted => status.toLowerCase() == 'submitted';
  bool get isApproved => status.toLowerCase() == 'approved';
  bool get isPublished => status.toLowerCase() == 'published';
  bool get isDraft => status.toLowerCase() == 'draft';

  double get averageScore {
    final valid = entries
        .where((e) =>
            e['marksObtained'] != null &&
            e['isAbsent'] != true &&
            e['isExempt'] != true)
        .map((e) => (e['marksObtained'] as num).toDouble())
        .toList();
    if (valid.isEmpty) return 0.0;
    return valid.reduce((a, b) => a + b) / valid.length;
  }

  double get highestScore {
    final valid = entries
        .where((e) =>
            e['marksObtained'] != null &&
            e['isAbsent'] != true &&
            e['isExempt'] != true)
        .map((e) => (e['marksObtained'] as num).toDouble())
        .toList();
    if (valid.isEmpty) return 0.0;
    return valid.reduce((a, b) => a > b ? a : b);
  }

  int get passCount {
    return entries.where((e) {
      final marks = (e['marksObtained'] as num?)?.toDouble();
      return marks != null && marks >= passingMarks;
    }).length;
  }

  double get passPercentage {
    final evaluated = entries.where((e) => e['marksObtained'] != null).length;
    if (evaluated == 0) return 0.0;
    return (passCount / evaluated) * 100.0;
  }
}
