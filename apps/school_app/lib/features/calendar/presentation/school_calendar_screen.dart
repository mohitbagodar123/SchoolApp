import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../core/state/app_providers.dart';

class SchoolCalendarScreen extends ConsumerStatefulWidget {
  const SchoolCalendarScreen({super.key});

  @override
  ConsumerState<SchoolCalendarScreen> createState() => _SchoolCalendarScreenState();
}

class _SchoolCalendarScreenState extends ConsumerState<SchoolCalendarScreen> {
  static const _monthNames = [
    'All Months',
    'January',
    'February',
    'March',
    'April',
    'May',
    'June',
    'July',
    'August',
    'September',
    'October',
    'November',
    'December',
  ];

  int _selectedYear = DateTime.now().year;
  int _selectedMonth = DateTime.now().month; // 0 = All Months
  bool _loading = true;
  List<Map<String, dynamic>> _items = [];

  @override
  void initState() {
    super.initState();
    _loadCalendar();
  }

  Future<void> _loadCalendar() async {
    setState(() => _loading = true);
    final auth = ref.read(authProvider);

    if (auth.isDemoMode) {
      setState(() {
        _items = [
          {
            'id': 'demo-ev-1',
            'itemType': 'Event',
            'title': 'Term 2 Parent-Teacher Meeting (PTM)',
            'description': 'Parents of Classes 1 to 10 • 9:00 AM to 1:00 PM',
            'startDate': '$_selectedYear-12-12',
            'endDate': '$_selectedYear-12-12',
            'category': 'PTM',
            'audience': 'Parents',
            'isPaidHoliday': false,
          },
          {
            'id': 'demo-hol-1',
            'itemType': 'Holiday',
            'title': 'Christmas Day',
            'description': null,
            'startDate': '$_selectedYear-12-25',
            'endDate': '$_selectedYear-12-25',
            'category': 'Holiday',
            'audience': 'All',
            'isPaidHoliday': true,
          },
        ];
        _loading = false;
      });
      return;
    }

    try {
      final raw = await ref.read(apiClientProvider).getSchoolCalendar(
            year: _selectedYear,
            month: _selectedMonth == 0 ? null : _selectedMonth,
          );
      if (!mounted) return;
      setState(() {
        _items = raw.whereType<Map<String, dynamic>>().toList();
        _loading = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _loading = false);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to load calendar: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  Future<void> _showAddEventDialog() async {
    final titleCtrl = TextEditingController();
    final descCtrl = TextEditingController();
    DateTime startDate = DateTime(_selectedYear, _selectedMonth == 0 ? DateTime.now().month : _selectedMonth, 15);
    DateTime endDate = startDate;
    String category = 'Academic';
    String audience = 'All';

    final saved = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlgState) => AlertDialog(
          title: const Text('Add School Event'),
          content: SizedBox(
            width: 420,
            child: SingleChildScrollView(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  TextField(
                    controller: titleCtrl,
                    decoration: const InputDecoration(labelText: 'Event Title', border: OutlineInputBorder()),
                  ),
                  const SizedBox(height: 10),
                  TextField(
                    controller: descCtrl,
                    maxLines: 2,
                    decoration: const InputDecoration(labelText: 'Description (optional)', border: OutlineInputBorder()),
                  ),
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          initialValue: category,
                          decoration: const InputDecoration(labelText: 'Category', border: OutlineInputBorder()),
                          items: const ['Academic', 'Exam', 'PTM', 'Sports', 'Cultural', 'Other']
                              .map((c) => DropdownMenuItem(value: c, child: Text(c)))
                              .toList(),
                          onChanged: (v) => setDlgState(() => category = v ?? 'Academic'),
                        ),
                      ),
                      const SizedBox(width: 10),
                      Expanded(
                        child: DropdownButtonFormField<String>(
                          initialValue: audience,
                          decoration: const InputDecoration(labelText: 'Audience', border: OutlineInputBorder()),
                          items: const ['All', 'Parents', 'Staff', 'Students']
                              .map((a) => DropdownMenuItem(value: a, child: Text(a)))
                              .toList(),
                          onChanged: (v) => setDlgState(() => audience = v ?? 'All'),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      Expanded(
                        child: OutlinedButton.icon(
                          icon: const Icon(Icons.calendar_today, size: 16),
                          label: Text('Start: ${_fmtDate(startDate)}'),
                          onPressed: () async {
                            final picked = await showDatePicker(
                              context: ctx,
                              initialDate: startDate,
                              firstDate: DateTime(2024),
                              lastDate: DateTime(2030),
                            );
                            if (picked != null) {
                              setDlgState(() {
                                startDate = picked;
                                if (endDate.isBefore(startDate)) endDate = startDate;
                              });
                            }
                          },
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        child: OutlinedButton.icon(
                          icon: const Icon(Icons.event, size: 16),
                          label: Text('End: ${_fmtDate(endDate)}'),
                          onPressed: () async {
                            final picked = await showDatePicker(
                              context: ctx,
                              initialDate: endDate,
                              firstDate: startDate,
                              lastDate: DateTime(2030),
                            );
                            if (picked != null) {
                              setDlgState(() => endDate = picked);
                            }
                          },
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (titleCtrl.text.trim().isEmpty) return;
                Navigator.of(ctx).pop(true);
              },
              child: const Text('Save Event'),
            ),
          ],
        ),
      ),
    );

    if (saved != true || !mounted) return;

    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        _items.insert(0, {
          'id': 'demo-ev-${DateTime.now().millisecondsSinceEpoch}',
          'itemType': 'Event',
          'title': titleCtrl.text.trim(),
          'description': descCtrl.text.trim().isEmpty ? null : descCtrl.text.trim(),
          'startDate': _fmtDate(startDate),
          'endDate': _fmtDate(endDate),
          'category': category,
          'audience': audience,
          'isPaidHoliday': false,
        });
      });
      return;
    }

    try {
      await ref.read(apiClientProvider).createSchoolEvent({
        'title': titleCtrl.text.trim(),
        'description': descCtrl.text.trim().isEmpty ? null : descCtrl.text.trim(),
        'startDate': _fmtDate(startDate),
        'endDate': _fmtDate(endDate),
        'category': category,
        'audience': audience,
      });
      await _loadCalendar();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to create event: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  Future<void> _showAddHolidayDialog() async {
    final nameCtrl = TextEditingController();
    DateTime date = DateTime(_selectedYear, _selectedMonth == 0 ? DateTime.now().month : _selectedMonth, 15);
    bool isPaid = true;

    final saved = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDlgState) => AlertDialog(
          title: const Text('Add School Holiday'),
          content: SizedBox(
            width: 380,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                TextField(
                  controller: nameCtrl,
                  decoration: const InputDecoration(labelText: 'Holiday Name', border: OutlineInputBorder()),
                ),
                const SizedBox(height: 10),
                OutlinedButton.icon(
                  icon: const Icon(Icons.calendar_today, size: 16),
                  label: Text('Date: ${_fmtDate(date)}'),
                  onPressed: () async {
                    final picked = await showDatePicker(
                      context: ctx,
                      initialDate: date,
                      firstDate: DateTime(2024),
                      lastDate: DateTime(2030),
                    );
                    if (picked != null) setDlgState(() => date = picked);
                  },
                ),
                CheckboxListTile(
                  contentPadding: EdgeInsets.zero,
                  value: isPaid,
                  onChanged: (v) => setDlgState(() => isPaid = v ?? true),
                  title: const Text('Paid Staff Holiday'),
                ),
              ],
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (nameCtrl.text.trim().isEmpty) return;
                Navigator.of(ctx).pop(true);
              },
              child: const Text('Save Holiday'),
            ),
          ],
        ),
      ),
    );

    if (saved != true || !mounted) return;

    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        _items.add({
          'id': 'demo-hol-${DateTime.now().millisecondsSinceEpoch}',
          'itemType': 'Holiday',
          'title': nameCtrl.text.trim(),
          'description': null,
          'startDate': _fmtDate(date),
          'endDate': _fmtDate(date),
          'category': 'Holiday',
          'audience': 'All',
          'isPaidHoliday': isPaid,
        });
      });
      return;
    }

    try {
      await ref.read(apiClientProvider).upsertSchoolHoliday(
            date: _fmtDate(date),
            name: nameCtrl.text.trim(),
            isPaidHoliday: isPaid,
          );
      await _loadCalendar();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to save holiday: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  Future<void> _deleteEvent(String id) async {
    if (ref.read(authProvider).isDemoMode) {
      setState(() => _items.removeWhere((i) => i['id'].toString() == id));
      return;
    }
    try {
      await ref.read(apiClientProvider).deleteSchoolEvent(id);
      await _loadCalendar();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to delete event: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  String _fmtDate(DateTime d) =>
      '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

  Color _badgeColor(String category) => switch (category) {
        'Holiday' => AppColors.error,
        'Exam' => AppColors.warning,
        'PTM' => AppColors.primary,
        'Sports' => AppColors.success,
        'Cultural' => Colors.purple,
        _ => AppColors.info,
      };

  @override
  Widget build(BuildContext context) {
    final isAdmin = ref.watch(authProvider).isAdmin;

    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text('Events & Holiday Calendar', style: AppTypography.titleMedium),
        actions: [
          if (isAdmin) ...[
            IconButton(
              tooltip: 'Add Holiday',
              icon: const Icon(Icons.beach_access_outlined),
              onPressed: _showAddHolidayDialog,
            ),
            IconButton(
              tooltip: 'Add Event',
              icon: const Icon(Icons.add_circle_outline),
              onPressed: _showAddEventDialog,
            ),
          ],
          IconButton(
            tooltip: 'Refresh',
            icon: const Icon(Icons.refresh),
            onPressed: _loadCalendar,
          ),
        ],
      ),
      body: Column(
        children: [
          Container(
            color: AppColors.surface,
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
            child: Row(
              children: [
                DropdownButton<int>(
                  value: _selectedYear,
                  items: [2025, 2026, 2027]
                      .map((y) => DropdownMenuItem(value: y, child: Text('$y')))
                      .toList(),
                  onChanged: (v) {
                    if (v != null) {
                      setState(() => _selectedYear = v);
                      _loadCalendar();
                    }
                  },
                ),
                const SizedBox(width: 16),
                Expanded(
                  child: DropdownButton<int>(
                    isExpanded: true,
                    value: _selectedMonth,
                    items: List.generate(
                      _monthNames.length,
                      (idx) => DropdownMenuItem(value: idx, child: Text(_monthNames[idx])),
                    ),
                    onChanged: (v) {
                      if (v != null) {
                        setState(() => _selectedMonth = v);
                        _loadCalendar();
                      }
                    },
                  ),
                ),
              ],
            ),
          ),
          const Divider(height: 1),
          Expanded(
            child: _loading
                ? const AppLoader.page()
                : _items.isEmpty
                    ? const Center(child: Text('No events or holidays scheduled for this period.'))
                    : ListView.separated(
                        padding: const EdgeInsets.all(16),
                        itemCount: _items.length,
                        separatorBuilder: (_, __) => const SizedBox(height: 10),
                        itemBuilder: (context, index) {
                          final item = _items[index];
                          final category = (item['category'] ?? 'Academic').toString();
                          final color = _badgeColor(category);
                          final isEvent = item['itemType'] == 'Event';
                          final startDate = (item['startDate'] ?? '').toString();
                          final endDate = (item['endDate'] ?? '').toString();
                          final dateLabel = startDate == endDate ? startDate : '$startDate to $endDate';

                          return Card(
                            elevation: 0,
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(12),
                              side: const BorderSide(color: AppColors.border),
                            ),
                            child: ListTile(
                              leading: CircleAvatar(
                                backgroundColor: color.withValues(alpha: 0.12),
                                child: Icon(
                                  isEvent ? Icons.event_outlined : Icons.beach_access_outlined,
                                  color: color,
                                ),
                              ),
                              title: Text(
                                (item['title'] ?? '').toString(),
                                style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.w600),
                              ),
                              subtitle: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const SizedBox(height: 2),
                                  Text('$dateLabel  •  $category  •  ${item['audience'] ?? 'All'}'),
                                  if ((item['description'] ?? '').toString().isNotEmpty)
                                    Padding(
                                      padding: const EdgeInsets.only(top: 4),
                                      child: Text(item['description'].toString()),
                                    ),
                                ],
                              ),
                              trailing: (isAdmin && isEvent)
                                  ? IconButton(
                                      icon: const Icon(Icons.delete_outline, color: AppColors.error),
                                      onPressed: () => _deleteEvent(item['id'].toString()),
                                    )
                                  : null,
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
