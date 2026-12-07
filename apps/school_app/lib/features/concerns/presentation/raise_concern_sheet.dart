import 'dart:io';

import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';
import '../state/concern_providers.dart';

class RaiseConcernSheet extends ConsumerStatefulWidget {
  final List<Map<String, dynamic>> children;
  const RaiseConcernSheet({super.key, this.children = const []});

  @override
  ConsumerState<RaiseConcernSheet> createState() => _RaiseConcernSheetState();
}

class _RaiseConcernSheetState extends ConsumerState<RaiseConcernSheet> {
  final _formKey = GlobalKey<FormState>();
  final _subjectCtrl = TextEditingController();
  final _descCtrl = TextEditingController();

  String _recipientType = 'ClassTeacher';
  String _category = 'Academic';
  String _priority = 'Normal';
  String? _selectedStudentId;
  String? _selectedSectionId;
  bool _isAnonymous = false;
  bool _callbackRequested = false;
  String _callbackMode = 'PhoneCall';
  String _preferredSlot = 'Morning (9-12 PM)';
  final List<String> _attachmentUrls = [];
  bool _uploading = false;
  bool _submitting = false;

  static const _categories = [
    'Academic',
    'Attendance',
    'Fees',
    'Transport',
    'Safety',
    'Facilities',
    'Other',
  ];

  static const _slots = [
    'Morning (9-12 PM)',
    'Afternoon (12-3 PM)',
    'Anytime',
  ];

  @override
  void initState() {
    super.initState();
    if (widget.children.isNotEmpty) {
      final first = widget.children.first;
      _selectedStudentId = childIdOf(first);
      _selectedSectionId = first['sectionId']?.toString();
    }
  }

  @override
  void dispose() {
    _subjectCtrl.dispose();
    _descCtrl.dispose();
    super.dispose();
  }

  Future<void> _pickAttachment() async {
    final result = await FilePicker.platform.pickFiles(
      type: FileType.custom,
      allowedExtensions: ['pdf', 'png', 'jpg', 'jpeg'],
      withData: true,
    );
    if (result == null || result.files.isEmpty) return;

    final file = result.files.first;
    final bytes = file.bytes ?? (file.path != null ? await File(file.path!).readAsBytes() : null);
    if (bytes == null) return;

    setState(() => _uploading = true);
    try {
      final api = ref.read(apiClientProvider);
      final uploaded = await api.uploadConcernAttachment(bytes, file.name);
      final url = uploaded['url']?.toString();
      if (url != null && url.isNotEmpty && mounted) {
        setState(() => _attachmentUrls.add(url));
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Attachment upload failed: $e'), backgroundColor: AppColors.error),
        );
      }
    } finally {
      if (mounted) setState(() => _uploading = false);
    }
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() => _submitting = true);

    try {
      final payload = <String, dynamic>{
        'recipientType': _recipientType,
        'category': _category,
        'priority': _priority,
        'subject': _subjectCtrl.text.trim(),
        'description': _descCtrl.text.trim(),
        'isAnonymous': _isAnonymous,
        'callbackRequested': _callbackRequested,
        if (!_isAnonymous && _selectedStudentId != null && _selectedStudentId!.isNotEmpty)
          'studentId': _selectedStudentId,
        if (_selectedSectionId != null && _selectedSectionId!.isNotEmpty)
          'sectionId': _selectedSectionId,
        if (_callbackRequested) 'callbackMode': _callbackMode,
        if (_callbackRequested) 'preferredCallbackSlot': _preferredSlot,
        if (_attachmentUrls.isNotEmpty) 'attachmentUrls': _attachmentUrls,
      };

      final sentOnline = await ref.read(concernsProvider.notifier).submitConcern(payload);
      if (!mounted) return;
      Navigator.of(context).pop(true);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            sentOnline
                ? 'Concern submitted successfully.'
                : 'Offline: concern queued and will sync automatically.',
          ),
          backgroundColor: sentOnline ? AppColors.success : AppColors.warning,
        ),
      );
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to submit concern: $e'), backgroundColor: AppColors.error),
        );
      }
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final auth = ref.watch(authProvider);

    return SafeArea(
      child: Padding(
        padding: EdgeInsets.only(
          left: 20,
          right: 20,
          top: 16,
          bottom: MediaQuery.of(context).viewInsets.bottom + 20,
        ),
        child: Form(
          key: _formKey,
          child: SingleChildScrollView(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                Row(
                  children: [
                    Expanded(
                      child: Text(l10n.raiseConcern, style: AppTypography.h2),
                    ),
                    IconButton(
                      onPressed: () => Navigator.of(context).pop(),
                      icon: const Icon(Icons.close),
                    ),
                  ],
                ),
                const SizedBox(height: 12),
                Text(l10n.recipientLabel, style: AppTypography.label),
                const SizedBox(height: 8),
                SegmentedButton<String>(
                  segments: [
                    ButtonSegment(value: 'ClassTeacher', label: Text(l10n.recipientClassTeacher)),
                    ButtonSegment(value: 'Principal', label: Text(l10n.recipientPrincipal)),
                    ButtonSegment(value: 'SchoolOffice', label: Text(l10n.recipientSchoolOffice)),
                  ],
                  selected: {_recipientType},
                  onSelectionChanged: (s) => setState(() => _recipientType = s.first),
                ),
                const SizedBox(height: 12),
                SwitchListTile.adaptive(
                  contentPadding: EdgeInsets.zero,
                  title: Text(l10n.submitAnonymously),
                  subtitle: Text(
                    l10n.anonymousHint,
                    style: AppTypography.caption.copyWith(color: AppColors.textSecondary),
                  ),
                  value: _isAnonymous,
                  onChanged: (v) => setState(() => _isAnonymous = v),
                ),
                if (widget.children.isNotEmpty && !_isAnonymous) ...[
                  const SizedBox(height: 8),
                  DropdownButtonFormField<String>(
                    initialValue: _selectedStudentId,
                    decoration: const InputDecoration(
                      labelText: 'Student',
                      border: OutlineInputBorder(),
                    ),
                    items: widget.children.map((c) {
                      final id = childIdOf(c);
                      return DropdownMenuItem(value: id, child: Text(childNameOf(c)));
                    }).toList(),
                    onChanged: (val) {
                      final match = widget.children.where((c) => childIdOf(c) == val).firstOrNull;
                      setState(() {
                        _selectedStudentId = val;
                        _selectedSectionId = match?['sectionId']?.toString();
                      });
                    },
                  ),
                ],
                if (_isAnonymous && _recipientType == 'ClassTeacher' && widget.children.isNotEmpty) ...[
                  const SizedBox(height: 8),
                  DropdownButtonFormField<String>(
                    initialValue: _selectedSectionId,
                    decoration: const InputDecoration(
                      labelText: 'Class / Section (for routing only; identity hidden)',
                      border: OutlineInputBorder(),
                    ),
                    items: widget.children
                        .where((c) => (c['sectionId']?.toString() ?? '').isNotEmpty)
                        .map((c) => DropdownMenuItem(
                              value: c['sectionId'].toString(),
                              child: Text((c['className'] ?? 'Section').toString()),
                            ))
                        .toList(),
                    onChanged: (val) => setState(() => _selectedSectionId = val),
                  ),
                ],
                const SizedBox(height: 12),
                Text(l10n.categoryLabel, style: AppTypography.label),
                const SizedBox(height: 8),
                Wrap(
                  spacing: 8,
                  runSpacing: 6,
                  children: _categories.map((cat) {
                    return ChoiceChip(
                      label: Text(cat),
                      selected: _category == cat,
                      onSelected: (_) => setState(() => _category = cat),
                    );
                  }).toList(),
                ),
                const SizedBox(height: 12),
                Row(
                  children: [
                    Text('${l10n.priorityLabel}: ', style: AppTypography.label),
                    const SizedBox(width: 8),
                    ChoiceChip(
                      label: Text(l10n.priorityNormal),
                      selected: _priority == 'Normal',
                      onSelected: (_) => setState(() => _priority = 'Normal'),
                    ),
                    const SizedBox(width: 8),
                    ChoiceChip(
                      label: Text(l10n.priorityUrgent),
                      selected: _priority == 'Urgent',
                      selectedColor: AppColors.error.withValues(alpha: 0.18),
                      onSelected: (_) => setState(() => _priority = 'Urgent'),
                    ),
                  ],
                ),
                const SizedBox(height: 12),
                TextFormField(
                  controller: _subjectCtrl,
                  maxLength: 160,
                  decoration: InputDecoration(
                    labelText: l10n.concernSubject,
                    border: const OutlineInputBorder(),
                  ),
                  validator: (v) => (v == null || v.trim().isEmpty) ? 'Subject is required' : null,
                ),
                const SizedBox(height: 10),
                TextFormField(
                  controller: _descCtrl,
                  maxLines: 4,
                  maxLength: 2000,
                  decoration: InputDecoration(
                    labelText: l10n.concernDescription,
                    border: const OutlineInputBorder(),
                    alignLabelWithHint: true,
                  ),
                  validator: (v) => (v == null || v.trim().isEmpty) ? 'Description is required' : null,
                ),
                const SizedBox(height: 8),
                SwitchListTile.adaptive(
                  contentPadding: EdgeInsets.zero,
                  title: Text(l10n.requestCallback),
                  value: _callbackRequested,
                  onChanged: (v) => setState(() => _callbackRequested = v),
                ),
                if (_callbackRequested) ...[
                  const SizedBox(height: 6),
                  SegmentedButton<String>(
                    segments: [
                      ButtonSegment(value: 'PhoneCall', label: Text(l10n.callbackModePhone)),
                      ButtonSegment(value: 'InPersonVisit', label: Text(l10n.callbackModeVisit)),
                    ],
                    selected: {_callbackMode},
                    onSelectionChanged: (s) => setState(() => _callbackMode = s.first),
                  ),
                  const SizedBox(height: 10),
                  DropdownButtonFormField<String>(
                    initialValue: _preferredSlot,
                    decoration: InputDecoration(
                      labelText: l10n.preferredSlotLabel,
                      border: const OutlineInputBorder(),
                    ),
                    items: _slots.map((s) => DropdownMenuItem(value: s, child: Text(s))).toList(),
                    onChanged: (val) => setState(() => _preferredSlot = val ?? _preferredSlot),
                  ),
                ],
                const SizedBox(height: 12),
                if (!auth.isDemoMode) ...[
                  Row(
                    children: [
                      OutlinedButton.icon(
                        onPressed: _uploading ? null : _pickAttachment,
                        icon: _uploading
                            ? const SizedBox(
                                width: 16,
                                height: 16,
                                child: CircularProgressIndicator(strokeWidth: 2),
                              )
                            : const Icon(Icons.attach_file),
                        label: const Text('Attach Photo / PDF'),
                      ),
                      const SizedBox(width: 12),
                      if (_attachmentUrls.isNotEmpty)
                        Text('${_attachmentUrls.length} file(s) attached', style: AppTypography.caption),
                    ],
                  ),
                  const SizedBox(height: 4),
                  Text(
                    l10n.offlineAttachmentNote,
                    style: AppTypography.caption.copyWith(color: AppColors.textSecondary),
                  ),
                ],
                const SizedBox(height: 16),
                SizedBox(
                  width: double.infinity,
                  child: FilledButton.icon(
                    onPressed: _submitting ? null : _submit,
                    icon: _submitting
                        ? const SizedBox(
                            width: 16,
                            height: 16,
                            child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                          )
                        : const Icon(Icons.send),
                    label: Text(l10n.raiseConcern),
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
