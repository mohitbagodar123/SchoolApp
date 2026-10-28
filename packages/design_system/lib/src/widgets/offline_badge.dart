import 'package:flutter/material.dart';
import '../theme/app_colors.dart';
import '../theme/app_typography.dart';

class OfflineBadge extends StatelessWidget {
  final int pendingSyncCount;
  final bool isOffline;
  final VoidCallback? onSyncTap;

  const OfflineBadge({
    super.key,
    required this.pendingSyncCount,
    required this.isOffline,
    this.onSyncTap,
  });

  @override
  Widget build(BuildContext context) {
    if (!isOffline && pendingSyncCount == 0) {
      return const SizedBox.shrink();
    }

    final color = isOffline ? AppColors.offline : AppColors.warning;
    final text = isOffline
        ? 'Offline Mode'
        : '$pendingSyncCount unsynced';

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
      decoration: BoxDecoration(
        color: color.withOpacity(0.12),
        borderRadius: BorderRadius.circular(16),
        border: Border.Border.all(color: color.withOpacity(0.4)),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(
            isOffline ? Icons.cloud_off_rounded : Icons.sync_rounded,
            size: 14,
            color: color,
          ),
          const SizedBox(width: 6),
          Text(
            text,
            style: AppTypography.bodySmall.copyWith(
              color: color,
              fontWeight: FontWeight.w600,
            ),
          ),
          if (!isOffline && pendingSyncCount > 0 && onSyncTap != null) ...[
            const SizedBox(width: 6),
            InkWell(
              onTap: onSyncTap,
              child: const Icon(Icons.refresh, size: 14, color: AppColors.warning),
            )
          ]
        ],
      ),
    );
  }
}
