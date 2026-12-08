import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:l10n/l10n.dart';
import 'package:school_app/core/state/app_providers.dart';
import 'package:school_app/features/dashboard/presentation/dashboard_screen.dart';

class _DemoAuthNotifier extends StateNotifier<AuthState> implements AuthNotifier {
  _DemoAuthNotifier()
      : super(const AuthState(
          isAuthenticated: true,
          isDemoMode: true,
          role: 'SchoolAdmin',
          identifier: 'Demo Principal',
        ));

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _wrap(Widget child) {
  return ProviderScope(
    overrides: [
      authProvider.overrideWith((_) => _DemoAuthNotifier()),
    ],
    child: MaterialApp(
      localizationsDelegates: const [
        VidyalayaLocalizations.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      supportedLocales: const [Locale('en'), Locale('hi')],
      home: Scaffold(body: child),
    ),
  );
}

void main() {
  testWidgets('Principal Overview shows leave alerts, school strength, and staff presence', (tester) async {
    tester.view.physicalSize = const Size(1280, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(tester.view.resetPhysicalSize);

    await tester.pumpWidget(_wrap(const DashboardScreen()));
    await tester.pumpAndSettle();

    expect(find.text('Principal Overview'), findsOneWidget);
    expect(find.text('School Strength'), findsOneWidget);
    expect(find.text('Staff Presence Today'), findsOneWidget);
    expect(find.text('Pending Approvals'), findsOneWidget);
    expect(find.textContaining('Staff Leave Request(s) Pending'), findsOneWidget);
    expect(find.textContaining('Student Leave Request(s) Pending'), findsOneWidget);
  });

  testWidgets('Principal Analytics renders all 6 charts cleanly on desktop and mobile', (tester) async {
    tester.view.physicalSize = const Size(1280, 1200);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(tester.view.resetPhysicalSize);

    await tester.pumpWidget(_wrap(const DashboardScreen()));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Analytics'));
    await tester.pumpAndSettle();

    expect(find.text('Weekly Attendance Trend (%)'), findsOneWidget);
    expect(find.text('Fee Collection Status'), findsOneWidget);
    expect(find.text('6-Month Income vs Expenses'), findsOneWidget);
    expect(find.text("Today's Staff Presence"), findsOneWidget);
    expect(find.text('Exam & Mark Sheet Pipeline'), findsOneWidget);
    expect(find.text('Circular Delivery Health'), findsOneWidget);
    expect(find.byType(BarChart), findsNWidgets(2));
    expect(find.byType(PieChart), findsNWidgets(3));

    // Also verify narrow mobile width has no overflow
    tester.view.physicalSize = const Size(390, 844);
    await tester.pumpAndSettle();
    expect(tester.takeException(), isNull);
  });
}
