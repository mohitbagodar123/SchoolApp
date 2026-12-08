import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';

import '../../../core/state/app_providers.dart';

class _SectionOption {
  final String id;
  final String name;

  const _SectionOption({required this.id, required this.name});
}

class _ClassOption {
  final String id;
  final String name;
  final List<_SectionOption> sections;

  const _ClassOption({
    required this.id,
    required this.name,
    required this.sections,
  });
}

class _RecipientOption {
  final String id;
  final String name;
  final String subtitle;

  const _RecipientOption({
    required this.id,
    required this.name,
    required this.subtitle,
  });

  String get searchText => '$name $subtitle'.toLowerCase();
}

class CircularComposerScreen extends ConsumerStatefulWidget {
  const CircularComposerScreen({super.key});

  @override
  ConsumerState<CircularComposerScreen> createState() => _CircularComposerScreenState();
}

class _CircularComposerScreenState extends ConsumerState<CircularComposerScreen> {
  final _formKey = GlobalKey<FormState>();
  bool _submitted = false;
  final _titleController = TextEditingController();
  final _bodyController = TextEditingController();

  String _audienceKey = 'School';
  bool _isCritical = false;
  bool _requiresAction = false;
  bool _isSending = false;
  bool _loadingTargets = false;

  List<_ClassOption> _classes = [];
  String? _selectedClassId;
  String? _selectedSectionId;

  List<_RecipientOption> _recipients = [];
  _RecipientOption? _selectedRecipient;
  TextEditingController? _recipientSearchController;

  @override
  void initState() {
    super.initState();
    final isTeacher = ref.read(authProvider).isTeacher;
    if (isTeacher) {
      _audienceKey = 'Section';
    }
    _loadTargetOptions();
  }

  @override
  void dispose() {
    _titleController.dispose();
    _bodyController.dispose();
    super.dispose();
  }

  Future<void> _loadTargetOptions() async {
    setState(() => _loadingTargets = true);
    final auth = ref.read(authProvider);

    if (auth.isDemoMode) {
      _applyDemoTargets();
      if (mounted) setState(() => _loadingTargets = false);
      return;
    }

    try {
      final api = ref.read(apiClientProvider);
      final results = await Future.wait([
        api.getAcademicClasses(),
        api.getStaffList(),
        api.searchStudents(),
      ]);

      final classes = _parseClasses(results[0]);
      final recipients = <_RecipientOption>[
        ..._parseStaffRecipients(results[1]),
        ..._parseStudentRecipients(results[2]),
      ];

      if (!mounted) return;
      setState(() {
        _classes = classes;
        if (_classes.isNotEmpty) {
          _selectedClassId = _classes.first.id;
          if (_classes.first.sections.isNotEmpty) {
            _selectedSectionId = _classes.first.sections.first.id;
          }
        }
        _recipients = recipients;
        _loadingTargets = false;
      });
    } catch (_) {
      if (!mounted) return;
      _applyDemoTargets();
      setState(() => _loadingTargets = false);
    }
  }

  void _applyDemoTargets() {
    _classes = const [
      _ClassOption(
        id: '01918342-1234-7000-8000-000000000001',
        name: 'Class 10',
        sections: [
          _SectionOption(id: '01918342-1234-7000-8000-000000000004', name: 'Section A'),
          _SectionOption(id: '01918342-1234-7000-8000-000000000005', name: 'Section B'),
        ],
      ),
      _ClassOption(
        id: '01918342-1234-7000-8000-000000000002',
        name: 'Class 9',
        sections: [
          _SectionOption(id: '01918342-1234-7000-8000-000000000006', name: 'Section A'),
        ],
      ),
    ];
    _selectedClassId = _classes.first.id;
    _selectedSectionId = _classes.first.sections.first.id;
    _recipients = const [
      _RecipientOption(
        id: '01918342-1234-7000-8000-000000000020',
        name: 'Rajesh Sharma',
        subtitle: 'Teacher • Mathematics',
      ),
      _RecipientOption(
        id: '01918342-1234-7000-8000-000000000021',
        name: 'Sunita Verma',
        subtitle: 'Teacher • Science',
      ),
      _RecipientOption(
        id: '01918342-1234-7000-8000-000000000040',
        name: 'Aarav Sharma',
        subtitle: 'Student / Parent • Class 10 - A',
      ),
      _RecipientOption(
        id: '01918342-1234-7000-9500-000000000002',
        name: 'Ananya Sharma',
        subtitle: 'Student / Parent • Class 6 - B',
      ),
    ];
  }

  List<_ClassOption> _parseClasses(List<dynamic> raw) {
    final list = <_ClassOption>[];
    for (final item in raw.whereType<Map>()) {
      final map = Map<String, dynamic>.from(item);
      final id = (map['id'] ?? '').toString();
      final name = (map['name'] ?? '').toString();
      if (id.isEmpty || name.isEmpty) continue;

      final rawSections = map['sections'] as List<dynamic>? ?? const [];
      final sections = rawSections.whereType<Map>().map((s) {
        final sm = Map<String, dynamic>.from(s);
        final sid = (sm['id'] ?? '').toString();
        final sname = (sm['name'] ?? '').toString();
        return _SectionOption(id: sid, name: sname.startsWith('Section') ? sname : 'Section $sname');
      }).where((s) => s.id.isNotEmpty).toList();

      list.add(_ClassOption(id: id, name: name, sections: sections));
    }
    return list;
  }

  List<_RecipientOption> _parseStaffRecipients(List<dynamic> raw) {
    final list = <_RecipientOption>[];
    for (final item in raw.whereType<Map>()) {
      final map = Map<String, dynamic>.from(item);
      final id = (map['userId'] ?? map['id'] ?? '').toString();
      final name = (map['fullName'] ?? map['name'] ?? '').toString().trim();
      if (id.isEmpty || name.isEmpty) continue;
      final role = (map['designation'] ?? map['role'] ?? 'Staff').toString();
      list.add(_RecipientOption(id: id, name: name, subtitle: role));
    }
    return list;
  }

  List<_RecipientOption> _parseStudentRecipients(List<dynamic> raw) {
    final list = <_RecipientOption>[];
    for (final item in raw.whereType<Map>()) {
      final map = Map<String, dynamic>.from(item);
      final id = (map['guardianUserId'] ?? map['userId'] ?? map['id'] ?? '').toString();
      final fullName = (map['fullName'] ?? '${map['firstName'] ?? ''} ${map['lastName'] ?? ''}').toString().trim();
      if (id.isEmpty || fullName.isEmpty) continue;
      final className = (map['className'] ?? '').toString();
      final sectionName = (map['sectionName'] ?? '').toString();
      final classLabel = [className, sectionName].where((s) => s.isNotEmpty).join(' - ');
      list.add(_RecipientOption(
        id: id,
        name: fullName,
        subtitle: classLabel.isEmpty ? 'Student / Parent' : 'Student / Parent • $classLabel',
      ));
    }
    return list;
  }

  List<_SectionOption> get _sectionsForSelectedClass {
    final selectedClass = _classes.where((c) => c.id == _selectedClassId).firstOrNull;
    return selectedClass?.sections ?? const [];
  }

  Future<void> _sendBroadcast() async {
    if (!(_formKey.currentState?.validate() ?? false)) {
      setState(() => _submitted = true);
      return;
    }
    final title = _titleController.text.trim();
    final body = _bodyController.text.trim();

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
        targetId = _selectedSectionId;
        if (targetId == null || targetId.isEmpty) {
          AppToast.warning(
            context,
            title: 'Select a class & section',
            description: 'Please choose the target class and section.',
          );
          return;
        }
      case 'Individual':
        audienceType = 'Individual';
        if (_selectedRecipient == null) {
          AppToast.warning(
            context,
            title: 'Select a recipient',
            description: 'Search and select a student, parent, or staff member.',
          );
          return;
        }
        recipientIds = [_selectedRecipient!.id];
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
      AppToast.success(
        context,
        title: 'Notification sent',
        description: 'Dispatched to $_audienceKey.',
      );
      _titleController.clear();
      _bodyController.clear();
      _recipientSearchController?.clear();
      setState(() => _selectedRecipient = null);
    } catch (e) {
      if (!mounted) return;
      AppToast.error(
        context,
        title: 'Failed to send',
        description: ApiErrorMapper.toUserMessage(e),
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
            DropdownMenuItem(value: 'Section', child: Text('Specific Class & Section (Parents)')),
            DropdownMenuItem(value: 'Individual', child: Text('Individual Parent / User')),
          ]
        : const [
            DropdownMenuItem(value: 'School', child: Text('Entire School (All Users)')),
            DropdownMenuItem(value: 'Parents', child: Text('All Parents / Guardians')),
            DropdownMenuItem(value: 'Teachers', child: Text('Teaching Staff Only')),
            DropdownMenuItem(value: 'Section', child: Text('Specific Class & Section (Parents)')),
            DropdownMenuItem(value: 'Individual', child: Text('Individual User')),
          ];

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.isHindi ? 'सूचना भेजें' : 'Compose Announcement', style: AppTypography.titleMedium),
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(l10n.isHindi ? 'लक्षित प्राप्तकर्ता (Audience)' : 'Target Audience', style: AppTypography.titleSmall),
                    const SizedBox(height: 8),
                    DropdownButtonFormField<String>(
                      initialValue: _audienceKey,
                      decoration: InputDecoration(
                        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                      ),
                      items: audienceOptions,
                      onChanged: (val) {
                        if (val != null) setState(() => _audienceKey = val);
                      },
                    ),
                    if (_audienceKey == 'Section') ...[
                      const SizedBox(height: 12),
                      _buildClassSectionPickers(l10n),
                    ] else if (_audienceKey == 'Individual') ...[
                      const SizedBox(height: 12),
                      _buildRecipientPicker(l10n),
                    ],
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Form(
                  key: _formKey,
                  autovalidateMode: _submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text('Title * (max 80 chars)', style: AppTypography.titleSmall),
                      const SizedBox(height: 8),
                      TextFormField(
                        controller: _titleController,
                        maxLength: 80,
                        validator: AppValidators.required(l10n),
                        decoration: InputDecoration(
                          hintText: 'e.g., Holiday Notice / PTM Reminder',
                          border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                        ),
                      ),
                      const SizedBox(height: 12),
                      const Text('Message Body * (max 500 chars)', style: AppTypography.titleSmall),
                      const SizedBox(height: 8),
                      TextFormField(
                        controller: _bodyController,
                        maxLines: 5,
                        maxLength: 500,
                        validator: AppValidators.required(l10n),
                        decoration: InputDecoration(
                          hintText: 'Enter announcement details...',
                          border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ),
            const SizedBox(height: 16),
            Card(
              child: Column(
                children: [
                  SwitchListTile(
                    title: const Text('Critical Priority', style: TextStyle(fontWeight: FontWeight.w600)),
                    subtitle: const Text('Prioritizes delivery of this app notification.'),
                    value: _isCritical,
                    activeThumbColor: AppColors.error,
                    onChanged: (val) => setState(() => _isCritical = val),
                  ),
                  const Divider(height: 1),
                  SwitchListTile(
                    title: const Text('Require Parent/User Acknowledgement', style: TextStyle(fontWeight: FontWeight.w600)),
                    subtitle: const Text('Adds an Acknowledge button to the recipient inbox card.'),
                    value: _requiresAction,
                    activeThumbColor: AppColors.primary,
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
                    ? const AppLoader.inline(color: Colors.white, size: 20)
                    : const Icon(LucideIcons.send, size: 18),
                label: Text(_isSending ? 'Sending...' : 'Send Notification'),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildClassSectionPickers(VidyalayaLocalizations l10n) {
    if (_loadingTargets) {
      return const Padding(
        padding: EdgeInsets.symmetric(vertical: 8),
        child: AppLoader.inline(),
      );
    }

    final sections = _sectionsForSelectedClass;
    final classDropdown = DropdownButtonFormField<String>(
      initialValue: _classes.any((c) => c.id == _selectedClassId) ? _selectedClassId : null,
      decoration: InputDecoration(
        labelText: l10n.isHindi ? 'कक्षा चुनें' : 'Select Class',
        prefixIcon: const Icon(LucideIcons.graduationCap, size: 18),
        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
      ),
      items: _classes
          .map((c) => DropdownMenuItem(value: c.id, child: Text(c.name)))
          .toList(),
      onChanged: (val) {
        if (val == null) return;
        final chosen = _classes.where((c) => c.id == val).firstOrNull;
        setState(() {
          _selectedClassId = val;
          _selectedSectionId = chosen != null && chosen.sections.isNotEmpty
              ? chosen.sections.first.id
              : null;
        });
      },
    );

    final sectionDropdown = DropdownButtonFormField<String>(
      initialValue: sections.any((s) => s.id == _selectedSectionId) ? _selectedSectionId : null,
      decoration: InputDecoration(
        labelText: l10n.isHindi ? 'अनुभाग चुनें' : 'Select Section',
        prefixIcon: const Icon(LucideIcons.users, size: 18),
        border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
      ),
      items: sections
          .map((s) => DropdownMenuItem(value: s.id, child: Text(s.name)))
          .toList(),
      onChanged: (val) => setState(() => _selectedSectionId = val),
    );

    return LayoutBuilder(
      builder: (context, constraints) {
        if (constraints.maxWidth >= 560) {
          return Row(
            children: [
              Expanded(child: classDropdown),
              const SizedBox(width: AppSpacing.md),
              Expanded(child: sectionDropdown),
            ],
          );
        }
        return Column(
          children: [
            classDropdown,
            const SizedBox(height: AppSpacing.md),
            sectionDropdown,
          ],
        );
      },
    );
  }

  Widget _buildRecipientPicker(VidyalayaLocalizations l10n) {
    if (_loadingTargets) {
      return const Padding(
        padding: EdgeInsets.symmetric(vertical: 8),
        child: AppLoader.inline(),
      );
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Autocomplete<_RecipientOption>(
          displayStringForOption: (option) => '${option.name} (${option.subtitle})',
          optionsBuilder: (textEditingValue) {
            final query = textEditingValue.text.trim().toLowerCase();
            if (query.isEmpty) return _recipients.take(15);
            return _recipients.where((r) => r.searchText.contains(query)).take(20);
          },
          onSelected: (selection) {
            setState(() => _selectedRecipient = selection);
          },
          fieldViewBuilder: (context, controller, focusNode, onFieldSubmitted) {
            _recipientSearchController = controller;
            return TextField(
              controller: controller,
              focusNode: focusNode,
              decoration: InputDecoration(
                labelText: l10n.isHindi ? 'नाम से खोजें (छात्र / शिक्षक / अभिभावक)' : 'Search Recipient by Name or Class',
                hintText: 'e.g., Aarav Sharma, Rajesh, Class 10...',
                prefixIcon: const Icon(LucideIcons.search, size: 18),
                suffixIcon: controller.text.isNotEmpty || _selectedRecipient != null
                    ? IconButton(
                        icon: const Icon(LucideIcons.x, size: 16),
                        onPressed: () {
                          controller.clear();
                          setState(() => _selectedRecipient = null);
                        },
                      )
                    : null,
                border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
              ),
            );
          },
          optionsViewBuilder: (context, onSelected, options) {
            return Align(
              alignment: Alignment.topLeft,
              child: Material(
                elevation: 4,
                borderRadius: BorderRadius.circular(12),
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxHeight: 240, maxWidth: 520),
                  child: ListView.separated(
                    padding: const EdgeInsets.symmetric(vertical: 4),
                    shrinkWrap: true,
                    itemCount: options.length,
                    separatorBuilder: (_, __) => const Divider(height: 1),
                    itemBuilder: (context, index) {
                      final option = options.elementAt(index);
                      return ListTile(
                        dense: true,
                        leading: const Icon(LucideIcons.user, size: 18),
                        title: Text(option.name, style: AppTypography.titleSmall),
                        subtitle: Text(option.subtitle, style: AppTypography.bodySmall),
                        onTap: () => onSelected(option),
                      );
                    },
                  ),
                ),
              ),
            );
          },
        ),
        if (_selectedRecipient != null) ...[
          const SizedBox(height: AppSpacing.sm),
          Chip(
            avatar: const Icon(LucideIcons.userCheck, size: 16, color: AppColors.primary),
            label: Text('${_selectedRecipient!.name} • ${_selectedRecipient!.subtitle}'),
            onDeleted: () {
              _recipientSearchController?.clear();
              setState(() => _selectedRecipient = null);
            },
          ),
        ],
      ],
    );
  }
}
