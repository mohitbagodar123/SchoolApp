import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import '../../features/admin/presentation/csv_import_wizard_screen.dart';
import '../../features/admin/presentation/school_onboarding_wizard_screen.dart';
import '../../features/admin/presentation/school_settings_screen.dart';
import '../../features/attendance/presentation/attendance_history_screen.dart';
import '../../features/attendance/presentation/take_attendance_screen.dart';
import '../../features/auth/presentation/login_screen.dart';
import '../../features/dashboard/presentation/dashboard_screen.dart';
import '../../features/marks/presentation/marks_approval_screen.dart';
import '../../features/marks/presentation/marks_entry_screen.dart';
import '../../features/messaging/presentation/circular_composer_screen.dart';
import '../../features/messaging/presentation/inbox_screen.dart';
import '../../features/parent_portal/presentation/child_dashboard_screen.dart';
import '../../features/parent_portal/presentation/report_card_view_screen.dart';
import '../../features/shell/presentation/shell_screen.dart';

final GlobalKey<NavigatorState> rootNavigatorKey = GlobalKey<NavigatorState>();
final GlobalKey<NavigatorState> shellNavigatorKey = GlobalKey<NavigatorState>();

class AppRouter {
  static GoRouter createRouter({required bool isAuthenticated}) {
    return GoRouter(
      navigatorKey: rootNavigatorKey,
      initialLocation: isAuthenticated ? '/dashboard' : '/login',
      redirect: (context, state) {
        final loggingIn = state.matchedLocation == '/login';
        if (!isAuthenticated && !loggingIn) {
          return '/login';
        }
        if (isAuthenticated && loggingIn) {
          return '/dashboard';
        }
        return null;
      },
      routes: [
        GoRoute(
          path: '/login',
          builder: (context, state) => const LoginScreen(),
        ),
        ShellRoute(
          navigatorKey: shellNavigatorKey,
          builder: (context, state, child) => ShellScreen(child: child),
          routes: [
            GoRoute(
              path: '/dashboard',
              builder: (context, state) => const DashboardScreen(),
            ),
            GoRoute(
              path: '/attendance',
              builder: (context, state) => const TakeAttendanceScreen(),
            ),
            GoRoute(
              path: '/attendance/take',
              builder: (context, state) => const TakeAttendanceScreen(),
            ),
            GoRoute(
              path: '/attendance/history',
              builder: (context, state) {
                final name = state.uri.queryParameters['name'] ?? 'Aarav Sharma';
                final adm = state.uri.queryParameters['adm'] ?? '2026/001';
                final roll = int.tryParse(state.uri.queryParameters['roll'] ?? '1') ?? 1;
                return AttendanceHistoryScreen(
                  studentName: name,
                  admissionNumber: adm,
                  rollNumber: roll,
                );
              },
            ),
            GoRoute(
              path: '/marks/entry',
              builder: (context, state) => const MarksEntryScreen(),
            ),
            GoRoute(
              path: '/marks/approval',
              builder: (context, state) => const MarksApprovalScreen(),
            ),
            GoRoute(
              path: '/parent',
              builder: (context, state) => const ChildDashboardScreen(),
            ),
            GoRoute(
              path: '/parent/report-card',
              builder: (context, state) => const ReportCardViewScreen(),
            ),
            GoRoute(
              path: '/inbox',
              builder: (context, state) => const InboxScreen(),
            ),
            GoRoute(
              path: '/compose',
              builder: (context, state) => const CircularComposerScreen(),
            ),
            GoRoute(
              path: '/students',
              builder: (context, state) => const ChildDashboardScreen(),
            ),
            GoRoute(
              path: '/settings',
              builder: (context, state) => const SchoolSettingsScreen(),
            ),
            GoRoute(
              path: '/admin/import',
              builder: (context, state) => const CsvImportWizardScreen(),
            ),
            GoRoute(
              path: '/admin/onboard',
              builder: (context, state) => const SchoolOnboardingWizardScreen(),
            ),
          ],
        ),
      ],
    );
  }
}
