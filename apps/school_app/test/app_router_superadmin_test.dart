import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import 'package:school_app/core/router/app_router.dart';
import 'package:school_app/features/admin/presentation/csv_import_wizard_screen.dart';
import 'package:school_app/features/auth/presentation/change_password_screen.dart';
import 'package:school_app/features/platform/presentation/platform_schools_screen.dart';
import 'package:shared_preferences/shared_preferences.dart';

Widget _buildRouterApp(GoRouter router) {
  return ProviderScope(
    child: MaterialApp.router(
      theme: AppTheme.lightTheme,
      routerConfig: router,
      supportedLocales: const [Locale('en', 'US'), Locale('hi', 'IN')],
      localizationsDelegates: const [
        VidyalayaLocalizations.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
    ),
  );
}

void main() {
  setUp(() {
    SharedPreferences.setMockInitialValues({});
  });

  testWidgets('SuperAdmin can navigate to /admin/import without redirecting to /platform/schools', (tester) async {
    tester.view.physicalSize = const Size(1280, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() {
      tester.view.resetPhysicalSize();
      tester.view.resetDevicePixelRatio();
    });

    final router = AppRouter.createRouter(
      isAuthenticated: true,
      isSuperAdmin: true,
    );

    await tester.pumpWidget(_buildRouterApp(router));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));

    expect(find.byType(PlatformSchoolsScreen), findsOneWidget);

    router.push('/admin/import');
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 300));

    expect(find.byType(CsvImportWizardScreen), findsOneWidget);
    expect(
      router.routerDelegate.currentConfiguration.matches.last.matchedLocation,
      '/admin/import',
    );

    // Back button pops back to the previous SuperAdmin route instead of /dashboard
    await tester.tap(find.byIcon(Icons.arrow_back));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 500));

    expect(find.byType(CsvImportWizardScreen), findsNothing);
    expect(
      router.routerDelegate.currentConfiguration.matches.last.matchedLocation,
      '/platform/schools',
    );
  });

  testWidgets('SuperAdmin still redirects from school-only routes like /dashboard to /platform/schools', (tester) async {
    final router = AppRouter.createRouter(
      isAuthenticated: true,
      isSuperAdmin: true,
    );

    await tester.pumpWidget(_buildRouterApp(router));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));

    router.go('/dashboard');
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));

    expect(find.byType(PlatformSchoolsScreen), findsOneWidget);
    expect(router.routeInformationProvider.value.uri.path, '/platform/schools');
  });

  testWidgets('Teacher is redirected away from /admin/import to /teacher', (tester) async {
    final router = AppRouter.createRouter(
      isAuthenticated: true,
      isTeacher: true,
    );

    await tester.pumpWidget(_buildRouterApp(router));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));

    router.go('/admin/import');
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));

    expect(find.byType(CsvImportWizardScreen), findsNothing);
    expect(router.routeInformationProvider.value.uri.path, '/teacher');
  });

  testWidgets('Parent with mustChangePassword stays on /change-password without redirect loop', (tester) async {
    final router = AppRouter.createRouter(
      isAuthenticated: true,
      isParent: true,
      mustChangePassword: true,
    );

    await tester.pumpWidget(_buildRouterApp(router));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));

    expect(find.byType(ChangePasswordScreen), findsOneWidget);
    expect(router.routeInformationProvider.value.uri.path, '/change-password');

    router.go('/parent');
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));

    expect(find.byType(ChangePasswordScreen), findsOneWidget);
    expect(router.routeInformationProvider.value.uri.path, '/change-password');
  });
}
