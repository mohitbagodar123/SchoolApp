import 'dart:async';
import 'dart:typed_data';

import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';

import '../../../core/state/app_providers.dart';
import '../../../core/utils/file_download_helper.dart';
import '../state/notification_providers.dart';

class InboxScreen extends ConsumerStatefulWidget {
  const InboxScreen({super.key});

  @override
  ConsumerState<InboxScreen> createState() => _InboxScreenState();
}

class _InboxScreenState extends ConsumerState<InboxScreen> {
  String _filter = 'All'; // All, Unread, Action Required
  late final NotificationCenterNotifier _notifier;
  bool _hasUnread = false;

  @override
  void initState() {
    super.initState();
    _notifier = ref.read(notificationCenterProvider.notifier);
  }

  @override
  void dispose() {
    if (_hasUnread) {
      unawaited(_notifier.markAllAsRead());
    }
    super.dispose();
  }

  List<InboxNotification> _applyFilter(List<InboxNotification> items) {
    if (_filter == 'Unread') {
      return items.where((m) => !m.isRead).toList();
    }
    if (_filter == 'Action Required') {
      return items.where((m) => m.requiresAction && !m.isAcknowledged).toList();
    }
    return items;
  }

  Future<void> _acknowledge(InboxNotification msg) async {
    await ref.read(notificationCenterProvider.notifier).acknowledge(msg);
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text('Receipt acknowledged and recorded.'),
        backgroundColor: AppColors.success,
      ),
    );
  }

  Future<void> _openNotification(InboxNotification msg) async {
    await ref.read(notificationCenterProvider.notifier).markAsRead(msg);
    if (!mounted) return;
    final route = msg.targetRoute;
    if (route != null && route.isNotEmpty && route != '/inbox') {
      context.push(route);
    }
  }

  Future<void> _downloadAttachment(String url) async {
    final segments = url.split('/');
    final fileName = segments.isNotEmpty && segments.last.isNotEmpty ? segments.last : 'attachment';
    if (url.startsWith('demo://')) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Demo attachment: $fileName')),
      );
      return;
    }

    try {
      final bytes = Uint8List.fromList(await ref.read(apiClientProvider).downloadHomeworkAttachment(url));
      if (bytes.isEmpty) {
        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Attachment is empty or unavailable.'), backgroundColor: AppColors.error),
        );
        return;
      }
      final savedPath = await saveDownloadedBytes(fileName, bytes);
      if (!mounted || savedPath == null) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Saved $fileName'), backgroundColor: AppColors.success),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to download attachment.')),
          backgroundColor: AppColors.error,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final auth = ref.watch(authProvider);
    final notifState = ref.watch(notificationCenterProvider);
    _hasUnread = notifState.unreadCount > 0;
    final filtered = _applyFilter(notifState.items);
    final canCompose = !auth.isParent;

    return Scaffold(
      backgroundColor: context.backgroundColor,
      appBar: AppBar(
        title: Text(l10n.inboxTab, style: AppTypography.titleMedium),
        actions: [
          if (notifState.unreadCount > 0)
            TextButton.icon(
              onPressed: () => ref.read(notificationCenterProvider.notifier).markAllAsRead(),
              icon: const Icon(Icons.done_all, size: 18),
              label: Text(l10n.isHindi ? 'सभी पढ़ा' : 'Mark all read'),
            ),
          IconButton(
            tooltip: 'Refresh',
            icon: const Icon(Icons.refresh),
            onPressed: () => ref.read(notificationCenterProvider.notifier).refresh(),
          ),
        ],
      ),
      floatingActionButton: canCompose
          ? FloatingActionButton.extended(
              onPressed: () => context.go('/compose'),
              icon: const Icon(Icons.campaign_outlined),
              label: Text(l10n.isHindi ? 'सूचना भेजें' : 'Compose'),
            )
          : null,
      body: Column(
        children: [
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
            color: context.surfaceColor,
            child: SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              child: Row(
                children: [
                  _buildFilterChip('All', 'All (${notifState.items.length})'),
                  const SizedBox(width: 8),
                  _buildFilterChip('Unread', 'Unread (${notifState.unreadCount})'),
                  const SizedBox(width: 8),
                  _buildFilterChip('Action Required', 'Action Required'),
                ],
              ),
            ),
          ),
          if (notifState.isLoading) const LinearProgressIndicator(minHeight: 2),
          Expanded(
            child: RefreshIndicator(
              onRefresh: () => ref.read(notificationCenterProvider.notifier).refresh(),
              child: filtered.isEmpty
                  ? ListView(
                      children: [
                        SizedBox(height: MediaQuery.sizeOf(context).height * 0.25),
                        Center(
                          child: Column(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              const Icon(Icons.mark_email_read_outlined, size: 64, color: AppColors.textMuted),
                              const SizedBox(height: 16),
                              Text('No messages in this view', style: AppTypography.bodyMedium),
                            ],
                          ),
                        ),
                      ],
                    )
                  : ListView.separated(
                      padding: const EdgeInsets.all(16),
                      itemCount: filtered.length,
                      separatorBuilder: (_, __) => const SizedBox(height: 12),
                      itemBuilder: (context, index) => _buildMessageCard(filtered[index]),
                    ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildFilterChip(String key, String label) {
    final isSelected = _filter == key;
    final primaryColor = context.primaryColor;
    return ChoiceChip(
      label: Text(label),
      selected: isSelected,
      onSelected: (selected) {
        if (selected) setState(() => _filter = key);
      },
      selectedColor: primaryColor.withValues(alpha: 0.16),
      labelStyle: TextStyle(
        color: isSelected ? primaryColor : context.textSecondaryColor,
        fontWeight: isSelected ? FontWeight.w600 : FontWeight.normal,
        fontSize: 13,
      ),
      side: BorderSide(color: isSelected ? primaryColor : context.borderColor),
    );
  }

  String _formatTypeBadge(String raw) {
    final spaced = raw
        .replaceAll('_', ' ')
        .replaceAllMapped(RegExp(r'([a-z])([A-Z])'), (m) => '${m[1]} ${m[2]}')
        .toUpperCase();
    return spaced == 'CONCERNUPDATE' ? 'CONCERN UPDATE' : spaced;
  }

  Widget _buildMessageCard(InboxNotification msg) {
    final studentName = msg.metadata['studentName'];
    final className = msg.metadata['className'];
    final primaryColor = context.primaryColor;

    return Card(
      elevation: 0,
      color: msg.isRead ? context.surfaceColor : primaryColor.withValues(alpha: 0.05),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(
          color: msg.isCritical ? AppColors.error.withValues(alpha: 0.4) : context.borderColor,
        ),
      ),
      child: InkWell(
        borderRadius: BorderRadius.circular(16),
        onTap: () => _openNotification(msg),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  if (!msg.isRead)
                    Container(
                      width: 8,
                      height: 8,
                      margin: const EdgeInsets.only(right: 8),
                      decoration: BoxDecoration(
                        color: primaryColor,
                        shape: BoxShape.circle,
                      ),
                    ),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                    decoration: BoxDecoration(
                      color: msg.isCritical
                          ? AppColors.error.withValues(alpha: 0.14)
                          : primaryColor.withValues(alpha: 0.14),
                      borderRadius: BorderRadius.circular(6),
                    ),
                    child: Text(
                      _formatTypeBadge(msg.type),
                      style: AppTypography.bodySmall.copyWith(
                        color: msg.isCritical ? AppColors.error : primaryColor,
                        fontWeight: FontWeight.w700,
                      ),
                    ),
                  ),
                  if (studentName != null && studentName.isNotEmpty) ...[
                    const SizedBox(width: 8),
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                      decoration: BoxDecoration(
                        color: context.backgroundColor,
                        borderRadius: BorderRadius.circular(6),
                        border: Border.all(color: context.borderColor),
                      ),
                      child: Text(
                        className != null && className.isNotEmpty ? '$studentName ($className)' : studentName,
                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                      ),
                    ),
                  ],
                  const Spacer(),
                  Text(_formatTimestamp(msg.sentAt), style: AppTypography.bodySmall),
                ],
              ),
              const SizedBox(height: 10),
              Text(
                msg.title,
                style: AppTypography.titleSmall.copyWith(
                  fontWeight: msg.isRead ? FontWeight.w600 : FontWeight.bold,
                ),
              ),
              const SizedBox(height: 6),
              Text(msg.body, style: AppTypography.bodyMedium),
              if (msg.attachments.isNotEmpty) ...[
                const SizedBox(height: 10),
                Wrap(
                  spacing: 8,
                  runSpacing: 6,
                  children: msg.attachments.map((url) {
                    final fileName = url.split('/').lastOrNull ?? 'attachment';
                    return ActionChip(
                      avatar: const Icon(Icons.download_outlined, size: 16, color: AppColors.primary),
                      label: Text(fileName.isEmpty ? 'Attachment' : fileName, overflow: TextOverflow.ellipsis),
                      onPressed: () => _downloadAttachment(url),
                    );
                  }).toList(),
                ),
              ],
              if (msg.requiresAction || (msg.targetRoute != null && msg.targetRoute != '/inbox')) ...[
                const SizedBox(height: 12),
                Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    if (msg.requiresAction && !msg.isAcknowledged)
                      ElevatedButton.icon(
                        onPressed: () => _acknowledge(msg),
                        icon: const Icon(Icons.check_circle_outline, size: 16),
                        label: const Text('Acknowledge'),
                        style: ElevatedButton.styleFrom(
                          backgroundColor: AppColors.primary,
                          foregroundColor: Colors.white,
                          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
                          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                        ),
                      )
                    else if (msg.requiresAction && msg.isAcknowledged)
                      Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          const Icon(Icons.verified, color: AppColors.success, size: 18),
                          const SizedBox(width: 6),
                          Text(
                            'Acknowledged',
                            style: AppTypography.labelLarge.copyWith(
                              color: AppColors.success,
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                        ],
                      ),
                    if (msg.targetRoute != null && msg.targetRoute!.isNotEmpty && msg.targetRoute != '/inbox')
                      TextButton.icon(
                        onPressed: () => _openNotification(msg),
                        icon: const Icon(Icons.arrow_forward, size: 16),
                        label: const Text('Open'),
                      ),
                  ],
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }

  String _formatTimestamp(DateTime dt) {
    final diff = DateTime.now().difference(dt);
    if (diff.inMinutes < 1) return 'Just now';
    if (diff.inMinutes < 60) return '${diff.inMinutes}m ago';
    if (diff.inHours < 24) return '${diff.inHours}h ago';
    return '${diff.inDays}d ago';
  }
}
