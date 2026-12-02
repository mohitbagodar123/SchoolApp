import 'dart:convert';

import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../../../core/state/app_providers.dart';
import '../../parent_portal/presentation/widgets/parent_child_selector.dart';

class HomeworkScreen extends ConsumerStatefulWidget {
  const HomeworkScreen({super.key});

  @override
  ConsumerState<HomeworkScreen> createState() => _HomeworkScreenState();
}

class _HomeworkScreenState extends ConsumerState<HomeworkScreen> {
  static const _cacheKey = 'vidyalaya_homework_cache_v1';
  static const _demoSectionId = '01918342-1234-7000-8000-000000000004';
  static const _demoStudentId = '01918342-1234-7000-8000-000000000040';
  static const _defaultSubjectId = '01918342-1234-7000-8000-000000000099';

  List<Map<String, dynamic>> _assignments = [];
  List<Map<String, dynamic>> _parentChildren = [];
  List<Map<String, String>> _sections = [];
  List<Map<String, String>> _students = [];
  String _selectedSectionId = _demoSectionId;
  String _selectedStudentId = _demoStudentId;
  bool _loading = true;
  bool _fromOfflineCache = false;

  @override
  void initState() {
    super.initState();
    _loadHomework();
  }

  Future<void> _loadHomework() async {
    setState(() => _loading = true);
    final auth = ref.read(authProvider);

    if (auth.isDemoMode) {
      final demoChildren = await ref.read(linkedChildrenProvider.future);
      final active = resolveSelectedChild(demoChildren, ref.read(selectedChildIdProvider));
      setState(() {
        _parentChildren = auth.isParent ? demoChildren : [];
        _assignments = _seedFallbackItems();
        _sections = [
          {'id': _demoSectionId, 'label': 'Class 10 - A'},
        ];
        _students = [
          {
            'id': active == null ? _demoStudentId : childIdOf(active),
            'name': active == null ? 'Aarav Sharma' : childNameOf(active),
          },
        ];
        _selectedStudentId = _students.first['id']!;
        _loading = false;
        _fromOfflineCache = true;
      });
      return;
    }

    try {
      final api = ref.read(apiClientProvider);
      if (auth.isParent) {
        final children = await ref.read(linkedChildrenProvider.future);
        _parentChildren = children;
        if (children.isEmpty) {
          if (!mounted) return;
          setState(() {
            _assignments = [];
            _sections = [];
            _students = [];
            _loading = false;
          });
          return;
        }
        final active = resolveSelectedChild(children, ref.read(selectedChildIdProvider))!;
        final activeId = childIdOf(active);
        if (ref.read(selectedChildIdProvider) != activeId) {
          ref.read(selectedChildIdProvider.notifier).state = activeId;
        }
        _selectedStudentId = activeId;
        _selectedSectionId = (active['sectionId'] ?? _demoSectionId).toString();
        _sections = children
            .where((c) => c['sectionId'] != null)
            .map((c) => {
                  'id': c['sectionId'].toString(),
                  'label': childClassLabelOf(c),
                })
            .toList();
        _students = children
            .map((c) => {
                  'id': childIdOf(c),
                  'name': childNameOf(c),
                })
            .toList();
      } else {
        if (_sections.isEmpty) {
          try {
            final classes = await api.getAcademicClasses();
            final parsedSections = <Map<String, String>>[];
            for (final c in classes) {
              final cm = c as Map<String, dynamic>;
              for (final s in (cm['sections'] as List<dynamic>? ?? [])) {
                final sm = s as Map<String, dynamic>;
                parsedSections.add({
                  'id': sm['id'].toString(),
                  'label': '${cm['name']} - ${sm['name']}',
                });
              }
            }
            if (parsedSections.isNotEmpty) {
              _sections = parsedSections;
              _selectedSectionId = parsedSections.first['id']!;
            }
          } catch (_) {}
        }

        try {
          final studentRows = await api.searchStudents(sectionId: _selectedSectionId);
          _students = studentRows
              .map((e) => {
                    'id': (e as Map<String, dynamic>)['id'].toString(),
                    'name': e['fullName']?.toString() ?? 'Student',
                  })
              .toList();
        } catch (_) {}
      }

      final items = await api.getHomework(sectionId: _selectedSectionId);
      final mapped = items.cast<Map<String, dynamic>>().toList();
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString(_cacheKey, jsonEncode(mapped));
      if (!mounted) return;
      setState(() {
        _assignments = mapped;
        _loading = false;
        _fromOfflineCache = false;
      });
    } catch (_) {
      final prefs = await SharedPreferences.getInstance();
      final cached = prefs.getString(_cacheKey);
      if (!mounted) return;
      setState(() {
        _assignments = cached != null
            ? (jsonDecode(cached) as List<dynamic>).cast<Map<String, dynamic>>()
            : [];
        _loading = false;
        _fromOfflineCache = true;
      });
    }
  }

  List<Map<String, dynamic>> _seedFallbackItems() {
    final today = DateTime.now().toIso8601String().split('T').first;
    final tomorrow = DateTime.now().add(const Duration(days: 1)).toIso8601String().split('T').first;
    return [
      {
        'id': 'hw-demo-1',
        'subjectName': 'Mathematics',
        'title': 'Quadratic Equations Exercise 4.2',
        'instructions': 'Solve questions 1 to 10 in your classwork notebook and show full steps.',
        'assignedDate': today,
        'dueDate': tomorrow,
        'completions': [],
      },
      {
        'id': 'hw-demo-2',
        'subjectName': 'Hindi',
        'title': 'कबीर के दोहे — भावार्थ लिखें',
        'instructions': 'प्रथम पाँच दोहों का अर्थ अपनी कार्यपुस्तिका में लिखकर याद करें।',
        'assignedDate': today,
        'dueDate': tomorrow,
        'completions': [],
      },
    ];
  }

  bool _canPublish() {
    final role = ref.read(authProvider).role ?? 'SchoolAdmin';
    return role == 'SchoolAdmin' || role == 'Teacher';
  }

  Future<void> _openPublishDialog() async {
    final subjectCtrl = TextEditingController(text: 'Mathematics');
    final titleCtrl = TextEditingController();
    final instructionsCtrl = TextEditingController();
    var dueDate = DateTime.now().add(const Duration(days: 1));
    var targetSectionId = _selectedSectionId;
    String? pickedFileName;
    List<int>? pickedBytes;

    final submitted = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: Text(VidyalayaLocalizations.of(context).publishHomework),
          content: SizedBox(
            width: 420,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                if (_sections.isNotEmpty) ...[
                  DropdownButtonFormField<String>(
                    initialValue: _sections.any((s) => s['id'] == targetSectionId)
                        ? targetSectionId
                        : _sections.first['id'],
                    decoration: const InputDecoration(labelText: 'Class & Section', border: OutlineInputBorder()),
                    items: _sections
                        .map((s) => DropdownMenuItem(value: s['id'], child: Text(s['label'] ?? '')))
                        .toList(),
                    onChanged: (v) {
                      if (v != null) setDialogState(() => targetSectionId = v);
                    },
                  ),
                  const SizedBox(height: 12),
                ],
                TextField(
                  controller: subjectCtrl,
                  decoration: const InputDecoration(labelText: 'Subject', border: OutlineInputBorder()),
                ),
                const SizedBox(height: 12),
                TextField(
                  controller: titleCtrl,
                  decoration: const InputDecoration(labelText: 'Homework Title', border: OutlineInputBorder()),
                ),
                const SizedBox(height: 12),
                TextField(
                  controller: instructionsCtrl,
                  maxLines: 3,
                  decoration: const InputDecoration(labelText: 'Instructions / Page numbers', border: OutlineInputBorder()),
                ),
                const SizedBox(height: 12),
                Row(
                  children: [
                    Expanded(
                      child: OutlinedButton.icon(
                        icon: const Icon(Icons.attach_file, size: 18),
                        label: Text(
                          pickedFileName ?? 'Attach PDF / Image (optional)',
                          overflow: TextOverflow.ellipsis,
                        ),
                        onPressed: () async {
                          final result = await FilePicker.platform.pickFiles(
                            type: FileType.custom,
                            allowedExtensions: const ['pdf', 'png', 'jpg', 'jpeg', 'doc', 'docx'],
                            withData: true,
                          );
                          if (result != null && result.files.isNotEmpty) {
                            final f = result.files.first;
                            if (f.bytes != null) {
                              setDialogState(() {
                                pickedFileName = f.name;
                                pickedBytes = f.bytes;
                              });
                            }
                          }
                        },
                      ),
                    ),
                    if (pickedFileName != null)
                      IconButton(
                        tooltip: 'Remove attachment',
                        icon: const Icon(Icons.close, size: 18),
                        onPressed: () => setDialogState(() {
                          pickedFileName = null;
                          pickedBytes = null;
                        }),
                      ),
                  ],
                ),
                const SizedBox(height: 8),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text('Due: ${dueDate.toIso8601String().split('T').first}'),
                    TextButton.icon(
                      icon: const Icon(Icons.calendar_today, size: 16),
                      label: const Text('Pick Date'),
                      onPressed: () async {
                        final picked = await showDatePicker(
                          context: ctx,
                          initialDate: dueDate,
                          firstDate: DateTime.now(),
                          lastDate: DateTime.now().add(const Duration(days: 90)),
                        );
                        if (picked != null) {
                          setDialogState(() => dueDate = picked);
                        }
                      },
                    ),
                  ],
                ),
              ],
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (titleCtrl.text.trim().isEmpty) return;
                Navigator.pop(ctx, true);
              },
              child: const Text('Publish'),
            ),
          ],
        ),
      ),
    );

    if (submitted != true) return;

    final todayStr = DateTime.now().toIso8601String().split('T').first;
    final dueStr = dueDate.toIso8601String().split('T').first;

    try {
      String? attachmentUrl;
      if (pickedBytes != null && pickedFileName != null && !ref.read(authProvider).isDemoMode) {
        final uploadRes = await ref.read(apiClientProvider).uploadHomeworkAttachment(pickedBytes!, pickedFileName!);
        attachmentUrl = uploadRes['url']?.toString();
      } else if (pickedFileName != null) {
        attachmentUrl = 'demo://$pickedFileName';
      }

      final payload = {
        'sectionId': targetSectionId,
        'subjectId': _defaultSubjectId,
        'subjectName': subjectCtrl.text.trim(),
        'title': titleCtrl.text.trim(),
        'instructions': instructionsCtrl.text.trim(),
        'assignedDate': todayStr,
        'dueDate': dueStr,
        if (attachmentUrl != null) 'attachmentUrl': attachmentUrl,
      };

      if (ref.read(authProvider).isDemoMode) {
        setState(() {
          _assignments.insert(0, {'id': 'hw-${DateTime.now().millisecondsSinceEpoch}', ...payload, 'completions': []});
        });
      } else {
        await ref.read(apiClientProvider).publishHomework(payload);
        _selectedSectionId = targetSectionId;
        await _loadHomework();
      }
      if (!mounted) return;
      final sectionLabel = _sections
          .where((s) => s['id'] == targetSectionId)
          .map((s) => s['label'])
          .firstOrNull ?? 'selected section';
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Homework published to $sectionLabel & parents notified.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(ApiErrorMapper.toUserMessage(e, fallback: 'Unable to publish homework.')), backgroundColor: AppColors.error),
      );
    }
  }

  Future<void> _toggleCompletion(Map<String, dynamic> hw, bool completed) async {
    final targetStudentId = _selectedStudentId.isNotEmpty
        ? _selectedStudentId
        : (_students.isNotEmpty ? _students.first['id']! : _demoStudentId);
    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        hw['completions'] = [
          {'studentId': targetStudentId, 'isCompleted': completed}
        ];
      });
      return;
    }

    try {
      await ref.read(apiClientProvider).markHomeworkCompletions(
        hw['id'].toString(),
        [
          {'studentId': targetStudentId, 'isCompleted': completed},
        ],
      );
      await _loadHomework();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Update failed: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final canPublish = _canPublish();

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(l10n.homeworkTitle, style: AppTypography.titleMedium),
        actions: [
          IconButton(icon: const Icon(Icons.refresh), onPressed: _loadHomework),
        ],
      ),
      floatingActionButton: canPublish
          ? FloatingActionButton.extended(
              onPressed: _openPublishDialog,
              icon: const Icon(Icons.add),
              label: Text(l10n.publishHomework),
            )
          : null,
      body: Column(
        children: [
          if (ref.watch(authProvider).isParent && _parentChildren.length > 1)
            ParentChildSelector(
              children: _parentChildren,
              selectedChildId: ref.watch(selectedChildIdProvider),
              onSelect: (child) {
                ref.read(selectedChildIdProvider.notifier).state = childIdOf(child);
                _loadHomework();
              },
            ),
          if (_fromOfflineCache)
            Container(
              width: double.infinity,
              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
              color: AppColors.primary.withOpacity(0.08),
              child: const Text(
                'Showing cached homework diary (works offline per HW-002).',
                style: AppTypography.bodySmall,
              ),
            ),
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : _assignments.isEmpty
                    ? Center(
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            const Icon(Icons.menu_book_outlined, size: 52, color: AppColors.textMuted),
                            const SizedBox(height: 12),
                            const Text('No homework posted yet for this section.', style: AppTypography.titleMedium),
                            if (canPublish) ...[
                              const SizedBox(height: 12),
                              FilledButton.icon(
                                onPressed: _openPublishDialog,
                                icon: const Icon(Icons.add),
                                label: Text(l10n.publishHomework),
                              ),
                            ],
                          ],
                        ),
                      )
                    : ListView.separated(
                        padding: const EdgeInsets.all(16),
                        itemCount: _assignments.length,
                        separatorBuilder: (_, __) => const SizedBox(height: 12),
                        itemBuilder: (context, index) {
                          final hw = _assignments[index];
                          final completions = (hw['completions'] as List<dynamic>? ?? []);
                          final isDone = completions.any((c) =>
                              c['isCompleted'] == true &&
                              (c['studentId'] == null || c['studentId'].toString() == _selectedStudentId));

                          return Card(
                            elevation: 0,
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(14),
                              side: const BorderSide(color: AppColors.border),
                            ),
                            child: Padding(
                              padding: const EdgeInsets.all(16),
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Row(
                                    children: [
                                      Chip(
                                        label: Text(hw['subjectName']?.toString() ?? 'Subject'),
                                        backgroundColor: AppColors.primary.withOpacity(0.1),
                                        labelStyle: const TextStyle(color: AppColors.primary, fontWeight: FontWeight.w600),
                                      ),
                                      const Spacer(),
                                      Text(
                                        'Due: ${hw['dueDate']}',
                                        style: AppTypography.bodySmall.copyWith(color: AppColors.textSecondary),
                                      ),
                                    ],
                                  ),
                                  const SizedBox(height: 8),
                                  Text(hw['title']?.toString() ?? '', style: AppTypography.titleMedium),
                                  const SizedBox(height: 6),
                                  Text(
                                    hw['instructions']?.toString() ?? '',
                                    style: AppTypography.bodyMedium.copyWith(color: AppColors.textSecondary),
                                  ),
                                  if ((hw['attachmentUrl']?.toString() ?? '').isNotEmpty) ...[
                                    const SizedBox(height: 10),
                                    Chip(
                                      avatar: const Icon(Icons.attach_file, size: 16, color: AppColors.primary),
                                      label: Text(
                                        hw['attachmentUrl'].toString().split('/').last,
                                        overflow: TextOverflow.ellipsis,
                                      ),
                                    ),
                                  ],
                                  if (canPublish) ...[
                                    const Divider(height: 20),
                                    Row(
                                      mainAxisAlignment: MainAxisAlignment.end,
                                      children: [
                                        FilterChip(
                                          selected: isDone,
                                          label: Text(isDone
                                              ? 'Marked Done'
                                              : 'Mark ${_students.isNotEmpty ? _students.first['name'] : 'Student'} Done'),
                                          onSelected: (val) => _toggleCompletion(hw, val),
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
}
