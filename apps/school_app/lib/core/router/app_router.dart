import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import '../../features/auth/presentation/login_screen.dart';
import '../../features/shell/presentation/shell_screen.dart';
import '../../features/dashboard/presentation/dashboard_screen.dart';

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
              builder: (context, state) => const Scaffold(
                body: Center(child: Text('Attendance Module (WP6)')),
              ),
            ),
            GoRoute(
              path: '/students',
              builder: (context, state) => const Scaffold(
                body: Center(child: Text('Student Directory (WP5)')),
              ),
            ),
            GoRoute(
              path: '/settings',
              builder: (context, state) => const Scaffold(
                body: Center(child: Text('Settings & Profile')),
              ),
            ),
          ],
        ),
      ],
    );
  }
}
