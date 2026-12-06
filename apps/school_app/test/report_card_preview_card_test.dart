import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:l10n/l10n.dart';
import 'package:school_app/features/admit_cards/models/report_card_item.dart';
import 'package:school_app/features/admit_cards/presentation/widgets/report_card_preview_card.dart';

void main() {
  test('StudentReportCardItem.fromJson parses provisional and pending subjects', () {
    final item = StudentReportCardItem.fromJson({
      'id': 'rc-1',
      'studentId': 'stu-1',
      'studentName': 'Aarav Sharma',
      'admissionNumber': 'DPS/2026/001',
      'rollNumber': '101',
      'className': 'Class 10',
      'sectionName': 'A',
      'schoolName': 'DPS Bokaro',
      'academicYearName': '2026-2027',
      'examName': 'Mid-Term',
      'totalMarksObtained': 90,
      'maxPossibleMarks': 100,
      'percentage': 90.0,
      'overallGrade': 'A2',
      'rank': 1,
      'attendanceDaysTotal': 50,
      'attendanceDaysPresent': 48,
      'attendancePercentage': 96.0,
      'isProvisional': true,
      'subjects': [
        {
          'subjectName': 'Mathematics',
          'subjectCode': 'MATH',
          'maxMarks': 100,
          'passingMarks': 33,
          'marksObtained': 90,
          'gradeLabel': 'A2',
          'isProvisional': true,
          'isPending': false,
        },
        {
          'subjectName': 'Science',
          'subjectCode': 'SCI',
          'maxMarks': 100,
          'passingMarks': 33,
          'gradeLabel': '-',
          'isProvisional': false,
          'isPending': true,
        },
      ],
    });

    expect(item.studentName, 'Aarav Sharma');
    expect(item.isProvisional, isTrue);
    expect(item.subjects.length, 2);
    expect(item.subjects[0].isProvisional, isTrue);
    expect(item.subjects[1].isPending, isTrue);
  });

  testWidgets('ReportCardPreviewCard renders scores, badges, and triggers download', (tester) async {
    var downloaded = false;
    const card = StudentReportCardItem(
      id: 'rc-1',
      studentId: 'stu-1',
      studentName: 'Aarav Sharma',
      admissionNumber: 'DPS/2026/001',
      rollNumber: '101',
      className: 'Class 10',
      sectionName: 'A',
      schoolName: 'DPS Bokaro',
      academicYearName: '2026-2027',
      examName: 'Mid-Term',
      subjects: [
        ReportCardSubjectScoreItem(
          subjectName: 'Mathematics',
          subjectCode: 'MATH',
          maxMarks: 100,
          passingMarks: 33,
          marksObtained: 90,
          gradeLabel: 'A2',
          isProvisional: true,
        ),
        ReportCardSubjectScoreItem(
          subjectName: 'Science',
          subjectCode: 'SCI',
          maxMarks: 100,
          passingMarks: 33,
          gradeLabel: '-',
          isPending: true,
        ),
      ],
      totalMarksObtained: 90,
      maxPossibleMarks: 100,
      percentage: 90.0,
      overallGrade: 'A2',
      rank: 1,
      attendanceDaysTotal: 50,
      attendanceDaysPresent: 48,
      attendancePercentage: 96.0,
      isProvisional: true,
    );

    await tester.pumpWidget(
      MaterialApp(
        localizationsDelegates: const [
          VidyalayaLocalizations.delegate,
          GlobalMaterialLocalizations.delegate,
          GlobalWidgetsLocalizations.delegate,
          GlobalCupertinoLocalizations.delegate,
        ],
        supportedLocales: const [Locale('en'), Locale('hi')],
        home: Scaffold(
          body: SingleChildScrollView(
            child: ReportCardPreviewCard(
              card: card,
              onDownloadPdf: () => downloaded = true,
            ),
          ),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('DPS Bokaro'), findsOneWidget);
    expect(find.text('Mathematics'), findsOneWidget);
    expect(find.text('Science'), findsOneWidget);
    expect(find.text('Provisional'), findsNWidgets(2));
    expect(find.text('Pending'), findsOneWidget);
    expect(find.text('90.00%'), findsOneWidget);

    await tester.tap(find.text('Download PDF'));
    expect(downloaded, isTrue);
  });
}
