import 'dart:async';
import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../models/search_result_item.dart';
import '../state/omni_search_provider.dart';
import 'widgets/search_result_card.dart';

class OmniSearchDialog extends ConsumerStatefulWidget {
  const OmniSearchDialog({super.key});

  static Future<void> show(BuildContext context) {
    return showDialog<void>(
      context: context,
      barrierDismissible: true,
      barrierColor: Colors.black.withValues(alpha: 0.5),
      builder: (context) => const OmniSearchDialog(),
    );
  }

  @override
  ConsumerState<OmniSearchDialog> createState() => _OmniSearchDialogState();
}

class _OmniSearchDialogState extends ConsumerState<OmniSearchDialog> {
  final _searchController = TextEditingController();
  final _focusNode = FocusNode();
  final _keyboardFocusNode = FocusNode();
  Timer? _debounce;

  final List<String> _categories = const ['All', 'Student', 'Staff', 'Class', 'Invoice', 'Action', 'Help'];

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _focusNode.requestFocus();
    });
  }

  @override
  void dispose() {
    _debounce?.cancel();
    _searchController.dispose();
    _focusNode.dispose();
    _keyboardFocusNode.dispose();
    super.dispose();
  }

  void _onQueryChanged(String val) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 250), () {
      ref.read(omniSearchStateProvider.notifier).setQuery(val);
    });
  }

  void _handleSelect(SearchResultItem item) {
    Navigator.of(context).pop();
    if (item.route != null && item.route!.isNotEmpty) {
      context.push(item.route!);
    }
  }

  KeyEventResult _handleKeyEvent(FocusNode node, KeyEvent event) {
    if (event is! KeyDownEvent) return KeyEventResult.ignored;

    final state = ref.read(omniSearchStateProvider);
    final notifier = ref.read(omniSearchStateProvider.notifier);
    final list = state.filteredResults;

    if (event.logicalKey == LogicalKeyboardKey.arrowDown) {
      notifier.moveSelection(1);
      return KeyEventResult.handled;
    } else if (event.logicalKey == LogicalKeyboardKey.arrowUp) {
      notifier.moveSelection(-1);
      return KeyEventResult.handled;
    } else if (event.logicalKey == LogicalKeyboardKey.enter) {
      if (list.isNotEmpty && state.selectedIndex < list.length) {
        _handleSelect(list[state.selectedIndex]);
        return KeyEventResult.handled;
      }
    } else if (event.logicalKey == LogicalKeyboardKey.escape) {
      Navigator.of(context).pop();
      return KeyEventResult.handled;
    }

    return KeyEventResult.ignored;
  }

  @override
  Widget build(BuildContext context) {
    final searchState = ref.watch(omniSearchStateProvider);
    final results = searchState.filteredResults;

    return Focus(
      focusNode: _keyboardFocusNode,
      onKeyEvent: _handleKeyEvent,
      child: Dialog(
        backgroundColor: Colors.transparent,
        insetPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 40),
        alignment: Alignment.topCenter,
        child: Container(
          width: 680,
          constraints: BoxConstraints(
            maxHeight: MediaQuery.of(context).size.height * 0.78,
          ),
          decoration: BoxDecoration(
            color: context.surfaceColor,
            borderRadius: BorderRadius.circular(16),
            boxShadow: [
              BoxShadow(
                color: Colors.black.withValues(alpha: 0.25),
                blurRadius: 32,
                offset: const Offset(0, 12),
              ),
            ],
            border: Border.all(color: context.borderColor),
          ),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              // Search Input Box
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 12, 12, 10),
                child: Row(
                  children: [
                    const Icon(Icons.search_rounded, color: AppColors.primary, size: 24),
                    const SizedBox(width: 12),
                    Expanded(
                      child: TextField(
                        controller: _searchController,
                        focusNode: _focusNode,
                        style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w500),
                        decoration: const InputDecoration(
                          hintText: 'Search students, staff, classes, fees, actions... (e.g. 10-A, Aarav, EMP001)',
                          hintStyle: TextStyle(color: AppColors.textMuted, fontSize: 14),
                          border: InputBorder.none,
                          isDense: true,
                          contentPadding: EdgeInsets.symmetric(vertical: 8),
                        ),
                        onChanged: _onQueryChanged,
                      ),
                    ),
                    if (searchState.isLoading)
                      const Padding(
                        padding: EdgeInsets.symmetric(horizontal: 8),
                        child: SizedBox(
                          width: 18,
                          height: 18,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        ),
                      )
                    else if (_searchController.text.isNotEmpty)
                      IconButton(
                        icon: Icon(Icons.close_rounded, size: 20, color: context.textSecondaryColor),
                        onPressed: () {
                          _searchController.clear();
                          ref.read(omniSearchStateProvider.notifier).setQuery('');
                        },
                      ),
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 3),
                      decoration: BoxDecoration(
                        color: context.cardColor,
                        borderRadius: BorderRadius.circular(6),
                        border: Border.all(color: context.borderColor),
                      ),
                      child: const Text(
                        'ESC',
                        style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: AppColors.textMuted),
                      ),
                    ),
                  ],
                ),
              ),
              const Divider(height: 1),

              // Filter Category Chips
              Padding(
                padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
                child: SingleChildScrollView(
                  scrollDirection: Axis.horizontal,
                  child: Row(
                    children: _categories.map((cat) {
                      final isSelected = searchState.selectedCategory == cat;
                      String label = cat;
                      if (cat == 'All') {
                        label = 'All (${searchState.results.length})';
                      } else {
                        final count = searchState.results.where((r) {
                          if (cat == 'Student') return r.type == SearchResultType.student;
                          if (cat == 'Staff') return r.type == SearchResultType.staff;
                          if (cat == 'Class') return r.type == SearchResultType.classroom;
                          if (cat == 'Invoice') return r.type == SearchResultType.invoice;
                          if (cat == 'Action') return r.type == SearchResultType.navigation;
                          if (cat == 'Help') return r.type == SearchResultType.help;
                          return false;
                        }).length;
                        label = '$cat ($count)';
                      }

                      return Padding(
                        padding: const EdgeInsets.only(right: 6),
                        child: ChoiceChip(
                          selected: isSelected,
                          label: Text(label),
                          labelStyle: TextStyle(
                            fontSize: 12,
                            fontWeight: isSelected ? FontWeight.bold : FontWeight.normal,
                            color: isSelected ? Colors.white : context.textPrimaryColor,
                          ),
                          selectedColor: AppColors.primary,
                          backgroundColor: context.backgroundColor,
                          side: BorderSide(color: isSelected ? AppColors.primary : context.borderColor),
                          visualDensity: VisualDensity.compact,
                          onSelected: (val) {
                            if (val) {
                              ref.read(omniSearchStateProvider.notifier).setCategory(cat);
                            }
                          },
                        ),
                      );
                    }).toList(),
                  ),
                ),
              ),
              const Divider(height: 1),

              // Search Results List
              Flexible(
                child: results.isEmpty
                    ? Container(
                        padding: const EdgeInsets.symmetric(vertical: 40, horizontal: 24),
                        alignment: Alignment.center,
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            const Icon(Icons.search_off_rounded, size: 48, color: AppColors.textMuted),
                            const SizedBox(height: 12),
                            Text(
                              searchState.query.isEmpty
                                  ? 'Type to search across everything in Vidyalaya'
                                  : 'No matches found for "${searchState.query}"',
                              style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600, color: AppColors.textSecondary),
                              textAlign: TextAlign.center,
                            ),
                            if (searchState.query.isNotEmpty) ...[
                              const SizedBox(height: 4),
                              const Text(
                                'Try searching by student name, roll number, admission number, teacher code, or section.',
                                style: TextStyle(fontSize: 12, color: AppColors.textMuted),
                                textAlign: TextAlign.center,
                              ),
                            ],
                          ],
                        ),
                      )
                    : ListView.builder(
                        shrinkWrap: true,
                        padding: const EdgeInsets.symmetric(vertical: 8),
                        itemCount: results.length,
                        itemBuilder: (context, index) {
                          final item = results[index];
                          final isSelected = index == searchState.selectedIndex;
                          return SearchResultCard(
                            item: item,
                            isSelected: isSelected,
                            onTap: () => _handleSelect(item),
                          );
                        },
                      ),
              ),

              // Footer Bar with Keyboard Shortcuts
              Container(
                width: double.infinity,
                padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
                decoration: BoxDecoration(
                  color: context.backgroundColor,
                  borderRadius: const BorderRadius.vertical(bottom: Radius.circular(16)),
                  border: Border(top: BorderSide(color: context.borderColor)),
                ),
                child: Wrap(
                  spacing: 12,
                  runSpacing: 6,
                  alignment: WrapAlignment.spaceBetween,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    if (MediaQuery.sizeOf(context).width >= 520)
                      Wrap(
                        spacing: 12,
                        runSpacing: 4,
                        children: [
                          _buildShortcutHint(context, '↑↓', 'Navigate'),
                          _buildShortcutHint(context, '↵', 'Open'),
                          _buildShortcutHint(context, 'ESC', 'Close'),
                        ],
                      )
                    else
                      const Text(
                        'Tap a result to open',
                        style: TextStyle(fontSize: 11, color: AppColors.textMuted),
                      ),
                    const Text(
                      'Omni-Search Hub',
                      style: TextStyle(fontSize: 11, fontWeight: FontWeight.w600, color: AppColors.textMuted),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildShortcutHint(BuildContext context, String keyLabel, String desc) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(
          padding: const EdgeInsets.symmetric(horizontal: 5, vertical: 2),
          decoration: BoxDecoration(
            color: context.cardColor,
            borderRadius: BorderRadius.circular(4),
            border: Border.all(color: context.borderColor),
          ),
          child: Text(
            keyLabel,
            style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: context.textSecondaryColor),
          ),
        ),
        const SizedBox(width: 5),
        Text(desc, style: TextStyle(fontSize: 11, color: context.textSecondaryColor)),
      ],
    );
  }
}
