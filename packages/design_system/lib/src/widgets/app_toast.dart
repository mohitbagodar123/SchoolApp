import 'package:flutter/material.dart';
import 'package:toastification/toastification.dart';
import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';
import '../theme/app_typography.dart';

/// Root wrapper required to display [AppToast] notifications.
class AppToastWrapper extends StatelessWidget {
  const AppToastWrapper({super.key, required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) {
    return ToastificationWrapper(child: child);
  }
}

/// Non-blocking semantic toast helper for Android and Windows Desktop.
abstract final class AppToast {
  static void success(
    BuildContext context, {
    required String title,
    String? description,
  }) {
    _show(
      context,
      type: ToastificationType.success,
      color: AppColors.success,
      title: title,
      description: description,
    );
  }

  static void error(
    BuildContext context, {
    required String title,
    String? description,
  }) {
    _show(
      context,
      type: ToastificationType.error,
      color: AppColors.error,
      title: title,
      description: description,
    );
  }

  static void warning(
    BuildContext context, {
    required String title,
    String? description,
  }) {
    _show(
      context,
      type: ToastificationType.warning,
      color: AppColors.warning,
      title: title,
      description: description,
    );
  }

  static void info(
    BuildContext context, {
    required String title,
    String? description,
  }) {
    _show(
      context,
      type: ToastificationType.info,
      color: AppColors.info,
      title: title,
      description: description,
    );
  }

  static void _show(
    BuildContext context, {
    required ToastificationType type,
    required Color color,
    required String title,
    String? description,
  }) {
    final isDesktop = MediaQuery.sizeOf(context).width >= 900;
    toastification.show(
      context: context,
      type: type,
      style: ToastificationStyle.flatColored,
      alignment: isDesktop ? Alignment.topRight : Alignment.topCenter,
      autoCloseDuration: const Duration(seconds: 4),
      primaryColor: color,
      backgroundColor: context.surfaceColor,
      foregroundColor: context.textPrimaryColor,
      borderRadius: BorderRadius.circular(AppRadius.md),
      borderSide: BorderSide(color: color.withValues(alpha: 0.25)),
      title: Text(title, style: AppTypography.titleSmall),
      description: description == null
          ? null
          : Text(description, style: AppTypography.bodySmall),
      showProgressBar: true,
      pauseOnHover: true,
    );
  }
}
