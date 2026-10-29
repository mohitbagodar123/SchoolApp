import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class InboxMessageItem {
  final String id;
  final String title;
  final String body;
  final String type;
  final bool isCritical;
  final bool requiresAction;
  final DateTime sentAt;
  bool isRead;
  bool isAcknowledged;

  InboxMessageItem({
    required this.id,
    required this.title,
    required this.body,
    required this.type,
    this.isCritical = false,
    this.requiresAction = false,
    required this.sentAt,
    this.isRead = false,
    this.isAcknowledged = false,
  });
}

class InboxScreen extends StatefulWidget {
  const InboxScreen({super.key});

  @override
  State<InboxScreen> createState() => _InboxScreenState();
}

class _InboxScreenState extends State<InboxScreen> {
  final List<InboxMessageItem> _messages = [
    InboxMessageItem(
      id: 'm-1',
      title: 'Absence Alert: Aarav Sharma',
      body: 'Your ward Aarav Sharma (Class 10A) was marked absent today at 08:30 AM. If this is an error, please contact the class teacher immediately.',
      type: 'AbsenceAlert',
      isCritical: true,
      requiresAction: false,
      sentAt: DateTime.now().subtract(const Duration(hours: 2)),
      isRead: false,
    ),
    InboxMessageItem(
      id: 'm-2',
      title: 'Term 1 Parent-Teacher Meeting (PTM) Notice',
      body: 'Dear Parents, PTM will be held on Saturday from 9:30 AM to 1:00 PM to review report cards. Please acknowledge your attendance.',
      type: 'Circular',
      isCritical: false,
      requiresAction: true,
      sentAt: DateTime.now().subtract(const Duration(days: 1)),
      isRead: true,
      isAcknowledged: false,
    ),
    InboxMessageItem(
      id: 'm-3',
      title: 'Annual Sports Day 2026 Participation',
      body: 'Annual sports day trials begin next week for Track and Field events. Interested students may register with their physical education instructors.',
      type: 'Circular',
      isCritical: false,
      requiresAction: false,
      sentAt: DateTime.now().subtract(const Duration(days: 3)),
      isRead: true,
      isAcknowledged: true,
    ),
  ];

  String _filter = 'All'; // All, Unread, Action Required

  List<InboxMessageItem> get _filteredMessages {
    if (_filter == 'Unread') {
      return _messages.where((m) => !m.isRead).toList();
    }
    if (_filter == 'Action Required') {
      return _messages.where((m) => m.requiresAction && !m.isAcknowledged).toList();
    }
    return _messages;
  }

  void _acknowledge(InboxMessageItem msg) {
    setState(() {
      msg.isAcknowledged = true;
      msg.isRead = true;
    });

    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text('Receipt acknowledged and recorded on server.'),
        backgroundColor: AppColors.success,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(l10n.inboxTab, style: AppTypography.titleMedium),
      ),
      body: Column(
        children: [
          // Filter Chips
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
            color: AppColors.surface,
            child: Row(
              children: [
                _buildFilterChip('All', 'All (${_messages.length})'),
                const SizedBox(width: 8),
                _buildFilterChip('Unread', 'Unread (${_messages.where((m) => !m.isRead).length})'),
                const SizedBox(width: 8),
                _buildFilterChip('Action Required', 'Action Required'),
              ],
            ),
          ),
          const Divider(height: 1, color: AppColors.border),

          // Message List
          Expanded(
            child: _filteredMessages.isEmpty
                ? Center(
                    child: Text(
                      l10n.isHindi ? 'कोई संदेश नहीं मिला' : 'No messages in this folder',
                      style: AppTypography.bodySmall,
                    ),
                  )
                : ListView.separated(
                    padding: const EdgeInsets.all(16),
                    itemCount: _filteredMessages.length,
                    separatorBuilder: (_, __) => const SizedBox(height: 12),
                    itemBuilder: (context, index) {
                      final msg = _filteredMessages[index];

                      return Card(
                        elevation: 0,
                        shape: RoundedRectangleBorder(
                          borderRadius: BorderRadius.circular(16),
                          side: BorderSide(
                            color: msg.isCritical
                                ? AppColors.error.withOpacity(0.5)
                                : (!msg.isRead ? AppColors.primary.withOpacity(0.5) : AppColors.border),
                            width: !msg.isRead ? 1.5 : 1,
                          ),
                        ),
                        color: msg.isCritical
                            ? AppColors.error.withOpacity(0.03)
                            : (!msg.isRead ? AppColors.primary.withOpacity(0.02) : AppColors.surface),
                        child: Padding(
                          padding: const EdgeInsets.all(16),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Row(
                                children: [
                                  if (msg.isCritical)
                                    Container(
                                      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                                      margin: const EdgeInsets.only(right: 8),
                                      decoration: BoxDecoration(
                                        color: AppColors.error,
                                        borderRadius: BorderRadius.circular(6),
                                      ),
                                      child: const Text('CRITICAL', style: TextStyle(color: Colors.white, fontSize: 10, fontWeight: FontWeight.bold)),
                                    ),
                                  Container(
                                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                                    decoration: BoxDecoration(
                                      color: AppColors.primary.withOpacity(0.1),
                                      borderRadius: BorderRadius.circular(6),
                                    ),
                                    child: Text(msg.type, style: AppTypography.bodySmall.copyWith(fontSize: 11, color: AppColors.primary)),
                                  ),
                                  const Spacer(),
                                  Text(
                                    '${msg.sentAt.hour}:${msg.sentAt.minute.toString().padLeft(2, '0')}',
                                    style: AppTypography.bodySmall.copyWith(color: AppColors.textMuted),
                                  ),
                                ],
                              ),
                              const SizedBox(height: 8),
                              Text(msg.title, style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold)),
                              const SizedBox(height: 6),
                              Text(msg.body, style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary, height: 1.4)),
                              if (msg.requiresAction) ...[
                                const SizedBox(height: 12),
                                const Divider(height: 1, color: AppColors.border),
                                const SizedBox(height: 8),
                                Row(
                                  mainAxisAlignment: MainAxisAlignment.end,
                                  children: [
                                    if (!msg.isAcknowledged)
                                      FilledButton.icon(
                                        onPressed: () => _acknowledge(msg),
                                        style: FilledButton.styleFrom(
                                          backgroundColor: AppColors.primary,
                                          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                                          padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                                        ),
                                        icon: const Icon(Icons.check, size: 16),
                                        label: Text(l10n.isHindi ? 'स्वीकार करें' : 'Acknowledge Receipt'),
                                      )
                                    else
                                      Row(
                                        children: [
                                          const Icon(Icons.verified, size: 16, color: AppColors.success),
                                          const SizedBox(width: 4),
                                          Text(
                                            l10n.isHindi ? 'स्वीकृत' : 'Acknowledged',
                                            style: AppTypography.bodySmall.copyWith(color: AppColors.success, fontWeight: FontWeight.bold),
                                          ),
                                        ],
                                      ),
                                  ],
                                ),
                              ],
                            ],
                          ),
                        ),
                      );
                    },
                  ),
          ),
        ],
      ),
    );
  }

  Widget _buildFilterChip(String key, String label) {
    final isSelected = _filter == key;
    return ChoiceChip(
      selected: isSelected,
      label: Text(label),
      selectedColor: AppColors.primary.withOpacity(0.15),
      labelStyle: TextStyle(
        color: isSelected ? AppColors.primary : AppColors.textSecondary,
        fontWeight: isSelected ? FontWeight.bold : FontWeight.normal,
        fontSize: 12,
      ),
      onSelected: (_) => setState(() => _filter = key),
    );
  }
}
