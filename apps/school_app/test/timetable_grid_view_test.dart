import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:l10n/l10n.dart';
import 'package:school_app/features/timetable/models/timetable_item.dart';
import 'package:school_app/features/timetable/presentation/widgets/timetable_grid_view.dart';

void main() {
  Widget wrapWithApp(Widget child, Size size) {
    return MediaQuery(
      data: MediaQueryData(size: size),
      child: MaterialApp(
        localizationsDelegates: const [
          VidyalayaLocalizations.delegate,
          GlobalMaterialLocalizations.delegate,
          GlobalWidgetsLocalizations.delegate,
          GlobalCupertinoLocalizations.delegate,
        ],
        supportedLocales: const [Locale('en'), Locale('hi')],
        home: Scaffold(
          body: SizedBox(
            width: size.width,
            height: size.height,
            child: child,
          ),
        ),
      ),
    );
  }

  final fixedDate = DateTime(2026, 12, 2); // Wednesday
  final todayDay = fixedDate.weekday;
  const otherDay = 1;

  final sampleSlots = [
    TimetableSlotItem(
      id: 'slot-today',
      academicYearId: 'ay-1',
      classRoomId: 'cls-1',
      sectionId: 'sec-1',
      dayOfWeek: todayDay,
      periodNumber: 1,
      startTime: '08:30',
      endTime: '09:15',
      subjectId: 'sub-math',
      subjectName: 'Mathematics',
      subjectCode: 'MATH',
      teacherStaffId: 't-1',
      teacherName: 'R. Sharma',
      roomNumber: '101',
    ),
    TimetableSlotItem(
      id: 'slot-other',
      academicYearId: 'ay-1',
      classRoomId: 'cls-1',
      sectionId: 'sec-1',
      dayOfWeek: otherDay,
      periodNumber: 1,
      startTime: '08:30',
      endTime: '09:15',
      subjectId: 'sub-sci',
      subjectName: 'Science',
      subjectCode: 'SCI',
      teacherStaffId: 't-2',
      teacherName: 'A. Verma',
      roomNumber: '102',
    ),
  ];

  final sampleSubs = [
    TeacherSubstitutionItem(
      id: 'sub-1',
      date: '2026-12-02',
      sectionId: 'sec-1',
      periodNumber: 1,
      subjectName: 'Mathematics',
      originalTeacherStaffId: 't-1',
      originalTeacherName: 'R. Sharma',
      substituteTeacherStaffId: 't-3',
      substituteTeacherName: 'K. Nair',
      reason: 'Leave',
      status: 'Assigned',
      createdAt: DateTime(2026, 12, 2),
    ),
  ];

  testWidgets('Desktop layout shows Mon-Sat, break bands, and date-accurate PROXY badge', (tester) async {
    tester.view.physicalSize = const Size(1280, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(tester.view.reset);

    await tester.pumpWidget(
      wrapWithApp(
        TimetableGridView(
          academicYearId: 'ay-1',
          classRoomId: 'cls-1',
          sectionId: 'sec-1',
          classSectionLabel: 'Class 10 - Sec A',
          slots: sampleSlots,
          substitutions: sampleSubs,
          subjects: const [],
          teachers: const [],
          onRefresh: () {},
          currentDate: fixedDate,
        ),
        const Size(1280, 900),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Monday'), findsOneWidget);
    expect(find.text('Saturday'), findsOneWidget);
    expect(find.textContaining('Short Break'), findsOneWidget);
    expect(find.textContaining('Lunch Break'), findsOneWidget);
    expect(find.text('Mathematics'), findsOneWidget);
    expect(find.text('Science'), findsOneWidget);

    // PROXY badge should appear only once (on today's slot), not on otherDay's Period 1.
    expect(find.text('PROXY'), findsOneWidget);
    expect(find.text('K. Nair'), findsOneWidget);
  });

  testWidgets('Mobile layout shows day-pill switcher and vertical timeline without overflow', (tester) async {
    tester.view.physicalSize = const Size(400, 800);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(tester.view.reset);

    await tester.pumpWidget(
      wrapWithApp(
        TimetableGridView(
          academicYearId: 'ay-1',
          classRoomId: 'cls-1',
          sectionId: 'sec-1',
          classSectionLabel: 'Class 10 - Sec A',
          slots: sampleSlots,
          substitutions: sampleSubs,
          subjects: const [],
          teachers: const [],
          onRefresh: () {},
          currentDate: fixedDate,
        ),
        const Size(400, 800),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Mon'), findsOneWidget);
    expect(find.text('Sat'), findsOneWidget);
    expect(find.text('Mathematics'), findsOneWidget);
    expect(find.textContaining('Short Break'), findsOneWidget);
  });
}
