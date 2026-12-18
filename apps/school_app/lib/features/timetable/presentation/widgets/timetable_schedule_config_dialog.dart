import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../../core/errors/error_presenter.dart';
import '../../../../core/state/app_providers.dart';
import '../../models/timetable_item.dart';
import 'timetable_style.dart';

class TimetableScheduleConfigDialog extends ConsumerStatefulWidget {
  final List<TimetableScheduleProfileItem> schedules;

  const TimetableScheduleConfigDialog({
    super.key,
    required this.schedules,
  });

  @override
  ConsumerState<TimetableScheduleConfigDialog> createState() =>
      _TimetableScheduleConfigDialogState();
}

class _TimetableScheduleConfigDialogState
    extends ConsumerState<TimetableScheduleConfigDialog> {
  final _formKey = GlobalKey<FormState>();
  final _nameCtrl = TextEditingController();

  late List<TimetableScheduleProfileItem> _profiles;
  String? _selectedId;
  String _sessionType = 'Regular';
  bool _setActive = true;
  Set<int> _workingDays = {1, 2, 3, 4, 5, 6};
  List<_EditablePeriod> _periods = [];

  bool _isSaving = false;
  bool _changed = false;

  @override
  void initState() {
    super.initState();
    _profiles = List.of(widget.schedules);
    final active = _profiles.where((p) => p.isActive).firstOrNull ?? _profiles.firstOrNull;
    if (active != null) {
      _loadProfile(active);
    } else {
      _startNewProfile();
    }
  }

  @override
  void dispose() {
    _nameCtrl.dispose();
    super.dispose();
  }

  void _loadProfile(TimetableScheduleProfileItem profile) {
    _selectedId = profile.id;
    _nameCtrl.text = profile.name;
    _sessionType = profile.sessionType;
    _setActive = profile.isActive;
    _workingDays = profile.workingDays.toSet();
    _periods = profile.periods
        .map((p) => _EditablePeriod(
              label: p.label,
              startTime: p.startTime,
              endTime: p.endTime,
              hasBreakAfter: p.breakAfterLabel != null && p.breakAfterLabel!.isNotEmpty,
              breakLabel: p.breakAfterLabel ?? 'Short Break',
              breakStartTime: p.breakAfterStartTime ?? p.endTime,
              breakEndTime: p.breakAfterEndTime ?? p.endTime,
              isLunchBreak: p.isLunchBreak,
            ))
        .toList();
  }

  void _startNewProfile() {
    setState(() {
      _selectedId = null;
      _nameCtrl.text = '';
      _sessionType = 'Custom';
      _setActive = false;
      _workingDays = {1, 2, 3, 4, 5, 6};
      _applyPreset('Morning');
    });
  }

  void _applyPreset(String type) {
    setState(() {
      _sessionType = type;
      if (_nameCtrl.text.trim().isEmpty) {
        _nameCtrl.text = type == 'Morning' ? 'Morning / Summer Session' : 'Regular Session';
      }
      if (type == 'Morning') {
        _periods = [
          _EditablePeriod(label: 'Period 1', startTime: '07:30', endTime: '08:05'),
          _EditablePeriod(
            label: 'Period 2',
            startTime: '08:05',
            endTime: '08:40',
            hasBreakAfter: true,
            breakLabel: 'Short Break',
            breakStartTime: '08:40',
            breakEndTime: '08:50',
          ),
          _EditablePeriod(label: 'Period 3', startTime: '08:50', endTime: '09:25'),
          _EditablePeriod(
            label: 'Period 4',
            startTime: '09:25',
            endTime: '10:00',
            hasBreakAfter: true,
            breakLabel: 'Lunch Break',
            breakStartTime: '10:00',
            breakEndTime: '10:25',
            isLunchBreak: true,
          ),
          _EditablePeriod(label: 'Period 5', startTime: '10:25', endTime: '11:00'),
          _EditablePeriod(label: 'Period 6', startTime: '11:00', endTime: '11:35'),
          _EditablePeriod(label: 'Period 7', startTime: '11:35', endTime: '12:10'),
          _EditablePeriod(label: 'Period 8', startTime: '12:10', endTime: '12:45'),
        ];
      } else {
        _periods = [
          _EditablePeriod(label: 'Period 1', startTime: '08:30', endTime: '09:15'),
          _EditablePeriod(
            label: 'Period 2',
            startTime: '09:15',
            endTime: '10:00',
            hasBreakAfter: true,
            breakLabel: 'Short Break',
            breakStartTime: '10:00',
            breakEndTime: '10:15',
          ),
          _EditablePeriod(label: 'Period 3', startTime: '10:15', endTime: '11:00'),
          _EditablePeriod(
            label: 'Period 4',
            startTime: '11:00',
            endTime: '11:45',
            hasBreakAfter: true,
            breakLabel: 'Lunch Break',
            breakStartTime: '11:45',
            breakEndTime: '12:30',
            isLunchBreak: true,
          ),
          _EditablePeriod(label: 'Period 5', startTime: '12:30', endTime: '13:15'),
          _EditablePeriod(label: 'Period 6', startTime: '13:15', endTime: '14:00'),
          _EditablePeriod(label: 'Period 7', startTime: '14:00', endTime: '14:45'),
          _EditablePeriod(label: 'Period 8', startTime: '14:45', endTime: '15:30'),
        ];
      }
    });
  }

  Future<void> _pickTime(String current, ValueChanged<String> onPicked) async {
    final mins = TimetableStyle.parseMinutes(current);
    final picked = await showTimePicker(
      context: context,
      initialTime: TimeOfDay(hour: (mins ~/ 60) % 24, minute: mins % 60),
    );
    if (picked != null) {
      final hh = picked.hour.toString().padLeft(2, '0');
      final mm = picked.minute.toString().padLeft(2, '0');
      setState(() => onPicked('$hh:$mm'));
    }
  }

  void _addPeriod() {
    if (_periods.length >= 12) return;
    final lastEnd = _periods.isNotEmpty ? _periods.last.endTime : '08:30';
    final startMin = TimetableStyle.parseMinutes(lastEnd);
    final endMin = (startMin + 40).clamp(0, 23 * 60 + 55);
    String fmt(int m) =>
        '${(m ~/ 60).toString().padLeft(2, '0')}:${(m % 60).toString().padLeft(2, '0')}';

    setState(() {
      _periods.add(_EditablePeriod(
        label: 'Period ${_periods.length + 1}',
        startTime: fmt(startMin),
        endTime: fmt(endMin),
      ));
    });
  }

  Future<void> _save() async {
    if (!(_formKey.currentState?.validate() ?? false)) return;
    if (_workingDays.isEmpty || _periods.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Select at least one working day and one period.'),
          backgroundColor: AppColors.error,
        ),
      );
      return;
    }

    setState(() => _isSaving = true);
    try {
      final api = ref.read(apiClientProvider);
      final saved = await api.upsertTimetableSchedule({
        if (_selectedId != null) 'id': _selectedId,
        'name': _nameCtrl.text.trim(),
        'sessionType': _sessionType,
        'workingDays': _workingDays.toList()..sort(),
        'setActive': _setActive,
        'periods': [
          for (int i = 0; i < _periods.length; i++)
            {
              'periodNumber': i + 1,
              'label': _periods[i].label.trim().isEmpty
                  ? 'Period ${i + 1}'
                  : _periods[i].label.trim(),
              'startTime': _periods[i].startTime,
              'endTime': _periods[i].endTime,
              'breakAfterLabel': _periods[i].hasBreakAfter ? _periods[i].breakLabel : null,
              'breakAfterStartTime':
                  _periods[i].hasBreakAfter ? _periods[i].breakStartTime : null,
              'breakAfterEndTime': _periods[i].hasBreakAfter ? _periods[i].breakEndTime : null,
              'isLunchBreak': _periods[i].hasBreakAfter && _periods[i].isLunchBreak,
            },
        ],
      });

      final refreshed = await api.getTimetableSchedules();
      final list = refreshed
          .whereType<Map<String, dynamic>>()
          .map(TimetableScheduleProfileItem.fromJson)
          .toList();
      final savedId = (saved['id'] ?? '').toString();
      if (!mounted) return;
      setState(() {
        _profiles = list;
        _changed = true;
        _isSaving = false;
        final match = list.where((p) => p.id == savedId).firstOrNull;
        if (match != null) _loadProfile(match);
      });
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Timetable schedule saved.'),
          backgroundColor: AppColors.success,
        ),
      );
    } catch (e) {
      if (!mounted) return;
      setState(() => _isSaving = false);
      ErrorPresenter.showSnackBar(context, e, fallback: 'Unable to save timetable schedule.');
    }
  }

  Future<void> _deleteSelected() async {
    if (_selectedId == null) return;
    setState(() => _isSaving = true);
    try {
      final api = ref.read(apiClientProvider);
      await api.deleteTimetableSchedule(_selectedId!);
      final refreshed = await api.getTimetableSchedules();
      final list = refreshed
          .whereType<Map<String, dynamic>>()
          .map(TimetableScheduleProfileItem.fromJson)
          .toList();
      if (!mounted) return;
      setState(() {
        _profiles = list;
        _changed = true;
        _isSaving = false;
        final next = list.where((p) => p.isActive).firstOrNull ?? list.firstOrNull;
        if (next != null) _loadProfile(next);
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _isSaving = false);
      ErrorPresenter.showSnackBar(context, e, fallback: 'Unable to delete schedule.');
    }
  }

  @override
  Widget build(BuildContext context) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final selectedProfile = _profiles.where((p) => p.id == _selectedId).firstOrNull;
    final isCompact = MediaQuery.sizeOf(context).width < 600;

    return AlertDialog(
      insetPadding: isCompact
          ? const EdgeInsets.symmetric(horizontal: 12, vertical: 16)
          : const EdgeInsets.symmetric(horizontal: 40, vertical: 24),
      titlePadding: isCompact
          ? const EdgeInsets.fromLTRB(16, 14, 8, 8)
          : null,
      contentPadding: isCompact
          ? const EdgeInsets.fromLTRB(16, 8, 16, 8)
          : null,
      title: Row(
        children: [
          Icon(Icons.schedule_outlined, color: context.primaryColor),
          const SizedBox(width: AppSpacing.sm),
          Expanded(
            child: Text(
              isHindi
                  ? 'समय-सारणी एवं सत्र विन्यास'
                  : (isCompact ? 'Timetable & Sessions' : 'Configure Timetable & Sessions'),
              style: isCompact ? const TextStyle(fontSize: 17, fontWeight: FontWeight.bold) : null,
            ),
          ),
          IconButton(
            icon: const Icon(Icons.close),
            onPressed: () => Navigator.pop(context, _changed),
          ),
        ],
      ),
      content: SizedBox(
        width: isCompact ? double.maxFinite : 720,
        height: isCompact ? MediaQuery.sizeOf(context).height * 0.72 : 540,
        child: Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              // Profile selector bar
              Wrap(
                spacing: AppSpacing.sm,
                runSpacing: AppSpacing.sm,
                crossAxisAlignment: WrapCrossAlignment.center,
                children: [
                  for (final p in _profiles)
                    ChoiceChip(
                      selected: p.id == _selectedId,
                      avatar: p.isActive
                          ? const Icon(Icons.check_circle, size: 16, color: AppColors.success)
                          : null,
                      label: Text(p.name),
                      onSelected: (_) => setState(() => _loadProfile(p)),
                    ),
                  ActionChip(
                    avatar: const Icon(Icons.add, size: 16),
                    label: Text(isHindi ? 'नया सत्र' : 'New Session'),
                    onPressed: _startNewProfile,
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.md),
              const Divider(height: 1),
              const SizedBox(height: AppSpacing.md),

              Expanded(
                child: ListView(
                  padding: const EdgeInsets.only(top: AppSpacing.sm),
                  children: [
                    if (isCompact) ...[
                      TextFormField(
                        controller: _nameCtrl,
                        validator: (v) =>
                            (v == null || v.trim().isEmpty) ? 'Required' : null,
                        decoration: InputDecoration(
                          labelText: isHindi ? 'सत्र का नाम *' : 'Session Name *',
                          hintText: 'e.g., Summer Morning Session',
                          border: const OutlineInputBorder(),
                          isDense: true,
                        ),
                      ),
                      const SizedBox(height: AppSpacing.sm),
                      DropdownButtonFormField<String>(
                        key: ValueKey('sessionType_$_sessionType'),
                        initialValue: _sessionType,
                        isExpanded: true,
                        decoration: InputDecoration(
                          labelText: isHindi ? 'प्रकार' : 'Session Type',
                          border: const OutlineInputBorder(),
                          isDense: true,
                        ),
                        items: const [
                          DropdownMenuItem(value: 'Regular', child: Text('Regular')),
                          DropdownMenuItem(
                              value: 'Morning', child: Text('Morning / Summer')),
                          DropdownMenuItem(value: 'Custom', child: Text('Custom')),
                        ],
                        onChanged: (v) {
                          if (v != null) setState(() => _sessionType = v);
                        },
                      ),
                    ] else
                      Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Expanded(
                            flex: 2,
                            child: TextFormField(
                              controller: _nameCtrl,
                              validator: (v) =>
                                  (v == null || v.trim().isEmpty) ? 'Required' : null,
                              decoration: InputDecoration(
                                labelText: isHindi ? 'सत्र का नाम *' : 'Session Name *',
                                hintText: 'e.g., Summer Morning Session',
                                border: const OutlineInputBorder(),
                                isDense: true,
                              ),
                            ),
                          ),
                          const SizedBox(width: AppSpacing.md),
                          Expanded(
                            child: DropdownButtonFormField<String>(
                              key: ValueKey('sessionType_$_sessionType'),
                              initialValue: _sessionType,
                              isExpanded: true,
                              decoration: InputDecoration(
                                labelText: isHindi ? 'प्रकार' : 'Session Type',
                                border: const OutlineInputBorder(),
                                isDense: true,
                              ),
                              items: const [
                                DropdownMenuItem(value: 'Regular', child: Text('Regular')),
                                DropdownMenuItem(
                                    value: 'Morning', child: Text('Morning / Summer')),
                                DropdownMenuItem(value: 'Custom', child: Text('Custom')),
                              ],
                              onChanged: (v) {
                                if (v != null) setState(() => _sessionType = v);
                              },
                            ),
                          ),
                        ],
                      ),
                    const SizedBox(height: AppSpacing.sm),
                    Wrap(
                      spacing: AppSpacing.sm,
                      runSpacing: AppSpacing.xs,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        FilterChip(
                          selected: _setActive,
                          label: Text(
                            isHindi ? 'सक्रिय सत्र के रूप में सेट करें' : 'Active School Session',
                          ),
                          onSelected: (v) => setState(() => _setActive = v),
                        ),
                        TextButton.icon(
                          icon: const Icon(Icons.wb_sunny_outlined, size: 16),
                          label: const Text('Morning Preset'),
                          onPressed: () => _applyPreset('Morning'),
                        ),
                        TextButton.icon(
                          icon: const Icon(Icons.access_time, size: 16),
                          label: const Text('Regular Preset'),
                          onPressed: () => _applyPreset('Regular'),
                        ),
                      ],
                    ),
                    const SizedBox(height: AppSpacing.sm),
                    Text(
                      isHindi ? 'कार्य दिवस:' : 'Working Days:',
                      style: AppTypography.labelLarge,
                    ),
                    const SizedBox(height: AppSpacing.xs),
                    Wrap(
                      spacing: AppSpacing.xs,
                      children: [
                        for (final d in TimetableStyle.allWeekDays)
                          FilterChip(
                            label: Text(d.shortLabel(isHindi)),
                            selected: _workingDays.contains(d.dayOfWeek),
                            onSelected: (sel) {
                              setState(() {
                                if (sel) {
                                  _workingDays.add(d.dayOfWeek);
                                } else if (_workingDays.length > 1) {
                                  _workingDays.remove(d.dayOfWeek);
                                }
                              });
                            },
                          ),
                      ],
                    ),
                    const SizedBox(height: AppSpacing.md),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(
                          isHindi
                              ? 'कालांश (${_periods.length})'
                              : 'Periods (${_periods.length})',
                          style: AppTypography.titleSmall,
                        ),
                        if (_periods.length < 12)
                          OutlinedButton.icon(
                            icon: const Icon(Icons.add, size: 16),
                            label: Text(isHindi ? 'कालांश जोड़ें' : 'Add Period'),
                            onPressed: _addPeriod,
                          ),
                      ],
                    ),
                    const SizedBox(height: AppSpacing.sm),
                    for (int i = 0; i < _periods.length; i++)
                      _buildPeriodEditorRow(i, isHindi),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
      actions: [
        if (selectedProfile != null && !selectedProfile.isActive)
          TextButton.icon(
            style: TextButton.styleFrom(foregroundColor: AppColors.error),
            icon: const Icon(Icons.delete_outline, size: 18),
            label: Text(isHindi ? 'हटाएं' : 'Delete'),
            onPressed: _isSaving ? null : _deleteSelected,
          ),
        TextButton(
          onPressed: _isSaving ? null : () => Navigator.pop(context, _changed),
          child: Text(isHindi ? 'बंद करें' : 'Close'),
        ),
        FilledButton.icon(
          icon: _isSaving
              ? const SizedBox(
                  width: 16,
                  height: 16,
                  child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                )
              : const Icon(Icons.save_outlined, size: 18),
          label: Text(isHindi ? 'सहेजें' : 'Save Schedule'),
          onPressed: _isSaving ? null : _save,
        ),
      ],
    );
  }

  Widget _buildPeriodEditorRow(int index, bool isHindi) {
    final p = _periods[index];
    final isCompact = MediaQuery.sizeOf(context).width < 600;
    final primaryColor = context.primaryColor;

    return Card(
      key: ObjectKey(p),
      elevation: 0,
      margin: const EdgeInsets.only(bottom: AppSpacing.sm),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(AppRadius.sm),
        side: BorderSide(color: context.borderColor),
      ),
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.sm),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                CircleAvatar(
                  radius: 14,
                  backgroundColor: primaryColor.withValues(alpha: 0.14),
                  child: Text(
                    '${index + 1}',
                    style: TextStyle(
                      fontSize: 12,
                      fontWeight: FontWeight.bold,
                      color: primaryColor,
                    ),
                  ),
                ),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: TextFormField(
                    initialValue: p.label,
                    onChanged: (v) => p.label = v,
                    decoration: const InputDecoration(
                      labelText: 'Label',
                      isDense: true,
                      border: OutlineInputBorder(),
                    ),
                  ),
                ),
                if (!isCompact) ...[
                  const SizedBox(width: AppSpacing.sm),
                  OutlinedButton(
                    onPressed: () => _pickTime(p.startTime, (v) => p.startTime = v),
                    child: Text(p.startTime),
                  ),
                  const Padding(
                    padding: EdgeInsets.symmetric(horizontal: 4),
                    child: Text('–'),
                  ),
                  OutlinedButton(
                    onPressed: () => _pickTime(p.endTime, (v) => p.endTime = v),
                    child: Text(p.endTime),
                  ),
                ],
                const SizedBox(width: AppSpacing.xs),
                IconButton(
                  tooltip: isHindi ? 'अवकाश जोड़ें' : 'Toggle break after',
                  visualDensity: VisualDensity.compact,
                  icon: Icon(
                    p.hasBreakAfter ? Icons.free_breakfast : Icons.free_breakfast_outlined,
                    color: p.hasBreakAfter ? AppColors.secondary : context.textSecondaryColor,
                    size: 20,
                  ),
                  onPressed: () => setState(() => p.hasBreakAfter = !p.hasBreakAfter),
                ),
                if (_periods.length > 1)
                  IconButton(
                    tooltip: 'Remove period',
                    visualDensity: VisualDensity.compact,
                    icon: const Icon(Icons.delete_outline, size: 18, color: AppColors.error),
                    onPressed: () => setState(() => _periods.removeAt(index)),
                  ),
              ],
            ),
            if (isCompact) ...[
              const SizedBox(height: AppSpacing.xs),
              Padding(
                padding: const EdgeInsets.only(left: 36),
                child: Wrap(
                  spacing: 6,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    OutlinedButton(
                      style: OutlinedButton.styleFrom(
                        visualDensity: VisualDensity.compact,
                        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                      ),
                      onPressed: () => _pickTime(p.startTime, (v) => p.startTime = v),
                      child: Text(p.startTime),
                    ),
                    const Text('–'),
                    OutlinedButton(
                      style: OutlinedButton.styleFrom(
                        visualDensity: VisualDensity.compact,
                        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                      ),
                      onPressed: () => _pickTime(p.endTime, (v) => p.endTime = v),
                      child: Text(p.endTime),
                    ),
                  ],
                ),
              ),
            ],
            if (p.hasBreakAfter) ...[
              const SizedBox(height: AppSpacing.xs),
              Padding(
                padding: const EdgeInsets.only(left: 36),
                child: Wrap(
                  spacing: AppSpacing.sm,
                  runSpacing: AppSpacing.xs,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    SizedBox(
                      width: isCompact ? double.infinity : 180,
                      child: TextFormField(
                        initialValue: p.breakLabel,
                        onChanged: (v) => p.breakLabel = v,
                        decoration: const InputDecoration(
                          labelText: 'Break Label',
                          isDense: true,
                          border: OutlineInputBorder(),
                        ),
                      ),
                    ),
                    Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        OutlinedButton(
                          style: isCompact
                              ? OutlinedButton.styleFrom(
                                  visualDensity: VisualDensity.compact,
                                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                                )
                              : null,
                          onPressed: () =>
                              _pickTime(p.breakStartTime, (v) => p.breakStartTime = v),
                          child: Text(p.breakStartTime),
                        ),
                        const Padding(
                          padding: EdgeInsets.symmetric(horizontal: 4),
                          child: Text('–'),
                        ),
                        OutlinedButton(
                          style: isCompact
                              ? OutlinedButton.styleFrom(
                                  visualDensity: VisualDensity.compact,
                                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                                )
                              : null,
                          onPressed: () => _pickTime(p.breakEndTime, (v) => p.breakEndTime = v),
                          child: Text(p.breakEndTime),
                        ),
                      ],
                    ),
                    FilterChip(
                      label: const Text('Lunch'),
                      selected: p.isLunchBreak,
                      onSelected: (v) => setState(() => p.isLunchBreak = v),
                    ),
                  ],
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class _EditablePeriod {
  String label;
  String startTime;
  String endTime;
  bool hasBreakAfter;
  String breakLabel;
  String breakStartTime;
  String breakEndTime;
  bool isLunchBreak;

  _EditablePeriod({
    required this.label,
    required this.startTime,
    required this.endTime,
    this.hasBreakAfter = false,
    this.breakLabel = 'Short Break',
    this.breakStartTime = '10:00',
    this.breakEndTime = '10:15',
    this.isLunchBreak = false,
  });
}
