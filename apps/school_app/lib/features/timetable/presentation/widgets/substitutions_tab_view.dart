import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../../master_data/models/class_item.dart';
import '../../models/timetable_item.dart';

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
  String? _errorMessage;
  List<TeacherSubstitutionItem> _substitutions = [];
  DateTime _selectedDate = DateTime.now();

  @override
  void initState() {
    super.initState();
    _loadSubstitutions();
  }

  Future<void> _loadSubstitutions() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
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
          _errorMessage = e.toString().replaceAll('Exception:', '').trim();
        });
      }
    }
  }

  Future<void> _cancelSubstitution(TeacherSubstitutionItem item) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Cancel Proxy Duty'),
        content: Text('Are you sure you want to cancel proxy assignment for ${item.substituteTeacherName} on Period ${item.periodNumber}?'),
        actions: [
          TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Keep')),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: AppColors.error, foregroundColor: Colors.white),
            onPressed: () => Navigator.of(ctx).pop(true),
            child: const Text('Cancel Duty'),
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
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Failed: $e'), backgroundColor: AppColors.error),
          );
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
    return 'Class 10-A';
  }

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        // Header Date Filter
        Container(
          padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
          color: AppColors.surface,
          child: Row(
            children: [
              const Icon(Icons.swap_horiz_rounded, color: AppColors.primary, size: 24),
              const SizedBox(width: 10),
              Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('Daily Proxy & Substitution Roster', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 15)),
                  Text(
                    '${_selectedDate.day}/${_selectedDate.month}/${_selectedDate.year} • ${_substitutions.length} proxy duty recorded',
                    style: const TextStyle(fontSize: 12, color: AppColors.textSecondary),
                  ),
                ],
              ),
              const Spacer(),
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
                icon: const Icon(Icons.calendar_today, size: 16),
                label: const Text('Select Date', style: TextStyle(fontSize: 12)),
              ),
            ],
          ),
        ),
        const Divider(height: 1),

        // List
        Expanded(
          child: _isLoading
              ? const Center(child: CircularProgressIndicator())
              : _errorMessage != null
                  ? Center(child: Text(_errorMessage!, style: const TextStyle(color: AppColors.error)))
                  : _substitutions.isEmpty
                      ? Center(
                          child: Column(
                            mainAxisAlignment: MainAxisAlignment.center,
                            children: [
                              const Icon(Icons.check_circle_outline_rounded, size: 48, color: AppColors.success),
                              const SizedBox(height: 12),
                              const Text('All regular teachers present', style: TextStyle(fontWeight: FontWeight.bold, fontSize: 16)),
                              const SizedBox(height: 6),
                              const Text('No proxy substitutions needed for this date.', style: TextStyle(fontSize: 13, color: AppColors.textSecondary)),
                            ],
                          ),
                        )
                      : ListView.builder(
                          padding: const EdgeInsets.all(16),
                          itemCount: _substitutions.length,
                          itemBuilder: (context, index) {
                            final item = _substitutions[index];
                            final isCancelled = item.status == 'Cancelled';

                            return Card(
                              elevation: 0,
                              margin: const EdgeInsets.only(bottom: 10),
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(12),
                                side: BorderSide(
                                  color: isCancelled ? AppColors.divider : const Color(0xFFF59E0B).withValues(alpha: 0.4),
                                ),
                              ),
                              child: Padding(
                                padding: const EdgeInsets.all(14),
                                child: Row(
                                  children: [
                                    Container(
                                      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                                      decoration: BoxDecoration(
                                        color: isCancelled
                                            ? AppColors.divider
                                            : const Color(0xFFF59E0B).withValues(alpha: 0.12),
                                        borderRadius: BorderRadius.circular(8),
                                      ),
                                      child: Column(
                                        children: [
                                          Text(
                                            'P${item.periodNumber}',
                                            style: TextStyle(
                                              fontWeight: FontWeight.bold,
                                              fontSize: 16,
                                              color: isCancelled ? AppColors.textSecondary : const Color(0xFFD97706),
                                            ),
                                          ),
                                          const Text('Period', style: TextStyle(fontSize: 10, color: AppColors.textMuted)),
                                        ],
                                      ),
                                    ),
                                    const SizedBox(width: 14),
                                    Expanded(
                                      child: Column(
                                        crossAxisAlignment: CrossAxisAlignment.start,
                                        children: [
                                          Row(
                                            children: [
                                              Text(
                                                _resolveSectionLabel(item.sectionId),
                                                style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 14),
                                              ),
                                              const SizedBox(width: 8),
                                              Container(
                                                padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                                                decoration: BoxDecoration(
                                                  color: AppColors.primary.withValues(alpha: 0.1),
                                                  borderRadius: BorderRadius.circular(4),
                                                ),
                                                child: Text(
                                                  item.subjectName,
                                                  style: const TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: AppColors.primary),
                                                ),
                                              ),
                                            ],
                                          ),
                                          const SizedBox(height: 4),
                                          Row(
                                            children: [
                                              Text(
                                                item.originalTeacherName,
                                                style: const TextStyle(
                                                  fontSize: 12,
                                                  color: AppColors.error,
                                                  decoration: TextDecoration.lineThrough,
                                                ),
                                              ),
                                              const SizedBox(width: 6),
                                              const Icon(Icons.arrow_forward_rounded, size: 14, color: AppColors.textMuted),
                                              const SizedBox(width: 6),
                                              Text(
                                                item.substituteTeacherName,
                                                style: const TextStyle(
                                                  fontSize: 13,
                                                  fontWeight: FontWeight.bold,
                                                  color: AppColors.success,
                                                ),
                                              ),
                                            ],
                                          ),
                                          const SizedBox(height: 2),
                                          Text(
                                            'Reason: ${item.reason}',
                                            style: const TextStyle(fontSize: 11, color: AppColors.textSecondary),
                                          ),
                                        ],
                                      ),
                                    ),
                                    if (!isCancelled)
                                      IconButton(
                                        tooltip: 'Cancel Proxy',
                                        icon: const Icon(Icons.cancel_outlined, color: AppColors.error),
                                        onPressed: () => _cancelSubstitution(item),
                                      )
                                    else
                                      Container(
                                        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                                        decoration: BoxDecoration(
                                          color: AppColors.divider,
                                          borderRadius: BorderRadius.circular(4),
                                        ),
                                        child: const Text('Cancelled', style: TextStyle(fontSize: 11, color: AppColors.textMuted)),
                                      ),
                                  ],
                                ),
                              ),
                            );
                          },
                        ),
        ),
      ],
    );
  }
}
