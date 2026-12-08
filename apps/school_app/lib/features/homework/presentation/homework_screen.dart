import 'dart:convert';
import 'dart:typed_data';

import 'package:api_client/api_client.dart';
import 'package:design_system/design_system.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../../../core/state/app_providers.dart';
import '../../../core/utils/file_download_helper.dart';
import '../../../core/utils/image_bytes_validator.dart';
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

  Future<Uint8List> _readPickedFileBytes(PlatformFile file) async {
    try {
      final bytes = await file.readAsBytes();
      if (bytes.isNotEmpty) return bytes;
    } catch (_) {}
    try {
      final xBytes = await file.xFile.readAsBytes();
      if (xBytes.isNotEmpty) return xBytes;
    } catch (_) {}
    final chunks = <int>[];
    await for (final chunk in file.readAsByteStream()) {
      chunks.addAll(chunk);
    }
    return Uint8List.fromList(chunks);
  }

  String _normalizePickedFileName(PlatformFile file) {
    final name = file.name.trim();
    if (name.contains('.')) return name;
    final ext = file.extension?.trim();
    if (ext != null && ext.isNotEmpty) return '$name.$ext';
    return name;
  }

  Future<void> _openPublishDialog() async {
    final subjectCtrl = TextEditingController(text: 'Mathematics');
    final titleCtrl = TextEditingController();
    final instructionsCtrl = TextEditingController();
    var dueDate = DateTime.now().add(const Duration(days: 1));
    var targetSectionId = _selectedSectionId;
    String? pickedFileName;
    Uint8List? pickedBytes;
    String? pickError;

    final l10n = VidyalayaLocalizations.of(context);
    final formKey = GlobalKey<FormState>();
    var formSubmitted = false;
    final submitted = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: Text(VidyalayaLocalizations.of(context).publishHomework),
          content: SizedBox(
            width: 420,
            child: SingleChildScrollView(
              child: Form(
                key: formKey,
                autovalidateMode: formSubmitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    if (_sections.isNotEmpty) ...[
                      DropdownButtonFormField<String>(
                        initialValue: _sections.any((s) => s['id'] == targetSectionId)
                            ? targetSectionId
                            : _sections.first['id'],
                        decoration: const InputDecoration(labelText: 'Class & Section *', border: OutlineInputBorder()),
                        items: _sections
                            .map((s) => DropdownMenuItem(value: s['id'], child: Text(s['label'] ?? '')))
                            .toList(),
                        onChanged: (v) {
                          if (v != null) setDialogState(() => targetSectionId = v);
                        },
                      ),
                      const SizedBox(height: 12),
                    ],
                    TextFormField(
                      controller: subjectCtrl,
                      validator: AppValidators.required(l10n),
                      decoration: const InputDecoration(labelText: 'Subject *', border: OutlineInputBorder()),
                    ),
                    const SizedBox(height: 12),
                    TextFormField(
                      controller: titleCtrl,
                      validator: AppValidators.required(l10n),
                      decoration: const InputDecoration(labelText: 'Homework Title *', border: OutlineInputBorder()),
                    ),
                    const SizedBox(height: 12),
                    TextFormField(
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
                            pickedFileName != null && pickedBytes != null
                                ? '$pickedFileName (${(pickedBytes!.length / 1024).ceil()} KB)'
                                : 'Attach PDF / Image (optional)',
                            overflow: TextOverflow.ellipsis,
                          ),
                          onPressed: () async {
                            try {
                              final result = await FilePicker.pickFiles(
                                type: FileType.custom,
                                allowedExtensions: const ['pdf', 'png', 'jpg', 'jpeg', 'doc', 'docx'],
                              );
                              if (result.isEmpty) return;
                              final f = result.first;
                              final bytes = await _readPickedFileBytes(f);
                              if (bytes.isEmpty) {
                                setDialogState(() => pickError = 'Could not read selected file. Please try another.');
                                return;
                              }
                              setDialogState(() {
                                pickedFileName = _normalizePickedFileName(f);
                                pickedBytes = bytes;
                                pickError = null;
                              });
                            } catch (e) {
                              setDialogState(() => pickError = 'Failed to attach file: $e');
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
                            pickError = null;
                          }),
                        ),
                    ],
                  ),
                  if (pickError != null) ...[
                    const SizedBox(height: 6),
                    Align(
                      alignment: Alignment.centerLeft,
                      child: Text(
                        pickError!,
                        style: AppTypography.bodySmall.copyWith(color: AppColors.error),
                      ),
                    ),
                  ],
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
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (!(formKey.currentState?.validate() ?? false)) {
                  setDialogState(() => formSubmitted = true);
                  return;
                }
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
        attachmentUrl = (uploadRes['url'] ?? uploadRes['attachmentUrl'])?.toString();
        if (attachmentUrl == null || attachmentUrl.isEmpty) {
          throw Exception('Attachment upload did not return a URL.');
        }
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
        if (attachmentUrl != null && attachmentUrl.isNotEmpty) 'attachmentUrl': attachmentUrl,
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

  bool _isImageAttachment(String url) {
    final lower = url.toLowerCase();
    return lower.endsWith('.png') || lower.endsWith('.jpg') || lower.endsWith('.jpeg');
  }

  String _attachmentFileName(String url) {
    final segments = url.split('/');
    final last = segments.isNotEmpty ? segments.last : url;
    return last.isEmpty ? 'attachment' : last;
  }

  Future<void> _saveAttachment(String url, {Uint8List? preloadedBytes}) async {
    final fileName = _attachmentFileName(url);
    if (url.startsWith('demo://')) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Demo attachment: $fileName')),
      );
      return;
    }

    try {
      final bytes = preloadedBytes ?? Uint8List.fromList(await ref.read(apiClientProvider).downloadHomeworkAttachment(url));
      if (bytes.isEmpty) {
        if (!mounted) return;
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Attachment is empty or unavailable.'), backgroundColor: AppColors.error),
        );
        return;
      }
      final savedUri = await saveDownloadedBytes(fileName, bytes);
      if (!mounted || savedUri == null) return;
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

  Future<void> _openAttachment(String url) async {
    if (url.startsWith('demo://')) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Demo attachment: ${_attachmentFileName(url)}')),
      );
      return;
    }

    if (!_isImageAttachment(url)) {
      await _saveAttachment(url);
      return;
    }

    final fileName = _attachmentFileName(url);
    await showDialog<void>(
      context: context,
      builder: (ctx) => Dialog(
        insetPadding: const EdgeInsets.all(16),
        child: FutureBuilder<List<int>>(
          future: ref.read(apiClientProvider).downloadHomeworkAttachment(url),
          builder: (ctx, snapshot) {
            final bytes = snapshot.data != null ? Uint8List.fromList(snapshot.data!) : null;
            return ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 640, maxHeight: 640),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  AppBar(
                    automaticallyImplyLeading: false,
                    title: Text(fileName, style: AppTypography.titleSmall, overflow: TextOverflow.ellipsis),
                    actions: [
                      if (bytes != null && bytes.isNotEmpty)
                        IconButton(
                          tooltip: 'Save',
                          icon: const Icon(Icons.download),
                          onPressed: () => _saveAttachment(url, preloadedBytes: bytes),
                        ),
                      IconButton(
                        tooltip: 'Close',
                        icon: const Icon(Icons.close),
                        onPressed: () => Navigator.pop(ctx),
                      ),
                    ],
                  ),
                  Flexible(
                    child: snapshot.connectionState == ConnectionState.waiting
                        ? const Center(
                            child: Padding(
                              padding: EdgeInsets.all(32),
                              child: CircularProgressIndicator(),
                            ),
                          )
                        : snapshot.hasError || !isSupportedImageBytes(bytes)
                            ? Padding(
                                padding: const EdgeInsets.all(24),
                                child: Text(
                                  snapshot.hasError
                                      ? ApiErrorMapper.toUserMessage(snapshot.error!, fallback: 'Unable to load image.')
                                      : 'Image not available.',
                                  style: AppTypography.bodyMedium.copyWith(color: AppColors.error),
                                ),
                              )
                            : InteractiveViewer(
                                minScale: 0.5,
                                maxScale: 4.0,
                                child: Image.memory(
                                  bytes!,
                                  fit: BoxFit.contain,
                                  errorBuilder: (_, __, ___) => const Padding(
                                    padding: EdgeInsets.all(24),
                                    child: Text('Image not available.'),
                                  ),
                                ),
                              ),
                  ),
                ],
              ),
            );
          },
        ),
      ),
    );
  }

  Future<void> _openHomeworkDetail(Map<String, dynamic> hw, bool isDone, bool canPublish) async {
    final attachmentUrl = hw['attachmentUrl']?.toString() ?? '';
    final hasAttachment = attachmentUrl.isNotEmpty;
    final instructions = hw['instructions']?.toString() ?? '';
    final assignedDate = hw['assignedDate']?.toString() ?? '';
    final dueDate = hw['dueDate']?.toString() ?? '';

    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(20)),
      ),
      builder: (ctx) => DraggableScrollableSheet(
        expand: false,
        initialChildSize: hasAttachment && _isImageAttachment(attachmentUrl) ? 0.78 : 0.55,
        minChildSize: 0.35,
        maxChildSize: 0.92,
        builder: (ctx, scrollController) => SingleChildScrollView(
          controller: scrollController,
          padding: const EdgeInsets.fromLTRB(20, 12, 20, 24),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Center(
                child: Container(
                  width: 40,
                  height: 4,
                  margin: const EdgeInsets.only(bottom: 16),
                  decoration: BoxDecoration(
                    color: context.borderColor,
                    borderRadius: BorderRadius.circular(2),
                  ),
                ),
              ),
              Wrap(
                spacing: 8,
                runSpacing: 6,
                crossAxisAlignment: WrapCrossAlignment.center,
                children: [
                  Chip(
                    label: Text(hw['subjectName']?.toString() ?? 'Subject'),
                    backgroundColor: AppColors.primary.withOpacity(0.1),
                    labelStyle: const TextStyle(color: AppColors.primary, fontWeight: FontWeight.w600),
                  ),
                  if (assignedDate.isNotEmpty)
                    Text('Assigned: $assignedDate', style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
                  if (dueDate.isNotEmpty)
                    Text('Due: $dueDate', style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor)),
                ],
              ),
              const SizedBox(height: 12),
              Text(hw['title']?.toString() ?? '', style: AppTypography.titleLarge),
              if (instructions.isNotEmpty) ...[
                const SizedBox(height: 10),
                Text(instructions, style: AppTypography.bodyMedium),
              ],
              if (hasAttachment) ...[
                const SizedBox(height: 16),
                Text('Attachment', style: AppTypography.labelLarge),
                const SizedBox(height: 8),
                if (_isImageAttachment(attachmentUrl) && !attachmentUrl.startsWith('demo://'))
                  FutureBuilder<List<int>>(
                    future: ref.read(apiClientProvider).downloadHomeworkAttachment(attachmentUrl),
                    builder: (ctx, snapshot) {
                      if (snapshot.connectionState == ConnectionState.waiting) {
                        return const SizedBox(
                          height: 180,
                          child: Center(child: CircularProgressIndicator()),
                        );
                      }
                      final bytes = snapshot.data != null ? Uint8List.fromList(snapshot.data!) : null;
                      if (snapshot.hasError || !isSupportedImageBytes(bytes)) {
                        return OutlinedButton.icon(
                          icon: const Icon(Icons.broken_image_outlined),
                          label: Text(_attachmentFileName(attachmentUrl)),
                          onPressed: () => _openAttachment(attachmentUrl),
                        );
                      }
                      return Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          GestureDetector(
                            onTap: () => _openAttachment(attachmentUrl),
                            child: ClipRRect(
                              borderRadius: BorderRadius.circular(12),
                              child: Image.memory(
                                bytes!,
                                width: double.infinity,
                                height: 220,
                                fit: BoxFit.cover,
                                errorBuilder: (_, __, ___) => OutlinedButton.icon(
                                  icon: const Icon(Icons.broken_image_outlined),
                                  label: Text(_attachmentFileName(attachmentUrl)),
                                  onPressed: () => _openAttachment(attachmentUrl),
                                ),
                              ),
                            ),
                          ),
                          const SizedBox(height: 8),
                          Row(
                            children: [
                              OutlinedButton.icon(
                                icon: const Icon(Icons.zoom_in, size: 18),
                                label: const Text('View Fullscreen'),
                                onPressed: () => _openAttachment(attachmentUrl),
                              ),
                              const SizedBox(width: 8),
                              OutlinedButton.icon(
                                icon: const Icon(Icons.download, size: 18),
                                label: const Text('Save'),
                                onPressed: () => _saveAttachment(attachmentUrl, preloadedBytes: bytes),
                              ),
                            ],
                          ),
                        ],
                      );
                    },
                  )
                else
                  OutlinedButton.icon(
                    icon: const Icon(Icons.download, size: 18),
                    label: Text(_attachmentFileName(attachmentUrl), overflow: TextOverflow.ellipsis),
                    onPressed: () => _openAttachment(attachmentUrl),
                  ),
              ],
              if (canPublish) ...[
                const Divider(height: 28),
                Row(
                  mainAxisAlignment: MainAxisAlignment.end,
                  children: [
                    FilterChip(
                      selected: isDone,
                      label: Text(isDone
                          ? 'Marked Done'
                          : 'Mark ${_students.isNotEmpty ? _students.first['name'] : 'Student'} Done'),
                      onSelected: (val) async {
                        Navigator.pop(ctx);
                        await _toggleCompletion(hw, val);
                      },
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

  @override
  Widget build(BuildContext context) {
    final l10n = VidyalayaLocalizations.of(context);
    final canPublish = _canPublish();

    return Scaffold(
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
                ? ListView.builder(
                    padding: const EdgeInsets.all(AppSpacing.lg),
                    itemCount: 5,
                    itemBuilder: (_, __) => const AppSkeletonCard(),
                  )
                : _assignments.isEmpty
                    ? AppEmptyState(
                        icon: LucideIcons.bookOpen,
                        title: 'No homework posted yet for this section.',
                        actionLabel: canPublish ? l10n.publishHomework : null,
                        onAction: canPublish ? _openPublishDialog : null,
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

                          final attachmentUrl = hw['attachmentUrl']?.toString() ?? '';

                          return Card(
                            elevation: 0,
                            clipBehavior: Clip.antiAlias,
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(14),
                              side: BorderSide(color: context.borderColor),
                            ),
                            child: InkWell(
                              onTap: () => _openHomeworkDetail(hw, isDone, canPublish),
                              child: Padding(
                                padding: const EdgeInsets.all(16),
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Wrap(
                                      spacing: 8,
                                      runSpacing: 6,
                                      crossAxisAlignment: WrapCrossAlignment.center,
                                      children: [
                                        Chip(
                                          label: Text(hw['subjectName']?.toString() ?? 'Subject'),
                                          backgroundColor: AppColors.primary.withOpacity(0.1),
                                          labelStyle: const TextStyle(color: AppColors.primary, fontWeight: FontWeight.w600),
                                        ),
                                        Text(
                                          'Due: ${hw['dueDate']}',
                                          style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                                        ),
                                      ],
                                    ),
                                    const SizedBox(height: 8),
                                    Text(hw['title']?.toString() ?? '', style: AppTypography.titleMedium),
                                    const SizedBox(height: 6),
                                    Text(
                                      hw['instructions']?.toString() ?? '',
                                      style: AppTypography.bodyMedium.copyWith(color: context.textSecondaryColor),
                                    ),
                                    if (attachmentUrl.isNotEmpty) ...[
                                      const SizedBox(height: 10),
                                      ActionChip(
                                        avatar: Icon(
                                          _isImageAttachment(attachmentUrl) ? Icons.image_outlined : Icons.attach_file,
                                          size: 16,
                                          color: AppColors.primary,
                                        ),
                                        label: Text(
                                          _attachmentFileName(attachmentUrl),
                                          overflow: TextOverflow.ellipsis,
                                        ),
                                        onPressed: () => _openAttachment(attachmentUrl),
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
