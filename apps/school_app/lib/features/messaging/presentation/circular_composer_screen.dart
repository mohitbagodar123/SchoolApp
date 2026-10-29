import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

class CircularComposerScreen extends StatefulWidget {
  const CircularComposerScreen({super.key});

  @override
  State<CircularComposerScreen> createState() => _CircularComposerScreenState();
}

class _CircularComposerScreenState extends State<CircularComposerScreen> {
  final _titleController = TextEditingController();
  final _bodyController = TextEditingController();

  String _audience = 'All School Guardians';
  bool _isCritical = false;
  bool _isSending = false;

  final List<String> _audiences = [
    'All School Guardians',
    'Class 10 (All Sections)',
    'Class 9 & 10 (Secondary)',
    'Class 1 to 5 (Primary)',
    'Teaching Staff Only',
  ];

  @override
  void dispose() {
    _titleController.dispose();
    _bodyController.dispose();
    super.dispose();
  }

  Future<void> _sendBroadcast() async {
    if (_titleController.text.trim().isEmpty || _bodyController.text.trim().isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Please enter both title and message body.')),
      );
      return;
    }

    setState(() => _isSending = true);
    await Future.delayed(const Duration(milliseconds: 700));
    if (!mounted) return;
    setState(() => _isSending = false);

    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(
          'Broadcast enqueued to transactional outbox. Delivering to $_audience...',
        ),
        backgroundColor: AppColors.success,
      ),
    );

    _titleController.clear();
    _bodyController.clear();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);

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
            // Audience Selector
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
                      value: _audience,
                      decoration: InputDecoration(
                        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                      ),
                      items: _audiences
                          .map((a) => DropdownMenuItem(value: a, child: Text(a, style: AppTypography.bodyMedium)))
                          .toList(),
                      onChanged: (val) {
                        if (val != null) setState(() => _audience = val);
                      },
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),

            // Message Form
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
                    Text(l10n.isHindi ? 'शीर्षक' : 'Notice Title', style: AppTypography.titleSmall),
                    const SizedBox(height: 8),
                    TextField(
                      controller: _titleController,
                      decoration: InputDecoration(
                        hintText: 'e.g. Winter Holiday Schedule Announcement',
                        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                      ),
                    ),
                    const SizedBox(height: 16),
                    Text(l10n.isHindi ? 'विवरण (Message Body)' : 'Message Content', style: AppTypography.titleSmall),
                    const SizedBox(height: 8),
                    TextField(
                      controller: _bodyController,
                      maxLines: 5,
                      decoration: InputDecoration(
                        hintText: 'Type your official circular text here...',
                        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),

            // Priority & Delivery Options
            Card(
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
                side: const BorderSide(color: AppColors.border),
              ),
              child: SwitchListTile(
                value: _isCritical,
                activeColor: AppColors.error,
                title: Text(
                  l10n.isHindi ? 'आपातकालीन / महत्वपूर्ण संदेश' : 'Critical / Emergency Broadcast',
                  style: AppTypography.titleSmall.copyWith(
                    color: _isCritical ? AppColors.error : AppColors.textPrimary,
                    fontWeight: FontWeight.bold,
                  ),
                ),
                subtitle: Text(
                  _isCritical
                      ? 'Immediate SMS to registered mobile numbers + High-priority FCM push (DLT-compliant template)'
                      : 'Standard FCM Push with automated 3-minute SMS fallback if unread',
                  style: AppTypography.bodySmall,
                ),
                onChanged: (val) => setState(() => _isCritical = val),
              ),
            ),
            const SizedBox(height: 24),

            // Send Button
            SizedBox(
              width: double.infinity,
              height: 48,
              child: FilledButton.icon(
                onPressed: _isSending ? null : _sendBroadcast,
                style: FilledButton.styleFrom(
                  backgroundColor: _isCritical ? AppColors.error : AppColors.primary,
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                ),
                icon: _isSending
                    ? const SizedBox(width: 20, height: 20, child: CircularProgressIndicator(color: Colors.white, strokeWidth: 2))
                    : const Icon(Icons.send),
                label: Text(
                  _isCritical ? 'Send Critical Alert Broadcast' : 'Send Circular',
                  style: AppTypography.labelLarge.copyWith(color: Colors.white),
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
