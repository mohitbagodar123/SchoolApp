import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';

import '../../../core/state/app_providers.dart';

class CircularComposerScreen extends ConsumerStatefulWidget {
  const CircularComposerScreen({super.key});

  @override
  ConsumerState<CircularComposerScreen> createState() => _CircularComposerScreenState();
}

class _CircularComposerScreenState extends ConsumerState<CircularComposerScreen> {
  final _titleController = TextEditingController();
  final _bodyController = TextEditingController();
  final _targetIdController = TextEditingController();

  String _audienceKey = 'School';
  bool _isCritical = false;
  bool _requiresAction = false;
  bool _isSending = false;

  @override
  void initState() {
    super.initState();
    final isTeacher = ref.read(authProvider).isTeacher;
    if (isTeacher) {
      _audienceKey = 'Section';
    }
  }

  @override
  void dispose() {
    _titleController.dispose();
    _bodyController.dispose();
    _targetIdController.dispose();
    super.dispose();
  }

  Future<void> _sendBroadcast() async {
    final title = _titleController.text.trim();
    final body = _bodyController.text.trim();
    if (title.isEmpty || body.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Please enter both title and message body.')),
      );
      return;
    }

    String audienceType = 'School';
    String? targetRole;
    String? targetId;
    List<String>? recipientIds;

    switch (_audienceKey) {
      case 'School':
        audienceType = 'School';
      case 'Parents':
        audienceType = 'Role';
        targetRole = 'Parent';
      case 'Teachers':
        audienceType = 'Role';
        targetRole = 'Teacher';
      case 'Section':
        audienceType = 'Section';
        targetId = _targetIdController.text.trim();
        if (targetId.isEmpty) {
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(content: Text('Please enter a Section ID.')),
          );
          return;
        }
      case 'Individual':
        audienceType = 'Individual';
        final rawId = _targetIdController.text.trim();
        if (rawId.isEmpty) {
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(content: Text('Please enter a Recipient User ID.')),
          );
          return;
        }
        recipientIds = [rawId];
    }

    setState(() => _isSending = true);
    try {
      final auth = ref.read(authProvider);
      if (!auth.isDemoMode) {
        final api = ref.read(apiClientProvider);
        await api.sendNotification({
          'title': title,
          'body': body,
          'type': 'Announcement',
          'priority': _isCritical ? 'Critical' : 'Default',
          'audienceType': audienceType,
          if (targetId != null) 'targetId': targetId,
          if (recipientIds != null) 'recipientIds': recipientIds,
          if (targetRole != null) 'targetRole': targetRole,
          'requiresAction': _requiresAction,
          'targetRoute': '/inbox',
        });
      }

      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Notification dispatched to $_audienceKey.'),
          backgroundColor: AppColors.success,
        ),
      );
      _titleController.clear();
      _bodyController.clear();
      _targetIdController.clear();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(ApiErrorMapper.toUserMessage(e)),
          backgroundColor: AppColors.error,
        ),
      );
    } finally {
      if (mounted) {
        setState(() => _isSending = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final isTeacher = ref.watch(authProvider).isTeacher;

    final audienceOptions = isTeacher
        ? const [
            DropdownMenuItem(value: 'Section', child: Text('Specific Section (Parents)')),
            DropdownMenuItem(value: 'Individual', child: Text('Individual Parent / User')),
          ]
        : const [
            DropdownMenuItem(value: 'School', child: Text('Entire School (All Users)')),
            DropdownMenuItem(value: 'Parents', child: Text('All Parents / Guardians')),
            DropdownMenuItem(value: 'Teachers', child: Text('Teaching Staff Only')),
            DropdownMenuItem(value: 'Section', child: Text('Specific Section (Parents)')),
            DropdownMenuItem(value: 'Individual', child: Text('Individual User')),
          ];

    final needsTargetId = _audienceKey == 'Section' || _audienceKey == 'Individual';

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(l10n.isHindi ? 'सूचना भेजें' : 'Compose Announcement', style: AppTypography.titleMedium),
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(l10n.isHindi ? 'लक्षित प्राप्तकर्ता (Audience)' : 'Target Audience', style: AppTypography.titleSmall),
                    const SizedBox(height: 8),
                    DropdownButtonFormField<String>(
                      value: _audienceKey,
                      decoration: InputDecoration(
                        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                      ),
                      items: audienceOptions,
                      onChanged: (val) {
                        if (val != null) setState(() => _audienceKey = val);
                      },
                    ),
                    if (needsTargetId) ...[
                      const SizedBox(height: 12),
                      TextField(
                        controller: _targetIdController,
                        decoration: InputDecoration(
                          labelText: _audienceKey == 'Section' ? 'Section ID (UUID)' : 'Recipient User ID (UUID)',
                          border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('Title (max 80 chars)', style: AppTypography.titleSmall),
                    const SizedBox(height: 8),
                    TextField(
                      controller: _titleController,
                      maxLength: 80,
                      decoration: InputDecoration(
                        hintText: 'e.g., Holiday Notice / PTM Reminder',
                        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                      ),
                    ),
                    const SizedBox(height: 12),
                    Text('Message Body (max 500 chars)', style: AppTypography.titleSmall),
                    const SizedBox(height: 8),
                    TextField(
                      controller: _bodyController,
                      maxLines: 5,
                      maxLength: 500,
                      decoration: InputDecoration(
                        hintText: 'Enter announcement details...',
                        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: Column(
                children: [
                  SwitchListTile(
                    title: const Text('Critical Priority (SMS Fallback)', style: TextStyle(fontWeight: FontWeight.w600)),
                    subtitle: const Text('Bypasses bulk queue; triggers SMS if push is unacknowledged for 3 mins.'),
                    value: _isCritical,
                    activeColor: AppColors.error,
                    onChanged: (val) => setState(() => _isCritical = val),
                  ),
                  const Divider(height: 1),
                  SwitchListTile(
                    title: const Text('Require Parent/User Acknowledgement', style: TextStyle(fontWeight: FontWeight.w600)),
                    subtitle: const Text('Adds an Acknowledge button to the recipient inbox card.'),
                    value: _requiresAction,
                    activeColor: AppColors.primary,
                    onChanged: (val) => setState(() => _requiresAction = val),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 24),
            SizedBox(
              width: double.infinity,
              height: 50,
              child: ElevatedButton.icon(
                onPressed: _isSending ? null : _sendBroadcast,
                icon: _isSending
                    ? const SizedBox(
                        width: 20,
                        height: 20,
                        child: CircularProgressIndicator(color: Colors.white, strokeWidth: 2),
                      )
                    : const Icon(Icons.send_rounded),
                label: Text(_isSending ? 'Sending...' : 'Send Notification'),
                style: ElevatedButton.styleFrom(
                  backgroundColor: AppColors.primary,
                  foregroundColor: Colors.white,
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
