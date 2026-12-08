import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../state/app_providers.dart';

/// Tracks pointer, keyboard, and app lifecycle activity while authenticated and
/// automatically signs the user out after [AuthNotifier.inactivityTimeout].
class InactivityMonitor extends ConsumerStatefulWidget {
  const InactivityMonitor({super.key, required this.child});

  final Widget child;

  @override
  ConsumerState<InactivityMonitor> createState() => _InactivityMonitorState();
}

class _InactivityMonitorState extends ConsumerState<InactivityMonitor>
    with WidgetsBindingObserver {
  Timer? _idleTimer;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    HardwareKeyboard.instance.addHandler(_onKeyEvent);
    if (ref.read(authProvider).isAuthenticated) {
      _resetTimer();
    }
  }

  @override
  void dispose() {
    _idleTimer?.cancel();
    WidgetsBinding.instance.removeObserver(this);
    HardwareKeyboard.instance.removeHandler(_onKeyEvent);
    super.dispose();
  }

  bool _onKeyEvent(KeyEvent event) {
    if (event is KeyDownEvent) {
      _onUserActivity();
    }
    return false;
  }

  void _onUserActivity() {
    final isAuthenticated = ref.read(authProvider).isAuthenticated;
    if (!isAuthenticated) return;
    _resetTimer();
    unawaited(ref.read(authProvider.notifier).recordActivity());
  }

  void _resetTimer([Duration duration = AuthNotifier.inactivityTimeout]) {
    _idleTimer?.cancel();
    _idleTimer = Timer(duration, () {
      if (!mounted) return;
      if (ref.read(authProvider).isAuthenticated) {
        unawaited(
          ref.read(authProvider.notifier).logout(
                reason: 'Signed out after 30 minutes of inactivity.',
              ),
        );
      }
    });
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    final notifier = ref.read(authProvider.notifier);
    final isAuthenticated = ref.read(authProvider).isAuthenticated;
    if (!isAuthenticated) return;

    if (state == AppLifecycleState.paused ||
        state == AppLifecycleState.inactive ||
        state == AppLifecycleState.detached) {
      unawaited(notifier.recordActivity(force: true));
    } else if (state == AppLifecycleState.resumed) {
      unawaited(_checkExpiryOnResume());
    }
  }

  Future<void> _checkExpiryOnResume() async {
    final notifier = ref.read(authProvider.notifier);
    final remaining = await notifier.remainingSessionTime();
    if (!mounted || !ref.read(authProvider).isAuthenticated) return;

    if (remaining != null && remaining == Duration.zero) {
      await notifier.logout(
        reason: 'Signed out after 30 minutes of inactivity.',
      );
      return;
    }

    _resetTimer(remaining ?? AuthNotifier.inactivityTimeout);
    unawaited(notifier.recordActivity(force: true));
  }

  @override
  Widget build(BuildContext context) {
    ref.listen<bool>(
      authProvider.select((s) => s.isAuthenticated),
      (prev, isAuthenticated) {
        if (isAuthenticated && prev != true) {
          _resetTimer();
          unawaited(ref.read(authProvider.notifier).recordActivity(force: true));
        } else if (!isAuthenticated) {
          _idleTimer?.cancel();
          _idleTimer = null;
        }
      },
    );

    return Listener(
      behavior: HitTestBehavior.translucent,
      onPointerDown: (_) => _onUserActivity(),
      onPointerSignal: (_) => _onUserActivity(),
      child: widget.child,
    );
  }
}
