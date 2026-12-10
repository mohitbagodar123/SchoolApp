import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../../core/state/app_providers.dart';
import '../../help/models/help_article.dart';
import '../../help/state/help_providers.dart';
import '../data/omni_search_service.dart';
import '../models/search_result_item.dart';

final omniSearchServiceProvider = Provider<OmniSearchService>((ref) {
  final client = ref.watch(apiClientProvider);
  return OmniSearchService(client);
});

class OmniSearchState {
  final String query;
  final String selectedCategory; // 'All', 'Student', 'Staff', 'Class', 'Invoice', 'Action'
  final bool isLoading;
  final List<SearchResultItem> results;
  final int selectedIndex;

  const OmniSearchState({
    this.query = '',
    this.selectedCategory = 'All',
    this.isLoading = false,
    this.results = const [],
    this.selectedIndex = 0,
  });

  OmniSearchState copyWith({
    String? query,
    String? selectedCategory,
    bool? isLoading,
    List<SearchResultItem>? results,
    int? selectedIndex,
  }) {
    return OmniSearchState(
      query: query ?? this.query,
      selectedCategory: selectedCategory ?? this.selectedCategory,
      isLoading: isLoading ?? this.isLoading,
      results: results ?? this.results,
      selectedIndex: selectedIndex ?? this.selectedIndex,
    );
  }

  List<SearchResultItem> get filteredResults {
    if (selectedCategory == 'All') return results;
    return results.where((r) {
      if (selectedCategory == 'Student') return r.type == SearchResultType.student;
      if (selectedCategory == 'Staff') return r.type == SearchResultType.staff;
      if (selectedCategory == 'Class') return r.type == SearchResultType.classroom;
      if (selectedCategory == 'Invoice') return r.type == SearchResultType.invoice;
      if (selectedCategory == 'Action') return r.type == SearchResultType.navigation;
      if (selectedCategory == 'Help') return r.type == SearchResultType.help;
      return true;
    }).toList();
  }
}

class OmniSearchNotifier extends StateNotifier<OmniSearchState> {
  final OmniSearchService _service;
  final HelpPersona _persona;
  final bool _isHindi;

  OmniSearchNotifier(this._service, this._persona, this._isHindi)
      : super(const OmniSearchState()) {
    init();
  }

  Future<void> init() async {
    state = state.copyWith(isLoading: true);
    final initial = await _service.search('', persona: _persona, isHindi: _isHindi);
    state = state.copyWith(isLoading: false, results: initial, selectedIndex: 0);
  }

  Future<void> setQuery(String q) async {
    state = state.copyWith(query: q, isLoading: true);
    final res = await _service.search(q, persona: _persona, isHindi: _isHindi);
    state = state.copyWith(
      isLoading: false,
      results: res,
      selectedIndex: 0,
    );
  }

  void setCategory(String category) {
    state = state.copyWith(selectedCategory: category, selectedIndex: 0);
  }

  void moveSelection(int delta) {
    final list = state.filteredResults;
    if (list.isEmpty) return;
    final next = (state.selectedIndex + delta).clamp(0, list.length - 1);
    state = state.copyWith(selectedIndex: next);
  }
}

final omniSearchStateProvider = StateNotifierProvider.autoDispose<OmniSearchNotifier, OmniSearchState>((ref) {
  final service = ref.watch(omniSearchServiceProvider);
  final persona = ref.watch(currentHelpPersonaProvider);
  final isHindi = ref.watch(localeProvider).languageCode == 'hi';
  return OmniSearchNotifier(service, persona, isHindi);
});
