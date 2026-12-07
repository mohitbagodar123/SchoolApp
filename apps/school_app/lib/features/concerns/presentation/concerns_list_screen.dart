import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../state/concern_providers.dart';
import 'raise_concern_sheet.dart';

class ConcernsListScreen extends ConsumerStatefulWidget {
  const ConcernsListScreen({super.key});

  @override
  ConsumerState<ConcernsListScreen> createState() => _ConcernsListScreenState();
}

class _ConcernsListScreenState extends ConsumerState<ConcernsListScreen> {
  String _statusFilter = 'All';
  int _staffTab = 0; // 0: All/Assigned, 1: Escalated, 2: Callbacks
  List<Map<String, dynamic>> _parentChildren = [];

  @override
  void initState() {
    super.initState();
    _loadChildrenIfParent();
  }

  Future<void> _loadChildrenIfParent() async {
    final auth = ref.read(authProvider);
    if (!auth.isParent || auth.isDemoMode) return;
    try {
      final api = ref.read(apiClientProvider);
      final list = await api.getLinkedChildren(auth.mobile ?? '');
      if (mounted) {
        setState(() {
          _parentChildren = list
              .whereType<Map>()
              .map((e) => Map<String, dynamic>.from(e))
              .toList();
        });
      }
    } catch (_) {}
  }

  void _reload() {
    final auth = ref.read(authProvider);
    ref.read(concernsProvider.notifier).load(
          status: _statusFilter == 'All' ? null : _statusFilter,
          escalatedOnly: !auth.isParent && _staffTab == 1,
          callbackRequestedOnly: !auth.isParent && _staffTab == 2,
        );
  }

  Future<void> _openRaiseSheet() async {
    final created = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      builder: (_) => RaiseConcernSheet(children: _parentChildren),
    );
    if (created == true && mounted) {
      _reload();
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final auth = ref.watch(authProvider);
    final state = ref.watch(concernsProvider);
    final isParent = auth.isParent;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.concernsTitle),
        actions: [
          if (state.pendingOfflinePayloads.isNotEmpty)
            TextButton.icon(
              onPressed: state.syncing
                  ? null
                  : () => ref.read(concernsProvider.notifier).syncPendingConcerns(),
              icon: const Icon(Icons.sync),
              label: Text('Sync (${state.pendingOfflinePayloads.length})'),
            ),
          IconButton(
            tooltip: 'Refresh',
            onPressed: _reload,
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      floatingActionButton: isParent
          ? FloatingActionButton.extended(
              onPressed: _openRaiseSheet,
              icon: const Icon(Icons.add_comment_outlined),
              label: Text(l10n.raiseConcern),
            )
          : null,
      body: Column(
        children: [
          if (!isParent)
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 12, 16, 4),
              child: SegmentedButton<int>(
                segments: const [
                  ButtonSegment(value: 0, label: Text('Assigned / All')),
                  ButtonSegment(value: 1, label: Text('Escalated')),
                  ButtonSegment(value: 2, label: Text('Callbacks')),
                ],
                selected: {_staffTab},
                onSelectionChanged: (s) {
                  setState(() => _staffTab = s.first);
                  _reload();
                },
              ),
            ),
          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
            child: Row(
              children: ['All', 'Open', 'InProgress', 'Resolved', 'Closed'].map((status) {
                return Padding(
                  padding: const EdgeInsets.only(right: 8),
                  child: ChoiceChip(
                    label: Text(status),
                    selected: _statusFilter == status,
                    onSelected: (_) {
                      setState(() => _statusFilter = status);
                      _reload();
                    },
                  ),
                );
              }).toList(),
            ),
          ),
          if (state.loading) const LinearProgressIndicator(),
          Expanded(
            child: RefreshIndicator(
              onRefresh: () async => _reload(),
              child: state.concerns.isEmpty
                  ? ListView(
                      children: [
                        const SizedBox(height: 80),
                        Icon(Icons.support_agent_outlined, size: 56, color: AppColors.textSecondary),
                        const SizedBox(height: 12),
                        Center(
                          child: Text(
                            isParent
                                ? 'No concerns yet. Tap "${l10n.raiseConcern}" to contact staff or Principal.'
                                : 'No concerns matching current filters.',
                            style: AppTypography.bodyMedium.copyWith(color: AppColors.textSecondary),
                            textAlign: TextAlign.center,
                          ),
                        ),
                      ],
                    )
                  : ListView.separated(
                      padding: const EdgeInsets.fromLTRB(16, 8, 16, 96),
                      itemCount: state.concerns.length,
                      separatorBuilder: (_, __) => const SizedBox(height: 10),
                      itemBuilder: (context, index) {
                        final item = state.concerns[index];
                        return _ConcernCard(
                          item: item,
                          isParent: isParent,
                          onTap: item.isPendingOffline
                              ? null
                              : () => context.push('/concerns/${item.id}'),
                        );
                      },
                    ),
            ),
          ),
        ],
      ),
    );
  }
}

class _ConcernCard extends StatelessWidget {
  final ConcernSummary item;
  final bool isParent;
  final VoidCallback? onTap;

  const _ConcernCard({
    required this.item,
    required this.isParent,
    this.onTap,
  });

  Color _statusColor(String status) => switch (status) {
        'Open' => AppColors.warning,
        'InProgress' => AppColors.primary,
        'Resolved' => AppColors.success,
        _ => AppColors.textSecondary,
      };

  @override
  Widget build(BuildContext context) {
    final statusColor = _statusColor(item.status);
    return Card(
      child: InkWell(
        borderRadius: BorderRadius.circular(12),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Text(
                    item.ticketNumber,
                    style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.w700),
                  ),
                  const SizedBox(width: 8),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                    decoration: BoxDecoration(
                      color: statusColor.withValues(alpha: 0.14),
                      borderRadius: BorderRadius.circular(12),
                    ),
                    child: Text(
                      item.isPendingOffline ? 'Queued Offline' : item.status,
                      style: AppTypography.bodySmall.copyWith(color: statusColor, fontWeight: FontWeight.w600),
                    ),
                  ),
                  if (item.isEscalated) ...[
                    const SizedBox(width: 6),
                    const Icon(Icons.priority_high, size: 16, color: AppColors.error),
                  ],
                  const Spacer(),
                  Chip(
                    label: Text(item.category, style: AppTypography.bodySmall),
                    visualDensity: VisualDensity.compact,
                    materialTapTargetSize: MaterialTapTargetSize.shrinkWrap,
                  ),
                ],
              ),
              const SizedBox(height: 8),
              Text(item.subject, style: AppTypography.titleMedium),
              const SizedBox(height: 4),
              Text(
                item.descriptionPreview,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: AppTypography.bodyMedium.copyWith(color: AppColors.textSecondary),
              ),
              const SizedBox(height: 10),
              Wrap(
                spacing: 12,
                runSpacing: 4,
                crossAxisAlignment: WrapCrossAlignment.center,
                children: [
                  Text('To: ${item.recipientType}', style: AppTypography.bodySmall),
                  if (!isParent) Text('From: ${item.parentDisplayName}', style: AppTypography.bodySmall),
                  if (item.studentName != null) Text('Student: ${item.studentName}', style: AppTypography.bodySmall),
                  if (item.callbackRequested)
                    Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        const Icon(Icons.phone_callback, size: 14, color: AppColors.primary),
                        const SizedBox(width: 4),
                        Text(
                          item.callbackScheduledAt != null ? 'Callback Scheduled' : 'Callback Requested',
                          style: AppTypography.bodySmall.copyWith(color: AppColors.primary),
                        ),
                      ],
                    ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}
