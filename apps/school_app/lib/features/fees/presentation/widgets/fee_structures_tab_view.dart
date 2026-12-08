import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import '../../../master_data/models/class_item.dart';
import 'fee_structure_editor_dialog.dart';

class FeeStructuresTabView extends StatefulWidget {
  final List<Map<String, dynamic>> structures;
  final List<ClassRoomItem> classes;
  final List<Map<String, dynamic>> academicYears;
  final bool isLoading;
  final Future<void> Function() onRefresh;
  final Future<void> Function(FeeStructureEditorResult result) onCreateStructure;
  final Future<void> Function(String id, FeeStructureEditorResult result) onUpdateStructure;
  final Future<void> Function(String id) onDeleteStructure;
  final Future<void> Function(String structureId, String? sectionId, double concession) onPublishInvoices;

  const FeeStructuresTabView({
    super.key,
    required this.structures,
    required this.classes,
    required this.academicYears,
    required this.isLoading,
    required this.onRefresh,
    required this.onCreateStructure,
    required this.onUpdateStructure,
    required this.onDeleteStructure,
    required this.onPublishInvoices,
  });

  @override
  State<FeeStructuresTabView> createState() => _FeeStructuresTabViewState();
}

class _FeeStructuresTabViewState extends State<FeeStructuresTabView> {
  String _selectedClassFilter = 'All';

  List<String> get _classOptions {
    final names = <String>{'All'};
    for (final c in widget.classes) {
      names.add(c.name);
    }
    for (final s in widget.structures) {
      final cls = s['className']?.toString();
      if (cls != null && cls.isNotEmpty) names.add(cls);
    }
    return names.toList();
  }

  List<Map<String, dynamic>> get _filteredStructures {
    if (_selectedClassFilter == 'All') return widget.structures;
    return widget.structures
        .where((s) => (s['className']?.toString() ?? '') == _selectedClassFilter)
        .toList();
  }

  Future<void> _openCreate() async {
    final res = await FeeStructureEditorDialog.show(
      context,
      classes: widget.classes,
      academicYears: widget.academicYears,
    );
    if (res != null) {
      await widget.onCreateStructure(res);
    }
  }

  Future<void> _openEdit(Map<String, dynamic> structure) async {
    final res = await FeeStructureEditorDialog.show(
      context,
      classes: widget.classes,
      academicYears: widget.academicYears,
      initialStructure: structure,
      isClone: false,
    );
    if (res != null) {
      await widget.onUpdateStructure(structure['id'].toString(), res);
    }
  }

  Future<void> _openClone(Map<String, dynamic> structure) async {
    final res = await FeeStructureEditorDialog.show(
      context,
      classes: widget.classes,
      academicYears: widget.academicYears,
      initialStructure: structure,
      isClone: true,
    );
    if (res != null) {
      await widget.onCreateStructure(res);
    }
  }

  Future<void> _confirmDelete(Map<String, dynamic> structure) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Remove Fee Structure?'),
        content: Text(
          'Remove "${structure['className']} - ${structure['termName']}"?\n\n'
          'If invoices have already been issued from this structure, it will be marked inactive for audit safety.',
        ),
        actions: [
          TextButton(onPressed: () => Navigator.of(ctx).pop(false), child: const Text('Cancel')),
          ElevatedButton(
            onPressed: () => Navigator.of(ctx).pop(true),
            style: ElevatedButton.styleFrom(backgroundColor: AppColors.error, foregroundColor: Colors.white),
            child: const Text('Remove'),
          ),
        ],
      ),
    );
    if (confirmed == true) {
      await widget.onDeleteStructure(structure['id'].toString());
    }
  }

  Future<void> _openPublishDialog(Map<String, dynamic> structure) async {
    final classRoomId = structure['classRoomId']?.toString() ?? '';
    final matchingClass = widget.classes.where((c) => c.id == classRoomId).firstOrNull;
    final sections = matchingClass?.sections ?? const <SectionItem>[];

    String? selectedSectionId; // null = Entire Class
    final concessionController = TextEditingController(text: '0');

    final result = await showDialog<({String? sectionId, double concession})?>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: Text('Publish Invoices: ${structure['className']}'),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Generate "${structure['termName']}" invoices (₹${((structure['totalAmount'] as num?)?.toDouble() ?? 0).toStringAsFixed(0)}) for active students. Already-invoiced students are skipped automatically.',
                style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
              ),
              const SizedBox(height: 16),
              DropdownButtonFormField<String?>(
                value: selectedSectionId,
                decoration: InputDecoration(
                  labelText: 'Target Scope',
                  border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                  contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                ),
                items: [
                  const DropdownMenuItem<String?>(
                    value: null,
                    child: Text('All Sections in Class'),
                  ),
                  ...sections.map((s) => DropdownMenuItem<String?>(
                        value: s.id,
                        child: Text('Section ${s.name}'),
                      )),
                ],
                onChanged: (v) => setDialogState(() => selectedSectionId = v),
              ),
              const SizedBox(height: 12),
              TextField(
                controller: concessionController,
                keyboardType: TextInputType.number,
                inputFormatters: [FilteringTextInputFormatter.allow(RegExp(r'[0-9.]'))],
                decoration: InputDecoration(
                  labelText: 'Default Concession / Discount (₹)',
                  border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                  contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                ),
              ),
            ],
          ),
          actions: [
            TextButton(onPressed: () => Navigator.of(ctx).pop(), child: const Text('Cancel')),
            ElevatedButton.icon(
              onPressed: () {
                final concession = double.tryParse(concessionController.text.trim()) ?? 0;
                Navigator.of(ctx).pop((sectionId: selectedSectionId, concession: concession));
              },
              style: ElevatedButton.styleFrom(backgroundColor: AppColors.primary, foregroundColor: Colors.white),
              icon: const Icon(Icons.publish_outlined, size: 18),
              label: const Text('Publish Invoices'),
            ),
          ],
        ),
      ),
    );
    concessionController.dispose();

    if (result != null) {
      await widget.onPublishInvoices(
        structure['id'].toString(),
        result.sectionId,
        result.concession,
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    if (widget.isLoading) {
      return const AppLoader.page();
    }

    final filtered = _filteredStructures;

    return RefreshIndicator(
      onRefresh: widget.onRefresh,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          // Header & Action Bar
          Container(
            padding: const EdgeInsets.all(14),
            decoration: BoxDecoration(
              color: context.surfaceColor,
              borderRadius: BorderRadius.circular(14),
              border: Border.all(color: context.borderColor),
            ),
            child: Wrap(
              spacing: 12,
              runSpacing: 12,
              alignment: WrapAlignment.spaceBetween,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                SizedBox(
                  width: 200,
                  child: DropdownButtonFormField<String>(
                    value: _classOptions.contains(_selectedClassFilter) ? _selectedClassFilter : 'All',
                    isExpanded: true,
                    decoration: InputDecoration(
                      labelText: 'Filter by Class',
                      isDense: true,
                      border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                      contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                    ),
                    items: _classOptions
                        .map((c) => DropdownMenuItem(value: c, child: Text(c, overflow: TextOverflow.ellipsis)))
                        .toList(),
                    onChanged: (v) {
                      if (v != null) setState(() => _selectedClassFilter = v);
                    },
                  ),
                ),
                ElevatedButton.icon(
                  onPressed: _openCreate,
                  style: ElevatedButton.styleFrom(
                    backgroundColor: AppColors.primary,
                    foregroundColor: Colors.white,
                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
                  ),
                  icon: const Icon(Icons.add, size: 18),
                  label: const Text('New Fee Structure'),
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),

          if (filtered.isEmpty)
            Container(
              padding: const EdgeInsets.symmetric(vertical: 48, horizontal: 24),
              decoration: BoxDecoration(
                color: context.surfaceColor,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: context.borderColor),
              ),
              child: Column(
                children: [
                  Icon(Icons.account_balance_wallet_outlined, size: 52, color: context.textSecondaryColor),
                  const SizedBox(height: 12),
                  Text('No Fee Structures Configured', style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold)),
                  const SizedBox(height: 6),
                  Text(
                    'Set up class-wise fee components like Tuition, Lab, Extra-Curricular, Sports, and Annual Charges.',
                    textAlign: TextAlign.center,
                    style: TextStyle(fontSize: 13, color: context.textSecondaryColor),
                  ),
                  const SizedBox(height: 16),
                  ElevatedButton.icon(
                    onPressed: _openCreate,
                    icon: const Icon(Icons.add),
                    label: const Text('Create First Fee Structure'),
                  ),
                ],
              ),
            )
          else
            ...filtered.map((s) => _buildStructureCard(s)),
        ],
      ),
    );
  }

  Widget _buildStructureCard(Map<String, dynamic> s) {
    final className = (s['className'] ?? 'Class').toString();
    final termName = (s['termName'] ?? '').toString();
    final dueDate = (s['dueDate'] ?? '').toString();
    final upiVpa = (s['upiVpa'] ?? '').toString();
    final total = (s['totalAmount'] as num?)?.toDouble() ?? 0.0;
    final isActive = s['isActive'] as bool? ?? true;
    final items = (s['items'] as List<dynamic>? ?? []).whereType<Map<String, dynamic>>().toList();

    return Container(
      margin: const EdgeInsets.only(bottom: 14),
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: context.surfaceColor,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: isActive ? context.borderColor : AppColors.error.withValues(alpha: 0.3)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        Text(className, style: AppTypography.titleMedium.copyWith(fontWeight: FontWeight.bold)),
                        const SizedBox(width: 8),
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                          decoration: BoxDecoration(
                            color: (isActive ? AppColors.success : context.textSecondaryColor).withValues(alpha: 0.12),
                            borderRadius: BorderRadius.circular(20),
                          ),
                          child: Text(
                            isActive ? 'Active' : 'Inactive',
                            style: TextStyle(
                              fontSize: 11,
                              fontWeight: FontWeight.w600,
                              color: isActive ? AppColors.success : context.textSecondaryColor,
                            ),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 4),
                    Text(
                      '$termName  •  Due: $dueDate  •  UPI: $upiVpa',
                      style: TextStyle(fontSize: 12, color: context.textSecondaryColor),
                    ),
                  ],
                ),
              ),
              Column(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: [
                  Text('Total / Student', style: TextStyle(fontSize: 11, color: context.textSecondaryColor)),
                  Text(
                    '₹ ${total.toStringAsFixed(0)}',
                    style: AppTypography.titleLarge.copyWith(fontWeight: FontWeight.bold, color: AppColors.primary),
                  ),
                ],
              ),
            ],
          ),
          const SizedBox(height: 12),

          // Fee Heads Breakdown Chips
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: items.map((item) {
              final headName = (item['headName'] ?? '').toString();
              final cat = (item['category'] ?? 'Other').toString();
              final amt = (item['amount'] as num?)?.toDouble() ?? 0.0;
              final isMandatory = item['isMandatory'] as bool? ?? true;
              final iconData = kFeeHeadCategories
                  .where((c) => c.key.toLowerCase() == cat.toLowerCase())
                  .firstOrNull
                  ?.icon ?? Icons.receipt_long_outlined;

              return Container(
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                decoration: BoxDecoration(
                  color: context.backgroundColor,
                  borderRadius: BorderRadius.circular(10),
                  border: Border.all(color: context.borderColor),
                ),
                child: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(iconData, size: 15, color: AppColors.primary),
                    const SizedBox(width: 6),
                    Text(
                      '$headName: ₹${amt.toStringAsFixed(0)}',
                      style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600),
                    ),
                    if (!isMandatory) ...[
                      const SizedBox(width: 4),
                      Text('(Optional)', style: TextStyle(fontSize: 10, color: context.textSecondaryColor)),
                    ],
                  ],
                ),
              );
            }).toList(),
          ),
          const SizedBox(height: 14),
          const Divider(height: 1),
          const SizedBox(height: 10),

          // Actions Row
          Wrap(
            spacing: 8,
            runSpacing: 8,
            alignment: WrapAlignment.end,
            children: [
              TextButton.icon(
                onPressed: () => _confirmDelete(s),
                icon: const Icon(Icons.delete_outline, size: 17, color: AppColors.error),
                label: const Text('Remove', style: TextStyle(color: AppColors.error)),
              ),
              OutlinedButton.icon(
                onPressed: () => _openClone(s),
                icon: const Icon(Icons.copy_outlined, size: 17),
                label: const Text('Copy to Class'),
              ),
              OutlinedButton.icon(
                onPressed: () => _openEdit(s),
                icon: const Icon(Icons.edit_outlined, size: 17),
                label: const Text('Edit'),
              ),
              if (isActive)
                ElevatedButton.icon(
                  onPressed: () => _openPublishDialog(s),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: AppColors.primary,
                    foregroundColor: Colors.white,
                  ),
                  icon: const Icon(Icons.publish_outlined, size: 17),
                  label: const Text('Publish Invoices'),
                ),
            ],
          ),
        ],
      ),
    );
  }
}
