import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../features/admin/presentation/csv_import_wizard_screen.dart';
import '../../features/admin/presentation/school_onboarding_wizard_screen.dart';
import '../../features/admin/presentation/school_settings_screen.dart';
import '../../features/attendance/presentation/attendance_history_screen.dart';
import '../../features/attendance/presentation/take_attendance_screen.dart';
import '../../features/auth/presentation/change_password_screen.dart';
import '../../features/auth/presentation/login_screen.dart';
import '../../features/calendar/presentation/school_calendar_screen.dart';
import '../../features/platform/presentation/platform_schools_screen.dart';
import '../../features/dashboard/presentation/dashboard_screen.dart';
import '../../features/dashboard/presentation/teacher_dashboard_screen.dart';
import '../../features/fees/presentation/fees_screen.dart';
import '../../features/financial_growth/presentation/financial_growth_screen.dart';
import '../../features/help/presentation/help_center_screen.dart';
import '../../features/homework/presentation/homework_screen.dart';
import '../../features/leave/presentation/leave_requests_screen.dart';
import '../../features/concerns/presentation/concerns_list_screen.dart';
import '../../features/concerns/presentation/concern_detail_screen.dart';
import '../../features/marks/presentation/marks_approval_screen.dart';
import '../../features/marks/presentation/marks_entry_screen.dart';
import '../../features/master_data/presentation/master_data_hub_screen.dart';
import '../../features/messaging/presentation/circular_composer_screen.dart';
import '../../features/messaging/presentation/inbox_screen.dart';
import '../../features/parent_portal/presentation/child_dashboard_screen.dart';
import '../../features/parent_portal/presentation/report_card_view_screen.dart';
import '../../features/admit_cards/presentation/admit_cards_hub_screen.dart';
import '../../features/payroll/presentation/payroll_screen.dart';
import '../../features/session_closeout/presentation/session_closeout_screen.dart';
import '../../features/shell/presentation/shell_screen.dart';
import '../../features/staff_attendance/presentation/principal_staff_board_screen.dart';
import '../../features/staff_attendance/presentation/staff_check_in_screen.dart';
import '../../features/students/presentation/students_directory_screen.dart';
import '../../features/students/presentation/certificate_management_screen.dart';
import '../../features/timetable/presentation/timetable_screen.dart';
import '../state/app_providers.dart';

final GlobalKey<NavigatorState> rootNavigatorKey = GlobalKey<NavigatorState>();
final GlobalKey<NavigatorState> shellNavigatorKey = GlobalKey<NavigatorState>();

class _RouterAuthRefreshNotifier extends ChangeNotifier {
  void refresh() => notifyListeners();
}

final appRouterProvider = Provider<GoRouter>((ref) {
  final refreshNotifier = _RouterAuthRefreshNotifier();
  ref.listen<AuthState>(authProvider, (prev, next) {
    if (prev?.isRestoring != next.isRestoring ||
        prev?.isAuthenticated != next.isAuthenticated ||
        prev?.role != next.role ||
        prev?.mustChangePassword != next.mustChangePassword) {
      refreshNotifier.refresh();
    }
  });
  ref.onDispose(refreshNotifier.dispose);

  return AppRouter.createDynamicRouter(
    readAuth: () => ref.read(authProvider),
    refreshListenable: refreshNotifier,
  );
});

class AppRouter {
  static GoRouter createDynamicRouter({
    required AuthState Function() readAuth,
    required Listenable refreshListenable,
  }) {
    return _buildRouter(
      readAuth: readAuth,
      refreshListenable: refreshListenable,
      gateOnProviderRestore: true,
    );
  }

  static GoRouter createRouter({
    required bool isAuthenticated,
    bool isParent = false,
    bool isTeacher = false,
    bool isSuperAdmin = false,
    bool mustChangePassword = false,
  }) {
    final role = isSuperAdmin
        ? 'SuperAdmin'
        : (isParent ? 'Parent' : (isTeacher ? 'Teacher' : 'SchoolAdmin'));
    return _buildRouter(
      readAuth: () => AuthState(
        isAuthenticated: isAuthenticated,
        isRestoring: false,
        role: role,
        mustChangePassword: mustChangePassword,
      ),
      gateOnProviderRestore: false,
    );
  }

  static GoRouter _buildRouter({
    required AuthState Function() readAuth,
    Listenable? refreshListenable,
    bool gateOnProviderRestore = false,
  }) {
    final initialAuth = readAuth();
    final initialHome = initialAuth.isSuperAdmin
        ? '/platform/schools'
        : (initialAuth.isParent ? '/parent' : (initialAuth.isTeacher ? '/teacher' : '/dashboard'));

    return GoRouter(
      navigatorKey: rootNavigatorKey,
      refreshListenable: refreshListenable,
      initialLocation: initialAuth.isAuthenticated
          ? (initialAuth.mustChangePassword ? '/change-password' : initialHome)
          : '/login',
      redirect: (context, state) {
        final auth = readAuth();
        if (auth.isRestoring) {
          return null;
        }

        final isAuthenticated = auth.isAuthenticated;
        final isParent = auth.isParent;
        final isTeacher = auth.isTeacher;
        final isSuperAdmin = auth.isSuperAdmin;
        final mustChangePassword = auth.mustChangePassword;
        final homeRoute = isSuperAdmin
            ? '/platform/schools'
            : (isParent ? '/parent' : (isTeacher ? '/teacher' : '/dashboard'));

        final loc = state.matchedLocation;
        final loggingIn = loc == '/login';
        final changingPassword = loc == '/change-password';

        if (!isAuthenticated) {
          return loggingIn ? null : '/login';
        }

        if (mustChangePassword) {
          return changingPassword ? null : '/change-password';
        }

        if (changingPassword) {
          return homeRoute;
        }

        if (loggingIn) {
          return homeRoute;
        }

        const superAdminOnly = {'/platform/schools', '/admin/onboard'};
        const superAdminAllowed = {'/platform/schools', '/admin/onboard', '/admin/import'};
        if (isSuperAdmin && !superAdminAllowed.contains(loc)) {
          return '/platform/schools';
        }
        if (!isSuperAdmin && superAdminOnly.contains(loc)) {
          return homeRoute;
        }
        if (isParent) {
          const parentAllowed = {'/parent', '/parent/report-card', '/homework', '/leave', '/fees', '/calendar', '/inbox', '/concerns', '/settings', '/admit-cards', '/help'};
          if (!parentAllowed.contains(loc) && !loc.startsWith('/concerns/')) {
            return '/parent';
          }
        }
        if (isTeacher) {
          const adminOnly = {'/dashboard', '/master-data', '/admin/import', '/admin/onboard', '/marks/approval', '/fees', '/finance/growth', '/staff-board', '/staff-leaves', '/payroll', '/certificates'};
          if (adminOnly.contains(loc)) {
            return '/teacher';
          }
        }
        return null;
      },
      routes: [
        GoRoute(
          path: '/login',
          builder: (context, state) => _AuthRestoreGate(
            enabled: gateOnProviderRestore,
            child: const LoginScreen(),
          ),
        ),
        GoRoute(
          path: '/change-password',
          builder: (context, state) => _AuthRestoreGate(
            enabled: gateOnProviderRestore,
            child: const ChangePasswordScreen(),
          ),
        ),
        GoRoute(
          path: '/platform/schools',
          builder: (context, state) => _AuthRestoreGate(
            enabled: gateOnProviderRestore,
            child: const PlatformSchoolsScreen(),
          ),
        ),
        GoRoute(
          path: '/admin/onboard',
          builder: (context, state) => _AuthRestoreGate(
            enabled: gateOnProviderRestore,
            child: const SchoolOnboardingWizardScreen(),
          ),
        ),
        ShellRoute(
          navigatorKey: shellNavigatorKey,
          builder: (context, state, child) {
            return _AuthRestoreGate(
              enabled: gateOnProviderRestore,
              child: readAuth().isSuperAdmin ? child : ShellScreen(child: child),
            );
          },
          routes: [
            GoRoute(
              path: '/dashboard',
              builder: (context, state) => const DashboardScreen(),
            ),
            GoRoute(
              path: '/teacher',
              builder: (context, state) => const TeacherDashboardScreen(),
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
                final studentId = state.uri.queryParameters['studentId'];
                final name = state.uri.queryParameters['name'] ?? 'Aarav Sharma';
                final adm = state.uri.queryParameters['adm'] ?? '2026/001';
                final roll = int.tryParse(state.uri.queryParameters['roll'] ?? '1') ?? 1;
                return AttendanceHistoryScreen(
                  studentId: studentId,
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
              builder: (context, state) => ReportCardViewScreen(
                studentName: state.uri.queryParameters['name'] ?? 'Aarav Sharma',
                rollNumber: state.uri.queryParameters['roll'] ?? '01',
                admissionNumber: state.uri.queryParameters['adm'] ?? '2026/001',
                className: state.uri.queryParameters['className'] ?? 'Class 10 - Section A',
              ),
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
              builder: (context, state) => const StudentsDirectoryScreen(),
            ),
            GoRoute(
              path: '/certificates',
              builder: (context, state) => CertificateManagementScreen(
                initialStudentId: state.uri.queryParameters['studentId'],
                initialType: state.uri.queryParameters['type'],
              ),
            ),
            GoRoute(
              path: '/settings',
              builder: (context, state) => const SchoolSettingsScreen(),
            ),
            GoRoute(
              path: '/admin/import',
              builder: (context, state) => CsvImportWizardScreen(
                initialSchoolId: state.uri.queryParameters['schoolId'],
              ),
            ),
            GoRoute(
              path: '/homework',
              builder: (context, state) => const HomeworkScreen(),
            ),
            GoRoute(
              path: '/leave',
              builder: (context, state) => const LeaveRequestsScreen(),
            ),
            GoRoute(
              path: '/concerns',
              builder: (context, state) => const ConcernsListScreen(),
            ),
            GoRoute(
              path: '/concerns/:id',
              builder: (context, state) => ConcernDetailScreen(
                concernId: state.pathParameters['id'] ?? '',
              ),
            ),
            GoRoute(
              path: '/fees',
              builder: (context, state) => const FeesScreen(),
            ),
            GoRoute(
              path: '/finance/growth',
              builder: (context, state) => const FinancialGrowthScreen(),
            ),
            GoRoute(
              path: '/master-data',
              builder: (context, state) => const MasterDataHubScreen(),
            ),
            GoRoute(
              path: '/timetable',
              builder: (context, state) => const TimetableScreen(),
            ),
            GoRoute(
              path: '/admit-cards',
              builder: (context, state) => const AdmitCardsHubScreen(),
            ),
            GoRoute(
              path: '/staff-attendance',
              builder: (context, state) => const StaffCheckInScreen(),
            ),
            GoRoute(
              path: '/staff-board',
              builder: (context, state) => const PrincipalStaffBoardScreen(),
            ),
            GoRoute(
              path: '/staff-leaves',
              builder: (context, state) => const PrincipalStaffBoardScreen(initialTab: 2),
            ),
            GoRoute(
              path: '/payroll',
              builder: (context, state) => const PayrollScreen(),
            ),
            GoRoute(
              path: '/session-closeout',
              builder: (context, state) => const SessionCloseoutScreen(),
            ),
            GoRoute(
              path: '/calendar',
              builder: (context, state) => const SchoolCalendarScreen(),
            ),
            GoRoute(
              path: '/help',
              builder: (context, state) => HelpCenterScreen(
                fromRoute: state.uri.queryParameters['from'],
                initialArticleId: state.uri.queryParameters['articleId'],
              ),
            ),
          ],
        ),
      ],
    );
  }
}

class _AuthRestoreGate extends ConsumerWidget {
  final Widget child;
  final bool enabled;

  const _AuthRestoreGate({
    required this.child,
    this.enabled = true,
  });

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    if (!enabled) return child;
    final isRestoring = ref.watch(authProvider.select((s) => s.isRestoring));
    if (isRestoring) {
      return const Scaffold(
        body: SizedBox.shrink(),
      );
    }
    return child;
  }
}
