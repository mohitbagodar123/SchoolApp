import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../../core/state/app_providers.dart';
import '../../models/timetable_item.dart';

class SubstitutionAssignDialog extends ConsumerStatefulWidget {
  final String sectionId;
  final String classSectionLabel;
  final int periodNumber;
  final String subjectName;
  final String originalTeacherStaffId;
  final String originalTeacherName;
  final String? timetableSlotId;

  const SubstitutionAssignDialog({
    super.key,
    required this.sectionId,
    required this.classSectionLabel,
    required this.periodNumber,
    required this.subjectName,
    required this.originalTeacherStaffId,
    required this.originalTeacherName,
    this.timetableSlotId,
  });

  @override
  ConsumerState<SubstitutionAssignDialog> createState() => _SubstitutionAssignDialogState();
}

class _SubstitutionAssignDialogState extends ConsumerState<SubstitutionAssignDialog> {
  final _reasonController = TextEditingController(text: 'Approved Leave');

  bool _isLoading = true;
  bool _isSubmitting = false;
  String? _errorMessage;

  List<AvailableSubstituteItem> _availableTeachers = [];
  String? _selectedSubstituteId;

  late DateTime _selectedDate;

  @override
  void initState() {
    super.initState();
    _selectedDate = DateTime.now();
    _loadAvailableSubstitutes();
  }

  @override
  void dispose() {
    _reasonController.dispose();
    super.dispose();
  }

  Future<void> _loadAvailableSubstitutes() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      final dateFormatted =
          '${_selectedDate.year.toString().padLeft(4, '0')}-${_selectedDate.month.toString().padLeft(2, '0')}-${_selectedDate.day.toString().padLeft(2, '0')}';

      final rawList = await client.getAvailableSubstitutes(
        date: dateFormatted,
        periodNumber: widget.periodNumber,
        sectionId: widget.sectionId,
      );

      final list = rawList
          .whereType<Map<String, dynamic>>()
          .map((j) => AvailableSubstituteItem.fromJson(j))
          .where((t) => t.staffId != widget.originalTeacherStaffId)
          .toList();

      if (mounted) {
        setState(() {
          _availableTeachers = list;
          // Pre-select first free teacher
          final firstFree = list.where((t) => t.isFree).toList();
          if (firstFree.isNotEmpty) {
            _selectedSubstituteId = firstFree.first.staffId;
          } else if (list.isNotEmpty) {
            _selectedSubstituteId = list.first.staffId;
          }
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

  Future<void> _submit() async {
    if (_selectedSubstituteId == null) {
      setState(() => _errorMessage = 'Please select a substitute teacher');
      return;
    }

    setState(() {
      _isSubmitting = true;
      _errorMessage = null;
    });

    try {
      final client = ref.read(apiClientProvider);
      final dateFormatted =
          '${_selectedDate.year.toString().padLeft(4, '0')}-${_selectedDate.month.toString().padLeft(2, '0')}-${_selectedDate.day.toString().padLeft(2, '0')}';

      final selectedTeacher = _availableTeachers.firstWhere((t) => t.staffId == _selectedSubstituteId);

      await client.assignTeacherSubstitution({
        'date': dateFormatted,
        'timetableSlotId': widget.timetableSlotId,
        'sectionId': widget.sectionId,
        'periodNumber': widget.periodNumber,
        'subjectName': widget.subjectName,
        'originalTeacherStaffId': widget.originalTeacherStaffId,
        'originalTeacherName': widget.originalTeacherName,
        'substituteTeacherStaffId': selectedTeacher.staffId,
        'substituteTeacherName': selectedTeacher.fullName,
        'reason': _reasonController.text.trim().isEmpty ? 'Teacher Leave' : _reasonController.text.trim(),
      });

      if (mounted) {
        Navigator.of(context).pop(true);
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isSubmitting = false;
          _errorMessage = e.toString().replaceAll('Exception:', '').trim();
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Dialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 520),
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              // Header
              Row(
                children: [
                  Container(
                    padding: const EdgeInsets.all(8),
                    decoration: BoxDecoration(
                      color: AppColors.secondary.withValues(alpha: 0.1),
                      shape: BoxShape.circle,
                    ),
                    child: const Icon(Icons.sync_alt_rounded, color: AppColors.secondary, size: 24),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text(
                          'Assign Proxy / Substitute Teacher',
                          style: TextStyle(fontSize: 17, fontWeight: FontWeight.bold, color: AppColors.textPrimary),
                        ),
                        Text(
                          '${widget.classSectionLabel} • Period ${widget.periodNumber} (${widget.subjectName})',
                          style: const TextStyle(fontSize: 13, color: AppColors.textSecondary),
                        ),
                      ],
                    ),
                  ),
                  IconButton(
                    icon: const Icon(Icons.close, color: AppColors.textSecondary),
                    onPressed: () => Navigator.of(context).pop(false),
                  ),
                ],
              ),
              const SizedBox(height: 16),

              // Original Teacher Alert Box
              Container(
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: AppColors.warning.withValues(alpha: 0.08),
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(color: AppColors.warning.withValues(alpha: 0.3)),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.person_off_outlined, color: AppColors.warning, size: 20),
                    const SizedBox(width: 10),
                    Expanded(
                      child: Text(
                        'Original Teacher: ${widget.originalTeacherName} is unavailable.',
                        style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: AppColors.textPrimary),
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 16),

              if (_errorMessage != null) ...[
                Container(
                  padding: const EdgeInsets.all(10),
                  decoration: BoxDecoration(
                    color: AppColors.error.withValues(alpha: 0.1),
                    borderRadius: BorderRadius.circular(8),
                    border: Border.all(color: AppColors.error.withValues(alpha: 0.3)),
                  ),
                  child: Text(_errorMessage!, style: const TextStyle(color: AppColors.error, fontSize: 13)),
                ),
                const SizedBox(height: 16),
              ],

              // Substitute Selection
              const Text(
                'Select Free Substitute Teacher:',
                style: TextStyle(fontSize: 13, fontWeight: FontWeight.bold, color: AppColors.textPrimary),
              ),
              const SizedBox(height: 8),

              if (_isLoading)
                const Center(child: Padding(padding: EdgeInsets.all(24), child: CircularProgressIndicator()))
              else if (_availableTeachers.isEmpty)
                const Padding(
                  padding: EdgeInsets.all(16),
                  child: Text('No other teachers found in school directory.', style: TextStyle(color: AppColors.textSecondary)),
                )
              else
                Container(
                  constraints: const BoxConstraints(maxHeight: 220),
                  decoration: BoxDecoration(
                    borderRadius: BorderRadius.circular(10),
                    border: Border.all(color: AppColors.divider),
                  ),
                  child: ListView.separated(
                    shrinkWrap: true,
                    itemCount: _availableTeachers.length,
                    separatorBuilder: (_, __) => const Divider(height: 1),
                    itemBuilder: (context, index) {
                      final t = _availableTeachers[index];
                      final isSelected = t.staffId == _selectedSubstituteId;

                      return InkWell(
                        onTap: () => setState(() => _selectedSubstituteId = t.staffId),
                        child: Container(
                          color: isSelected ? AppColors.primary.withValues(alpha: 0.08) : Colors.transparent,
                          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                          child: Row(
                            children: [
                              Radio<String>(
                                value: t.staffId,
                                groupValue: _selectedSubstituteId,
                                onChanged: (val) {
                                  if (val != null) setState(() => _selectedSubstituteId = val);
                                },
                              ),
                              Expanded(
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Row(
                                      children: [
                                        Text(t.fullName, style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 14)),
                                        const SizedBox(width: 6),
                                        Text('(${t.employeeCode})', style: const TextStyle(fontSize: 12, color: AppColors.textSecondary)),
                                      ],
                                    ),
                                    Text('${t.designation} • ${t.totalPeriodsToday} period(s) today', style: const TextStyle(fontSize: 12, color: AppColors.textSecondary)),
                                  ],
                                ),
                              ),
                              Container(
                                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                                decoration: BoxDecoration(
                                  color: t.isFree ? AppColors.success.withValues(alpha: 0.1) : AppColors.error.withValues(alpha: 0.1),
                                  borderRadius: BorderRadius.circular(6),
                                ),
                                child: Text(
                                  t.isFree ? 'Free' : 'Busy',
                                  style: TextStyle(
                                    fontSize: 11,
                                    fontWeight: FontWeight.bold,
                                    color: t.isFree ? AppColors.success : AppColors.error,
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ),
                      );
                    },
                  ),
                ),
              const SizedBox(height: 14),

              // Reason
              TextFormField(
                controller: _reasonController,
                decoration: const InputDecoration(
                  labelText: 'Substitution Reason',
                  hintText: 'e.g. Approved Casual Leave / Medical',
                  prefixIcon: Icon(Icons.description_outlined),
                ),
              ),
              const SizedBox(height: 24),

              // Actions
              Row(
                mainAxisAlignment: MainAxisAlignment.end,
                children: [
                  TextButton(
                    onPressed: _isSubmitting ? null : () => Navigator.of(context).pop(false),
                    child: const Text('Cancel'),
                  ),
                  const SizedBox(width: 8),
                  ElevatedButton(
                    onPressed: _isSubmitting ? null : _submit,
                    style: ElevatedButton.styleFrom(
                      backgroundColor: AppColors.primary,
                      foregroundColor: Colors.white,
                      padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                    ),
                    child: _isSubmitting
                        ? const SizedBox(
                            width: 20,
                            height: 20,
                            child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                          )
                        : const Text('Confirm Proxy Duty'),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}
