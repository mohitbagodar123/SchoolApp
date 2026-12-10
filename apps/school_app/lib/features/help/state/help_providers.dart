import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../core/state/app_providers.dart';
import '../data/help_content_repository.dart';
import '../models/help_article.dart';

final currentHelpPersonaProvider = Provider<HelpPersona>((ref) {
  final auth = ref.watch(authProvider);
  if (auth.isParent) return HelpPersona.parent;
  if (auth.isTeacher) return HelpPersona.teacher;
  return HelpPersona.principal;
});

final helpSearchQueryProvider = StateProvider<String>((ref) => '');

final helpSelectedCategoryProvider = StateProvider<HelpCategory?>((ref) => null);

final personaHelpArticlesProvider = Provider<List<HelpArticle>>((ref) {
  final persona = ref.watch(currentHelpPersonaProvider);
  return HelpContentRepository.articlesForPersona(persona);
});

final filteredHelpArticlesProvider = Provider.family<List<HelpArticle>, String?>((ref, fromRoute) {
  final articles = ref.watch(personaHelpArticlesProvider);
  final query = ref.watch(helpSearchQueryProvider);
  final selectedCategory = ref.watch(helpSelectedCategoryProvider);

  final filtered = articles.where((article) {
    if (selectedCategory != null && article.category != selectedCategory) {
      return false;
    }
    return article.matchesQuery(query);
  }).toList();

  if (fromRoute != null && fromRoute.isNotEmpty) {
    filtered.sort((a, b) {
      final aMatch = a.matchesRoute(fromRoute) ? 0 : 1;
      final bMatch = b.matchesRoute(fromRoute) ? 0 : 1;
      return aMatch.compareTo(bMatch);
    });
  }
  return filtered;
});

final contextualHelpArticlesProvider = Provider.family<List<HelpArticle>, String>((ref, currentRoute) {
  final articles = ref.watch(personaHelpArticlesProvider);
  return articles.where((a) => a.matchesRoute(currentRoute)).toList();
});
