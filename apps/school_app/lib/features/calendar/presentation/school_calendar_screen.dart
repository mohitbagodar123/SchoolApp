import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../core/state/app_providers.dart';

class SchoolCalendarScreen extends ConsumerStatefulWidget {
  const SchoolCalendarScreen({super.key});

  @override
  ConsumerState<SchoolCalendarScreen> createState() => _SchoolCalendarScreenState();
}

class _SchoolCalendarScreenState extends ConsumerState<SchoolCalendarScreen> {
  static const _monthNames = [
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

  static const _weekdays = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

  int _selectedYear = DateTime.now().year;
  int _selectedMonth = DateTime.now().month;
  DateTime _selectedDate = DateTime(DateTime.now().year, DateTime.now().month, DateTime.now().day);
  bool _agendaView = false;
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
            'startDate': '$_selectedYear-${_selectedMonth.toString().padLeft(2, '0')}-12',
            'endDate': '$_selectedYear-${_selectedMonth.toString().padLeft(2, '0')}-12',
            'category': 'PTM',
            'audience': 'Parents',
            'isPaidHoliday': false,
          },
          {
            'id': 'demo-hol-1',
            'itemType': 'Holiday',
            'title': 'Christmas Day',
            'description': null,
            'startDate': '$_selectedYear-${_selectedMonth.toString().padLeft(2, '0')}-25',
            'endDate': '$_selectedYear-${_selectedMonth.toString().padLeft(2, '0')}-25',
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
            month: _selectedMonth,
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

  void _changeMonth(int delta) {
    final next = DateTime(_selectedYear, _selectedMonth + delta, 1);
    setState(() {
      _selectedYear = next.year;
      _selectedMonth = next.month;
      _selectedDate = next;
    });
    _loadCalendar();
  }

  void _jumpToToday() {
    final now = DateTime.now();
    setState(() {
      _selectedYear = now.year;
      _selectedMonth = now.month;
      _selectedDate = DateTime(now.year, now.month, now.day);
    });
    _loadCalendar();
  }

  List<Map<String, dynamic>> _itemsForDate(DateTime date) {
    final target = DateTime(date.year, date.month, date.day);
    return _items.where((item) {
      final start = _parseDate(item['startDate']?.toString());
      final end = _parseDate(item['endDate']?.toString()) ?? start;
      if (start == null || end == null) return false;
      return !target.isBefore(start) && !target.isAfter(end);
    }).toList();
  }

  DateTime? _parseDate(String? raw) {
    if (raw == null || raw.isEmpty) return null;
    final parsed = DateTime.tryParse(raw.split('T').first);
    if (parsed == null) return null;
    return DateTime(parsed.year, parsed.month, parsed.day);
  }

  Future<void> _showAddEventDialog({DateTime? initialDate}) async {
    final titleCtrl = TextEditingController();
    final descCtrl = TextEditingController();
    DateTime startDate = initialDate ?? _selectedDate;
    DateTime endDate = startDate;
    String category = 'Academic';
    String audience = 'All';

    final saved = await showDialog<bool>(
      context: context,
      builder: (ctx) {
        final l10n = VidyalayaLocalizations.of(ctx);
        final formKey = GlobalKey<FormState>();
        var submitted = false;
        return StatefulBuilder(
          builder: (ctx, setDlgState) => AlertDialog(
            title: const Text('Add School Event'),
            content: SizedBox(
              width: 420,
              child: SingleChildScrollView(
                child: Form(
                  key: formKey,
                  autovalidateMode: submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      TextFormField(
                        controller: titleCtrl,
                        autofocus: true,
                        validator: AppValidators.required(l10n),
                        decoration: const InputDecoration(labelText: 'Event Title *', border: OutlineInputBorder()),
                      ),
                      const SizedBox(height: 10),
                      TextFormField(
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
                              lastDate: DateTime(2035),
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
                              lastDate: DateTime(2035),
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
          ),
          actions: [
            TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () {
                if (!(formKey.currentState?.validate() ?? false)) {
                  setDlgState(() => submitted = true);
                  return;
                }
                Navigator.of(ctx).pop(true);
              },
              child: const Text('Save Event'),
            ),
          ],
        ),
        );
      },
    );

    final title = titleCtrl.text.trim();
    final desc = descCtrl.text.trim();
    titleCtrl.dispose();
    descCtrl.dispose();

    if (saved != true || !mounted) return;

    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        _items.insert(0, {
          'id': 'demo-ev-${DateTime.now().millisecondsSinceEpoch}',
          'itemType': 'Event',
          'title': title,
          'description': desc.isEmpty ? null : desc,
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
        'title': title,
        'description': desc.isEmpty ? null : desc,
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

  Future<void> _showAddHolidayDialog({DateTime? initialDate}) async {
    final nameCtrl = TextEditingController();
    DateTime date = initialDate ?? _selectedDate;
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
                  autofocus: true,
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
                      lastDate: DateTime(2035),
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

    final name = nameCtrl.text.trim();
    nameCtrl.dispose();

    if (saved != true || !mounted) return;

    if (ref.read(authProvider).isDemoMode) {
      setState(() {
        _items.add({
          'id': 'demo-hol-${DateTime.now().millisecondsSinceEpoch}',
          'itemType': 'Holiday',
          'title': name,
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
            name: name,
            isPaidHoliday: isPaid,
          );
      await _loadCalendar();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to create holiday: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  Future<void> _deleteItem(Map<String, dynamic> item) async {
    final id = item['id']?.toString();
    if (id == null) return;
    final isHoliday = item['itemType'] == 'Holiday';

    if (ref.read(authProvider).isDemoMode) {
      setState(() => _items.removeWhere((e) => e['id'] == id));
      return;
    }

    try {
      final api = ref.read(apiClientProvider);
      if (!isHoliday) {
        await api.deleteSchoolEvent(id);
      }
      await _loadCalendar();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Delete failed: $e'), backgroundColor: AppColors.error),
      );
    }
  }

  Color _itemColor(Map<String, dynamic> item) {
    if (item['itemType'] == 'Holiday') return AppColors.error;
    final cat = (item['category'] ?? '').toString().toLowerCase();
    if (cat == 'exam') return AppColors.primary;
    if (cat == 'ptm') return AppColors.warning;
    return AppColors.success;
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    final isAdmin = !auth.isParent && !auth.isTeacher;
    final isWide = MediaQuery.sizeOf(context).width >= 960;

    return Scaffold(
      appBar: AppBar(
        title: Text(
          isWide ? 'School Calendar & Holidays' : 'School Calendar',
          style: AppTypography.titleMedium,
          overflow: TextOverflow.ellipsis,
        ),
        actions: [
          if (isWide) ...[
            SegmentedButton<bool>(
              segments: const [
                ButtonSegment(value: false, icon: Icon(Icons.calendar_month, size: 16), label: Text('Calendar')),
                ButtonSegment(value: true, icon: Icon(Icons.view_agenda_outlined, size: 16), label: Text('Agenda')),
              ],
              selected: {_agendaView},
              onSelectionChanged: (v) => setState(() => _agendaView = v.first),
            ),
            const SizedBox(width: 8),
            if (isAdmin) ...[
              OutlinedButton.icon(
                onPressed: () => _showAddHolidayDialog(initialDate: _selectedDate),
                icon: const Icon(Icons.beach_access_outlined, size: 16),
                label: const Text('Holiday'),
              ),
              const SizedBox(width: 8),
              FilledButton.icon(
                onPressed: () => _showAddEventDialog(initialDate: _selectedDate),
                icon: const Icon(Icons.add, size: 16),
                label: const Text('Event'),
              ),
              const SizedBox(width: 12),
            ],
          ] else ...[
            IconButton(
              tooltip: _agendaView ? 'Calendar View' : 'Agenda View',
              icon: Icon(_agendaView ? Icons.calendar_month : Icons.view_agenda_outlined, size: 20),
              onPressed: () => setState(() => _agendaView = !_agendaView),
            ),
            if (isAdmin) ...[
              IconButton(
                tooltip: 'Add Holiday',
                icon: const Icon(Icons.beach_access_outlined, size: 20),
                onPressed: () => _showAddHolidayDialog(initialDate: _selectedDate),
              ),
              IconButton(
                tooltip: 'Add Event',
                icon: Icon(Icons.add_circle_outline, size: 22, color: context.primaryColor),
                onPressed: () => _showAddEventDialog(initialDate: _selectedDate),
              ),
            ],
          ],
        ],
      ),
      body: Column(
        children: [
          // Month Navigation Bar
          Container(
            width: double.infinity,
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
            color: context.surfaceColor,
            child: Wrap(
              spacing: 8,
              runSpacing: 6,
              alignment: WrapAlignment.spaceBetween,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    IconButton(
                      tooltip: 'Previous Month',
                      visualDensity: VisualDensity.compact,
                      icon: const Icon(Icons.chevron_left),
                      onPressed: () => _changeMonth(-1),
                    ),
                    Text(
                      '${_monthNames[_selectedMonth - 1]} $_selectedYear',
                      style: AppTypography.titleMedium,
                    ),
                    IconButton(
                      tooltip: 'Next Month',
                      visualDensity: VisualDensity.compact,
                      icon: const Icon(Icons.chevron_right),
                      onPressed: () => _changeMonth(1),
                    ),
                    const SizedBox(width: 4),
                    OutlinedButton(
                      onPressed: _jumpToToday,
                      style: OutlinedButton.styleFrom(
                        visualDensity: VisualDensity.compact,
                        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                      ),
                      child: const Text('Today'),
                    ),
                  ],
                ),
                Wrap(
                  spacing: 12,
                  runSpacing: 4,
                  children: [
                    const _LegendDot(color: AppColors.error, label: 'Holiday'),
                    _LegendDot(color: context.primaryColor, label: 'Exam'),
                    const _LegendDot(color: AppColors.warning, label: 'PTM'),
                    const _LegendDot(color: AppColors.success, label: 'Event'),
                  ],
                ),
              ],
            ),
          ),
          Divider(height: 1, color: context.borderColor),
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : _agendaView
                    ? _buildAgendaView(isAdmin)
                    : isWide
                        ? Row(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              Expanded(flex: 3, child: _buildMonthGrid(isAdmin)),
                              VerticalDivider(width: 1, color: context.borderColor),
                              SizedBox(width: 360, child: _buildSelectedDayPanel(isAdmin)),
                            ],
                          )
                        : Column(
                            children: [
                              Expanded(flex: 3, child: _buildMonthGrid(isAdmin)),
                              Divider(height: 1, color: context.borderColor),
                              Expanded(flex: 2, child: _buildSelectedDayPanel(isAdmin)),
                            ],
                          ),
          ),
        ],
      ),
    );
  }

  Widget _buildMonthGrid(bool isAdmin) {
    final firstDayOfMonth = DateTime(_selectedYear, _selectedMonth, 1);
    final daysInMonth = DateTime(_selectedYear, _selectedMonth + 1, 0).day;
    final leadingEmpty = firstDayOfMonth.weekday % 7; // Sunday = 0
    final totalCells = ((leadingEmpty + daysInMonth + 6) ~/ 7) * 7;
    final today = DateTime.now();
    final todayDate = DateTime(today.year, today.month, today.day);

    return Padding(
      padding: const EdgeInsets.all(12),
      child: Column(
        children: [
          Row(
            children: _weekdays
                .map((d) => Expanded(
                      child: Padding(
                        padding: const EdgeInsets.only(bottom: 8),
                        child: Text(
                          d,
                          textAlign: TextAlign.center,
                          style: AppTypography.bodySmall.copyWith(
                            fontWeight: FontWeight.w600,
                            color: context.textSecondaryColor,
                          ),
                        ),
                      ),
                    ))
                .toList(),
          ),
          Expanded(
            child: GridView.builder(
              itemCount: totalCells,
              gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                crossAxisCount: 7,
                mainAxisSpacing: 6,
                crossAxisSpacing: 6,
                childAspectRatio: 1.15,
              ),
              itemBuilder: (context, index) {
                final dayNum = index - leadingEmpty + 1;
                if (dayNum < 1 || dayNum > daysInMonth) {
                  return Container(
                    decoration: BoxDecoration(
                      color: context.backgroundColor.withValues(alpha: 0.4),
                      borderRadius: BorderRadius.circular(10),
                    ),
                  );
                }

                final cellDate = DateTime(_selectedYear, _selectedMonth, dayNum);
                final isSelected = cellDate == _selectedDate;
                final isToday = cellDate == todayDate;
                final dayItems = _itemsForDate(cellDate);

                return InkWell(
                  borderRadius: BorderRadius.circular(10),
                  onTap: () => setState(() => _selectedDate = cellDate),
                  onDoubleTap: isAdmin ? () => _showAddEventDialog(initialDate: cellDate) : null,
                  child: Container(
                    padding: const EdgeInsets.all(5),
                    decoration: BoxDecoration(
                      color: isSelected
                          ? context.primaryColor.withValues(alpha: 0.1)
                          : context.surfaceColor,
                      borderRadius: BorderRadius.circular(10),
                      border: Border.all(
                        color: isSelected
                            ? context.primaryColor
                            : (isToday ? AppColors.success : context.borderColor),
                        width: isSelected ? 1.8 : 1,
                      ),
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            Container(
                              padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                              decoration: isToday
                                  ? BoxDecoration(
                                      color: context.primaryColor,
                                      borderRadius: BorderRadius.circular(12),
                                    )
                                  : null,
                              child: Text(
                                '$dayNum',
                                style: AppTypography.bodySmall.copyWith(
                                  fontWeight: FontWeight.w700,
                                  color: isToday ? Colors.white : context.textPrimaryColor,
                                ),
                              ),
                            ),
                            if (dayItems.length > 2)
                              Text(
                                '+${dayItems.length - 2}',
                                style: AppTypography.bodySmall.copyWith(
                                  fontSize: 10,
                                  color: context.textSecondaryColor,
                                ),
                              ),
                          ],
                        ),
                        if (MediaQuery.sizeOf(context).width < 650 && dayItems.isNotEmpty) ...[
                          const Spacer(),
                          Row(
                            children: dayItems.take(3).map((item) {
                              return Container(
                                width: 6,
                                height: 6,
                                margin: const EdgeInsets.only(right: 3),
                                decoration: BoxDecoration(
                                  color: _itemColor(item),
                                  shape: BoxShape.circle,
                                ),
                              );
                            }).toList(),
                          ),
                        ] else if (dayItems.isNotEmpty) ...[
                          const SizedBox(height: 4),
                          ...dayItems.take(2).map((item) {
                            final color = _itemColor(item);
                            return Container(
                              width: double.infinity,
                              margin: const EdgeInsets.only(bottom: 2),
                              padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 2),
                              decoration: BoxDecoration(
                                color: color.withValues(alpha: 0.14),
                                borderRadius: BorderRadius.circular(4),
                              ),
                              child: Text(
                                (item['title'] ?? '').toString(),
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: TextStyle(
                                  fontSize: 10,
                                  fontWeight: FontWeight.w600,
                                  color: color,
                                ),
                              ),
                            );
                          }),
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

  Widget _buildSelectedDayPanel(bool isAdmin) {
    final dayItems = _itemsForDate(_selectedDate);
    final dateLabel = '${_selectedDate.day} ${_monthNames[_selectedDate.month - 1]} ${_selectedDate.year}';

    return Container(
      color: context.surfaceColor,
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(Icons.event_note, color: context.primaryColor, size: 20),
              const SizedBox(width: 8),
              Expanded(child: Text(dateLabel, style: AppTypography.titleMedium)),
            ],
          ),
          if (isAdmin) ...[
            const SizedBox(height: 12),
            Row(
              children: [
                Expanded(
                  child: FilledButton.tonalIcon(
                    onPressed: () => _showAddEventDialog(initialDate: _selectedDate),
                    icon: const Icon(Icons.add, size: 16),
                    label: const Text('Add Event'),
                  ),
                ),
                const SizedBox(width: 8),
                Expanded(
                  child: OutlinedButton.icon(
                    onPressed: () => _showAddHolidayDialog(initialDate: _selectedDate),
                    icon: const Icon(Icons.beach_access_outlined, size: 16),
                    label: const Text('Add Holiday'),
                  ),
                ),
              ],
            ),
          ],
          const SizedBox(height: 12),
          Divider(height: 1, color: context.borderColor),
          const SizedBox(height: 12),
          Expanded(
            child: dayItems.isEmpty
                ? Center(
                    child: Text(
                      isAdmin
                          ? 'No events or holidays on this date.\nClick "Add Event" or "Add Holiday" above.'
                          : 'No events or holidays scheduled on this date.',
                      textAlign: TextAlign.center,
                      style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                    ),
                  )
                : ListView.separated(
                    itemCount: dayItems.length,
                    separatorBuilder: (_, __) => const SizedBox(height: 8),
                    itemBuilder: (_, idx) => _buildEventCard(dayItems[idx], isAdmin),
                  ),
          ),
        ],
      ),
    );
  }

  Widget _buildAgendaView(bool isAdmin) {
    if (_items.isEmpty) {
      return const Center(child: Text('No events or holidays scheduled for this period.'));
    }
    return ListView.separated(
      padding: const EdgeInsets.all(16),
      itemCount: _items.length,
      separatorBuilder: (_, __) => const SizedBox(height: 8),
      itemBuilder: (_, idx) => _buildEventCard(_items[idx], isAdmin),
    );
  }

  Widget _buildEventCard(Map<String, dynamic> item, bool isAdmin) {
    final isHoliday = item['itemType'] == 'Holiday';
    final color = _itemColor(item);
    final start = (item['startDate'] ?? '').toString().split('T').first;
    final end = (item['endDate'] ?? '').toString().split('T').first;
    final dateText = start == end || end.isEmpty ? start : '$start → $end';

    return Card(
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(color: context.borderColor),
      ),
      child: ListTile(
        leading: CircleAvatar(
          backgroundColor: color.withValues(alpha: 0.12),
          child: Icon(
            isHoliday ? Icons.beach_access_outlined : Icons.event,
            color: color,
            size: 20,
          ),
        ),
        title: Text(item['title']?.toString() ?? '', style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('$dateText • ${item['category'] ?? 'Event'} • ${item['audience'] ?? 'All'}'),
            if (item['description'] != null && item['description'].toString().isNotEmpty)
              Padding(
                padding: const EdgeInsets.only(top: 4),
                child: Text(item['description'].toString(), style: const TextStyle(fontSize: 12)),
              ),
          ],
        ),
        trailing: (isAdmin && !isHoliday)
            ? IconButton(
                tooltip: 'Delete',
                icon: const Icon(Icons.delete_outline, color: AppColors.error),
                onPressed: () => _deleteItem(item),
              )
            : null,
      ),
    );
  }

  static String _fmtDate(DateTime d) =>
      '${d.year}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';
}

class _LegendDot extends StatelessWidget {
  final Color color;
  final String label;

  const _LegendDot({required this.color, required this.label});

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(
          width: 10,
          height: 10,
          decoration: BoxDecoration(color: color, shape: BoxShape.circle),
        ),
        const SizedBox(width: 4),
        Text(label, style: AppTypography.bodySmall),
      ],
    );
  }
}
