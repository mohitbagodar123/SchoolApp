import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../../core/state/app_providers.dart';
import '../models/help_article.dart';
import '../state/help_providers.dart';
import 'widgets/help_article_card.dart';

class HelpCenterScreen extends ConsumerStatefulWidget {
  final String? fromRoute;
  final String? initialArticleId;

  const HelpCenterScreen({
    super.key,
    this.fromRoute,
    this.initialArticleId,
  });

  @override
  ConsumerState<HelpCenterScreen> createState() => _HelpCenterScreenState();
}

class _HelpCenterScreenState extends ConsumerState<HelpCenterScreen> {
  late final TextEditingController _searchController;

  @override
  void initState() {
    super.initState();
    _searchController = TextEditingController(
      text: ref.read(helpSearchQueryProvider),
    );
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  void _clearFilters() {
    _searchController.clear();
    ref.read(helpSearchQueryProvider.notifier).state = '';
    ref.read(helpSelectedCategoryProvider.notifier).state = null;
  }

  @override
  Widget build(BuildContext context) {
    final persona = ref.watch(currentHelpPersonaProvider);
    final locale = ref.watch(localeProvider);
    final isHindi = locale.languageCode == 'hi';
    final allForRole = ref.watch(personaHelpArticlesProvider);
    final selectedCategory = ref.watch(helpSelectedCategoryProvider);
    final searchQuery = ref.watch(helpSearchQueryProvider);
    final articles = ref.watch(filteredHelpArticlesProvider(widget.fromRoute));

    final availableCategories = HelpCategory.values
        .where((cat) => allForRole.any((a) => a.category == cat))
        .toList();

    return Scaffold(
      body: Align(
        alignment: Alignment.topCenter,
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 980),
          child: CustomScrollView(
            slivers: [
              SliverToBoxAdapter(
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(16, 16, 16, 12),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      // Persona Header Card
                      Container(
                        width: double.infinity,
                        padding: const EdgeInsets.all(16),
                        decoration: BoxDecoration(
                          color: context.primaryColor.withValues(alpha: 0.08),
                          borderRadius: BorderRadius.circular(AppRadius.md),
                          border: Border.all(
                            color: context.primaryColor.withValues(alpha: 0.25),
                          ),
                        ),
                        child: Wrap(
                          spacing: 12,
                          runSpacing: 8,
                          alignment: WrapAlignment.spaceBetween,
                          crossAxisAlignment: WrapCrossAlignment.center,
                          children: [
                            Row(
                              children: [
                                Icon(Icons.menu_book_rounded, color: context.primaryColor, size: 28),
                                const SizedBox(width: 12),
                                Expanded(
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      Text(
                                        isHindi ? 'सहायता केंद्र व उपयोग मार्गदर्शिका' : 'Help Center & User Guide',
                                        style: AppTypography.titleLarge,
                                      ),
                                      const SizedBox(height: 2),
                                      Text(
                                        isHindi
                                            ? '${persona.displayName.hi} के लिए ${allForRole.length} सुविधा गाइड'
                                            : '${allForRole.length} feature guides tailored for ${persona.displayName.en}',
                                        style: AppTypography.bodySmall.copyWith(
                                          color: context.textSecondaryColor,
                                        ),
                                      ),
                                    ],
                                  ),
                                ),
                              ],
                            ),
                            OutlinedButton.icon(
                              onPressed: () => ref
                                  .read(localeProvider.notifier)
                                  .setLanguageCode(isHindi ? 'en' : 'hi'),
                              icon: const Icon(Icons.translate, size: 16),
                              label: Text(isHindi ? 'Switch to English' : 'हिंदी में देखें'),
                            ),
                          ],
                        ),
                      ),
                      const SizedBox(height: 14),

                      // Bilingual Search Bar
                      TextField(
                        controller: _searchController,
                        onChanged: (val) =>
                            ref.read(helpSearchQueryProvider.notifier).state = val,
                        decoration: InputDecoration(
                          prefixIcon: const Icon(Icons.search),
                          suffixIcon: searchQuery.isNotEmpty
                              ? IconButton(
                                  icon: const Icon(Icons.clear),
                                  onPressed: () {
                                    _searchController.clear();
                                    ref.read(helpSearchQueryProvider.notifier).state = '';
                                  },
                                )
                              : null,
                          hintText: isHindi
                              ? 'अंग्रेजी या हिंदी में खोजें (उदा. उपस्थिति, fees, report card, प्रॉक्सी)...'
                              : 'Search in English or Hindi (e.g. attendance, fees, उपस्थिति, रिपोर्ट कार्ड)...',
                          border: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(AppRadius.md),
                          ),
                        ),
                      ),
                      const SizedBox(height: 12),

                      // Category Filter Chips
                      SingleChildScrollView(
                        scrollDirection: Axis.horizontal,
                        child: Row(
                          children: [
                            Padding(
                              padding: const EdgeInsets.only(right: 8),
                              child: ChoiceChip(
                                selected: selectedCategory == null,
                                label: Text(
                                  isHindi
                                      ? 'सभी (${allForRole.length})'
                                      : 'All (${allForRole.length})',
                                ),
                                onSelected: (_) => ref
                                    .read(helpSelectedCategoryProvider.notifier)
                                    .state = null,
                              ),
                            ),
                            ...availableCategories.map((cat) {
                              final count = allForRole.where((a) => a.category == cat).length;
                              return Padding(
                                padding: const EdgeInsets.only(right: 8),
                                child: ChoiceChip(
                                  selected: selectedCategory == cat,
                                  label: Text('${cat.label.resolve(isHindi)} ($count)'),
                                  onSelected: (selected) => ref
                                      .read(helpSelectedCategoryProvider.notifier)
                                      .state = selected ? cat : null,
                                ),
                              );
                            }),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ),
              if (articles.isEmpty)
                SliverFillRemaining(
                  hasScrollBody: false,
                  child: Center(
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        AppEmptyState(
                          icon: Icons.search_off_rounded,
                          title: isHindi ? 'कोई मिलान नहीं मिला' : 'No matching help guides',
                          subtitle: isHindi
                              ? 'खोज शब्द बदलें या सभी श्रेणियाँ देखें।'
                              : 'Try a different keyword or clear the category filter.',
                        ),
                        const SizedBox(height: 12),
                        OutlinedButton(
                          onPressed: _clearFilters,
                          child: Text(isHindi ? 'फ़िल्टर साफ़ करें' : 'Clear Filters'),
                        ),
                      ],
                    ),
                  ),
                )
              else
                SliverPadding(
                  padding: const EdgeInsets.fromLTRB(16, 0, 16, 24),
                  sliver: SliverList.builder(
                    itemCount: articles.length,
                    itemBuilder: (context, index) {
                      final article = articles[index];
                      final isFromMatch = widget.fromRoute != null &&
                          widget.fromRoute!.isNotEmpty &&
                          article.matchesRoute(widget.fromRoute!);
                      final isIdMatch = widget.initialArticleId != null &&
                          widget.initialArticleId == article.id;

                      return HelpArticleCard(
                        article: article,
                        isHindi: isHindi,
                        initiallyExpanded: isIdMatch || (isFromMatch && index == 0),
                        isHighlightedForCurrentPage: isFromMatch || isIdMatch,
                        onOpenFeature: () => context.go(article.route),
                      );
                    },
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }
}
