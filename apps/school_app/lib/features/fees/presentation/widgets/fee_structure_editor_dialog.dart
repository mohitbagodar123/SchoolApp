import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:l10n/l10n.dart';
import '../../../master_data/models/class_item.dart';

class FeeHeadCategoryOption {
  final String key;
  final String label;
  final IconData icon;

  const FeeHeadCategoryOption(this.key, this.label, this.icon);
}

const List<FeeHeadCategoryOption> kFeeHeadCategories = [
  FeeHeadCategoryOption('Tuition', 'Tuition', Icons.menu_book_outlined),
  FeeHeadCategoryOption('Annual', 'Annual / Dev', Icons.account_balance_outlined),
  FeeHeadCategoryOption('Lab', 'Lab / Practical', Icons.science_outlined),
  FeeHeadCategoryOption('Activity', 'Extra-Curricular', Icons.palette_outlined),
  FeeHeadCategoryOption('Sports', 'Sports', Icons.sports_cricket_outlined),
  FeeHeadCategoryOption('Exam', 'Examination', Icons.assignment_outlined),
  FeeHeadCategoryOption('Technology', 'Smart Class / Tech', Icons.computer_outlined),
  FeeHeadCategoryOption('Transport', 'Transport / Bus', Icons.directions_bus_outlined),
  FeeHeadCategoryOption('Library', 'Library', Icons.local_library_outlined),
  FeeHeadCategoryOption('Admission', 'Admission', Icons.how_to_reg_outlined),
  FeeHeadCategoryOption('SecurityDeposit', 'Caution Money', Icons.shield_outlined),
  FeeHeadCategoryOption('Other', 'Other', Icons.receipt_long_outlined),
];

class _PresetHead {
  final String name;
  final String category;
  final double defaultAmount;
  final bool isMandatory;

  const _PresetHead(this.name, this.category, this.defaultAmount, [this.isMandatory = true]);
}

const List<_PresetHead> _kQuickPresets = [
  _PresetHead('Tuition Fee', 'Tuition', 3500),
  _PresetHead('Annual Charges', 'Annual', 2000),
  _PresetHead('Computer / Science Lab', 'Lab', 600),
  _PresetHead('Activity & Extra-Curricular', 'Activity', 500),
  _PresetHead('Sports & Athletics', 'Sports', 400),
  _PresetHead('Examination Fee', 'Exam', 500),
  _PresetHead('Smart Class / Technology', 'Technology', 350),
  _PresetHead('Transport / Bus Fee', 'Transport', 1500, false),
  _PresetHead('Library Fee', 'Library', 250),
  _PresetHead('Admission Fee', 'Admission', 5000, false),
  _PresetHead('Caution Money (Refundable)', 'SecurityDeposit', 2500, false),
];

class _EditableFeeHead {
  final TextEditingController nameController;
  final TextEditingController amountController;
  String category;
  bool isMandatory;

  _EditableFeeHead({
    required String name,
    required this.category,
    required double amount,
    this.isMandatory = true,
  })  : nameController = TextEditingController(text: name),
        amountController = TextEditingController(text: amount > 0 ? amount.toStringAsFixed(0) : '');

  double get amount => double.tryParse(amountController.text.trim()) ?? 0;

  void dispose() {
    nameController.dispose();
    amountController.dispose();
  }
}

class FeeStructureEditorResult {
  final String academicYearId;
  final String classRoomId;
  final String className;
  final String termName;
  final DateTime dueDate;
  final String upiVpa;
  final bool isActive;
  final List<Map<String, dynamic>> items;

  const FeeStructureEditorResult({
    required this.academicYearId,
    required this.classRoomId,
    required this.className,
    required this.termName,
    required this.dueDate,
    required this.upiVpa,
    required this.isActive,
    required this.items,
  });
}

class FeeStructureEditorDialog extends StatefulWidget {
  final List<ClassRoomItem> classes;
  final List<Map<String, dynamic>> academicYears;
  final Map<String, dynamic>? initialStructure;
  final bool isClone;

  const FeeStructureEditorDialog({
    super.key,
    required this.classes,
    required this.academicYears,
    this.initialStructure,
    this.isClone = false,
  });

  static Future<FeeStructureEditorResult?> show(
    BuildContext context, {
    required List<ClassRoomItem> classes,
    required List<Map<String, dynamic>> academicYears,
    Map<String, dynamic>? initialStructure,
    bool isClone = false,
  }) {
    return showDialog<FeeStructureEditorResult>(
      context: context,
      barrierDismissible: false,
      builder: (ctx) => FeeStructureEditorDialog(
        classes: classes,
        academicYears: academicYears,
        initialStructure: initialStructure,
        isClone: isClone,
      ),
    );
  }

  @override
  State<FeeStructureEditorDialog> createState() => _FeeStructureEditorDialogState();
}

class _FeeStructureEditorDialogState extends State<FeeStructureEditorDialog> {
  final _formKey = GlobalKey<FormState>();
  bool _submitted = false;
  late String _selectedYearId;
  late String _selectedClassId;
  late TextEditingController _termController;
  late TextEditingController _upiController;
  late DateTime _dueDate;
  late bool _isActive;
  final List<_EditableFeeHead> _heads = [];

  bool get _isEditing => widget.initialStructure != null && !widget.isClone;

  static const List<String> _termSuggestions = [
    'April 2026',
    'May 2026',
    'June 2026',
    'Term 1 (Apr-Jun)',
    'Term 2 (Jul-Sep)',
    'Term 3 (Oct-Dec)',
    'Term 4 (Jan-Mar)',
    'Annual 2026-27',
  ];

  @override
  void initState() {
    super.initState();
    final initial = widget.initialStructure;

    _selectedYearId = initial?['academicYearId']?.toString() ??
        (widget.academicYears.isNotEmpty ? widget.academicYears.first['id'].toString() : '');

    final initialClassId = initial?['classRoomId']?.toString() ?? '';
    if (!widget.isClone && widget.classes.any((c) => c.id == initialClassId)) {
      _selectedClassId = initialClassId;
    } else if (widget.isClone && widget.classes.length > 1) {
      _selectedClassId = widget.classes.firstWhere((c) => c.id != initialClassId, orElse: () => widget.classes.first).id;
    } else {
      _selectedClassId = widget.classes.isNotEmpty ? widget.classes.first.id : '';
    }

    _termController = TextEditingController(text: initial?['termName']?.toString() ?? 'April 2026');
    _upiController = TextEditingController(text: initial?['upiVpa']?.toString() ?? 'vidyalaya@sbi');
    _isActive = initial?['isActive'] as bool? ?? true;

    final rawDue = initial?['dueDate']?.toString();
    _dueDate = (rawDue != null ? DateTime.tryParse(rawDue) : null) ?? DateTime.now().add(const Duration(days: 15));

    final rawItems = initial?['items'] as List<dynamic>? ?? [];
    if (rawItems.isNotEmpty) {
      for (final raw in rawItems) {
        if (raw is Map) {
          _heads.add(_EditableFeeHead(
            name: raw['headName']?.toString() ?? '',
            category: raw['category']?.toString() ?? 'Tuition',
            amount: (raw['amount'] as num?)?.toDouble() ?? 0,
            isMandatory: raw['isMandatory'] as bool? ?? true,
          ));
        }
      }
    } else {
      _heads.add(_EditableFeeHead(name: 'Tuition Fee', category: 'Tuition', amount: 3500));
    }
  }

  @override
  void dispose() {
    _termController.dispose();
    _upiController.dispose();
    for (final h in _heads) {
      h.dispose();
    }
    super.dispose();
  }

  double get _totalAmount => _heads.fold(0.0, (sum, h) => sum + h.amount);

  void _addPreset(_PresetHead preset) {
    setState(() {
      _heads.add(_EditableFeeHead(
        name: preset.name,
        category: preset.category,
        amount: preset.defaultAmount,
        isMandatory: preset.isMandatory,
      ));
    });
  }

  void _addBlankHead() {
    setState(() {
      _heads.add(_EditableFeeHead(name: '', category: 'Other', amount: 0));
    });
  }

  void _removeHead(int index) {
    if (_heads.length <= 1) return;
    setState(() {
      final removed = _heads.removeAt(index);
      removed.dispose();
    });
  }

  Future<void> _pickDueDate() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _dueDate,
      firstDate: DateTime(2024),
      lastDate: DateTime(2030),
    );
    if (picked != null) {
      setState(() => _dueDate = picked);
    }
  }

  void _submit() {
    if (!(_formKey.currentState?.validate() ?? false)) {
      setState(() => _submitted = true);
      return;
    }
    if (_selectedClassId.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Please select a class.'), backgroundColor: AppColors.error),
      );
      return;
    }

    final selectedClass = widget.classes.firstWhere(
      (c) => c.id == _selectedClassId,
      orElse: () => ClassRoomItem(id: _selectedClassId, name: widget.initialStructure?['className']?.toString() ?? 'Class'),
    );

    final items = _heads
        .map((h) => {
              'headName': h.nameController.text.trim(),
              'category': h.category,
              'amount': h.amount,
              'isMandatory': h.isMandatory,
            })
        .toList();

    Navigator.of(context).pop(FeeStructureEditorResult(
      academicYearId: _selectedYearId,
      classRoomId: selectedClass.id,
      className: selectedClass.name,
      termName: _termController.text.trim(),
      dueDate: _dueDate,
      upiVpa: _upiController.text.trim().isEmpty ? 'vidyalaya@upi' : _upiController.text.trim(),
      isActive: _isActive,
      items: items,
    ));
  }

  @override
  Widget build(BuildContext context) {
    final title = widget.isClone
        ? 'Copy Fee Structure to Class'
        : _isEditing
            ? 'Edit Class Fee Structure'
            : 'Configure Class Fee Structure';

    return Dialog(
      insetPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 24),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 720, maxHeight: 780),
        child: Column(
          children: [
            // Header
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 16, 12, 12),
              child: Row(
                children: [
                  const Icon(Icons.account_balance_wallet_outlined, color: AppColors.primary),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Text(title, style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold)),
                  ),
                  IconButton(
                    icon: const Icon(Icons.close),
                    onPressed: () => Navigator.of(context).pop(),
                  ),
                ],
              ),
            ),
            const Divider(height: 1),

            // Body
            Expanded(
              child: Form(
                key: _formKey,
                autovalidateMode: _submitted ? AutovalidateMode.onUserInteraction : AutovalidateMode.disabled,
                child: ListView(
                  padding: const EdgeInsets.all(20),
                  children: [
                    // Class & Academic Year
                    Row(
                      children: [
                        Expanded(
                          child: DropdownButtonFormField<String>(
                            value: widget.classes.any((c) => c.id == _selectedClassId) ? _selectedClassId : null,
                            decoration: InputDecoration(
                              labelText: 'Class *',
                              border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                              contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                            ),
                            items: widget.classes
                                .map((c) => DropdownMenuItem(value: c.id, child: Text(c.name)))
                                .toList(),
                            onChanged: _isEditing
                                ? null
                                : (v) {
                                    if (v != null) setState(() => _selectedClassId = v);
                                  },
                            validator: AppValidators.requiredSelection<String>(VidyalayaLocalizations.of(context)),
                          ),
                        ),
                        if (widget.academicYears.isNotEmpty) ...[
                          const SizedBox(width: 12),
                          Expanded(
                            child: DropdownButtonFormField<String>(
                              value: widget.academicYears.any((y) => y['id'].toString() == _selectedYearId)
                                  ? _selectedYearId
                                  : widget.academicYears.first['id'].toString(),
                              decoration: InputDecoration(
                                labelText: 'Academic Year *',
                                border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                                contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                              ),
                              items: widget.academicYears
                                  .map((y) => DropdownMenuItem(
                                        value: y['id'].toString(),
                                        child: Text((y['name'] ?? y['label'] ?? 'Academic Year').toString()),
                                      ))
                                  .toList(),
                              onChanged: _isEditing
                                  ? null
                                  : (v) {
                                      if (v != null) setState(() => _selectedYearId = v);
                                    },
                            ),
                          ),
                        ],
                      ],
                    ),
                    const SizedBox(height: 12),

                    // Term, Due Date, UPI VPA
                    Row(
                      children: [
                        Expanded(
                          flex: 2,
                          child: TextFormField(
                            controller: _termController,
                            decoration: InputDecoration(
                              labelText: 'Term / Billing Month *',
                              hintText: 'e.g. April 2026 or Term 1',
                              border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                              contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                              suffixIcon: PopupMenuButton<String>(
                                icon: const Icon(Icons.arrow_drop_down),
                                tooltip: 'Pick common term',
                                onSelected: (v) => setState(() => _termController.text = v),
                                itemBuilder: (_) => _termSuggestions
                                    .map((t) => PopupMenuItem(value: t, child: Text(t)))
                                    .toList(),
                              ),
                            ),
                            validator: AppValidators.required(VidyalayaLocalizations.of(context)),
                          ),
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: InkWell(
                            onTap: _pickDueDate,
                            borderRadius: BorderRadius.circular(10),
                            child: InputDecorator(
                              decoration: InputDecoration(
                                labelText: 'Due Date',
                                border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                                contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                                suffixIcon: const Icon(Icons.calendar_today, size: 18),
                              ),
                              child: Text(
                                '${_dueDate.day.toString().padLeft(2, '0')}/${_dueDate.month.toString().padLeft(2, '0')}/${_dueDate.year}',
                                style: const TextStyle(fontSize: 14),
                              ),
                            ),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 12),

                    Row(
                      children: [
                        Expanded(
                          child: TextFormField(
                            controller: _upiController,
                            decoration: InputDecoration(
                              labelText: 'School UPI VPA',
                              hintText: 'e.g. schoolname@sbi',
                              border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                              contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                            ),
                          ),
                        ),
                        if (_isEditing) ...[
                          const SizedBox(width: 12),
                          FilterChip(
                            label: Text(_isActive ? 'Active' : 'Inactive'),
                            selected: _isActive,
                            selectedColor: AppColors.success.withValues(alpha: 0.15),
                            onSelected: (v) => setState(() => _isActive = v),
                          ),
                        ],
                      ],
                    ),
                    const SizedBox(height: 18),

                    // Quick-Add Preset Chips
                    Text(
                      'Quick-Add Indian K-12 Fee Components',
                      style: AppTypography.bodySmall.copyWith(fontWeight: FontWeight.bold, color: context.textSecondaryColor),
                    ),
                    const SizedBox(height: 8),
                    Wrap(
                      spacing: 6,
                      runSpacing: 6,
                      children: _kQuickPresets.map((preset) {
                        return ActionChip(
                          avatar: const Icon(Icons.add, size: 15),
                          label: Text(preset.name, style: const TextStyle(fontSize: 12)),
                          onPressed: () => _addPreset(preset),
                        );
                      }).toList(),
                    ),
                    const SizedBox(height: 18),

                    // Fee Components List
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(
                          'Fee Breakdown (${_heads.length} components)',
                          style: AppTypography.titleSmall.copyWith(fontWeight: FontWeight.bold),
                        ),
                        TextButton.icon(
                          onPressed: _addBlankHead,
                          icon: const Icon(Icons.add_circle_outline, size: 18),
                          label: const Text('Add Custom Head'),
                        ),
                      ],
                    ),
                    const SizedBox(height: 8),

                    ...List.generate(_heads.length, (index) {
                      final head = _heads[index];
                      return Container(
                        margin: const EdgeInsets.only(bottom: 10),
                        padding: const EdgeInsets.all(12),
                        decoration: BoxDecoration(
                          color: context.backgroundColor,
                          borderRadius: BorderRadius.circular(12),
                          border: Border.all(color: context.borderColor),
                        ),
                        child: Column(
                          children: [
                            Row(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Expanded(
                                  flex: 3,
                                  child: TextFormField(
                                    controller: head.nameController,
                                    decoration: InputDecoration(
                                      labelText: 'Fee Head Name *',
                                      hintText: 'e.g. Tuition Fee',
                                      isDense: true,
                                      filled: true,
                                      fillColor: context.surfaceColor,
                                      border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                                    ),
                                    validator: AppValidators.required(VidyalayaLocalizations.of(context)),
                                  ),
                                ),
                                const SizedBox(width: 8),
                                Expanded(
                                  flex: 2,
                                  child: DropdownButtonFormField<String>(
                                    value: kFeeHeadCategories.any((c) => c.key == head.category) ? head.category : 'Other',
                                    isExpanded: true,
                                    decoration: InputDecoration(
                                      labelText: 'Category',
                                      isDense: true,
                                      filled: true,
                                      fillColor: context.surfaceColor,
                                      border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                                    ),
                                    items: kFeeHeadCategories
                                        .map((c) => DropdownMenuItem(
                                              value: c.key,
                                              child: Text(c.label, overflow: TextOverflow.ellipsis, style: const TextStyle(fontSize: 13)),
                                            ))
                                        .toList(),
                                    onChanged: (v) {
                                      if (v != null) setState(() => head.category = v);
                                    },
                                  ),
                                ),
                                const SizedBox(width: 8),
                                Expanded(
                                  flex: 2,
                                  child: TextFormField(
                                    controller: head.amountController,
                                    keyboardType: TextInputType.number,
                                    inputFormatters: AppInputFormatters.decimal(),
                                    decoration: InputDecoration(
                                      labelText: 'Amount (₹) *',
                                      isDense: true,
                                      filled: true,
                                      fillColor: context.surfaceColor,
                                      border: OutlineInputBorder(borderRadius: BorderRadius.circular(8)),
                                    ),
                                    onChanged: (_) => setState(() {}),
                                    validator: AppValidators.positiveNumber(VidyalayaLocalizations.of(context)),
                                  ),
                                ),
                                IconButton(
                                  tooltip: 'Remove head',
                                  icon: Icon(
                                    Icons.delete_outline,
                                    color: _heads.length > 1 ? AppColors.error : context.textSecondaryColor.withValues(alpha: 0.4),
                                  ),
                                  onPressed: _heads.length > 1 ? () => _removeHead(index) : null,
                                ),
                              ],
                            ),
                            const SizedBox(height: 6),
                            Row(
                              children: [
                                SizedBox(
                                  height: 24,
                                  child: Checkbox(
                                    value: head.isMandatory,
                                    onChanged: (v) => setState(() => head.isMandatory = v ?? true),
                                  ),
                                ),
                                GestureDetector(
                                  onTap: () => setState(() => head.isMandatory = !head.isMandatory),
                                  child: Text(
                                    head.isMandatory ? 'Mandatory for all students in class' : 'Optional / Selective head',
                                    style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
                                  ),
                                ),
                              ],
                            ),
                          ],
                        ),
                      );
                    }),
                  ],
                ),
              ),
            ),

            // Footer with Live Total & Save
            const Divider(height: 1),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 14),
              child: SizedBox(
                width: double.infinity,
                child: Wrap(
                  alignment: WrapAlignment.spaceBetween,
                  runAlignment: WrapAlignment.end,
                  spacing: 12,
                  runSpacing: 10,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text('Total Fee per Student', style: TextStyle(fontSize: 12, color: context.textSecondaryColor)),
                        Text(
                          '₹ ${_totalAmount.toStringAsFixed(0)}',
                          style: AppTypography.titleLarge.copyWith(fontWeight: FontWeight.bold, color: AppColors.primary),
                        ),
                      ],
                    ),
                    Wrap(
                      spacing: 10,
                      runSpacing: 8,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        TextButton(
                          onPressed: () => Navigator.of(context).pop(),
                          child: const Text('Cancel'),
                        ),
                        ElevatedButton.icon(
                          onPressed: _submit,
                          style: ElevatedButton.styleFrom(
                            backgroundColor: AppColors.primary,
                            foregroundColor: Colors.white,
                            padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
                            shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
                          ),
                          icon: const Icon(Icons.check, size: 18),
                          label: Text(_isEditing ? 'Save Changes' : 'Save Fee Structure'),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
