import 'package:flutter/material.dart';
import 'package:loading_animation_widget/loading_animation_widget.dart';
import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';
import '../theme/app_typography.dart';

/// Visual style for [AppLoader].
enum AppLoaderVariant {
  dotsWave,
  ring,
  inkDrop,
}

/// Standardized animated loading indicator for Vidyalaya.
class AppLoader extends StatelessWidget {
  const AppLoader({
    super.key,
    this.variant = AppLoaderVariant.dotsWave,
    this.size = 36,
    this.color,
    this.label,
  });

  /// Compact loader suitable for buttons and inline badges.
  const AppLoader.inline({
    super.key,
    this.color,
    this.size = 18,
  })  : variant = AppLoaderVariant.ring,
        label = null;

  /// Centered full-area loader with an optional status message.
  const AppLoader.page({
    super.key,
    this.label,
    this.color,
    this.size = 44,
    this.variant = AppLoaderVariant.dotsWave,
  });

  final AppLoaderVariant variant;
  final double size;
  final Color? color;
  final String? label;

  @override
  Widget build(BuildContext context) {
    final effectiveColor = color ?? AppColors.primary;
    final indicator = switch (variant) {
      AppLoaderVariant.dotsWave => LoadingAnimationWidget.staggeredDotsWave(
          color: effectiveColor,
          size: size,
        ),
      AppLoaderVariant.ring => LoadingAnimationWidget.threeArchedCircle(
          color: effectiveColor,
          size: size,
        ),
      AppLoaderVariant.inkDrop => LoadingAnimationWidget.inkDrop(
          color: effectiveColor,
          size: size,
        ),
    };

    if (label == null || label!.isEmpty) {
      return indicator;
    }

    return Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          indicator,
          const SizedBox(height: AppSpacing.md),
          Text(
            label!,
            style: AppTypography.bodyMedium,
            textAlign: TextAlign.center,
          ),
        ],
      ),
    );
  }
}
