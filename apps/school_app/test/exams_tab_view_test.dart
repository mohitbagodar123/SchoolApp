import 'package:api_client/api_client.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:l10n/l10n.dart';
import 'package:school_app/core/state/app_providers.dart';
import 'package:school_app/features/master_data/models/class_item.dart';
import 'package:school_app/features/master_data/models/exam_schedule_models.dart';
import 'package:school_app/features/master_data/models/subject_item.dart';
import 'package:school_app/features/master_data/presentation/widgets/exams_tab_view.dart';

class _FakeTokenStorage implements TokenStorage {
  @override
  Future<void> clearTokens() async {}

  @override
  Future<String?> getAccessToken() async => 'fake-token';

  @override
  Future<String?> getRefreshToken() async => 'fake-refresh';

  @override
  Future<void> saveTokens({required String accessToken, required String refreshToken}) async {}
}

class _FakeExamApiClient extends VidyalayaApiClient {
  _FakeExamApiClient()
      : super(baseUrl: 'http://localhost', tokenStorage: _FakeTokenStorage());

  @override
  Future<List<dynamic>> getExams({String? academicYearId}) async => [
        {
          'id': 'exam-1',
          'academicYearId': 'ay-1',
          'name': 'Half Yearly 2026',
          'code': 'HY-2026',
          'startDate': '2026-10-12',
          'endDate': '2026-10-13',
          'status': 'Draft',
          'subjects': [
            {
              'id': 'es-1',
              'examId': 'exam-1',
              'subjectId': 'sub-1',
              'subjectName': 'Mathematics',
              'subjectCode': 'MATH',
              'classRoomId': 'cls-1',
              'maxMarks': 100,
              'passingMarks': 33,
              'weightage': 100,
              'displayOrder': 1,
              'examDate': '2026-10-12',
              'startTime': '09:00 AM',
              'endTime': '12:00 PM',
              'roomNumber': 'Hall A',
            },
          ],
        },
      ];

  @override
  Future<List<dynamic>> getAcademicYears() async => [
        {'id': 'ay-1', 'name': '2026-27', 'isCurrent': true},
      ];
}

void main() {
  const classes = [
    ClassRoomItem(id: 'cls-1', name: 'Class 1', code: 'C1', displayOrder: 1, sections: []),
    ClassRoomItem(id: 'cls-2', name: 'Class 2', code: 'C2', displayOrder: 2, sections: []),
  ];
  const subjects = [
    SubjectItem(id: 'sub-1', name: 'Mathematics', code: 'MATH', isElective: false, displayOrder: 1),
    SubjectItem(id: 'sub-2', name: 'Science', code: 'SCI', isElective: false, displayOrder: 2),
  ];

  Widget buildHarness() {
    return ProviderScope(
      overrides: [
        apiClientProvider.overrideWithValue(_FakeExamApiClient()),
      ],
      child: const MaterialApp(
        localizationsDelegates: [
          VidyalayaLocalizations.delegate,
          GlobalMaterialLocalizations.delegate,
          GlobalWidgetsLocalizations.delegate,
          GlobalCupertinoLocalizations.delegate,
        ],
        supportedLocales: [Locale('en'), Locale('hi')],
        home: Scaffold(
          body: SizedBox(
            width: 1100,
            height: 750,
            child: ExamsTabView(classes: classes, subjects: subjects),
          ),
        ),
      ),
    );
  }

  testWidgets('ExamsTabView renders matrix table, switches to class datesheet, and opens scheduler', (tester) async {
    await tester.pumpWidget(buildHarness());
    await tester.pumpAndSettle();

    expect(find.text('All Classes'), findsOneWidget);
    expect(find.text('Class 1 (1)'), findsOneWidget);
    expect(find.text('Class 2 (0)'), findsOneWidget);
    expect(find.text('Mathematics'), findsOneWidget);
    expect(find.text('09:00 AM – 12:00 PM'), findsOneWidget);

    // Switch to Class 1 Date-Sheet Table
    await tester.tap(find.text('Class 1 (1)'));
    await tester.pumpAndSettle();
    expect(find.text('Mathematics (MATH)'), findsOneWidget);
    expect(find.text('33/100'), findsOneWidget);

    // Open Schedule Subject dialog
    await tester.tap(find.text('Schedule Subject'));
    await tester.pumpAndSettle();
    expect(find.text('Morning (09:00 AM - 12:00 PM)'), findsOneWidget);
    expect(find.text('Afternoon (01:30 PM - 04:30 PM)'), findsOneWidget);
  });

  test('checkScheduleClashes detects overlapping class and room timeslots', () {
    const existing = [
      ExamSubjectEntry(
        id: 'es-1',
        examId: 'exam-1',
        subjectId: 'sub-1',
        subjectName: 'Mathematics',
        subjectCode: 'MATH',
        classRoomId: 'cls-1',
        maxMarks: 100,
        passingMarks: 33,
        weightage: 100,
        displayOrder: 1,
        examDate: '2026-10-12',
        startTime: '09:00 AM',
        endTime: '12:00 PM',
        roomNumber: 'Hall A',
      ),
    ];

    final classClash = checkScheduleClashes(
      existingEntries: existing,
      editingEntryId: null,
      classRoomId: 'cls-1',
      examDate: '2026-10-12',
      startTime: '10:00 AM',
      endTime: '01:00 PM',
      roomNumber: 'Hall B',
    );
    expect(classClash.hasClassClash, isTrue);
    expect(classClash.hasRoomClash, isFalse);

    final roomClash = checkScheduleClashes(
      existingEntries: existing,
      editingEntryId: null,
      classRoomId: 'cls-2',
      examDate: '2026-10-12',
      startTime: '10:00 AM',
      endTime: '01:00 PM',
      roomNumber: 'hall a',
    );
    expect(roomClash.hasClassClash, isFalse);
    expect(roomClash.hasRoomClash, isTrue);

    final noClash = checkScheduleClashes(
      existingEntries: existing,
      editingEntryId: null,
      classRoomId: 'cls-1',
      examDate: '2026-10-12',
      startTime: '01:30 PM',
      endTime: '04:30 PM',
      roomNumber: 'Hall A',
    );
    expect(noClash.hasAny, isFalse);
  });
}
