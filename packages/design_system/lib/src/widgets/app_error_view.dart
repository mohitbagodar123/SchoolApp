import 'package:flutter/material.dart';
import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';
import '../theme/app_typography.dart';

enum AppErrorTone {
  warning,
  auth,
  network,
  server,
}

class AppErrorStyle {
  final Color accent;
  final Color background;
  final IconData icon;

  const AppErrorStyle({
    required this.accent,
    required this.background,
    required this.icon,
  });

  static AppErrorStyle of(AppErrorTone tone) {
    return switch (tone) {
      AppErrorTone.warning => AppErrorStyle(
          accent: AppColors.secondary,
          background: AppColors.secondary.withValues(alpha: 0.10),
          icon: Icons.warning_amber_rounded,
        ),
      AppErrorTone.auth => AppErrorStyle(
          accent: AppColors.primary,
          background: AppColors.primary.withValues(alpha: 0.08),
          icon: Icons.lock_outline_rounded,
        ),
      AppErrorTone.network => AppErrorStyle(
          accent: AppColors.offline,
          background: AppColors.offline.withValues(alpha: 0.08),
          icon: Icons.wifi_off_rounded,
        ),
      AppErrorTone.server => AppErrorStyle(
          accent: AppColors.error,
          background: AppColors.error.withValues(alpha: 0.08),
          icon: Icons.cloud_off_rounded,
        ),
    };
  }
}

class AppErrorBanner extends StatelessWidget {
  final AppErrorTone tone;
  final String title;
  final String message;
  final String? code;
  final String? actionLabel;
  final VoidCallback? onAction;
  final VoidCallback? onDismiss;

  const AppErrorBanner({
    super.key,
    required this.tone,
    required this.title,
    required this.message,
    this.code,
    this.actionLabel,
    this.onAction,
    this.onDismiss,
  });

  @override
  Widget build(BuildContext context) {
    final style = AppErrorStyle.of(tone);
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(AppSpacing.md),
      decoration: BoxDecoration(
        color: style.background,
        borderRadius: BorderRadius.circular(AppRadius.md),
        border: Border.all(color: style.accent.withValues(alpha: 0.35)),
      ),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Icon(style.icon, color: style.accent, size: 20),
          const SizedBox(width: AppSpacing.sm + 2),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Wrap(
                  spacing: AppSpacing.sm,
                  runSpacing: AppSpacing.xs,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    Text(
                      title,
                      style: AppTypography.titleSmall.copyWith(color: style.accent),
                    ),
                    if (code != null && code!.isNotEmpty) _ErrorCodePill(code: code!, accent: style.accent),
                  ],
                ),
                const SizedBox(height: 2),
                Text(
                  message,
                  style: AppTypography.bodySmall.copyWith(
                    color: context.textPrimaryColor,
                    height: 1.4,
                  ),
                ),
                if (actionLabel != null && onAction != null) ...[
                  const SizedBox(height: AppSpacing.sm),
                  TextButton(
                    style: TextButton.styleFrom(
                      foregroundColor: style.accent,
                      padding: const EdgeInsets.symmetric(horizontal: AppSpacing.sm, vertical: 4),
                      minimumSize: const Size(0, 36),
                      tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                    ),
                    onPressed: onAction,
                    child: Text(actionLabel!, style: const TextStyle(fontWeight: FontWeight.bold)),
                  ),
                ],
              ],
            ),
          ),
          if (onDismiss != null)
            IconButton(
              icon: const Icon(Icons.close_rounded, size: 18),
              color: context.textSecondaryColor,
              onPressed: onDismiss,
              constraints: const BoxConstraints(minWidth: 32, minHeight: 32),
              padding: EdgeInsets.zero,
            ),
        ],
      ),
    );
  }
}

class AppErrorStateCard extends StatelessWidget {
  final AppErrorTone tone;
  final String title;
  final String message;
  final String? code;
  final String retryLabel;
  final VoidCallback? onRetry;

  const AppErrorStateCard({
    super.key,
    required this.tone,
    required this.title,
    required this.message,
    this.code,
    this.retryLabel = 'Retry',
    this.onRetry,
  });

  @override
  Widget build(BuildContext context) {
    final style = AppErrorStyle.of(tone);
    return Center(
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 420),
        child: Card(
          elevation: 0,
          margin: const EdgeInsets.all(AppSpacing.lg),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(AppRadius.lg),
            side: BorderSide(color: style.accent.withValues(alpha: 0.28)),
          ),
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.xl),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Container(
                  width: 56,
                  height: 56,
                  decoration: BoxDecoration(
                    color: style.background,
                    shape: BoxShape.circle,
                  ),
                  child: Icon(style.icon, size: 28, color: style.accent),
                ),
                const SizedBox(height: AppSpacing.md),
                Text(
                  title,
                  style: AppTypography.titleMedium,
                  textAlign: TextAlign.center,
                ),
                const SizedBox(height: AppSpacing.xs + 2),
                Text(
                  message,
                  style: AppTypography.bodyMedium.copyWith(color: context.textSecondaryColor),
                  textAlign: TextAlign.center,
                ),
                if (code != null && code!.isNotEmpty) ...[
                  const SizedBox(height: AppSpacing.sm),
                  _ErrorCodePill(code: code!, accent: style.accent),
                ],
                if (onRetry != null) ...[
                  const SizedBox(height: AppSpacing.lg),
                  ElevatedButton.icon(
                    style: ElevatedButton.styleFrom(
                      backgroundColor: style.accent,
                      foregroundColor: Colors.white,
                      minimumSize: const Size(140, 44),
                    ),
                    onPressed: onRetry,
                    icon: const Icon(Icons.refresh_rounded, size: 18),
                    label: Text(retryLabel),
                  ),
                ],
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class AppFeedback {
  static void showError(
    BuildContext context, {
    required AppErrorTone tone,
    required String title,
    required String message,
    String? code,
    String? actionLabel,
    VoidCallback? onAction,
  }) {
    final style = AppErrorStyle.of(tone);
    final messenger = ScaffoldMessenger.maybeOf(context);
    if (messenger == null) return;

    messenger.hideCurrentSnackBar();
    messenger.showSnackBar(
      SnackBar(
        behavior: SnackBarBehavior.floating,
        backgroundColor: context.surfaceColor,
        elevation: 4,
        margin: const EdgeInsets.all(AppSpacing.lg),
        padding: const EdgeInsets.symmetric(horizontal: AppSpacing.md, vertical: AppSpacing.md),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(AppRadius.md),
          side: BorderSide(color: style.accent.withValues(alpha: 0.45), width: 1.2),
        ),
        duration: const Duration(seconds: 5),
        content: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(
              padding: const EdgeInsets.all(6),
              decoration: BoxDecoration(
                color: style.background,
                borderRadius: BorderRadius.circular(AppRadius.sm),
              ),
              child: Icon(style.icon, color: style.accent, size: 20),
            ),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Wrap(
                    spacing: AppSpacing.sm,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      Text(
                        title,
                        style: AppTypography.titleSmall.copyWith(color: style.accent),
                      ),
                      if (code != null && code.isNotEmpty) _ErrorCodePill(code: code, accent: style.accent),
                    ],
                  ),
                  const SizedBox(height: 2),
                  Text(
                    message,
                    style: AppTypography.bodySmall.copyWith(
                      color: context.textPrimaryColor,
                      height: 1.35,
                    ),
                    maxLines: 3,
                    overflow: TextOverflow.ellipsis,
                  ),
                ],
              ),
            ),
            if (actionLabel != null && onAction != null)
              TextButton(
                style: TextButton.styleFrom(foregroundColor: style.accent),
                onPressed: () {
                  messenger.hideCurrentSnackBar();
                  onAction();
                },
                child: Text(actionLabel, style: const TextStyle(fontWeight: FontWeight.bold)),
              ),
          ],
        ),
      ),
    );
  }
}

class _ErrorCodePill extends StatelessWidget {
  final String code;
  final Color accent;

  const _ErrorCodePill({required this.code, required this.accent});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
      decoration: BoxDecoration(
        color: accent.withValues(alpha: 0.12),
        borderRadius: BorderRadius.circular(AppRadius.pill),
      ),
      child: Text(
        code,
        style: TextStyle(
          fontSize: 10,
          fontWeight: FontWeight.w600,
          color: accent,
        ),
      ),
    );
  }
}
