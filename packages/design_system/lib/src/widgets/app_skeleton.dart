import 'package:flutter/material.dart';
import 'package:skeletonizer/skeletonizer.dart';
import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';

/// Shimmering skeleton wrapper themed to Vidyalaya [AppColors].
class AppSkeleton extends StatelessWidget {
  const AppSkeleton({
    super.key,
    required this.enabled,
    required this.child,
    this.ignoreContainers = false,
  });

  final bool enabled;
  final Widget child;
  final bool ignoreContainers;

  @override
  Widget build(BuildContext context) {
    final isDark = context.isDarkMode;
    return Skeletonizer(
      enabled: enabled,
      ignoreContainers: ignoreContainers,
      effect: ShimmerEffect(
        baseColor: isDark ? AppColors.darkBorder : AppColors.divider,
        highlightColor: isDark ? AppColors.darkCard : AppColors.surface,
        duration: const Duration(milliseconds: 1200),
      ),
      textBoneBorderRadius: const TextBoneBorderRadius.fromHeightFactor(0.45),
      containersColor: context.backgroundColor,
      child: child,
    );
  }
}

/// Pre-built placeholder card for list loading states.
class AppSkeletonCard extends StatelessWidget {
  const AppSkeletonCard({super.key, this.height = 76});

  final double height;

  @override
  Widget build(BuildContext context) {
    return AppSkeleton(
      enabled: true,
      child: Container(
        height: height,
        margin: const EdgeInsets.only(bottom: AppSpacing.sm),
        padding: const EdgeInsets.all(AppSpacing.md),
        decoration: BoxDecoration(
          color: context.cardColor,
          borderRadius: BorderRadius.circular(AppRadius.md),
          border: Border.all(color: context.borderColor),
        ),
        child: Row(
          children: [
            const Bone.circle(size: 40),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisAlignment: MainAxisAlignment.center,
                children: const [
                  Bone.text(words: 2),
                  SizedBox(height: AppSpacing.xs),
                  Bone.text(words: 3, fontSize: 12),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}
