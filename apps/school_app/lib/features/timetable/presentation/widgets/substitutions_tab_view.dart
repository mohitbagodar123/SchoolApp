import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:l10n/l10n.dart';
import '../../../../core/errors/error_presenter.dart';
import '../../../../core/state/app_providers.dart';
import '../../../master_data/models/class_item.dart';
import '../../models/timetable_item.dart';
import 'substitution_roster_card.dart';

class SubstitutionsTabView extends ConsumerStatefulWidget {
  final List<ClassRoomItem> classes;

  const SubstitutionsTabView({
    super.key,
    required this.classes,
  });

  @override
  ConsumerState<SubstitutionsTabView> createState() => _SubstitutionsTabViewState();
}

class _SubstitutionsTabViewState extends ConsumerState<SubstitutionsTabView> {
  bool _isLoading = true;
  Object? _error;
  List<TeacherSubstitutionItem> _substitutions = [];
  DateTime _selectedDate = DateTime.now();
  String _statusFilter = 'All';

  @override
  void initState() {
    super.initState();
    _loadSubstitutions();
  }

  bool _isSameDay(DateTime a, DateTime b) =>
      a.year == b.year && a.month == b.month && a.day == b.day;

  Future<void> _loadSubstitutions() async {
    setState(() {
      _isLoading = true;
      _error = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      final dateFormatted =
          '${_selectedDate.year.toString().padLeft(4, '0')}-${_selectedDate.month.toString().padLeft(2, '0')}-${_selectedDate.day.toString().padLeft(2, '0')}';

      final rawList = await client.getSubstitutions(date: dateFormatted);

      final list = rawList
          .whereType<Map<String, dynamic>>()
          .map((j) => TeacherSubstitutionItem.fromJson(j))
          .toList();

      if (mounted) {
        setState(() {
          _substitutions = list;
          _isLoading = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isLoading = false;
          _error = e;
        });
      }
    }
  }

  Future<void> _cancelSubstitution(TeacherSubstitutionItem item, bool isHindi) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(isHindi ? 'प्रॉक्सी ड्यूटी रद्द करें' : 'Cancel Proxy Duty'),
        content: Text(
          isHindi
              ? 'क्या आप कालांश ${item.periodNumber} के लिए ${item.substituteTeacherName} का प्रतिस्थापन रद्द करना चाहते हैं?'
              : 'Are you sure you want to cancel proxy assignment for ${item.substituteTeacherName} on Period ${item.periodNumber}?',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(false),
            child: Text(isHindi ? 'रखें' : 'Keep'),
          ),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: AppColors.error, foregroundColor: Colors.white),
            onPressed: () => Navigator.of(ctx).pop(true),
            child: Text(isHindi ? 'रद्द करें' : 'Cancel Duty'),
          ),
        ],
      ),
    );

    if (confirmed == true) {
      try {
        final client = ref.read(apiClientProvider);
        await client.cancelTeacherSubstitution(item.id);
        _loadSubstitutions();
      } catch (e) {
        if (mounted) {
          ErrorPresenter.showSnackBar(context, e);
        }
      }
    }
  }

  String _resolveSectionLabel(String sectionId) {
    for (final c in widget.classes) {
      for (final s in c.sections) {
        if (s.id == sectionId) return '${c.name} - Sec ${s.name}';
      }
    }
    return 'Class';
  }

  @override
  Widget build(BuildContext context) {
    final isHindi = VidyalayaLocalizations.of(context).isHindi;
    final filtered = _substitutions.where((s) {
      if (_statusFilter == 'All') return true;
      return s.status == _statusFilter;
    }).toList();

    return Column(
      children: [
        _buildFilterHeader(isHindi),
        const Divider(height: 1),
        Expanded(
          child: _isLoading
              ? ListView.builder(
                  padding: const EdgeInsets.all(AppSpacing.lg),
                  itemCount: 5,
                  itemBuilder: (_, __) => const AppSkeletonCard(),
                )
              : _error != null
                  ? ErrorPresenter.buildStateCard(context, _error!, onRetry: _loadSubstitutions)
                  : filtered.isEmpty
                      ? _buildEmptyState(isHindi)
                      : ListView.builder(
                          padding: const EdgeInsets.all(AppSpacing.lg),
                          itemCount: filtered.length,
                          itemBuilder: (context, index) {
                            final item = filtered[index];
                            return SubstitutionRosterCard(
                              item: item,
                              sectionLabel: _resolveSectionLabel(item.sectionId),
                              isHindi: isHindi,
                              onCancel: () => _cancelSubstitution(item, isHindi),
                            );
                          },
                        ),
        ),
      ],
    );
  }

  Widget _buildFilterHeader(bool isHindi) {
    final today = DateTime.now();
    final tomorrow = today.add(const Duration(days: 1));

    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(horizontal: AppSpacing.lg, vertical: AppSpacing.md),
      color: context.surfaceColor,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Wrap(
            spacing: AppSpacing.md,
            runSpacing: AppSpacing.sm,
            crossAxisAlignment: WrapCrossAlignment.center,
            alignment: WrapAlignment.spaceBetween,
            children: [
              Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  const Icon(Icons.swap_horiz_rounded, color: AppColors.primary, size: 22),
                  const SizedBox(width: AppSpacing.sm),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        isHindi ? 'दैनिक प्रॉक्सी एवं प्रतिस्थापन सूची' : 'Daily Proxy & Substitution Roster',
                        style: AppTypography.titleSmall,
                      ),
                      Text(
                        '${_selectedDate.day}/${_selectedDate.month}/${_selectedDate.year} • ${_substitutions.length} ${isHindi ? 'प्रॉक्सी दर्ज' : 'proxy duties'}',
                        style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
                      ),
                    ],
                  ),
                ],
              ),
              Wrap(
                spacing: AppSpacing.sm,
                runSpacing: AppSpacing.xs,
                children: [
                  ChoiceChip(
                    label: Text(isHindi ? 'आज' : 'Today'),
                    selected: _isSameDay(_selectedDate, today),
                    onSelected: (_) {
                      setState(() => _selectedDate = today);
                      _loadSubstitutions();
                    },
                  ),
                  ChoiceChip(
                    label: Text(isHindi ? 'कल' : 'Tomorrow'),
                    selected: _isSameDay(_selectedDate, tomorrow),
                    onSelected: (_) {
                      setState(() => _selectedDate = tomorrow);
                      _loadSubstitutions();
                    },
                  ),
                  OutlinedButton.icon(
                    onPressed: () async {
                      final picked = await showDatePicker(
                        context: context,
                        initialDate: _selectedDate,
                        firstDate: DateTime(2025),
                        lastDate: DateTime(2027),
                      );
                      if (picked != null) {
                        setState(() => _selectedDate = picked);
                        _loadSubstitutions();
                      }
                    },
                    icon: const Icon(Icons.calendar_today, size: 15),
                    label: Text(isHindi ? 'तिथि चुनें' : 'Select Date', style: const TextStyle(fontSize: 12)),
                  ),
                ],
              ),
            ],
          ),
          const SizedBox(height: AppSpacing.sm),
          Wrap(
            spacing: AppSpacing.sm,
            children: [
              for (final status in const ['All', 'Assigned', 'Cancelled'])
                ChoiceChip(
                  label: Text(
                    isHindi
                        ? (status == 'All' ? 'सभी' : status == 'Assigned' ? 'नियुक्त' : 'रद्द')
                        : status,
                    style: const TextStyle(fontSize: 12),
                  ),
                  selected: _statusFilter == status,
                  onSelected: (_) => setState(() => _statusFilter = status),
                ),
            ],
          ),
        ],
      ),
    );
  }

  Widget _buildEmptyState(bool isHindi) {
    return Center(
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          const Icon(Icons.check_circle_outline_rounded, size: 48, color: AppColors.success),
          const SizedBox(height: AppSpacing.md),
          Text(
            isHindi ? 'सभी नियमित शिक्षक उपस्थित हैं' : 'All regular teachers present',
            style: AppTypography.titleMedium,
          ),
          const SizedBox(height: 6),
          Text(
            isHindi ? 'इस तिथि के लिए कोई प्रतिस्थापन नहीं मिला।' : 'No proxy substitutions matching this filter.',
            style: AppTypography.bodySmall.copyWith(color: context.textSecondaryColor),
          ),
        ],
      ),
    );
  }
}
