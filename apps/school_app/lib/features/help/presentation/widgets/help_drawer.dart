import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../../core/state/app_providers.dart';
import '../../state/help_providers.dart';
import 'help_article_card.dart';

class HelpDrawer extends ConsumerStatefulWidget {
  final String currentRoute;

  const HelpDrawer({super.key, required this.currentRoute});

  static Future<void> show(BuildContext context, {required String currentRoute}) {
    return showGeneralDialog<void>(
      context: context,
      barrierDismissible: true,
      barrierLabel: 'Help',
      barrierColor: Colors.black.withValues(alpha: 0.4),
      transitionDuration: const Duration(milliseconds: 220),
      pageBuilder: (dialogCtx, _, __) => Align(
        alignment: Alignment.centerRight,
        child: Material(
          elevation: 16,
          color: Theme.of(dialogCtx).scaffoldBackgroundColor,
          child: SizedBox(
            width: MediaQuery.sizeOf(dialogCtx).width < 500
                ? MediaQuery.sizeOf(dialogCtx).width * 0.92
                : 440,
            height: double.infinity,
            child: HelpDrawer(currentRoute: currentRoute),
          ),
        ),
      ),
      transitionBuilder: (_, animation, __, child) {
        final offset = Tween<Offset>(
          begin: const Offset(1, 0),
          end: Offset.zero,
        ).animate(CurvedAnimation(parent: animation, curve: Curves.easeOutCubic));
        return SlideTransition(position: offset, child: child);
      },
    );
  }

  @override
  ConsumerState<HelpDrawer> createState() => _HelpDrawerState();
}

class _HelpDrawerState extends ConsumerState<HelpDrawer> {
  final _searchController = TextEditingController();
  String _localQuery = '';

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  void _openRoute(String route) {
    Navigator.of(context).pop();
    context.go(route);
  }

  @override
  Widget build(BuildContext context) {
    final persona = ref.watch(currentHelpPersonaProvider);
    final locale = ref.watch(localeProvider);
    final isHindi = locale.languageCode == 'hi';
    final allForRole = ref.watch(personaHelpArticlesProvider);

    final filtered = allForRole
        .where((a) => a.matchesQuery(_localQuery))
        .toList()
      ..sort((a, b) {
        final aMatch = a.matchesRoute(widget.currentRoute) ? 0 : 1;
        final bMatch = b.matchesRoute(widget.currentRoute) ? 0 : 1;
        return aMatch.compareTo(bMatch);
      });

    return SafeArea(
      child: Column(
        children: [
          // Header
          Container(
            padding: const EdgeInsets.fromLTRB(16, 14, 8, 12),
            decoration: BoxDecoration(
              border: Border(bottom: BorderSide(color: context.borderColor)),
            ),
            child: Row(
              children: [
                const Icon(Icons.help_outline, color: AppColors.primary),
                const SizedBox(width: 10),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        isHindi ? 'सहायता व मार्गदर्शिका' : 'Help & User Guide',
                        style: AppTypography.titleMedium,
                      ),
                      Text(
                        persona.displayName.resolve(isHindi),
                        style: AppTypography.bodySmall.copyWith(color: AppColors.primary),
                      ),
                    ],
                  ),
                ),
                TextButton(
                  onPressed: () => ref
                      .read(localeProvider.notifier)
                      .setLanguageCode(isHindi ? 'en' : 'hi'),
                  child: Text(isHindi ? 'EN' : 'हिं'),
                ),
                IconButton(
                  tooltip: isHindi ? 'बंद करें' : 'Close',
                  icon: const Icon(Icons.close),
                  onPressed: () => Navigator.of(context).pop(),
                ),
              ],
            ),
          ),

          // Quick Bilingual Search
          Padding(
            padding: const EdgeInsets.all(12),
            child: TextField(
              controller: _searchController,
              onChanged: (val) => setState(() => _localQuery = val),
              decoration: InputDecoration(
                isDense: true,
                prefixIcon: const Icon(Icons.search, size: 20),
                suffixIcon: _localQuery.isNotEmpty
                    ? IconButton(
                        icon: const Icon(Icons.clear, size: 18),
                        onPressed: () {
                          _searchController.clear();
                          setState(() => _localQuery = '');
                        },
                      )
                    : null,
                hintText: isHindi
                    ? 'सुविधा या विषय खोजें (EN / हिं)...'
                    : 'Search features or how-to guides (EN / हिं)...',
                border: OutlineInputBorder(
                  borderRadius: BorderRadius.circular(AppRadius.sm),
                ),
              ),
            ),
          ),

          // Articles List
          Expanded(
            child: filtered.isEmpty
                ? AppEmptyState(
                    icon: Icons.search_off_rounded,
                    title: isHindi ? 'कोई गाइड नहीं मिली' : 'No matching guides',
                    subtitle: isHindi
                        ? 'अन्य शब्द आज़माएँ या पूर्ण सहायता केंद्र खोलें।'
                        : 'Try another keyword or open the full Help Center.',
                  )
                : ListView.builder(
                    padding: const EdgeInsets.symmetric(horizontal: 12),
                    itemCount: filtered.length,
                    itemBuilder: (context, index) {
                      final article = filtered[index];
                      final isContextual = article.matchesRoute(widget.currentRoute);
                      return HelpArticleCard(
                        article: article,
                        isHindi: isHindi,
                        initiallyExpanded: isContextual && index == 0 && _localQuery.isEmpty,
                        isHighlightedForCurrentPage: isContextual,
                        onOpenFeature: () => _openRoute(article.route),
                      );
                    },
                  ),
          ),

          // Footer CTA to Full Help Center
          Container(
            width: double.infinity,
            padding: const EdgeInsets.all(12),
            decoration: BoxDecoration(
              border: Border(top: BorderSide(color: context.borderColor)),
            ),
            child: OutlinedButton.icon(
              onPressed: () => _openRoute(
                '/help?from=${Uri.encodeComponent(widget.currentRoute)}',
              ),
              icon: const Icon(Icons.menu_book_outlined, size: 18),
              label: Text(
                isHindi ? 'पूर्ण सहायता केंद्र खोलें' : 'Open Full Help Center',
              ),
            ),
          ),
        ],
      ),
    );
  }
}
